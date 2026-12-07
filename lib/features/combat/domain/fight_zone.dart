import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Forma de la zona de pelea (`combate.md` §3).
enum ZoneShape {
  /// En tierra: círculo en el suelo con pared de luz.
  ground,

  /// En el aire: esfera.
  air,

  /// En el agua: cilindro desde el fondo hasta 6 u sobre la superficie.
  water,
}

/// Una zona de pelea en el mundo (`combate.md` §3): dentro todo afecta,
/// fuera nada. Dart puro: geometría, fundido y serialización.
class FightZone {
  FightZone({
    required this.id,
    required this.center,
    required this.shape,
    required this.radius,
    this.waterDepth = 0,
  }) : up = center.normalized();

  /// Identificador en la sala (lo da el anfitrión).
  final int id;

  /// Centro (en el suelo, en el aire o en la superficie del agua).
  final Vector3 center;

  /// «Arriba» del lugar (radial en el planeta).
  final Vector3 up;
  final ZoneShape shape;
  final double radius;

  /// En el agua: hondura bajo la superficie (u).
  final double waterDepth;

  /// Alto de la pared sobre el suelo (tierra) y sobre la superficie (agua).
  /// Alto de la pared que se ve (`combate.md` §3: baja y tenue).
  static const wallHeight = 4.0;

  /// Hasta qué altura sobre el suelo cuenta como dentro.
  static const insideHeight = 8.0, waterTop = 6.0, groundDepth = 4.0;

  /// Radio: 12 u + 2 u por combatiente, como mucho 24 u.
  static double radiusFor(int combatants) =>
      math.min(24.0, 12.0 + 2.0 * combatants);

  /// Una zona nueva no se abre a menos de esto del borde de otra.
  static const minGap = 30.0;

  /// Fundido de la pared al abrir y cerrar (s).
  static const fadeTime = 0.6;

  /// 0 cerrada, 1 abierta del todo. Lo mueve [stepFade].
  double fade = 0;

  /// Abriéndose (true) o cerrándose (false).
  bool opening = true;

  /// Avanza el fundido. Devuelve true si ya terminó de cerrarse.
  bool stepFade(double dt) {
    fade = (fade + (opening ? dt : -dt) / fadeTime).clamp(0.0, 1.0);
    return !opening && fade <= 0;
  }

  /// Altura de [p] sobre el centro (a lo largo de [up]).
  double heightOf(Vector3 p) =>
      (p.x - center.x) * up.x +
      (p.y - center.y) * up.y +
      (p.z - center.z) * up.z;

  /// Distancia horizontal (en el plano tangente) de [p] al centro.
  double flatDistance(Vector3 p) {
    final h = heightOf(p);
    final dx = p.x - center.x - up.x * h;
    final dy = p.y - center.y - up.y * h;
    final dz = p.z - center.z - up.z * h;
    return math.sqrt(dx * dx + dy * dy + dz * dz);
  }

  /// Si [p] está dentro de la zona.
  bool contains(Vector3 p) {
    switch (shape) {
      case ZoneShape.ground:
        final h = heightOf(p);
        return flatDistance(p) <= radius &&
            h >= -groundDepth &&
            h <= insideHeight;
      case ZoneShape.air:
        return p.distanceTo(center) <= radius;
      case ZoneShape.water:
        final h = heightOf(p);
        return flatDistance(p) <= radius &&
            h >= -(waterDepth + 1) &&
            h <= waterTop;
    }
  }

  /// Si una zona nueva en [at] con radio [r] chocaría con esta.
  bool tooClose(Vector3 at, double r) =>
      at.distanceTo(center) < radius + r + minGap;

  Map<String, Object?> toJson() => {
    'id': id,
    'c': [center.x, center.y, center.z],
    's': shape.index,
    'r': radius,
    'wd': waterDepth,
  };

  factory FightZone.fromJson(Map<String, Object?> j) {
    final c = (j['c']! as List).cast<num>();
    return FightZone(
      id: (j['id']! as num).toInt(),
      center: Vector3(c[0].toDouble(), c[1].toDouble(), c[2].toDouble()),
      shape: ZoneShape.values[(j['s']! as num).toInt()],
      radius: (j['r']! as num).toDouble(),
      waterDepth: (j['wd'] as num?)?.toDouble() ?? 0,
    );
  }
}

/// Las zonas abiertas en el mundo: nunca se cruzan (§3.6).
class FightZones {
  final List<FightZone> zones = [];
  int _nextId = 1;

  /// Si se puede abrir una zona en [at] de radio [r].
  bool canOpen(Vector3 at, double r) =>
      zones.every((z) => !z.opening || !z.tooClose(at, r));

  /// Abre una zona (solo si cabe); null si chocaría con otra.
  FightZone? open(
    Vector3 at,
    ZoneShape shape,
    double r, {
    double waterDepth = 0,
  }) {
    if (!canOpen(at, r)) return null;
    final z = FightZone(
      id: _nextId++,
      center: at.clone(),
      shape: shape,
      radius: r,
      waterDepth: waterDepth,
    );
    zones.add(z);
    return z;
  }

  /// Agrega una zona que viene del anfitrión.
  void adopt(FightZone z) {
    zones.removeWhere((o) => o.id == z.id);
    zones.add(z);
    _nextId = math.max(_nextId, z.id + 1);
  }

  FightZone? byId(int id) {
    for (final z in zones) {
      if (z.id == id) return z;
    }
    return null;
  }

  /// La zona (abierta) que contiene [p], si hay.
  FightZone? at(Vector3 p) {
    for (final z in zones) {
      if (z.opening && z.contains(p)) return z;
    }
    return null;
  }

  /// Avanza los fundidos y quita las que terminaron de cerrarse.
  void step(double dt) => zones.removeWhere((z) => z.stepFade(dt));
}
