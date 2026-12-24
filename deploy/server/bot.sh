#!/usr/bin/env bash
# Connects the Telegram bot to the owner's account. Run with a terminal: ssh -t <server> /opt/qubagarden/bot.sh
# The token is typed here once, is not shown, and stays in config/bot-secret.env. Run again to replace it.
# Texts are Azerbaijani without special letters, so that the Windows terminal shows them correctly.
set -euo pipefail

root=/opt/qubagarden
secret=$root/config/bot-secret.env
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ -t 0 ]] || { echo "run with a terminal: ssh -t" >&2; exit 1; }

read -rsp "BotFather-in verdiyi acari yapisdirin (ekranda gorunmeyecek) ve Enter basin: " token
echo
token=${token//[[:space:]]/}
[[ $token =~ ^[0-9]+:[A-Za-z0-9_-]{30,}$ ]] || { echo "Bu, bot acarina oxsamir. Yeniden ise salin." >&2; exit 1; }

# Two programs cannot read the same bot's messages at once.
systemctl stop qubagarden-bot
trap 'systemctl start qubagarden-bot' EXIT

cd "$root/current/bot"
owner=$(Telegram__Token=$token runuser -u qubagarden-bot -- ./QubaGarden.Bot pair)
[[ $owner =~ ^[0-9]+$ ]] || { echo "Bot qosulmadi." >&2; exit 1; }

(umask 077; printf 'Telegram__Token=%s\nTelegram__OwnerId=%s\n' "$token" "$owner" > "$secret.new")
mv "$secret.new" "$secret"
echo "Hazirdir. Telegram-da bota /status yazin."
