#!/usr/bin/env bash
# Gera os exemplos do site a partir dos IFCs de examples.json: as quantidades saem da API em
# .NET e o 3D sai do conversor da That Open. Com --check, só confere se as quantidades
# versionadas ainda são as que a API calcula.
set -euo pipefail
cd "$(dirname "$0")/.."
mode=${1:-build}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

output=web/public/examples
summary=web/src/app/examples/summary.json
if [ "$mode" = --check ]; then
  output=$work/examples
  summary=$work/summary.json
fi

dotnet build api/src/Volumetra.Api -c Release --verbosity quiet --output "$work/api"

echo '{}' >"$work/summary.json"
# O mesmo IFC pequeno que a página de envio oferece.
if [ "$mode" = --check ]; then
  cmp samples/building-architecture.ifc web/public/sample.ifc
else
  cp samples/building-architecture.ifc web/public/sample.ifc
fi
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
  dotnet "$work/api/Volumetra.Api.dll" takeoff "$ifc" 2>"$work/api.log" | jq -c '.' >"$output/$id/takeoff.json" ||
    { cat "$work/api.log" >&2; exit 1; }
  jq --arg id "$id" --slurpfile takeoff "$output/$id/takeoff.json" \
    '.[$id] = ($takeoff[0].elements | {elements: length, withQuantity: map(select(.measuredInParts or any(.quantities[]; .used))) | length})' \
    "$work/summary.json" >"$work/next.json"
  mv "$work/next.json" "$work/summary.json"

  dotnet "$work/api/Volumetra.Api.dll" budget "$ifc" "samples/budgets/$id.json" 2>"$work/api.log" | jq -c '.' >"$output/$id/budget.json" ||
    { cat "$work/api.log" >&2; exit 1; }

  if [ "$mode" = --check ]; then
    cmp "$output/$id/takeoff.json" "web/public/examples/$id/takeoff.json"
    cmp "$output/$id/budget.json" "web/public/examples/$id/budget.json"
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
