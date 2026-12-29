# ADR-0020 — Qubi ilə rezervasiya: qiyməti kod deyir, təsdiqi sahibkar verir

**Status:** Proposed — `qubi-rezervasiya` branch-ı, canlıda deyil
**Tarix:** 2026-12-29

## Kontekst

Qubi yalnız günlərin boş olduğunu deyirdi, qiymət və rezervasiya üçün hər qonaq WhatsApp-a yönləndirilirdi. Sahibkar istəyir ki, qonaq qiyməti görsün, 50 AZN beh göndərsin və günlər onun təsdiqi ilə bağlansın.

## Qərar

1. **Qiyməti `NightPrices` hesablayır, dil modeli yox.** Yalnız təqvimdən asılıdır, ona görə eyni günlərə hamıya eyni qiymət deyilir. `AnswerGuard` kodun demədiyi məbləği qonağa buraxmır.
2. **Ad və telefon formadan gəlir**, söhbətdən yox: dil modelinə göndərilmir. Beh hesabını da model bilmir, onu yalnız kart göstərir.
3. **15 dəqiqəlik saxlama ayrıca cədvəldədir, `calendar_blocks`-da deyil.** Platformalar onu görmür: günü 15 dəqiqəlik bağlasaydıq, onu oxuyan platforma 3 saata qədər bağlı saxlayardı.
4. **Günlər yalnız sahibkar Telegram-da "Beh gəldi" düyməsini basanda bağlanır.** Vaxtı bitmiş istək də təsdiqlənir, əgər günlər hələ boşdursa.
5. **Endirimi Qubi yalnız sahibkardan soruşur**, o da düymə ilə cavab verir. Razılıq yalnız həmin söhbətə, bölməyə və günlərə aiddir.
6. İstək və təsdiq bazada bir növbədən keçir (`pg_advisory_xact_lock`): eyni gecəni iki qonaq götürə bilməz.
7. **Botda əmr yazılmır, düymə basılır.** Ümumi düymələr yazı xanasının altında qalır, qərar düymələri mesajın öz altındadır. Əmrlər əl ilə yazılanda da işləyir. Basılan düymə yalnız sahibkarın hesabından qəbul edilir.
8. `Booking:Account` yazılmayıbsa, hamısı bağlıdır və Qubi əvvəlki kimi işləyir.

## Rədd edilənlər

- **Qiyməti qaydalar mətnində modelə vermək:** eyni suala fərqli cavab və qonağın sözü ilə dəyişən qiymət riski.
- **Adı və telefonu söhbətdə soruşmaq:** şəxsi məlumat xarici xidmətə gedərdi.
- **Onlayn kart ödənişi:** yeni xarici xidmət və müqavilə tələb edir.

## Nəticələr

- Botun səlahiyyəti artır: endirimə cavab, təsdiq və `source = 1`, `created_by = 'telegram'` blok əlavə etmək. Gün aça və blok silə bilmir; blokların yalnız bölməsini və günlərini oxuyur, qeydləri yox (`bot-access.sql`).
- Bot ad və telefonu Telegram-a göndərir. Bu, sahibkarın qərarıdır; canlıya çıxmazdan əvvəl "Məxfilik" səhifəsi dəyişməlidir.
- Təsdiqlənməmiş istək 30 gündən sonra silinir.
- Bu 15 dəqiqədə gün başqa platformada satıla bilər: təsdiqdə yenidən yoxlanılır və sahibkara behi qaytarmaq deyilir.
- Ramazan və Qurban günləri `Booking:Holidays` ayarındadır. 2027 tarixləri təxminidir, rəsmi qərardan sonra yoxlanmalıdır.
