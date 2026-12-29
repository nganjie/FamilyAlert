using FamilyAlert.Models;

namespace FamilyAlert.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseFamilyAlert(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseCors();
            app.MapOpenApi().AllowAnonymous();
        }

        // Les réponses portent des données personnelles : rien ne doit rester dans le cache d'un ordinateur partagé.
        app.Use((context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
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
