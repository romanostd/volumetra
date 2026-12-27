using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

namespace Volumetra.Api.Tests;

internal static class Ifcs
{
    public const string WallId = "1AQAupaRP1txwK1AGiN61V";
    public const string RoofId = "2iPwJwpPDCSgMheXwk9cBT";
    public const string ChimneyId = "3Fbgsvr8nAYfGs9y5keub0";

    public const string InnerWallId = "37GxndZsXCwBzM0QrdRDLo";

    public static byte[] Sample { get; } = File.ReadAllBytes(SamplePath("building-architecture.ifc"));

    public static byte[] Structure { get; } = File.ReadAllBytes(SamplePath("building-structural.ifc"));

    public static byte[] With(string data, string schema = "IFC4") => Encoding.UTF8.GetBytes($"""
        ISO-10303-21;
        HEADER;
        FILE_DESCRIPTION((''),'2;1');
        FILE_NAME('','',(''),(''),'','','');
        FILE_SCHEMA(('{schema}'));
        ENDSEC;
        DATA;
        {data}
        ENDSEC;
        END-ISO-10303-21;
        """);

    public static byte[] Gzip(byte[] content)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
        {
            gzip.Write(content);
        }

        return output.ToArray();
    }

    private static string SamplePath(string name, [CallerFilePath] string thisFile = "") =>
        Path.GetFullPath($"../../../samples/{name}", Path.GetDirectoryName(thisFile)!);
}
