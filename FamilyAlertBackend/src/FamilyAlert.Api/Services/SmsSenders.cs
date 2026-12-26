using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Services;

/// <summary>Développement seulement : affiche le SMS, avec son code.</summary>
public sealed partial class ConsoleSmsSender(ILogger<ConsoleSmsSender> logger) : ISmsSender
{
    public bool IsAvailable => true;

    public Task<bool> SendAsync(string phone, string text, CancellationToken ct)
    {
        LogMessage(logger, phone, text);
        return Task.FromResult(true);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "SMS pour {Phone} : {Text}")]
    private static partial void LogMessage(ILogger logger, string phone, string text);
}

/// <summary>Hors développement, tant qu'aucun fournisseur n'est choisi.</summary>
public sealed class UnavailableSmsSender : ISmsSender
{
    public bool IsAvailable => false;

    public Task<bool> SendAsync(string phone, string text, CancellationToken ct) => Task.FromResult(false);
}
