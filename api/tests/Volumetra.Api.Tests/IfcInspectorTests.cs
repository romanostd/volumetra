using System.Text;
using Volumetra.Models.Ifc;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class IfcInspectorTests
{
    private static Task<IfcInspection> Inspect(byte[] ifc, long maxBytes = 1_000_000) =>
        IfcInspector.InspectAsync(new MemoryStream(ifc), maxBytes, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Real_file_is_accepted_with_its_schema_and_size()
    {
        var inspection = await Inspect(Ifcs.Sample);

        Assert.Null(inspection.Rejection);
        Assert.Equal("IFC4", inspection.Schema);
        Assert.Equal(Ifcs.Sample.Length, inspection.Size);
        Assert.Equal(64, inspection.Hash.Length);
    }

    [Fact]
    public async Task Other_formats_are_not_ifc()
    {
        Assert.Equal(IfcRejection.NotIfc, (await Inspect("PK\u0003\u0004 (( um zip"u8.ToArray())).Rejection);
        Assert.Equal(IfcRejection.NotIfc, (await Inspect([])).Rejection);
    }

    [Fact]
    public async Task Unknown_schema_is_refused() =>
        Assert.Equal(IfcRejection.UnsupportedSchema, (await Inspect(Ifcs.With("", "AUTOMOTIVE_DESIGN"))).Rejection);

    [Fact]
    public async Task File_cut_in_half_is_truncated() =>
        Assert.Equal(
            IfcRejection.Truncated,
            (await Inspect(Encoding.UTF8.GetBytes("ISO-10303-21;\nFILE_SCHEMA(('IFC4'));\nDATA;\n#1=IFCWALL('a',$"))).Rejection);

    [Theory]
    [InlineData("#1=IFCWALL('a',$;")]
    [InlineData("#1=IFCWALL('a',$));")]
    public async Task Unbalanced_parenthesis_is_refused_with_its_line(string statement)
    {
        var inspection = await Inspect(Ifcs.With(statement));

        Assert.Equal(IfcRejection.Malformed, inspection.Rejection);
        Assert.Equal(8, inspection.Line);
    }

    [Theory]
    [InlineData("#1=IFCWALL('it''s; ) here',$);")]
    [InlineData("/* it's ( a comment; */ #1=IFCWALL('a',$);")]
    [InlineData("/*/ still ( a comment */ #1=IFCWALL('a',$);")]
    public async Task Punctuation_inside_text_and_comments_does_not_count(string statement) =>
        Assert.Null((await Inspect(Ifcs.With(statement))).Rejection);

    [Fact]
    public async Task Size_is_checked_while_reading() =>
        Assert.Equal(IfcRejection.TooLarge, (await Inspect(Ifcs.Sample, maxBytes: 1000)).Rejection);
}
