# ADR-0011 — Statistikanı özümüz sayırıq

**Status:** Accepted
**Tarix:** 2026-12-24

## Kontekst

Sahibkar sayta neçə nəfərin, haradan gəldiyini, nə qədər qaldığını və nə etdiyini görmək istəyir. Xarici analytics qadağandır (CLAUDE.md).

## Qərar

1. **Brauzer öz serverimizə yazır:** `/api/visit` → `POST /v1/visits`. Açılanda, gizlənəndə və yeni əməliyyatda **cəmi** göndərir: itən və ya təkrar sorğu nəticəni pozmur.
2. **Cihazda heç nə saxlanılmır** — cookie və `localStorage` yoxdur. Hər açılışın öz təsadüfi nömrəsi var.
3. **Nəfər = gün + IP.** Bir evdən girənlər bir nəfər, mobil internetdə IP-si dəyişən isə iki nəfər sayıla bilər. Bir neçə günün cəmi eyni adamı hər gün yenidən sayır.
4. **IP 30 gündən sonra silinir** (`VisitCleanup`), saylar və ölkə qalır.
5. **Ölkə Cloudflare-in `CF-IPCountry` başlığındandır**, ayrıca xidmət yoxdur.
6. **Bot IP sütununu oxuya bilmir** (`bot-access.sql`). Həftəlik, aylıq və illik özəti özü göndərir (saat 09:00-dan sonra), günlüyü `/stats` ilə verir.
7. Robotlar `User-Agent` ilə süzülür. Gündə ən çoxu 5000 giriş yazılır.

## Nəticələr

- Ünvan açıqdır, saxta giriş yazmaq olar: bu rəqəmlərə əsasən avtomatik qərar verilmir.
- Reklam bloklayan bəzi brauzerlər sayılmaya bilər.
- Sayılma yerləşdirmə günündən başlayır, əvvəlki günlər yoxdur.
