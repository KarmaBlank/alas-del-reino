#!/bin/bash
# Muestra cada error con su línea: ver.sh [filtro] [cuántos]
cd "$(dirname "$0")/.."
grep -E "${1:-.}" /tmp/err.txt | grep -v Elapsed | head -${2:-60} | tr '\\' '/' | while IFS= read -r l; do
  f=$(echo "$l" | sed -E 's/^([^(]+)\(([0-9]+),([0-9]+)\).*/\1/'); n=$(echo "$l" | sed -E 's/^([^(]+)\(([0-9]+),([0-9]+)\).*/\2/')
  echo "$(basename $f):$n $(echo "$l" | sed -E 's/.*error (CS[0-9]+): (.*)/\1 \2/' | cut -c1-110)"; echo "    $(sed -n "${n}p" $f | sed 's/^ *//' | cut -c1-200)"
done
