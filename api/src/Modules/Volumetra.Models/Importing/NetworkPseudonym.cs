using System.Security.Cryptography;
using System.Text;

namespace Volumetra.Models.Importing;

internal sealed class NetworkPseudonym(string secret)
{
    public const int Length = 64;

    private readonly byte[] _key = HKDF.DeriveKey(
        HashAlgorithmName.SHA256,
        Encoding.UTF8.GetBytes(secret),
        HMACSHA256.HashSizeInBytes,
        info: "volumetra client network"u8.ToArray());

    public string? Of(string? network) => network is null
        ? null
        : Convert.ToHexStringLower(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(network)));
}
