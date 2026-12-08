import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/snow_trails.dart';
import '../domain/weather_field.dart';

/// Los uniformes de la nieve de `terrain.fmat` (`clima.md` §10.8): la
/// nieve fresca y los tramos de huellas, relativos al origen del moteado
/// (`pattern_origin`, la cámara redondeada a 64 u: números chicos en el
/// shader). Se arman una vez por cuadro y se copian a cada material que
/// usa `terrain.fmat` solo si cambiaron.
class SnowUniforms {
  final vm.Vector4 snow = vm.Vector4(0, WeatherField.noSnowLine, 12500, 0);
  final vm.Vector4 box = vm.Vector4.zero();
  final List<vm.Vector4> a = List.generate(
    SnowTrails.capacity,
    (_) => vm.Vector4.zero(),
  );
  final List<vm.Vector4> b = List.generate(
    SnowTrails.capacity,
    (_) => vm.Vector4.zero(),
  );

  /// Sube cada vez que algo cambia.
  int version = 0;
  final Expando<int> _applied = Expando();

  /// Arma los uniformes: nieve [cover] sobre la cota [line] (u sobre el mar
  /// de radio [sea]), [falling] nieve que cae, y los tramos de [trails]
  /// con su frescura al tiempo [time], relativos a [origin].
  void pack({
    required double cover,
    required double line,
    required double sea,
    required double falling,
    required SnowTrails trails,
    required double time,
    required vm.Vector3 origin,
  }) {
    var changed =
        (snow.x - cover).abs() > 0.002 ||
        (snow.y - line).abs() > 0.5 ||
        snow.z != sea ||
        (snow.w - falling).abs() > 0.01;
    if (changed) snow.setValues(cover, line, sea, falling);
    // Sin nieve no hace falta mandar huellas (el shader no las mira).
    final list = cover > 0.001 || trails.trails.isNotEmpty
        ? trails.trails
        : const <SnowTrail>[];
    var lo = vm.Vector3.all(double.infinity);
    var hi = vm.Vector3.all(-double.infinity);
    for (var i = 0; i < SnowTrails.capacity; i++) {
      final na = a[i], nb = b[i];
      if (i < list.length) {
        final t = list[i];
        final fresh = SnowTrails.freshness(t, time, snowing: falling);
        final ax = t.a.x - origin.x, ay = t.a.y - origin.y;
        final az = t.a.z - origin.z;
        final bx = t.b.x - origin.x, by = t.b.y - origin.y;
        final bz = t.b.z - origin.z;
        if (na.x != ax ||
            na.y != ay ||
            na.z != az ||
            na.w != t.width ||
            nb.x != bx ||
            nb.y != by ||
            nb.z != bz ||
            (nb.w - fresh).abs() > 0.004) {
          na.setValues(ax, ay, az, t.width);
          nb.setValues(bx, by, bz, fresh);
          changed = true;
        }
        lo = vm.Vector3(
          _min(lo.x, ax, bx),
          _min(lo.y, ay, by),
          _min(lo.z, az, bz),
        );
        hi = vm.Vector3(
          _max(hi.x, ax, bx),
          _max(hi.y, ay, by),
          _max(hi.z, az, bz),
        );
      } else if (nb.w != 0) {
        nb.w = 0;
        changed = true;
      }
    }
    if (list.isEmpty) {
      if (box.w != 0) {
        box.setZero();
        changed = true;
      }
    } else {
      final c = (lo + hi) * 0.5;
      final r = (hi - lo).length * 0.5 + 0.3;
      if ((box.x - c.x).abs() > 1e-4 ||
          (box.y - c.y).abs() > 1e-4 ||
          (box.z - c.z).abs() > 1e-4 ||
          (box.w - r).abs() > 1e-4) {
        box.setValues(c.x, c.y, c.z, r);
        changed = true;
      }
    }
    if (changed) version++;
  }

  /// Copia los uniformes a [m] (un material de `terrain.fmat`) si cambiaron
  /// desde la última vez.
  void applyTo(PreprocessedMaterial m) {
    if (_applied[m] == version) return;
    _applied[m] = version;
    // Solo `terrain.fmat` tiene la nieve: la granja y la obra usan
    // `scenery.fmat`, y escribirle un parámetro que no tiene lanza en
    // cada cuadro y congela el mundo (prueba del 2026-12-08).
    if (!m.parameters.hasParameter('weather_snow')) return;
    final p = m.parameters
      ..setVec4('weather_snow', snow)
      ..setVec4('trail_box', box);
    for (var i = 0; i < SnowTrails.capacity; i++) {
      p
        ..setVec4('trail_a$i', a[i])
        ..setVec4('trail_b$i', b[i]);
    }
  }

  static double _min(double x, double y, double z) =>
      x < y ? (x < z ? x : z) : (y < z ? y : z);
  static double _max(double x, double y, double z) =>
      x > y ? (x > z ? x : z) : (y > z ? y : z);
}
