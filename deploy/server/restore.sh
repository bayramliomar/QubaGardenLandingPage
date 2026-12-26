#!/usr/bin/env bash
# Puts the database and the pictures back from an opened copy. Run as root; the opened copy comes through stdin (see README.md):
#   ssh <server> /opt/qubagarden/restore.sh --yes < opened.tar
# The present database is not deleted: it stays under another name.
set -euo pipefail

root=/opt/qubagarden
name=qubagarden
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ ${1:-} == --yes ]] || { echo "This replaces the calendar, the site's texts and the pictures with the copy. Run again with --yes to continue." >&2; exit 1; }

umask 077
work=$(mktemp -d)
trap 'rm -rf "${work:?}"' EXIT
tar -xf - -C "$work" --no-same-owner
(cd "$work" && sha256sum --quiet -c SHA256SUMS)

cd /
pg() { runuser -u postgres -- "$@"; }
sql() { pg psql -v ON_ERROR_STOP=1 -Xq "$@"; }

# Everything is prepared next to the working database; until the last step nothing changes for the programs.
new=${name}_restore
old=${name}_before_$(date +%Y%m%d_%H%M%S)
sql -c "drop database if exists $new"
sql -c "create database $new owner $name template template0 encoding 'UTF8' locale_provider icu icu_locale 'und-x-icu'"
sql -c "revoke all on database $new from public"
sql -c "grant connect on database $new to \"$name-admin\", \"$name-bot\", \"$name-backup\""
pg pg_restore --exit-on-error --single-transaction -d "$new" < "$work/database.dump"
# Older copies have fewer columns.
later=$(awk -F'\t' 'NR == 1 { if (NF >= 8) printf ", steps"; if (NF >= 9) printf ", is_owner" }' "$work/visits.tsv")
sql -d "$new" -c "copy site_visits (id, started_at, day, country, is_new_person, seconds, actions$later) from stdin" < "$work/visits.tsv"

programs=("$name"-{worker,api,admin,bot})
trap 'rm -rf "${work:?}"; systemctl start "${programs[@]}"' EXIT
systemctl stop "${programs[@]}"
sql -o /dev/null -c "select pg_terminate_backend(pid) from pg_stat_activity where datname in ('$name', '$new')"
sql --single-transaction -c "alter database $name rename to $old" -c "alter database $new rename to $name"

find "$work/media" -maxdepth 1 -type f -exec install -m 644 -o "$name-admin" -g "$name-admin" -t "$root/media" -- {} +
echo "restored; the previous database is kept as $old"
