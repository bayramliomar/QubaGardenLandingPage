using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Security;

/// <summary>Argon2id. Hədlər SECURITY.md §4 minimumundan (19 MiB, 2 dövrə) yuxarıdır.</summary>
internal sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int MemoryKib = 64 * 1024;
    private const int Iterations = 3;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private const string Prefix = "argon2id";

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Derive(password, salt, MemoryKib, Iterations);

        // Parametrlər hash-lə saxlanılır ki, sonra artırılanda köhnə şifrələr işləsin.
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Prefix}${MemoryKib}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
    }

    public bool Verify(string password, string hash)
    {
        ArgumentNullException.ThrowIfNull(hash);

        if (hash.Split('$') is not [Prefix, var memory, var iterations, var salt, var expected])
        {
            return false;
        }

        var actual = Derive(
            password,
            Convert.FromBase64String(salt),
            int.Parse(memory, CultureInfo.InvariantCulture),
            int.Parse(iterations, CultureInfo.InvariantCulture));

        return CryptographicOperations.FixedTimeEquals(actual, Convert.FromBase64String(expected));
    }

    private static byte[] Derive(string password, byte[] salt, int memoryKib, int iterations)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memoryKib,
            Iterations = iterations,
            DegreeOfParallelism = 1,
        };

        return argon.GetBytes(HashBytes);
    }
}
