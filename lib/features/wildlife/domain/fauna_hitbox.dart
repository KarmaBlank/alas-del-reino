import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/body/creature_body.dart';

/// La caja de golpe de un animal con cuerpo de esqueleto
/// (`fauna_por_planeta.md` §6, F3a): sale del torso y las patas reales,
/// tal como se dibujan (el cuello levantado, la pata en el aire, echado o
/// muerto), no del dibujo simple (`AnimalHitbox`). Dueño, 2026-12-13:
/// «las flechas no les pegan a ciertos animales».
abstract final class FaunaHitbox {
  /// Margen sobre el volumen dibujado: la flecha que roza, pega.
  static const slack = 1.15;

  /// Radio mínimo de una pata (× largo de pata): las cañas finas también
  /// son blanco.
  static const minLeg = 0.12;

  /// Las esferas (centro, radio) en el mundo. [frames]: los marcos de las
  /// articulaciones del cuadro dibujado (12 por articulación, el origen
  /// primero); null: los del último paso de [body].
  static List<(Vector3, double)> of(CreatureBody body, [List<double>? frames]) {
    final f = frames ?? body.frames;
    Vector3 at(int j) => Vector3(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
    final out = <(Vector3, double)>[];
    final joints = body.joints;
    final radii = body.spine.radii;
    // Torso y cuello: una esfera por eslabón y otra entre cada par.
    var prev = -1, i = -1;
    for (var j = 0; j < joints.length; j++) {
      if (joints[j].kind != JointKind.spine) continue;
      i++;
      final r = i == 0 ? body.headRadius : radii[math.min(i, radii.length - 1)];
      final p = at(j);
      if (prev >= 0) {
        final q = at(prev);
        final rq = out.last.$2 / slack;
        out.add(((p + q) * 0.5, (r + rq) * 0.5 * slack));
      }
      out.add((p, r * slack));
      prev = j;
    }
    // Patas: cada hueso, de su articulación a la siguiente (o al pie).
    final legR = math.max(
      body.genome.legRadius * 1.3,
      body.genome.legLength * minLeg * 0.5,
    );
    for (var l = 0; l < body.feet.length; l++) {
      final bones = [
        for (var j = 0; j < joints.length; j++)
          if (joints[j].chain == l &&
              (joints[j].kind == JointKind.thigh ||
                  joints[j].kind == JointKind.shin ||
                  joints[j].kind == JointKind.cannon))
            j,
      ];
      for (var k = 0; k < bones.length; k++) {
        final a = at(bones[k]);
        final b = k + 1 < bones.length
            ? at(bones[k + 1])
            : body.feet[l].planted.clone();
        for (final t in const [0.25, 0.75]) {
          out.add((a + (b - a) * t, legR * slack));
        }
      }
    }
    return out;
  }

  /// Distancia de [p] a la superficie más cercana (negativa: adentro).
  static double distance(List<(Vector3, double)> spheres, Vector3 p) {
    var best = double.infinity;
    for (final (c, r) in spheres) {
      best = math.min(best, c.distanceTo(p) - r);
    }
    return best;
  }
}
