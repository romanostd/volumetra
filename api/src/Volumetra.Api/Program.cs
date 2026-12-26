using Volumetra.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

var modelPath = Path.GetFullPath(
    app.Configuration["Model:Path"]
        ?? throw new InvalidOperationException("Configure Model:Path com o caminho do IFC."),
    app.Environment.ContentRootPath);

// Lê o IFC na subida: um arquivo inválido derruba a API aqui, não no primeiro clique.
// GlobalId diferencia maiúsculas de minúsculas.
var elements = IfcElementReader.Read(modelPath)
    .ToDictionary(element => element.GlobalId, StringComparer.Ordinal);

// O navegador recebe o mesmo arquivo que a API leu.
app.MapGet("/api/model", () => Results.File(modelPath, "application/x-step"));

app.MapGet("/api/elements", () => elements.Values);

app.MapGet("/api/elements/{globalId}", (string globalId) =>
    elements.TryGetValue(globalId, out var element)
        ? Results.Ok(element)
        : Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Elemento não encontrado",
            detail: $"O modelo não tem um elemento com o GlobalId {globalId}."));

app.Run();
