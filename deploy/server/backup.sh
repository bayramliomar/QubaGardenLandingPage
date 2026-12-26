#!/usr/bin/env bash
# Makes one locked copy of the database and the uploaded pictures. Run by qubagarden-backup.timer:
#   backup.sh /opt/qubagarden
# The copy is locked with backup-public.pem. The key that opens it is with the owner and never on this server.
# Not in the copy: videos (too big), login sessions, visitors' internet addresses, chats of the site, everything in config/ and admin-keys/.
set -euo pipefail

root=${1:?folder is required}
out=$root/backups
keep=3
export PGDATABASE=${PGDATABASE:-qubagarden}

work=$(mktemp -d)
trap 'rm -rf "${work:?}"' EXIT
umask 027

# Addresses and chats are deleted from the database after 30 days; a copy would keep them longer.
pg_dump --format=custom --exclude-table-data=admin_sessions --exclude-table-data=site_visits --exclude-table-data=owner_addresses \
  --exclude-table-data=chat_conversations --exclude-table-data=chat_messages > "$work/database.dump"
psql -v ON_ERROR_STOP=1 -Xq \
  -c "copy (select id, started_at, day, country, is_new_person, seconds, actions, steps, is_owner from site_visits) to stdout" > "$work/visits.tsv"

mkdir "$work/media"
find "$root/media" -maxdepth 1 -type f \( -name '*.jpg' -o -name '*.png' -o -name '*.webp' \) -exec cp -t "$work/media" -- {} +
(cd "$work" && find . -type f ! -name SHA256SUMS -exec sha256sum {} + > SHA256SUMS)

name=qubagarden-$(TZ=Asia/Baku date +%Y%m%d-%H%M%S).backup
tar -C "$work" -cf - . |
  openssl cms -encrypt -binary -stream -aes-256-gcm -outform DER \
    -recip "$root/backup-public.pem" -keyopt rsa_padding_mode:oaep -out "$out/$name.part"
# The bot takes only finished files.
mv "$out/$name.part" "$out/$name"

find "$out" -maxdepth 1 -name 'qubagarden-*.part' -delete
find "$out" -maxdepth 1 -name 'qubagarden-*.backup' | sort | head -n "-$keep" | while read -r old; do rm -f -- "$old"; done
echo "saved $name ($(stat -c %s "$out/$name") bytes)"
