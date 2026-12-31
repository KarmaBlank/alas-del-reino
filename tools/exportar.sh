#!/bin/bash
# Arma el juego suelto en dist/juego y, con versión, su instalador.
#   tools/exportar.sh [X.Y.Z]
set -e
cd "$(dirname "$0")/.."; . tools/env.sh
V=$1
if [ -n "$V" ]; then
  [[ $V =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "versión inválida: $V"; exit 1; }
  sed -i "s/AppVersion = \"[^\"]*\"/AppVersion = \"$V\"/" src/Gen/App/AppVersion.cs
  sed -i "s/^application\/\(file\|product\)_version=.*/application\/\1_version=\"$V.0\"/" export_presets.cfg
fi
ls dist/paquetes/*.nupkg >/dev/null 2>&1 || python tools/runtime_local.py
rm -rf dist/juego; mkdir -p dist/juego
# Godot a veces termina de exportar y se queda colgado al cerrarse: cuando
# escribió todo («DONE») se le dan 20 s y se cierra desde aquí. La salida va a
# un archivo porque una tubería tampoco terminaría.
"$GD" --path . --headless --export-release Windows dist/juego/alas_del_reino.exe > dist/exportar.log 2>&1 < /dev/null &
G=$!; listo=0
for ((t = 0; t < 240; t++)); do
  kill -0 $G 2>/dev/null || break
  if grep -q "DONE.*savepack" dist/exportar.log && [ -f dist/juego/data_Worldloom_windows_x86_64/Worldloom.runtimeconfig.json ]; then listo=$((listo + 1)); fi
  [ $listo -ge 20 ] && break
  sleep 1
done
if kill -0 $G 2>/dev/null; then
  taskkill //F //T //PID "$(cat /proc/$G/winpid)" >/dev/null 2>&1 || true
  [ $listo -ge 20 ] || { echo "la exportación no terminó"; tail -25 dist/exportar.log; exit 1; }
  echo "(Godot no cerraba: cerrado)"
fi
wait $G 2>/dev/null || true
grep -q "DONE.*savepack" dist/exportar.log || { tail -25 dist/exportar.log; exit 1; }
grep -vE "^$|progress|^\[" dist/exportar.log | tail -${LINEAS:-25} || true
cp nativo/webrtc/worldloom_rtc.dll nativo/webrtc/libwebrtc.dll nativo/webrtc/LICENSE-libwebrtc.txt dist/juego/
[ -f dist/juego/alas_del_reino.exe ] && [ -d dist/juego/data_Worldloom_windows_x86_64 ] || { echo "no salió el juego"; exit 1; }
du -sh dist/juego
[ -z "$V" ] && exit 0
# Las DLL de Visual C++ que pide el puente del coop.
mkdir -p dist/runtime
CRT=$(ls -d "/c/Program Files (x86)/Microsoft Visual Studio/"*/*/VC/Redist/MSVC/*/x64/Microsoft.VC14*.CRT "/c/Program Files/Microsoft Visual Studio/"*/*/VC/Redist/MSVC/*/x64/Microsoft.VC14*.CRT 2>/dev/null | sort -V | tail -1)
for d in msvcp140 vcruntime140 vcruntime140_1; do cp "$CRT/$d.dll" dist/runtime/; done
W() { cygpath -w "$PWD/$1"; }
MSYS2_ARG_CONV_EXCL='*' "$(cygpath "$LOCALAPPDATA")/Programs/Inno Setup 6/ISCC.exe" /Q "/DAppVersion=$V" "/DAppVersionNumeric=$V" \
  "/DSourceDir=$(W dist/juego)" "/DRuntimeDir=$(W dist/runtime)" "/DOutputDir=$(W dist)" "$(W instalador/alas_del_reino.iss)"
N=AlasDelReino-Setup-$V.exe
(cd dist && sha256sum "$N" | sed 's/ \*/  /' > "$N.sha256" && cat "$N.sha256" && ls -la "$N" | awk '{print $5}')
