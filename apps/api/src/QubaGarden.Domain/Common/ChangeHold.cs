namespace QubaGarden.Domain.Common;

/// <summary>
/// Paneldəki dəyişiklik bu müddətdən sonra sayta və platformalara çıxır — sahibkar fikrini dəyişə bilsin.
/// </summary>
public static class ChangeHold
{
    public static readonly TimeSpan Delay = TimeSpan.FromSeconds(60);
}
