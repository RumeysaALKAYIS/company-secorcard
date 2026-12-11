using Application;
using Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;
using NArchitecture.Core.Localization.WebApi;
using NArchitecture.Core.Mailing;
using NArchitecture.Core.Security.JWT;
using NArchitecture.Core.Security.WebApi.Swagger.Extensions;
using Persistence;
using Persistence.Seed;
using Swashbuckle.AspNetCore.SwaggerUI;
using WebAPI;
using WebAPI.Errors;
using WebAPI.Security;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Development convenience: the local database from the SECORCARD_DEV_PG environment variable when no
// connection string is configured (user-secrets or ConnectionStrings__BaseDb win). See backend/README.md.
if (
    builder.Environment.IsDevelopment()
    && string.IsNullOrEmpty(builder.Configuration.GetConnectionString(PersistenceServiceRegistration.ConnectionStringName))
    && builder.Configuration["SECORCARD_DEV_PG"] is { Length: > 0 } developmentConnectionString
)
    builder.Configuration[$"ConnectionStrings:{PersistenceServiceRegistration.ConnectionStringName}"] =
        developmentConnectionString;

builder.Services.AddControllers();
builder.Services.AddApplicationServices(
    mailSettings: builder.Configuration.GetSection("MailSettings").Get<MailSettings>() ?? new MailSettings(),
    tokenOptions: builder.Configuration.GetSection("TokenOptions").Get<TokenOptions>() ?? new TokenOptions()
);
builder.Services.AddPersistenceServices();
builder.Services.AddInfrastructureServices();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.ConfigureOptions<JwtBearerOptionsSetup>();
builder.Services.AddAuthorization();

// ProblemDetails (with correlation id) also for framework-produced errors: model binding 400,
// and empty 401/403/404 from authentication and routing (UseStatusCodePages below).
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions[ProblemDetailsMiddleware.CorrelationIdExtension] = context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Title = context.ProblemDetails.Status switch
        {
            StatusCodes.Status400BadRequest => "Gönderilen bilgiler geçersiz.",
            StatusCodes.Status401Unauthorized => "Oturum gerekli.",
            StatusCodes.Status403Forbidden => "Yetkiniz yok.",
            StatusCodes.Status404NotFound => "Bulunamadı.",
            _ => context.ProblemDetails.Title,
        };
    }
);

builder.Services.AddDistributedMemoryCache();

// CORS: only the configured origins, with credentials (the refresh cookie). No origin configured
// means no cross-origin access at all (the SPA is served same-origin / through the dev proxy).
const string webApiConfigurationSection = "WebAPIConfiguration";
WebApiConfiguration webApiConfiguration =
    builder.Configuration.GetSection(webApiConfigurationSection).Get<WebApiConfiguration>() ?? new WebApiConfiguration();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
    {
        if (webApiConfiguration.AllowedOrigins.Length > 0)
            policy.WithOrigins(webApiConfiguration.AllowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    })
);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opt =>
{
    // Plan 0001 step 5: the generated TypeScript client mirrors C# nullability (non-null = required).
    opt.SupportNonNullableReferenceTypes();
    opt.NonNullableReferenceTypesAsRequired();
    opt.AddSecurityDefinition(
        name: "Bearer",
        securityScheme: new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT Authorization header using the Bearer scheme.",
        }
    );
    opt.OperationFilter<BearerSecurityRequirementOperationFilter>();
});

WebApplication app = builder.Build();

// Plan 0001 step 5: `dotnet WebAPI.dll --export-openapi <path>` writes the OpenAPI document the
// frontend's TypeScript client is generated from, then exits. No database, no migrations, no seeder.
if (OpenApiExport.TryGetPath(args) is { } openApiPath)
{
    await OpenApiExport.WriteAsync(app.Services, openApiPath);
    return;
}

// Every environment: errors never leak internals (the starter enabled this only in Production).
app.UseMiddleware<ProblemDetailsMiddleware>();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(opt =>
    {
        opt.DocExpansion(DocExpansion.None);
    });
}

// Development only (Database:ApplyMigrationsOnStartup, review 2 N-4): creates the database if needed and
// applies pending migrations before the seeder queries it (VERIFY V-1: nArchitecture's
// UseDbMigrationApplier skips migrating when it cannot connect, i.e. when the database does not exist
// yet). Other environments migrate in a separate deployment step (docs/architecture.md).
if (app.Configuration.GetValue<bool>(PersistenceServiceRegistration.ApplyMigrationsOnStartupKey))
    await app.Services.ApplyMigrationsAsync();

// R11: demo organizations and users exist only in Development (never in other environments).
if (app.Environment.IsDevelopment())
{
    using IServiceScope scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.UseResponseLocalization();

app.MapControllers();

await app.RunAsync();

/// <summary>Entry point; public for WebApplicationFactory in Integration.Tests.</summary>
public partial class Program;
