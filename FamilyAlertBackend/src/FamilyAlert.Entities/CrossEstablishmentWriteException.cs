namespace FamilyAlert.Entities;

/// <summary>
/// Écriture visant un autre établissement, ou sans établissement en cours. C'est une erreur de programmation :
/// l'enregistrement est entièrement refusé.
/// </summary>
public sealed class CrossEstablishmentWriteException(string entityType)
    : InvalidOperationException($"Écriture refusée : {entityType} n'appartient pas à l'établissement en cours.");
