using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace QubaGarden.Infrastructure.Persistence;

/// <summary>İxrac tokenlərinin yaradılması və hash-lənməsi.</summary>
/// <remarks>
/// Token 32 təsadüfi baytdır, ona görə duzsuz SHA-256 kifayətdir: təxmin ediləcək
/// zəif parol yoxdur və hash üzrə axtarış mümkün qalır.
/// </remarks>
internal static class ExportTokens
{
    private const int TokenBytes = 32;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static bool Matches(string hash, string candidateHash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(hash), Encoding.ASCII.GetBytes(candidateHash));
}
