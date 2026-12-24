using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>API complète en mémoire, hors développement, avec les contrôleurs fictifs du projet de tests.</summary>
public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.ConfigureServices(services => services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly));
    }
}
