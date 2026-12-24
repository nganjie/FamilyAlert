using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Services;

public sealed class EntityBaseTests
{
    [Fact]
    public void Id_NewEntity_IsUuidVersion7()
    {
        var note = new TestNote { Reference = "A" };

        note.Id.ShouldNotBe(Guid.Empty);
        note.Id.Version.ShouldBe(7);
    }
}
