# ADR-0018 — Bot addımları, söhbət sayını və dolan günləri də deyir

**Status:** Accepted — [ADR-0014](0014-visitor-journeys.md)-ün 5-ci bəndini əvəz edir
**Tarix:** 2026-12-28

## Kontekst

Panel və sayt yeniləndi, Telegram botu isə köhnə qaldı: rezervasiyanı, vaxtın nəyə getdiyini və Qubinin xərcini bilmək üçün panelə girmək lazım idi.

## Qərar

1. **Bot girişin saatını və addımlarını, söhbətlərin sayını və xərcini oxuya bilir** (`bot-access.sql`, sahibkarın icazəsi: 2026-12-28). IP ünvanı, söhbətin mətni və təqvim blokları bağlı qalır. Yazmaq icazəsi artmır.
2. **Dolan və açılan günlər tarixçədən (`audit_log`) oxunur.** Mesaja yalnız platforma, mərtəbə və tarix düşür.
3. **Xəbər sayılmır:** bitmiş qalmanın siyahıdan çıxması və Booking-in uzaq bağlı dövrünün hər gecə bir gün uzanması.
4. **`/status` Qubinin və maillə göndərmənin açıq olub-olmadığını** serverin öz ünvanından soruşur.

## Nəticələr

- Platforma rezervasiya ilə əl ilə bağlanmış günü həmişə ayırmır, ona görə xəbər "günlər doldu" deyir, "rezervasiya gəldi" demir.
- Telegram-ı ələ keçirən girişlərin addımlarını görə bilər, amma kimin olduğunu yox.
