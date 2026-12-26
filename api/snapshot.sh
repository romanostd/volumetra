#!/usr/bin/env bash
# Grava as respostas da API para o modelo de exemplo como arquivos, nos mesmos caminhos.
set -euo pipefail
image=$1
output=$2
container=$(docker run --rm -d -p 127.0.0.1::8080 -e ConnectionStrings__Database='Host=localhost' "$image")
trap 'docker stop "$container" >/dev/null' EXIT
url="http://$(docker port "$container" 8080/tcp)"
curl -sf --retry 30 --retry-delay 1 --retry-all-errors "$url/health/live" >/dev/null

mkdir -p "$output/api/elements"
curl -sf "$url/api/model" -o "$output/api/model"
ids=$(curl -sf "$url/api/elements" | jq -er '.[].globalId')
while read -r id; do
  curl -sf "$url/api/elements/$(jq -rn --arg id "$id" '$id | @uri')" -o "$output/api/elements/$id"
done <<< "$ids"
echo "$(wc -l <<< "$ids") elementos em $output/api"
