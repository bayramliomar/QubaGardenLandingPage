# Arxitektura

> Quba Garden Resort — sistemin quruluşu və domain məntiqi.
>
> Əlaqəli: [SECURITY.md](SECURITY.md) · [ROADMAP.md](ROADMAP.md) · [docs/adr/](adr/) · [CLAUDE.md](../CLAUDE.md)
>
> Versiya 2.1 · 2026-12-20

---

## 1. Məqsəd

Quba Garden Resort üç platformada elan olunub — **Airbnb**, **Booking.com**, **VRBO** — rezervasiyaların bir hissəsi isə telefon və WhatsApp ilə gəlir.

Hədəf: `qubagarden.com` saytını **mərkəzi idarə nöqtəsinə (hub)** çevirmək.

```
                    ┌─────────────────────┐
                    │   qubagarden.com    │
                    │   Hub / Master      │
                    │ Admin · DB · iCal   │
                    └──────────┬──────────┘
            ┌──────────────────┼──────────────────┐
       ┌────▼────┐       ┌─────▼─────┐      ┌─────▼────┐
       │ Airbnb  │       │  Booking  │      │   VRBO   │
       └─────────┘       └───────────┘      └──────────┘
```

Admin paneldə bir tarix bloklananda bütün platformalarda bağlanmalı; blok götürüləndə hər yerdə açılmalı.

---

## 2. Stack

| Sahə | Seçim |
|---|---|
| Frontend | React 19 · TypeScript 5.9 · Vite 7 · Tailwind 4 · wouter |
| Backend | **.NET 10 (LTS)** · C# 14 · ASP.NET Core Minimal API |
| ORM / DB | EF Core 10 · Npgsql · **PostgreSQL 17** |
| Validation | FluentValidation |
| Auth | Argon2id · TOTP 2FA · serverdə saxlanılan giriş ([ADR-0009](adr/0009-admin-panel.md)) |
| Logging | Serilog (structured) |
| Resilience | Microsoft.Extensions.Http.Resilience (Polly) |
| iCal | Ical.Net |
| Scheduler | `BackgroundService` + `PeriodicTimer` |
| Test | xUnit · FluentAssertions · NSubstitute · Testcontainers · NetArchTest |
| Chat (gələcək) | SignalR |

Əsaslandırma: [ADR-0001](adr/0001-backend-dotnet.md) · [ADR-0002](adr/0002-postgresql-only.md) · [ADR-0003](adr/0003-no-mediatr.md)

---

## 3. Sistem görünüşü

```
┌──────────────┐   HTTPS    ┌──────────────────────┐
│  React SPA   │───────────▶│  ASP.NET Core API    │
└──────────────┘◀───────────└──────┬───────────────┘
                                   │
                    ┌──────────────┼──────────────┐
             ┌──────▼─────┐ ┌──────▼──────┐ ┌────▼─────┐
             │ PostgreSQL │ │ Sync Worker │ │ iCal out │
             └────────────┘ └──────┬──────┘ └──────────┘
                                   │ allowlist + Polly
                            ┌──────▼──────┐
                            │ OTA feeds   │
                            └─────────────┘
```

---

## 4. Qatlar (Clean Architecture)

Asılılıq **həmişə içəriyə**. Domain heç nədən asılı deyil.

```
Api → Infrastructure → Application → Domain
```

| Layihə | İcazəli asılılıqlar |
|---|---|
| `QubaGarden.Domain` | **heç biri** — nə EF, nə ASP.NET, nə HttpClient |
| `QubaGarden.Application` | yalnız `Domain` |
| `QubaGarden.Infrastructure` | `Application` + `Domain` |
| `QubaGarden.Api` | hamısı — yalnız composition root kimi |
| `QubaGarden.Worker` | `Application` + `Infrastructure` |
| `QubaGarden.Bot` | `Application` + `Infrastructure` |

Bu qayda sənəddə qalmır — `QubaGarden.Architecture.Tests`-də **NetArchTest ilə məcburi edilir**. Testi dəyişərək keçirmək qadağandır; kod düzəldilir.

### SOLID

| Prinsip | Bu layihədə |
|---|---|
| **S**RP | `IcsParser` parse edir · `OccupancyCalculator` hesablayır · `BlockRepository` saxlayır |
| **O**CP | Yeni platforma → `Channel` enum-a dəyər + bir adapter; use case-lər dəyişmir |
| **L**SP | Hər `ICalendarFeedClient` eyni müqaviləyə tabedir; testdə fake əvəz edir |
| **I**SP | `IBlockReader` / `IBlockWriter` ayrıdır — export endpoint-i yazma icazəsi almır |
| **D**IP | Use case interfeysdən asılıdır, EF-dən yox; bağlama `Program.cs`-də |

---

## 5. Qovluq strukturu

