import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// Un lugar para el tráiler v2 (`trailer.md` §2): la orilla de agua quieta
/// con una montaña alta al fondo, en el eje de la cámara, y árboles en la
/// orilla de enfrente (que se reflejen).
typedef LakeView = ({
  /// Dónde se para el viajero (en el suelo), a [edge] u del agua.
  vm.Vector3 stand,

  /// Hacia dónde mira (unitario, en el plano del suelo).
  vm.Vector3 look,

  /// La cima de la montaña que se ve al fondo (en el mundo).
  vm.Vector3 peak,

  /// Ángulo de la cima sobre los ojos (rad) y a qué distancia está.
  double peakAngle,
  double peakDistance,

  /// Agua delante hasta la orilla de enfrente (u).
  double open,

  /// Cuánto bosque hay en la orilla de enfrente (0..1).
  double trees,

  /// Alto de la cima sobre el mar (u).
  double peakHeight,

  /// Distancia desde donde se buscó (u).
  double distance,
  double score,
});

/// Busca [LakeView] cerca de un punto. No conoce el mundo: pregunta por
/// direcciones unitarias del planeta con [calmWater] (agua quieta que
/// refleja: lagos y ríos al nivel del mar, no el mar abierto ni los lagos
/// de montaña), [elevation] (alto del suelo sobre el mar, u) y [forest].
class LakeViewFinder {
  LakeViewFinder({
    required this.calmWater,
    required this.elevation,
    required this.forest,
    required this.radius,
  });

  final bool Function(vm.Vector3 dir) calmWater;
  final double Function(vm.Vector3 dir) elevation;
  final bool Function(vm.Vector3 dir) forest;
  final double radius;

  /// A qué distancia del agua se para el viajero (u).
  static const edge = 1.6;

  /// Alto de los ojos sobre el suelo (u).
  static const eye = 1.7;

  /// Agua delante: ni charco ni mar (u).
  static const minOpen = 45.0, maxOpen = 420.0;

  /// La montaña: al menos este ángulo sobre los ojos.
  static const minPeak = 4 * math.pi / 180, goodPeak = 12 * math.pi / 180;

  /// Hasta dónde se mira la montaña.
  static const peakReach = 7000.0;

  /// El paso de la grilla de búsqueda y el tamaño de las celdas de agua.
  static const gridStep = 70.0, cell = 260.0;

  vm.Vector3 _walk(vm.Vector3 from, vm.Vector3 t, double u) =>
      (from * radius + t * u).normalized();

  /// El mejor lugar a [reach] u de [from], o null.
  LakeView? find(vm.Vector3 from, {double reach = 5000}) {
    final up = from.normalized();
    final e1 = tangentOf(up), e2 = up.cross(e1)..normalize();
    final seen = <(int, int)>{};
    LakeView? best;
    for (var x = -reach; x <= reach; x += gridStep) {
      for (var y = -reach; y <= reach; y += gridStep) {
        final rho = math.sqrt(x * x + y * y);
        if (rho > reach) continue;
        final key = ((x / cell).floor(), (y / cell).floor());
        if (seen.contains(key)) continue;
        final d = (up * radius + e1 * x + e2 * y).normalized();
        if (!calmWater(d)) continue;
        seen.add(key);
        final v = _bestAround(d, distance: rho, reach: reach);
        if (v != null && (best == null || v.score > best.score)) best = v;
      }
    }
    return best;
  }

