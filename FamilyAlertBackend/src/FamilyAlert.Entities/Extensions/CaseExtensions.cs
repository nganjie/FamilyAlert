using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Extensions;

/// <summary>Un dossier avec ce qu'il faut pour composer son avis.</summary>
public sealed record CaseSheet(
    Guid Id,
    string Reference,
    CaseSheetTypeDto Type,
    string TitleTemplate,
    string BodyTemplate,
    PersonInfoDto Person,
    string? AdjustedTitle,
    string? AdjustedBody,
    string? AdjustedFrom,
    DateTimeOffset CreatedAt,
    Guid? CreatedBy,
    DateTimeOffset UpdatedAt,
    uint Version);

public static class CaseExtensions
{
    public static Expression<Func<Case, CaseListItemDto>> ToListItem { get; } = c => new CaseListItemDto(
        c.Id,
        c.Reference,
        c.CaseType.Name,
        c.CaseType.Family,
        c.Releases.Where(v => v.Number == c.VersionCount && v.Status != ReleaseStatus.Recalled)
            .Select(v => (ReleaseStatus?)v.Status).FirstOrDefault() ?? ReleaseStatus.Draft,
        c.FullName,
        c.Nickname,
        c.Sex,
        c.AgeFrom,
        c.AgeTo,
        c.IsAgeEstimated,
        c.UpdatedAt);

    public static Expression<Func<Case, CaseSheet>> ToSheet { get; } = c => new CaseSheet(
        c.Id,
        c.Reference,
        new CaseSheetTypeDto(c.CaseTypeId, c.CaseType.Name, c.CaseType.Family, c.CaseType.Fields, c.CaseType.RequiredFields),
        c.CaseType.Title,
        c.CaseType.Body,
        new PersonInfoDto
        {
            FullName = c.FullName,
            Nickname = c.Nickname,
            Sex = c.Sex,
            AgeFrom = c.AgeFrom,
            AgeTo = c.AgeTo,
            IsAgeEstimated = c.IsAgeEstimated,
            BirthDate = c.BirthDate,
            Origin = c.Origin,
            AdmissionDate = c.AdmissionDate,
            CareEndDate = c.CareEndDate,
            DeathOrDepositDate = c.DeathOrDepositDate,
            IsDeposit = c.IsDeposit,
            DispositionDeadline = c.DispositionDeadline,
            Circumstance = c.Circumstance,
            DescriptiveSigns = c.DescriptiveSigns,
            CompanionPresent = c.CompanionPresent,
            DepositingAuthority = c.DepositingAuthority,
            OriginService = c.OriginService,
            InformationSource = c.InformationSource,
            InternalNotes = c.InternalNotes,
        },
        c.AdjustedTitle,
        c.AdjustedBody,
        c.AdjustedFrom,
        c.CreatedAt,
        c.CreatedBy,
        c.UpdatedAt,
        c.Version);

    public static IQueryable<Case> Search(this IQueryable<Case> query, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return query;
        }

        var pattern = SearchPattern.Contains(text);
        return query.Where(c =>
            EF.Functions.ILike(c.Reference, pattern, SearchPattern.Escape)
            || EF.Functions.ILike(c.FullName!, pattern, SearchPattern.Escape)
            || EF.Functions.ILike(c.Nickname!, pattern, SearchPattern.Escape));
    }

    public static IQueryable<Case> InStatus(this IQueryable<Case> query, ReleaseStatus? status) => status switch
    {
        null => query,
        ReleaseStatus.Draft => query.Where(c => !c.Releases.Any(v => v.Number == c.VersionCount && v.Status != ReleaseStatus.Recalled)),
        _ => query.Where(c => c.Releases.Any(v => v.Number == c.VersionCount && v.Status == status)),
    };

    public static IQueryable<Case> LatestFirst(this IQueryable<Case> query) => query.OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id);
}
