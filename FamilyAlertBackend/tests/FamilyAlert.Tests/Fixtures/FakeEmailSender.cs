using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Tests.Fixtures;

public sealed partial class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> messages = new();

    public bool IsBroken { get; set; }

    /// <summary>Une seule adresse en panne.</summary>
    public string? BrokenAddress { get; set; }

    public Task<bool> SendAsync(EmailMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);
        var isSent = !IsBroken && message.To != BrokenAddress;
        if (isSent)
        {
            messages.Enqueue(message);
        }

        return Task.FromResult(isSent);
    }

    public IReadOnlyList<EmailMessage> To(string address) => [.. messages.Where(m => m.To == address)];

    public string LastCode(string address) => Code().Match(To(address)[^1].Body).Groups[1].Value;

    public string LastLinkToken(string address) => Link().Match(To(address)[^1].Body).Groups[1].Value;

    [GeneratedRegex("est : ([0-9]{6})")]
    private static partial Regex Code();

    [GeneratedRegex("#([0-9a-f]{64})")]
    private static partial Regex Link();
}
