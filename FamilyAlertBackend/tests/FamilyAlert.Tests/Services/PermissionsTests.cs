using FamilyAlert.Models;

namespace FamilyAlert.Tests.Services;

public sealed class PermissionsTests
{
    [Fact]
    public void Normalize_CasePermission_AddsReadCasesOnce()
        => Permissions.Normalize([Permission.CloseCases, Permission.EditCases, Permission.CloseCases])
            .ShouldBe([Permission.ReadCases, Permission.EditCases, Permission.CloseCases]);

    [Fact]
    public void Normalize_AdministerAlone_GivesNoAccessToCases()
        => Permissions.Normalize([Permission.Administer]).ShouldBe([Permission.Administer]);

    [Theory]
    [InlineData("6 99 99 99 99", "+237699999999")]
    [InlineData("00237 699-99-99-99", "+237699999999")]
    [InlineData("+33 6 12 34 56 78", "+33612345678")]
    [InlineData("12", null)]
    [InlineData("399999999", null)]
    [InlineData("+0123456789", null)]
    public void NormalizePhone_ReturnsInternationalFormat(string value, string? expected)
        => PhoneNumbers.Normalize(value).ShouldBe(expected);
}
