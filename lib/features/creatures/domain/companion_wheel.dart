import 'dart:math' as math;

/// Qué hay en un hueco de la rueda de compañeras (`criaturas.md` §7.4).
enum WheelSlotKind {
  /// El ave: guarda la compañera (y baja de la montura) y la llama.
  bird,

  /// Una compañera del grupo.
  companion,
}

/// Un hueco de la rueda: nombre, color del icono y si puede salir aquí.
class WheelSlot {
  const WheelSlot({
    required this.kind,
    required this.name,
    required this.color,
    this.index = -1,
    this.available = true,
    this.out = false,
    this.rideable = false,
  });

  final WheelSlotKind kind;

  /// En [WheelSlotKind.companion]: su índice en el grupo.
  final int index;
  final String name;

  /// Color del icono (0xRRGGBB): el lomo de la especie o del ave.
  final int color;

  /// False: no puede estar aquí (una acuática en tierra seca); en gris.
  final bool available;

  /// Es la que está afuera ahora (o el ave, si no hay ninguna).
  final bool out;

  /// Se puede montar (se muestra una silla en el icono).
  final bool rideable;

  @override
  bool operator ==(Object other) =>
      other is WheelSlot &&
      other.kind == kind &&
      other.index == index &&
      other.name == name &&
      other.color == color &&
      other.available == available &&
      other.out == out &&
      other.rideable == rideable;

  @override
  int get hashCode =>
      Object.hash(kind, index, name, color, available, out, rideable);
}

/// Lo que dibuja la rueda abierta.
class WheelView {
  const WheelView(this.slots, this.selected);
  final List<WheelSlot> slots;

  /// Hueco apuntado (null: el centro, no cambia nada).
  final int? selected;

  @override
  bool operator ==(Object other) =>
      other is WheelView &&
      other.selected == selected &&
      other.slots.length == slots.length &&
      Iterable<int>.generate(slots.length)
          .every((i) => other.slots[i] == slots[i]);

  @override
  int get hashCode => Object.hash(selected, Object.hashAll(slots));
}

/// Qué pasó al soltar V.
sealed class WheelRelease {
  const WheelRelease();
}

/// Un toque corto: lo de siempre (saca o guarda; montado, cambia).
class WheelTap extends WheelRelease {
  const WheelTap();
}

/// Se soltó sobre un hueco.
class WheelPick extends WheelRelease {
  const WheelPick(this.slot);
  final WheelSlot slot;
}

/// Se soltó en el centro o sobre una que no puede salir: nada.
class WheelCancel extends WheelRelease {
  const WheelCancel();
}

/// La rueda de compañeras (`criaturas.md` §7.4): mantener V la abre, el
/// ratón (o un número) apunta y al soltar sale esa. Un toque corto de V
/// sigue siendo sacar o guardar. Dart puro: tiempos, apuntado y huecos.
class CompanionWheel {
  /// Mantener V más que esto abre la rueda (s).
  static const holdTime = 0.22;

  /// El ratón debe alejarse esto del centro para apuntar (px acumulados).
  static const deadZone = 36.0;

  /// Tope del apuntado (px): volver atrás no cuesta un viaje largo.
  static const aimRadius = 120.0;

  double _held = -1;
  double _ax = 0, _ay = 0;
  List<WheelSlot> _slots = const [];
  int? _selected;
  bool _open = false;

  bool get open => _open;
  bool get held => _held >= 0;
  int? get selected => _selected;
  List<WheelSlot> get slots => _slots;

  /// V bajó.
  void press() {
    if (_held < 0) _held = 0;
  }

  /// Avanza el tiempo con V mantenida. [slots] los pide solo al abrir.
  /// Devuelve true si la rueda se acaba de abrir.
  bool step(double dt, List<WheelSlot> Function() slots) {
    if (_held < 0) return false;
    _held += dt;
    if (_open || _held < holdTime) return false;
    _open = true;
    _slots = slots();
    _ax = 0;
    _ay = 0;
    _selected = null;
    return true;
  }

  /// Movimiento del ratón con la rueda abierta (px). Devuelve si lo usó
  /// (entonces la cámara no gira).
  bool aim(double dx, double dy) {
    if (!_open) return false;
    _ax += dx;
    _ay += dy;
    final len = math.sqrt(_ax * _ax + _ay * _ay);
    if (len > aimRadius) {
      _ax *= aimRadius / len;
      _ay *= aimRadius / len;
    }
    _selected = slotAt(_ax, _ay, _slots.length);
    return true;
  }

  /// Un número (1 = el primero) con la rueda abierta.
  bool pickNumber(int n) {
    if (!_open || n < 1 || n > _slots.length) return false;
    _selected = n - 1;
    return true;
  }

  /// V se soltó.
  WheelRelease release() {
    // Sin [press] no hubo toque: una subida perdida o atrasada (con V
    // usada por la obra) no saca ni guarda a nadie.
    if (_held < 0 && !_open) return const WheelCancel();
    final wasOpen = _open;
    final sel = _selected;
    _held = -1;
    _open = false;
    _selected = null;
    if (!wasOpen) return const WheelTap();
    if (sel == null || sel >= _slots.length) return const WheelCancel();
    final s = _slots[sel];
    if (!s.available) return const WheelCancel();
    return WheelPick(s);
  }

  /// Cierra sin elegir (otra ventana, el inventario).
  void cancel() {
    _held = -1;
    _open = false;
    _selected = null;
  }

  /// Hueco en la dirección (x, y) (pantalla: y hacia abajo) con [n]
  /// huecos repartidos en círculo, el 0 arriba y en el sentido del reloj.
  /// Null dentro de la zona muerta.
  static int? slotAt(double x, double y, int n) {
    if (n <= 0 || x * x + y * y < deadZone * deadZone) return null;
    // Ángulo desde arriba, en el sentido del reloj, en [0, 2π).
    var a = math.atan2(x, -y);
    if (a < 0) a += 2 * math.pi;
    final sector = 2 * math.pi / n;
    return ((a + sector / 2) ~/ sector) % n;
  }

  /// Ángulo (desde arriba, en el sentido del reloj) del hueco [i] de [n].
  static double angleOf(int i, int n) => 2 * math.pi * i / n;

  WheelView get view => WheelView(_slots, _selected);
}
