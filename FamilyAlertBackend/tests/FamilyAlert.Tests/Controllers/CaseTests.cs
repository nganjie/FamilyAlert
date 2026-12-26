using System.Net;
using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class CaseTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private const string Route = "/api/cases";

    private static readonly PersonInfoDto Person = new()
    {
        Sex = Sex.Female,
        AgeFrom = 40,
        IsAgeEstimated = true,
        AdmissionDate = new DateOnly(2026, 1, 5),
        InternalNotes = "Note fictive",
    };

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_IncompleteSheet_IsSavedWithAReference()
    {
        var team = await TeamAsync();
        var types = Read<List<CaseSheetTypeDto>>(await AccountApi.SendAsync(team.Editor, HttpMethod.Get, $"{Route}/types"));
        types.ShouldAllBe(t => t.Family == CaseFamily.Living);

        var first = await CreateAsync(team, new PersonInfoDto { FullName = "  Awa EXEMPLE ", DescriptiveSigns = "  " });
        var second = await CreateAsync(team, new PersonInfoDto());

        first.Reference.ShouldMatch(@"^HF[A-Z0-9]*-\d{4}-0001$");
        second.Reference.ShouldEndWith("-0002");
        first.Status.ShouldBe(ReleaseStatus.Draft);
        first.CreatedBy.ShouldBe("Personne fictive");
        first.Person.DescriptiveSigns.ShouldBeNull();
        first.Preview.Title.ShouldContain("…");
        first.Problems.ShouldAllBe(p => p.Kind == CaseProblemKind.MissingField);

        // « Patient non identifié » n'a pas de nom : la saisie est ignorée.
        first.Person.FullName.ShouldBeNull();
    }

    [Fact]
    public async Task Create_AtTheSameTime_GivesDifferentReferences()
    {
        var team = await TeamAsync();

        var replies = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PostAsync(team, Person)));

        replies.ShouldAllBe(r => r.Status == HttpStatusCode.OK);
        replies.Select(r => Read<CaseDetailDto>(r).Reference[^4..]).Order().ShouldBe(["0001", "0002", "0003", "0004", "0005", "0006"]);
    }

    [Fact]
    public async Task Create_WithInactiveOrForeignType_IsRefused()
    {
        var team = await TeamAsync();
        var stranger = await TeamAsync();
        var inactive = await api.ReadAsync(c => c.Set<CaseType>().Where(t => !t.IsActive).Select(t => t.Id).FirstAsync(Ct), team.Id);

        foreach (var typeId in new[] { inactive, stranger.TypeId })
        {
            var reply = await AccountApi.SendAsync(team.Editor, HttpMethod.Post, Route, new SaveCaseRequest(typeId, Person));
            (reply.Status, reply.ErrorCode).ShouldBe((HttpStatusCode.NotFound, "case_type.not_found"));
        }
    }

    [Fact]
    public async Task Save_ComposesThePreviewAndHidesValuesInTheLog()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, new PersonInfoDto());

        var saved = Read<CaseDetailDto>(await SaveAsync(team, created, Person));

        saved.Problems.ShouldBeEmpty();
        saved.Preview.Title.ShouldBe("Recherche des proches d'une femme d'environ 40 ans");
        saved.Preview.Body.ShouldStartWith("Une femme d'environ 40 ans, dont l'identité est inconnue, est admise");
        saved.Preview.EstablishmentPhone.ShouldBe("+237600000000");
        saved.Preview.Body.ShouldNotContain("Note fictive");
        var changes = (await api.ReadLogAsync(created.Id))[^1].Changes;
        changes.ShouldContain(new AuditChange("internal_notes", true));
        changes.ShouldContain(new AuditChange("sex", true));
    }

    [Fact]
    public async Task SameRequestSentTwice_HasNoSecondEffect()
    {
        var team = await TeamAsync();
        var request = new SaveCaseRequest(team.TypeId, Person, Id: Guid.NewGuid());
        var created = Read<CaseDetailDto>(await AccountApi.SendAsync(team.Editor, HttpMethod.Post, Route, request));

        var again = Read<CaseDetailDto>(await AccountApi.SendAsync(team.Editor, HttpMethod.Post, Route, request));
        (again.Id, again.Reference).ShouldBe((request.Id!.Value, created.Reference));
        (await SearchAsync(team, string.Empty)).ShouldHaveSingleItem();

        var saved = Read<CaseDetailDto>(await SaveAsync(team, created, Person with { AgeFrom = 41 }));
        var repeated = Read<CaseDetailDto>(await SaveAsync(team, created, Person with { AgeFrom = 41 }));
        repeated.Version.ShouldBe(saved.Version);

        var stranger = await TeamAsync();
        var taken = await AccountApi.SendAsync(stranger.Editor, HttpMethod.Post, Route, request with { CaseTypeId = stranger.TypeId });
        taken.Status.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Save_FromAnOldVersion_IsRefused()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);
        (await SaveAsync(team, created, Person with { AgeFrom = 41 })).Status.ShouldBe(HttpStatusCode.OK);

        var late = await SaveAsync(team, created, Person with { AgeFrom = 50 });

        (late.Status, late.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "data.concurrent_update"));
    }

    [Fact]
    public async Task ChangeType_KeepsEveryInformation()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person with { DescriptiveSigns = "robe bleue" });

        // Ce type n'a pas de signes descriptifs, mais il a un nom.
        var named = Read<CaseDetailDto>(await SaveAsync(
            team, created with { Type = created.Type with { Id = team.NamedTypeId } }, Person with { FullName = "Awa EXEMPLE" }));
        named.Preview.Title.ShouldBe("Recherche des proches de Mme Awa EXEMPLE");
        named.Preview.Body.ShouldNotContain("robe bleue");

        var back = Read<CaseDetailDto>(await SaveAsync(team, named with { Type = created.Type }, named.Person));
        back.Preview.Body.ShouldContain("robe bleue");
        back.Preview.Body.ShouldNotContain("Awa");
    }

    [Fact]
    public async Task AdjustedText_ReplacesTheAutomaticOneUntilRemoved()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);
        var text = new AdjustedText("Titre ajusté", "Texte ajusté.\r\nMerci.");

        var adjusted = Read<CaseDetailDto>(await SaveAsync(team, created, Person, text));
        (adjusted.Preview.Title, adjusted.Preview.Body).ShouldBe(("Titre ajusté", "Texte ajusté.\nMerci."));
        (adjusted.IsTextAdjusted, adjusted.IsTextOutdated).ShouldBe((true, false));

        var changed = Read<CaseDetailDto>(await SaveAsync(team, adjusted, Person with { AgeFrom = 55 }, text));
        changed.IsTextOutdated.ShouldBeTrue();

        var leaking = Read<CaseDetailDto>(await SaveAsync(team, changed, Person, new AdjustedText("Titre", "Voir note fictive")));
        leaking.Problems.ShouldBe([new CaseProblem(CaseProblemKind.InternalValue, DictionaryField.InternalNotes)]);

        var automatic = Read<CaseDetailDto>(await SaveAsync(team, leaking, Person));
        (automatic.IsTextAdjusted, automatic.Preview.Title).ShouldBe((false, created.Preview.Title));
    }

    [Fact]
    public async Task Submit_FreezesTheTextAndTheOfficialContact()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);

        var submitted = Read<CaseDetailDto>(await SubmitAsync(team, created));

        submitted.Status.ShouldBe(ReleaseStatus.PendingApproval);
        var version = submitted.Versions.ShouldHaveSingleItem();
        (version.Number, version.Content, version.SubmittedBy).ShouldBe((1, created.Preview, "Personne fictive"));
        version.Fingerprint.Length.ShouldBe(64);

        await using (var context = database.CreateContext(team.Id))
        {
            (await context.Set<Establishment>().SingleAsync(e => e.Id == team.Id, Ct)).Phone = "+237611111111";
            await context.SaveChangesAsync(Ct);
        }

        var later = await GetAsync(team.Editor, created.Id);
        later.Preview.EstablishmentPhone.ShouldBe("+237611111111");
        later.Versions[0].Content.EstablishmentPhone.ShouldBe("+237600000000");
        later.Versions[0].Fingerprint.ShouldBe(version.Fingerprint);
    }

    [Fact]
    public async Task Submit_WhatIsNotReadyOrNotSeen_IsRefused()
    {
        var team = await TeamAsync();
        var incomplete = await CreateAsync(team, new PersonInfoDto { Sex = Sex.Male });
        var notReady = await SubmitAsync(team, incomplete);
        (notReady.Status, notReady.ErrorCode).ShouldBe((HttpStatusCode.UnprocessableEntity, "case.not_ready"));

        (await SaveAsync(team, incomplete, Person)).Status.ShouldBe(HttpStatusCode.OK);
        var unseen = await SubmitAsync(team, incomplete);
        (unseen.Status, unseen.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "data.concurrent_update"));
        (await GetAsync(team.Editor, incomplete.Id)).Versions.ShouldBeEmpty();
    }

    [Fact]
    public async Task PendingCase_IsLockedUntilRecalled()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);
        (await RecallAsync(team, created.Id)).ErrorCode.ShouldBe("case.not_pending");
        var pending = Read<CaseDetailDto>(await SubmitAsync(team, created));

        var save = await SaveAsync(team, pending, Person with { AgeFrom = 20 });
        (save.Status, save.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.locked"));
        (await SubmitAsync(team, pending)).ErrorCode.ShouldBe("case.locked");

        var recalled = Read<CaseDetailDto>(await RecallAsync(team, created.Id));
        recalled.Status.ShouldBe(ReleaseStatus.Draft);
        recalled.Versions[0].Status.ShouldBe(ReleaseStatus.Recalled);
        recalled.Versions[0].EndedBy.ShouldBe("Personne fictive");

        var typeChange = await SaveAsync(team, recalled with { Type = recalled.Type with { Id = team.NamedTypeId } }, Person);
        (typeChange.Status, typeChange.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.type_locked"));

        var edited = Read<CaseDetailDto>(await SaveAsync(team, recalled, Person with { AgeFrom = 20 }));
        var second = Read<CaseDetailDto>(await SubmitAsync(team, edited));
        second.Versions.Select(v => (v.Number, v.Status)).ShouldBe([(2, ReleaseStatus.PendingApproval), (1, ReleaseStatus.Recalled)]);
        second.Versions[1].Content.Title.ShouldContain("40");
    }

    [Fact]
    public async Task Search_FindsByNameNicknameReferenceAndStatus()
    {
        var team = await TeamAsync();
        var named = Read<CaseDetailDto>(await AccountApi.SendAsync(
            team.Editor, HttpMethod.Post, Route, new SaveCaseRequest(team.NamedTypeId, Person with { FullName = "Awa EXEMPLE", Nickname = "Tantine" })));
        var pending = await CreateAsync(team, Person);
        await SubmitAsync(team, pending);
        var recalled = await CreateAsync(team, Person);
        await SubmitAsync(team, recalled);
        await RecallAsync(team, recalled.Id);

        foreach (var text in new[] { "awa", "TANTINE", named.Reference })
        {
            (await SearchAsync(team, $"q={text}")).ShouldBe([named.Id], text);
        }

        (await SearchAsync(team, "q=%25")).ShouldBeEmpty();
        (await SearchAsync(team, "status=pending_approval")).ShouldBe([pending.Id]);
        (await SearchAsync(team, "status=draft")).ShouldBe([recalled.Id, named.Id], ignoreOrder: true);
        (await SearchAsync(team, string.Empty)).Count.ShouldBe(3);
    }

    [Fact]
    public async Task OtherEstablishment_NeitherReadsNorChanges()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);
        var stranger = await TeamAsync();

        (await SearchAsync(stranger, string.Empty)).ShouldBeEmpty();
        ApiReply[] replies =
        [
            await AccountApi.SendAsync(stranger.Editor, HttpMethod.Get, $"{Route}/{created.Id}"),
            await SaveAsync(stranger, created, Person),
            await SubmitAsync(stranger, created),
            await RecallAsync(stranger, created.Id),
        ];
        replies.ShouldAllBe(r => r.Status == HttpStatusCode.NotFound && r.ErrorCode == "case.not_found");
    }

    [Fact]
    public async Task Reader_SeesTheCaseWithoutNotesAndCannotAct()
    {
        var team = await TeamAsync();
        var created = await CreateAsync(team, Person);
        var reader = await api.SignedInAsync(await api.AddMemberAsync(team.Id, team.ReadingRoleId));

        var seen = await GetAsync(reader, created.Id);
        (seen.Person.Sex, seen.Person.InternalNotes).ShouldBe((Sex.Female, null));

        (HttpMethod Method, string Path)[] routes =
        [
            (HttpMethod.Get, $"{Route}/types"),
            (HttpMethod.Post, Route),
            (HttpMethod.Put, $"{Route}/{created.Id}"),
            (HttpMethod.Post, $"{Route}/{created.Id}/submit"),
            (HttpMethod.Post, $"{Route}/{created.Id}/recall"),
        ];
        foreach (var (method, path) in routes)
        {
            (await AccountApi.SendAsync(reader, method, path)).Status.ShouldBe(HttpStatusCode.Forbidden, path);
        }
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static T Read<T>(ApiReply reply)
    {
        reply.Status.ShouldBe(HttpStatusCode.OK, reply.Body.ToString());
        return JsonSerializer.Deserialize<T>(reply.Data, JsonDefaults.Options)!;
    }

    private static Task<ApiReply> PostAsync(Team team, PersonInfoDto person)
        => AccountApi.SendAsync(team.Editor, HttpMethod.Post, Route, new SaveCaseRequest(team.TypeId, person));

    private static async Task<CaseDetailDto> CreateAsync(Team team, PersonInfoDto person) => Read<CaseDetailDto>(await PostAsync(team, person));

    private static Task<ApiReply> SaveAsync(Team team, CaseDetailDto seen, PersonInfoDto person, AdjustedText? text = null)
        => AccountApi.SendAsync(team.Editor, HttpMethod.Put, $"{Route}/{seen.Id}", new SaveCaseRequest(seen.Type.Id, person, text, seen.Version));

    private static Task<ApiReply> SubmitAsync(Team team, CaseDetailDto seen)
        => AccountApi.SendAsync(team.Editor, HttpMethod.Post, $"{Route}/{seen.Id}/submit", new SubmitCaseRequest(seen.Version));

    private static Task<ApiReply> RecallAsync(Team team, Guid id) => AccountApi.SendAsync(team.Editor, HttpMethod.Post, $"{Route}/{id}/recall");

    private static async Task<CaseDetailDto> GetAsync(HttpClient client, Guid id)
        => Read<CaseDetailDto>(await AccountApi.SendAsync(client, HttpMethod.Get, $"{Route}/{id}"));

    private static async Task<List<Guid>> SearchAsync(Team team, string query)
        => [.. Read<PaginatedResponse<CaseListItemDto>>(await AccountApi.SendAsync(team.Editor, HttpMethod.Get, $"{Route}?{query}")).Data.Select(c => c.Id)];

    /// <summary>Établissement avec les types du catalogue et une personne qui prépare les avis.</summary>
    private async Task<Team> TeamAsync()
    {
        var hospital = await api.AddHospitalAsync();
        await AccountApi.SendAsync(await api.SignedInAsync(hospital.Admin), HttpMethod.Post, "/api/admin/case-types/catalog");
        await using var context = database.CreateContext(hospital.Id, api.Factory.Clock);
        var role = new Role { Name = "Publication", Permissions = Permissions.Normalize([Permission.EditCases, Permission.SubmitReleases]) };
        context.Add(role);
        await context.SaveChangesAsync(Ct);
        var types = await context.Set<CaseType>().ToDictionaryAsync(t => t.CatalogType, t => t.Id, Ct);
        return new Team(
            hospital.Id,
            hospital.ReadingRoleId,
            types[CatalogCaseType.UnidentifiedPatient],
            types[CatalogCaseType.IdentifiedWithoutRelatives],
            await api.SignedInAsync(await api.AddMemberAsync(hospital.Id, role.Id)));
    }

    private sealed record Team(Guid Id, Guid ReadingRoleId, Guid TypeId, Guid NamedTypeId, HttpClient Editor);
}
