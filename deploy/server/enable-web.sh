#!/usr/bin/env bash
# Opens https://<name>.qubagarden.com. Run as root, after the DNS record exists; again when its nginx file changes:
#   /opt/qubagarden/enable-web.sh <calendar|admin>
# Adds one certificate and one nginx file; other sites are not changed.
set -euo pipefail

[[ ${1:-} == calendar || ${1:-} == admin ]] || { echo "usage: enable-web.sh <calendar|admin>" >&2; exit 1; }
domain=$1.qubagarden.com
here=$(cd "$(dirname "$0")" && pwd)
target=/etc/nginx/sites-available/$domain
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
nginx -t -q

if [[ ! -e /etc/letsencrypt/live/$domain/fullchain.pem ]]; then
  certbot certonly --nginx --non-interactive -d "$domain" --deploy-hook "systemctl reload nginx"
fi

previous=$(mktemp); trap 'rm -f "$previous"' EXIT
if [[ -e $target ]]; then cp "$target" "$previous"; fi
install -m 644 "$here/nginx-$domain.conf" "$target"
ln -sfn "$target" "/etc/nginx/sites-enabled/$domain"
if ! nginx -t -q; then
  if [[ -s $previous ]]; then
    install -m 644 "$previous" "$target"
    echo "nginx rejected the new file, the previous one was put back" >&2
  else
    rm -f "/etc/nginx/sites-enabled/$domain" "$target"
    echo "nginx rejected the file, it was removed" >&2
  fi
  exit 1
fi
systemctl reload nginx
echo "enabled https://$domain"
