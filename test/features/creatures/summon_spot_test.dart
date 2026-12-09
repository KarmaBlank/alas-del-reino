import 'package:alas_del_reino/features/creatures/domain/summon_spot.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §7.1.1: dónde puede salir una criatura al invocarla.
///
/// Un mundo de prueba plano cerca del polo: (x, z) en u sobre la esfera.
const _r = 12500.0;

class _Yard implements SummonProbe {
  /// Agua: rectángulos (x0, z0, x1, z1) con su hondura.
  final List<(double, double, double, double, double)> pools = [];

  /// Pisos alzados (el lomo de un titán): rectángulos con su altura.
  final List<(double, double, double, double, double)> decks = [];

  /// Muros: rectángulos (x0, z0, x1, z1) sólidos de 0 a 3 u de alto.
  final List<(double, double, double, double)> walls = [];

  static (double, double) _xz(Vector3 d) => (d.x * _r, d.z * _r);

  @override
  double floor(Vector3 dir) {
    final (x, z) = _xz(dir);
    var top = _r;
    for (final (x0, z0, x1, z1, h) in decks) {
      if (x >= x0 && x <= x1 && z >= z0 && z <= z1) top = _r + h;
    }
    return top;
  }

  @override
  double? water(Vector3 dir) {
    final (x, z) = _xz(dir);
    for (final (x0, z0, x1, z1, deep) in pools) {
      if (x >= x0 && x <= x1 && z >= z0 && z <= z1) return floor(dir) + deep;
    }
    return null;
  }

  @override
  bool blocked(Vector3 p, double r) {
    final (x, z) = (p.x, p.z);
    final h = p.length - _r;
    for (final (x0, z0, x1, z1) in walls) {
      final cx = x.clamp(x0, x1), cz = z.clamp(z0, z1);
      final dx = x - cx, dz = z - cz;
      if (dx * dx + dz * dz < r * r && h < 3 + r) return true;
    }
    return false;
  }
}

/// El jugador en (x, z), parado en el piso de [w].
Vector3 _at(_Yard w, double x, double z) {
  final d = Vector3(x, _r, z).normalized();
  return d * w.floor(d);
}

final _fwd = Vector3(1, 0, 0);

const _deer = SummonNeed(
  length: 1.6,
  width: 0.5,
  height: 1.2,
  swims: false,
  walks: true,
  flies: false,
);
const _fish = SummonNeed(
  length: 1.4,
  width: 0.5,
  height: 0.6,
  swims: true,
  walks: false,
  flies: false,
);
const _hawk = SummonNeed(
  length: 0.8,
  width: 0.4,
  height: 0.6,
  swims: false,
  walks: false,
  flies: true,
);

