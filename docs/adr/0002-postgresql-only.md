# ADR-0002 — Yalnız PostgreSQL; NoSQL əlavə edilmir

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Əsas verilənlər bazası kimi PostgreSQL seçilib. Bildirişlər (notifications) üçün ayrıca NoSQL baza əlavə etmək müzakirə olundu.

Bildirişlərin xüsusiyyətləri: dəyişkən struktur, real-time çatdırılma, növbə məntiqi.

## Qərar

**Yalnız PostgreSQL.** İkinci verilənlər bazası əlavə edilmir.

| Ehtiyac | Postgres həlli |
|---|---|
| Dəyişkən strukturlu bildiriş məzmunu | `JSONB` sütun + GIN index |
| Real-time xəbərdarlıq | `LISTEN` / `NOTIFY` |
| Növbə | `SELECT … FOR UPDATE SKIP LOCKED` |
| Tarix aralıqları | `daterange` + GiST index + `EXCLUDE` constraint |

**Redis** yalnız aşağıdakı **ölçülmüş** ehtiyaclardan biri yaranarsa əlavə edilir:
- API bir neçə instansiyaya çıxır → SignalR backplane
- Rate limit sayğacları paylaşılmalıdır
- Ağır oxu keşi profilləmə ilə təsdiqlənib

## Nəticələr

**Müsbət**
- Bir backup prosesi, bir bərpa proseduru
- Bir təhlükəsizlik səthi, bir giriş nəzarəti modeli
- İki baza arasında uyğunsuzluq riski yoxdur
- Tranzaksiya bütövlüyü: bildiriş və blok eyni tranzaksiyada yazılır

**Mənfi**
- Çox böyük həcmli bildiriş axınında Postgres xüsusi NoSQL-dən zəif ola bilər
- `JSONB` sxem intizamını zəiflədə bilər — buna görə C# tərəfdə güclü tip modeli saxlanılır

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **MongoDB** | İkinci baza = ikinci backup, ikinci təhlükəsizlik səthi, uyğunsuzluq riski. Bu layihənin həcmində əsaslandırılmır |
| **Redis (indidən)** | Ehtiyac hələ ölçülməyib. Qayda: ölçülmüş ehtiyac olmadan infrastruktur əlavə edilmir |

> **Prinsip:** hər yeni infrastruktur komponenti daimi əməliyyat yüküdür — monitorinq, backup, yeniləmə, təhlükəsizlik yamaları. Faydası bu yükdən açıq-aydın böyük olmalıdır.
