using System.Buffers.Binary;
using Volumetra.Costs;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class SinapiWorkbookTests
{
    private static ReferenceFile Read(byte[] file, string state = "SP", SinapiBasis basis = SinapiBasis.WithoutRelief) =>
        SinapiWorkbook.Read(new MemoryStream(file), state, basis);

    [Fact]
    public void Reads_the_costs_of_one_state_from_the_monthly_file()
    {
        var file = Read(Sinapi.Monthly(Sinapi.Workbook(firstCost: "748.8200000000001")));

        Assert.Equal("sinapi-sp-2026-11-sem-desoneracao", file.Reference.Id);
        Assert.Equal(("SP", "2026-11", false), (file.Reference.State, file.Reference.Month, file.Reference.IsFictional));
        Assert.Equal("Fonte: CAIXA, SINAPI, emitido em 11/12/2026", file.Reference.Credit);
        Assert.Equal(
            [new("101", "PAREDE INVENTADA", "m²", 748.82m), new Composition("102", "PORTA INVENTADA", "un", null)],
            file.Compositions);
    }

    [Fact]
    public void Inputs_of_nested_compositions_are_added_up()
    {
        var inputs = new PriceTable(Read(Sinapi.Workbook())).InputsOf("101");

        Assert.Equal(
            [new(new("1", "BLOCO INVENTADO", "un", InputKind.Material), 13m), new(new("2", "PEDREIRO INVENTADO", "H", InputKind.Labor), 0.6m)],
            inputs);
    }

    [Fact]
    public void Input_without_price_is_not_in_the_price_sheet_and_has_no_classification()
    {
        var input = Assert.Single(new PriceTable(Read(Sinapi.Workbook())).InputsOf("102")!);

        Assert.Equal(new("3", "PORTA SEM PREÇO INVENTADA", "un", InputKind.Unclassified), input.Input);
    }

    [Fact]
    public void Costs_are_still_read_when_the_breakdown_is_not_understood()
    {
        var file = Read(Sinapi.Workbook(coefficient: "abc"));

        Assert.Equal(2, file.Compositions.Count);
        Assert.Null(file.Breakdown);
    }

    [Fact]
    public void Each_state_has_its_own_costs() => Assert.Equal(90m, Read(Sinapi.Workbook(), "AC").Compositions[0].UnitCost);

    [Fact]
    public void Anything_else_is_refused()
    {
        Refused(() => Read("texto"u8.ToArray()));
        Refused(() => Read(Sinapi.Zip(("leia-me.txt", "nada"))));
        Refused(() => Read(Sinapi.Workbook(), "XX"));
        Refused(() => Read(Sinapi.Workbook(), basis: SinapiBasis.WithRelief));
        Refused(() => Read(Sinapi.Workbook(month: "novembro")));
        Refused(() => Read(Sinapi.Workbook(firstCost: "abc")));
        Refused(() => Read(Sinapi.Workbook(costHeader: "Preço")));
        Refused(() => Read(Sinapi.Zip(("xl/workbook.xml", "<quebrado"))));
    }

    [Fact]
    public void File_that_expands_beyond_what_it_declares_is_refused()
    {
        var zip = Sinapi.Zip(("xl/workbook.xml", $"<workbook>{new string(' ', 5_000_000)}</workbook>"));
        var entry = zip.AsSpan().LastIndexOf("PK\u0001\u0002"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(zip.AsSpan(entry + 24), 10);

        Refused(() => Read(zip));
    }

    private static void Refused(Action read) => Assert.Throws<InvalidDataException>(read);
}
