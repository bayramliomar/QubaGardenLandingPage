# Yol xəritəsi və açıq borclar

> Bu fayl tez-tez dəyişir. Sabit qaydalar: [SECURITY.md](SECURITY.md) · Quruluş: [ARCHITECTURE.md](ARCHITECTURE.md)
>
> Son yenilənmə: 2026-12-24

---

## Açıq borclar

| # | Problem | Ciddilik | Status |
|---|---|---|---|
| **K-1** | 5 gizli iCal tokeni public JS bundle-dadır | 🟠 | **Qismən bağlandı** (2026-12-23) — tokenlər bundle-dan çıxarıldı, serverə köçürüldü. **Qalan iş: rotasiya** — köhnə tokenlər sızıb, hər üç platformada yenilənməlidir (sahibkar təsdiqi tələb olunur) |
| **K-2** | `/api/availability?url=` — kənardan verilən URL-i server çəkir (SSRF naxışı) | 🔴 Kritik | ✅ **Bağlandı** (2026-12-23) — endpoint artıq URL yox, identifikator qəbul edir ([ADR-0005](adr/0005-proxy-by-identifier.md)) |
| **O-1** | Proxy məntiqi təkrarı | 🟡 | ✅ **Bağlandı** (2026-12-23) — bütün məntiq `api/_feeds.js` + `api/_calendar.js`-dədir; həm Vercel funksiyası, həm `vite.config.ts` onu import edir |
| **O-2** | Konfiqurasiya `localStorage`-dədir — bir brauzerdə yaşayır, backup edilmir | 🟡 | Qismən (2026-12-23) — təqvim feed-ləri (`qgr_calendar_feeds`) silindi, serverə keçdi. Şəkil/video konfiqi (`qgr_media`) hələ `localStorage`-dədir → Mərhələ 8 |
| **O-3** | `LandingPage.tsx` — 1312 sətir, test edilə bilmir | 🟡 | Açıq |
| **O-4** | Replit qalıqları | 🟡 | ✅ **Bağlandı** (2026-12-20) |

### K-1 — nə edildi, nə qalıb

**Edildi (2026-12-23).** Feed URL-ləri client kodundan tamamilə silindi. Server onları konfiqurasiyadan oxuyur:

```
Channels__Airbnb__Floor1__ImportUrl
Channels__Airbnb__Floor2__ImportUrl
Channels__Airbnb__Whole__ImportUrl
Channels__Booking__Floor1__ImportUrl
Channels__Booking__Floor2__ImportUrl
Channels__Vrbo__Floor1__ImportUrl
```

Lokal: repo kökündə `.env` (git-ignored, nümunə: `.env.example`).
Production: Vercel → Settings → Environment Variables.

Build-dən sonra yoxlanıldı — beş tokenin heç biri `dist/public/assets/*.js`-də yoxdur.

**Qalıb: rotasiya.** Köhnə tokenlər repo tarixində və sızmış bundle-larda qalır — onları etibarsız saymaq lazımdır. Airbnb, Booking və VRBO panellərində təqvim linki yenilənməli, sonra Vercel-dəki dəyərlər dəyişdirilməlidir. **Sahibkar təsdiqi tələb olunur.**

### Mərhələ 4–6 — qərarlar və qalan borclar

