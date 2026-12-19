namespace QubaGarden.Domain.Calendar;

/// <summary>Blokun haradan gəldiyi. Dəyərlər DB-də saxlanılır.</summary>
public enum BlockSource
{
    /// <summary>İnsan yaratdı — admin panel və ya birbaşa sifariş. Sinxronizasiya buna toxunmur.</summary>
    Manual = 1,

    /// <summary>OTA feed-indən idxal edildi. Yalnız sinxronizasiya idarə edir.</summary>
    Imported = 2,
}
