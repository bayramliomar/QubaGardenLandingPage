# Quba Garden Resort

Quba Garden Resort üçün sayt və çoxkanallı təqvim sinxronizasiya sistemi.
Elan platformaları: **Airbnb · Booking.com · VRBO**

## Quruluş

```
apps/web/     React 19 + TypeScript + Vite 7 + Tailwind 4
apps/api/      .NET 10 · ASP.NET Core · EF Core · PostgreSQL
docs/         Arxitektura, təhlükəsizlik, yol xəritəsi, ADR-lər
```

## Başlamaq

```bash
# Frontend
pnpm install
pnpm dev            # dev server
pnpm build          # production build
pnpm typecheck

# Backend
cd apps/api
dotnet build
dotnet test
```

## Sənədlər

| Fayl | Məzmun |
|---|---|
| [CLAUDE.md](CLAUDE.md) | AI agentlər üçün məcburi qaydalar |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Qatlar, domain modeli, sinxronizasiya məntiqi |
| [docs/SECURITY.md](docs/SECURITY.md) | Təhlükəsizlik qaydaları və keyfiyyət qapıları |
| [docs/ROADMAP.md](docs/ROADMAP.md) | Mərhələlər və açıq borclar |
| [docs/adr/](docs/adr/) | Arxitektura qərar qeydləri |

> ⚠️ İşə başlamazdan əvvəl [docs/ROADMAP.md](docs/ROADMAP.md)-dəki **K-1** və **K-2** kritik borclarına baxın.
