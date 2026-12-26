using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using Volumetra.Api;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

// Usado para gerar os exemplos do site e para conferir a imagem, sem servidor nem banco.
if (args is ["read-elements", var ifcPath])
{
    await using var output = Console.OpenStandardOutput();
    await ModelsModule.WriteElementsAsync(ifcPath, output);
    return;
}

var builder = WebApplication.CreateBuilder(args);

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
    .AddModelsModule()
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

app.Run();