- **Feed ünvanları DB-də deyil, konfiqurasiyadadır** (`Channels__{Kanal}__{Bölmə}__ImportUrl`). `ImportUrlEncrypted` sahəsi silindi: DB nüsxəsi ilə sızacaq sirr yoxdur və şifrələmə açarı saxlamaq lazım deyil. Vault seçimi Mərhələ 7-yə saxlanılıb — keçiddə yalnız `FeedUrlProvider` dəyişir.
- **Circuit breaker yoxdur** (SECURITY.md §8 tələb edir). Hazırda yükü 2 dəqiqəlik interval və 3 təkrar məhdudlaşdırır.
- **3 ardıcıl uğursuz dövrədən sonra xəbərdarlıq yalnız log-dadır** — admin panel Mərhələ 7-dədir. Sayğac yaddaşdadır, proqram yenidən başlayanda sıfırlanır.
- **Worker müvəqqəti olaraq sahibkarın şəxsi serverindədir** (2026-12-24-dən), başqa layihələrlə bir yerdə. Hər şey `/opt/qubagarden`-dədir, `uninstall.sh` hamısını silir. Quraşdırma: [deploy/server](../deploy/server/README.md). Server dəyişəndə platformalardakı linklər qalır: ünvan `calendar.qubagarden.com`-dur.
- **Server dayananda xəbərdarlıq yoxdur** — Airbnb və VRBO keçidindən əvvəl qurulmalıdır ([ADR-0008](adr/0008-hub-only-own-reservations.md)).
- **Əl ilə bağlanan gün ötürülmür** — Airbnb və VRBO panelində bağlanan gün digərlərində də əl ilə bağlanmalıdır (ADR-0008).
- **Booking mərkəzə qoşuldu** (2026-12-24) — hər iki mərtəbə `calendar.qubagarden.com`-dan oxuyur, status "Okay". Airbnb → Booking artıq avtomatikdir. Köhnə birbaşa bağlantılar hələ qalır: Booking → Airbnb (hər iki mərtəbə), VRBO → Airbnb və Booking, Airbnb və Booking → VRBO (1-ci mərtəbə).
- **Booking 1-ci mərtəbə feed-i natamamdır** — VRBO-dan idxal etdiyi günləri, öz rezervasiyası olsa belə, ixrac etmir. Doluluq yalnız Booking feed-indən hesablanmamalıdır: VRBO feed-i ilə birlikdə oxunmalıdır.
- **Booking-də hər bağlantının öz ixrac linki var.** `vrbo.com` bağlantısı silinsə, onun linkini oxuyanlar (Airbnb, VRBO, sayt, worker) Booking-i görməyə bilər. Əvvəl hamısı yeni bağlantının linkinə keçməli, sonra `vrbo.com` silinməlidir. Yeni link lokal `.env`-də `Pending__Booking__Floor1__ImportUrl` adı ilədir.

### Mərhələ 7 — admin panelin qalan borcları

Panel serverdə işləyir ([ADR-0009](adr/0009-admin-panel.md)). Qalıb:

- **Airbnb və VRBO mərkəzə keçməlidir.** Yoxsa paneldə bağlanan gün yalnız Booking-də bağlanar, panel isə "Airbnb və VRBO da bağlanacaq" yazır.
- **Canlı sayt paneldə bağlanan günləri hələ görmür.** Kod hazırdır: sayt platformalarla yanaşı `/api/closed-days`-i oxuyur (lokalda → `/v1/availability`). `vercel.json`-dakı yönləndirmə server yenilənəndən və push-dan sonra işləyəcək. Server cavab verməsə, sayt yalnız platformaların günlərini göstərir.
- **Booking 1-ci mərtəbənin 31 dekabr – 2 yanvar rezervasiyası paneldə görünmür** — Booking onu ixrac etmir (yuxarıdakı natamam feed borcu).
- **Panel serverdədir** (2026-12-24, `admin.qubagarden.com`, gizli linklə). Sayt onu hələ oxumur: `main`-ə push (Vercel) qalıb. Əvvəlki baza nüsxəsi: serverdə `/root/qubagarden-before-admin-*.sql`.
- **IP bloku və statistika serverdə deyil** ([ADR-0011](adr/0011-visit-statistics.md)): `site_visits` cədvəli üçün migration, sonra `main`-ə push gözləyir. Yerləşdirəndən sonra Cloudflare ölkəsinin serverə çatdığı yoxlanmalıdır.
- Yüklənmiş faylların (`/opt/qubagarden/media`) ehtiyat nüsxəsi yoxdur.
- Server tam sönəndə bot da susur — kənardan yoxlayan ayrıca xidmət lazımdır.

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
| **1** | **Təcili təhlükəsizlik** | 🟠 **Qismən** — tokenlər client-dən çıxarıldı ✅ · proxy identifikator modelinə keçdi ✅ · **rotate qalıb** · **CI secret-scan qalıb** |
| ~~**2**~~ | ~~**Backend skeleti**~~ | ✅ **Tamamlandı** — Domain modeli, EF Core + ilk migration, health check-lər, NetArchTest qat testləri, lokal Postgres (`compose.yaml`) |
| ~~**3**~~ | ~~**Domain qatı**~~ | ✅ **Tamamlandı** — `OccupancyCalculator`, `ExportFeedBuilder` (ADR-0004), `DateRanges` + port interfeysləri və üç use case. 125 test |
| ~~**4**~~ | ~~**iCal import**~~ | ✅ **Tamamlandı** — worker 6 elanı 2 dəqiqədən bir oxuyub bazaya yazır, serverdə işləyir |
| ~~**5**~~ | ~~**iCal export**~~ | ✅ **Kod hazırdır** — hədəfə görə link, hash-lənmiş token, `calendar.qubagarden.com` |
| **6** | **Platformaları qoş** | Növbə ilə: Booking → Airbnb → VRBO. Hər keçiddən sonra köhnə birbaşa bağlantı silinir (ADR-0008) |
| **7** | **Admin panel** | 🟠 **Serverdədir** — giriş, 2FA, karusellər, təqvim, tarixçə. Sayta qoşulmayıb |
| **8** | **Frontend refaktoru** | `LandingPage.tsx` parçalanır. `localStorage` konfiqi və şifrəsiz köhnə admin pəncərəsi silindi ✅ |
| **9** | **Chat** | Sorğu axını, admin təsdiqi ilə |
| **10** | **Mobil tətbiqlər** | İki ayrı tətbiq: qonaq (`QubaGarden.Api`) və admin (`QubaGarden.Admin`) |

