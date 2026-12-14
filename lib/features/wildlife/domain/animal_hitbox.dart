import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'animal_rig.dart';
import 'game_animals.dart';

/// El volumen de un animal para las flechas (`combate.md` §5.0, dueño
/// 2026-12-13: «las flechas no les pegan a ciertos animales»). Sale de las
/// piezas del rig (`AnimalRig.parts`), así cubre lo que se ve: el torso
/// en esferas a lo largo y la cabeza. Antes era una esfera de medio largo
/// a 0,3 largos del suelo: al ciervo y al uro no les tocaba la grupa ni
/// el pecho, y los animales de caza ni siquiera eran blanco.
abstract final class AnimalHitbox {
  /// Piezas más chicas que esto (× largo) no cuentan: orejas, cuernos.
  static const minPart = 0.05;

  /// Las esferas en el marco del animal, × largo: (x, y, z, radio).
  static final Map<AnimalKind, List<(double, double, double, double)>>
      _local = {};

  static List<(double, double, double, double)> local(AnimalKind k) =>
      _local[k] ??= _build(k);

  static List<(double, double, double, double)> _build(AnimalKind k) {
    final out = <(double, double, double, double)>[];
    for (final p in AnimalRig.parts[k]!) {
      if (p.role != PartRole.body && p.role != PartRole.head) continue;
      final big = math.max(p.rx, math.max(p.ry, p.rz));
      if (big < minPart) continue;
      final x = p.px + p.ox, y = p.py + p.oy, z = p.pz + p.oz;
      // Lo largo (de adelante atrás o de arriba abajo, como un cuello), en
      // esferas del grueso de lo corto.
      final alongY = p.ry > p.rz;
      final long = alongY ? p.ry : p.rz;
      final thick = alongY ? math.max(p.rx, p.rz) : math.max(p.rx, p.ry);
      if (long <= thick * 1.2) {
        out.add((x, y, z, big));
        continue;
      }
      // Separadas ≤ 0,6 del grueso: entre dos, el borde baja < 5 %.
      final span = long - thick;
      final n = ((2 * span) / (0.6 * thick)).ceil().clamp(1, 7) + 1;
      for (var i = 0; i < n; i++) {
        final t = -1 + 2 * i / (n - 1);
        out.add(alongY
            ? (x, y + span * t, z, thick)
            : (x, y, z + span * t, thick));
      }
    }
    return out;
  }

  /// Las esferas en el mundo de un animal [def] de largo [len] (u), con
  /// los pies en [feet] y mirando a [heading] (el cangrejo camina de lado,
  /// como se dibuja).
  static List<(Vector3, double)> spheres(
      AnimalDef def, double len, Vector3 feet, Vector3 heading) {
    final up = feet.normalized();
    var fwd = heading - up * heading.dot(up);
    if (fwd.length2 < 1e-10) {
      fwd = up.cross(Vector3(up.y, -up.x, 0.3));
    }
    fwd.normalize();
    if (def.kind == AnimalKind.crab) fwd = up.cross(fwd)..normalize();
    final right = up.cross(fwd)..normalize();
    return [
      for (final (x, y, z, r) in local(def.kind))
        (feet + right * (x * len) + up * (y * len) + fwd * (z * len), r * len),
    ];
  }
}
