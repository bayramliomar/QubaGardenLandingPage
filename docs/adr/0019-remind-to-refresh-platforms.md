# ADR-0019 — Bot platformaları yeniləməyi xatırladır, düyməni özü basmır

**Status:** Accepted
**Tarix:** 2026-12-28

## Kontekst

2026-12-28-də ölçüldü: paneldə bağlanan günü Airbnb 2 saat 47 dəqiqədən sonra oxudu, VRBO və Booking 3 saat içində. Bu müddətdə gün orada satışda qalır. Üç platformanın hər birində təqvimi bir neçə saniyəyə oxudan düymə var, amma o, sahibkarın hesabının içindədir. iCal ilə platformanı kənardan tezləşdirmək olmur.

## Qərar

1. **Gün dolanda bot ayrıca mesaj göndərir**, altında yeniləmə səhifələrinin link düymələri. Yalnız günü hələ bilməyən platformalar göstərilir.
2. **Paneldən bağlanan gün 60 saniyə sonra xatırladılır** (`ChangeHold.Delay`): daha tez yenilənən platforma köhnə təqvimi oxuyardı.
3. Açılan və qısalan günlər xatırladılmır: ikiqat satış riski yoxdur.
4. Səhifələrin ünvanları botun `appsettings.json`-undadır. Sirr deyil: açmaq üçün platformaya giriş lazımdır.

## Rədd edilənlər

- **Hesaba girib düyməni basan proqram:** platforma girişləri serverdə saxlanmalı olardı, platforma isə hesabı bağlaya bilər.
- **Channel manager (məsələn, Beds24, ayda təxminən 25–28 €):** tam avtomatikdir, amma ödənişlidir və bağlantılar yenidən qurulmalıdır. Birbaşa rezervasiyalar çoxalanda yenidən baxılır.

## Nəticələr

- Botun səlahiyyəti artmır: platformalara qoşulmur, yalnız link göndərir.
- Sahibkar düyməni basmasa, gecikmə əvvəlki kimi qalır.
- Platforma səhifəsinin ünvanını dəyişsə, link `appsettings.json`-da yenilənməlidir.
