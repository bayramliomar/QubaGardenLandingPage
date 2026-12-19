# Yol xəritəsi və açıq borclar

> Bu fayl tez-tez dəyişir. Sabit qaydalar: [SECURITY.md](SECURITY.md) · Quruluş: [ARCHITECTURE.md](ARCHITECTURE.md)
>
> Son yenilənmə: 2026-12-20

---

## Açıq borclar

| # | Problem | Ciddilik | Status |
|---|---|---|---|
| **K-1** | 5 gizli iCal tokeni public JS bundle-dadır (`dist/public/assets/index-*.js`). Saytı açan hər kəs bütün rezervasiya təqvimini oxuya bilər | 🟡 Təxirə salınıb | **Açıq** — sahibkar qərarı (2026-12-20): doluluq onsuz da elan səhifələrində açıqdır, ona görə backend-dən sonraya saxlanılır. Mərhələ 5-də feed-lər saytın öz tokenlərinə keçəndə təbii həll olunur |
| **K-2** | `/api/availability?url=` — kənardan verilən URL-i server çəkir (SSRF naxışı) | 🔴 Kritik | **Açıq** |
| **O-1** | Proxy məntiqi təkrarı: `apps/web/api/` silindi. Qalan iki nüsxə — `api/availability.js` (root) və `vite.config.ts` (dev + preview) | 🟡 | Qismən |
| **O-2** | Konfiqurasiya `localStorage`-dədir (`qgr_calendar_feeds`) — bir brauzerdə yaşayır, backup edilmir | 🟡 | Açıq |
| **O-3** | `LandingPage.tsx` — 1312 sətir, test edilə bilmir | 🟡 | Açıq |
| **O-4** | Replit qalıqları | 🟡 | ✅ **Bağlandı** (2026-12-20) |

### K-1 detalı

`src/availability.ts` → `defaultCalendarConfig` sabitində hardcode:

```
calendar/ical/1721700918778425393.ics?t=cad1be65…
calendar/ical/1720411060516391898.ics?t=17aba1d8…
calendar/ical/1726596390666088734.ics?t=e4d65d0c…
ical.booking.com/v1/export?t=…   (2 ədəd)
```

Həll iki addımdır: **(1)** tokenləri server tərəfə köçür, **(2)** hər üç platformada **rotate et** — köhnələr artıq sızıb, onları etibarsız saymaq lazımdır.

### O-4 — nə silindi

| Qalıq | Əməliyyat |
|---|---|
| `artifacts/rental-site/.replit-artifact/` | silindi (Replit deploy konfiqi) |
| `.agents/agent_assets_metadata.toml` | silindi (mövcud olmayan fayllara istinad edirdi) |
| `@replit/*` catalog qeydləri ×3 | silindi (heç yerdə import edilmirdi) |
| `minimumReleaseAgeExclude` (`@replit/*`, `stripe-replit-sync`) | silindi |
| `artifacts/rental-site/` | → `apps/web/` |
| `apps/web/api/availability.js` | silindi (root nüsxəsi ilə bayt-bayt eyni idi) |
| `// @replit:` şərhləri | adi şərhə çevrildi |
| `vite-dev.log`, `.tsbuildinfo` | silindi |

---

## Mərhələlər

| # | Mərhələ | Nəticə |
|---|---|---|
| ~~**0**~~ | ~~**Təmizlik**~~ | ✅ **Tamamlandı** — Replit qalıqları silindi, `artifacts/` → `apps/web`, sənədlər `docs/`-a, backend skeleti quruldu |
| **1** | **Təcili təhlükəsizlik** | Tokenlər client-dən çıxarılır · proxy identifikator modelinə keçir · hər üç platformada rotate · CI secret-scan |
| ~~**2**~~ | ~~**Backend skeleti**~~ | ✅ **Tamamlandı** — Domain modeli, EF Core + ilk migration, health check-lər, NetArchTest qat testləri, lokal Postgres (`compose.yaml`) |
| **3** | **Domain qatı** | `OccupancyCalculator` + `ExportFeedBuilder` (ADR-0004) + Application use case-ləri. Unit, Block, DateRange artıq hazırdır |
| **4** | **iCal import (shadow)** | Worker + polling + parser. **Oxuyur, hesablayır, log-layır — heç nə yazmır** |
| **5** | **iCal export** | Hədəfə görə feed endpoint-ləri + token idarəsi |
| **6** | **Platformaları qoş** | Airbnb, Booking, VRBO saytın feed-lərini idxal edir |
| **7** | **Admin panel** | Auth + 2FA + təqvim + əl ilə blok + audit |
| **8** | **Frontend refaktoru** | `LandingPage.tsx` parçalanır, `localStorage` konfiqi silinir |
| **9** | **Chat** | Sorğu axını, admin təsdiqi ilə |

> **4-cü mərhələ xüsusi vacibdir.** Sistem əvvəlcə *shadow rejimdə* işləməlidir — hesablanan doluluq real vəziyyətlə üst-üstə düşənə qədər heç bir platformaya yazmır. Bu, 5-ci və 6-cı mərhələdə baha başa gələcək səhvlərin qarşısını alır.

---

## Tamamlananlar

| Tarix | İş |
|---|---|
| 2026-12-20 | **Mərhələ 2** — backend skeleti: Domain modeli (44 test), EF Core + ilk migration, health check-lər, NetArchTest qat testləri. 55 test, 0 warning |
| 2026-12-20 | Deploy aydınlaşdırıldı: sayt **Vercel**-dədir (Railway hesabı boşdur). Root Directory düzəldildi, `vercel.json` repoya salındı, `main` deploy olundu və canlıda yoxlanıldı |
| 2026-12-20 | Saytdakı yanlış "qışda 4x4 lazımdır" qeydi düzəldildi (AZ / EN / RU) — yol tam asfaltdır |
| 2026-12-20 | **Mərhələ 0** — struktur yenidən quruldu: `apps/web`, `apps/api/` (.NET 10, 9 layihə), `docs/`. Replit qalıqları silindi |
| 2026-12-20 | Airbnb-nin daxili elan bağlantısı yoxlanıldı: `whole house ⊃ {1st, 2nd}` qurulub və iki istiqamətli işləyir |
