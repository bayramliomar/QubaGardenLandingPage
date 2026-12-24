#!/usr/bin/env bash
# Installs or updates the Quba Garden worker. Run as root, from the unpacked package:
#   ./install.sh <release-id>
# Expects next to it: app/ (published worker), schema.sql, the unit file, uninstall.sh, README.md.
# config/worker.env must already exist - it holds the secret calendar links.
set -euo pipefail

root=/opt/qubagarden
name=qubagarden
here=$(cd "$(dirname "$0")" && pwd)
release=${1:?release id is required}
[[ $release =~ ^[A-Za-z0-9._-]+$ ]] || { echo "bad release id" >&2; exit 1; }
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ -s $root/config/worker.env ]] || { echo "$root/config/worker.env is missing" >&2; exit 1; }

id "$name" &>/dev/null || useradd --system --no-create-home --home-dir "$root" --shell /usr/sbin/nologin "$name"

# Postgres recognises the system user over the local socket, so there is no password to store.
pg() { (cd / && runuser -u postgres -- psql -v ON_ERROR_STOP=1 -XAtq "$@"); }
[[ $(pg -c "select 1 from pg_roles where rolname='$name'") == 1 ]] || pg -c "create role $name login"
if [[ $(pg -c "select 1 from pg_database where datname='$name'") != 1 ]]; then
  pg -c "create database $name owner $name template template0 encoding 'UTF8' locale_provider icu icu_locale 'und-x-icu'"
  pg -c "revoke all on database $name from public"
fi

install -d -m 755 "$root" "$root/releases"
chown root:"$name" "$root/config" "$root/config/worker.env"
chmod 750 "$root/config"
chmod 640 "$root/config/worker.env"

rm -rf "${root:?}/releases/$release"
cp -r "$here/app" "$root/releases/$release"
chown -R root:root "$root/releases/$release"
chmod -R u=rwX,go=rX "$root/releases/$release"
chmod 755 "$root/releases/$release/QubaGarden.Worker"
install -m 644 "$here/README.md" "$root/README.md"
install -m 700 "$here/uninstall.sh" "$root/uninstall.sh"

(cd / && runuser -u "$name" -- psql -v ON_ERROR_STOP=1 -Xq -d "$name") < "$here/schema.sql"

ln -sfn "$root/releases/$release" "$root/current"
install -m 644 "$here/$name-worker.service" "/etc/systemd/system/$name-worker.service"
systemctl daemon-reload
systemctl enable --quiet "$name-worker"
systemctl restart "$name-worker"
echo "installed $release"
