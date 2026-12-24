#!/usr/bin/env bash
# Admin panel access. Every link printed here is a SECRET.
#   /opt/qubagarden/admin.sh setup-link   creates the account or resets the password; one-time, 30 minutes
#   /opt/qubagarden/admin.sh entry-link   the panel's address; without it the panel answers "not found"
#   /opt/qubagarden/admin.sh new-key      replaces the key in that address; the old address stops working
#   /opt/qubagarden/admin.sh lock         signs everyone out and disables the password
#   /opt/qubagarden/admin.sh unblock <IP> opens the panel again for an address blocked after 3 wrong sign-ins
set -euo pipefail

root=/opt/qubagarden
command=${1:-}
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ $command =~ ^(setup-link|entry-link|new-key|lock|unblock)$ ]] || { echo "usage: admin.sh <setup-link|entry-link|new-key|lock|unblock IP>" >&2; exit 1; }

if [[ $command == new-key ]]; then
  (umask 077; echo "Admin__EntryKey=$(openssl rand -hex 20)" > "$root/config/admin-key.env")
  systemctl restart qubagarden-admin
  systemctl try-restart qubagarden-bot
  command=entry-link
fi

cd "$root/current/admin"
set -a; . "$root/config/admin.env"; . "$root/config/admin-key.env"; set +a
exec runuser -u qubagarden-admin -- ./QubaGarden.Admin "$command" "${@:2}"
