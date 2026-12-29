using System.Net;
using System.Text.Json;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>Établissement où une personne prépare les avis et deux autres les valident.</summary>
public sealed class ReviewTeam
{
    private const string Route = "/api/cases";

    /// <summary>Valeurs reconnaissables : aucune ne doit sortir dans un e-mail.</summary>
    private static readonly PersonInfoDto Person = new()
    {
        Sex = Sex.Female,
        AgeFrom = 40,
        AdmissionDate = new DateOnly(2026, 1, 5),
        DescriptiveSigns = "robe bleue",
        InternalNotes = "Note fictive",
    };

    private Guid editingRoleId;

    private ReviewTeam(AccountApi api, TestHospital hospital)
    {
        Api = api;
        Hospital = hospital;
    }

    public AccountApi Api { get; }

    public TestHospital Hospital { get; }

    public TestMember Editor { get; private set; } = null!;

    public TestMember First { get; private set; } = null!;

    public TestMember Second { get; private set; } = null!;

    public HttpClient EditorClient { get; private set; } = null!;

    public HttpClient FirstClient { get; private set; } = null!;

    public HttpClient SecondClient { get; private set; } = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <param name="editorPermissions">Permissions de l'auteur, en plus de la préparation des avis.</param>
    public static async Task<ReviewTeam> CreateAsync(
        TestDatabaseFixture database, AccountApi api, params Permission[] editorPermissions)
    {
        var hospital = await api.AddHospitalAsync();
        await AccountApi.SendAsync(await api.SignedInAsync(hospital.Admin), HttpMethod.Post, "/api/admin/case-types/catalog");
        await using var context = database.CreateContext(hospital.Id, api.Factory.Clock);
        var editing = new Role
        {
            Name = "Publication",
            Permissions = Permissions.Normalize([Permission.EditCases, Permission.SubmitReleases, .. editorPermissions]),
        };
        var approval = new Role { Name = "Validation", Permissions = Permissions.Normalize([Permission.ApproveReleases]) };
        context.AddRange(editing, approval);
        await context.SaveChangesAsync(Ct);

        var team = new ReviewTeam(api, hospital)
        {
            editingRoleId = editing.Id,
            Editor = await api.AddMemberAsync(hospital.Id, editing.Id),
            First = await api.AddMemberAsync(hospital.Id, approval.Id),
            Second = await api.AddMemberAsync(hospital.Id, approval.Id),
        };
        await team.SignInAgainAsync();
        return team;
    }

    /// <summary>Nouvelles sessions, utiles après avoir avancé l'horloge.</summary>
    public async Task SignInAgainAsync()
    {
        EditorClient = await Api.SignedInAsync(Editor);
        FirstClient = await Api.SignedInAsync(First);
        SecondClient = await Api.SignedInAsync(Second);
    }

    public static T Read<T>(ApiReply reply)
    {
        reply.Status.ShouldBe(HttpStatusCode.OK, reply.Body.ToString());
        return JsonSerializer.Deserialize<T>(reply.Data, JsonDefaults.Options)!;
    }

    public async Task<CaseDetailDto> SubmitNewAsync()
    {
        var types = Read<List<CaseSheetTypeDto>>(await AccountApi.SendAsync(EditorClient, HttpMethod.Get, $"{Route}/types"));
        var type = types.Single(t => t.Name == "Patient non identifié");
        return await SubmitAsync(Read<CaseDetailDto>(
            await AccountApi.SendAsync(EditorClient, HttpMethod.Post, Route, new SaveCaseRequest(type.Id, Person))));
    }

    public async Task<CaseDetailDto> SubmitAsync(CaseDetailDto seen) => Read<CaseDetailDto>(
        await AccountApi.SendAsync(EditorClient, HttpMethod.Post, $"{Route}/{seen.Id}/submit", new SubmitCaseRequest(seen.Version)));

    public async Task<CaseDetailDto> ApproveNewAsync()
    {
        var pending = await SubmitNewAsync();
        return Read<CaseDetailDto>(await ApproveAsync(FirstClient, pending.Id));
    }

    public async Task<CaseDetailDto> PublishNewAsync()
        => Read<CaseDetailDto>(await PublishAsync((await ApproveNewAsync()).Id));

    public Task<ApiReply> PublishAsync(Guid id, int number = 1, HttpClient? client = null)
        => AccountApi.SendAsync(client ?? EditorClient, HttpMethod.Post, $"{Route}/{id}/releases/{number}/publish");

    public Task<ApiReply> WithdrawAsync(Guid id, WithdrawalReason reason, string? comment = null, int number = 1, HttpClient? client = null)
        => AccountApi.SendAsync(
            client ?? EditorClient, HttpMethod.Post, $"{Route}/{id}/releases/{number}/withdraw", new WithdrawReleaseRequest(reason, comment));

    /// <summary>Autre personne qui a les mêmes droits que l'auteur.</summary>
    public async Task<HttpClient> AddEditorAsync() => await Api.SignedInAsync(await Api.AddMemberAsync(Hospital.Id, editingRoleId));

    public async Task<PublicReleasePageDto> GetPageAsync(string code)
        => Read<PublicReleasePageDto>(await AccountApi.SendAsync(Api.Anonymous(), HttpMethod.Get, $"/api/public/releases/{code}"));

