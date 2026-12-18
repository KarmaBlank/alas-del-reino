#include "loading_window.h"

#include <dwmapi.h>
#include <objidl.h>
#include <gdiplus.h>

#include <algorithm>
#include <atomic>
#include <cmath>
#include <cstdio>
#include <mutex>
#include <thread>
#include <vector>

namespace {

constexpr UINT kFinishMessage = WM_APP + 1;
constexpr wchar_t kClassName[] = L"WORLDLOOM_CARGA";
constexpr double kFadeSeconds = 0.35;
constexpr double kPi = 3.14159265358979323846;

std::atomic<HWND> g_hwnd{nullptr};
std::atomic<bool> g_active{false};
std::mutex g_stage_mutex;
std::wstring g_stage = L"Despertando el mundo…";
std::wstring g_title;
std::wstring g_log_path;
HICON g_icon = nullptr;

// Lo que usa el hilo de la ventana (solo él lo toca).
struct State {
  LARGE_INTEGER freq{};
  LARGE_INTEGER start{};
  int width = 0, height = 0;
  HDC mem_dc = nullptr;
  HBITMAP mem_bitmap = nullptr;
  HGDIOBJ old_bitmap = nullptr;
  // El fondo ya armado (cielo, título y etapa), en GDI: se copia con
  // BitBlt (barato) y solo se rearma si cambia el tamaño o la etapa.
  HDC bg_dc = nullptr;
  HBITMAP bg_bitmap = nullptr;
  HGDIOBJ bg_old = nullptr;
  // La base (cielo y título, cara de armar): una vez por tamaño.
  HDC base_dc = nullptr;
  HBITMAP base_bitmap = nullptr;
  HGDIOBJ base_old = nullptr;
  std::wstring bg_stage;
  int finish_frame = -1;  // el cuadro en que llegó el aviso de que cargó
  double paint_worst = 0;  // ms del cuadro más caro de pintar
  double fade_from = -1;  // segundos en que empezó a fundirse; -1 = no
  HWND game = nullptr;
  std::vector<double> frames;  // ms entre cuadros
};
State* g_state = nullptr;

double Now(const State& s) {
  LARGE_INTEGER t;
  ::QueryPerformanceCounter(&t);
  return double(t.QuadPart - s.start.QuadPart) / double(s.freq.QuadPart);
}

void FreeBuffers(State& s) {
  if (s.mem_dc) {
    ::SelectObject(s.mem_dc, s.old_bitmap);
    ::DeleteObject(s.mem_bitmap);
    ::DeleteDC(s.mem_dc);
    s.mem_dc = nullptr;
  }
  if (s.bg_dc) {
    ::SelectObject(s.bg_dc, s.bg_old);
    ::DeleteObject(s.bg_bitmap);
    ::DeleteDC(s.bg_dc);
    s.bg_dc = nullptr;
  }
  if (s.base_dc) {
    ::SelectObject(s.base_dc, s.base_old);
    ::DeleteObject(s.base_bitmap);
    ::DeleteDC(s.base_dc);
    s.base_dc = nullptr;
  }
}

// La base (cielo de noche y título) y los búferes: una vez por tamaño.
void BuildBase(State& s, HWND hwnd) {
  FreeBuffers(s);
  RECT r;
  ::GetClientRect(hwnd, &r);
  s.width = std::max<int>(1, r.right - r.left);
  s.height = std::max<int>(1, r.bottom - r.top);
  HDC dc = ::GetDC(hwnd);
  s.mem_dc = ::CreateCompatibleDC(dc);
  s.mem_bitmap = ::CreateCompatibleBitmap(dc, s.width, s.height);
  s.old_bitmap = ::SelectObject(s.mem_dc, s.mem_bitmap);
  s.bg_dc = ::CreateCompatibleDC(dc);
  s.bg_bitmap = ::CreateCompatibleBitmap(dc, s.width, s.height);
  s.bg_old = ::SelectObject(s.bg_dc, s.bg_bitmap);
  s.base_dc = ::CreateCompatibleDC(dc);
  s.base_bitmap = ::CreateCompatibleBitmap(dc, s.width, s.height);
  s.base_old = ::SelectObject(s.base_dc, s.base_bitmap);
  ::ReleaseDC(hwnd, dc);
  s.bg_stage = L"\x1";  // fuerza armar la etapa

  Gdiplus::Graphics g(s.base_dc);
  g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
  g.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);
  Gdiplus::LinearGradientBrush sky(
      Gdiplus::Point(0, 0), Gdiplus::Point(0, s.height),
      Gdiplus::Color(255, 13, 24, 40), Gdiplus::Color(255, 34, 50, 72));
  g.FillRectangle(&sky, 0, 0, s.width, s.height);
  // Un resplandor tibio detrás del título.
  Gdiplus::GraphicsPath glow;
  const float gw = s.width * 0.7f, gh = s.height * 0.5f;
  glow.AddEllipse(s.width * 0.5f - gw / 2, s.height * 0.42f - gh / 2, gw, gh);
  Gdiplus::PathGradientBrush glow_brush(&glow);
  glow_brush.SetCenterColor(Gdiplus::Color(46, 240, 200, 140));
  Gdiplus::Color edge(0, 240, 200, 140);
  int count = 1;
  glow_brush.SetSurroundColors(&edge, &count);
  g.FillPath(&glow_brush, &glow);

