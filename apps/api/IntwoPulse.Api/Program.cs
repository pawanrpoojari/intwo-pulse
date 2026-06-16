using Azure.Monitor.OpenTelemetry.AspNetCore;
using Asp.Versioning.Builder;
using FluentValidation;
using IntwoPulse.Api.Authorization;
using IntwoPulse.Api.Configuration;
using IntwoPulse.Api.Endpoints;
using IntwoPulse.Api.Middleware;
using IntwoPulse.Application.Validation;
using IntwoPulse.Infrastructure;
using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

var keyVaultUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrWhiteSpace(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
}

if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddSingleton<IPostConfigureOptions<JwtBearerOptions>, JwtBearerIssuerValidatorConfigure>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("IntwoAdmin", policy =>
        policy.Requirements.Add(new IntwoAdminRequirement()));
});
builder.Services.AddScoped<IAuthorizationHandler, IntwoAdminAuthorizationHandler>();

builder.Services.AddValidatorsFromAssemblyContaining<AssignCustomerRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreatePurchaseRequisitionRequestValidator>();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddInfrastructureHealthChecks(builder.Configuration);

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new Asp.Versioning.ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new Asp.Versioning.UrlSegmentApiVersionReader();
}).AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

builder.Services.AddIntwoSwagger(builder.Configuration);

var portalOrigin = builder.Configuration["Cors:PortalOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
{
    options.AddPolicy("Portal", policy =>
        policy.WithOrigins(portalOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseIntwoSwagger(builder.Configuration);
app.UseCors("Portal");
app.UseHsts();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();

ApiVersionSet versionSet = app.NewApiVersionSet()
    .HasApiVersion(new Asp.Versioning.ApiVersion(1, 0))
    .ReportApiVersions()
    .Build();

RouteGroupBuilder api = app.MapGroup("/api/v{version:apiVersion}")
    .WithApiVersionSet(versionSet)
    .HasApiVersion(new Asp.Versioning.ApiVersion(1, 0));

api.MapGet("/status", () => Results.Ok(new
{
    service = "Intwo Pulse API",
    status = "running",
}))
.WithName("GetApiStatus");

api.MapAuthEndpoints();
api.MapAdminEndpoints();
api.MapPurchaseRequisitionEndpoints();
api.MapMetadataEndpoints();

app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false,
});

app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/startup");

app.Run();

public partial class Program;
