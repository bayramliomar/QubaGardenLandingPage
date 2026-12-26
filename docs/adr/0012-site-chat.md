# ADR-0012 — Saytdakı söhbət: Claude yazır, günləri kod yoxlayır

**Status:** Accepted
**Tarix:** 2026-12-26

## Kontekst

Qonaqlar eyni sualları verir: hansı günlər boşdur, neçə nəfər yerləşir, yol necədir. Sahibkar saytda hazır sualları və sərbəst yazısı olan bot istəyir. Sonrakı mərhələlərdə bot qiymət təklif edəcək və sahibkarın təsdiqi ilə rezervasiya qəbul edəcək.

## Qərar

1. **Model Claude-dur** (`claude-opus-5-6`), rəsmi .NET paketi ilə. Yalnız `QubaGarden.Api` `api.anthropic.com`-a çıxır (sahibkarın icazəsi: 2026-12-26). Açar yalnız serverdədir.
2. **RAG, vektor bazası və embedding yoxdur.** Ev haqqında bütün məlumat bir səhifəyə sığır və hər sorğuya tam qoşulur (`assistant-facts.md` + paneldəki qaydalar).
3. **Boş günü kod deyir.** Modelin bir aləti var: `check_stay` → `GetAvailability`. Alət yalnız oxuyur. Nəticə qonağa modelin mətnindən ayrıca, kartda göstərilir. Təqvim 30 dəqiqədən köhnədirsə, alət cavab vermir.
4. **Bot qiymət demir, rezervasiya etmir, gün bağlamır.** Bunlar gələndə qiyməti model deyil, kod hesablayacaq və hər ikisi sahibkarın Telegram-da təsdiqindən keçəcək.
5. **Xərc həddi üç yerdədir:** bir ünvandan gündə 30 sual, cəmi gündə 500, son 30 gündə 20 $. Dolanda qonaq WhatsApp-a yönəldilir.
6. **Söhbət 30 gün saxlanılır**, həftəlik nüsxəyə düşmür. Panel mətni göstərir, internet ünvanını oxuya bilmir (`admin-access.sql`).
7. **Aldatmaya qarşı üç qat var:** modelin təhlükəsizlik qaydaları; görünməyən simvolların silinməsi (`Conversation.Clean`); hər cavabın kodla yoxlanması (`AnswerGuard`) — qaydalarda olmayan qiymət, yad link və nömrə, daxili təlimat qonağa getmir.
8. **Açar yoxdursa söhbət yoxdur:** `GET /v1/chat` → `enabled: false`, sayt düyməni göstərmir.

## Nəticələr

- Yazışma Anthropic-ə gedir və orada 30 gün qala bilər. Pəncərədə yazılıb, bot sənəd və kart məlumatı istəmir.
- Sözlə yazılmış yalan (məsələn "əlli manat") koddan keçə bilər: tam zəmanət yoxdur. Qonaq modeli aldadıb qəribə mətn yazdıra bilər, amma bazaya, təqvimə və pula təsir edə bilməz.
- Anthropic işləməsə, söhbət cavab vermir; rezervasiya forması və WhatsApp işləyir.

## Baxılan alternativlər

- **Yalnız hazır cavablar:** pulsuzdur, sərbəst sualı başa düşmür.
- **Sonnet və ya Haiku:** 2–20 dəfə ucuzdur. Keçid bir ayardır (`Chat__Model`), qərar xərcə baxıb veriləcək.
