import 'dart:ffi';
import 'dart:io';

/// Captura del mouse para mirar con la cámara (`camera.md` §2), solo en
/// Windows: cada cuadro lee cuánto se movió el cursor desde el centro de la
/// ventana y lo devuelve ahí (Flutter no trae "pointer lock" en escritorio).
///
/// Solo actúa si la ventana del juego es la que está al frente: si cambias
/// de programa, el cursor queda libre.
class MouseCapture {
  MouseCapture() : _api = Platform.isWindows ? _User32.tryLoad() : null;

  final _User32? _api;

  /// Si el jugador pidió capturar (clic) y no soltó (Esc).
  bool captured = false;
  bool _centered = false;

  bool get available => _api != null;

  void capture() {
    if (_api == null) return;
    captured = true;
    _centered = false;
  }

  void release() {
    captured = false;
    _api?.unclip();
  }

  /// Botones del mouse mientras está capturado. Flutter no recibe los
  /// clics con el cursor encerrado y devuelto al centro cada cuadro (se
  /// comprobó en la parcela), así que se leen directo de Windows. Solo
  /// cuentan con la ventana del juego al frente.
  ({bool left, bool right}) buttons() {
    final api = _api;
    if (api == null || !captured || api.ownWindowCenter() == null) {
      return (left: false, right: false);
    }
    return (left: api.down(0x01), right: api.down(0x02));
  }

  /// Alguno de los dos botones del costado (el gancho).
  bool get sideButton {
    final api = _api;
    if (api == null || !captured || api.ownWindowCenter() == null) {
      return false;
    }
    return api.down(0x05) || api.down(0x06);
  }

  /// Movimiento desde el último cuadro, en píxeles (x a la derecha, y hacia
  /// abajo). (0, 0) si no está capturado o la ventana no está al frente.
  (double, double) take() {
    final api = _api;
    if (api == null || !captured) return (0, 0);
    final center = api.ownWindowCenter();
    if (center == null) {
      // Otra ventana al frente: soltar.
      release();
      return (0, 0);
    }
    final (cx, cy) = center;
    final (x, y) = api.cursor();
    api.setCursor(cx, cy);
    if (!_centered) {
      _centered = true;
      return (0, 0);
    }
    return ((x - cx).toDouble(), (y - cy).toDouble());
  }
}

/// Las pocas funciones de user32/kernel32 que hacen falta.
class _User32 {
  _User32._(DynamicLibrary user, DynamicLibrary kernel)
    : _getCursorPos = user.lookupFunction<
          Int32 Function(Pointer<Int32>), int Function(Pointer<Int32>)>(
        'GetCursorPos',
      ),
      _setCursorPos = user
          .lookupFunction<Int32 Function(Int32, Int32), int Function(int, int)>(
            'SetCursorPos',
          ),
      _foreground = user.lookupFunction<IntPtr Function(), int Function()>(
        'GetForegroundWindow',
      ),
      _clientRect = user.lookupFunction<
          Int32 Function(IntPtr, Pointer<Int32>),
          int Function(int, Pointer<Int32>)>('GetClientRect'),
      _clientToScreen = user.lookupFunction<
          Int32 Function(IntPtr, Pointer<Int32>),
          int Function(int, Pointer<Int32>)>('ClientToScreen'),
      _clipCursor = user.lookupFunction<
          Int32 Function(Pointer<Int32>), int Function(Pointer<Int32>)>(
        'ClipCursor',
      ),
      _windowPid = user.lookupFunction<
          Uint32 Function(IntPtr, Pointer<Uint32>),
          int Function(int, Pointer<Uint32>)>('GetWindowThreadProcessId'),
      _currentPid = kernel.lookupFunction<Uint32 Function(), int Function()>(
        'GetCurrentProcessId',
      ),
      _keyState = user.lookupFunction<Int16 Function(Int32), int Function(int)>(
        'GetAsyncKeyState',
      ) {
    final alloc = kernel.lookupFunction<
        Pointer<Int32> Function(Uint32, IntPtr),
        Pointer<Int32> Function(int, int)>('GlobalAlloc');
    // Un búfer fijo para siempre (16 enteros): POINT, RECT y un pid.
    _buf = alloc(0 /* GMEM_FIXED */, 64);
  }

  static _User32? tryLoad() {
    try {
      return _User32._(
        DynamicLibrary.open('user32.dll'),
        DynamicLibrary.open('kernel32.dll'),
      );
    } catch (_) {
      return null;
    }
  }

  final int Function(Pointer<Int32>) _getCursorPos;
  final int Function(int, int) _setCursorPos;
  final int Function() _foreground;
  final int Function(int, Pointer<Int32>) _clientRect;
  final int Function(int, Pointer<Int32>) _clientToScreen;
  final int Function(Pointer<Int32>) _clipCursor;
  final int Function(int, Pointer<Uint32>) _windowPid;
  final int Function() _currentPid;
  final int Function(int) _keyState;
  late final Pointer<Int32> _buf;

  /// Si el botón está apretado ahora (1 izquierdo, 2 derecho).
  bool down(int vk) => (_keyState(vk) & 0x8000) != 0;

  (int, int) cursor() {
    _getCursorPos(_buf);
    return (_buf[0], _buf[1]);
  }

  void setCursor(int x, int y) => _setCursorPos(x, y);

  /// Centro (en pantalla) de la ventana del juego, o null si la ventana al
  /// frente es de otro programa. También encierra el cursor en ella.
  (int, int)? ownWindowCenter() {
    final hwnd = _foreground();
    if (hwnd == 0) return null;
    final pid = (_buf + 8).cast<Uint32>();
    _windowPid(hwnd, pid);
    if (pid.value != _currentPid()) return null;
    final rect = _buf + 2;
    if (_clientRect(hwnd, rect) == 0) return null;
    final w = rect[2], h = rect[3];
    final corner = _buf + 6;
    corner[0] = 0;
    corner[1] = 0;
    _clientToScreen(hwnd, corner);
    final left = corner[0], top = corner[1];
    // Que no se escape mientras está capturado.
    rect[0] = left;
    rect[1] = top;
    rect[2] = left + w;
    rect[3] = top + h;
    _clipCursor(rect);
    return (left + w ~/ 2, top + h ~/ 2);
  }

  void unclip() => _clipCursor(nullptr);
}
