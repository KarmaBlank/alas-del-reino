#!/bin/bash
# Compila el puente de WebRTC (`nativo/webrtc/puente.cc`) contra la biblioteca
# que trae flutter_webrtc 1.7.0 en el caché de Dart, y la deja al lado.
cd "$(dirname "$0")/../nativo/webrtc"
F="$(cygpath -w ~/AppData/Local/Pub/Cache/hosted/pub.dev/flutter_webrtc-1.7.0/third_party/libwebrtc)"
cat > c.bat <<B
@call "C:\\Program Files (x86)\\Microsoft Visual Studio\\2022\\BuildTools\\VC\\Auxiliary\\Build\\vcvars64.bat" >nul
@cl /nologo /std:c++17 /O2 /EHsc /MD /LD /utf-8 /DLIB_WEBRTC_API_DLL /DRTC_DESKTOP_DEVICE /DNOMINMAX /DWEBRTC_WIN /DWIN32 /I"$F\\include" puente.cc /Fe:worldloom_rtc.dll /link "$F\\lib\\libwebrtc.dll.lib" ws2_32.lib
B
cmd //c ".\\c.bat"; rm -f c.bat *.obj *.exp *.lib
cp -u "$F\\lib\\libwebrtc.dll" .; cp "$F\\LICENSE" LICENSE-libwebrtc.txt; ls -la
