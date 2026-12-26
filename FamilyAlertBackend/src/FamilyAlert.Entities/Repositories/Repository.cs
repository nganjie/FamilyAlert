using FamilyAlert.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FamilyAlert.Entities.Repositories;

public sealed class Repository(FamilyAlertDataContext context) : IRepository
{
    private static readonly string[] EstablishmentFilter = [QueryFilters.Establishment];

    private bool saveFailed;

    public IQueryable<T> Query<T>()
        where T : class
        => context.Set<T>().AsNoTracking();

    public IQueryable<T> Track<T>()
        where T : class
        => context.Set<T>().AsTracking();

    public IQueryable<T> QueryAcrossEstablishments<T>()
        where T : class
        => context.Set<T>().AsNoTracking().IgnoreQueryFilters(EstablishmentFilter);

    public void Add<T>(T entity)
        where T : class
        => context.Add(entity);

    public void AddRange<T>(IEnumerable<T> entities)
        where T : class
        => context.AddRange(entities);

    public void Remove<T>(T entity)
        where T : class
        => context.Remove(entity);

    public bool HasChanges<T>(T entity)
        where T : class
        => context.Entry(entity).State != EntityState.Unchanged;

    public void ExpectVersion<T>(T entity, uint version)
        where T : class, IVersioned
        => context.Entry(entity).Property(e => e.Version).OriginalValue = version;

    public async Task<SaveOutcome> SaveAsync(CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            return SaveOutcome.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Abandon(SaveOutcome.ConcurrentUpdate);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Abandon(SaveOutcome.UniqueViolation);
        }
    }

    public async Task<TResult> InTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (context.Database.CurrentTransaction is not null || context.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "InTransactionAsync doit englober toute l'opération : aucune transaction ni aucun changement ne doit être en cours.");
        }

        return await context.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                // Un essai précédent a pu laisser des entités suivies que la base ne connaît pas.
                context.ChangeTracker.Clear();
                saveFailed = false;

                await using var transaction = await context.Database.BeginTransactionAsync(token);
                var result = await work(token);
                if (saveFailed)
                {
                    await transaction.RollbackAsync(token);
                    context.ChangeTracker.Clear();
                }
                else
                {
                    await transaction.CommitAsync(token);
                }

                return result;
            },
            ct);
    }

    private SaveOutcome Abandon(SaveOutcome outcome)
    {
        saveFailed = true;
        context.ChangeTracker.Clear();
        return outcome;
    }
}
