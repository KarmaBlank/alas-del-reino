import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
import 'package:alas_del_reino/features/weather/domain/rain_shelter.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `clima.md` §10.11: bajo techo no caen gotas; en la boca del túnel la
/// cortina queda afuera, con fundido.
void main() {
  const radius = 12500.0;
  // Un marco plano chico en el ecuador (x este, z norte, h arriba).
  final frame = BaseFrame(Vector3(radius, 0, 0), Vector3(1, 0, 0));
  Vector3 at(double x, double z, double h) => frame.toWorld(x, z, h);

  group('Túnel (lo sólido del picado)', () {
    // Al oeste (x < 0) el cerro: el suelo de arriba a 5 u; al este, aire.
    double? hill(Vector3 d) {
      final l = frame.toLocal(d * radius);
      return l.x < 0 ? frame.toWorld(l.x, l.z, 5).length : null;
    }

    final s = RainShelter()..build(at(-1.5, 0, 0.4), hill);

    test('adentro no hay gotas', () {
      for (final h in [0.0, 0.8, 2.0, 3.4]) {
        expect(s.openAt(at(-2.5, 0.3, h)), lessThan(0.01), reason: 'h $h');
      }
    });

    test('en la boca, afuera sí llueve', () {
      for (final h in [0.0, 1.0, 2.0]) {
        expect(s.openAt(at(1.2, -0.4, h)), greaterThan(0.99), reason: 'h $h');
      }
    });

    test('la cortina de la boca se funde, no se corta', () {
      var last = -1.0;
      var middle = false;
      for (var x = -0.8; x <= 0.8; x += 0.05) {
        final o = s.openAt(at(x, 0, 1.0));
        expect(o, greaterThanOrEqualTo(last - 1e-9), reason: 'x $x');
        if (o > 0.15 && o < 0.85) middle = true;
        last = o;
      }
      expect(middle, isTrue);
    });
  });

  group('Casa de piezas', () {
    // Un techo de 3 × 3 celdas sobre el viajero (como lo pisa la obra).
    const c = BaseRules.cell;
    final walk = WalkSurfaces([
      for (var i = -1; i <= 1; i++)
        for (var j = -1; j <= 1; j++)
          (
            id: (i + 1) * 3 + j + 1,
            x: i * c,
            z: j * c,
            h: 0.0,
            yaw: 0.0,
            shape: WalkShape.slab,
          ),
    ]);
    // Una losa a la altura de un piso alto: el techo de la planta baja.
    final upper = WalkSurfaces([
      for (var i = -1; i <= 1; i++)
        for (var j = -1; j <= 1; j++)
          (
            id: (i + 1) * 3 + j + 1,
            x: i * c,
            z: j * c,
            h: WalkSurfaces.level,
            yaw: 0.0,
            shape: WalkShape.slab,
          ),
    ]);
    double? roofs(Vector3 d) {
      final l = frame.toLocal(d * radius);
      final a = walk.floorAt(l.x, l.z, double.infinity);
      final b = upper.floorAt(l.x, l.z, double.infinity);
      final top = b ?? a;
      return top == null ? null : frame.toWorld(l.x, l.z, top).length;
    }

    final s = RainShelter()..build(at(0, 0, 0.3), roofs);
    final ceiling = WalkSurfaces.level + WalkSurfaces.slabTop;

    test('adentro no llueve', () {
      for (final h in [0.1, 0.35, ceiling - 0.2]) {
        for (final (x, z) in [(0.0, 0.0), (0.5, -0.4), (-0.6, 0.6)]) {
          expect(s.openAt(at(x, z, h)), lessThan(0.01), reason: '$x $z $h');
        }
      }
    });

    test('encima del techo y afuera, sí', () {
      expect(s.openAt(at(0.2, 0.1, ceiling + 0.6)), greaterThan(0.99));
      expect(s.openAt(at(1.5 * c + 1.0, 0, 0.4)), greaterThan(0.99));
    });
  });

  test('sin techos, todo al aire', () {
    final s = RainShelter()..build(at(0, 0, 0), (_) => null);
    expect(s.openAt(at(0.5, 0.5, -0.5)), greaterThan(0.99));
    expect(s.openAt(at(-2, 3, 2)), greaterThan(0.99));
  });

  test('se arma de a filas y avisa al terminar', () {
    final s = RainShelter();
    final cam = at(0, 0, 0);
    var done = 0, steps = 0;
    while (done == 0) {
      steps++;
      if (s.step(cam, (_) => null, rows: 6)) done++;
    }
    expect(steps, (s.cells / 6).ceil());
    expect(s.version, 1);
  });

  test('un byte guarda el alto con ~3 cm', () {
    for (final h in [-3.5, -1.0, 0.0, 0.42, 2.7, 3.9]) {
      expect(RainShelter.decode(RainShelter.encode(h)), closeTo(h, 0.02));
    }
    // Lo que pasa del rango queda en el borde (tapa toda la caja).
    expect(RainShelter.decode(RainShelter.encode(40)), RainShelter.range);
  });
}
