#ifndef RUNNER_LOADING_WINDOW_H_
#define RUNNER_LOADING_WINDOW_H_

#include <windows.h>

#include <string>

// La ventana de carga (`rendimiento.md` §7.0.1): mientras el juego carga,
// el hilo de Flutter (que en Windows es también el que atiende la ventana)
// se traba segundos seguidos compilando shaders, y eso no se puede partir
// ni mover de hilo. Esta ventana vive en su propio hilo, con su propio
// bucle de mensajes, y se anima sola a la frecuencia del monitor: Windows
// nunca la ve colgada y la animación nunca se traba. La ventana del juego
// queda oculta (sin «No responde») hasta que Dart avisa que cargó.
class LoadingWindow {
 public:
  // Abre la ventana en [rect] (coordenadas de pantalla) con su hilo.
  // [log_path]: si no está vacío, al terminar escribe ahí el tiempo de
  // cada cuadro de la animación.
  static void Start(const RECT& rect, const std::wstring& title, HICON icon,
                    const std::wstring& log_path);

  // El texto de la etapa (desde cualquier hilo).
  static void SetStage(const std::wstring& text);

  // Cargó: muestra [game] donde está la ventana de carga, justo debajo, y
  // la funde (desde cualquier hilo). Devuelve false si no había ventana.
  static bool Finish(HWND game);

  // Si la ventana de carga sigue abierta.
  static bool Active();
};

#endif  // RUNNER_LOADING_WINDOW_H_