  Gdiplus::StringFormat center;
  center.SetAlignment(Gdiplus::StringAlignmentCenter);
  center.SetLineAlignment(Gdiplus::StringAlignmentCenter);
  Gdiplus::FontFamily serif(L"Georgia");
  Gdiplus::Font title(&serif, std::max(18.0f, s.height * 0.085f),
                      Gdiplus::FontStyleRegular, Gdiplus::UnitPixel);
  Gdiplus::SolidBrush ink(Gdiplus::Color(255, 243, 230, 196));
  g.DrawString(L"Worldloom", -1, &title,
               Gdiplus::RectF(0, s.height * 0.27f, float(s.width),
                              s.height * 0.16f),
               &center, &ink);
}

// El fondo de cada cuadro: la base más la etapa (barato: al cambiar).
void BuildStage(State& s, const std::wstring& stage) {
  s.bg_stage = stage;
  ::BitBlt(s.bg_dc, 0, 0, s.width, s.height, s.base_dc, 0, 0, SRCCOPY);
  Gdiplus::Graphics g(s.bg_dc);
  g.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);
  static Gdiplus::FontFamily* sans = new Gdiplus::FontFamily(L"Segoe UI");
  Gdiplus::Font font(sans, std::max(11.0f, s.height * 0.026f),
                     Gdiplus::FontStyleRegular, Gdiplus::UnitPixel);
  Gdiplus::StringFormat top;
  top.SetAlignment(Gdiplus::StringAlignmentCenter);
  top.SetLineAlignment(Gdiplus::StringAlignmentNear);
  Gdiplus::SolidBrush text(Gdiplus::Color(255, 175, 194, 214));
  g.DrawString(stage.c_str(), -1, &font,
               Gdiplus::RectF(0, s.height * 0.72f, float(s.width),
                              s.height * 0.2f),
               &top, &text);
}

