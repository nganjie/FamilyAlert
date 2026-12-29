using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class PublicReleaseService(
    IRepository repository, ICurrentUserService currentUser, IPageCounter counter, TimeProvider clock)
    : BaseRepository(repository), IPublicReleaseService
{
    private const int MaxWords = 8;

    /// <summary>Un plan de site compte 50 000 adresses au plus, accueil compris.</summary>
    private const int MaxSitemapEntries = 49_999;

    public async Task<ApiResponse<PaginatedResponse<PublicReleaseListItemDto>>> SearchAsync(PublicReleaseFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var words = TextNormalizer.Simplify(filter.Q ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(MaxWords);
        var page = await Visible()
            .Matching(filter, clock.GetUtcNow())
            .WithWords(words)
            .LatestPublishedFirst()
            .Select(ReleaseExtensions.ToPublicListItem)
            .PaginateAsync(filter, ct);
        return ApiResponse<PaginatedResponse<PublicReleaseListItemDto>>.Ok(page);
    }

    public async Task<ApiResponse<PublicReleasePageDto>> GetAsync(string code, CancellationToken ct)
    {
        if (await Visible().Where(v => v.Case.PublicCode == code).Select(ReleaseExtensions.ToPublic).SingleOrDefaultAsync(ct) is { } release)
        {
            return ApiResponse<PublicReleasePageDto>.Ok(new PublicReleasePageDto(release, Contact: null));
        }

        var owner = await Repository.QueryAcrossEstablishments<Case>()
            .Where(c => c.PublicCode == code)
            .Select(c => (Guid?)c.EstablishmentId)
            .SingleOrDefaultAsync(ct);
        if (owner is null)
        {
            return ApiResponse<PublicReleasePageDto>.Fail(ReleaseErrorCodes.NotFound);
        }

        var contact = await Repository.Query<Establishment>()
            .Where(e => e.Id == owner && e.Status == EstablishmentStatus.Active)
            .Select(e => new PublicContactDto(e.Name, e.City, e.Phone))
            .SingleOrDefaultAsync(ct);
        return ApiResponse<PublicReleasePageDto>.Ok(new PublicReleasePageDto(Release: null, contact));
    }

    public async Task<ApiResponse> CountAsync(string code, PageCountKind kind, CancellationToken ct)
    {
        // Le personnel qui vérifie un avis n'est pas son public.
        if (currentUser.ActorId is null
            && await Visible().Where(v => v.Case.PublicCode == code).Select(v => new { v.EstablishmentId, v.CaseId }).SingleOrDefaultAsync(ct)
                is { } online)
        {
            await counter.AddAsync(online.EstablishmentId, online.CaseId, CameroonTime.Today(clock), kind, ct);
        }

        return ApiResponse.Ok();
    }

    public async Task<ApiResponse<IReadOnlyList<PublicEstablishmentDto>>> ListEstablishmentsAsync(CancellationToken ct)
    {
        var establishments = await Visible()
            .Select(v => new { v.Establishment.Id, v.Establishment.Name, v.Establishment.City })
            .Distinct()
            .OrderBy(e => e.Name)
            .ThenBy(e => e.Id)
            .Select(e => new PublicEstablishmentDto(e.Id, e.Name, e.City))
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<PublicEstablishmentDto>>.Ok(establishments);
    }

    public async Task<IReadOnlyList<PublicReleaseAddressDto>> ListOnlineAsync(CancellationToken ct)
        => await Visible()
            .LatestPublishedFirst()
            .Select(v => new PublicReleaseAddressDto(v.Case.PublicCode!, v.PublishedAt!.Value))
            .Take(MaxSitemapEntries)
            .ToListAsync(ct);

    private IQueryable<ReleaseVersion> Visible() => Repository.QueryAcrossEstablishments<ReleaseVersion>().VisibleToPublic();
}
