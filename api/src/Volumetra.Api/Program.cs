using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using Volumetra.Api;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

// Usados para gerar os exemplos do site e para conferir a imagem, sem servidor nem banco.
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

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Database com o Postgres.");

builder.Services.AddProblemDetails();
// Por padrão o .NET também aceita número entre aspas, e o contrato diria "número ou texto" em todo lugar.
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddOpenApi();
// Lida já aqui: um texto malformado derruba a publicação, em vez de virar erro na primeira consulta.
builder.Services.AddNpgsqlDataSource(new NpgsqlConnectionStringBuilder(connectionString).ConnectionString);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

// Em desenvolvimento o proxy do Angular dispensa CORS, e a lista fica vazia.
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

// O live não toca no banco: é ele que a hospedagem chama sem parar, e o Neon precisa poder dormir.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapGet("/version", (IConfiguration configuration) => configuration["Revision"] ?? "local").ExcludeFromDescription();
app.MapOpenApi();
app.MapModelsModule();
app.MapTakeoffModule();
app.MapCostsModule();
app.MapBudgetsModule();

app.Run();
