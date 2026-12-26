#!/usr/bin/env bash
# Gera os exemplos do site a partir dos IFCs de examples.json: as quantidades saem da API em
# .NET e o 3D sai do conversor da That Open. Com --check, só confere se as quantidades
# versionadas ainda são as que a API calcula.
set -euo pipefail
cd "$(dirname "$0")/.."
mode=${1:-build}
work=$(mktemp -d)
api=
cleanup() {
  [ -z "$api" ] || kill "$api" 2>/dev/null || true
  rm -rf "$work"
}
trap cleanup EXIT

output=web/public/examples
summary=web/src/app/examples/summary.json
if [ "$mode" = --check ]; then
  output=$work/examples
  summary=$work/summary.json
fi

dotnet build api/src/Volumetra.Api -c Release --verbosity quiet --output "$work/api"

read_elements() {
  local ifc=$1 target=$2 port=5099
  Model__Path=$ifc ConnectionStrings__Database='Host=localhost' \
    dotnet "$work/api/Volumetra.Api.dll" --urls "http://127.0.0.1:$port" >"$work/api.log" 2>&1 &
  api=$!
  if ! curl -sf --retry 60 --retry-delay 1 --retry-all-errors \
    "http://127.0.0.1:$port/api/elements" -o "$work/elements.json"; then
    cat "$work/api.log" >&2
    exit 1
  fi
  kill "$api"
  wait "$api" || true
  api=
  jq -c '.' "$work/elements.json" >"$target"
}

echo '{}' >"$work/summary.json"
while read -r example; do
  id=$(jq -r '.id' <<<"$example")
  if file=$(jq -er '.file' <<<"$example"); then
    ifc=$PWD/samples/$file
  else
    ifc=$work/$id.ifc
    curl -sSf --retry 3 "$(jq -r '.url' <<<"$example")" -o "$ifc"
    echo "$(jq -r '.sha256' <<<"$example")  $ifc" | sha256sum --check --quiet
  fi

  mkdir -p "$output/$id"
  read_elements "$ifc" "$output/$id/elements.json"
  jq --arg id "$id" --slurpfile elements "$output/$id/elements.json" \
    '.[$id] = ($elements[0] | {elements: length, withQuantity: map(select(.quantities != [])) | length})' \
    "$work/summary.json" >"$work/next.json"
  mv "$work/next.json" "$work/summary.json"

  if [ "$mode" = --check ]; then
    cmp "$output/$id/elements.json" "web/public/examples/$id/elements.json"
  elif [ ! -f "$output/$id/model.frag" ]; then
    # O conversor grava um id novo a cada vez; refazer sem necessidade só engordaria o Git.
    node web/scripts/convert-ifc.mjs "$ifc" "$output/$id/model.frag"
  fi
  echo "$id: ok"
done < <(jq -c '.[]' samples/examples.json)

if [ "$mode" = --check ]; then
  cmp "$work/summary.json" web/src/app/examples/summary.json
else
  mv "$work/summary.json" "$summary"
fi
