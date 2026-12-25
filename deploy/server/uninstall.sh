#!/usr/bin/env bash
# Removes everything install.sh and enable-web.sh created. The database and the uploaded files are saved to /root first.
#   /opt/qubagarden/uninstall.sh --yes
set -euo pipefail

[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
if [[ ${1:-} != --yes ]]; then
  echo "This removes the worker, the API, the admin panel, the Telegram bot, calendar. and admin.qubagarden.com, /opt/qubagarden, the qubagarden database and user."
  echo "Run again with --yes to continue."
  exit 1
fi

cd /
if [[ $(runuser -u postgres -- psql -XAtqc "select 1 from pg_database where datname='qubagarden'") == 1 ]]; then
  dump=/root/qubagarden-$(date +%Y%m%d-%H%M%S).sql
  (umask 077; runuser -u postgres -- pg_dump qubagarden > "$dump")
  echo "database saved to $dump"
fi

for site in calendar.qubagarden.com admin.qubagarden.com; do
  if [[ -e /etc/nginx/sites-available/$site ]]; then
    rm -f "/etc/nginx/sites-enabled/$site" "/etc/nginx/sites-available/$site"
    nginx -t -q && systemctl reload nginx
  fi
  if [[ -e /etc/letsencrypt/renewal/$site.conf ]]; then
    certbot delete --non-interactive --cert-name "$site"
  fi
done

for unit in qubagarden-videos.path qubagarden-backup.timer qubagarden-{worker,api,admin,bot,videos,backup}.service; do systemctl disable --now "$unit" 2>/dev/null || true; done
rm -f /etc/systemd/system/qubagarden-{worker,api,admin,bot,videos,backup}.service /etc/systemd/system/qubagarden-videos.path /etc/systemd/system/qubagarden-backup.timer
systemctl daemon-reload

runuser -u postgres -- psql -v ON_ERROR_STOP=1 -Xq \
  -c "drop database if exists qubagarden" -c "drop role if exists qubagarden" -c 'drop role if exists "qubagarden-admin"' -c 'drop role if exists "qubagarden-bot"' -c 'drop role if exists "qubagarden-backup"'
for user in qubagarden qubagarden-admin qubagarden-backup qubagarden-bot; do
  if id "$user" &>/dev/null; then userdel "$user"; fi
done
if getent group qubagarden-errors >/dev/null; then groupdel qubagarden-errors; fi
if [[ -n $(ls -A /opt/qubagarden/media 2>/dev/null) ]]; then
  media=/root/qubagarden-media-$(date +%Y%m%d-%H%M%S)
  mv /opt/qubagarden/media "$media"
  echo "uploaded files saved to $media"
fi
rm -rf /opt/qubagarden
echo "removed"
