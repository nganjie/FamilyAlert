using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class CaseTypeService(IRepository repository, ICurrentUserService currentUser, TimeProvider clock)
    : BaseRepository(repository), ICaseTypeService
{
    private static readonly CaseDictionaryDto Dictionary = new(
        [.. Enum.GetValues<DictionaryField>().Select(f => new DictionaryFieldDto(
            f,
            CaseDictionary.IsPublishable(f),
            [.. Enum.GetValues<CaseFamily>().Where(family => CaseDictionary.Allows(family, f))],
            [.. ReleaseTokens.All.Where(t => t.Field == f).Select(t => t.Name)]))],
        [.. Enum.GetValues<ClosureReason>().Select(r => new ClosureReasonDto(
            r, [.. Enum.GetValues<CaseFamily>().Where(family => CaseDictionary.Allows(family, r))]))]);

    public async Task<ApiResponse<CaseTypeListDto>> ListAsync(CancellationToken ct)
    {
        var rows = await Repository.Query<CaseType>()
            .Select(t => new
            {
                t.CatalogType,
                Type = new CaseTypeDto(
                    t.Id, t.Name, t.Family, t.IsActive, t.Fields, t.RequiredFields, t.ClosureReasons, t.Title, t.Body, "", "", t.Version),
            })
            .ToListAsync(ct);

        // La base range les énumérations par ordre alphabétique : l'ordre du catalogue se rétablit ici.
        var types = rows.OrderBy(r => r.CatalogType).Select(r =>
        {
            var original = DefaultCaseTypes.Create(r.CatalogType);
            return r.Type with { DefaultTitle = original.Title, DefaultBody = original.Body };
        }).ToList();
        return ApiResponse<CaseTypeListDto>.Ok(new CaseTypeListDto(types, Enum.GetValues<CatalogCaseType>().Length - rows.Count));
    }

    public ApiResponse<CaseDictionaryDto> GetDictionary() => ApiResponse<CaseDictionaryDto>.Ok(Dictionary);

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateCaseTypeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await Repository.Track<CaseType>().SingleOrDefaultAsync(t => t.Id == id, ct) is not { } type)
        {
            return ApiResponse.Fail(CaseTypeErrorCodes.NotFound);
        }

        if (Refusal(type.Family, request) is { } code)
        {
            return ApiResponse.Fail(code);
        }

        Repository.ExpectVersion(type, request.Version);
        type.Name = request.Name.Trim();
        type.IsActive = request.IsActive;
        type.Fields = CaseDictionary.Normalize(request.Fields);
        type.RequiredFields = CaseDictionary.Normalize(request.RequiredFields);
        type.ClosureReasons = CaseDictionary.Normalize(request.ClosureReasons);
        type.Title = request.Title.Trim();
        type.Body = request.Body.ReplaceLineEndings("\n").Trim();
        return await Repository.SaveAsync(ct) switch
        {
            SaveOutcome.Saved => ApiResponse.Ok(),
            SaveOutcome.UniqueViolation => ApiResponse.Fail(CaseTypeErrorCodes.NameTaken),
            _ => ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate),
        };
    }

    public ApiResponse<ReleasePreviewDto> Preview(PreviewReleaseRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var problems = Check(request.Title, request.Body, request.Fields, request.RequiredFields);
        if (problems.Any(p => p.Kind == TemplateProblemKind.UnbalancedBrackets))
        {
            return ApiResponse<ReleasePreviewDto>.Ok(new ReleasePreviewDto(null, null, problems));
        }

        var person = PersonValues.Example(request.Family, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        return ApiResponse<ReleasePreviewDto>.Ok(new ReleasePreviewDto(
            Compose(request, person.Only(request.Fields)), Compose(request, person.Only(request.RequiredFields)), problems));
    }

    public async Task<ApiResponse> AddMissingAsync(CancellationToken ct)
    {
        var establishment = await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(e => e.Type)
            .SingleAsync(ct);
        var present = await Repository.Query<CaseType>().Select(t => t.CatalogType).ToListAsync(ct);
        Repository.AddRange(DefaultCaseTypes.All(establishment).Where(t => !present.Contains(t.CatalogType)));
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CaseTypeErrorCodes.NameTaken);
    }

    private static string? Refusal(CaseFamily family, UpdateCaseTypeRequest request)
    {
        if (request.Fields.Any(f => !CaseDictionary.Allows(family, f)) || request.ClosureReasons.Any(r => !CaseDictionary.Allows(family, r)))
        {
            return CaseTypeErrorCodes.FieldNotAllowed;
        }

        if (request.RequiredFields.Count == 0 || request.RequiredFields.Any(f => !request.Fields.Contains(f)))
        {
            return CaseTypeErrorCodes.RequiredFieldsInvalid;
        }

        return Check(request.Title, request.Body, request.Fields, request.RequiredFields).Count > 0 ? CaseTypeErrorCodes.TemplateInvalid : null;
    }

    private static List<TemplateProblem> Check(
        string title, string body, IReadOnlyList<DictionaryField> fields, IReadOnlyList<DictionaryField> requiredFields)
        => [.. ReleaseComposer.Check(title, fields, requiredFields).Union(ReleaseComposer.Check(body, fields, requiredFields))];

    private static ReleaseTextDto Compose(PreviewReleaseRequest request, PersonValues person)
        => new(ReleaseComposer.Compose(request.Title, person), ReleaseComposer.Compose(request.Body, person));
}
