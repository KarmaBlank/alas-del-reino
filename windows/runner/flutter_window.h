#ifndef RUNNER_FLUTTER_WINDOW_H_
#define RUNNER_FLUTTER_WINDOW_H_

#include <flutter/dart_project.h>
#include <flutter/flutter_view_controller.h>
#include <flutter/method_channel.h>

#include <memory>

#include "win32_window.h"

// A window that does nothing but host a Flutter view.
class FlutterWindow : public Win32Window {
 public:
  // Creates a new FlutterWindow hosting a Flutter view running |project|.
  explicit FlutterWindow(const flutter::DartProject& project);
  virtual ~FlutterWindow();

  // Con la ventana de carga (`loading_window.h`): la del juego no se
  // muestra con el primer cuadro, sino cuando Dart avisa «listo» por el
  // canal `worldloom/carga` (o a los 5 min, por las dudas).
  void set_wait_for_ready(bool wait) { wait_for_ready_ = wait; }

 protected:
  // Win32Window:
  bool OnCreate() override;
  void OnDestroy() override;
  LRESULT MessageHandler(HWND window, UINT const message, WPARAM const wparam,
                         LPARAM const lparam) noexcept override;

 private:
  // The project to run.
  flutter::DartProject project_;

  // The Flutter instance hosted by this window.
  std::unique_ptr<flutter::FlutterViewController> flutter_controller_;

  bool wait_for_ready_ = false;
  bool shown_ = false;
  std::unique_ptr<flutter::MethodChannel<flutter::EncodableValue>> load_channel_;

  // Pantalla (`ui.md` §13.3): ventana, pantalla completa sin bordes o
  // ventana maximizada, pedida por Dart en el canal `worldloom/pantalla`.
  enum class Mode { kWindow, kFullscreen, kMaximized };
  std::unique_ptr<flutter::MethodChannel<flutter::EncodableValue>>
      display_channel_;
  Mode mode_ = Mode::kWindow;     // la pedida
  Mode applied_ = Mode::kWindow;  // la que tiene la ventana
  WINDOWPLACEMENT saved_placement_ = {sizeof(WINDOWPLACEMENT)};
  bool have_saved_ = false;

  // Lleva la ventana a [mode_] (si ya se ve; si no, al mostrarse).
  void ApplyMode();

  // En pantalla completa: cubre el monitor donde está la ventana.
  void FitMonitor();

  // Muestra la ventana del juego y funde la de carga (una vez).
  void Reveal();
};

#endif  // RUNNER_FLUTTER_WINDOW_H_
