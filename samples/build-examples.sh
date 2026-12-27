#!/usr/bin/env bash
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
if [ "$mode" = --check ]; then
  cmp samples/building-architecture.ifc web/public/sample.ifc
  cmp samples/building-structural.ifc web/public/sample-structural.ifc
  cmp samples/building-hvac.ifc web/public/sample-hvac.ifc
else
  cp samples/building-architecture.ifc web/public/sample.ifc
  cp samples/building-structural.ifc web/public/sample-structural.ifc
  cp samples/building-hvac.ifc web/public/sample-hvac.ifc
fi
fetch() {
  local model=$1 path=$2
  if [ "$(jq 'has("file")' <<<"$model")" = true ]; then
    cp "samples/$(jq -r '.file' <<<"$model")" "$path"
    return
  fi
  curl -sSf --retry 3 "$(jq -r '.url' <<<"$model")" -o "$path"
  echo "$(jq -r '.sha256' <<<"$model")  $path" | sha256sum --check --quiet
}

read_with_api() {
  dotnet "$work/api/Volumetra.Api.dll" "$@" 2>"$work/api.log" | jq -c '.' ||
    { cat "$work/api.log" >&2; exit 1; }
}

while read -r example; do
  id=$(jq -r '.id' <<<"$example")
  budget=samples/budgets/$id.json
  mkdir -p "$output/$id" "$work/$id"

  models=()
  while read -r model; do
    model_id=$(jq -r '.id' <<<"$model")
    ifc=$work/$id/$model_id.ifc
    fetch "$model" "$ifc"
    models+=("$model_id=$ifc")
  done < <(jq -c '.models[]' <<<"$example")

  read_with_api takeoff "${models[@]}" >"$output/$id/takeoff.json"
  jq --arg id "$id" --slurpfile takeoff "$output/$id/takeoff.json" -f samples/summary.jq \
    "$work/summary.json" >"$work/next.json"
  mv "$work/next.json" "$work/summary.json"
  if [ -f "$budget" ]; then
    read_with_api budget "${models[0]#*=}" "$budget" >"$output/$id/budget.json"
  fi

  if [ "$mode" = --check ]; then
    cmp "$output/$id/takeoff.json" "web/public/examples/$id/takeoff.json"
    if [ -f "$budget" ]; then
      cmp "$output/$id/budget.json" "web/public/examples/$id/budget.json"
    fi
  else
    for model in "${models[@]}"; do
      fragments=$output/$id/${model%%=*}.frag
      [ -f "$fragments" ] || node web/scripts/convert-ifc.mjs "${model#*=}" "$fragments"
    done
  fi
  echo "$id: ok"
done < <(jq -c '.[]' samples/examples.json)

if [ "$mode" = --check ]; then
  cmp "$work/summary.json" web/src/app/examples/summary.json
else
  mv "$work/summary.json" "$summary"
fi
