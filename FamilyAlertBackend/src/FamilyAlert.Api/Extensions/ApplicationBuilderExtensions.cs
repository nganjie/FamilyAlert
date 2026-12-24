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
            app.MapOpenApi();
        }

        app.MapControllers();
        app.MapFallback("/api/{**path}", () => Results.Json(
            ApiResponse.Fail(CommonErrorCodes.RouteNotFound), statusCode: StatusCodes.Status404NotFound));
        return app;
    }
}
