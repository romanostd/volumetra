using System.Net;
using Microsoft.Extensions.Options;

namespace Volumetra.Costs;

internal sealed class SinapiDownloads(HttpClient http, IOptions<CostOptions> options)
{
    private const string MonthPlaceholder = "{month}";

    public bool IsEnabled => options.Value.SinapiUrl.Length > 0;

    public async Task<Stream?> FindAsync(string month, CancellationToken cancellation)
    {
        var url = options.Value.SinapiUrl.Replace(MonthPlaceholder, month, StringComparison.Ordinal);
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var file = new FileStream(
            Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);
        try
        {
            await response.Content.CopyToAsync(file, cancellation);
            file.Position = 0;
            return file;
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
    }
}