Monorepo konvensiyası (Turborepo / Nx üslubu): hər işlək tətbiq `apps/` altında.

```
Home-Showcase/
├── apps/
│   ├── web/                           # React SPA (Vite)
│   │   ├── public/                    # statik fayllar, media
│   │   ├── src/
│   │   │   ├── components/ui/
│   │   │   ├── hooks/
│   │   │   ├── lib/
│   │   │   ├── pages/
│   │   │   ├── availability.ts
│   │   │   ├── i18n.ts
│   │   │   └── media.ts
│   │   ├── index.html
│   │   ├── package.json               # @workspace/web
│   │   ├── tsconfig.json
│   │   └── vite.config.ts
│   │
│   └── api/                           # .NET 10 solution
│       ├── QubaGarden.slnx
│       ├── Directory.Build.props      # nullable, warnings-as-errors, analizatorlar
│       ├── Directory.Packages.props   # mərkəzi paket versiyaları (CPM)
│       ├── src/
│       │   ├── QubaGarden.Domain/         # entity, VO, OccupancyCalculator — asılılıq YOX
│       │   ├── QubaGarden.Application/    # use case + port interfeysləri
│       │   ├── QubaGarden.Infrastructure/ # EF, iCal, auth, audit
│       │   ├── QubaGarden.Api/            # ASP.NET Core host, endpoint, DI
│       │   └── QubaGarden.Worker/         # dövri sinxronizasiya (BackgroundService)
│       └── tests/
│           ├── QubaGarden.Domain.Tests/
│           ├── QubaGarden.Application.Tests/
│           ├── QubaGarden.Architecture.Tests/   # qat qaydaları (NetArchTest)
│           └── QubaGarden.Integration.Tests/    # Testcontainers + real Postgres
│
├── docs/
│   ├── ARCHITECTURE.md                # bu fayl
│   ├── SECURITY.md
│   ├── ROADMAP.md
│   └── adr/                           # qərar qeydləri
│
├── api/                               # köhnə serverless proxy — Mərhələ 1-də silinir
├── CLAUDE.md                          # AI agent qaydaları (root-da olmalıdır)
├── README.md
├── package.json                       # workspace skriptləri
├── pnpm-workspace.yaml
└── tsconfig.base.json
```

### Qovluq qaydaları

| Qayda |
|---|
| Hər işlək tətbiq `apps/` altında — `web`, `admin`, `api` |
| `packages/` yalnız ilk **həqiqi** paylaşılan paket yaranda əlavə olunur — boş skelet qovluq yaradılmır |
| .NET öz konvensiyasını saxlayır: `src/` + `tests/` + `.slnx` solution kökündə |
| Sənədlər `docs/` altında; istisna `CLAUDE.md` və `README.md` — alətlər onları root-da axtarır |
| Hər ADR ayrı fayl, nömrələnmiş, dəyişdirilmir |
| `bin/`, `obj/`, `dist/`, `node_modules/` commit edilmir |

## 6. Domain modeli

### Unit

```
FLOOR_1 · FLOOR_2 · WHOLE_HOUSE (tərkib: FLOOR_1 + FLOOR_2)
```

### Channel

```
AIRBNB · BOOKING · VRBO · DIRECT
```

`DIRECT` = telefon / WhatsApp / admin paneldən əl ilə.

### ChannelListing

| Sahə | İzah |
|---|---|
| `Channel`, `Unit` | hansı platforma, hansı bölmə |
| `ExternalId` | platformadakı elan ID-si |
| `ExportTokenHash` | bizim feed-imizə giriş tokeninin SHA-256 hash-i; tokenin özü (**SIRR**, 32 bayt) saxlanılmır |
| `IsActive`, `LastSyncedAt`, `LastError` | sinxronizasiya statusu |

O platformanın iCal ünvanı (**SIRR**) cədvəldə saxlanılmır — mühit dəyişənindədir: `Channels__{Kanal}__{Bölmə}__ImportUrl`.

Hazırkı xəritə:

| Channel | FLOOR_1 | FLOOR_2 | WHOLE_HOUSE |
|---|---|---|---|
| Airbnb | ✅ `1721700918778425393` | ✅ `1720411060516391898` | ✅ `1726596390666088734` |
| Booking | ✅ | ✅ | ❌ |
| VRBO | ✅ `5612363` | ❌ | ❌ |

### Block

| Sahə | İzah |
|---|---|
| `UnitId` | hansı bölmə |
| `Range` | `start_date` + `end_date` — `[başlanğıc, son)`, yarıaçıq. Niyə `daterange` yox: [ADR-0007](adr/0007-two-date-columns.md) |
| `Source` | `Manual` \| `Channel` |
| `SourceChannel` | `Channel` olduqda hansı platforma |
| `ExternalUid` | iCal `VEVENT UID` — təkrar idxalı önləyir |
| `Note`, `CreatedBy`, `CreatedAt` | audit |

