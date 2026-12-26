using System.Net;
using System.Text.RegularExpressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class CaseTypeTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private const string Route = "/api/admin/case-types";

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(EstablishmentType.PublicHospital, CaseFamily.Living)]
    [InlineData(EstablishmentType.AttachedMorgue, CaseFamily.Deceased)]
    public async Task Approve_CreatesTheCatalogWithOneActiveFamily(EstablishmentType type, CaseFamily active)
    {
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());
        var name = $"Établissement fictif {Guid.NewGuid():N}";
        await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/public/establishment-requests", new EstablishmentRequest(
            name, type, Region.Littoral, "Ville fictive", "699999999", AccountApi.NewEmail(), "Demandeur fictif", "677000000", AccountApi.NewEmail()));
        var id = await api.ReadAsync(c => c.Set<Establishment>().Where(e => e.Name == name).Select(e => e.Id).SingleAsync(Ct));

        (await AccountApi.SendAsync(superAdmin, HttpMethod.Post, $"/api/super-admin/establishments/{id}/approve")).Status.ShouldBe(HttpStatusCode.OK);

        var types = await api.ReadAsync(c => c.Set<CaseType>().AsNoTracking().ToListAsync(Ct), id);
        types.Select(t => t.CatalogType).ShouldBe(Enum.GetValues<CatalogCaseType>(), ignoreOrder: true);
        types.ShouldAllBe(t => t.IsActive == (t.Family == active));
    }

    [Fact]
    public async Task AddMissing_Repeated_NeverDuplicates()
    {
        var admin = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);
        (await ListAsync(admin)).Missing.ShouldBe(6);

        (await AccountApi.SendAsync(admin, HttpMethod.Post, $"{Route}/catalog")).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(admin, HttpMethod.Post, $"{Route}/catalog")).Status.ShouldBe(HttpStatusCode.OK);

        var (types, missing) = await ListAsync(admin);
        (types.Count, missing).ShouldBe((6, 0));
    }

    /// <summary>Chaque modèle fourni se lit sans trou, que la fiche soit complète ou réduite aux champs obligatoires.</summary>
    [Fact]
    public async Task Catalog_EveryTemplate_IsValidAndHasNoHole()
    {
        var (admin, types) = await AdminWithTypesAsync();
        foreach (var type in types)
        {
            var reply = await AccountApi.SendAsync(admin, HttpMethod.Post, $"{Route}/preview", new PreviewReleaseRequest(
                type.Family, type.Fields, type.RequiredFields, type.DefaultTitle, type.DefaultBody));
            var preview = Read<ReleasePreviewDto>(reply);

            preview.Problems.ShouldBeEmpty(type.Name);
            foreach (var text in new[] { preview.Complete!, preview.Minimal! }.SelectMany(t => new[] { t.Title, t.Body }))
            {
                text.ShouldNotBeEmpty();
                Regex.IsMatch(text, @"[\[\]{}\0]|  | [,.]|,,|\.\.|\n\n\n|^[a-z]").ShouldBeFalse(text);
            }
        }
    }

    [Fact]
    public async Task Update_SavesNormalizedSettingsAndHidesTheTextInTheLog()
    {
        var (admin, types) = await AdminWithTypesAsync();
        var type = types.Single(t => t.Name == "Patient non identifié");

        var reply = await PutAsync(admin, type.Id, ToRequest(type) with
        {
            Name = "  Inconnu  ",
            IsActive = false,
            Fields = [DictionaryField.Age, DictionaryField.Sex, DictionaryField.Sex],
            RequiredFields = [DictionaryField.Sex],
            ClosureReasons = [ClosureReason.RelativesFound],
            Title = "Avis fictif",
            Body = "{personne}[ de {age}] attend.\r\nMerci.",
        });

        reply.Status.ShouldBe(HttpStatusCode.OK);
        var saved = (await ListAsync(admin)).Types.Single(t => t.Id == type.Id);
        saved.Name.ShouldBe("Inconnu");
        saved.IsActive.ShouldBeFalse();
        saved.Fields.ShouldBe([DictionaryField.Sex, DictionaryField.Age]);
        saved.ClosureReasons.ShouldBe([ClosureReason.RelativesFound, ClosureReason.Other]);
        saved.Body.ShouldBe("{personne}[ de {age}] attend.\nMerci.");
        saved.DefaultBody.ShouldBe(type.DefaultBody);
        var changes = (await api.ReadLogAsync(type.Id))[^1].Changes;
        changes.ShouldContain(new AuditChange("title", true));
        changes.ShouldContain(new AuditChange("body", true));
        changes.ShouldContain(new AuditChange("is_active", false, "True", "False"));
    }

    [Fact]
    public async Task Update_BrokenRules_AreRefused()
    {
        var (admin, types) = await AdminWithTypesAsync();
        var type = types.Single(t => t.Name == "Patient non identifié");
        var valid = ToRequest(type);

        (UpdateCaseTypeRequest Request, string Code)[] refused =
        [
            (valid with { Fields = [.. type.Fields, DictionaryField.DeathOrDepositDate] }, "case_type.field_not_allowed"),
            (valid with { ClosureReasons = [ClosureReason.BodyReturned] }, "case_type.field_not_allowed"),
            (valid with { RequiredFields = [] }, "case_type.required_fields_invalid"),
            (valid with { RequiredFields = [DictionaryField.FullName] }, "case_type.required_fields_invalid"),
            (valid with { Body = "Notes : {notes_internes}" }, "case_type.template_invalid"),
            (valid with { Title = "Appelez le 699 99 99 99" }, "case_type.template_invalid"),
        ];
        foreach (var (request, code) in refused)
        {
            var reply = await PutAsync(admin, type.Id, request);
            (reply.Status, reply.ErrorCode).ShouldBe((HttpStatusCode.UnprocessableEntity, code));
        }

        var taken = await PutAsync(admin, type.Id, valid with { Name = "CORPS NON RÉCLAMÉ" });
        (taken.Status, taken.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case_type.name_taken"));
    }

    [Fact]
    public async Task Update_FromAnOldVersion_IsRefused()
    {
        var (admin, types) = await AdminWithTypesAsync();
        var request = ToRequest(types[0]);
        (await PutAsync(admin, types[0].Id, request with { IsActive = !request.IsActive })).Status.ShouldBe(HttpStatusCode.OK);

        var late = await PutAsync(admin, types[0].Id, request with { Name = "Trop tard" });

        (late.Status, late.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "data.concurrent_update"));
    }

    [Fact]
    public async Task OtherEstablishment_IsNeitherReadNorChanged()
    {
        var (_, types) = await AdminWithTypesAsync();
        var stranger = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);

        (await ListAsync(stranger)).Types.ShouldBeEmpty();
        var reply = await PutAsync(stranger, types[0].Id, ToRequest(types[0]) with { Name = "Intrus" });

        (reply.Status, reply.ErrorCode).ShouldBe((HttpStatusCode.NotFound, "case_type.not_found"));
    }

    [Fact]
    public async Task WithoutPermission_EveryRouteIsForbidden()
    {
        var hospital = await api.AddHospitalAsync();
        var reader = await api.SignedInAsync(await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId));

        (HttpMethod Method, string Path)[] routes =
        [
            (HttpMethod.Get, Route),
            (HttpMethod.Get, $"{Route}/dictionary"),
            (HttpMethod.Put, $"{Route}/{Guid.NewGuid()}"),
            (HttpMethod.Post, $"{Route}/preview"),
            (HttpMethod.Post, $"{Route}/catalog"),
        ];
        foreach (var (method, path) in routes)
        {
            (await AccountApi.SendAsync(reader, method, path)).Status.ShouldBe(HttpStatusCode.Forbidden, path);
        }
    }

    [Fact]
    public async Task Dictionary_GivesNoTokenToInternalFields()
    {
        var admin = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);

        var dictionary = Read<CaseDictionaryDto>(await AccountApi.SendAsync(admin, HttpMethod.Get, $"{Route}/dictionary"));

        dictionary.Fields.ShouldAllBe(f => f.IsPublishable == (f.Tokens.Count > 0));
        dictionary.Fields.Single(f => f.Field == DictionaryField.AdmissionDate).Families.ShouldBe([CaseFamily.Living]);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static T Read<T>(ApiReply reply)
        => System.Text.Json.JsonSerializer.Deserialize<T>(reply.Data, JsonDefaults.Options)!;

    private static UpdateCaseTypeRequest ToRequest(CaseTypeDto type) => new(
        type.Name, type.IsActive, type.Fields, type.RequiredFields, type.ClosureReasons, type.Title, type.Body, type.Version);

    private static Task<ApiReply> PutAsync(HttpClient client, Guid id, UpdateCaseTypeRequest request)
        => AccountApi.SendAsync(client, HttpMethod.Put, $"{Route}/{id}", request);

    private static async Task<(IReadOnlyList<CaseTypeDto> Types, int Missing)> ListAsync(HttpClient client)
    {
        var list = Read<CaseTypeListDto>(await AccountApi.SendAsync(client, HttpMethod.Get, Route));
        return (list.CaseTypes, list.MissingFromCatalog);
    }

    private async Task<(HttpClient Admin, IReadOnlyList<CaseTypeDto> Types)> AdminWithTypesAsync()
    {
        var admin = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);
        await AccountApi.SendAsync(admin, HttpMethod.Post, $"{Route}/catalog");
        return (admin, (await ListAsync(admin)).Types);
    }
}
