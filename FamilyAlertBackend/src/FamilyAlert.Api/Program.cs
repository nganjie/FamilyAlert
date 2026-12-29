using FamilyAlert.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFamilyAlert(builder.Configuration, builder.Environment);

var app = builder.Build();
if (SuperAdminCommand.IsRequested(args))
{
    return await app.RunSuperAdminCommandAsync(args);
}

app.UseFamilyAlert();
await app.MigrateDatabaseAsync();
await app.RunAsync();
return 0;
