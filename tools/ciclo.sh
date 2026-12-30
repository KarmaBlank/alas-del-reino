#!/bin/bash
# Compila el traductor, traduce el juego y lo compila. Deja los errores en /tmp/err.txt.
cd "$(dirname "$0")/dart2cs"; D=/c/tools/flutter/bin/dart
$D compile exe bin/dart2cs.dart -o ../dart2cs.exe 2>&1 | grep -iE "error|bin/|lib/" | head -20
cd ../..
nice -n 15 bash tools/gen.sh 2>&1 | grep -v "^fuera" | head -30
bash /tmp/b.sh; echo "a mano: $(grep -vc 'src.Gen' /tmp/err.txt)"
grep -oE "error CS[0-9]+" /tmp/err.txt | sort | uniq -c | sort -rn | head -20
