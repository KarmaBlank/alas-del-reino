#!/bin/bash
# Abre el juego para probar: monitor 2 (`WL_MONITOR`, contando desde 0; abierto a
# mano, el juego sale en el principal), sin robar el foco, sin sonido y con un
# guardado aparte (`.prueba/`). Fotos: WL_FOTOS="20=C:/a.png;30=C:/b.png".
# `WL_EXE=dist/juego/alas_del_reino.exe` prueba el juego exportado.
# `WL_GODOT=--gpu-profile` pasa opciones a Godot (esa cuenta en qué se va la placa).
#   tools/jugar.sh <segundos máximos> [argumentos del juego…]
cd "$(dirname "$0")/.."; . tools/env.sh
# `tools/local.sh` (sin subir) puede poner el candado que comparten varias sesiones.
[ -e tools/local.sh ] && . tools/local.sh
L=${WL_CANDADO:-$PWD/.pantalla.lock}
if [ -e "$L" ]; then echo "pantalla ocupada: $(cat "$L")"; exit 1; fi
if tasklist | grep -qi "alas_del_reino.exe"; then echo "hay otro juego nuestro abierto"; exit 1; fi
T=$1; shift
# `WL_SIN_KIT=1`: como un jugador nuevo, sin las herramientas de `--prueba`.
KIT=--prueba; [ -n "$WL_SIN_KIT" ] && KIT=
echo "worldloom-godot $(date +%H:%M:%S)" > "$L"; trap 'rm -f "$L"' EXIT
# Cada prueba empieza con un mundo limpio; `WL_GUARDADO=1` sigue con el de antes.
[ -z "$WL_GUARDADO" ] && rm -rf .prueba/alas_del_reino
mkdir -p .prueba/alas_del_reino
[ -e .prueba/alas_del_reino/ajustes.json ] || echo '{"ave":1365,"ave_con_camara":false,"fov_primera_persona":100.0,"calidad":"high"}' > .prueba/alas_del_reino/ajustes.json
AT=.; [ -n "$WL_EXE" ] && AT=$(dirname "$WL_EXE")
printf "[display]\nwindow/size/no_focus=$([ -n "$WL_FOCO" ] && echo false || echo true)\nwindow/vsync/vsync_mode=0\n" > "$AT/override.cfg"
export WL_MUDO=1 WORLDLOOM_PRUEBA=1 APPDATA="$(cygpath -w "$PWD/.prueba")"
if [ -n "$WL_EXE" ]; then
  # El .exe no escribe en la consola: su registro se muestra al final.
  LOG=$(cygpath -w "$PWD/.prueba/registro.txt"); rm -f .prueba/registro.txt
  timeout "$T" nice -n 5 "$WL_EXE" $WL_GODOT --log-file "$LOG" --screen ${WL_MONITOR:-1} --resolution ${WL_TAM:-1280x720} -- $KIT "$@" 2>&1
  cat .prueba/registro.txt
else
  timeout "$T" nice -n 5 "$GD" $WL_GODOT --path . --screen ${WL_MONITOR:-1} --resolution ${WL_TAM:-1280x720} -- $KIT "$@" 2>&1
fi
rm -f "$AT/override.cfg"
