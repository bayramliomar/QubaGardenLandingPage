# Arxitektura Qərar Qeydləri (ADR)

Hər fayl **bir qərarı** saxlayır: konteksti, qərarı, nəticələri və baxılan alternativləri.

## Qaydalar

- ADR yazıldıqdan sonra **dəyişdirilmir**
- Fikir dəyişsə — **yeni ADR** yazılır, köhnəsinin statusu `Superseded by ADR-XXXX` olur
- Beləcə "niyə belə etmişik?" sualının cavabı itmir

## Status dəyərləri

`Proposed` · `Accepted` · `Deprecated` · `Superseded by ADR-XXXX`

## Siyahı

| # | Qərar | Status |
|---|---|---|
| [0001](0001-backend-dotnet.md) | Backend .NET-də yazılır | Accepted |
| [0002](0002-postgresql-only.md) | Yalnız PostgreSQL; NoSQL əlavə edilmir | Accepted |
| [0003](0003-no-mediatr.md) | MediatR istifadə edilmir | Accepted |
| [0004](0004-target-aware-ical-feeds.md) | iCal export hədəfə görə filtrlənir | Accepted |
| [0005](0005-proxy-by-identifier.md) | Proxy URL yox, identifikator qəbul edir | Accepted |
| [0006](0006-units-as-domain-enum.md) | Bölmələr cədvəl deyil, domain enum-udur | Accepted |
| [0007](0007-two-date-columns.md) | Bloklar `daterange` deyil, iki sütunda saxlanılır | Accepted |
| [0008](0008-hub-only-own-reservations.md) | Hamısı mərkəzə qoşulur, yalnız öz rezervasiyası idxal olunur | Accepted |
| [0009](0009-admin-panel.md) | Admin panel ayrı prosesdir, API iki yerə bölünür | Accepted |
| [0010](0010-one-telegram-bot.md) | Bir ortaq Telegram botu | Accepted |
| [0011](0011-visit-statistics.md) | Statistikanı özümüz sayırıq | Accepted |
| [0012](0012-site-chat.md) | Saytdakı söhbət: Claude yazır, günləri kod yoxlayır | Accepted |
| [0013](0013-platform-closures.md) | Platformada bağlı gün dolu sayılır, amma ixrac olunmur | Accepted |
| [0014](0014-visitor-journeys.md) | Statistikada hər ziyarətçi ayrıca görünür | Accepted |
| [0015](0015-owner-visits-not-counted.md) | Sahibkarın öz girişləri sayılmır | Accepted |
| [0016](0016-offers-by-mail.md) | Əməkdaşlıq təklifləri resortun Gmail-inə gedir | Accepted |
| [0017](0017-time-of-every-step.md) | Statistikada hər addımın öz vaxtı var | Accepted |
| [0018](0018-bot-tells-what-the-panel-knows.md) | Bot addımları, söhbət sayını və dolan günləri də deyir | Accepted |
| [0019](0019-remind-to-refresh-platforms.md) | Bot platformaları yeniləməyi xatırladır, düyməni özü basmır | Accepted |
| [0020](0020-booking-through-qubi.md) | Qubi ilə rezervasiya: qiyməti kod deyir, təsdiqi sahibkar verir | Proposed |
