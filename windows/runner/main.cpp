#include <flutter/dart_project.h>
#include <flutter/flutter_view_controller.h>
#include <windows.h>

#include <string>

#include "flutter_window.h"
#include "loading_window.h"
#include "resource.h"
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
  std::wstring loading_log;
  for (size_t i = 0; i < command_line_arguments.size(); i++) {
    const std::string& a = command_line_arguments[i];
    if (a == "--sin-ventana-carga") loading_window = false;
    if (a == "--tiempos-carga" && i + 1 < command_line_arguments.size()) {
      loading_log = Utf16FromUtf8(command_line_arguments[i + 1]);
    }
  }

  project.set_dart_entrypoint_arguments(std::move(command_line_arguments));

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

  ::MSG msg;
  while (::GetMessage(&msg, nullptr, 0, 0)) {
    ::TranslateMessage(&msg);
    ::DispatchMessage(&msg);
  }

  ::CoUninitialize();
  return EXIT_SUCCESS;
}
