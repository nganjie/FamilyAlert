using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>Demandeur fictif, avec son téléphone, et le passage du moteur.</summary>
public sealed class SearchDesk(TestDatabaseFixture database, AccountApi api)
{
    public const string Route = "/api/public/searches";

    private static int lastPhone = 1000;

    public string Phone { get; } = $"+23769900{Interlocked.Increment(ref lastPhone)}";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Nom sans rapport avec ceux des autres tests, qui partagent la base.</summary>
    public static string NewName()
    {
        const string letters = "bdfgjklmnprtv";
        const string vowels = "aeiou";
        return string.Join(' ', Enumerable.Range(0, 2).Select(_ => string.Concat(Enumerable.Range(0, 5)
            .Select(_ => $"{letters[Random.Shared.Next(letters.Length)]}{vowels[Random.Shared.Next(vowels.Length)]}"))));
    }

    public SubmitSearchRequest Ask(SearchedPersonDto person) => new(person, Relationship.Family, "Demandeur Fictif", Phone, Consent: true);

    public Task<ApiReply> PostAsync(string path, object? body = null) => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, Route + path, body);

    public async Task<Guid> SubmitAsync(SearchedPersonDto person)
        => ReviewTeam.Read<SearchChallengeDto>(await PostAsync(string.Empty, Ask(person))).Id;

    public Task<ApiReply> ConfirmAsync(Guid id, string? code = null)
        => PostAsync($"/{id}/confirm", new SearchCodeRequest(code ?? api.Factory.Sms.LastCode(Phone)));

    public async Task<(Guid Id, SearchSessionDto Session)> OpenAsync(SearchedPersonDto person)
    {
        var id = await SubmitAsync(person);
        return (id, ReviewTeam.Read<SearchSessionDto>(await ConfirmAsync(id)));
    }

    public async Task<ApiReply> MineAsync(string session, HttpMethod method, string action = "", object? body = null)
    {
        var client = api.Anonymous();
        client.DefaultRequestHeaders.Add("X-Search-Session", session);
        return await AccountApi.SendAsync(client, method, $"{Route}/mine{action}", body);
    }

    public async Task<MySearchDto> ReadMineAsync(string session) => ReviewTeam.Read<MySearchDto>(await MineAsync(session, HttpMethod.Get));

    /// <summary>Un passage de la tâche de fond : le moteur, puis les SMS.</summary>
    public async Task RunAsync()
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMatchingService>().RunDueAsync(Ct);
        await scope.ServiceProvider.GetRequiredService<ISearchMessageSender>().SendDueAsync(Ct);
    }

    /// <summary>Les tests d'une classe partagent la base, mais chacun a son horloge.</summary>
    public async Task ResetAsync()
    {
        await using var context = database.CreateContext(establishmentId: null, api.Factory.Clock);
        await context.Set<MatchingCursor>().ExecuteDeleteAsync(Ct);
        await context.Set<MatchingSettings>().ExecuteDeleteAsync(Ct);
        await context.Set<SearchRequest>().Where(s => s.Status == SearchStatus.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SearchStatus.Withdrawn), Ct);
    }

    public static async Task<IReadOnlyList<MatchListItemDto>> ListAsync(HttpClient client, bool pending = true)
        => ReviewTeam.Read<PaginatedResponse<MatchListItemDto>>(
            await AccountApi.SendAsync(client, HttpMethod.Get, $"/api/matches?pending={(pending ? "true" : "false")}")).Data;

    public static async Task<MatchDetailDto> GetAsync(HttpClient client, Guid id)
        => ReviewTeam.Read<MatchDetailDto>(await AccountApi.SendAsync(client, HttpMethod.Get, $"/api/matches/{id}"));

    public static Task<ApiReply> DecideAsync(HttpClient client, Guid id, string action, object? body = null)
        => AccountApi.SendAsync(client, HttpMethod.Post, $"/api/matches/{id}/{action}", body);
}
