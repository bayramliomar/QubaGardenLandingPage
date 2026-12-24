# ADR-0010 — Bir ortaq Telegram botu

**Status:** Accepted
**Tarix:** 2026-12-24

## Kontekst

Sahibkar panelin gizli linkini telefondan götürmək və problem olanda xəbər almaq istəyir. Tələb: hər iş üçün ayrıca bot yox, bir admin botu.

## Qərar

1. **Bir bot — `QubaGarden.Bot`**, ayrıca proses. Yeni xəbər və əmr bura əlavə olunur.
2. **Yalnız çıxış:** bot `api.telegram.org`-dan özü soruşur (long polling). Açıq port və webhook yoxdur.
3. **Bir hesaba cavab verir.** Hesab `bot.sh`-ın göstərdiyi birdəfəlik kodla bağlanır; başqasına heç nə göndərilmir.
4. **Şifrə qurmaq linki (`setup-link`) botdan verilmir:** Telegram-ı ələ keçirən paneli də alardı. `/link` tək başına giriş vermir və 60 saniyə sonra silinir.
5. **Bazadan yalnız oxuyur** (`bot-access.sql`), link hash-lərini görmür.
6. **Xətalar fayl qovluğu ilə ötürülür**, baza ilə yox: baza sönəndə də xəbər getməlidir. Ünvanlar və tokenə oxşayan sözlər yazılarkən çıxarılır, eyni xəta saatda bir dəfə göndərilir.

## Nəticələr

- Telegram-ın bot mesajları uçdan-uca şifrələnmir: mesaja qonaq məlumatı və sirr yazılmır.
- Server sönəndə bot da susur.