  /// Desde un punto del agua: las orillas de alrededor, mirando al agua.
  LakeView? _bestAround(vm.Vector3 water,
      {required double distance, required double reach}) {
    final e1 = tangentOf(water), e2 = water.cross(e1)..normalize();
    LakeView? best;
    for (var i = 0; i < 10; i++) {
      final a = i / 10 * 2 * math.pi;
      final t = e1 * math.cos(a) + e2 * math.sin(a);
      double? shore;
      for (var u = 3.0; u <= 160; u += 3) {
        if (!calmWater(_walk(water, t, u))) {
          shore = u;
          break;
        }
      }
      if (shore == null) continue;
      // Afinar la orilla (1 u).
      var s = shore;
      while (s > 0 && !calmWater(_walk(water, t, s - 1))) {
        s -= 1;
      }
      final stand = _walk(water, t, s + edge);
      final h = elevation(stand);
      if (h < 0 || h > 3) continue;
      final back = _walk(water, t, s + edge + 3);
      if ((elevation(back) - h).abs() > 1.5 || calmWater(back)) continue;
      // Mirando al agua (−t), y un poco a cada lado.
      for (final yaw in const [0.0, -0.35, 0.35, -0.7, 0.7]) {
        final up = stand;
        final into = -t - up * (-t).dot(up);
        into.normalize();
        final side = up.cross(into)..normalize();
        final look = (into * math.cos(yaw) + side * math.sin(yaw))
          ..normalize();
        final v = _score(stand, look, h,
            distance: distance + (s + edge), reach: reach);
        if (v != null && (best == null || v.score > best.score)) best = v;
      }
    }
    return best;
  }

  LakeView? _score(vm.Vector3 stand, vm.Vector3 look, double h,
      {required double distance, required double reach}) {
    // Agua delante hasta la orilla de enfrente.
    double? open;
    for (var u = 4.0; u <= maxOpen + 10; u += 6) {
      if (!calmWater(_walk(stand, look, u))) {
        open = u;
        break;
      }
    }
    if (open == null || open < minOpen) return null;
    // Los primeros metros, agua sí o sí (el reflejo).
    for (final u in const [3.0, 8.0, 14.0, 22.0]) {
      if (!calmWater(_walk(stand, look, u))) return null;
    }
    // La montaña: el mayor ángulo sobre los ojos detrás de la orilla.
    final eyeH = h + eye;
    var peak = -1.0, peakAt = 0.0;
    var peakDir = stand;
    for (var u = open + 20; u <= peakReach; u *= 1.12) {
      final d = _walk(stand, look, u);
      final e = elevation(d);
      // La curvatura del planeta baja lo lejano (u² / 2R).
      final drop = u * u / (2 * radius);
      final ang = math.atan2(e - eyeH - drop, u);
      if (ang > peak) {
        peak = ang;
        peakAt = u;
        peakDir = d;
      }
    }
    if (peak < minPeak) return null;
    // Bosque en la orilla de enfrente.
    final side = stand.cross(look)..normalize();
    var trees = 0, all = 0;
    for (final along in const [8.0, 25.0, 50.0]) {
      for (final across in const [-60.0, -25.0, 0.0, 25.0, 60.0]) {
        final p = (stand * radius + look * (open + along) + side * across)
            .normalized();
        all++;
        if (!calmWater(p) && forest(p)) trees++;
      }
    }
    final treeShare = trees / all;
    final m = (peak / goodPeak).clamp(0.0, 1.4);
    // Ni tan cerca (se ve solo el cerro) ni tan lejos (bruma).
    final far = peakAt < 300
        ? 0.4
        : peakAt > 4500
            ? 0.6
            : 1.0;
    final openScore = open > 80 && open < 320 ? 0.3 : 0.1;
    // Una montaña de verdad (el relieve llega a ~200 u), no un cerrito.
    final peakH = elevation(peakDir);
    final tall = (peakH / 150).clamp(0.0, 1.2);
    final score = m * far + tall * 0.6 + treeShare * 0.6 + openScore -
        distance / reach * 0.35;
    final peakPos = peakDir * (radius + peakH);
    return (
      stand: stand * (radius + h),
      look: look,
      peak: peakPos,
      peakAngle: peak,
      peakDistance: peakAt,
      peakHeight: peakH,
      open: open,
      trees: treeShare,
      distance: distance,
      score: score,
    );
  }

  static vm.Vector3 tangentOf(vm.Vector3 up) {
    final a = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 1, 0);
    return (a - up * a.dot(up))..normalize();
  }
}
