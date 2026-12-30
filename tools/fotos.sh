#!/bin/bash
# Saca varias tandas de fotos seguidas (un juego por vez):
#   tools/fotos.sh <carpeta> "fauna" "cueva" "bosque --hora 12"…
cd "$(dirname "$0")/.."; D=$1; shift
for m in "$@"; do set -- $m; n=$1; shift
  mkdir -p "$D/$n"; rm -f "$D/$n"/*.png "$D/$n"/*.txt
  WL_TAM=${WL_TAM:-1264x681} bash tools/jugar.sh ${WL_MAX:-240} "$@" --foto-$n "$D/$n" > "$D/$n.txt" 2>&1
  echo "$n: $(ls "$D/$n"/*.png 2>/dev/null | wc -l) fotos · $(grep -aE '^(ERROR|SHADER)' "$D/$n.txt" | grep -vE 'leaked|BUG|Pages in use|TaskCanceled|RID' | sort | uniq -c | head -3 | cut -c1-160 | tr '\n' '|')"
done
