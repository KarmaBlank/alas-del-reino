import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'blade_sweep.dart';
import 'combat_items.dart';
import 'hit_parts.dart';
import 'weapons.dart';

/// La hoja que se ve es la que pega (`golpes_reales.md` §3): el segmento
/// del arma dibujada, sin alargarla, contra las esferas del cuerpo. Dart
/// puro.
abstract final class RealBlade {
  /// Medio grosor de lo que corta (u): la hoja tiene que tocar.
  static const thickness = 0.03;

  /// Posiciones intermedias entre dos pasos fijos.
  static const substeps = 6;

  /// Del puño a la punta de lo que se lleva (u), como se dibuja en la mano:
  /// el largo de la malla (`ResourceMeshes.held`) por la escala de la vista.
  static double length(String id) => switch (id) {
    '' => 0.09,
    CombatItems.espada || CombatItems.espadaEscudo => 0.217,
    CombatItems.mandoble => 0.321,
    CombatItems.lanza => 0.302,
    CombatItems.maza => 0.183,
    CombatItems.baston => 0.358,
    CombatItems.varita => 0.135,
    'cana' => 0.308,
    _ => 0.2,
  };

  /// El primer contacto al ir de la hoja [a0]–[b0] a [a1]–[b1] (mundo) con
  /// alguna de [parts]: la parte más metida en el primer paso que toca.
  static ({BodyPart part, Vector3 at, Vector3 center})? sweep({
    required Vector3 a0,
    required Vector3 b0,
    required Vector3 a1,
    required Vector3 b1,
    required List<PartSphere> parts,
    int steps = substeps,
  }) {
    for (var i = 0; i <= steps; i++) {
      final k = i / steps;
      final a = a0 + (a1 - a0) * k, b = b0 + (b1 - b0) * k;
      ({BodyPart part, Vector3 at, Vector3 center})? best;
      var bestIn = thickness;
      for (final p in parts) {
        final q = BladeSweep.closestOnSegment(a, b, p.center);
        final inside = q.distanceTo(p.center) - p.radius;
        if (inside <= bestIn) {
          bestIn = inside;
          best = (part: p.part, at: q, center: p.center);
        }
      }
      if (best != null) return best;
    }
    return null;
  }
}

/// El paso corto del golpe (`golpes_reales.md` §3.2): lo que falta para que
/// la hoja que se ve llegue al cuerpo, sin pasar del alcance de siempre.
abstract final class SwingStep {
  /// Lo más que se avanza con [w] (u): las armas largas entran de más lejos.
  static double most(WeaponProfile w) => 0.55 * w.reach;

  /// Cada cuánto se prueba (u) y cuánto se mete la hoja en el cuerpo.
  static const grain = 0.08, bite = 0.08;

  /// Lo que hay que andar hacia [dir] para que la hoja, al recorrer
  /// [blade] (puño y punta en el mundo desde donde estás), toque alguna de
  /// [parts]. 0 si ya la toca; null si no llega con [most].
  static double? need({
    required List<(Vector3, Vector3)> blade,
    required Vector3 dir,
    required List<PartSphere> parts,
    required double most,
  }) {
    for (var d = 0.0; d <= most + 1e-9; d += grain) {
      final by = dir * d;
      for (var i = 1; i < blade.length; i++) {
        final got = RealBlade.sweep(
          a0: blade[i - 1].$1 + by,
          b0: blade[i - 1].$2 + by,
          a1: blade[i].$1 + by,
          b1: blade[i].$2 + by,
          parts: parts,
          steps: 2,
        );
        if (got != null) return d == 0 ? 0 : math.min(most, d + bite);
      }
    }
    return null;
  }
}
