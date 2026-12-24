# Quba Garden — server

İki proqram işləyir:

- **worker** — Airbnb, Booking və VRBO təqvimlərini 2 dəqiqədən bir oxuyub öz bazamıza yazır.
- **api** — platformaların oxuduğu təqvim linklərini verir: `https://calendar.qubagarden.com/ical/…`

| Nə | Harada |
|---|---|
| Proqramlar | `/opt/qubagarden/current` → `releases/<versiya>/{worker,api}` |
| Platformaların gizli linkləri | `/opt/qubagarden/config/worker.env` |
| API ayarları (sirr yoxdur) | `/opt/qubagarden/config/api.env` |
| Xidmətlər | `/etc/systemd/system/qubagarden-{worker,api}.service` |
| Baza | yerli PostgreSQL, baza və istifadəçi: `qubagarden` (parolsuz, yalnız yerli soket) |
| Sayt faylı | `/etc/nginx/sites-available/calendar.qubagarden.com` (+ `sites-enabled` keçidi) |
| Sertifikat | certbot, `calendar.qubagarden.com` |

Bundan başqa heç yerdə faylımız yoxdur. Yeni port açılmır: API yalnız `127.0.0.1:5150`-dədir, kənardan nginx-in 443 portu ilə görünür.

```bash
systemctl status qubagarden-worker qubagarden-api   # işləyir?
journalctl -u qubagarden-worker -n 50               # son yazılar
systemctl stop qubagarden-worker                    # oxumanı dayandır (linklər son vəziyyəti verir)
/opt/qubagarden/enable-web.sh                       # ünvanı aç (bir dəfə, DNS qeydindən sonra)
/opt/qubagarden/new-link.sh booking floor1          # link yarat — SİRRDİR, yalnız bir dəfə göstərilir
/opt/qubagarden/uninstall.sh --yes                  # hamısını sil (baza əvvəlcə /root-a saxlanılır)
```

Cloudflare-dəki `calendar` DNS qeydi server silinəndə qalır — əl ilə silinməli və ya yeni serverə yönəldilməlidir.

Əvvəlki versiyaya qayıtmaq (`20261224-afdd0d4`-dən yeni versiyalar üçün): `ln -sfn /opt/qubagarden/releases/<versiya> /opt/qubagarden/current`, sonra `systemctl restart qubagarden-worker qubagarden-api`.

Yeni versiya (repo kökündən, kompüterdə): `deploy/server/deploy.sh <ssh-host>`
