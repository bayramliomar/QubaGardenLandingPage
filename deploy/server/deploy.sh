#!/usr/bin/env bash
# Builds the worker and installs it on the server. Run from anywhere in the repo:
#   deploy/server/deploy.sh <ssh-host> [ssh options...]
# Does not touch config/worker.env - secret links are managed separately.
set -euo pipefail

host=${1:?ssh host is required}; shift
repo=$(git rev-parse --show-toplevel)
cd "$repo"
[[ -z $(git status --porcelain -- apps/api deploy) ]] || { echo "commit apps/api and deploy first" >&2; exit 1; }
release=$(date +%Y%m%d)-$(git rev-parse --short HEAD)

out=$(mktemp -d); trap 'rm -rf "$out"' EXIT
native=$(cygpath -m "$out" 2>/dev/null || echo "$out")
cp deploy/server/{install.sh,uninstall.sh,README.md,qubagarden-worker.service} "$out/"

cd apps/api
# Self-contained: the server needs no .NET 10 of its own.
dotnet publish src/QubaGarden.Worker -c Release -r linux-x64 --self-contained -o "$native/app" --nologo -v q
rm -f "$out/app/appsettings.Development.json"
dotnet ef migrations script --idempotent --project src/QubaGarden.Infrastructure -o "$native/schema.sql" >/dev/null
sed -i '1s/^\xEF\xBB\xBF//' "$out/schema.sql"

tar -C "$out" -czf - . | ssh "$@" "$host" "
  set -e; tmp=\$(mktemp -d); trap 'rm -rf \"\$tmp\"' EXIT
  tar -xzf - -C \"\$tmp\"; bash \"\$tmp/install.sh\" '$release'"
