import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../scenery/domain/scenery_obstacles.dart';

/// Lo que choca en la granja (`granja.md` §6.1). Dart puro.
///
/// La cerca del corral, sus comederos y el establo son piezas de la obra
/// (`PieceRecords.solids`); aquí van los comederos en el marco del corral
/// (para que el ganado los rodee), la gente y las criaturas que ayudan y
/// el alto del bancal de la huerta.
abstract final class FarmSolids {
  static const _s = 2 * BaseRules.modelCell - 0.03, _k = BaseRules.scale;

  /// Comedero y bebedero al fondo del corral (la malla de `PieceMeshes`):
  /// rectángulos en coordenadas locales del corral, en u.
  static const troughs = [
    (x0: (-_s + 0.06) * _k, z0: (-_s + 0.05) * _k,
        x1: (-_s + 0.4) * _k, z1: (-_s + 0.18) * _k),
    (x0: (_s - 0.36) * _k, z0: (-_s + 0.05) * _k,
        x1: (_s - 0.06) * _k, z1: (-_s + 0.16) * _k),
  ];

  /// Saca el punto (x, z) del corral de los comederos, con [r] de margen
  /// (el ancho del animal): sale por el lado más cercano.
  static (double, double) outOfTroughs(double x, double z, double r) {
    for (final t in troughs) {
      final x0 = t.x0 - r, x1 = t.x1 + r, z0 = t.z0 - r, z1 = t.z1 + r;
      if (x <= x0 || x >= x1 || z <= z0 || z >= z1) continue;
      final dl = x - x0, dr = x1 - x, dn = z - z0, df = z1 - z;
      final m = math.min(math.min(dl, dr), math.min(dn, df));
      if (m == dl) {
        x = x0;
      } else if (m == dr) {
        x = x1;
      } else if (m == dn) {
        z = z0;
      } else {
        z = z1;
      }
    }
    return (x, z);
  }

  /// Cápsula de una persona contratada (de pie, ~0,5 u como el viajero y
  /// la gente de las aldeas, `VillageScale.k`) y de una
  /// criatura que ayuda, según su tamaño.
  static const personRadius = 0.1, personHalf = 0.15;
  static double creatureRadius(double size) => 0.18 * size.clamp(0.5, 3.0);

  /// Cápsulas paradas (`Obstacle`) sobre los puntos del suelo [feet], cada
  /// una con su radio.
  static Float32List standing(Iterable<({Vector3 at, double radius})> feet) {
    final out = <double>[];
    for (final f in feet) {
      final up = f.at.normalized();
      final half = f.radius < personRadius + 0.01 ? personHalf : 0.0;
      Obstacle(f.at + up * (f.radius + half), up, f.radius, halfLength: half)
          .writeTo(out);
    }
    return Float32List.fromList(out);
  }
}
