using System.Threading.RateLimiting;
using FamilyAlert.Models;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Extensions;

/// <summary>Limite les appels publics par adresse IP.</summary>
public static class RateLimitingExtensions
{
    public const string Registration = "registration";
    public const string Authentication = "authentication";
    public const string PublicReading = "public_reading";
    public const string PublicFeedback = "public_feedback";
    public const string PublicSearch = "public_search";

    public static IServiceCollection AddRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (context, ct) => await context.HttpContext.Response.WriteAsJsonAsync(
                ApiResponse.Fail(AuthErrorCodes.TooManyRequests), JsonDefaults.Options, ct);
        });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitOptions>>((limiter, limits) =>
        {
            AddPolicy(limiter, Registration, limits.Value.RegistrationsPerHour, TimeSpan.FromHours(1));
            AddPolicy(limiter, Authentication, limits.Value.AuthenticationsPerMinute, TimeSpan.FromMinutes(1));
            AddPolicy(limiter, PublicReading, limits.Value.PublicReadsPerMinute, TimeSpan.FromMinutes(1));
            AddPolicy(limiter, PublicFeedback, limits.Value.FeedbacksPerHour, TimeSpan.FromHours(1));
            AddPolicy(limiter, PublicSearch, limits.Value.SearchesPerHour, TimeSpan.FromHours(1));
        });
        return services;
    }

    private static void AddPolicy(RateLimiterOptions limiter, string name, int permits, TimeSpan window)
        => limiter.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "inconnue",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window }));
}
