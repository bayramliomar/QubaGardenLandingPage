#!/usr/bin/env bash
# Opens https://calendar.qubagarden.com. Run once as root, after the DNS record exists.
# Adds one certificate and one nginx file; other sites are not changed.
set -euo pipefail

domain=calendar.qubagarden.com
here=$(cd "$(dirname "$0")" && pwd)
target=/etc/nginx/sites-available/$domain
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
nginx -t -q

if [[ ! -e /etc/letsencrypt/live/$domain/fullchain.pem ]]; then
  certbot certonly --nginx --non-interactive -d "$domain" --deploy-hook "systemctl reload nginx"
fi

install -m 644 "$here/nginx-$domain.conf" "$target"
ln -sfn "$target" "/etc/nginx/sites-enabled/$domain"
if ! nginx -t -q; then
  rm -f "/etc/nginx/sites-enabled/$domain" "$target"
  echo "nginx rejected the file, it was removed" >&2
  exit 1
fi
systemctl reload nginx
echo "enabled https://$domain"
