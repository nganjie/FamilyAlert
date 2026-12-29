using System.Net;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Services;

/// <summary>Gestion des superadmins depuis le serveur. Base propre à cette classe : une règle porte sur tous les superadmins.</summary>
public sealed class SuperAdminCommandTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SetPassword_SignsInOnceWithoutCode()
    {
        var email = AccountApi.NewEmail();
        (await RunAsync(s => s.SetPasswordAsync(email.ToUpperInvariant(), AccountApi.Password, Ct))).ShouldBe(SuperAdminChange.Done);

        (await api.LoginAsync(email, "mauvais mot de passe")).ErrorCode.ShouldBe(AuthErrorCodes.InvalidCredentials);
        var first = await api.LoginAsync(email);
        StatusOf(first).ShouldBe("signed_in");
        var device = first.Data.GetProperty("device_token").GetString();

        StatusOf(await api.LoginAsync(email, deviceToken: device)).ShouldBe("signed_in");
        StatusOf(await api.LoginAsync(email)).ShouldBe("code_required");
    }

    [Fact]
    public async Task SetPassword_PassExpires_AndNewPasswordClosesTheOldAccess()
    {
        var email = AccountApi.NewEmail();
        await RunAsync(s => s.SetPasswordAsync(email, AccountApi.Password, Ct));
        var device = (await api.LoginAsync(email)).Data.GetProperty("device_token").GetString();

        (await RunAsync(s => s.SetPasswordAsync(email, "autre phrase fictive", Ct))).ShouldBe(SuperAdminChange.Done);
        (await api.LoginAsync(email, deviceToken: device)).ErrorCode.ShouldBe(AuthErrorCodes.InvalidCredentials);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(16));
        StatusOf(await api.LoginAsync(email, "autre phrase fictive", device)).ShouldBe("code_required");
    }

    [Fact]
    public async Task SetPassword_RefusesWeakPasswordAndEstablishmentAccount()
    {
        var admin = (await api.AddHospitalAsync()).Admin;

        (await RunAsync(s => s.SetPasswordAsync(admin.Email, "autre phrase fictive", Ct))).ShouldBe(SuperAdminChange.UsedByEstablishment);
        (await RunAsync(s => s.SetPasswordAsync(AccountApi.NewEmail(), "court", Ct))).ShouldBe(SuperAdminChange.WeakPassword);
        StatusOf(await api.LoginAsync(admin.Email)).ShouldBe("code_required");
    }

    [Fact]
    public async Task Disable_ClosesTheAccount_ExceptTheLastActiveOne()
    {
        var kept = await api.AddSuperAdminAsync();
        foreach (var other in (await RunAsync(s => s.ListAsync(Ct))).Where(a => a.Email != kept.Email && !a.IsDisabled))
        {
            (await RunAsync(s => s.DisableAsync(other.Email, Ct))).ShouldBe(SuperAdminChange.Done);
        }

        (await RunAsync(s => s.DisableAsync(kept.Email, Ct))).ShouldBe(SuperAdminChange.LastActive);
        (await RunAsync(s => s.DisableAsync(AccountApi.NewEmail(), Ct))).ShouldBe(SuperAdminChange.NotFound);

        var second = await api.AddSuperAdminAsync();
        using var session = await api.SignedInAsync(kept);
        (await RunAsync(s => s.DisableAsync(kept.Email, Ct))).ShouldBe(SuperAdminChange.Done);
        (await AccountApi.SendAsync(session, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(kept.Email)).ErrorCode.ShouldBe(AuthErrorCodes.AccountDisabled);
        (await RunAsync(s => s.ListAsync(Ct))).Single(a => !a.IsDisabled).Email.ShouldBe(second.Email);

        (await RunAsync(s => s.SetPasswordAsync(kept.Email, AccountApi.Password, Ct))).ShouldBe(SuperAdminChange.Done);
        StatusOf(await api.LoginAsync(kept.Email)).ShouldBe("signed_in");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static string? StatusOf(ApiReply reply) => reply.Data.GetProperty("status").GetString();

    private async Task<T> RunAsync<T>(Func<ISuperAdminService, Task<T>> run)
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        return await run(scope.ServiceProvider.GetRequiredService<ISuperAdminService>());
    }
}
