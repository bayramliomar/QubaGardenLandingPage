#!/usr/bin/env bash
# Removes everything install.sh created. The database is dumped to /root first.
#   /opt/qubagarden/uninstall.sh --yes
set -euo pipefail

[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
if [[ ${1:-} != --yes ]]; then
  echo "This removes the worker, /opt/qubagarden, the qubagarden database and user."
  echo "Run again with --yes to continue."
  exit 1
fi

cd /
if [[ $(runuser -u postgres -- psql -XAtqc "select 1 from pg_database where datname='qubagarden'") == 1 ]]; then
  dump=/root/qubagarden-$(date +%Y%m%d-%H%M%S).sql
  (umask 077; runuser -u postgres -- pg_dump qubagarden > "$dump")
  echo "database saved to $dump"
fi

systemctl disable --now qubagarden-worker 2>/dev/null || true
rm -f /etc/systemd/system/qubagarden-worker.service
systemctl daemon-reload

runuser -u postgres -- psql -v ON_ERROR_STOP=1 -Xq \
  -c "drop database if exists qubagarden" -c "drop role if exists qubagarden"
if id qubagarden &>/dev/null; then userdel qubagarden; fi
rm -rf /opt/qubagarden
echo "removed"
