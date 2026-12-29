# Quba Garden — server

Dörd proqram işləyir:

- **worker** — Airbnb, Booking və VRBO təqvimlərini 2 dəqiqədən bir oxuyub öz bazamıza yazır.
- **api** — platformaların oxuduğu təqvim linklərini verir: `https://calendar.qubagarden.com/ical/…`, sayta isə məzmunu və bağlı günləri: `/v1/…`
- **admin** — idarə paneli: `https://admin.qubagarden.com`
- Saytdakı **söhbət** api-nin içindədir: sualı Claude-a göndərir, boş günləri öz bazamızdan yoxlayır. Açar yoxdursa, saytda görünmür. Son 30 günün xərci 20 $-a çatanda dayanır (`Chat__MaxCost`), bot xəbər verir.
- **Qubi ilə rezervasiya** ([ADR-0020](../../docs/adr/0020-booking-through-qubi.md)) yalnız `Booking__Account` (behin göndəriləcəyi hesab, qonaq görür) yazılanda açılır.
- **Əməkdaşlıq təklifləri** də api-nin içindədir: saytda "Maillə göndər" basılanda məktub resortun Gmail-inə gedir (`smtp.gmail.com`). Mail qurulmayıbsa, düymə görünmür. Bir ünvandan gündə 5, cəmi 50 məktub.
- **bot** — sahibkarın yeganə Telegram botu. Hamısı düymə ilədir: panelin linki, vəziyyət, rezervasiyalar, gəlir, statistika, son girişlər, bloklu ünvanlar. Özü xəbər verir: girişlər, dolan və açılan günlər, platformaları yeniləmək üçün xatırlatma, Qubi ilə gələn istəklər, dayanan xidmətlər, xətalar

Video yüklənəndə **videos** işə düşür: ffmpeg ilə 480, 720 və 1080 ölçülü nüsxələr hazırlayır və dayanır. Bitənə qədər sayt orijinalı göstərir. Çevrilməyən videonun yanında `<id>.failed` yaranır; yenidən cəhd üçün onu sil və `systemctl start qubagarden-videos`. Lazım olan paket: `ffmpeg` (apt).

Hər bazar ertəsi saat 00:00-da (Bakı) **backup** işə düşür: baza və şəkillərdən bir kilidli fayl düzəldir, bot onu sahibkara göndərir. Serverdə və Telegram-da son 3 nüsxə qalır. Telegram bota 48 saatdan köhnə mesajı silməyə icazə vermir, ona görə bot yeni faylı ən köhnə nüsxənin mesajına yazır: yeni mesaj gəlmir, mesajdakı tarix dəyişir. 8 gün yeni nüsxə gəlməsə, bot xəbərdarlıq yazır.

| Nə | Harada |
|---|---|
| Proqramlar | `/opt/qubagarden/current` → `releases/<versiya>/{worker,api,admin,bot}` |
| Platformaların gizli linkləri | `/opt/qubagarden/config/worker.env` |
| API ayarları (sirr yoxdur) | `/opt/qubagarden/config/api.env` |
| Panelin ayarları (sirr yoxdur) | `/opt/qubagarden/config/admin.env` |
| Panelin gizli ünvan açarı | `/opt/qubagarden/config/admin-key.env` |
| Bot açarı və sahibkarın Telegram nömrəsi | `/opt/qubagarden/config/bot-secret.env` |
| Saytdakı söhbətin Claude açarı | `/opt/qubagarden/config/chat-secret.env` |
| Resortun mail ünvanı və proqram şifrəsi | `/opt/qubagarden/config/mail-secret.env` |
| Botun hələ göndərmədiyi xətalar | `/opt/qubagarden/errors` |
| Yüklənən şəkil və videolar | `/opt/qubagarden/media` — videonun kiçik nüsxələri yanındadır: `<id>-480.webm` … |
| Panelin açarları — itsə, Authenticator yenidən qurulmalıdır | `/opt/qubagarden/admin-keys` |
| Kilidli ehtiyat nüsxələr | `/opt/qubagarden/backups` |
| Nüsxələri kilidləyən açıq açar (sirr deyil) | `/opt/qubagarden/backup-public.pem`. Açan açar yalnız sahibkardadır, serverə qoyulmur |
| Xidmətlər | `/etc/systemd/system/qubagarden-{worker,api,admin,bot,videos,backup}.service`, `qubagarden-videos.path`, `qubagarden-backup.timer` |
| Baza | yerli PostgreSQL, baza və istifadəçi: `qubagarden` (parolsuz, yalnız yerli soket). Panelin məhdud istifadəçisi: `qubagarden-admin` (`admin-access.sql`), botun yalnız oxuyan istifadəçisi: `qubagarden-bot` (`bot-access.sql`), nüsxə çıxaran, yalnız oxuyan istifadəçi: `qubagarden-backup` |
| Sayt faylları | `/etc/nginx/sites-available/{calendar,admin}.qubagarden.com` (+ `sites-enabled` keçidi) |
| Sertifikat | certbot, `calendar.qubagarden.com` və `admin.qubagarden.com` |

