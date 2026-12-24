namespace QubaGarden.Application.Admin;

/// <summary>Panelin gizli linki — <c>/e/{açar}/</c>. Panel onu yoxlayır, bot sahibkara göndərir.</summary>
public static class EntryLink
{
    public const string Setting = "Admin:EntryKey";

    public const string BaseUrlSetting = "Admin:PublicBaseUrl";

    public const string Prefix = "/e/";

    /// <summary>Panelin səhifəsinə aparan ünvan. Açar yoxdursa (lokal) adi ünvandır.</summary>
    public static Uri To(Uri baseUrl, string? key, string page = "") =>
        new(baseUrl, string.IsNullOrEmpty(key) ? $"/{page}" : $"{Prefix}{key}/{page}");
}
