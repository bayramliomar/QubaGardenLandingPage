#!/usr/bin/env bash
# Turns on the site's chat. Run with a terminal: ssh -t <server> /opt/qubagarden/chat.sh
# The Claude API key is typed here once, is not shown, and stays in config/chat-secret.env. Run again to replace it.
#   chat.sh off    removes the key; the chat disappears from the site
# Texts are Azerbaijani without special letters, so that the Windows terminal shows them correctly.
set -euo pipefail

secret=/opt/qubagarden/config/chat-secret.env
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }

if [[ ${1:-} == off ]]; then
  rm -f "$secret"
  systemctl restart qubagarden-api
  echo "Sohbet saytdan goturuldu."
  exit
fi
[[ -t 0 ]] || { echo "run with a terminal: ssh -t" >&2; exit 1; }

read -rsp "Claude acarini yapisdirin (ekranda gorunmeyecek) ve Enter basin: " key
echo
key=${key//[[:space:]]/}
[[ $key =~ ^sk-ant-[A-Za-z0-9_-]{20,}$ ]] || { echo "Bu, Claude acarina oxsamir. Yeniden ise salin." >&2; exit 1; }

(umask 077; printf 'Chat__ApiKey=%s\n' "$key" > "$secret.new")
mv "$secret.new" "$secret"
systemctl restart qubagarden-api
echo "Hazirdir. Sayti yenileyin, sohbet duymesi gorunecek."
