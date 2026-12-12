#ifndef RUNNER_SHADER_CACHE_H_
#define RUNNER_SHADER_CACHE_H_

#include <string>

// Caché en disco de los shaders compilados (`rendimiento.md` §7.0.2).
//
// En Windows, Flutter dibuja con ANGLE sobre Direct3D 11, y ANGLE pasa
// cada shader por `D3DCompile` (d3dcompiler_47.dll) en cada apertura: ~15 s
// de cada arranque. El motor no guarda nada entre aperturas, y ANGLE viene
// dentro de flutter_windows.dll sin exportar EGL (no se le puede dar un
// blob cache). Pero ANGLE busca `D3DCompile` con `GetProcAddress`: la
// importación de `GetProcAddress` de flutter_windows.dll se cambia por una
// que entrega una `D3DCompile` con caché. Clave: el texto HLSL completo,
// las definiciones, el punto de entrada, el perfil y las opciones (se
// comparan enteros, no solo su hash), así que un cambio de shader, de
// motor o de GPU que cambie el HLSL simplemente no acierta.
class ShaderCache {
 public:
  // Llamar antes de crear el motor de Flutter. [dir]: carpeta del caché
  // (se crea; ahí se guarda lo que se compila). [shipped_dir]: el caché
  // que viene con el juego (`data\shaders`, solo lectura; vacío: no hay),
  // armado por `tool/release.ps1` en la PC de quien publica: en una GPU
  // que genere el mismo HLSL, el primer arranque ya no compila.
  // [stats_path]: si no está vacío, ahí se anotan aciertos, fallos y el
  // tiempo compilando (JSON).
  static bool Install(const std::wstring& dir, const std::wstring& shipped_dir,
                      const std::wstring& stats_path);
};

#endif  // RUNNER_SHADER_CACHE_H_
