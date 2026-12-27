# CLAUDE.md — Quba Garden Resort

> Bu repoda işləyən **hər AI agent** üçün məcburi qaydalar.
>
> Quruluş: [ARCHITECTURE.md](docs/ARCHITECTURE.md) · Təhlükəsizlik: [SECURITY.md](docs/SECURITY.md) · Açıq borclar: [ROADMAP.md](docs/ROADMAP.md) · Qərarlar: [docs/adr/](docs/adr/)

---

## Layihə

`qubagarden.com` — Quba Garden Resort saytı və onu **çoxkanallı təqvim mərkəzinə (hub)** çevirən backend.
Sinxronlaşdığı platformalar: **Airbnb · Booking.com · VRBO**

| Hissə | Stack |
|---|---|
| Frontend | React 19 · TypeScript · Vite 7 · Tailwind 4 · wouter |
| Backend | **.NET 10 · ASP.NET Core Minimal API · EF Core · PostgreSQL** |

---

## 🚫 HEÇ VAXT

| Qadağa | Səbəb |
|---|---|
| Sirri client koduna / Vite bundle-a qoymaq | Brauzerə gedən hər şey publikdir |
| `.env`, `appsettings.Production.json`, token, credential **oxumaq, log-lamaq, çap etmək** | Sızma riski |
| Production DB-də əl ilə SQL icra etmək və ya sxem dəyişmək | Bərpası olmayan zərər |
| Allowlist-dən kənar hosta sorğu göndərmək | Yalnız `www.airbnb.com`, `ical.booking.com`, `www.vrbo.com`; bot üçün `api.telegram.org`; saytdakı söhbət üçün `api.anthropic.com`; əməkdaşlıq məktubları üçün `smtp.gmail.com` |
| OTA hesablarında ayar dəyişmək | Sahibkarın icazəsi şərtdir |
| Rezervasiya ləğv etmək, qiymət dəyişmək, elan deaktiv etmək | Birbaşa maliyyə zərəri |
| Mövcud blokları "təmizləmək" adı ilə silmək | Dolu günlər açıla bilər |
| Yeni xarici servis / SDK / analytics inteqrasiya etmək | Yeni risk səthi |
| `minimumReleaseAge`, `TreatWarningsAsErrors`, `Nullable` zəiflətmək | Təhlükəsizlik nəzarəti |
| Test skip etmək, `#pragma warning disable`, `@ts-ignore` yazmaq | Problemi gizlədir, həll etmir |

---

## ✅ HƏMİŞƏ

- Dəyişiklikdən əvvəl mövcud kodu **oxu** — təxmin etmə
- `local` / `staging`-də işlə; `production` yalnız açıq təsdiqlə
- Təqvimə təsir edən dəyişiklikdən əvvəl **təsir önizləməsi** ver
- Hər use case üçün test yaz
- Nəticəni **dürüst** bildir — işləmirsə, "işləyir" demə
- Şübhə varsa — **soruş**

---

## Taska başlamazdan əvvəl izah

Hər taskın **ilk addımı** izahdır. Kod bundan sonra yazılır. Ardıcıllıq dəyişmir:

**A. Mənzərə** (sadə dildə, kod adları olmadan)
1. **Məqsəd:** layihədə son nəticə nədir
2. **Cari vəziyyət:** nə hazırdır, nə hazır deyil
3. **Növbəti addım:** indi nə edirik
4. **Mahiyyəti:** bu addım niyə lazımdır, onsuz nə baş verir

**B. Kod planı** (texniki dildə)
5. **Addımlar:** hansı fayl/sinif, nə dəyişir, nəticə nədir. Ən çoxu 7 maddə
6. **Bitmə şərti:** iş nə vaxt hazır sayılır
7. **Suallar:** məlum olmayan məsələlər

Qeyri-müəyyən ifadə yazılmır: "bəzi", "lazım olsa", "təxminən", "və s.", "yaxşılaşdırmaq". Əvəzinə dəqiq ad, rəqəm və şərt yazılır.

---

## Təsdiq tələb edən əməliyyatlar

Heç vaxt avtomatik icra edilmir:

1. Production-da migration
2. OTA hesabında istənilən ayar dəyişikliyi
3. iCal token rotasiyası
4. Allowlist-ə yeni host
5. 7 gündən uzun aralığın bloklanması
6. Kütləvi blok silinməsi
7. Yeni xarici servis inteqrasiyası
8. Təhlükəsizlik ayarının zəifləməsi

---

## Arxitektura qaydası

Asılılıq **həmişə içəriyə**:

```
Api → Infrastructure → Application → Domain
```

`QubaGarden.Domain` heç nədən asılı deyil — nə EF, nə ASP.NET, nə HttpClient.

Bu, `QubaGarden.Architecture.Tests`-də NetArchTest ilə məcburi edilir.
**Testi dəyişərək keçirmə — kodu düzəlt.**

**Bir sinif, bir məsuliyyət.** `LandingPage.tsx` (1312 sətir) bu qaydanın pozulma nümunəsidir.

---

## Domain məntiqi — ən vacib qayda

```
WHOLE_HOUSE ⊃ { FLOOR_1, FLOOR_2 }
```

1. Övlad dolu → valideyn dolu
2. Valideyn dolu → bütün övladlar dolu
3. **Qardaşlar bir-birinə təsir etmir** — FLOOR_2 tutulması FLOOR_1-i bağlamır

Export feed-i **həmişə** hədəf platformanın öz bloklarını çıxarır:

```
ExportFeed(unit, target) = EffectiveOccupancy(unit) ∖ { b : b.SourceChannel == target }
```

Bu qayda pozulsa "kabus bloklar" yaranır və dolu görünən günlər heç vaxt açılmır.
Səbəb və alternativlər: [ADR-0004](docs/adr/0004-target-aware-ical-feeds.md)

---

## Sinxronizasiya təhlükəsizliyi

- Feed çəkilişi **uğursuz olarsa heç nə silinmir** — şəbəkə xətası ləğv demək deyil
- Blok silinməsi yalnız HTTP 200 + uğurlu parse-dan sonra
- `Manual` bloklara sinxronizasiya **heç vaxt** toxunmur
- Hər dəyişiklik append-only audit log-a yazılır

---

## Komandalar

```bash
pnpm dev          # frontend dev server
pnpm build        # frontend build
pnpm typecheck    # TypeScript yoxlaması
pnpm test         # proxy və sayt testləri (api/, apps/web/src)

cd apps/api
docker compose up -d                       # lokal Postgres
dotnet build                               # backend
dotnet test                                # bütün testlər (Postgres işləməlidir)
dotnet ef database update \
  --project src/QubaGarden.Infrastructure  # migration tətbiq et (lokal; ConnectionStrings__Postgres tələb edir)

# admin panel — http://localhost:5200 (əvvəlcə kökdə: pnpm build:admin)
dotnet run --project src/QubaGarden.Admin
dotnet run --project src/QubaGarden.Api      # saytın məzmunu, http://localhost:5127
# şifrə qurmaq üçün birdəfəlik link; "lock" bütün girişləri bağlayır
dotnet run --project src/QubaGarden.Admin -- setup-link

# sinxronizasiya worker-i — .env-dəki feed-lərlə, yalnız oxuyur
cd src/QubaGarden.Worker
DOTNET_ENVIRONMENT=Development node --env-file=../../../../.env \
  -e 'require("child_process").spawn("dotnet",["run"],{stdio:"inherit"})'
```

> İşə başlamazdan əvvəl [ROADMAP.md](docs/ROADMAP.md)-dəki açıq borclara bax — K-1 və K-2 kritikdir.
