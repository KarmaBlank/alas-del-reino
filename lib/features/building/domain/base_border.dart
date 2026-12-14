import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../stations/domain/tool_tiers.dart';
import 'base_grid.dart';
import 'build_materials.dart';
import 'build_state.dart';

/// El borde de una base (`construccion.md` §4.1): dónde está, cuándo se
/// ve y cuándo se avisa al cruzarlo. Dart puro.
///
/// El borde es el de [BuildState.baseAt]: la esfera de radio
/// [BuildState.radiusOf] alrededor del centro. Sobre el suelo, el punto
/// del borde en cada rumbo es donde el suelo corta esa esfera (en una loma
/// queda más cerca del centro en planta que en un llano).
abstract final class BaseBorder {
  /// Un poste cada tanto (u) del perímetro, y al menos [minPosts].
  static const postSpacing = 6.0;
  static const minPosts = 8;

  /// Los postes se ven a menos de esto del borde (u).
  static const postsRange = 150.0;

  /// El anillo del suelo: un punto cada tanto (u) y su ancho.
  static const ringStep = 0.5, ringWidth = 0.12;

  /// Al cruzar: hay que pasar el borde por esto (u) para que cuente (sin
  /// avisos de ida y vuelta parado en la línea).
  static const hysteresis = 0.6;

  /// Postes para un borde de radio [radius].
  static int postCount(double radius) =>
      math.max(minPosts, (2 * math.pi * radius / postSpacing).round());

  /// El anillo del suelo se ve con la herramienta de obra en la mano: el
  /// martillo (también con un plano elegido) o la azada.
  static bool showsRing(String? inHand) =>
      inHand == BuildMaterials.martillo ||
      ToolTiers.isKind(inHand, ToolKind.hoe);

  /// El punto del borde en el rumbo [angle] (radianes desde el este de la
  /// base, hacia el norte), sobre el suelo: [ground] da el radio del suelo
  /// en una dirección (unitaria). null si en ese rumbo el suelo no corta
  /// la esfera (un acantilado más alto que el radio).
  static Vector3? edgePoint(BaseFrame f, double radius, double angle,
      double Function(Vector3 dir) ground) {
    final c = math.cos(angle), s = math.sin(angle);
    final dir = f.east * c + f.north * s;
    // En planta r; la altura del suelo ahí respecto del plano de la base
    // es h: |p − centro|² = r² + h² = R². Tres pasos alcanzan (h cambia
    // poco con r).
    var r = radius;
    Vector3 p = f.center;
    for (var k = 0; k < 4; k++) {
      final flat = f.center + dir * r;
      final up = flat.normalized();
      p = up * ground(up);
      final h = (p - f.center).dot(f.up);
      final r2 = radius * radius - h * h;
      if (r2 <= 0) return null;
      r = math.sqrt(r2);
    }
    return p;
  }
}

/// Quién cruza el borde de una base (`construccion.md` §4.1): da el aviso
/// «Entras a tu base: nombre» o «Sales de tu base» una vez por cruce, con
/// [BaseBorder.hysteresis] de margen. El primer paso (al cargar o
/// reaparecer) no avisa.
class BaseCrossing {
  int? _inside;
  bool _primed = false;

  /// La base en la que está (con el margen), o null.
  int? get inside => _inside;

  /// Mira dónde está [p] y devuelve el aviso si cruzó, o null.
  String? step(BuildState s, Vector3 p) {
    final cur = _inside == null ? null : s.bases[_inside];
    if (cur != null &&
        cur.center.distanceTo(p) <= s.radiusOf(cur.id) + BaseBorder.hysteresis) {
      _primed = true;
      return null;
    }
    final now = s.baseAt(p, extra: -BaseBorder.hysteresis);
    final was = cur;
    _inside = now?.id;
    final first = !_primed;
    _primed = true;
    if (first) return null;
    if (now != null && now.id != was?.id) return enter(now.name);
    if (now == null && was != null) return leave;
    return null;
  }

  /// Olvida dónde estaba (cambio de planeta o de partida).
  void reset() {
    _inside = null;
    _primed = false;
  }

  static String enter(String name) => 'Entras a tu base: $name';
  static const leave = 'Sales de tu base';
}
