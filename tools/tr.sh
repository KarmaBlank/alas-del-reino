#!/bin/bash
# Compila el traductor y lo corre.
cd "$(dirname "$0")/dart2cs"; D=/c/tools/flutter/bin/dart
$D compile exe bin/dart2cs.dart -o ../dart2cs.exe 2>&1 | grep -iE "error|bin/|lib/" | head -20
bash ../gen.sh 2>&1 | tail -${1:-45}
