using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>API complète en mémoire, hors développement, avec une horloge réglable et les contrôleurs fictifs du projet de tests.</summary>
public sealed class ApiFactory(string connectionString, params (string Key, string Value)[] settings) : WebApplicationFactory<Program>
{
    public const string SigningKey = "cle-de-test-sans-valeur-de-32-caracteres";

    public FakeEmailSender Emails { get; } = new();

    public FakeSmsSender Sms { get; } = new();

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Site:BaseUrl", "https://site.test");
        builder.UseSetting("Email:Host", "smtp.test");
        builder.UseSetting("Email:From", "ne-pas-repondre@site.test");
        builder.UseSetting("RateLimits:RegistrationsPerHour", "1000");
        builder.UseSetting("RateLimits:AuthenticationsPerMinute", "1000");
        builder.UseSetting("RateLimits:FeedbacksPerHour", "1000");
        builder.UseSetting("RateLimits:SearchesPerHour", "1000");
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));

            // Les tests envoient eux-mêmes les notifications, au moment choisi.
            services.Remove(services.Single(s => s.ImplementationType == typeof(NotificationWorker)));
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Emails));
            services.Replace(ServiceDescriptor.Singleton<ISmsSender>(Sms));
        });
    }
}
