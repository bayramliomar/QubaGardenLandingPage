# ADR-0013 — Platformada bağlı gün dolu sayılır, amma ixrac olunmur

**Status:** Accepted
**Tarix:** 2026-12-26
**Tamamlayır:** [ADR-0008](0008-hub-only-own-reservations.md)

## Kontekst

ADR-0008-ə görə `Airbnb (Not available)` və `Blocked` günləri idxal olunmur: kimin rezervasiyası olduğu bilinmir. 2026-12-26-da 1-ci mərtəbənin 1 və 2 yanvar gecələri platformalarda və saytda bağlı, bizim bazada isə boş idi. Booking-də o gecələrə iki ayrı rezervasiya var, amma Booking onları ixrac etmir: `vrbo.com` bağlantısından gələn günləri öz təqvimindən çıxarır. Paneldəki təqvim səhv görünürdü, söhbət botu da "boşdur" deyəcəkdi.

## Qərar

1. Belə günlər ayrıca cədvəldə saxlanılır: `platform_closures`. Hər uğurlu oxunuş elanın siyahısını tam əvəz edir, uğursuz oxunuş ona toxunmur.
2. `GetAvailability` (sayt, söhbət botu) onları dolu sayır, panel boz rəngdə göstərir.
3. **İxrac onları oxumur** (`IPlatformClosureReader` ixrac koduna verilmir): ADR-0004 qaydası pozulmur, kabus blok yaranmır.
4. Bütün evin belə günü mərtəbələrə **keçmir**: Airbnb bütün evi digər mərtəbəyə görə də bağlayır. Bütün ev həqiqətən tutulubsa, Airbnb mərtəbələrin öz elanlarını da bağlayır.

## Nəticələr

- Panel, sayt və bot eyni günləri göstərir.
- Platforma günü gec açsa (Airbnb təqvimi bir neçə saatdan bir oxuyur), gün o vaxta qədər bağlı görünür.
- Belə gün digər platformalara ötürülmür. Orada boşdursa, sahibkar paneldən bağlamalıdır.
