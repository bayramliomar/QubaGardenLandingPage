using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Security;

/// <summary>Dəyərlər təsadüfidir, ona görə duzsuz SHA-256 kifayətdir: təxmin ediləcək zəif söz yoxdur.</summary>
internal sealed class SecretTokens : ISecretTokens
{
    private const int RecoveryBytes = 10;

    public string CreateToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public string CreateRecoveryCode()
    {
        var code = OtpNet.Base32Encoding.ToString(RandomNumberGenerator.GetBytes(RecoveryBytes));
        return string.Join('-', code.Chunk(4).Select(part => new string(part)));
    }

    public string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
