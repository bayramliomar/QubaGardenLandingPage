# Təhlükəsizlik qaydaları

> Bu qaydalar müzakirə mövzusu deyil. Pozuntu = release bloklanır.
>
> Əlaqəli: [ARCHITECTURE.md](ARCHITECTURE.md) · [ROADMAP.md](ROADMAP.md) · [CLAUDE.md](../CLAUDE.md)
>
> Versiya 1.0 · 2026-12-20

---

## 1. Client tərəfdə heç bir sirr olmamalıdır

> **Qızıl qayda:** brauzerə gedən hər şey publikdir. Minify, obfuscate, base64 — heç biri gizlətmə deyil.

| Qayda |
|---|
| Vite bundle-a yalnız **public** dəyərlər düşür; `VITE_` prefiksi yalnız ictimai məlumat üçün |
| iCal URL, token, API açar, connection string — client koduna **heç vaxt** |
| Production build-də **source map dərc edilmir** (`build.sourcemap: false`) |
| `console.log` ilə məlumat çap edilmir; production build-də `esbuild.drop` ilə silinir |
| API cavablarında sirrlər maskalanır: `…a5ae****` |
| Admin UI-da token yalnız **bir dəfə**, yaradılan anda göstərilir |

### CI-də məcburi yoxlama

Build-dən sonra bundle skan olunur. Sirr naxışı tapılarsa build **fail** olur:

```bash
grep -nE 'calendar/ical/|ical\.booking\.com|icalendar/[a-f0-9]{32}|\?t=[a-f0-9]{32}' \
     apps/web/dist/public/assets/*.js && exit 1
```

Sənəd yazmaq yaxşıdır, avtomatik qapı daha yaxşıdır. Bu yoxlama [K-1](ROADMAP.md) probleminin təkrarlanmasına imkan vermir.

---

## 2. Proxy — URL yox, identifikator

**Köhnə (yanlış):**
```
GET /api/availability?url=https://www.airbnb.com/calendar/ical/…?t=SECRET
```

**Yeni (düzgün):**
```
GET /api/availability/floor1
```

Server hansı feed olduğunu konfiqurasiyadan özü bilir. Nəticə:
- Token heç vaxt client-ə getmir
- **SSRF səthi yox olur** — kənardan URL qəbul edilmir
- Keşləmə mümkün olur (5 dəq), OTA-lara yük azalır

Əsaslandırma: [ADR-0005](adr/0005-proxy-by-identifier.md)

---

## 3. Sirlərin idarəsi

| Qayda |
|---|
| Dev-də repo kökündəki `.env` (git-ignored); prod-da environment variable |
| `.env`, sirr daşıyan `appsettings.*.json` **commit edilmir**; `.env.example` yalnız boş açarlar |
| Sirr sızarsa — **dərhal rotate**, "sonra" yoxdur |
| `gitleaks` pre-commit hook + CI-də |
| Serilog redaction məcburi — sirr log-a düşmür |
| ASP.NET Data Protection açarları persistent storage-da |

---

## 4. Autentifikasiya və icazə

| Qayda |
|---|
| Parol: **Argon2id** (≥19 MiB memory, 2 iterations, 1 parallelism) — Identity-nin default PBKDF2-si əvəzlənir |
| **TOTP 2FA məcburidir** — admin üçün istisna yoxdur |
| Cookie: `HttpOnly` + `Secure` + `SameSite=Lax`, 8 saat sliding session |
| Session ID girişdən sonra **rotate edilir** (session fixation) |
| Bir IP-dən 3 uğursuz cəhd (24 saatda) → panel bu IP-yə həmişəlik 404; yalnız `/unblock` (bot) və ya `admin.sh unblock` açır |
| Lockout: müxtəlif IP-lərdən 5 uğursuz cəhd → 15 dəq blok |
| Rate limit: login IP başına 5 / 15 dəq |
| Authorization **policy-based**; `[Authorize]` default, açıq endpoint `[AllowAnonymous]` ilə **açıq şəkildə** işarələnir |
| Uğurlu və uğursuz bütün girişlər audit log-a |

