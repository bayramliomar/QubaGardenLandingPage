namespace QubaGarden.Infrastructure.Mail;

/// <summary><c>Mail</c> bölməsi. Boşdursa, saytda "Maillə göndər" düyməsi görünmür.</summary>
public sealed class MailOptions
{
    public const string Section = "Mail";

    /// <summary>Resortun Gmail ünvanı: məktub ondan özünə gedir. Saytda göstərilmir.</summary>
    public string Address { get; init; } = string.Empty;

    /// <summary><b>Sirrdir.</b> Gmail-in proqram üçün ayrıca şifrəsi, hesabın öz şifrəsi deyil.</summary>
    public string Password { get; init; } = string.Empty;

    public bool IsEnabled => Address.Length > 0 && Password.Length > 0;
}
