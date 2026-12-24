# Quba Garden — server

Təqvimləri oxuyan proqram. Hələ **yalnız oxuyur**: heç bir platformaya və rezervasiya cədvəlinə yazmır.

| Nə | Harada |
|---|---|
| Proqram | `/opt/qubagarden/current` → `releases/<versiya>` |
| Gizli linklər və ayarlar | `/opt/qubagarden/config/worker.env` |
| Xidmət | `/etc/systemd/system/qubagarden-worker.service` |
| Baza | yerli PostgreSQL, baza və istifadəçi: `qubagarden` (parolsuz, yalnız yerli soket) |

Bundan başqa heç yerdə faylımız yoxdur. İnternetə port açılmır.

```bash
systemctl status qubagarden-worker              # işləyir?
journalctl -u qubagarden-worker -n 50           # son yazılar
systemctl stop qubagarden-worker                # dayandır
/opt/qubagarden/uninstall.sh --yes              # hamısını sil (baza əvvəlcə /root-a saxlanılır)
```

Əvvəlki versiyaya qayıtmaq: `ln -sfn /opt/qubagarden/releases/<versiya> /opt/qubagarden/current`, sonra `systemctl restart qubagarden-worker`.

Yeni versiya (repo kökündən, kompüterdə): `deploy/server/deploy.sh <ssh-host>`
