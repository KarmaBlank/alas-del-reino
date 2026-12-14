#include "flutter_window.h"

#include <flutter/standard_method_codec.h>

#include <optional>

#include "flutter/generated_plugin_registrant.h"
#include "loading_window.h"
#include "utils.h"

namespace {
// Si Dart nunca avisa (un error antes de cargar), el juego se muestra igual.
constexpr UINT_PTR kRevealTimer = 0x5741;
constexpr UINT kRevealTimeoutMs = 5 * 60 * 1000;
}  // namespace

FlutterWindow::FlutterWindow(const flutter::DartProject& project)
    : project_(project) {}

FlutterWindow::~FlutterWindow() {}

bool FlutterWindow::OnCreate() {
  if (!Win32Window::OnCreate()) {
    return false;
  }

  RECT frame = GetClientArea();

  // The size here must match the window dimensions to avoid unnecessary surface
  // creation / destruction in the startup path.
  flutter_controller_ = std::make_unique<flutter::FlutterViewController>(
      frame.right - frame.left, frame.bottom - frame.top, project_);
  // Ensure that basic setup of the controller was successful.
  if (!flutter_controller_->engine() || !flutter_controller_->view()) {
    return false;
  }
  RegisterPlugins(flutter_controller_->engine());
  SetChildContent(flutter_controller_->view()->GetNativeWindow());

  if (wait_for_ready_) {
    load_channel_ =
        std::make_unique<flutter::MethodChannel<flutter::EncodableValue>>(
            flutter_controller_->engine()->messenger(), "worldloom/carga",
            &flutter::StandardMethodCodec::GetInstance());
    load_channel_->SetMethodCallHandler(
        [this](const flutter::MethodCall<flutter::EncodableValue>& call,
               std::unique_ptr<flutter::MethodResult<flutter::EncodableValue>>
                   result) {
          if (call.method_name() == "etapa") {
            const auto* text = std::get_if<std::string>(call.arguments());
            if (text) LoadingWindow::SetStage(Utf16FromUtf8(*text));
            result->Success();
          } else if (call.method_name() == "listo") {
            Reveal();
            result->Success();
          } else {
            result->NotImplemented();
          }
        });
    ::SetTimer(GetHandle(), kRevealTimer, kRevealTimeoutMs, nullptr);
  } else {
    flutter_controller_->engine()->SetNextFrameCallback([&]() {
      this->Show();
      this->ApplyMode();
    });
  }

  // Pantalla: Dart pide el modo al arrancar y al cambiarlo (Alt+Enter o
  // Ajustes ▸ Pantalla). Antes de mostrarse solo se recuerda.
  display_channel_ =
      std::make_unique<flutter::MethodChannel<flutter::EncodableValue>>(
          flutter_controller_->engine()->messenger(), "worldloom/pantalla",
          &flutter::StandardMethodCodec::GetInstance());
  display_channel_->SetMethodCallHandler(
      [this](const flutter::MethodCall<flutter::EncodableValue>& call,
             std::unique_ptr<flutter::MethodResult<flutter::EncodableValue>>
                 result) {
        if (call.method_name() != "modo") {
          result->NotImplemented();
          return;
        }
        const auto* name = std::get_if<std::string>(call.arguments());
        if (!name) {
          result->Error("args", "falta el modo");
          return;
        }
        if (*name == "completa") {
          mode_ = Mode::kFullscreen;
        } else if (*name == "maximizada") {
          mode_ = Mode::kMaximized;
        } else {
          mode_ = Mode::kWindow;
        }
        ApplyMode();
        result->Success();
      });

  // Flutter can complete the first frame before the "show window" callback is
  // registered. The following call ensures a frame is pending to ensure the
  // window is shown. It is a no-op if the first frame hasn't completed yet.
  flutter_controller_->ForceRedraw();

  return true;
}

void FlutterWindow::Reveal() {
  if (shown_) return;
  shown_ = true;
  ::KillTimer(GetHandle(), kRevealTimer);
  if (!LoadingWindow::Finish(GetHandle())) Show();
  ApplyMode();
}

