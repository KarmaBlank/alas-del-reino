import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'race.dart';
import 'race_tracks.dart';
import 'terrain_course.dart';

/// Una salida desde el altar: dónde (en el mundo) y hacia dónde.
typedef AltarStart = ({Vector3 at, Vector3 forward});

/// Las tres carreras que larga el altar de la base
/// (`carreras_tierra_agua.md` §5.1). Función pura de dónde está el altar
/// y del terreno: la misma base da siempre los mismos circuitos.
class AltarRaces {
  const AltarRaces({
    required this.air,
    this.land,
    this.water,
    this.landCourse,
    this.waterCourse,
  });

  /// La aérea sale siempre (como un santuario).
  final AltarStart air;

  /// La de tierra, desde el altar; null si ahí no cabe un circuito.
  final AltarStart? land;

  /// La de agua, desde el agua honda más cercana a ≤
  /// [RaceTracks.waterReach] u; null si no hay o no cabe.
  final AltarStart? water;

  /// Los circuitos ya armados (para mostrar su salida sin volver a armar).
  final RaceCourse? landCourse, waterCourse;

  static const _golden = 2.399963229728653;

  /// El rumbo de salida de un altar en [at]: sale de su lugar (redondeado
  /// a 1 u), así es siempre el mismo y el mejor tiempo sirve.
  static Vector3 forwardAt(Vector3 at) {
    final up = at.normalized();
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    var h = 17;
    for (final v in [at.x, at.y, at.z]) {
      h = (h * 31 + v.round()) & 0x3fffffff;
    }
    final a = (h % 997) * _golden;
    return e1 * math.cos(a) + e2 * math.sin(a);
  }

  /// Las salidas desde un altar en [at] (posición en el mundo). Arma los
  /// dos circuitos sobre el terreno para saber si caben (~20 ms cada
  /// uno): llamarlo en un isolate.
  static AltarRaces plan(Vector3 at, CourseGround ground) {
    final forward = forwardAt(at);
    final up = at.normalized();
    final land = TerrainCourse.build(
      at: up,
      forward: forward,
      kind: RaceKind.land,
      ground: ground,
    );
    AltarStart? water;
    RaceCourse? waterCourse;
    final w = RaceTracks.nearestWater(up, ground);
    if (w != null) {
      // Corre a lo largo de la costa, como el muelle de una pista.
      final toWater = w - up * w.dot(up);
      final along = toWater.length2 > 1e-14
          ? (up.cross(toWater.normalized())..normalize())
          : forward;
      final course = TerrainCourse.build(
        at: w,
        forward: along,
        kind: RaceKind.water,
        ground: ground,
      );
      if (course != null) {
        waterCourse = course;
        final level = ground.probe(w).water ?? 0;
        water = (at: w * (ground.radius + level), forward: along);
      }
    }
    return AltarRaces(
      air: (at: at.clone(), forward: forward),
      land: land == null ? null : (at: at.clone(), forward: forward),
      water: water,
      landCourse: land,
      waterCourse: waterCourse,
    );
  }

  /// Hacia dónde queda [to] visto desde [from] mirando a [facing], en
  /// palabras («adelante», «a la izquierda»…). En un planeta no hay un
  /// norte que se vea, así que se dice respecto de la cámara.
  static String bearing(Vector3 from, Vector3 to, Vector3 facing) {
    final up = from.normalized();
    var ahead = facing - up * facing.dot(up);
    if (ahead.length2 < 1e-10) return 'cerca';
    ahead.normalize();
    // Como la cámara (`FollowCamera.project`): derecha = arriba × adelante.
    final right = up.cross(ahead)..normalize();
    final d = to.normalized() - up;
    final a = math.atan2(d.dot(right), d.dot(ahead)); // 0 adelante, + derecha
    const names = [
      'adelante',
      'adelante a la derecha',
      'a la derecha',
      'atrás a la derecha',
      'atrás',
      'atrás a la izquierda',
      'a la izquierda',
      'adelante a la izquierda',
    ];
    final i = (a / (math.pi / 4)).round();
    return names[(i % 8 + 8) % 8];
  }
}
