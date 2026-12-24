namespace FamilyAlert.Models;

public enum HealthState
{
    Healthy,
    Unhealthy,
}

public sealed record HealthDto(HealthState Status, bool Database);
