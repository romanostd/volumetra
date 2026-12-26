using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using Volumetra.Api;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

var builder = WebApplication.CreateBuilder(args);

var modelPath = Path.GetFullPath(
    builder.Configuration["Model:Path"]
        ?? throw new InvalidOperationException("Configure Model:Path com o caminho do IFC."),
    builder.Environment.ContentRootPath);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Database com o Postgres.");

builder.Services.AddProblemDetails();
// Lida já aqui: um texto malformado derruba a publicação, em vez de virar erro na primeira consulta.
builder.Services.AddNpgsqlDataSource(new NpgsqlConnectionStringBuilder(connectionString).ConnectionString);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

// Em desenvolvimento o proxy do Angular dispensa CORS, e a lista fica vazia.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(cors => cors.AddDefaultPolicy(
    policy => policy.WithOrigins(allowedOrigins).WithMethods("GET")));

builder.Services
    .AddModelsModule(modelPath)
    .AddTakeoffModule()
    .AddCostsModule()
    .AddBudgetsModule();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

// O live não toca no banco: é ele que a hospedagem chama sem parar, e o Neon precisa poder dormir.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapGet("/version", (IConfiguration configuration) => configuration["Revision"] ?? "local");
app.MapModelsModule();

app.Run();
