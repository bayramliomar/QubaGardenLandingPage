# ADR-0006 — Bölmələr cədvəl deyil, domain enum-udur

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Üç satıla bilən bölmə var: `Floor1`, `Floor2`, `WholeHouse`. Aralarında sabit tərkib münasibəti mövcuddur:

```
WholeHouse ⊃ { Floor1, Floor2 }
```

Bu münasibət bütün sinxronizasiya məntiqinin dayandığı qaydadır. İki modelləşdirmə yolu var:

1. **`units` cədvəli** — `parent_id` ilə özünə istinad edən ağac
2. **Domain enum + statik iyerarxiya** — `UnitId` + `UnitHierarchy`

## Qərar

**Enum + statik iyerarxiya.** Bax `QubaGarden.Domain/Units/`.

`UnitHierarchy` saf funksiyadır — I/O yoxdur, DB yoxdur, tam test olunur.
Doluluq hesablaması (`OccupancySources`) birbaşa yaddaşda işləyir.

DB-də `unit_id` sadəcə `integer`-dir. Dəyərlər **dondurulub** və test ilə qorunur:

```
Floor1 = 1 · Floor2 = 2 · WholeHouse = 3
```

## Nəticələr

**Müsbət**
- Domain qatı verilənlər bazasından tam müstəqildir — testlər saniyələr yox, millisaniyələr çəkir
- Doluluq hesablaması üçün JOIN və rekursiv CTE yoxdur
- İyerarxiya səhvi kompilyasiyada və ya testdə tutulur, runtime-da yox
- Oxunan kod: `UnitHierarchy.OccupancySources(UnitId.Floor1)` — niyyət açıqdır

**Mənfi**
- Yeni bölmə əlavə etmək **deploy tələb edir** — admin paneldən əlavə edilə bilmir
- Bölmə adları koddadır; çoxdilli ad lazım olsa ayrıca lüğət gərəkir

**Nə vaxt yenidən baxılmalıdır**

Əgər bunlardan biri baş verərsə:
- Bölmə sayı 10-u keçsə
- Sahibkar bölmələri özü əlavə/silmək istəsə
- Bir neçə obyekt (fərqli ev) idarə olunmağa başlasa

Onda `units` cədvəlinə keçid lazımdır. Miqrasiya sadədir: enum dəyərləri artıq `integer`-dir,
cədvələ çevrilmə mövcud sətirləri pozmur.

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **`units` cədvəli + `parent_id`** | 3 sətir üçün rekursiv sorğu və ayrıca repozitori. Domain saflığı itir, test yavaşlayır. Hazırkı ehtiyaca görə artıq mürəkkəblikdir |
| **Hər bölmə ayrıca sinif** | Üç sinif eyni davranışı təkrarlayardı; polimorfizmə ehtiyac yoxdur |
| **Konfiqurasiyadan oxunan iyerarxiya** | Yanlış konfiqurasiya səssizcə kabus blok yaradır. Qayda koddadır ki, test ilə qorunsun |
