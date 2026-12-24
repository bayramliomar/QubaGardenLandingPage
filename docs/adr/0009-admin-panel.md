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

## Nəticələr

- `/v1/site` cavabı müqavilədir: telefonda köhnə tətbiq qala bilər, ona görə sahə silinmir və adı dəyişmir.
- Data Protection açarları itsə, Authenticator işləmir — yeni `setup-link` lazımdır.
- Yüklənən fayllar hələ diskdədir (`LocalMediaStorage`). Mövcud şəkillər Cloudflare R2-dədir; R2-yə yazmaq üçün `IMediaStorage`-ın ikinci tətbiqi və açar lazımdır.
