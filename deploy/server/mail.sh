#!/usr/bin/env bash
# Lets the site send partnership offers to the resort's mailbox. Run with a terminal: ssh -t <server> /opt/qubagarden/mail.sh
# Needs a Gmail app password (not the password of the account). It is typed here once, is not shown,
# and stays in config/mail-secret.env. Run again to replace it.
#   mail.sh off    removes it; the site offers WhatsApp only
# Texts are Azerbaijani without special letters, so that the Windows terminal shows them correctly.
set -euo pipefail

secret=/opt/qubagarden/config/mail-secret.env
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }

if [[ ${1:-} == off ]]; then
  rm -f "$secret"
  systemctl restart qubagarden-api
  echo "Maille gonderme saytdan goturuldu."
  exit
fi
[[ -t 0 ]] || { echo "run with a terminal: ssh -t" >&2; exit 1; }

read -rp "Resortun Gmail unvani: " address
address=${address//[[:space:]]/}
[[ $address =~ ^[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+$ ]] || { echo "Bu, mail unvanina oxsamir. Yeniden ise salin." >&2; exit 1; }

read -rsp "Gmail-in 16 herfli proqram sifresini yapisdirin (ekranda gorunmeyecek) ve Enter basin: " password
echo
password=${password//[[:space:]]/}
[[ $password =~ ^[a-z]{16}$ ]] || { echo "Proqram sifresi 16 kicik herfden ibaretdir. Hesabin oz sifresini yazmayin. Yeniden ise salin." >&2; exit 1; }

(umask 077; printf 'Mail__Address=%s\nMail__Password=%s\n' "$address" "$password" > "$secret.new")
mv "$secret.new" "$secret"
systemctl restart qubagarden-api
echo "Hazirdir. Saytda Emekdasliq sehifesini yenileyin, 'Maille gonder' duymesi gorunecek."
