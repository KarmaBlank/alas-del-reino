import 'package:vector_math/vector_math.dart';

import 'blade_sweep.dart';

/// Dónde toca un golpe a una criatura (`combate.md` §18.12).
enum BodyPart {
  head(damage: 1.3, poise: 1.2, label: 'Cabeza'),
  torso(damage: 1, poise: 1, label: ''),
  leg(damage: 0.85, poise: 1.3, label: 'Pata'),
  tail(damage: 0.7, poise: 0.6, label: 'Cola');

  const BodyPart({required this.damage, required this.poise, required this.label});

  /// Multiplicador del daño y del desequilibrio.
  final double damage, poise;

  /// Lo que se lee sobre el número (vacío: el torso no se anuncia).
  final String label;
}

/// Una esfera del cuerpo: qué parte, dónde y de qué radio.
typedef PartSphere = ({BodyPart part, Vector3 center, double radius});

/// El contacto contra las partes del cuerpo (§18.12). Dart puro.
abstract final class HitParts {
  /// El primer contacto del barrido de la hoja con alguna de [parts]: en
  /// el primer subpaso que toca, la parte más metida (menos distancia
  /// menos radio). Null si no toca ninguna.
  static ({BodyPart part, Vector3 at, Vector3 center})? sweep({
    required Vector3 eye,
    required Vector3 hand0,
    required Vector3 tip0,
    required Vector3 hand1,
    required Vector3 tip1,
    required double reach,
    required List<PartSphere> parts,
  }) {
    final h = Vector3.zero(), t = Vector3.zero();
    for (var i = 0; i <= BladeSweep.substeps; i++) {
      final k = i / BladeSweep.substeps;
      _lerpDir(hand0, hand1, k, h);
      _lerpDir(tip0, tip1, k, t);
      final (a, b) = BladeSweep.segment(eye, h, t, reach);
      ({BodyPart part, Vector3 at, Vector3 center})? best;
      var bestIn = double.infinity;
      for (final p in parts) {
        final q = BladeSweep.closestOnSegment(a, b, p.center);
        final inside = q.distanceTo(p.center) - p.radius;
        if (inside <= BladeSweep.thickness && inside < bestIn) {
          bestIn = inside;
          best = (part: p.part, at: q, center: p.center);
        }
      }
      if (best != null) return best;
    }
    return null;
  }

  /// La parte más cercana a [at] (flechas y lo que ya sabe dónde tocó).
  static BodyPart nearest(List<PartSphere> parts, Vector3 at) {
    var best = BodyPart.torso;
    var d = double.infinity;
    for (final p in parts) {
      final x = at.distanceTo(p.center) - p.radius;
      if (x < d) {
        d = x;
        best = p.part;
      }
    }
    return best;
  }

  static void _lerpDir(Vector3 a, Vector3 b, double k, Vector3 out) {
    out.setValues(
      a.x + (b.x - a.x) * k,
      a.y + (b.y - a.y) * k,
      a.z + (b.z - a.z) * k,
    );
    if (out.length2 < 1e-12) out.setFrom(b);
    out.normalize();
  }
}
