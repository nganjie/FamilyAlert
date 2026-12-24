using System.Text.Json;
using FamilyAlert.Models;

namespace FamilyAlert.Tests.Services;

public sealed class JsonDefaultsTests
{
    [Fact]
    public void Serialize_Response_UsesSnakeCaseAndEnumNames()
    {
        var json = JsonSerializer.Serialize(ApiResponse<HealthDto>.Ok(new HealthDto(HealthState.Healthy, true)), JsonDefaults.Options);

        json.ShouldBe("""{"data":{"status":"healthy","database":true},"success":true,"error_code":null}""");
    }

    [Fact]
    public void Serialize_Failure_ExposesCodeAndDetails()
    {
        var details = new Dictionary<string, string[]> { ["name"] = ["required"] };

        var json = JsonSerializer.Serialize(ApiResponse.Fail("request.invalid", details), JsonDefaults.Options);

        json.ShouldBe("""{"success":false,"error_code":"request.invalid","details":{"name":["required"]}}""");
    }
}
