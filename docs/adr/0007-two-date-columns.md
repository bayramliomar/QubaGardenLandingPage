# ADR-0007 — Bloklar `daterange` deyil, iki sütunda saxlanılır

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Hər blok yarıaçıq tarix aralığıdır: `[start, end)`. PostgreSQL-in bunun üçün xüsusi tipi var —
`daterange`, GiST indeksi və `&&` (overlap) operatoru ilə.

İlkin arxitektura sənədində `daterange` nəzərdə tutulmuşdu.

## Qərar

İki `date` sütunu: `start_date` və `end_date`. `daterange` istifadə edilmir.

Üst-üstə düşmə sorğusu adi müqayisə ilə yazılır:

```sql
WHERE unit_id = @unit AND start_date < @to AND end_date > @from
```

Yarıaçıqlıq DB-də `CHECK (end_date > start_date)` ilə, domain-də isə `DateRange` value object-i ilə qorunur.

## Nəticələr

**Müsbət**
- `QubaGarden.Domain` Npgsql-dən asılı qalmır — `NpgsqlRange<DateOnly>` domain tipinə sızmır (ADR-0001 qaydası)
- EF Core LINQ təbii işləyir; `ValueConverter` və raw SQL lazım deyil
- Sxem hər hansı SQL bazasında oxunur — test üçün başqa provayder qoşmaq mümkündür
- Sütunlar birbaşa oxunur: `SELECT * FROM calendar_blocks` nəticəsi insan üçün aydındır

**Mənfi**
- `&&` operatoru və GiST indeksinin verdiyi hazır semantika yoxdur
- Çox böyük həcmdə (yüz minlərlə blok) GiST daha sürətli ola bilərdi

**Niyə bu, praktikada problem deyil**

Üç bölmə var. İllik blok sayı yüzlərlədir, minlərlə deyil.
`(unit_id)` üzərindəki btree indeksi bu həcmdə `daterange` + GiST-dən fərqlənməyəcək qədər sürətlidir.

## Üst-üstə düşməyə qadağa qoyulmur

Diqqət: `EXCLUDE USING gist (... WITH &&)` constraint-i **qəsdən** əlavə edilməyib.

Üst-üstə düşən bloklar **normaldır və gözləniləndir**: eyni günü həm Airbnb rezervasiyası,
həm Booking bloku, həm də manual blok örtə bilər. Qadağa qoysaq, idxal uğursuz olardı.

Təkrarlanmanın qarşısı başqa yolla alınır:

```sql
CREATE UNIQUE INDEX ux_calendar_blocks_channel_uid
    ON calendar_blocks (source_channel, external_uid)
    WHERE external_uid IS NOT NULL;
```

Yəni eyni iCal `UID` eyni kanalda iki dəfə yarana bilmir.

## Nə vaxt yenidən baxılmalıdır

- Blok sayı yüz minə yaxınlaşarsa
- Aralıq üzərində mürəkkəb çoxluq əməliyyatları (union, difference) DB-də lazım olarsa

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **`daterange` + `ValueConverter`** | Domain təmiz qalır, amma LINQ-də overlap sorğusu raw SQL tələb edir — iki yerdə məntiq yaranır |
| **`daterange` + domain-də `NpgsqlRange`** | Domain Npgsql-dən asılı olur. ADR-0001-in əsas qaydasını pozur |
| **Aralıq yerinə gün-gün sətirlər** | 1 illik blok 365 sətir. Sadə sorğu, amma həcm və audit kabusu |
