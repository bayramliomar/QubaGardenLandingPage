# ADR-0014 — Statistikada hər ziyarətçi ayrıca görünür

**Status:** Accepted
**Tarix:** 2026-12-27

## Kontekst

Ortalama rəqəm qonağın saytda harada qaldığını və harada itdiyini göstərmir ([ADR-0011](0011-visit-statistics.md)). Sahibkar hər ziyarətçinin nə qədər qaldığını, nəyə baxdığını və nəyə basdığını görmək istəyir.

## Qərar

1. **Brauzer addımları da göndərir:** `12 floors`, `40 photos:floor2` — saytdakı saniyə, bölmə və ya əməliyyat, istəyə görə mərtəbə. Bölmə ekranın ortasında ən azı bir saniyə qalanda yazılır.
2. **Adlar serverdə sabitdir** (`VisitStep`, `VisitActions`), yad addım yazılmır. Bir girişdə ən çoxu 60 addım.
3. **Addımlar yalnız artır:** qısa siyahı gec gələn köhnə sorğudur və atılır.
4. **Paneldə eyni IP bir nəfərdir.** IP 30 gündən sonra silinir, ondan sonra hər giriş ayrıca görünür. Yazılan mətn, ad və əlaqə saxlanılmır.
5. **Bot addımları oxuya bilmir** (`bot-access.sql` dəyişməyib).

## Nəticələr

- Bu günə qədərki girişlərdə addımların sırası yoxdur, yalnız nəyə basıldığı bilinir.
- Mobil internetdə IP dəyişə bilər: bir adam iki nəfər kimi görünər. Bir evdən girənlər isə bir nəfər sayılır.
- Yeni `section` və ya `data-action` əlavə edəndə adı serverə də yazılmalıdır.
