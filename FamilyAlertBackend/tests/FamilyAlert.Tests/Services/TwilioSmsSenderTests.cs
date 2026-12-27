using System.Net;
using System.Text;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Tests.Services;

public sealed class TwilioSmsSenderTests
{
    private const string Phone = "+237600000001";
    private const string Text = "FamilyAlert : votre code est 123456 & « test ».";

    [Fact]
    public async Task Send_PostsTheMessageWithTheAccount()
    {
        using var network = new FakeNetwork(HttpStatusCode.Created);

        (await SendAsync(network)).ShouldBeTrue();

        network.Url.ShouldBe("https://api.twilio.com/2010-04-01/Accounts/AC-fictif/Messages.json");
        network.Authorization.ShouldBe($"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("AC-fictif:jeton-fictif"))}");
        var form = network.Body.Split('&').Select(p => p.Split('=')).ToDictionary(p => p[0], p => WebUtility.UrlDecode(p[1]));
        form.ShouldBe(new Dictionary<string, string> { ["To"] = Phone, ["From"] = "FamilyAlert", ["Body"] = Text }, ignoreOrder: true);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(null)]
    public async Task Send_WhenRefusedOrUnreachable_ReturnsFalseAndLogsNothingPersonal(HttpStatusCode? status)
    {
        using var network = new FakeNetwork(status);

        (await SendAsync(network)).ShouldBeFalse();

        var line = network.Lines.ShouldHaveSingleItem();
        foreach (var secret in new[] { Phone, "123456", "jeton-fictif", "AC-fictif" })
        {
            line.ShouldNotContain(secret);
        }
    }

    private static Task<bool> SendAsync(FakeNetwork network)
    {
        var options = Options.Create(new SmsOptions { AccountSid = "AC-fictif", AuthToken = "jeton-fictif", Sender = "FamilyAlert" });
        return new TwilioSmsSender(network, options, network).SendAsync(Phone, Text, TestContext.Current.CancellationToken);
    }

    /// <summary>Répond à la place de Twilio et retient ce qui est journalisé. Sans statut, le réseau est coupé.</summary>
    private sealed class FakeNetwork(HttpStatusCode? status) : HttpMessageHandler, IHttpClientFactory, ILogger<TwilioSmsSender>
    {
        public string Url { get; private set; } = string.Empty;

        public string Authorization { get; private set; } = string.Empty;

        public string Body { get; private set; } = string.Empty;

        public List<string> Lines { get; } = [];

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Lines.Add($"{formatter(state, exception)} {exception}");

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            (Url, Authorization) = (request.RequestUri!.ToString(), request.Headers.Authorization!.ToString());
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return status is { } code
                ? new HttpResponseMessage(code) { Content = new StringContent($"refus pour {Phone}") }
                : throw new HttpRequestException($"coupure pour {Phone}");
        }
    }
}
