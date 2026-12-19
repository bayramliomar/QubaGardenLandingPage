# ADR-0001 — Backend .NET-də yazılır

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Sayt hazırda yalnız React SPA-dır, backend yoxdur. Təqvim mərkəzi (hub) üçün backend lazımdır: verilənlər bazası, admin autentifikasiyası, iCal import/export, dövri sinxronizasiya, gələcəkdə chat.

Komanda .NET ilə işləməyi seçib.

## Qərar

Backend **.NET 10 (LTS)** üzərində, **ASP.NET Core Minimal API** ilə yazılır.

Əlavə seçimlər:

| Sahə | Seçim | Səbəb |
|---|---|---|
| ORM | EF Core 10 + Npgsql | Migration, change tracking, `daterange` dəstəyi |
| Validation | FluentValidation | DTO-lara bağlı, test edilə bilən |
| Auth | ASP.NET Core Identity + Argon2id + TOTP | Identity-nin daxili 2FA-sı var; parol hasher-i əvəzlənir |
| Logging | Serilog | Structured JSON, redaction dəstəyi |
| Resilience | Microsoft.Extensions.Http.Resilience (Polly) | Retry, timeout, circuit breaker |
| iCal | Ical.Net | RFC 5545 parse + generate |
| Scheduler | `BackgroundService` + `PeriodicTimer` | Tək worker üçün kifayətdir |
| Test | xUnit · FluentAssertions · NSubstitute · Testcontainers | Integration testləri real Postgres-də |

## Nəticələr

**Müsbət**
- .NET 10 LTS — 2028-ə qədər təhlükəsizlik yeniləmələri
- Güclü tip sistemi + `nullable enable` → null xətaları kompilyasiyada tutulur
- SignalR gələcək chat üçün hazır həlldir
- Testcontainers ilə real Postgres-ə qarşı test — in-memory provider-in yalançı keçidləri olmur

**Mənfi**
- Frontend TypeScript, backend C# — iki dil, iki ekosistem
- .NET container Node-dan ağırdır; backend üçün ödənişli host tələb olunur (host seçimi hələ açıqdır — bax [ARCHITECTURE.md §10](../ARCHITECTURE.md))
- Komanda hər iki tərəfi saxlamalıdır

**Azaldıcı tədbirlər**
- OpenAPI sxemindən TypeScript client generasiyası — tip uyğunsuzluğunun qarşısını alır
- `Directory.Build.props`-da `TreatWarningsAsErrors` — keyfiyyət sürüşməsini dayandırır

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **Node.js + Fastify** | Tək dil üstünlüyü var, amma komanda .NET seçdi |
| **Dapper** | EF Core migration və change tracking verir; performans darlığı *ölçüldükdə* qarışıq istifadə mümkündür |
| **Swashbuckle** | .NET 9-dan şablonlardan çıxarılıb; `Microsoft.AspNetCore.OpenApi` + Scalar əvəzləyir |
| **JWT** | Admin panel üçün cookie sadədir və revoke etmək asandır |
