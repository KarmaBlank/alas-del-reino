#!/bin/bash
# Los errores agrupados, con 3 ejemplos de cada uno.
cd "$(dirname "$0")/.."; bash tools/ver.sh . 1500 > /tmp/ver.txt
for c in $(grep -oE "error CS[0-9]+" /tmp/err.txt | sort -u | cut -d' ' -f2); do grep -A1 " $c " /tmp/ver.txt | cut -c1-210 | head -${1:-9}; done