> **6-cı mərhələdə hər platforma ayrıca keçir.** Bizim link qoşulub yoxlanılmadan köhnə bağlantı silinmir.

---

## Tamamlananlar

| Tarix | İş |
|---|---|
| 2026-12-24 | **Mərhələ 4 kodu** — `CalendarFeedClient`, `FeedUrlProvider`, `ImportAllFeeds`, `SyncWorker`, 6 elan bazada. Lokalda real təqvimlərlə 3 dövrə xətasız. Repozitoriyalar ilk dəfə real Postgres-də yoxlanıldı. 166 → 194 test |
| 2026-12-23 | **Mərhələ 4 qismən** — `IcsParser` (Ical.Net), `BlockReconciler`, `ImportChannelFeed` (shadow — yazıcı asılılığı ümumiyyətlə yoxdur), `BlockRepository`, `ChannelListingRepository`. Ical.Net-in uydurduğu UID problemi aşkarlandı və həll edildi. 125 → 166 test |
| 2026-12-23 | **Mərhələ 3** — domain qatı: `OccupancyCalculator` (tərkib qaydası), `ExportFeedBuilder` (kabus blok süzgəci), `DateRanges` (normal forma). Application: `IBlockReader`/`IChannelListingReader` portları, `GetAvailability`, `BuildChannelFeed`, `PreviewBlockImpact`. 55 → 125 test, 0 warning |
| 2026-12-23 | **K-2 bağlandı, K-1 qismən** — proxy ADR-0005 modelinə keçdi: `/api/availability/{floor1\|floor2\|whole}`. Tokenlər bundle-dan çıxdı, 1 dəqiqəlik server keşi əlavə olundu, proxy məntiqi tək nüsxəyə yığıldı (O-1). 16 yeni test |
| 2026-12-20 | **Mərhələ 2** — backend skeleti: Domain modeli (44 test), EF Core + ilk migration, health check-lər, NetArchTest qat testləri. 55 test, 0 warning |
| 2026-12-20 | Deploy aydınlaşdırıldı: sayt **Vercel**-dədir (Railway hesabı boşdur). Root Directory düzəldildi, `vercel.json` repoya salındı, `main` deploy olundu və canlıda yoxlanıldı |
| 2026-12-20 | Saytdakı yanlış "qışda 4x4 lazımdır" qeydi düzəldildi (AZ / EN / RU) — yol tam asfaltdır |
| 2026-12-20 | **Mərhələ 0** — struktur yenidən quruldu: `apps/web`, `apps/api/` (.NET 10, 9 layihə), `docs/`. Replit qalıqları silindi |
| 2026-12-20 | Airbnb-nin daxili elan bağlantısı yoxlanıldı: `whole house ⊃ {1st, 2nd}` qurulub və iki istiqamətli işləyir |