void FlutterWindow::FitMonitor() {
  HWND h = GetHandle();
  MONITORINFO info = {sizeof(info)};
  if (!::GetMonitorInfoW(::MonitorFromWindow(h, MONITOR_DEFAULTTONEAREST),
                         &info)) {
    return;
  }
  const RECT& m = info.rcMonitor;  // el monitor entero: tapa la barra
  ::SetWindowPos(h, HWND_TOP, m.left, m.top, m.right - m.left,
                 m.bottom - m.top,
                 SWP_NOOWNERZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
}

void FlutterWindow::ApplyMode() {
  HWND h = GetHandle();
  if (!h || !::IsWindowVisible(h) || mode_ == applied_) return;
  // El tamaño y lugar de la ventana normal, para volver a ellos.
  if (applied_ == Mode::kWindow) {
    saved_placement_.length = sizeof(saved_placement_);
    have_saved_ = ::GetWindowPlacement(h, &saved_placement_) != 0;
  }
  if (mode_ == Mode::kFullscreen) {
    // Primero se des-maximiza; el estilo se lee después (si no, vuelve
    // a quedar WS_MAXIMIZE puesto).
    if (::IsZoomed(h)) ::ShowWindow(h, SW_RESTORE);
    const LONG style = ::GetWindowLongW(h, GWL_STYLE);
    ::SetWindowLongW(h, GWL_STYLE,
                     (style & ~(WS_OVERLAPPEDWINDOW | WS_MAXIMIZE)) |
                         WS_POPUP | WS_VISIBLE);
    FitMonitor();
  } else {
    const LONG style = ::GetWindowLongW(h, GWL_STYLE);
    ::SetWindowLongW(h, GWL_STYLE,
                     (style & ~WS_POPUP) | WS_OVERLAPPEDWINDOW | WS_VISIBLE);
    if (have_saved_ && applied_ != Mode::kWindow) {
      WINDOWPLACEMENT p = saved_placement_;
      p.showCmd = SW_SHOWNORMAL;
      ::SetWindowPlacement(h, &p);
    }
    ::SetWindowPos(h, nullptr, 0, 0, 0, 0,
                   SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER |
                       SWP_NOOWNERZORDER | SWP_FRAMECHANGED);
    if (mode_ == Mode::kMaximized) {
      ::ShowWindow(h, SW_MAXIMIZE);
      // En un monitor secundario Windows a veces deja la ventana
      // maximizada con su tamaño pero en el lugar de antes (asomando al
      // otro monitor): se la lleva al área de trabajo, con el borde
      // de siempre afuera.
      MONITORINFO info = {sizeof(info)};
      RECT r;
      if (::GetMonitorInfoW(::MonitorFromWindow(h, MONITOR_DEFAULTTONEAREST),
                            &info) &&
          ::GetWindowRect(h, &r)) {
        const RECT& work = info.rcWork;
        const int border =
            ((r.right - r.left) - (work.right - work.left)) / 2;
        const int x = work.left - border, y = work.top - border;
        if (r.left != x || r.top != y) {
          ::SetWindowPos(h, nullptr, x, y, 0, 0,
                         SWP_NOSIZE | SWP_NOZORDER | SWP_NOOWNERZORDER |
                             SWP_NOACTIVATE);
        }
      }
    }
  }
  applied_ = mode_;
}

void FlutterWindow::OnDestroy() {
  if (flutter_controller_) {
    flutter_controller_ = nullptr;
  }

  Win32Window::OnDestroy();
}

LRESULT
FlutterWindow::MessageHandler(HWND hwnd, UINT const message,
                              WPARAM const wparam,
                              LPARAM const lparam) noexcept {
  // Give Flutter, including plugins, an opportunity to handle window messages.
  if (flutter_controller_) {
    std::optional<LRESULT> result =
        flutter_controller_->HandleTopLevelWindowProc(hwnd, message, wparam,
                                                      lparam);
    if (result) {
      return *result;
    }
  }

  switch (message) {
    case WM_FONTCHANGE:
      flutter_controller_->engine()->ReloadSystemFonts();
      break;
    case WM_WINDOWPOSCHANGING:
      // Maximizada: siempre sobre el área de trabajo de su monitor, con el
      // borde afuera. En un monitor secundario Windows a veces la deja con
      // el tamaño de maximizada pero en el lugar de antes (asomando al
      // otro monitor).
      if (mode_ == Mode::kMaximized && ::IsZoomed(hwnd)) {
        auto* pos = reinterpret_cast<WINDOWPOS*>(lparam);
        MONITORINFO info = {sizeof(info)};
        RECT now;
        if (::GetMonitorInfoW(
                ::MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), &info) &&
            ::GetWindowRect(hwnd, &now)) {
          const RECT& work = info.rcWork;
          const int w = (pos->flags & SWP_NOSIZE) ? now.right - now.left
                                                  : pos->cx;
          const int border = (w - (work.right - work.left)) / 2;
          if (border >= 0 && border < 64) {
            pos->x = work.left - border;
            pos->y = work.top - border;
            pos->flags &= ~SWP_NOMOVE;
          }
        }
      }
      break;
    case WM_DISPLAYCHANGE:
      // Cambió la resolución: la pantalla completa vuelve a cubrirlo.
      if (applied_ == Mode::kFullscreen) FitMonitor();
      break;
    case WM_DPICHANGED:
      // La base ajusta el tamaño al nuevo DPI; en pantalla completa se
      // vuelve a cubrir el monitor.
      if (applied_ == Mode::kFullscreen) {
        const LRESULT r =
            Win32Window::MessageHandler(hwnd, message, wparam, lparam);
        FitMonitor();
        return r;
      }
      break;
    case WM_TIMER:
      if (wparam == kRevealTimer) {
        Reveal();
        return 0;
      }
      break;
  }

  return Win32Window::MessageHandler(hwnd, message, wparam, lparam);
}
