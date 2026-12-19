namespace QubaGarden.Domain.Units;

/// <summary>
/// Satıla bilən bölmələr. Dəyərlər DB-də saxlanılır — <b>heç vaxt dəyişdirilməməlidir</b>.
/// </summary>
public enum UnitId
{
    Floor1 = 1,
    Floor2 = 2,

    /// <summary>Bütün ev. Tərkibi: <see cref="Floor1"/> + <see cref="Floor2"/>.</summary>
    WholeHouse = 3,
}
