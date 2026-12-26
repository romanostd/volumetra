using Npgsql;

namespace Volumetra.Api;

internal static class DatabaseFailure
{
    /// <summary>Banco fora do ar é 503: o site sabe que vale tentar de novo.</summary>
    public static int StatusCode(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is NpgsqlException { IsTransient: true })
            {
                return StatusCodes.Status503ServiceUnavailable;
            }
        }

        return StatusCodes.Status500InternalServerError;
    }
}
