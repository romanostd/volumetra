using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using Volumetra.Api;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

if (args is ["takeoff", var ifcPath])
{
    await using var output = Console.OpenStandardOutput();
    var takeoff = TakeoffCalculator.Calculate(await ModelsModule.ReadFileAsync(ifcPath));
    await JsonSerializer.SerializeAsync(output, takeoff, JsonSerializerOptions.Web);
    return;
}

if (args is ["budget", var budgetIfcPath, var choicesPath])
{
    await using var output = Console.OpenStandardOutput();
    var budget = BudgetsModule.CalculateFile(
        TakeoffCalculator.Calculate(await ModelsModule.ReadFileAsync(budgetIfcPath)),
        await File.ReadAllTextAsync(choicesPath),
        PublishedReferences.Load(PublishedReferences.DefaultDirectory));
    await JsonSerializer.SerializeAsync(output, budget, JsonSerializerOptions.Web);
    return;
}

if (args is ["project-takeoff", .. { Length: > 0 } files])
{
    await using var output = Console.OpenStandardOutput();
    var models = new List<ModelElements>();
    foreach (var file in files)
    {
        var (id, path) = file.Split('=', 2) is [var key, var value] ? (key, value) : throw new ArgumentException(file);
        models.Add(new(id, id, await ModelsModule.ReadFileAsync(path)));
    }

    await JsonSerializer.SerializeAsync(
        output, ProjectTakeoffCalculator.Calculate(models, countRepetitions: false), JsonSerializerOptions.Web);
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
app.UseExceptionHandler(new ExceptionHandlerOptions { StatusCodeSelector = DatabaseFailure.StatusCode });
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapGet("/version", (IConfiguration configuration) => configuration["Revision"] ?? "local").ExcludeFromDescription();
app.MapOpenApi();
app.MapModelsModule();
app.MapTakeoffModule();
app.MapCostsModule();
app.MapBudgetsModule();

app.Run();