### AuditLog

Təqvimə hər toxunuş: kim, nə vaxt, hansı bölmə, hansı aralıq, köhnə → yeni. **Append-only.**

---

## 7. Sinxronizasiya məntiqi

### 7.1 Occupancy hesablaması

Tərkib münasibəti: `WHOLE_HOUSE ⊃ { FLOOR_1, FLOOR_2 }`

1. **Övlad dolu → valideyn dolu** — FLOOR_1 tutulubsa, WHOLE_HOUSE satıla bilməz
2. **Valideyn dolu → övladlar dolu** — WHOLE_HOUSE tutulubsa, nə FLOOR_1, nə FLOOR_2
3. **Qardaşlar bir-birinə təsir etmir** — FLOOR_2 tutulması FLOOR_1-i bağlamır

```
EffectiveOccupancy(unit) =
      OwnBlocks(unit)
    ∪ OwnBlocks(Ancestors(unit))
    ∪ OwnBlocks(Descendants(unit))
```

| Bölmə | Doluluq mənbəyi |
|---|---|
| `FLOOR_1` | öz blokları ∪ `WHOLE_HOUSE` |
| `FLOOR_2` | öz blokları ∪ `WHOLE_HOUSE` |
| `WHOLE_HOUSE` | öz blokları ∪ `FLOOR_1` ∪ `FLOOR_2` |

`QubaGarden.Domain`-də **saf funksiyadır** — I/O yoxdur, tam test olunur.

### 7.2 Export — hədəfə görə feed

```
ExportFeed(unit, targetChannel) =
      EffectiveOccupancy(unit)
    ∖ { block : block.SourceChannel == targetChannel }
```

Hər platforma **öz məlumatını geri almır**. Bu, "kabus blok" dövrəsini qırır.
Əsaslandırma və alternativlər: [ADR-0004](adr/0004-target-aware-ical-feeds.md)

```
GET /ical/{unit}.ics?token=<ExportToken>
```

Token hansı platformaya aid olduğunu bildirir — ayrıca parametr lazım deyil.

### 7.3 Polling

`QubaGarden.Worker` hər **2 dəqiqədən** bir (`Sync:Interval`), hər aktiv `ChannelListing` üçün:

1. Feed-i çək — timeout 10 san, Polly retry (3 cəhd, exponential backoff + jitter)
2. `Ical.Net` ilə parse et → `(Uid, DateRange)` siyahısı
3. DB-dəki `Source == Channel && SourceChannel == X` bloklarla müqayisə et
4. Fərqi tətbiq et: yeni → əlavə, itmiş → sil
5. `Manual` bloklara **toxunma**
6. Audit log-a yaz, `LastSyncedAt` yenilə

Yalnız platformanın öz rezervasiyası götürülür ([ADR-0008](adr/0008-hub-only-own-reservations.md)). Ləğv 3 ardıcıl uğurlu oxunuşla təsdiqlənir; bir elanda birdən 5-dən çox ləğv tətbiq olunmur.

> ⚠️ **Uğursuz çəkilişdə heç nə silinmir.** Şəbəkə xətası rezervasiyanın ləğvi demək deyil. Yalnız HTTP 200 + uğurlu parse blok silməyə əsas verir. Ardıcıl 3 xətadan sonra admin panelə xəbərdarlıq.

### 7.4 Gecikmə

Airbnb idxal edilmiş təqvimləri saatda bir dəfədən seyrək yeniləyir; Booking və VRBO da dərhal deyil.

> **Sayt → platforma** istiqamətində **1–4 saat** gecikmə normaldır və bizim nəzarətimizdə deyil. Gün dolanda bot platformanın yeniləmə səhifəsini göndərir: orada düymə təqvimi saniyələrə oxudur ([ADR-0019](adr/0019-remind-to-refresh-platforms.md)).

Bu müddətdə nəzəri ikiqat rezervasiya riski qalır. Ani sinxronizasiya yalnız rəsmi partner API-ları ilə mümkündür (Airbnb Partner API, Booking Connectivity API) — ayrıca müqavilə və sertifikasiya tələb edirlər.

---

## 8. Admin panel

Ayrı proses: `QubaGarden.Admin` + `apps/admin` ([ADR-0009](adr/0009-admin-panel.md)) · cookie session · Argon2id · **TOTP 2FA məcburi** · lockout · rate limit → [SECURITY.md](SECURITY.md)

