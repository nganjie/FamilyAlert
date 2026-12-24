using System.Security.Claims;
using FamilyAlert.Api.Services;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FamilyAlert.Api.Extensions;

public static class AuthenticationExtensions
{
    /// <summary>Toute route exige une connexion, sauf si elle déclare le contraire par <c>[AllowAnonymous]</c>.</summary>
    public static IServiceCollection AddAccessControl(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearer, jwt, clock) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    IssuerSigningKey = SessionService.SigningKey(jwt.Value),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    LifetimeValidator = (_, expires, _, _) => expires > clock.GetUtcNow().UtcDateTime,
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = RestoreSessionAsync,
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return WriteAsync(context.HttpContext, StatusCodes.Status401Unauthorized, AuthErrorCodes.Unauthenticated);
                    },
                    OnForbidden = context =>
                        WriteAsync(context.HttpContext, StatusCodes.Status403Forbidden, AuthErrorCodes.Forbidden),
                };
            });

        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddScoped<IAuthorizationHandler, SuperAdminHandler>();
        services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }

    private static async Task RestoreSessionAsync(TokenValidatedContext context)
    {
        var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionService>();
        if (!Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var accountId)
            || !Guid.TryParse(context.Principal?.FindFirstValue(SessionService.SessionClaim), out var sessionId)
            || !await sessions.RestoreAsync(accountId, sessionId, context.HttpContext.RequestAborted))
        {
            context.Fail("Session finie.");
        }
    }

    private static Task WriteAsync(HttpContext context, int status, string code)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(ApiResponse.Fail(code), JsonDefaults.Options, context.RequestAborted);
    }
}
