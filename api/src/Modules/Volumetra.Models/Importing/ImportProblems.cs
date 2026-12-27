using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal static class ImportProblems
{
    public static ProblemHttpResult NotGzip() =>
        Problem(StatusCodes.Status400BadRequest, "not-gzip", "Envie o IFC compactado em gzip");

    public static ProblemHttpResult VisitorLimitReached() =>
        Problem(StatusCodes.Status429TooManyRequests, "visitor-limit", "Você já usou os envios das últimas 24 horas");

    public static ProblemHttpResult NetworkLimitReached() =>
        Problem(StatusCodes.Status429TooManyRequests, "network-limit", "Sua rede já usou os envios das últimas 24 horas");

    public static ProblemHttpResult DailyLimitReached() =>
        Problem(StatusCodes.Status429TooManyRequests, "daily-limit", "O site atingiu o limite diário de envios");

    public static ProblemHttpResult StorageFull() =>
        Problem(StatusCodes.Status429TooManyRequests, "storage-full", "O espaço para projetos do site acabou");

    public static ProblemHttpResult Rejected(IfcRejection rejection, int? line = null) => rejection switch
    {
        IfcRejection.TooLarge =>
            Problem(StatusCodes.Status413PayloadTooLarge, "too-large", "O arquivo passa do limite"),
        IfcRejection.NotIfc =>
            Problem(StatusCodes.Status422UnprocessableEntity, "not-ifc", "O arquivo não é um IFC"),
        IfcRejection.UnsupportedSchema =>
            Problem(StatusCodes.Status422UnprocessableEntity, "unsupported-schema", "Só são aceitos IFC2x3, IFC4 e IFC4.3"),
        IfcRejection.Malformed =>
            Problem(StatusCodes.Status422UnprocessableEntity, "malformed", $"O IFC tem um erro de escrita na linha {line}", line),
        IfcRejection.Truncated =>
            Problem(StatusCodes.Status422UnprocessableEntity, "truncated", "O IFC está incompleto"),
        _ => throw new ArgumentOutOfRangeException(nameof(rejection), rejection, null),
    };

    private static ProblemHttpResult Problem(int status, string code, string title, int? line = null)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        if (line is not null)
        {
            extensions["line"] = line;
        }

        return TypedResults.Problem(statusCode: status, title: title, extensions: extensions);
    }
}
