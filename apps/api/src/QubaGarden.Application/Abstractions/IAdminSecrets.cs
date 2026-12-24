namespace QubaGarden.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}

/// <summary>Authenticator kodları (RFC 6238).</summary>
public interface ITotp
{
    /// <summary>Yeni açar — bazaya yazılmaq üçün şifrələnmiş.</summary>
    string CreateProtectedSecret();

    /// <summary>Authenticator-a əl ilə yazıla bilən Base32 açar.</summary>
    string Reveal(string protectedSecret);

    /// <summary>
    /// Kod düzgündürsə addımını, deyilsə <c>null</c> qaytarır.
    /// <paramref name="lastStep"/> və ondan əvvəlki kodlar qəbul edilmir.
    /// </summary>
    long? Verify(string protectedSecret, string code, long lastStep, DateTimeOffset now);
}

/// <summary>Təsadüfi tokenlər; bazaya yalnız hash-i yazılır.</summary>
public interface ISecretTokens
{
    string CreateToken();

    string CreateRecoveryCode();

    string Hash(string value);
}
