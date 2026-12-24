using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using OtpNet;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Security;

/// <summary>Google Authenticator kodları. Açar bazada şifrələnmiş saxlanılır.</summary>
internal sealed class Totp(IDataProtectionProvider dataProtection) : ITotp
{
    private const int SecretBytes = 20;

    /// <summary>Telefonun saatı bir addım (30 saniyə) irəli və ya geri ola bilər.</summary>
    private static readonly VerificationWindow Window = new(previous: 1, future: 1);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("QubaGarden.Admin.Totp.v1");

    public string CreateProtectedSecret() =>
        Convert.ToBase64String(_protector.Protect(RandomNumberGenerator.GetBytes(SecretBytes)));

    public string Reveal(string protectedSecret) => Base32Encoding.ToString(Unprotect(protectedSecret));

    public long? Verify(string protectedSecret, string code, long lastStep, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(code);

        var digits = code.Replace(" ", string.Empty, StringComparison.Ordinal);
        var valid = new OtpNet.Totp(Unprotect(protectedSecret)).VerifyTotp(now.UtcDateTime, digits, out var step, Window);

        return valid && step > lastStep ? step : null;
    }

    private byte[] Unprotect(string protectedSecret) => _protector.Unprotect(Convert.FromBase64String(protectedSecret));
}
