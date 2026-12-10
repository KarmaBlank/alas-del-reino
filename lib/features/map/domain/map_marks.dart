import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Los íconos de las marcas (`mapa_y_marcas.md` §5.1), cada uno con su
/// color (0xRRGGBB).
enum MarkIcon {
  estrella('Estrella', 0xF2C14E),
  bandera('Bandera', 0xE0533D),
  casa('Casa', 0xA9744F),
  gema('Gema', 0x5CC8E8),
  ojo('Ojo', 0x9B7BE0),
  hoja('Hoja', 0x6DBE5A);

  const MarkIcon(this.label, this.rgb);
  final String label;
  final int rgb;
}

/// Una marca del jugador: dónde (dirección unitaria), qué ícono y si
/// lleva haz de luz en el mundo (§5.2).
class MapMark {
  MapMark({
    required this.id,
    required this.dir,
    required this.icon,
    this.beam = false,
  });

  final int id;
  final Vector3 dir;
  final MarkIcon icon;
  bool beam;

  Map<String, Object?> toJson() => {
    'id': id,
    'x': dir.x,
    'y': dir.y,
    'z': dir.z,
    'i': icon.name,
    if (beam) 'haz': true,
  };

  static MapMark? fromJson(Object? o) {
    if (o is! Map) return null;
    final id = o['id'], x = o['x'], y = o['y'], z = o['z'];
    if (id is! int || x is! num || y is! num || z is! num) return null;
    final d = Vector3(x.toDouble(), y.toDouble(), z.toDouble());
    if (d.length2 < 1e-12) return null;
    final icon =
        MarkIcon.values.where((m) => m.name == o['i']).firstOrNull ??
        MarkIcon.estrella;
    return MapMark(
      id: id,
      dir: d..normalize(),
      icon: icon,
      beam: o['haz'] == true,
    );
  }
}

/// Las marcas del jugador (§5): poner, quitar, alternar el haz, con tope.
class MapMarks {
  /// Cuántas caben.
  static const limit = 60;

  final List<MapMark> _all = [];
  int _next = 1;

  List<MapMark> get all => List.unmodifiable(_all);
  int get length => _all.length;
  bool get full => _all.length >= limit;

  /// Pone una marca en [dir]; null si ya está el tope.
  MapMark? add(Vector3 dir, MarkIcon icon, {bool beam = false}) {
    if (full) return null;
    final m = MapMark(
      id: _next++,
      dir: dir.normalized(),
      icon: icon,
      beam: beam,
    );
    _all.add(m);
    return m;
  }

  bool remove(int id) {
    final n = _all.length;
    _all.removeWhere((m) => m.id == id);
    return _all.length != n;
  }

  /// La marca más cerca de [dir] a menos de [maxAngle] radianes, o null.
  MapMark? nearest(Vector3 dir, double maxAngle) {
    final d = dir.normalized();
    final cosMax = math.cos(maxAngle);
    MapMark? best;
    var bestCos = cosMax;
    for (final m in _all) {
      final c = m.dir.dot(d);
      if (c >= bestCos) {
        bestCos = c;
        best = m;
      }
    }
    return best;
  }

  /// La marca que se ve más cerca de la dirección de la mirada [view]
  /// desde [eye] (posiciones de mundo: la marca está en `dir * radio`),
  /// dentro de [maxAngle] radianes.
  MapMark? aimed(
    Vector3 eye,
    Vector3 view,
    double maxAngle,
    double Function(Vector3 dir) surface,
  ) {
    final v = view.normalized();
    final cosMax = math.cos(maxAngle);
    MapMark? best;
    var bestCos = cosMax;
    for (final m in _all) {
      final p = m.dir * surface(m.dir);
      final to = p - eye;
      if (to.length2 < 1e-6) continue;
      final c = to.normalized().dot(v);
      if (c >= bestCos) {
        bestCos = c;
        best = m;
      }
    }
    return best;
  }

  bool toggleBeam(int id) {
    for (final m in _all) {
      if (m.id == id) {
        m.beam = !m.beam;
        return true;
      }
    }
    return false;
  }

  List<Map<String, Object?>> toJson() => [for (final m in _all) m.toJson()];

  void load(Object? json) {
    _all.clear();
    _next = 1;
    if (json is! List) return;
    for (final o in json) {
      final m = MapMark.fromJson(o);
      if (m == null || _all.length >= limit) continue;
      if (_all.any((x) => x.id == m.id)) continue;
      _all.add(m);
      _next = math.max(_next, m.id + 1);
    }
  }
}
