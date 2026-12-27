#!/usr/bin/env bash
# Builds the worker, the API, the admin panel and the Telegram bot and installs them on the server. Run from anywhere in the repo:
#   deploy/server/deploy.sh <ssh-host> [ssh options...]
# Does not touch config/worker.env - secret links are managed separately.
set -euo pipefail

host=${1:?ssh host is required}; shift
repo=$(git rev-parse --show-toplevel)
cd "$repo"
[[ -z $(git status --porcelain -- apps/api apps/admin apps/web/src deploy) ]] || { echo "commit apps/api, apps/admin, apps/web/src and deploy first" >&2; exit 1; }
release=$(date +%Y%m%d)-$(git rev-parse --short HEAD)

out=$(mktemp -d); trap 'rm -rf "$out"' EXIT
native=$(cygpath -m "$out" 2>/dev/null || echo "$out")
cp deploy/server/{install,uninstall,enable-web,new-link,admin,bot,chat,mail,convert-videos,backup,restore}.sh deploy/server/{README.md,backup-public.pem,*.service,*.path,*.timer,*.conf,*.sql} "$out/"

pnpm build:admin >/dev/null

cd apps/api
# Self-contained: the server needs no .NET 10 of its own.
for part in Worker Api Admin Bot; do
  dotnet publish "src/QubaGarden.$part" -c Release -r linux-x64 --self-contained -o "$native/app/${part,,}" --nologo -v q
done
cp -r ../admin/dist "$out/app/admin/wwwroot"
rm -f "$out"/app/*/appsettings.Development.json
dotnet ef migrations script --idempotent --project src/QubaGarden.Infrastructure -o "$native/schema.sql" >/dev/null
sed -i '1s/^\xEF\xBB\xBF//' "$out/schema.sql"

tar -C "$out" -czf - . | ssh "$@" "$host" "
  set -e; tmp=\$(mktemp -d); trap 'rm -rf \"\$tmp\"' EXIT
  tar -xzf - -C \"\$tmp\"; bash \"\$tmp/install.sh\" '$release'"
