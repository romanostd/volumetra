using System.IO.Compression;
using System.Text;

namespace Volumetra.Api.Tests;

internal static class Sinapi
{
    public static byte[] Workbook(string month = "11/2026", string firstCost = "100", string costHeader = "Custo (R$)")
    {
        var strings = new List<string>();
        string S(string column, int row, string text)
        {
            strings.Add(text);
            return $"""<c r="{column}{row}" s="1" t="s"><v>{strings.Count - 1}</v></c>""";
        }

        string Code(int row, int code) =>
            $"""<c r="B{row}" s="2"><f>HYPERLINK("#'Analítico'!"&amp;CELL("address",OFFSET(Analítico!$B$1,MATCH({code},Analítico!$B:$B,0)-1,0)),{code})</f><v>0</v></c>""";

        var rows = string.Concat(
            $"""<row r="1">{S("A", 1, "SINAPI - Sistema Nacional de Pesquisa")}</row>""",
            $"""<row r="3">{S("A", 3, "Mês de Referência:")}{S("B", 3, month)}</row>""",
            $"""<row r="4">{S("A", 4, "Data de emissão:")}{S("B", 4, "11/12/2026")}{S("E", 4, "AC")}</row>""",
            $"""<row r="9">{S("E", 9, "AC")}<c r="F9" s="1"/>{S("G", 9, "SP")}<c r="H9" s="1"/></row>""",
            $"""<row r="10">{S("A", 10, "Grupo")}{S("B", 10, "Código da\nComposição")}{S("C", 10, "Descrição")}{S("D", 10, "Unidade")}{S("E", 10, costHeader)}{S("F", 10, "%AS")}{S("G", 10, costHeader)}{S("H", 10, "%AS")}</row>""",
            $"""<row r="11">{S("A", 11, "Paredes")}{Code(11, 101)}{S("C", 11, "PAREDE INVENTADA")}{S("D", 11, "M2")}<c r="E11"><v>90</v></c><c r="F11"><v>0</v></c><c r="G11"><v>{firstCost}</v></c><c r="H11"><v>0</v></c></row>""",
            $"""<row r="12">{S("A", 12, "Portas")}{Code(12, 102)}{S("C", 12, "PORTA INVENTADA")}{S("D", 12, "UN")}<c r="E12"><v>5</v></c><c r="F12"><v>0</v></c><c r="G12"><v>0</v></c><c r="H12"><v>0</v></c></row>""");

        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        return Zip(
            ("xl/workbook.xml", $"""<workbook xmlns="{main}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Menu" sheetId="1" r:id="rId1"/><sheet name="CSD" sheetId="6" r:id="rId6"/></sheets></workbook>"""),
            ("xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Target="worksheets/sheet1.xml"/><Relationship Id="rId6" Target="worksheets/sheet6.xml"/></Relationships>"""),
            ("xl/sharedStrings.xml", $"""<sst xmlns="{main}">{string.Concat(strings.Select((text, i) => i % 2 == 0 ? $"<si><t>{text}</t></si>" : $"<si><r><t>{text[..1]}</t></r><r><t>{text[1..]}</t></r></si>"))}</sst>"""),
            ("xl/worksheets/sheet6.xml", $"""<worksheet xmlns="{main}"><sheetData>{rows}</sheetData></worksheet>"""));
    }

    public static byte[] Monthly(byte[] workbook) => Zip(
        ("SINAPI_mao_de_obra_2026_11.xlsx", [1, 2, 3]),
        ("SINAPI_Referência_2026_11.xlsx", workbook));

    public static byte[] Zip(params (string Name, string Text)[] files) =>
        Zip([.. files.Select(file => (file.Name, Encoding.UTF8.GetBytes(file.Text)))]);

    private static byte[] Zip(params (string Name, byte[] Content)[] files)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var (name, content) in files)
            {
                using var entry = zip.CreateEntry(name).Open();
                entry.Write(content);
            }
        }

        return stream.ToArray();
    }
}