void main() {
  test('en campo abierto la terrestre sale delante, a ~3 m de ti', () {
    final w = _Yard();
    final me = _at(w, 0, 0);
    final (p, why) = SummonSpot.find(
      w,
      _deer,
      me: me,
      forward: _fwd,
      here: SummonMedium.ground,
    );
    expect(why, isNull);
    expect(p!.medium, SummonMedium.ground);
    final d = (p.point - me)
      ..sub(me.normalized() * (p.point - me).dot(me.normalized()));
    expect(d.length, closeTo(SummonSpot.gap + 0.8, 0.01));
    expect(d.normalized().dot(_fwd), greaterThan(0.99));
  });

  test('charco chico (1 × 1): la acuática no cabe', () {
    final w = _Yard()..pools.add((1.5, -0.5, 2.5, 0.5, 1.0));
    final (p, why) = SummonSpot.find(
      w,
      _fish,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.water,
    );
    expect(p, isNull);
    expect(why, SummonRefusal.space);
  });

  test('estanque: la acuática sale en el agua', () {
    final w = _Yard()..pools.add((0.5, -4, 8, 4, 1.2));
    final (p, why) = SummonSpot.find(
      w,
      _fish,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.water,
    );
    expect(why, isNull);
    expect(p!.medium, SummonMedium.water);
    // Sobre la superficie.
    expect(p.point.length, closeTo(_r + 1.2, 1e-3));
  });

  test('estanque poco hondo: no alcanza para nadar', () {
    final w = _Yard()..pools.add((0.5, -4, 8, 4, 0.2));
    final (p, _) = SummonSpot.find(
      w,
      _fish,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.water,
    );
    expect(p, isNull);
  });

  test('en el lomo de un titán sale sobre el lomo', () {
    final w = _Yard()..decks.add((-6, -6, 6, 6, 40));
    final me = _at(w, 0, 0);
    final (p, why) = SummonSpot.find(
      w,
      _deer,
      me: me,
      forward: _fwd,
      here: SummonMedium.ground,
    );
    expect(why, isNull);
    expect(p!.point.length, closeTo(_r + 40, 1e-3));
  });

  test('agua puesta en el lomo, si alcanza: la acuática sale ahí', () {
    final w = _Yard()
      ..decks.add((-10, -10, 10, 10, 40))
      ..pools.add((0.5, -3, 6, 3, 0.8));
    final (p, why) = SummonSpot.find(
      w,
      _fish,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.water,
    );
    expect(why, isNull);
    expect(p!.point.length, closeTo(_r + 40.8, 1e-3));
  });

  test('borde del lomo: no sale colgando en el vacío', () {
    // Lomo angosto que termina a 1 u delante; detrás de ti sí hay lomo.
    final w = _Yard()..decks.add((-8, -0.4, 1, 0.4, 40));
    final (p, _) = SummonSpot.find(
      w,
      _deer,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.ground,
    );
    // Delante cae al vacío; a los lados también (0,8 u de ancho): solo
    // cabe detrás, sobre el lomo.
    expect(p, isNotNull);
    expect(p!.point.length, closeTo(_r + 40, 1e-3));
    expect(p.point.x, lessThan(0));
  });

  test('hueco estrecho entre muros: no cabe', () {
    // Un pasillo de 0,3 u: alrededor todo es muro.
    final w = _Yard()
      ..walls.add((-20, -20, 20, -0.15))
      ..walls.add((-20, 0.15, 20, 20));
    final (p, why) = SummonSpot.find(
      w,
      _deer,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.ground,
    );
    expect(p, isNull);
    expect(why, SummonRefusal.space);
  });

  test('si delante hay un muro, prueba alrededor', () {
    final w = _Yard()..walls.add((0.5, -0.8, 1.0, 0.8));
    final (p, why) = SummonSpot.find(
      w,
      _deer,
      me: _at(w, 0, 0),
      forward: _fwd,
      here: SummonMedium.ground,
    );
    expect(why, isNull);
    expect(p, isNotNull);
  });

  test(
    'por medio: en el agua solo las que nadan; en el aire las que vuelan',
    () {
      final w = _Yard()..pools.add((-20, -20, 20, 20, 3));
      final me = _at(w, 0, 0);
      expect(
        SummonSpot.find(
          w,
          _deer,
          me: me,
          forward: _fwd,
          here: SummonMedium.water,
        ).$2,
        SummonRefusal.medium,
      );
      expect(SummonSpot.allowedIn(_deer, SummonMedium.air), isFalse);
      expect(SummonSpot.allowedIn(_fish, SummonMedium.air), isFalse);
      expect(SummonSpot.allowedIn(_hawk, SummonMedium.air), isTrue);
      expect(SummonSpot.allowedIn(_hawk, SummonMedium.ground), isTrue);
      expect(SummonSpot.allowedIn(_fish, SummonMedium.ground), isFalse);
    },
  );

  test('el ave flota posada sobre el agua y se posa en el suelo', () {
    final bird = SummonNeed.bird(0.9);
    final pond = _Yard()..pools.add((-20, -20, 20, 20, 3));
    final (p, _) = SummonSpot.find(
      pond,
      bird,
      me: _at(pond, 0, 0) * ((_r + 3) / _r),
      forward: _fwd,
      here: SummonMedium.water,
    );
    expect(p!.medium, SummonMedium.water);
    final field = _Yard();
    final (q, _) = SummonSpot.find(
      field,
      bird,
      me: _at(field, 0, 0),
      forward: _fwd,
      here: SummonMedium.ground,
    );
    expect(q!.medium, SummonMedium.ground);
  });
}
