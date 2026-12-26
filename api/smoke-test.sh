#!/usr/bin/env bash
# Sobe a imagem e confere uma quantidade conhecida: o ambiente da imagem muda o que o xBIM lê.
set -euo pipefail
image=$1
container=$(docker run --rm -d -p 127.0.0.1::8080 -e ConnectionStrings__Database='Host=localhost' "$image")
trap 'docker stop "$container" >/dev/null' EXIT
url="http://$(docker port "$container" 8080/tcp)"
curl -sf --retry 30 --retry-delay 1 --retry-all-errors "$url/health/live" >/dev/null
docker run --rm -v "$(realpath "$(dirname "$0")/../samples"):/samples:ro" "$image" \
  read-elements /samples/building-architecture.ifc 2>/dev/null | grep -F '"value":1800,' >/dev/null ||
  { echo "A parede de exemplo deveria ter Length = 1800 mm." >&2; exit 1; }
echo "ok"
