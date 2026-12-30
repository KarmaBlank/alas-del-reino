#!/bin/bash
# Compila y resume los errores.
cd "$(dirname "$0")/.."; . tools/env.sh
dotnet build -c Debug 2>&1 | grep -E "error|Elapsed" | sed 's/ \[.*//' | sed 's/.*worldloom-godot.//' | sort -u > /tmp/err.txt
wc -l < /tmp/err.txt; grep -oE "error CS[0-9]+" /tmp/err.txt | sort | uniq -c | sort -rn | head -40