// Un cuadro: los hilos del telar ondulando, la lanzadera que los cruza y
// la etapa de la carga.
void Paint(State& s, HWND hwnd, double t) {
  std::wstring stage;
  {
    std::lock_guard<std::mutex> lock(g_stage_mutex);
    stage = g_stage;
  }
  if (!s.mem_dc) BuildBase(s, hwnd);
  if (stage != s.bg_stage) BuildStage(s, stage);
  ::BitBlt(s.mem_dc, 0, 0, s.width, s.height, s.bg_dc, 0, 0, SRCCOPY);
  Gdiplus::Graphics g(s.mem_dc);
  g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);

  // El telar a todo el ancho (`mundos.md` §8): la misma fórmula que
  // `lib/app/loom_animation.dart` (la carga de Flutter del cambio de
  // mundo); si se cambia allá, se cambia aquí.
  const float w = float(s.width), h = float(s.height);
  const float cy = h * 0.56f, gap = h * 0.022f, amp = h * 0.03f;
  const int threads = 7;
  const double waves = 2.1, edge_floor = 0.35, shuttle_margin = 0.03;
  auto edge_of = [&](double u) {
    return edge_floor + (1 - edge_floor) * std::pow(std::sin(kPi * u), 0.7);
  };
  auto thread_y = [&](int i, double u) {
    const double phase = i * 0.9 + t * (0.9 + 0.12 * i);
    return cy + (i - (threads - 1) / 2.0) * gap +
           amp * edge_of(u) * std::sin(u * 2 * kPi * waves + phase);
  };
  std::vector<Gdiplus::PointF> pts;
  const int steps = std::max(24, s.width / 10);
  pts.resize(steps + 1);
  for (int i = 0; i < threads; i++) {
    for (int k = 0; k <= steps; k++) {
      const double u = double(k) / steps;
      pts[k] = Gdiplus::PointF(float(w * u), float(thread_y(i, u)));
    }
    const BYTE a = BYTE(90 + 20 * (i % 3));
    Gdiplus::Pen pen(Gdiplus::Color(a, 238, 205, 140), std::max(1.5f, h * 0.0028f));
    g.DrawLines(&pen, pts.data(), int(pts.size()));
  }
  // La lanzadera: va y viene sobre el hilo del medio, casi de borde a borde.
  const double u = 0.5 + (0.5 - shuttle_margin) * std::sin(t * 1.3);
  const double sy = thread_y(threads / 2, u);
  const float sx = float(w * u);
  const float r = std::max(3.0f, h * 0.009f);
  Gdiplus::SolidBrush halo(Gdiplus::Color(60, 255, 236, 190));
  g.FillEllipse(&halo, sx - r * 2.5f, float(sy) - r * 2.5f, r * 5, r * 5);
  Gdiplus::SolidBrush shuttle(Gdiplus::Color(255, 255, 240, 205));
  g.FillEllipse(&shuttle, sx - r, float(sy) - r, r * 2, r * 2);

  HDC dc = ::GetDC(hwnd);
  ::BitBlt(dc, 0, 0, s.width, s.height, s.mem_dc, 0, 0, SRCCOPY);
  ::ReleaseDC(hwnd, dc);
}

void WriteLog(const State& s) {
  if (g_log_path.empty() || s.frames.empty()) return;
  FILE* f = nullptr;
  if (_wfopen_s(&f, g_log_path.c_str(), L"w") != 0 || !f) return;
  double total = 0, worst = 0;
  int over = 0;
  for (double ms : s.frames) {
    total += ms;
    worst = std::max(worst, ms);
    if (ms > 33.3) over++;
  }
  std::fprintf(f,
               "{\"cuadros\": %zu, \"segundos\": %.2f, \"fps_media\": %.1f, "
               "\"peor_ms\": %.1f, \"de_mas_de_33ms\": %d, "
               "\"pintar_peor_ms\": %.2f, \"cuadro_listo\": %d, \"ms\": [",
               s.frames.size(), total / 1000, s.frames.size() / (total / 1000),
               worst, over, s.paint_worst, s.finish_frame);
  for (size_t i = 0; i < s.frames.size(); i++) {
    std::fprintf(f, "%s%.2f", i ? "," : "", s.frames[i]);
  }
  std::fprintf(f, "]}\n");
  std::fclose(f);
}

LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
  State* s = g_state;
  switch (msg) {
    case WM_SIZE:
      if (s && LOWORD(lp) > 0 && HIWORD(lp) > 0) FreeBuffers(*s);
      return 0;
    case WM_ERASEBKGND:
      return 1;
    case WM_PAINT: {
      PAINTSTRUCT ps;
      ::BeginPaint(hwnd, &ps);
      ::EndPaint(hwnd, &ps);
      return 0;
    }
    case WM_CLOSE:
      // Cerrar mientras carga: no hay nada que guardar todavía, y el hilo
      // del juego puede estar trabado compilando.
      ::TerminateProcess(::GetCurrentProcess(), 0);
      return 0;
    case kFinishMessage:
      if (s && s->fade_from < 0) {
        s->fade_from = Now(*s);
        s->finish_frame = int(s->frames.size());
        s->game = reinterpret_cast<HWND>(lp);
      }
      return 0;
  }
  return ::DefWindowProc(hwnd, msg, wp, lp);
}

