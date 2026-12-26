using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

var builder = WebApplication.CreateBuilder(args);

var modelPath = Path.GetFullPath(
    builder.Configuration["Model:Path"]
        ?? throw new InvalidOperationException("Configure Model:Path com o caminho do IFC."),
    builder.Environment.ContentRootPath);

builder.Services.AddProblemDetails();
builder.Services
    .AddModelsModule(modelPath)
    .AddTakeoffModule()
    .AddCostsModule()
    .AddBudgetsModule();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapModelsModule();

app.Run();
