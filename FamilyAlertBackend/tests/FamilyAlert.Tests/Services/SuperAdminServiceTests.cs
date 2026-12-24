using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Services;

/// <summary>Base propre à cette classe : la règle porte sur tous les superadmins de la plateforme.</summary>
public sealed class SuperAdminServiceTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EnsureFirst_CreatesOnceThenRenewsOnlyAnExpiredLink()
    {
        var email = AccountApi.NewEmail();

        await EnsureAsync(email);
        await EnsureAsync(email);
        api.Emails.To(email).Count.ShouldBe(1);

        api.Factory.Clock.Advance(TimeSpan.FromHours(73));
        await EnsureAsync(email);
        api.Emails.To(email).Count.ShouldBe(2);
        (await api.ReadAsync(c => c.Set<Account>().CountAsync(a => a.Kind == AccountKind.SuperAdmin, Ct))).ShouldBe(1);

        // Un superadmin actif existe : changer la configuration n'en crée pas un second.
        await api.AddSuperAdminAsync();
        var other = AccountApi.NewEmail();
        await EnsureAsync(other);
        api.Emails.To(other).ShouldBeEmpty();
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private async Task EnsureAsync(string email)
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISuperAdminService>().EnsureFirstAsync(email, Ct);
    }
}
