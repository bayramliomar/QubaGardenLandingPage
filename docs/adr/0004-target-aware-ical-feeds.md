# ADR-0004 — iCal export hədəfə görə filtrlənir

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Sayt üç platforma ilə iCal vasitəsilə iki istiqamətli sinxronlaşır. Platformalar bir-birinin təqvimini birbaşa idxal edəndə məşhur problem yaranır — **"kabus blok" (ghost block)**:

```
1. Airbnb-də 10–12 yanvar tutulur
2. Sayt bunu idxal edir → blok yaranır
3. Sayt bloku öz feed-ində ixrac edir
4. Airbnb öz blokunu geri idxal edir
5. Müştəri ləğv edir → Airbnb rezervasiyanı silir
6. AMMA saytın feed-i hələ də "10–12 dolu" deyir
7. Airbnb onu yenidən bloklayır
```

**Nəticə:** rezervasiya ləğv olub, tarix əbədi bağlı qalıb. Satış itkisi, səbəbi görünmür.

Eyni problem Booking-in `"Booked and closed dates"` ixrac ayarında da var.

## Qərar

Export feed-i **hədəf platformanın öz bloklarını çıxarır**:

```
ExportFeed(unit, targetChannel) =
      EffectiveOccupancy(unit)
    ∖ { block : block.SourceChannel == targetChannel }
```

Hər platforma **öz məlumatını geri almır**. Bu, dövrəni mənbəyində qırır.

Texniki həyata keçirmə: hər `ChannelListing`-in unikal `ExportToken`-i var; token hansı platformaya aid olduğunu bildirir.

```
GET /ical/floor1.ics?token=<ExportToken>
```

Ayrıca `?for=airbnb` parametri lazım deyil və token təxmin edilə bilməz.

Bunun işləməsi üçün **`Block.SourceChannel` həmişə düzgün doldurulmalıdır.** Bu, sistemin ən kritik invariantıdır.

## Nəticələr

**Müsbət**
- Kabus blok problemi tam həll olunur
- Ləğvlər hər istiqamətdə düzgün yayılır
- Booking-də `"Booked and closed dates"` ayarını dəyişmək lazım gəlmir — əl ilə bağlanan günlər də ötürülür
- Kommersiya channel manager-lərinin istifadə etdiyi sübut olunmuş üsuldur

**Mənfi**
- Hər platforma üçün ayrıca feed generasiyası — sadə tək feed-dən mürəkkəbdir
- `SourceChannel` səhv doldurularsa problem geri qayıdır → `Domain` testlərində bu invariant xüsusi yoxlanılır

**Qalan risk**
- iCal-ın öz gecikməsi (1–4 saat) bu qərarla həll olunmur. Ani sinxronizasiya yalnız rəsmi partner API-ları ilə mümkündür

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **Tək ümumi feed** | Dövrə yaradır — bu ADR-in həll etdiyi problemin özüdür |
| **Yalnız əl ilə blokları ixrac et** | Platformalararası bloklama işləməzdi: Airbnb rezervasiyası Booking-i bağlamazdı |
| **Booking-də "Booked dates only"** | Yalnız bir platformanı həll edir; Airbnb ↔ VRBO dövrəsi qalır. Üstəlik əl ilə bağlanan günlər ötürülmür |
| **Hazır channel manager** (Smoobu, Hostaway, Beds24) | Aylıq ödəniş + üçüncü tərəfə məlumat etibarı. Öz hub-ımız planlaşdırılır |
