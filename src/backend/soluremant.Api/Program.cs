using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using soluremant.Api.Endpoints;
using soluremant.Api.Security;
using soluremant.Domain.Common;
using soluremant.Infrastructure;
using soluremant.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddInfrastructure(builder.Configuration);
}
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "https://localhost:5173"];
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    });
});

var authMode = builder.Configuration["Authentication:Mode"];
if (builder.Environment.IsEnvironment("Testing") || string.Equals(authMode, "DevelopmentBypass", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddAuthentication(DevelopmentAuthHandler.SchemeName)
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, DevelopmentAuthHandler>(DevelopmentAuthHandler.SchemeName, _ => { });
}
else
{
    var authority = builder.Configuration["Authentication:Authority"] ?? "http://localhost:8080/realms/soluremant";
    var audience = builder.Configuration["Authentication:Audience"] ?? "soluremant-api";
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = authority;
            options.Audience = audience;
            options.RequireHttpsMetadata = builder.Environment.IsProduction();
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = true,
                ValidateIssuer = true,
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = "preferred_username"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    if (context.Principal?.Identity is not ClaimsIdentity identity) return Task.CompletedTask;
                    AddKeycloakRoles(identity, "realm_access");
                    AddKeycloakRoles(identity, "resource_access");
                    return Task.CompletedTask;
                }
            };
        });
}

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthConstants.CanView, policy => policy.RequireRole(AuthConstants.Administrator, AuthConstants.Manager, AuthConstants.Viewer));
    options.AddPolicy(AuthConstants.CanManage, policy => policy.RequireRole(AuthConstants.Administrator, AuthConstants.Manager));
    options.AddPolicy(AuthConstants.CanAdminister, policy => policy.RequireRole(AuthConstants.Administrator));
});

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var status = exception is DomainException ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = exception is DomainException ? "Regla de negocio invalida" : "Error inesperado",
            Detail = exception is DomainException ? exception.Message : "Ocurrio un error procesando la solicitud."
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/openapi/v1.json")).AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" })).AllowAnonymous();
app.MapCatalogEndpoints();
app.MapEstimateEndpoints();

await InitializeDatabaseAsync(app);

if (args.Contains("--migrate-only", StringComparer.OrdinalIgnoreCase))
{
    return;
}

app.Run();

static void AddKeycloakRoles(ClaimsIdentity identity, string claimName)
{
    foreach (var claim in identity.FindAll(claimName).ToList())
    {
        try
        {
            using var document = JsonDocument.Parse(claim.Value);
            if (document.RootElement.TryGetProperty("roles", out var roles))
            {
                foreach (var role in roles.EnumerateArray())
                    if (role.GetString() is { Length: > 0 } roleName)
                        identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
            }
            else
            {
                foreach (var client in document.RootElement.EnumerateObject())
                {
                    if (!client.Value.TryGetProperty("roles", out var clientRoles)) continue;
                    foreach (var role in clientRoles.EnumerateArray())
                        if (role.GetString() is { Length: > 0 } roleName)
                            identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed role claims; token validation has already succeeded.
        }
    }
}

static async Task InitializeDatabaseAsync(WebApplication app)
{
    var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", app.Environment.IsDevelopment());
    if (!autoMigrate) return;

    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SoluremantDbContext>();
    await db.Database.MigrateAsync();

    if (app.Configuration.GetValue("Database:SeedDevelopmentData", app.Environment.IsDevelopment()))
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>();
        await seeder.SeedAsync(CancellationToken.None);
    }
}

public partial class Program;
