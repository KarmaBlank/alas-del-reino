import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';

/// Metros a la cruz de [d] (lo alto del lomo sobre el suelo), a tamaño 1,
/// junto al viajero dibujado (~0,27 u del modelo × [TravelerBody.scale]
/// = 1,75 m).
double _withers(AnimalDef d) {
  const metre = 0.27 * TravelerBody.scale / 1.75;
  var top = 0.0, bottom = 0.0;
  for (final p in AnimalRig.parts[d.kind]!) {
    if (p.role == PartRole.body) {
      top = [top, p.py + p.oy + p.ry].reduce((a, b) => a > b ? a : b);
    }
    if (p.role == PartRole.leg || p.role == PartRole.legSide) {
      final b = p.py + p.oy - p.ry;
      if (b < bottom) bottom = b;
    }
  }
  return (top - bottom) * d.length / metre;
}

void main() {
  group('tamaños junto al viajero (fauna_por_planeta.md §8.2)', () {
    test('ciervo ~1,2 m a la cruz', () {
      expect(_withers(Animals.deer), closeTo(1.2, 0.08));
    });

    test('uro, oveja y cerdo en su proporción real', () {
      expect(_withers(Animals.aurochs), closeTo(1.6, 0.12));
      expect(_withers(Animals.sheep), closeTo(0.8, 0.08));
      expect(_withers(Animals.pig), closeTo(0.85, 0.08));
      // El uro, el más alto; la oveja y el cerdo, más bajos que el ciervo.
      expect(_withers(Animals.aurochs), greaterThan(_withers(Animals.deer)));
      expect(_withers(Animals.sheep), lessThan(_withers(Animals.deer)));
    });
  });
}
