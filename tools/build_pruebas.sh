#!/bin/bash
cd "$(dirname "$0")/../pruebas"; . ../tools/env.sh; cp -n ../nuget.config . 2>/dev/null
dotnet build -c Release 2>&1 | grep -E "error|Elapsed" | sed 's/ \[.*//' | sed 's/.*worldloom-godot.//' | sort -u > /tmp/err.txt
wc -l < /tmp/err.txt; grep -oE "error [A-Z]+[0-9]+" /tmp/err.txt | sort | uniq -c | sort -rn | head -40
