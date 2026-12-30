#!/bin/bash
# Traduce las pruebas a pruebas/Gen.
cd "$(dirname "$0")/.."
cat tools/lista.txt tools/pruebas.txt > tools/.todo.txt
rm -rf ./pruebas/Gen
./tools/dart2cs.exe ../wl-obra tools/.todo.txt pruebas/Gen Test
