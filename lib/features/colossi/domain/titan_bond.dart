import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'colossus_kinds.dart';

/// Qué hace un titán domado (`colosales.md` §11.4). El nombre va al
/// guardado y a la red: no renombrar.
enum TitanOrder {
  /// Quieto (al terminar el paso).
  parado,

  /// Camina a [TitanBond.target] y ahí se para.
  ir,

  /// Sus rutas de siempre por su continente (§7.1).
  pasear;

  static TitanOrder byName(Object? name) {
    for (final o in values) {
      if (o.name == name) return o;
    }
    return TitanOrder.parado;
  }
}

/// Lo que se sabe de un titán (`colosales.md` §11.5): si el viajero ya lo
/// vio, si es de la sala, su orden y, domado, dónde quedó. Dart puro,
/// serializable.
class TitanBond {
  bool seen = false, tamed = false;

  /// Se oyó de él en una aldea (§11.8.1): sale en la brújula aunque no
  /// se haya visto.
  bool rumored = false;
  TitanOrder order = TitanOrder.parado;

  /// Parar sin olvidar la orden (Seguir la retoma).
  bool paused = false;

  /// Adónde va con [TitanOrder.ir] (dirección unitaria).
  Vector3? target;

  /// Dónde quedó (dirección unitaria) y su rumbo, para volver a ponerlo.
  Vector3? at, heading;

  /// Si debe estar quieto ahora.
  bool get holds => tamed && (paused || order == TitanOrder.parado);

  Map<String, Object?> toJson() => {
    'visto': seen,
    'domado': tamed,
    if (rumored) 'rumor': true,
    'orden': order.name,
    if (paused) 'pausa': true,
    if (target != null) 'destino': _j(target!),
    if (at != null) 'donde': _j(at!),
    if (heading != null) 'rumbo': _j(heading!),
  };

  static TitanBond fromJson(Object? m) {
    final b = TitanBond();
    if (m is! Map) return b;
    b
      ..seen = m['visto'] == true
      ..tamed = m['domado'] == true
      ..rumored = m['rumor'] == true
      ..order = TitanOrder.byName(m['orden'])
      ..paused = m['pausa'] == true
      ..target = _v(m['destino'])
      ..at = _v(m['donde'])
      ..heading = _v(m['rumbo']);
    return b;
  }

  static List<double> _j(Vector3 v) => [v.x, v.y, v.z];

  static Vector3? _v(Object? o) {
    if (o is! List || o.length != 3) return null;
    final x = o[0], y = o[1], z = o[2];
    if (x is! num || y is! num || z is! num) return null;
    final v = Vector3(x.toDouble(), y.toDouble(), z.toDouble());
    return v.length2 > 1e-12 ? v : null;
  }
}

/// Los titanes de un mundo (`titanes.json`).
class TitanBook {
  /// Por id de titán (§12.1: `especie@n`; la tortuga de inicio, `tortuga`).
  final Map<String, TitanBond> bonds = {};

  TitanBond operator [](String id) => bonds.putIfAbsent(id, TitanBond.new);

  Map<String, Object?> toJson() => {
    'version': 2,
    for (final e in bonds.entries) e.key: e.value.toJson(),
  };

  static TitanBook fromJson(Object? m) {
    final book = TitanBook();
    if (m is! Map) return book;
    for (final e in m.entries) {
      final k = e.key;
      if (k is String && e.value is Map) {
        book.bonds[k] = TitanBond.fromJson(e.value);
      }
    }
    return book;
  }
}

/// Los ids de los titanes (§12.1): `especie@n` (o el nombre solo).
abstract final class TitanIds {
  /// La especie de [id], o null.
  static ColossusKind? kindOf(Object? id) {
    if (id is! String) return null;
    final at = id.indexOf('@');
    return ColossusKind.byName(at < 0 ? id : id.substring(0, at));
  }
}

/// Cómo terminó un paso de la calma.
enum RiteStep { calming, broken, done }

/// La calma del rito del lomo (§11.2): 8 s a ≤ 4 u de la piedra, sobre el
/// lomo. Dart puro.
class TitanRite {
  TitanRite(this.kind);

  final ColossusKind kind;

  /// Cuánto dura, desde qué distancia de la piedra empieza (la E) y hasta
  /// cuál sigue.
  static const duration = 8.0, startReach = 2.0, keepReach = 4.0;

  double progress = 0;

