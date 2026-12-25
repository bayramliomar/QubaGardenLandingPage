# ADR-0009 — Admin panel ayrı prosesdir, API iki yerə bölünür

**Status:** Accepted
**Tarix:** 2026-12-24

## Kontekst

Sahibkar saytın şəkil və videolarını, karusellərin sırasını və təqvimi özü idarə etmək istəyir. Tələb: panelə girən olsa belə, zərər məhdud olsun. Sonra **iki ayrı mobil tətbiq** olacaq: qonaqlar üçün və admin üçün.

## Qərar

1. **İki proses.** `QubaGarden.Api` açıqdır və məzmunu yalnız oxuyur (`/v1/site`) — sayt və qonaq tətbiqi. `QubaGarden.Admin` yazır (`/api/v1/*`) — panel və admin tətbiqi. Açıq API-də yazma kodu yoxdur.
2. **Giriş: şifrə + Authenticator.** E-poçtla kod yoxdur: poçtu ələ keçirən kodu da alardı. Qonaq hesabı yoxdur, admin hesabı birdir.
3. **Hesab yalnız server əmri ilə qurulur** (`setup-link`, 30 dəqiqəlik, birdəfəlik). "Şifrəni unutdum" ünvanı yoxdur. `lock` əmri bütün girişləri kəsir.
4. **ASP.NET Core Identity əvəzinə iki kiçik cədvəl.** Bir hesab üçün Identity-nin rol, claim və istifadəçi cədvəlləri lazım deyil. Kriptoqrafiya özümüzdən yazılmayıb: Argon2id — Konscious, TOTP — Otp.NET.
5. **Giriş serverdə saxlanılır**, cookie-də yalnız təsadüfi token var. Admin tətbiqi eyni girişi başlıqla işlədə bilər; bu yol hələ açılmayıb.
6. **Panelin edə bilmədikləri:** rezervasiya açmaq və ya ləğv etmək, qiymət, platforma linkləri, server ayarları.
7. **Fayl heç vaxt silinmir**, yalnız karuseldən çıxarılır. Hər dəyişikliyin əvvəlki halı `site_section_revisions`-dadır.
8. **Gizli link.** Panel yalnız `/e/{açar}` ünvanını bir dəfə açmış brauzerə görünür, qalanlarına adi 404 səhifəsi verir. Addakı `admin` sözünü dəyişmək qoruma deyil: sertifikat alınan adlar açıq siyahıdadır (Certificate Transparency). Açar şifrə və Authenticator-un əvəzi deyil, onlardan əvvəlki qatdır. Sızsa — `admin.sh new-key`.
9. **Panel bazaya məhdud istifadəçi ilə girir** (`admin-access.sql`): platforma bloklarını silə, tarixçəni dəyişə bilmir. Bunu PostgreSQL məcbur edir, kod yox.
10. **Ünvan bloku.** Bir IP-dən 24 saatda 3 səhv cəhd olsa, panel həmin IP-yə həmişəlik 404 qaytarır, açıq giriş də kəsilir. Sayta aid deyil. Vəziyyət `audit_log`-dan oxunur, ayrıca cədvəl yoxdur. Eyni internetdən istifadə edənlərin IP-si birdir, ona görə sahibkar özü də bloklana bilər; bloku bot (`/blocked`) və ya `admin.sh unblock` açır.
11. **Mətnlər.** İlkin mətnlər saytın kodunda (`i18n.ts`) qalır, bazada yalnız paneldən dəyişdirilənlər saxlanılır (`site_texts`): server cavab verməsə belə, sayt boş qalmır. Hansı mətnin dəyişə bildiyi `apps/admin/src/siteTexts.ts`-dədir. Ay və gün adları və linklər dəyişmir. Zəng və WhatsApp nömrəsi dəyişir (`contact`), nömrənin formatını server yoxlayır. Mətn HTML kimi yox, adi yazı kimi göstərilir.

## Nəticələr

- `/v1/site` cavabı müqavilədir: telefonda köhnə tətbiq qala bilər, ona görə sahə silinmir və adı dəyişmir.
- Data Protection açarları itsə, Authenticator işləmir — yeni `setup-link` lazımdır.
- Yüklənən fayllar serverin diskindədir (`LocalMediaStorage`), cəmi 20 GB-a qədər. Mövcud şəkillər Cloudflare R2-də qalır.