Bundan başqa heç yerdə faylımız yoxdur. Yeni port açılmır: API `127.0.0.1:5150`-də, panel `127.0.0.1:5151`-dədir, kənardan nginx-in 443 portu ilə görünür.

```bash
systemctl status qubagarden-worker qubagarden-api qubagarden-admin qubagarden-bot   # işləyir?
journalctl -u qubagarden-worker -n 50               # son yazılar
journalctl -u qubagarden-videos -n 20               # hansı videolar çevrilib
systemctl start qubagarden-backup                   # növbəti həftəni gözləmədən nüsxə çıxar
systemctl list-timers qubagarden-backup             # növbəti nüsxə nə vaxtdır
systemctl stop qubagarden-worker                    # oxumanı dayandır (linklər son vəziyyəti verir)
/opt/qubagarden/enable-web.sh calendar              # ünvanı aç (və ya: admin) — DNS qeydindən sonra, nginx faylı dəyişəndə təkrar
/opt/qubagarden/bot.sh                              # Telegram botunu qoş (ssh -t ilə)
/opt/qubagarden/chat.sh                             # saytdakı söhbəti aç: Claude açarını soruşur (ssh -t ilə); "off" söhbəti bağlayır
/opt/qubagarden/mail.sh                             # təklifləri maillə al: Gmail ünvanını və proqram şifrəsini soruşur (ssh -t ilə); "off" bağlayır
/opt/qubagarden/admin.sh setup-link                 # panelin giriş linki — SİRRDİR, 30 dəqiqə işləyir
/opt/qubagarden/admin.sh entry-link                 # panelin gizli ünvanı — SİRRDİR, onsuz panel "tapılmadı" deyir
/opt/qubagarden/admin.sh new-key                    # gizli ünvanı dəyiş, köhnəsi işləməz olur
/opt/qubagarden/admin.sh lock                       # təcili: panelə bütün girişləri bağla
/opt/qubagarden/admin.sh unblock 203.0.113.5        # 3 səhv cəhddən sonra bloklanmış ünvanı aç (botda: /blocked)
/opt/qubagarden/new-link.sh booking floor1          # link yarat — SİRRDİR, yalnız bir dəfə göstərilir
/opt/qubagarden/uninstall.sh --yes                  # hamısını sil (baza və yüklənmiş fayllar əvvəlcə /root-a saxlanılır)
```

## Nüsxədən bərpa

Kompüterdə, Git Bash-da. Telegram-dan `qubagarden-….backup` faylını endir, sonra:

```bash
openssl cms -decrypt -binary -inform DER -inkey ~/QubaGarden-acar/quba-garden-acar.pem -in qubagarden-….backup -out opened.tar
ssh <server> /opt/qubagarden/restore.sh --yes < opened.tar
rm opened.tar        # içində hər şey açıqdır
```

- Birinci əmr xəta versə, fayl korlanıb və ya açar başqadır: `opened.tar`-ı işlətmə.
- Server yenidirsə, əvvəl `config/worker.env` yazılır və `deploy.sh` işə salınır.
- İndiki baza silinmir, `qubagarden_before_<vaxt>` adı ilə qalır.
- **Nüsxədə yoxdur:** videolar, panelə açıq girişlər, ziyarətçilərin internet ünvanları və söhbətləri (30 gün qaydası), `config/` və `admin-keys/`. Ona görə yeni serverdə videolar yenidən yüklənir, bot `bot.sh`, söhbət `chat.sh` ilə qoşulur, panelin şifrəsi `admin.sh setup-link` ilə qurulur.
- Bərpadan sonra platformaların rezervasiyaları özü yenilənir; nüsxədən sonra əl ilə yazılmış bron və mətnlər itir.
- Bərpa rübdə bir dəfə sınanır: nüsxə açılıb boş bazaya yazılır.

Cloudflare-dəki `calendar` və `admin` DNS qeydləri server silinəndə qalır — əl ilə silinməli və ya yeni serverə yönəldilməlidir.

Əvvəlki versiyaya qayıtmaq (`20261224-afdd0d4`-dən yeni versiyalar üçün): `ln -sfn /opt/qubagarden/releases/<versiya> /opt/qubagarden/current`, sonra `systemctl restart qubagarden-worker qubagarden-api`. Panel `20261224-8cc5670` və daha köhnə versiyalarda yoxdur. `20261225-37f346d` və daha köhnə API otaq şəkilləri bölmələrini tanımır: ona qayıdanda sayt ilkin şəkillərini göstərir.

Yeni versiya (repo kökündən, kompüterdə): `deploy/server/deploy.sh <ssh-host>`