  /// Un paso: [distance] a la piedra y si va sobre el lomo.
  RiteStep step(double dt, double distance, {required bool onDeck}) {
    if (!onDeck || distance > keepReach) return RiteStep.broken;
    progress = math.min(duration, progress + dt);
    return progress >= duration ? RiteStep.done : RiteStep.calming;
  }

  double get fraction => progress / duration;
}

/// Geometría de las órdenes (§11.4). Dart puro.
abstract final class TitanCourse {
  /// Hasta dónde va «Ir hacia donde miras» (u), y cuánto se aleja del
  /// punto pedido para encontrar dónde pararse.
  static const aimDistance = 2500.0, aimSlack = 600.0;

  /// El punto (dirección unitaria) a [distance] u de [from] (dirección)
  /// hacia [aim] (un vector del mundo; se usa su parte horizontal), en
  /// un planeta de radio [radius]. Null si [aim] es vertical.
  static Vector3? aimTarget(
    Vector3 from,
    Vector3 aim,
    double radius, {
    double distance = aimDistance,
  }) {
    final up = from.normalized();
    final t = aim - up * aim.dot(up);
    if (t.length2 < 1e-8) return null;
    t.normalize();
    final a = distance / radius;
    return (up * math.cos(a) + t * math.sin(a))..normalize();
  }

  /// Distancia por la superficie (u) entre dos direcciones.
  static double arc(Vector3 a, Vector3 b, double radius) =>
      math.acos(a.normalized().dot(b.normalized()).clamp(-1.0, 1.0)) * radius;
}

/// Dónde se construye en la obra del lomo (`colosales.md` §11.3). Dart
/// puro.
abstract final class TitanDeck {
  /// Lejos del centro del pueblo (tortuga) y de la piedra (u).
  static const townClear = 10.0, stoneClear = 3.0;

  /// Las órdenes del panel (§11.4) con textos del reino (§12.3): tierra
  /// camina, mar nada, cielo vuela. [holds]: parado (la 2.ª es «Seguir»).
  static List<({String label, String detail})> orders(
    TitanRealm realm, {
    required bool holds,
  }) => [
    switch (realm) {
      TitanRealm.tierra => (
        label: 'Ir hacia donde miras',
        detail: 'Unos 2,5 km, por donde pueda pisar',
      ),
      TitanRealm.mar => (
        label: 'Nadar hacia donde miras',
        detail: 'Unos 2,5 km, por mar hondo',
      ),
      TitanRealm.cielo => (
        label: 'Volar hacia donde miras',
        detail: 'Unos 2,5 km, en línea, sobre las nubes',
      ),
    },
    holds
        ? (label: 'Seguir', detail: 'Retoma lo que hacía')
        : switch (realm) {
            TitanRealm.tierra => (
              label: 'Parar',
              detail: 'Frena y se para al terminar el paso',
            ),
            _ => (label: 'Parar', detail: 'Frena despacio y queda quieto'),
          },
    switch (realm) {
      TitanRealm.tierra => (
        label: 'Pasear a su aire',
        detail: 'Por los valles de su continente',
      ),
      TitanRealm.mar => (
        label: 'Nadar a su aire',
        detail: 'Por los mares hondos',
      ),
      TitanRealm.cielo => (
        label: 'Planear a su aire',
        detail: 'Sobre las nubes, por todo el cielo',
      ),
    },
  ];

  /// El nombre de la obra del lomo de [kind].
  static String baseName(ColossusKind kind) => 'Lomo de ${kind.label}';

  /// Por qué no va una pieza en (x, z) del marco de la obra del lomo de
  /// [carrier] (el id del titán), o null. El marco de la obra es el del cuerpo
  /// corrido a [ColossusKind.baseCenter] (x a la derecha, z adelante).
  static String? guard(String carrier, double x, double z) {
    final kind = TitanIds.kindOf(carrier);
    if (kind == null) return null;
    final c = kind.baseCenter;
    final bx = x + c.x, bz = z + c.z;
    if (!kind.onPlaza(bx, bz)) return 'Fuera del claro del lomo';
    if (kind.hasTown && math.sqrt(bx * bx + bz * bz) < townClear) {
      return 'Muy cerca del pueblo del lomo';
    }
    final s = kind.stone;
    final dx = bx - s.x, dz = bz - s.z;
    if (dx * dx + dz * dz < stoneClear * stoneClear) {
      return 'Muy cerca de la piedra del lomo';
    }
    return null;
  }
}
