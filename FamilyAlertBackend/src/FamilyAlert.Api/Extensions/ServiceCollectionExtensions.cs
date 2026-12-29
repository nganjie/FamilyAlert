using System.Text;
using FamilyAlert.Api.Services;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Identity;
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
        services.AddScoped<CurrentUserService>();
        services.AddScoped<ICurrentUserService>(p => p.GetRequiredService<CurrentUserService>());
        services.AddScoped<ICurrentContext>(p => p.GetRequiredService<CurrentUserService>());
        services.AddScoped<IEstablishmentScope>(p => p.GetRequiredService<CurrentUserService>());

        services.AddDataAccess(configuration);
        services.AddAccountOptions(configuration, environment);
        services.AddAccessControl();
        services.AddRateLimits();
        services.AddWebApi(configuration, environment);

        // Services métier : une ligne par interface.
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccountTokenService, AccountTokenService>();
        services.AddScoped<IAdministratorGuard, AdministratorGuard>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICaseService, CaseService>();
        services.AddScoped<ICaseStageService, CaseStageService>();
        services.AddScoped<ICaseTypeService, CaseTypeService>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IEstablishmentProfileService, EstablishmentProfileService>();
        services.AddScoped<IEstablishmentRegistrationService, EstablishmentRegistrationService>();
        services.AddScoped<IEstablishmentReviewService, EstablishmentReviewService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<IJournalService, JournalService>();
        services.AddScoped<IMediaContactService, MediaContactService>();
        services.AddScoped<IMatchingService, MatchingService>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IMeService, MeService>();
        services.AddScoped<INotificationSender, NotificationSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IPlatformStatisticsService, PlatformStatisticsService>();
        services.AddScoped<IPublicationSender, PublicationSender>();
        services.AddScoped<IPublicationService, PublicationService>();
        services.AddScoped<IPublicFeedbackService, PublicFeedbackService>();
        services.AddScoped<IPublicReleaseService, PublicReleaseService>();
        services.AddScoped<IPublicSearchService, PublicSearchService>();
        services.AddScoped<IReleaseReviewService, ReleaseReviewService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<ISearchMessageSender, SearchMessageSender>();
        services.AddScoped<ISearchModerationService, SearchModerationService>();
        services.AddScoped<ISearchTokenService, SearchTokenService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IStatisticsService, StatisticsService>();
        services.AddScoped<ISuperAdminService, SuperAdminService>();
        services.AddScoped<IUserService, UserService>();
        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.AddSingleton<IPasswordPolicy, PasswordPolicy>();

        services.AddSms(configuration, environment);

        services.AddSingleton<PasswordResetQueue>();
        services.AddHostedService<PasswordResetWorker>();
        services.AddSingleton<NotificationSignal>();
        services.AddHostedService<NotificationWorker>();
        services.AddHostedService<SuperAdminSeeder>();
        return services;
    }

    private static void AddAccountOptions(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                o => Encoding.UTF8.GetByteCount(o.SigningKey) >= JwtOptions.MinimumKeyBytes,
                $"Jwt:SigningKey est obligatoire, avec {JwtOptions.MinimumKeyBytes} caractères au minimum (voir README.md).")
            .ValidateOnStart();
        services.AddOptions<SiteOptions>()
            .Bind(configuration.GetSection(SiteOptions.SectionName))
            .Validate(
                o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var url)
                    && (url.Scheme == Uri.UriSchemeHttps || (environment.IsDevelopment() && url.Scheme == Uri.UriSchemeHttp)),
                "Site:BaseUrl est obligatoire et commence par https:// (voir README.md).")
            .ValidateOnStart();
        services.AddOptions<NotificationOptions>().Bind(configuration.GetSection(NotificationOptions.SectionName));
        services.AddOptions<RateLimitOptions>().Bind(configuration.GetSection(RateLimitOptions.SectionName));
        services.AddOptions<SuperAdminOptions>().Bind(configuration.GetSection(SuperAdminOptions.SectionName));

        var email = services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.SectionName));
        if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(configuration[$"{EmailOptions.SectionName}:Host"]))
        {
            services.AddScoped<IEmailSender, ConsoleEmailSender>();
            return;
        }

        email
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.Host) && !string.IsNullOrWhiteSpace(o.From),
                "Email:Host et Email:From sont obligatoires : sans e-mail, personne ne peut activer son compte (voir README.md).")
            .ValidateOnStart();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
    }

    private static void AddSms(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<SmsOptions>()
            .Bind(configuration.GetSection(SmsOptions.SectionName))
            .Validate(
                o => o.IsEmpty || o.IsComplete,
                "Sms:AccountSid, Sms:AuthToken et Sms:Sender vont ensemble : remplir les trois ou aucun (voir docs/DEPLOIEMENT.md).")
            .ValidateOnStart();

        // Seul un nom de type et un code d'erreur sont notés par TwilioSmsSender : le journal du client HTTP contiendrait l'identifiant du compte.
        services.AddHttpClient(TwilioSmsSender.ClientName, c => c.Timeout = TimeSpan.FromSeconds(15)).RemoveAllLoggers();
        var isEmpty = configuration.GetSection(SmsOptions.SectionName).Get<SmsOptions>()?.IsEmpty ?? true;
        if (!isEmpty)
        {
            services.AddSingleton<ISmsSender, TwilioSmsSender>();
        }
        else if (environment.IsDevelopment())
        {
            services.AddSingleton<ISmsSender, ConsoleSmsSender>();
        }
        else
        {
            services.AddSingleton<ISmsSender, UnavailableSmsSender>();
        }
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
        services.AddScoped<IPageCounter, PageCounterStore>();
        services.AddHealthChecks().AddDbContextCheck<FamilyAlertDataContext>();
    }

    private static void AddWebApi(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddControllers(o => o.ModelBinderProviders.Insert(0, new EnumQueryBinderProvider()))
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
        }

        // Un navigateur n'appelle l'API que depuis le site. Une adresse invalide est signalée par la validation de SiteOptions.
        var site = environment.IsDevelopment() ? DevelopmentSite : configuration[$"{SiteOptions.SectionName}:BaseUrl"];
        var origins = Uri.TryCreate(site, UriKind.Absolute, out var url) ? [url.GetLeftPart(UriPartial.Authority)] : Array.Empty<string>();
        services.AddCors(o => o.AddDefaultPolicy(
            p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().SetPreflightMaxAge(TimeSpan.FromHours(2))));
    }

    private static BadRequestObjectResult InvalidRequest(ActionContext context)
    {
        var details = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(error => error.ErrorMessage).ToArray());
        return new BadRequestObjectResult(ApiResponse.Fail(CommonErrorCodes.InvalidRequest, details));
    }
}
