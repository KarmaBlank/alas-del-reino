import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'colossus_pathfinder.dart';
import 'terrain_cost_map.dart';

/// Lo que un colosal mira por delante cada tanto para no pisarlo
/// (`colosales.md` §9.2): bases y cosas construidas por los jugadores,
/// minas, santuarios y aldeas. Dirección unitaria del centro y radio (u).
typedef Keepout = ProtectedZone;

/// El rumbo del colosal (§9.2): cada [every] s mira [lookAhead] u de su
/// ruta; si va a pasar a menos de (radio + [halfWidth] + [margin]) de
/// algo que hay que cuidar, arma un **desvío** hacia el lado contrario y
/// vuelve a su ruta después. Determinista (lo mismo con la misma ruta, el
/// mismo recorrido y las mismas zonas) y con estado serializable: cuándo
/// mira de nuevo y cuántos desvíos lleva.
class ColossusSteer {
  ColossusSteer({
    required this.halfWidth,
    this.nextCheck = 0,
    this.detours = 0,
  });

  factory ColossusSteer.fromJson(Map<String, Object?> j, double halfWidth) =>
      ColossusSteer(
        halfWidth: halfWidth,
        nextCheck: (j['mira'] as num?)?.toDouble() ?? 0,
        detours: (j['desvios'] as num?)?.toInt() ?? 0,
      );

  /// Cada cuánto mira (s de juego) y hasta dónde (u de ruta).
  static const every = 6.0, lookAhead = 700.0;

  /// Aire libre entre el pie más afuera y lo cuidado (u).
  static const margin = 40.0;

  /// Cada cuánto se mira la ruta (u).
  static const sampleStep = 20.0;

  /// Medio ancho del colosal (u, hasta el pie más afuera).
  final double halfWidth;

  /// Tiempo de juego de la próxima mirada.
  double nextCheck;
  int detours;

  Map<String, Object?> toJson() => {'mira': nextCheck, 'desvios': detours};

  /// Al tiempo [time], con el colosal a [distance] de [route]: si toca
  /// mirar, mira; devuelve la ruta desviada si hace falta (null: sigue).
  /// [walkable] dice si una dirección se puede pisar (null: todo).
  ColossusRoute? update(
    double time,
    ColossusRoute route,
    double distance,
    List<Keepout> zones, {
    bool Function(Vector3 dir)? walkable,
  }) {
    if (time < nextCheck) return null;
    nextCheck = time + every;
    final out = detour(route, distance, zones, halfWidth, walkable: walkable);
    if (out != null) detours++;
    return out;
  }

  /// La primera zona que la ruta pisa en los próximos [lookAhead] u
  /// desde [distance], con dónde pasa más cerca (s de la ruta), o null.
  static ({Keepout zone, double at})? conflict(
    ColossusRoute route,
    double distance,
    List<Keepout> zones,
    double halfWidth,
  ) {
    final r = route.planetRadius;
    final end = math.min(route.length, distance + lookAhead);
    ({Keepout zone, double at, double gap})? best;
    for (final z in zones) {
      final c = Vector3(z.x, z.y, z.z);
      final need = z.radius + halfWidth + margin;
      // Lejos del tramo entero: ni mirarla.
      final mid = route.at((distance + end) / 2);
      if (_arc(mid, c, r) > need + (end - distance) / 2 + sampleStep) {
        continue;
      }
      for (var s = distance; s <= end; s += sampleStep) {
        final gap = _arc(route.at(s), c, r) - need;
        if (gap >= 0) continue;
        if (best == null || s < best.at) best = (zone: z, at: s, gap: gap);
        break;
      }
    }
    return best == null ? null : (zone: best.zone, at: best.at);
  }

