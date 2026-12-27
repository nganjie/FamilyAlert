using FamilyAlert.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFamilyAlert(builder.Configuration, builder.Environment);

var app = builder.Build();
app.UseFamilyAlert();
await app.MigrateDatabaseAsync();
await app.RunAsync();
