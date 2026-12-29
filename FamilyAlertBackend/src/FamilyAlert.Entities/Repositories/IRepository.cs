using FamilyAlert.Entities.Data;

namespace FamilyAlert.Entities.Repositories;

/// <summary>
/// Seul accès des services aux données. Il doit rester générique : une requête propre à une entité est une extension
/// dans <c>Extensions/</c>. Règles d'usage : docs/ARCHITECTURE.md.
/// </summary>
public interface IRepository
{
    /// <summary>Lecture sans suivi, à terminer par une projection en DTO traduite en SQL.</summary>
    IQueryable<T> Query<T>()
        where T : class;

    /// <summary>Lecture d'entités à modifier.</summary>
    IQueryable<T> Track<T>()
        where T : class;

    /// <summary>
    /// Lecture sans filtre d'établissement. Réservée aux usages listés dans docs/ARCHITECTURE.md et contrôlée par
    /// un test : en ajouter un exige de modifier les deux.
    /// </summary>
    IQueryable<T> QueryAcrossEstablishments<T>()
        where T : class;

    void Add<T>(T entity)
        where T : class;

    void AddRange<T>(IEnumerable<T> entities)
        where T : class;

    void Remove<T>(T entity)
        where T : class;

    /// <summary>Vrai si l'entité suivie diffère de ce que contient la base.</summary>
    bool HasChanges<T>(T entity)
        where T : class;

    /// <summary>L'enregistrement échouera si l'entité n'est plus dans la version lue par l'appelant.</summary>
    void ExpectVersion<T>(T entity, uint version)
        where T : class, IVersioned;

    /// <summary>
    /// Enregistre tout ce qui a été préparé, avec le journal, en une transaction. À appeler une fois, à la fin de
    /// l'opération métier. Après un échec, les changements préparés sont abandonnés.
    /// </summary>
    Task<SaveOutcome> SaveAsync(CancellationToken ct);

    /// <summary>
    /// Exécute plusieurs enregistrements en tout ou rien. Tout est annulé si le bloc lève une exception ou si un
    /// <see cref="SaveAsync"/> y a échoué. Le bloc peut être rejoué après une coupure : il ne doit faire aucun appel externe.
    /// </summary>
    Task<TResult> InTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken ct);
}