---

## 5. Nəqliyyat və header-lər

| Qayda |
|---|
| Yalnız HTTPS; HTTP → 301; **HSTS** (`max-age=31536000; includeSubDomains; preload`) |
| **CSP** — `default-src 'self'`, inline script **qadağan**, nonce istifadə olunur |
| `X-Content-Type-Options: nosniff` · `X-Frame-Options: DENY` · `Referrer-Policy: strict-origin-when-cross-origin` · `Permissions-Policy` |
| **CORS** yalnız `https://qubagarden.com`; wildcard `*` qadağan |
| Server banner silinir |

---

## 6. Giriş məlumatlarının validasiyası

| Qayda |
|---|
| Hər sərhəd FluentValidation ilə: HTTP body, query, route, env, **xarici iCal feed** |
| **Mass assignment qadağan** — HTTP body birbaşa entity-yə bind edilmir, yalnız DTO |
| Cavablarda entity qaytarılmır — yalnız DTO |
| Tarix aralığı limiti: tək blok ≤ 365 gün; >7 gün admin təsdiqi |
| Fayl yükləmə: tip, ölçü, məzmun yoxlanışı; icra olunan uzantılar rədd |

---

## 7. Verilənlər bazası

| Qayda |
|---|
| Prod DB-də **əl ilə SQL icra edilmir** |
| Sxem dəyişikliyi yalnız versiyalanmış EF migration ilə; əvvəlcə staging |
| `DROP TABLE`, `TRUNCATE`, `WHERE`-siz `DELETE` — code review-da avtomatik rədd |
| Tətbiq DB istifadəçisi `SUPERUSER` deyil; yalnız `SELECT/INSERT/UPDATE/DELETE` + öz sxemi |
| Raw SQL yalnız əsaslandırma ilə və **həmişə parametrli** — string konkatenasiya qadağan |
| Həftəlik avtomatik, kilidli backup (sahibkarın qərarı: 2026-12-25); açan açar serverdə saxlanılmır; **bərpa rübdə bir test edilir** (test edilməmiş backup = backup yoxdur) |
| Bütün yazılar repository vasitəsilə; use case-dən kənarda DbContext-ə toxunulmur |
| `EXCLUDE USING gist` constraint — eyni mənbədən üst-üstə düşən blok DB səviyyəsində rədd |

---

## 8. Xarici şəbəkə

| Qayda |
|---|
| Çıxış **allowlist** ilə: `www.airbnb.com`, `ical.booking.com`, `www.vrbo.com`; yalnız `QubaGarden.Bot` üçün `api.telegram.org` (sahibkarın icazəsi: 2026-12-24); yalnız `QubaGarden.Api` üçün `api.anthropic.com` (sahibkarın icazəsi: 2026-12-26) və `smtp.gmail.com` (sahibkarın icazəsi: 2026-12-27) |
| Allowlist-ə yeni host → **sahibkarın yazılı icazəsi** |
| İstifadəçinin verdiyi URL server tərəfindən **heç vaxt** sərbəst çəkilmir |
| Hər çıxış sorğusunda timeout + retry limiti + circuit breaker |
| Üçüncü tərəf analytics, tracking, CDN script-i — icazəsiz əlavə edilmir |
| Telemetriya göndərən paket aşkarlanarsa — dərhal çıxarılır |

---

## 9. Məlumat bütövlüyü

| Qayda |
|---|
| **Heç bir avtomatik proses qonaq rezervasiyasını ləğv edə bilməz** |
| Platforma bloku yalnız uğurlu + parse olunmuş feed cavabından sonra silinir |
| Şəbəkə xətası → heç nə silinmir, xəbərdarlıq verilir |
| `Manual` bloklara sinxronizasiya toxunmur |
| Bütün təqvim dəyişiklikləri append-only audit log-a |
| Kütləvi əməliyyat üçün təsdiq addımı məcburi |