void Run(RECT rect) {
  Gdiplus::GdiplusStartupInput input;
  ULONG_PTR token = 0;
  Gdiplus::GdiplusStartup(&token, &input, nullptr);

  WNDCLASSEXW wc = {sizeof(wc)};
  wc.lpfnWndProc = WndProc;
  wc.hInstance = ::GetModuleHandle(nullptr);
  wc.hCursor = ::LoadCursor(nullptr, IDC_ARROW);
  wc.hIcon = g_icon;
  wc.hIconSm = g_icon;
  wc.lpszClassName = kClassName;
  ::RegisterClassExW(&wc);

  State state;
  ::QueryPerformanceFrequency(&state.freq);
  ::QueryPerformanceCounter(&state.start);
  g_state = &state;

  HWND hwnd = ::CreateWindowExW(
      WS_EX_LAYERED | WS_EX_APPWINDOW, kClassName, g_title.c_str(),
      WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX, rect.left,
      rect.top, rect.right - rect.left, rect.bottom - rect.top, nullptr,
      nullptr, wc.hInstance, nullptr);
  if (!hwnd) {
    g_active = false;
    Gdiplus::GdiplusShutdown(token);
    return;
  }
  // Que la animación no pierda cuadros mientras el compilador de shaders
  // ocupa los núcleos.
  ::SetThreadPriority(::GetCurrentThread(), THREAD_PRIORITY_HIGHEST);
  BOOL dark = TRUE;
  ::DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, &dark,
                          sizeof(dark));
  ::SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
  Paint(state, hwnd, 0);
  ::ShowWindow(hwnd, SW_SHOWNORMAL);
  ::SetForegroundWindow(hwnd);
  g_hwnd = hwnd;

  double last = Now(state);
  bool first = true;
  bool running = true;
  while (running) {
    MSG m;
    while (::PeekMessageW(&m, nullptr, 0, 0, PM_REMOVE)) {
      if (m.message == WM_QUIT) running = false;
      ::TranslateMessage(&m);
      ::DispatchMessageW(&m);
    }
    if (!running) break;
    const double t = Now(state);
    if (state.fade_from >= 0) {
      const double k = (t - state.fade_from) / kFadeSeconds;
      if (k >= 1) {
        if (state.game) ::SetForegroundWindow(state.game);
        break;
      }
      ::SetLayeredWindowAttributes(hwnd, 0, BYTE(255 * (1 - k)), LWA_ALPHA);
    }
    if (!::IsIconic(hwnd)) {
      Paint(state, hwnd, t);
      state.paint_worst = std::max(state.paint_worst, (Now(state) - t) * 1000);
    }
    // Al ritmo del monitor (DwmFlush espera la próxima composición).
    if (FAILED(::DwmFlush())) ::Sleep(15);
    const double now = Now(state);
    // El primer intervalo es la ventana abriéndose (la animación de
    // Windows al mostrarla), no un cuadro de la animación: no cuenta.
    if (!first) state.frames.push_back((now - last) * 1000);
    first = false;
    last = now;
  }
  g_hwnd = nullptr;
  g_active = false;
  WriteLog(state);
  ::DestroyWindow(hwnd);
  FreeBuffers(state);
  g_state = nullptr;
  Gdiplus::GdiplusShutdown(token);
}

}  // namespace

void LoadingWindow::Start(const RECT& rect, const std::wstring& title,
                          HICON icon, const std::wstring& log_path) {
  if (g_active.exchange(true)) return;
  g_title = title;
  g_icon = icon;
  g_log_path = log_path;
  std::thread([rect]() { Run(rect); }).detach();
}

void LoadingWindow::SetStage(const std::wstring& text) {
  std::lock_guard<std::mutex> lock(g_stage_mutex);
  g_stage = text;
}

bool LoadingWindow::Finish(HWND game) {
  if (!g_active) return false;
  // Espera (poco) a que la ventana de carga exista: si Dart avisa muy
  // rápido, todavía se está creando.
  for (int i = 0; i < 200 && g_active && !g_hwnd.load(); i++) ::Sleep(5);
  HWND loading = g_hwnd.load();
  if (!loading) {
    ::ShowWindow(game, SW_SHOWNORMAL);
    return false;
  }
  // El juego aparece donde quedó la ventana de carga (si la movieron), justo
  // debajo de ella, sin robarle el foco mientras se funde.
  WINDOWPLACEMENT place = {sizeof(place)};
  ::GetWindowPlacement(loading, &place);
  RECT r = place.rcNormalPosition;
  ::SetWindowPos(game, loading, r.left, r.top, r.right - r.left,
                 r.bottom - r.top, SWP_NOACTIVATE | SWP_SHOWWINDOW);
  ::PostMessageW(loading, kFinishMessage, 0, reinterpret_cast<LPARAM>(game));
  return true;
}

bool LoadingWindow::Active() { return g_active; }
