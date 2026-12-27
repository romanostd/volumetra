using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using Volumetra.Api;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

if (args is ["takeoff" or "budget", ..])
{
    await using var output = Console.OpenStandardOutput();
    await Examples.WriteAsync(args, output);
    return;
}

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Database com o Postgres.");

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddOpenApi();
builder.Services.AddNpgsqlDataSource(new NpgsqlConnectionStringBuilder(connectionString).ConnectionString);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

builder.AddTelemetry();
builder.AddRequestLimits();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("X-Visitor", "Content-Type")
    .SetPreflightMaxAge(TimeSpan.FromHours(1))));

builder.Services
    .AddModelsModule(builder.Configuration)
    .AddTakeoffModule()
    .AddCostsModule(builder.Configuration)
    .AddBudgetsModule();

var app = builder.Build();
app.UseForwardedHeaders();
app.UseExceptionHandler(new ExceptionHandlerOptions { StatusCodeSelector = DatabaseFailure.StatusCode });
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).DisableHttpMetrics();
app.MapHealthChecks("/health/ready").DisableHttpMetrics();
app.MapGet("/version", (IConfiguration configuration) => configuration["Revision"] ?? "local").ExcludeFromDescription();
app.MapOpenApi();
app.MapModelsModule();
app.MapTakeoffModule();
app.MapCostsModule();
app.MapBudgetsModule();

app.Run();
