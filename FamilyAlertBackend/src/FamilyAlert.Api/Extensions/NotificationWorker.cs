using System.Threading.Channels;
using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Extensions;

/// <summary>Réveille la tâche de fond dès qu'un e-mail est prêt.</summary>
public sealed class NotificationSignal
{
    private readonly Channel<bool> channel = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Raise() => channel.Writer.TryWrite(true);

    /// <summary>Attend un signal, ou au plus <paramref name="limit"/>.</summary>
    public async Task WaitAsync(TimeSpan limit, CancellationToken ct)
    {
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limited.CancelAfter(limit);
        try
        {
            await channel.Reader.ReadAsync(limited.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Personne n'a rien signalé : on vérifie quand même les relances et les nouveaux essais.
        }
    }
}

public sealed partial class NotificationWorker(
    NotificationSignal signal, IServiceScopeFactory scopes, ILogger<NotificationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunAsync<IMatchingService>((matching, ct) => matching.RunDueAsync(ct), stoppingToken);
            await RunAsync<ISearchMessageSender>((sender, ct) => sender.SendDueAsync(ct), stoppingToken);
            await RunAsync<INotificationSender>((sender, ct) => sender.SendDueAsync(ct), stoppingToken);
            await RunAsync<IPublicationSender>((sender, ct) => sender.SendDueAsync(ct), stoppingToken);
            await signal.WaitAsync(Interval, stoppingToken);
        }
    }

    /// <summary>L'échec d'une file ne bloque pas l'autre.</summary>
    private async Task RunAsync<TSender>(Func<TSender, CancellationToken, Task> send, CancellationToken stoppingToken)
        where TSender : notnull
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await send(scope.ServiceProvider.GetRequiredService<TSender>(), stoppingToken);
        }
#pragma warning disable CA1031 // Une panne passagère de la base ne doit pas arrêter les envois suivants.
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailure(logger, typeof(TSender).Name, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "{Sender} failed")]
    private static partial void LogFailure(ILogger logger, string sender, Exception exception);
}
