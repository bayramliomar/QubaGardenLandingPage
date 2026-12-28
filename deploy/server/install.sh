#!/usr/bin/env bash
# Installs or updates the Quba Garden worker, API, admin panel and Telegram bot. Run as root, from the unpacked package:
#   ./install.sh <release-id>
# Expects next to it: app/{worker,api,admin,bot} (published), schema.sql, {admin,bot}-access.sql, unit files, scripts, backup-public.pem, README.md.
# config/worker.env must already exist - it holds the secret calendar links.
set -euo pipefail

root=/opt/qubagarden
name=qubagarden
here=$(cd "$(dirname "$0")" && pwd)
release=${1:?release id is required}
[[ $release =~ ^[A-Za-z0-9._-]+$ ]] || { echo "bad release id" >&2; exit 1; }
[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ -s $root/config/worker.env ]] || { echo "$root/config/worker.env is missing" >&2; exit 1; }

command -v ffmpeg >/dev/null || { echo "ffmpeg is missing: apt-get install --no-install-recommends ffmpeg" >&2; exit 1; }

id "$name" &>/dev/null || useradd --system --no-create-home --home-dir "$root" --shell /usr/sbin/nologin "$name"
for user in "$name-admin" "$name-bot" "$name-backup"; do
  id "$user" &>/dev/null || useradd --system --no-create-home --home-dir "$root" --shell /usr/sbin/nologin "$user"
done
# Members may leave error reports for the bot.
getent group "$name-errors" >/dev/null || groupadd --system "$name-errors"
usermod -aG "$name-errors" "$name"
usermod -aG "$name-errors" "$name-admin"

# Postgres recognises the system user over the local socket, so there is no password to store.
pg() { (cd / && runuser -u postgres -- psql -v ON_ERROR_STOP=1 -XAtq "$@"); }
[[ $(pg -c "select 1 from pg_roles where rolname='$name'") == 1 ]] || pg -c "create role $name login"
for role in "$name-admin" "$name-bot" "$name-backup"; do
  [[ $(pg -c "select 1 from pg_roles where rolname='$role'") == 1 ]] || pg -c "create role \"$role\" login"
done
if [[ $(pg -c "select 1 from pg_database where datname='$name'") != 1 ]]; then
  pg -c "create database $name owner $name template template0 encoding 'UTF8' locale_provider icu icu_locale 'und-x-icu'"
  pg -c "revoke all on database $name from public"
fi
pg -c "grant connect on database $name to \"$name-admin\", \"$name-bot\", \"$name-backup\""
# A copy needs every row. It reads and cannot write.
pg -c "alter role \"$name-backup\" bypassrls" -c "alter role \"$name-backup\" set default_transaction_read_only = on" -c "grant pg_read_all_data to \"$name-backup\""

install -d -m 755 "$root" "$root/releases"
# Uploaded pictures and videos are public; the keys protect the Authenticator secret.
install -d -m 755 -o "$name-admin" -g "$name-admin" "$root/media"
install -d -m 700 -o "$name-admin" -g "$name-admin" "$root/admin-keys"
install -d -m 700 -o "$name-bot" -g "$name-bot" "$root/bot-state"
install -d -m 770 -o "$name-bot" -g "$name-errors" "$root/errors"
# Locked copies: the bot reads them and sends the newest to the owner.
install -d -m 750 -o "$name-backup" -g "$name-bot" "$root/backups"
# No secrets here: the database is reached over the local socket.
cat > "$root/config/api.env" <<'ENV'
ConnectionStrings__Postgres="Host=/var/run/postgresql;Database=qubagarden;Username=qubagarden"
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5150
AllowedHosts="calendar.qubagarden.com;127.0.0.1"
Export__PublicBaseUrl=https://calendar.qubagarden.com
Media__LocalPath=/opt/qubagarden/media
Media__PublicBaseUrl=https://calendar.qubagarden.com/media/
ENV
cat > "$root/config/admin.env" <<'ENV'
ConnectionStrings__Postgres="Host=/var/run/postgresql;Database=qubagarden;Username=qubagarden-admin"
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5151
Admin__PublicBaseUrl=https://admin.qubagarden.com
Media__LocalPath=/opt/qubagarden/media
Media__PublicBaseUrl=/media/
DataProtection__KeysPath=/opt/qubagarden/admin-keys
ENV
cat > "$root/config/bot.env" <<'ENV'
ConnectionStrings__Postgres="Host=/var/run/postgresql;Database=qubagarden;Username=qubagarden-bot"
DOTNET_ENVIRONMENT=Production
Admin__PublicBaseUrl=https://admin.qubagarden.com
Bot__StatePath=/opt/qubagarden/bot-state/alerts.json
Bot__BackupsPath=/opt/qubagarden/backups
Bot__Services__api=http://127.0.0.1:5150/health/live
Bot__Services__admin=http://127.0.0.1:5151/
Bot__Features__chat=http://127.0.0.1:5150/v1/chat
Bot__Features__offer=http://127.0.0.1:5150/v1/offer
ENV
# The secret part of the panel's address. Created once; admin.sh new-key replaces it.
[[ -s $root/config/admin-key.env ]] ||
  (umask 077; echo "Admin__EntryKey=$(openssl rand -hex 20)" > "$root/config/admin-key.env")
chown root:"$name" "$root/config" "$root"/config/*.env
chmod 750 "$root/config"
chmod 640 "$root"/config/*.env
# Read by systemd, admin.sh, bot.sh, chat.sh and mail.sh, all root.
for secret in "$root"/config/{admin-key,bot-secret,chat-secret,mail-secret}.env; do
  if [[ -e $secret ]]; then chown root:root "$secret"; chmod 600 "$secret"; fi
done

rm -rf "${root:?}/releases/$release"
cp -r "$here/app" "$root/releases/$release"
chown -R root:root "$root/releases/$release"
chmod -R u=rwX,go=rX "$root/releases/$release"
chmod 755 "$root/releases/$release/worker/QubaGarden.Worker" "$root/releases/$release/api/QubaGarden.Api" \
  "$root/releases/$release/admin/QubaGarden.Admin" "$root/releases/$release/bot/QubaGarden.Bot"
install -m 644 "$here/README.md" "$root/README.md"
install -m 644 "$here"/nginx-{calendar,admin}.qubagarden.com.conf "$root/"
install -m 700 "$here"/{uninstall,enable-web,new-link,admin,bot,chat,mail,restore}.sh "$root/"
install -m 755 "$here"/{convert-videos,backup}.sh "$root/"
install -m 644 "$here/backup-public.pem" "$root/"

(cd / && runuser -u "$name" -- psql -v ON_ERROR_STOP=1 -Xq -d "$name") < "$here/schema.sql"
for part in admin bot; do
  (cd / && runuser -u "$name" -- psql -v ON_ERROR_STOP=1 -Xq --single-transaction -d "$name") < "$here/$part-access.sql"
done

ln -sfn "$root/releases/$release" "$root/current"
install -m 644 "$here/$name"-{worker,api,admin,bot,videos,backup}.service "$here/$name-videos.path" "$here/$name-backup.timer" /etc/systemd/system/
systemctl daemon-reload
systemctl enable --quiet "$name"-{worker,api,admin,bot} "$name-videos.path" "$name-backup.timer"
systemctl restart "$name"-{worker,api,admin,bot} "$name-videos.path" "$name-backup.timer"
# Videos uploaded before this version; the folder itself starts the rest.
systemctl start --no-block "$name-videos.service"
echo "installed $release"
