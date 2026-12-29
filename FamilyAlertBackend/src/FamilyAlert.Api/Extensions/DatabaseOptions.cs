namespace FamilyAlert.Api.Extensions;

public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    public string Default { get; init; } = string.Empty;
}
