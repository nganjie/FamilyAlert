using FamilyAlert.Entities.Data;

namespace FamilyAlert.Tests.Fixtures;

public sealed class TestCurrentContext(Guid? establishmentId) : ICurrentContext
{
    public Guid? EstablishmentId => establishmentId;

    public Guid? ActorId { get; init; } = Guid.CreateVersion7();

    public ActorType ActorType { get; init; } = ActorType.User;
}
