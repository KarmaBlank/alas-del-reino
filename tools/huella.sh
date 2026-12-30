#!/bin/bash
# Compara la huella del mundo (tools/virtual/test/huella_test.dart) entre el
# juego de Flutter y este: si un renglón no coincide, esa parte no es la misma.
cd "$(dirname "$0")/.."; . tools/env.sh
R="$PWD"; T="$(mktemp -d)"; cp tools/virtual/test/huella_test.dart "$T/huella.dart"
cd ../wl-obra
/c/tools/flutter/bin/flutter test --no-pub "$(cygpath -m "$T")/huella.dart" 2>&1 | grep -o "HUELLA.*" | awk '!v[$0]++' > "$T/a"
"${PRUEBAS:-$R/pruebas/bin/Release/net10.0/Pruebas.exe}" --uno Worldloom.Test.HuellaTestLib 2>&1 | grep -o "HUELLA.*" > "$T/b"
wc -l < "$T/a"; diff "$T/a" "$T/b" && echo IGUALES
