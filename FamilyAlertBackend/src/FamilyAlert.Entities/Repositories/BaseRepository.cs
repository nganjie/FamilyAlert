namespace FamilyAlert.Entities.Repositories;

/// <summary>Base des services qui lisent ou écrivent des données.</summary>
public abstract class BaseRepository(IRepository repository)
{
    protected IRepository Repository { get; } = repository;
}