| Funksiya | Təsvir |
|---|---|
| Şəkil və video | Yuxarı karusel, mərtəbələrin karuseli və videosu; əvvəlki hala qaytarma. Yüklənən videonun 480/720/1080 nüsxələrini server arxa planda hazırlayır (`deploy/server/convert-videos.sh`), sayt ekrana uyğununu seçir (`videoSources.ts`) |
| Otaq şəkilləri | Hər otağın şəkilləri mərtəbənin şəkillərindən seçilir; boş otaq saytın öz şəkillərini göstərir (`roomPhotos.ts`) |
| Mətnlər | Saytın və 3D evin yazıları üç dildə, telefon və WhatsApp nömrəsi; əvvəlki hala və ilkin mətnə qaytarma |
| Dil | Panelin özü AZ, EN və RU dilində; yazılar `apps/admin/src/messages.ts`-dədir |
| Təqvim | Bölmə seçilir, günlər mənbəyə görə rəngli |
| Blok əlavə et | Bölmə + aralıq + qeyd, **təsir önizləməsi ilə** |
| Blok sil | Yalnız `Manual`; platforma blokları yalnız platformada silinir |
| Sinxronizasiya statusu | Hər feed: son uğur, son xəta, element sayı |
| Audit jurnalı | Filtr və axtarışla |
| Əl ilə sinxronizasiya | "İndi yenilə" (rate limited) |
| Token idarəsi | `ExportToken` rotasiyası (təsdiq tələb edir) |

### Kritik UX qaydası

Blok yazılmazdan əvvəl **nə bağlanacağı göstərilir**:

> *3–5 yanvar, 1-ci mərtəbə bloklanacaq.*
> *Bu həm də bağlayacaq: Airbnb 1-ci mərtəbə · Airbnb bütün ev · Booking 1-ci mərtəbə · VRBO 1-ci mərtəbə.*

Təsadüfi geniş bloklama bu layihədə ən bahalı səhvdir.

---

## 9. Chat (gələcək)

Qonaqlar chat vasitəsilə sorğu göndərsin və rezervasiya etsin.

- SignalR stack seçimində hesaba alınıb
- `Reservation` entity-si domain-də əvvəlcədən modelləşdirilir
- Chat **heç vaxt birbaşa blok yarada bilməz** — yalnız `Pending` sorğu yaradır, admin təsdiqləyir
- Chat input-u birbaşa DB sorğusuna və ya xarici API-ya ötürülmür
- Rate limiting və abuse qoruması ilk versiyadan

---

## 10. Deployment

### Hazırkı vəziyyət (yalnız frontend)

| | |
|---|---|
| Host | **Vercel** — komanda `QubaGarden` (Hobby), layihə `quba-garden-landing-page-rental-site` |
| Domen | `www.qubagarden.com` (Cloudflare arxasında) |
| Deploy | `main` branch-ına push → avtomatik |
| Build | `vercel.json` ilə idarə olunur (repo kökündə) |
| Root Directory | **boş** — panel ayarıdır, `vercel.json`-dan idarə edilə bilmir |
| Serverless funksiya | `api/availability.js` → `/api/availability` |
| Environment Variables | **boşdur** — bax [K-1](ROADMAP.md) |

> Build ayarları repodadır ki, panelin içində gizli qalmasın.
> **Root Directory istisnadır** — Vercel onu yalnız paneldən oxuyur.

### Hədəf vəziyyət (backend əlavə olunandan sonra)

| Servis | Təsvir | Host |
|---|---|---|
| `web` | statik React build | Vercel |
| `api` | ASP.NET Core (Kestrel) | müvəqqəti: sahibkarın serveri, nginx arxasında |
| `worker` | BackgroundService — ayrıca proses | müvəqqəti: sahibkarın serveri, systemd ([deploy/server](../deploy/server/README.md)) |
| `postgres` | managed PostgreSQL | **açıq sual** |

**Daimi backend host-u hələ seçilməyib.** Vercel uzunömürlü .NET prosesi üçün uyğun deyil — worker daimi işləməlidir, Postgres isə persistent storage tələb edir. Namizədlər: Railway, Fly.io, Hetzner + Coolify, Azure App Service. Qərar [ADR-0006] olaraq yazılacaq.

**Free tier kifayət etmir.**

### Mühit dəyişənləri

```
ConnectionStrings__Postgres=
Security__DataProtectionKeyPath=
Auth__TotpIssuer=
Channels__Airbnb__Floor1__ImportUrl=
Channels__Airbnb__Floor2__ImportUrl=
Channels__Airbnb__Whole__ImportUrl=
Channels__Booking__Floor1__ImportUrl=
Channels__Booking__Floor2__ImportUrl=
Channels__Vrbo__Floor1__ImportUrl=
Outbound__AllowedHosts=
PublicBaseUrl=
```

### Mühitlər

| Mühit | DB | OTA bağlantıları | Kim dəyişə bilər |
|---|---|---|---|
| `local` | Docker Postgres | real feed, yalnız oxuma (`.env`) | hamı |
| `staging` | ayrıca managed DB | test feed | hamı |
| `production` | managed Postgres | real feed | yalnız sahibkar təsdiqi ilə |
