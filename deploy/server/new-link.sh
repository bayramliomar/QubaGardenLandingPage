#!/usr/bin/env bash
# Creates the calendar link for one platform listing and prints it once:
#   /opt/qubagarden/new-link.sh booking floor1
# The link is a secret. An existing link is never replaced.
set -euo pipefail

[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
[[ $# -eq 2 ]] || { echo "usage: new-link.sh <airbnb|booking|vrbo> <floor1|floor2|whole>" >&2; exit 1; }
cd /opt/qubagarden/current/api
set -a; . /opt/qubagarden/config/api.env; set +a
exec runuser -u qubagarden -- ./QubaGarden.Api issue-link "$1" "$2"