---

## 10. Xəta idarəsi

| Qayda |
|---|
| Production-da stack trace, SQL, daxili yol **heç vaxt** client-ə qaytarılmır |
| Standart `ProblemDetails` formatı + korrelyasiya ID-si |
| İstifadəçiyə ümumi mesaj, log-a tam detal |
| Login xətası "istifadəçi yoxdur" / "parol səhvdir" fərqini **açmır** (user enumeration) |

---

## 11. Asılılıqlar

| Qayda |
|---|
| Frontend: `minimumReleaseAge: 1440` **söndürülmür** |
| Backend: Central Package Management (`Directory.Packages.props`) + `packages.lock.json` |
| CI: `dotnet list package --vulnerable --include-transitive` → high/critical = fail |
| CI: `pnpm audit` → high/critical = fail |
| Yeni asılılıq əsaslandırma tələb edir — hər paket bir risk səthidir |
| `TreatWarningsAsErrors`, `Nullable=enable` söndürülmür |

---

## 12. Şəxsi məlumatlar

| Qayda |
|---|
| Minimum toplama: ad, əlaqə, tarix. Pasport, kart məlumatı **saxlanılmır** |
| Qonaq məlumatı log-a düşmür |
| Sayta girənin IP ünvanı 30 gündən sonra silinir, yalnız paneldə görünür ([ADR-0011](adr/0011-visit-statistics.md)) |
| Saytdakı söhbət 30 gündən sonra silinir, Claude-a göndərildiyi pəncərədə yazılıb ([ADR-0012](adr/0012-site-chat.md)) |
| Saxlama müddəti: rezervasiyadan 24 ay sonra anonimləşdirmə |
| Admin paneldə qonaq məlumatına baxış da audit olunur |

---

## 13. Keyfiyyət qapıları

### Definition of Done

- [ ] Domain məntiqi üçün unit test var
- [ ] Use case üçün test var
- [ ] DB-yə toxunan hissə üçün Testcontainers integration testi var
- [ ] `dotnet build` xəbərdarlıqsız keçir
- [ ] Arxitektura testləri keçir
- [ ] Bundle secret-scan keçir
- [ ] Migration yazılıb və staging-də işə salınıb
- [ ] Rollback planı var

### Test piramidası

```
      ╱ Integration ╲      az — real Postgres, real HTTP
    ╱   Application   ╲    orta — use case, fake port
  ╱      Domain         ╲  çox — saf məntiq, sürətli
```

`Domain` örtmə hədəfi **≥90%**. Digərlərində rəqəm hədəfi yoxdur — kritik yollar örtülməlidir.

### Arxitektura testləri

`QubaGarden.Architecture.Tests` (NetArchTest) məcburi edir:

```
Domain      →  Microsoft.EntityFrameworkCore*  istinad etmir
Domain      →  Microsoft.AspNetCore*           istinad etmir
Domain      →  System.Net.Http                 istinad etmir
Application →  Infrastructure                  istinad etmir
Endpoint    →  birbaşa DbContext işlətmir
```

Bu testlər qatların zamanla sürüşməsinin qarşısını alır.

---

## 14. Təsdiq tələb edən əməliyyatlar

Heç vaxt avtomatik icra edilmir — sahibkarın açıq təsdiqi lazımdır:

1. Production-da migration
2. OTA hesabında istənilən ayar dəyişikliyi
3. iCal token rotasiyası
4. Allowlist-ə yeni host
5. 7 gündən uzun aralığın bloklanması
6. Kütləvi blok silinməsi
7. Yeni xarici servis inteqrasiyası
8. Təhlükəsizlik ayarının zəifləməsi
9. Production-a ilk deploy
