#!/bin/bash
# Compila el traductor, traduce el juego y las pruebas a la vez, y compila todo.
cd "$(dirname "$0")/dart2cs"; D=/c/tools/flutter/bin/dart
$D compile exe bin/dart2cs.dart -o ../dart2cs.exe 2>&1 | grep -iE "error|bin/|lib/" | head -20
cd ../..
bash tools/gen.sh 2>&1 | grep -v "^fuera" & bash tools/gen_pruebas.sh 2>&1 | grep -v "^fuera" & wait
bash tools/build_pruebas.sh
