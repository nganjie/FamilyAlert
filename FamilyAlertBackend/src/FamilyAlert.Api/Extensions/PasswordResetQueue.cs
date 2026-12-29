using System.Threading.Channels;
using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Extensions;

/// <summary>
/// Demandes « mot de passe oublié ». Elles sont traitées après la réponse : sa durée ne révèle donc pas si l'adresse a un compte.
/// </summary>
public sealed class PasswordResetQueue
{
    private readonly Channel<string> channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Enqueue(string address) => channel.Writer.TryWrite(address);

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) => channel.Reader.ReadAllAsync(ct);
}

public sealed partial class PasswordResetWorker(
    PasswordResetQueue queue, IServiceScopeFactory scopes, ILogger<PasswordResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var address in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IPasswordService>().SendLinkAsync(address, stoppingToken);
            }
#pragma warning disable CA1031 // Une demande en échec ne doit pas arrêter les suivantes.
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailure(logger, ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Password reset request failed")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