    public async Task<IReadOnlyList<CaseListItemDto>> FindAsync(string status)
        => Read<PaginatedResponse<CaseListItemDto>>(
            await AccountApi.SendAsync(EditorClient, HttpMethod.Get, $"{Route}?status={status}")).Data;

    /// <summary>Contenu changé hors de l'application, sans nouvelle approbation.</summary>
    public async Task AlterContentAsync(TestDatabaseFixture database, Guid caseId)
    {
        await using var context = database.CreateContext(Hospital.Id, Api.Factory.Clock);
        var release = await context.Set<ReleaseVersion>().SingleAsync(v => v.CaseId == caseId, Ct);
        context.Entry(release).Property(v => v.Content).CurrentValue = release.Content with { Body = "Autre texte" };
        await context.SaveChangesAsync(Ct);
    }

    /// <summary>Journal des versions d'un dossier, en un seul texte.</summary>
    public async Task<string> ReadReleaseLogAsync(Guid caseId)
    {
        var ids = await Api.ReadAsync(
            c => c.Set<ReleaseVersion>().Where(v => v.CaseId == caseId).Select(v => v.Id).ToListAsync(Ct), Hospital.Id);
        var lines = await Api.ReadLogAsync(ids.ShouldHaveSingleItem());
        lines.Count.ShouldBeGreaterThan(2);
        return JsonSerializer.Serialize(lines);
    }

    public Task<ApiReply> SaveAsync(CaseDetailDto seen, int age) => AccountApi.SendAsync(
        EditorClient, HttpMethod.Put, $"{Route}/{seen.Id}", new SaveCaseRequest(seen.Type.Id, Person with { AgeFrom = age }, null, seen.Version));

    public Task<ApiReply> RecallAsync(Guid id) => AccountApi.SendAsync(EditorClient, HttpMethod.Post, $"{Route}/{id}/recall");

    public static Task<ApiReply> ApproveAsync(HttpClient client, Guid id, int number = 1)
        => AccountApi.SendAsync(client, HttpMethod.Post, $"{Route}/{id}/releases/{number}/approve");

    public static Task<ApiReply> ReturnAsync(HttpClient client, Guid id, CorrectionReason reason, string? comment = null, int number = 1)
        => AccountApi.SendAsync(client, HttpMethod.Post, $"{Route}/{id}/releases/{number}/return", new ReturnReleaseRequest(reason, comment));

    public static async Task<CaseDetailDto> GetAsync(HttpClient client, Guid id)
        => Read<CaseDetailDto>(await AccountApi.SendAsync(client, HttpMethod.Get, $"{Route}/{id}"));

    public static async Task<ToDoDto> GetToDoAsync(HttpClient client)
        => Read<ToDoDto>(await AccountApi.SendAsync(client, HttpMethod.Get, $"{Route}/to-do"));

    public async Task ChangeAsync(TestDatabaseFixture database, Action<Establishment> change)
    {
        await using var context = database.CreateContext(Hospital.Id, Api.Factory.Clock);
        change(await context.Set<Establishment>().SingleAsync(e => e.Id == Hospital.Id, Ct));
        await context.SaveChangesAsync(Ct);
    }

    /// <summary>Un passage de la tâche de fond.</summary>
    public async Task SendNotificationsAsync()
    {
        await using var scope = Api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<INotificationSender>().SendDueAsync(Ct);
    }

    /// <summary>Un passage de la file des médias.</summary>
    public async Task SendToMediaAsync()
    {
        await using var scope = Api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IPublicationSender>().SendDueAsync(Ct);
    }

    /// <summary>Clôture, réouverture, suspension ou reprise.</summary>
    public Task<ApiReply> ChangeStageAsync(Guid id, string action, object? body = null, HttpClient? client = null)
        => AccountApi.SendAsync(client ?? EditorClient, HttpMethod.Post, $"{Route}/{id}/{action}", body);

    /// <summary>« J'ai une information », sans compte.</summary>
    public Task<ApiReply> InformAsync(string code, PublicFeedbackRequest request)
        => AccountApi.SendAsync(Api.Anonymous(), HttpMethod.Post, $"/api/public/releases/{code}/feedback", request);

    public Task<ApiReply> RecordAsync(Guid id, RecordFeedbackRequest request, HttpClient? client = null)
        => AccountApi.SendAsync(client ?? EditorClient, HttpMethod.Post, $"{Route}/{id}/feedbacks", request);

    public Task<ApiReply> HandleAsync(FeedbackDto seen, FeedbackStatus status, string? note = null, HttpClient? client = null) => AccountApi.SendAsync(
        client ?? EditorClient, HttpMethod.Put, $"/api/feedbacks/{seen.Id}", new HandleFeedbackRequest(FollowUp.CallBack, status, seen.Version, note));

    public static async Task<IReadOnlyList<FeedbackDto>> ListFeedbacksAsync(HttpClient client, Guid id)
        => Read<List<FeedbackDto>>(await AccountApi.SendAsync(client, HttpMethod.Get, $"{Route}/{id}/feedbacks"));
}
