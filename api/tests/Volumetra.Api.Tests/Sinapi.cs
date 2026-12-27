using System.IO.Compression;
using System.Text;

namespace Volumetra.Api.Tests;

internal static class Sinapi
{
    public static byte[] Workbook(string month = "11/2026", string firstCost = "100", string costHeader = "Custo (R$)", string coefficient = "0.5", bool allBases = false)
    {
        var strings = new List<string>();
        string S(string column, int row, string text)
        {
            strings.Add(text);
            return $"""<c r="{column}{row}" s="1" t="s"><v>{strings.Count - 1}</v></c>""";
        }

        string Code(int row, int code) =>
            $"""<c r="B{row}" s="2"><f>HYPERLINK("#'Analítico'!"&amp;CELL("address",OFFSET(Analítico!$B$1,MATCH({code},Analítico!$B:$B,0)-1,0)),{code})</f><v>0</v></c>""";

        string ServiceRow(int row, int code, string description, string unit, string first, string second) =>
            $"""<row r="{row}">{S("A", row, "Grupo inventado")}{Code(row, code)}{S("C", row, description)}{S("D", row, unit)}<c r="E{row}"><v>{first}</v></c><c r="F{row}"><v>0</v></c><c r="G{row}"><v>{second}</v></c><c r="H{row}"><v>0</v></c></row>""";

        string CostRows(string services) => string.Concat(
            $"""<row r="1">{S("A", 1, "SINAPI - Sistema Nacional de Pesquisa")}</row>""",
            $"""<row r="3">{S("A", 3, "Mês de Referência:")}{S("B", 3, month)}</row>""",
            $"""<row r="4">{S("A", 4, "Data de emissão:")}{S("B", 4, "11/12/2026")}{S("E", 4, "AC")}</row>""",
            $"""<row r="9">{S("E", 9, "AC")}<c r="F9" s="1"/>{S("G", 9, "SP")}<c r="H9" s="1"/></row>""",
            $"""<row r="10">{S("A", 10, "Grupo")}{S("B", 10, "Código da\nComposição")}{S("C", 10, "Descrição")}{S("D", 10, "Unidade")}{S("E", 10, costHeader)}{S("F", 10, "%AS")}{S("G", 10, costHeader)}{S("H", 10, "%AS")}</row>""",
            services);

        var rows = CostRows(ServiceRow(11, 101, "PAREDE INVENTADA", "M2", "90", firstCost) + ServiceRow(12, 102, "PORTA INVENTADA", "UN", "5", "0"));
        var otherRows = CostRows(ServiceRow(11, 102, "PORTA INVENTADA", "UN", "4", "3") + ServiceRow(12, 101, "PAREDE INVENTADA", "M2", "80", "70"));

        var inputs = string.Concat(
            $"""<row r="4">{S("A", 4, "Data de emissão:")}{S("B", 4, "11/12/2026")}</row>""",
            $"""<row r="10">{S("A", 10, "Classificação")}{S("B", 10, "Código do\nInsumo")}{S("C", 10, "Descrição do Insumo")}{S("D", 10, "Unidade")}</row>""",
            $"""<row r="11">{S("A", 11, "MATERIAL")}<c r="B11"><v>1</v></c>{S("C", 11, "BLOCO INVENTADO")}{S("D", 11, "UN")}</row>""",
            $"""<row r="12">{S("A", 12, "MAO DE OBRA")}<c r="B12"><v>2</v></c>{S("C", 12, "PEDREIRO INVENTADO")}{S("D", 12, "H")}</row>""");

        string PartRow(int row, int composition, string type, int code, string description, string unit, string quantity) =>
            $"""<row r="{row}">{S("A", row, "Paredes")}<c r="B{row}"><v>{composition}</v></c>{S("C", row, type)}<c r="D{row}"><v>{code}</v></c>{S("E", row, description)}{S("F", row, unit)}<c r="G{row}"><v>{quantity}</v></c></row>""";

        var parts = string.Concat(
            $"""<row r="10">{S("A", 10, "Grupo")}{S("B", 10, "Código da\nComposição")}{S("C", 10, "Tipo Item")}{S("D", 10, "Código do\nItem")}{S("E", 10, "Descrição")}{S("F", 10, "Unidade")}{S("G", 10, "Coeficiente")}{S("H", 10, "Situação")}</row>""",
            $"""<row r="11">{S("A", 11, "Paredes")}<c r="B11"><v>101</v></c>{S("E", 11, "PAREDE INVENTADA")}{S("F", 11, "M2")}{S("H", 11, "COM CUSTO")}</row>""",
            PartRow(12, 101, "INSUMO", 1, "BLOCO INVENTADO", "UN", "13"),
            PartRow(13, 101, "COMPOSICAO", 103, "PEDREIRO COM ENCARGOS", "H", coefficient),
            PartRow(14, 103, "INSUMO", 2, "PEDREIRO INVENTADO", "H", "1.2"),
            PartRow(15, 102, "INSUMO", 3, "PORTA SEM PREÇO INVENTADA", "UN", "1"));

        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        return Zip(
            ("xl/workbook.xml", $"""<workbook xmlns="{main}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Menu" sheetId="1" r:id="rId1"/><sheet name="CSD" sheetId="6" r:id="rId6"/><sheet name="ISD" sheetId="7" r:id="rId7"/><sheet name="Analítico" sheetId="8" r:id="rId8"/>{(allBases ? """<sheet name="CCD" sheetId="9" r:id="rId9"/><sheet name="CSE" sheetId="10" r:id="rId9"/>""" : "")}</sheets></workbook>"""),
            ("xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Target="worksheets/sheet1.xml"/><Relationship Id="rId6" Target="worksheets/sheet6.xml"/><Relationship Id="rId7" Target="worksheets/sheet7.xml"/><Relationship Id="rId8" Target="worksheets/sheet8.xml"/><Relationship Id="rId9" Target="worksheets/sheet9.xml"/></Relationships>"""),
            ("xl/sharedStrings.xml", $"""<sst xmlns="{main}">{string.Concat(strings.Select((text, i) => i % 2 == 0 ? $"<si><t>{text}</t></si>" : $"<si><r><t>{text[..1]}</t></r><r><t>{text[1..]}</t></r></si>"))}</sst>"""),
            ("xl/worksheets/sheet6.xml", $"""<worksheet xmlns="{main}"><sheetData>{rows}</sheetData></worksheet>"""),
            ("xl/worksheets/sheet7.xml", $"""<worksheet xmlns="{main}"><sheetData>{inputs}</sheetData></worksheet>"""),
            ("xl/worksheets/sheet8.xml", $"""<worksheet xmlns="{main}"><sheetData>{parts}</sheetData></worksheet>"""),
            ("xl/worksheets/sheet9.xml", $"""<worksheet xmlns="{main}"><sheetData>{otherRows}</sheetData></worksheet>"""));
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
