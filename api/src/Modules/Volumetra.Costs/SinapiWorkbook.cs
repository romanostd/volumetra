using System.IO.Compression;
using System.Text.Json.Serialization;
using System.Xml;

namespace Volumetra.Costs;

[JsonConverter(typeof(JsonStringEnumConverter<SinapiBasis>))]
public enum SinapiBasis
{
    WithoutRelief,

    WithRelief,

    WithoutCharges,
}

internal static class SinapiWorkbook
{
    public static ReferenceFile Read(Stream file, string state, SinapiBasis basis) => Open(file, workbook =>
    {
        var sheet = SinapiCostSheet.Read(workbook, basis, state);
        return SinapiReference.FileOf(Catalogue(workbook, sheet, basis), new(state, basis, sheet.CostsIn(state)));
    });

    public static SinapiMonth ReadMonth(Stream file) => Open(file, workbook =>
    {
        const SinapiBasis main = SinapiBasis.WithoutRelief;
        var sheet = SinapiCostSheet.Read(workbook, main);
        var catalogue = Catalogue(workbook, sheet, main);
        var prices = sheet.States.Select(state => new SinapiPrices(state, main, sheet.CostsIn(state))).ToList();
        foreach (var basis in Enum.GetValues<SinapiBasis>().Where(basis => basis != main))
        {
            prices.AddRange(InOrderOf(catalogue, SinapiCostSheet.Read(workbook, basis), basis));
        }

        return new SinapiMonth(catalogue, prices);
    });

    private static SinapiCatalogue Catalogue(Spreadsheet workbook, SinapiCostSheet sheet, SinapiBasis basis) => new(
        sheet.Month, sheet.Issued, sheet.Services, SinapiBreakdown.Read(workbook, SinapiCostSheet.InputsSheetOf(basis)));

    private static List<SinapiPrices> InOrderOf(SinapiCatalogue catalogue, SinapiCostSheet sheet, SinapiBasis basis)
    {
        var rows = sheet.Services.Index().ToDictionary(row => row.Item.Code, row => row.Index, StringComparer.Ordinal);
        var order = catalogue.Services.Select(service => rows.TryGetValue(service.Code, out var row) ? row : (int?)null).ToList();
        return [.. sheet.States.Select(state =>
        {
            var costs = sheet.CostsIn(state);
            return new SinapiPrices(state, basis, [.. order.Select(row => row is { } index ? costs[index] : null)]);
        })];
    }

    private static T Open<T>(Stream file, Func<Spreadsheet, T> read)
    {
        if (file.Length < 22)
        {
            throw new InvalidDataException("O arquivo não é um .zip.");
        }

        try
        {
            using var outer = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
            if (outer.GetEntry("xl/workbook.xml") is not null)
            {
                return read(new Spreadsheet(outer));
            }

            var workbook = outer.Entries.FirstOrDefault(entry =>
                entry.Name.StartsWith("SINAPI_Refer", StringComparison.OrdinalIgnoreCase)
                && entry.Name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException("O arquivo não traz a planilha SINAPI_Referência.");
            using var content = new MemoryStream();
            using (var part = Spreadsheet.Open(workbook))
            {
                part.CopyTo(content);
            }

            using var inner = new ZipArchive(content, ZipArchiveMode.Read);
            return read(new Spreadsheet(inner));
        }
        catch (Exception exception) when (exception is XmlException or FormatException or OverflowException)
        {
            throw new InvalidDataException("A planilha está malformada.", exception);
        }
    }
}
