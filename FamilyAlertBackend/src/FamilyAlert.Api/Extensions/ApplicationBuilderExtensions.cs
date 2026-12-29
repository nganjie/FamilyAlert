using FamilyAlert.Models;

namespace FamilyAlert.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseFamilyAlert(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler();
        app.UseCors();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        // Les réponses portent des données personnelles : rien ne doit rester dans le cache d'un ordinateur partagé.
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.CacheControl = "no-store";

            // L'API a sa propre adresse : ses réponses ne sont ni des pages, ni des résultats de recherche.
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            headers["X-Robots-Tag"] = "noindex";
            return next(context);
        });
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapFallback("/api/{**path}", () => Results.Json(
            ApiResponse.Fail(CommonErrorCodes.RouteNotFound), statusCode: StatusCodes.Status404NotFound)).AllowAnonymous();
        return app;
    }
}
