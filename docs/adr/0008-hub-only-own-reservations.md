# ADR-0008 — Hamısı bir mərkəzə qoşulur, yalnız platformanın öz rezervasiyası idxal olunur

**Status:** Accepted
**Tarix:** 2026-12-24
**Tamamlayır:** [ADR-0004](0004-target-aware-ical-feeds.md)

## Kontekst

ADR-0004 hədəf platformanın öz bloklarını ixracdan çıxarır. Bu, yalnız `SourceChannel` düzgün olanda işləyir.
2026-12-24-də real feed-lər göstərdi ki, platformalar **başqasından idxal etdikləri günləri də ixrac edir**:

| Feed | Öz rezervasiyası | İdxal olunmuş və ya əl ilə bağlanmış gün |
|---|---|---|
| Airbnb | `Reserved` | `Airbnb (Not available)` |
| VRBO | başqa mətn | `Blocked` |
| Booking | `CLOSED - Not available` | eyni mətn — ayırd edilmir. VRBO-dan idxal etdiyi günləri isə ümumiyyətlə ixrac etmir |

Booking rezervasiyası Airbnb-yə keçib oradan `Airbnb (Not available)` kimi qayıdır. Onu Airbnb bloku saysaydıq, Booking-ə geri göndərərdik — ADR-0004-ün qarşısını aldığı dövrə başqa yolla qayıdardı.

## Qərar

1. **Son vəziyyət ulduzdur:** hər platforma yalnız `calendar.qubagarden.com`-a qoşulur, platformalar arasında birbaşa bağlantı qalmır. Keçid növbə ilədir: Booking → Airbnb → VRBO.
2. **`IcsParser` yalnız platformanın öz rezervasiyasını götürür.** `Airbnb (Not available)` və `Blocked` buraxılır. Tanınmayan mətn rezervasiya sayılır — səhv olsa, gün bağlı qalır, açılmır.
3. **Ləğv 3 ardıcıl uğurlu oxunuşla təsdiqlənir**, bir elanda birdən 5-dən çox ləğv isə tətbiq olunmur və xəta yazılır (`RemovalGuard`).
4. **Natamam təqvim verilmir:** bütün elanlar ən azı bir dəfə oxunmayıbsa və ya baza işləmirsə, link 5xx qaytarır.

## Nəticələr

- Airbnb və ya VRBO panelində **əl ilə** bağlanan gün digərlərinə ötürülmür: feed-də idxal olunmuş gündən fərqlənmir. Admin panelə (Mərhələ 7) qədər belə gün hər paneldə ayrıca bağlanır.
- Hər şey bir serverdən asılıdır. Airbnb və VRBO birbaşa bağlantıları **server dayananda sahibkara xəbər gələnə qədər** silinmir.
- Booking bizim linkdən aldığı günləri öz feed-ində göstərsə, onlar Booking bloku kimi oxunar. VRBO bağlantısında göstərmirdi; bizim linkdə bu, Airbnb keçidindən əvvəl yoxlanmalıdır.
- Booking-in uzunmüddətli bağlı aralığı (2028-02-01 – 06-24) bazada Booking bloku kimidir. Airbnb və VRBO keçidində ora da ötürüləcək — əvvəl sahibkar təsdiqi lazımdır.
