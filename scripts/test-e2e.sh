#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"
require podman
cd "$ROOT"

version="$(playwright_version)"
channel="$(sdk_channel)"
browsers="mcr.microsoft.com/playwright/dotnet:v$version-noble"
sdk="mcr.microsoft.com/dotnet/sdk:$channel"
image="localhost/chaos-e2e:v$version-sdk$channel"
out="$ARTIFACTS/e2e"
rm -rf "$out"
mkdir -p "$out"

step "End-to-end tests in $browsers with $sdk"
podman pull --quiet "$browsers" >/dev/null
podman pull --quiet "$sdk" >/dev/null
podman build --quiet --tag "$image" - >/dev/null <<EOF
FROM $browsers
COPY --from=$sdk /usr/share/dotnet /usr/share/dotnet
EOF
podman run --rm \
    --shm-size=1g \
    --security-opt label=disable \
    --volume "$ROOT:/src:ro" \
    --volume "$out:/out" \
    --volume chaos-e2e-nuget:/root/.nuget/packages \
    --env CI="${CI:-}" \
    "$image" bash /src/scripts/e2e-container.sh
