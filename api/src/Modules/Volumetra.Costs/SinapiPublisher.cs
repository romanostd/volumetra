using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Volumetra.Common;

namespace Volumetra.Costs;

internal sealed class SinapiPublisher(
    SinapiMonths months, CostTelemetry telemetry, HeavyWork heavyWork, IOptions<CostOptions> options)
{
    public bool IsPublisher(Guid visitor) =>
        options.Value.Publisher.Equals(
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(visitor.ToString()))),
            StringComparison.OrdinalIgnoreCase);

    public Task<PublishedMonth> PublishAsync(Stream file, long bytes, CancellationToken cancellation) =>
        heavyWork.RunAsync(
            async () =>
            {
                var month = await Task.Run(
                    () => telemetry.Reading(bytes, () => SinapiWorkbook.ReadMonth(file)), cancellation);
                await months.SaveAsync(month, cancellation);
                return new PublishedMonth(month.Catalogue.Month, month.Catalogue.Services.Count, month.Prices.Count);
            },
            cancellation);
}
