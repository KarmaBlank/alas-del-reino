#!/bin/bash
# Desactivado: la migración terminó y src/Gen se edita a mano; esto lo borraría.
echo "gen.sh está desactivado: src/Gen ya es código normal"; exit 1
# Traduce lista.txt a src/Gen (lo de a_mano.txt se conoce pero no se escribe).
cd "$(dirname "$0")/.."
rm -rf ./src/Gen
./tools/dart2cs.exe ../wl-obra tools/lista.txt src/Gen
PYTHONUTF8=1 python tools/por_hilo.py
