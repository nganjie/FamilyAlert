using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Tests.Fixtures;

public sealed partial class FakeSmsSender : ISmsSender
{
    private readonly ConcurrentQueue<(string Phone, string Text)> messages = new();

    public bool IsAvailable { get; set; } = true;

    public bool IsBroken { get; set; }

    public Task<bool> SendAsync(string phone, string text, CancellationToken ct)
    {
        if (!IsBroken)
        {
            messages.Enqueue((phone, text));
        }

        return Task.FromResult(!IsBroken);
    }

    public IReadOnlyList<string> To(string phone) => [.. messages.Where(m => m.Phone == phone).Select(m => m.Text)];

    public string LastCode(string phone) => Code().Match(To(phone).Last(t => t.Contains("code", StringComparison.Ordinal))).Groups[1].Value;

    [GeneratedRegex("est ([0-9]{6})")]
    private static partial Regex Code();
}
