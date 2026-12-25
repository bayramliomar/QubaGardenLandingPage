# Quba Garden — server

Dörd proqram işləyir:

- **worker** — Airbnb, Booking və VRBO təqvimlərini 2 dəqiqədən bir oxuyub öz bazamıza yazır.
- **api** — platformaların oxuduğu təqvim linklərini verir: `https://calendar.qubagarden.com/ical/…`, sayta isə məzmunu və bağlı günləri: `/v1/…`
- **admin** — idarə paneli: `https://admin.qubagarden.com`
- **bot** — sahibkarın yeganə Telegram botu: `/link`, `/status`, girişlər, dayanan xidmətlər, xətalar

Video yüklənəndə **videos** işə düşür: ffmpeg ilə 480, 720 və 1080 ölçülü nüsxələr hazırlayır və dayanır. Bitənə qədər sayt orijinalı göstərir. Çevrilməyən videonun yanında `<id>.failed` yaranır; yenidən cəhd üçün onu sil və `systemctl start qubagarden-videos`. Lazım olan paket: `ffmpeg` (apt).

| Nə | Harada |
|---|---|
| Proqramlar | `/opt/qubagarden/current` → `releases/<versiya>/{worker,api,admin,bot}` |
| Platformaların gizli linkləri | `/opt/qubagarden/config/worker.env` |
| API ayarları (sirr yoxdur) | `/opt/qubagarden/config/api.env` |
| Panelin ayarları (sirr yoxdur) | `/opt/qubagarden/config/admin.env` |
| Panelin gizli ünvan açarı | `/opt/qubagarden/config/admin-key.env` |
| Bot açarı və sahibkarın Telegram nömrəsi | `/opt/qubagarden/config/bot-secret.env` |
| Botun hələ göndərmədiyi xətalar | `/opt/qubagarden/errors` |
| Yüklənən şəkil və videolar | `/opt/qubagarden/media` — videonun kiçik nüsxələri yanındadır: `<id>-480.webm` … |
| Panelin açarları — itsə, Authenticator yenidən qurulmalıdır | `/opt/qubagarden/admin-keys` |
| Xidmətlər | `/etc/systemd/system/qubagarden-{worker,api,admin,bot,videos}.service`, `qubagarden-videos.path` |
| Baza | yerli PostgreSQL, baza və istifadəçi: `qubagarden` (parolsuz, yalnız yerli soket). Panelin məhdud istifadəçisi: `qubagarden-admin` (`admin-access.sql`), botun yalnız oxuyan istifadəçisi: `qubagarden-bot` (`bot-access.sql`) |
| Sayt faylları | `/etc/nginx/sites-available/{calendar,admin}.qubagarden.com` (+ `sites-enabled` keçidi) |
| Sertifikat | certbot, `calendar.qubagarden.com` və `admin.qubagarden.com` |

Bundan başqa heç yerdə faylımız yoxdur. Yeni port açılmır: API `127.0.0.1:5150`-də, panel `127.0.0.1:5151`-dədir, kənardan nginx-in 443 portu ilə görünür.

```bash
systemctl status qubagarden-worker qubagarden-api qubagarden-admin qubagarden-bot   # işləyir?
journalctl -u qubagarden-worker -n 50               # son yazılar
journalctl -u qubagarden-videos -n 20               # hansı videolar çevrilib
systemctl stop qubagarden-worker                    # oxumanı dayandır (linklər son vəziyyəti verir)
/opt/qubagarden/enable-web.sh calendar              # ünvanı aç (və ya: admin) — DNS qeydindən sonra, nginx faylı dəyişəndə təkrar
/opt/qubagarden/bot.sh                              # Telegram botunu qoş (ssh -t ilə)
/opt/qubagarden/admin.sh setup-link                 # panelin giriş linki — SİRRDİR, 30 dəqiqə işləyir
/opt/qubagarden/admin.sh entry-link                 # panelin gizli ünvanı — SİRRDİR, onsuz panel "tapılmadı" deyir
/opt/qubagarden/admin.sh new-key                    # gizli ünvanı dəyiş, köhnəsi işləməz olur
/opt/qubagarden/admin.sh lock                       # təcili: panelə bütün girişləri bağla
/opt/qubagarden/admin.sh unblock 203.0.113.5        # 3 səhv cəhddən sonra bloklanmış ünvanı aç (botda: /blocked)
/opt/qubagarden/new-link.sh booking floor1          # link yarat — SİRRDİR, yalnız bir dəfə göstərilir
/opt/qubagarden/uninstall.sh --yes                  # hamısını sil (baza və yüklənmiş fayllar əvvəlcə /root-a saxlanılır)
```

Cloudflare-dəki `calendar` və `admin` DNS qeydləri server silinəndə qalır — əl ilə silinməli və ya yeni serverə yönəldilməlidir.

Əvvəlki versiyaya qayıtmaq (`20261224-afdd0d4`-dən yeni versiyalar üçün): `ln -sfn /opt/qubagarden/releases/<versiya> /opt/qubagarden/current`, sonra `systemctl restart qubagarden-worker qubagarden-api`. Panel `20261224-8cc5670` və daha köhnə versiyalarda yoxdur. `20261225-37f346d` və daha köhnə API otaq şəkilləri bölmələrini tanımır: ona qayıdanda sayt ilkin şəkillərini göstərir.

Yeni versiya (repo kökündən, kompüterdə): `deploy/server/deploy.sh <ssh-host>`
