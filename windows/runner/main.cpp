#include <flutter/dart_project.h>
#include <flutter/flutter_view_controller.h>
#include <windows.h>

#include <string>

#include "flutter_window.h"
#include "loading_window.h"
#include "resource.h"
#include "shader_cache.h"
#include "utils.h"

int APIENTRY wWinMain(_In_ HINSTANCE instance, _In_opt_ HINSTANCE prev,
                      _In_ wchar_t *command_line, _In_ int show_command) {
  // Attach to console when present (e.g., 'flutter run') or create a
  // new console when running with a debugger.
  if (!::AttachConsole(ATTACH_PARENT_PROCESS) && ::IsDebuggerPresent()) {
    CreateAndAttachConsole();
  }

  // Initialize COM, so that it is available for use in the library and/or
  // plugins.
  ::CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

  flutter::DartProject project(L"data");
  // flutter_scene renderiza con Flutter GPU, que viene apagado por defecto.
  project.set_enable_flutter_gpu(true);

  std::vector<std::string> command_line_arguments =
      GetCommandLineArguments();
  // La ventana de carga en su propio hilo (`rendimiento.md` §7.0.1), salvo
  // con `--sin-ventana-carga` (como antes, para comparar).
  // `--tiempos-carga <archivo>`: el tiempo de cada cuadro de su animación.
  bool loading_window = true;
  bool shader_cache = true;
  std::wstring loading_log;
  std::wstring shader_dir;
  for (size_t i = 0; i < command_line_arguments.size(); i++) {
    const std::string& a = command_line_arguments[i];
    if (a == "--sin-ventana-carga") loading_window = false;
    if (a == "--sin-cache-shaders") shader_cache = false;
    // Para `tool/release.ps1`: guarda los shaders en esta carpeta (la
    // `data\shaders` del juego que se publica) y no usa otro caché.
    if (a == "--cache-shaders-en" && i + 1 < command_line_arguments.size()) {
      shader_dir = Utf16FromUtf8(command_line_arguments[i + 1]);
    }
    if (a == "--tiempos-carga" && i + 1 < command_line_arguments.size()) {
      loading_log = Utf16FromUtf8(command_line_arguments[i + 1]);
    }
  }

  project.set_dart_entrypoint_arguments(std::move(command_line_arguments));

  // Los shaders compilados quedan en disco entre aperturas
  // (`rendimiento.md` §7.0.2), salvo con `--sin-cache-shaders`. Primero el
  // caché del usuario, después el que viene con el juego.
  wchar_t local[MAX_PATH];
  wchar_t exe[MAX_PATH];
  ::GetModuleFileNameW(nullptr, exe, MAX_PATH);
  std::wstring shipped(exe);
  shipped = shipped.substr(0, shipped.find_last_of(L'\\')) + L"\\data\\shaders";
  const std::wstring stats =
      loading_log.empty() ? std::wstring() : loading_log + L".shaders.json";
  if (shader_cache && !shader_dir.empty()) {
    ShaderCache::Install(shader_dir, std::wstring(), stats);
  } else if (shader_cache &&
             ::GetEnvironmentVariableW(L"LOCALAPPDATA", local, MAX_PATH) > 0) {
    ShaderCache::Install(std::wstring(local) + L"\\alas_del_reino\\shaders",
                         shipped, stats);
  }

  FlutterWindow window(project);
  window.set_wait_for_ready(loading_window);
  Win32Window::Point origin(10, 10);
  // Compilaciones de prueba (el exe corre desde `build\windows\`): abren en
  // un monitor que no sea el principal, si hay, para no tapar al dueño. El
  // juego instalado no se toca.
  wchar_t exe_path[MAX_PATH];
  ::GetModuleFileNameW(nullptr, exe_path, MAX_PATH);
  if (wcsstr(exe_path, L"\\build\\windows\\") != nullptr) {
    RECT other = {};
    ::EnumDisplayMonitors(
        nullptr, nullptr,
        [](HMONITOR m, HDC, LPRECT, LPARAM out) -> BOOL {
          MONITORINFO info = {sizeof(info)};
          if (::GetMonitorInfoW(m, &info) &&
              !(info.dwFlags & MONITORINFOF_PRIMARY)) {
            *reinterpret_cast<RECT*>(out) = info.rcWork;
            return FALSE;
          }
          return TRUE;
        },
        reinterpret_cast<LPARAM>(&other));
    if (other.right > other.left) {
      origin = Win32Window::Point(other.left + 40, other.top + 40);
    }
  }
  Win32Window::Size size(1280, 720);
  if (!window.Create(L"Worldloom", origin, size)) {
    return EXIT_FAILURE;
  }
  if (loading_window) {
    RECT rect;
    ::GetWindowRect(window.GetHandle(), &rect);
    LoadingWindow::Start(
        rect, L"Worldloom",
        ::LoadIcon(::GetModuleHandle(nullptr), MAKEINTRESOURCE(IDI_APP_ICON)),
        loading_log);
  }
  window.SetQuitOnClose(true);

  const auto handle = [](::MSG& msg) {
    // Autorrepetición de Windows (bit 30: la tecla ya estaba abajo): con
    // FPS bajos, ~30 eventos por segundo por tecla mantenida llenaban la
    // cola de Flutter y las teclas llegaban segundos tarde (`ui.md`
    // §13.8.1). El juego lee lo mantenido del estado real; solo se dejan
    // repetir las de editar texto.
    if ((msg.message == WM_KEYDOWN || msg.message == WM_SYSKEYDOWN) &&
        (msg.lParam & (1 << 30)) != 0 && msg.wParam != VK_BACK &&
        msg.wParam != VK_DELETE && msg.wParam != VK_LEFT &&
        msg.wParam != VK_RIGHT && msg.wParam != VK_UP &&
        msg.wParam != VK_DOWN) {
      return;
    }
    ::TranslateMessage(&msg);
    ::DispatchMessage(&msg);
  };

  ::MSG msg;
  bool quit = false;
  while (!quit && ::GetMessage(&msg, nullptr, 0, 0)) {
    handle(msg);
    // Windows entrega los mensajes publicados (las tareas y los cuadros de
    // Flutter) antes que el mouse y el teclado. Con FPS bajos siempre hay
    // uno pendiente y la entrada no salía nunca de la cola: a 25 FPS los
    // menús no recibían ningún clic (`ui.md` §13.8.1). Después de cada
    // mensaje se atiende toda la entrada que espera.
    while (::PeekMessage(&msg, nullptr, 0, 0, PM_REMOVE | PM_QS_INPUT)) {
      if (msg.message == WM_QUIT) {
        quit = true;
        break;
      }
      handle(msg);
    }
  }

  ::CoUninitialize();
  return EXIT_SUCCESS;
}