  /// Arma el desvío: sale de donde está, se corre de costado lo justo
  /// (con rampas suaves) mientras pasa junto a la zona y vuelve a la
  /// ruta. Prueba primero el lado contrario a la zona, después el otro, y
  /// más lejos si hace falta; descarta lo que no se puede pisar o choca
  /// con otra zona. null si no hay conflicto o no hay por dónde.
  static ColossusRoute? detour(
    ColossusRoute route,
    double distance,
    List<Keepout> zones,
    double halfWidth, {
    bool Function(Vector3 dir)? walkable,
  }) {
    final hit = conflict(route, distance, zones, halfWidth);
    if (hit == null) return null;
    final r = route.planetRadius;
    final z = hit.zone;
    final c = Vector3(z.x, z.y, z.z);
    final need = z.radius + halfWidth + margin;
    // Dónde pasa más cerca (de a pasos, en la ventana del conflicto).
    var closest = hit.at, closestGap = double.infinity;
    for (
      var s = hit.at;
      s <= math.min(route.length, hit.at + 2 * need);
      s += sampleStep / 2
    ) {
      final g = _arc(route.at(s), c, r);
      if (g < closestGap) {
        closestGap = g;
        closest = s;
      }
    }
    // Lado de la zona respecto de la ruta (+1: a la derecha).
    final p = route.at(closest);
    final t = _tangent(route, closest);
    final right = p.cross(t)..normalize();
    final zoneSide = (c - p).dot(right) >= 0 ? 1.0 : -1.0;
    final ramp = math.max(200.0, need);
    final from = math.max(distance, closest - need - ramp);
    final to = math.min(route.length, closest + need + ramp);
    for (final side in [-zoneSide, zoneSide]) {
      for (final extra in [1.0, 1.4]) {
        // Cuánto correrse: que el punto más cercano quede a [need].
        // El centro queda a [need] (× [extra]) del costado de la ruta.
        final lateral = (c - p).dot(right) * r;
        final push = lateral + side * need * extra;
        final pts = <Vector3>[route.at(distance)];
        var ok = true;
        for (
          var s = math.max(distance + sampleStep, from);
          s <= to;
          s += sampleStep
        ) {
          final k = _bump((s - from) / (to - from), ramp / (to - from));
          final q = route.at(s);
          final dir = _tangent(route, s);
          final side0 = q.cross(dir)..normalize();
          final moved = (q + side0 * (push * k / r))..normalize();
          if (walkable != null && !walkable(moved)) {
            ok = false;
            break;
          }
          for (final o in zones) {
            final oc = Vector3(o.x, o.y, o.z);
            if (_arc(moved, oc, r) < o.radius + halfWidth + margin * 0.5) {
              ok = false;
              break;
            }
          }
          if (!ok) break;
          pts.add(moved);
        }
        if (!ok) continue;
        // Y sigue por la ruta de antes.
        for (var s = to + sampleStep; s < route.length; s += sampleStep * 2) {
          pts.add(route.at(s));
        }
        pts.add(route.at(route.length));
        return ColossusRoute(pts, r);
      }
    }
    return null;
  }

  /// 0 → 1 en la primera [ramp] fracción, 1 en el medio y 1 → 0 al final,
  /// con curva suave.
  static double _bump(double t, double ramp) {
    final a = (t / ramp).clamp(0.0, 1.0), b = ((1 - t) / ramp).clamp(0.0, 1.0);
    final x = math.min(a, b);
    return x * x * (3 - 2 * x);
  }

  static Vector3 _tangent(ColossusRoute route, double s) {
    final p = route.at(s);
    final a =
        route.at(math.min(route.length, s + 20)) -
        route.at(math.max(0, s - 20));
    a.sub(p * a.dot(p));
    if (a.length2 < 1e-14) {
      final any = p.cross(Vector3(0, 1, 0));
      return (any.length2 < 1e-8 ? p.cross(Vector3(1, 0, 0)) : any)
        ..normalize();
    }
    return a..normalize();
  }

  static double _arc(Vector3 a, Vector3 b, double r) =>
      math.acos(a.dot(b).clamp(-1.0, 1.0)) * r;
}
