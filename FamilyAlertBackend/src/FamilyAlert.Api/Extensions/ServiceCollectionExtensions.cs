using FamilyAlert.Api.Services;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Extensions;

public static class ServiceCollectionExtensions
{
    private const string DevelopmentSite = "http://localhost:4200";

    public static IServiceCollection AddFamilyAlert(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentContext, CurrentContext>();

        services.AddDataAccess(configuration);
        services.AddWebApi(environment);

        // Services métier : une ligne par interface.
        services.AddScoped<IHealthService, HealthService>();
        return services;
    }

    private static void AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Default), "ConnectionStrings:Default est obligatoire (voir README.md).")
            .ValidateOnStart();

        services.AddDbContext<FamilyAlertDataContext>((provider, options) => options
            .UseNpgsql(
                provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default,
                npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 3))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IRepository, Repository>();
        services.AddHealthChecks().AddDbContextCheck<FamilyAlertDataContext>();
    }

    private static void AddWebApi(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddControllers()
            .AddJsonOptions(o =>
            {
                JsonDefaults.Apply(o.JsonSerializerOptions);

                // Sans cela, une requête mal formée révèle les noms de types internes.
                o.AllowInputFormatterExceptionMessages = false;
            })
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = InvalidRequest);
        services.ConfigureHttpJsonOptions(o => JsonDefaults.Apply(o.SerializerOptions));

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        if (environment.IsDevelopment())
        {
            services.AddOpenApi();
            services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(DevelopmentSite).AllowAnyHeader().AllowAnyMethod()));
        }
    }

    private static BadRequestObjectResult InvalidRequest(ActionContext context)
    {
        var details = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(error => error.ErrorMessage).ToArray());
        return new BadRequestObjectResult(ApiResponse.Fail(CommonErrorCodes.InvalidRequest, details));
    }
}
