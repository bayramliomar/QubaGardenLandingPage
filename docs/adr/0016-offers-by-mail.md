# ADR-0016 — Əməkdaşlıq təklifləri resortun Gmail-inə gedir

**Status:** Accepted
**Tarix:** 2026-12-27

## Kontekst

"Əməkdaşlıq" səhifəsindən təklif yalnız WhatsApp ilə gedirdi. Sahibkar istəyir ki, təklif resortun mailinə də gəlsin və bu ünvan göndərənə göstərilməsin.

## Qərar

1. **Məktubu server göndərir** (`QubaGarden.Api` → `smtp.gmail.com:587`, yalnız şifrəli). Sahibkarın icazəsi: 2026-12-27. Yeni paket yoxdur, .NET-in öz `SmtpClient`-i işlənir.
2. **Məktub resortun ünvanından özünə gedir**, "Cavab ver" göndərənə yönəlir. Başqa ünvana məktub göndərmək olmur, ona görə forma spam üçün işlənə bilməz.
3. **Resortun ünvanı yalnız serverdədir** (`mail-secret.env`), repoda və saytda yoxdur.
4. **Gmail-in proqram üçün ayrıca şifrəsi** işlənir. Onu sahibkar `mail.sh` ilə özü yazır və Gmail-də istənilən vaxt ləğv edə bilər.
5. **Hədd:** bir internet ünvanından gündə 5, cəmi 50. Sayğac yaddaşdadır.
6. **Heç nə saxlanılmır:** təklif bazaya və log-a yazılmır.
7. **Mail qurulmayıbsa düymə yoxdur:** `GET /v1/offer` → `enabled: false`.

## Nəticələr

- Gmail işləməsə, göndərən bunu görür və WhatsApp-a yönəldilir, bot sahibkara xəta yazır. Təklifin mətni itir, çünki saxlanılmır.
- Proqram şifrəsi bütün Gmail hesabına giriş verir. Server ələ keçsə, sahibkar onu dərhal Gmail-də ləğv etməlidir.
- Sahibkar cavab yazanda göndərən resortun ünvanını görür.

## Baxılan alternativlər

- **`mailto:` linki:** ünvan göndərənə görünür.
- **Ayrıca məktub xidməti** (SendGrid və s.): yeni hesab və məlumatı görən yeni şirkət.
- **Telegram botu:** icazə artıq var, amma sahibkar mail istədi.
