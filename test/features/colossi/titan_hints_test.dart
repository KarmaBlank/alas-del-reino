import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_bond.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_hints.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

TitanSpot spot(TitanRealm realm, double x,
        {bool seen = false, bool rumored = false}) =>
    (realm: realm, at: Vector3(x, 0, 0), seen: seen, rumored: rumored);

void main() {
  final me = Vector3.zero();

  test('la brújula marca por reino: tierra a 3 km, mar y cielo a 9 km', () {
    final t = [
      spot(TitanRealm.tierra, 2900),
      spot(TitanRealm.tierra, 3500),
      spot(TitanRealm.mar, 8800),
      spot(TitanRealm.mar, 9500),
      spot(TitanRealm.cielo, 8000),
    ];
    expect(TitanHints.marked(t, me), [0, 2, 4]);
  });

  test('el conocido más cercano de cada reino sale a cualquier distancia',
      () {
    final t = [
      spot(TitanRealm.mar, 30000, seen: true),
      spot(TitanRealm.mar, 20000, rumored: true),
      spot(TitanRealm.mar, 15000), // no se sabe de él
      spot(TitanRealm.tierra, 40000, seen: true),
      spot(TitanRealm.cielo, 5000, seen: true), // ya al alcance: no repite
    ];
    expect(TitanHints.marked(t, me), [1, 3, 4]);
  });

  test('el rumor toca al más cercano no visto ni rumoreado de cada reino', () {
    final t = [
      spot(TitanRealm.mar, 5000, seen: true),
      spot(TitanRealm.mar, 14000),
      spot(TitanRealm.mar, 9000, rumored: true),
      spot(TitanRealm.mar, 20000),
      spot(TitanRealm.cielo, 30000),
      spot(TitanRealm.cielo, 12000),
    ];
    expect(TitanHints.rumors(t, me), [1, 5]);
    // Todos sabidos: nadie.
    expect(
      TitanHints.rumors([spot(TitanRealm.mar, 1, rumored: true)], me),
      isEmpty,
    );
  });

  test('el aviso del rumor', () {
    expect(
      TitanHints.rumorText([
        (label: 'Isla viva', realm: TitanRealm.mar, d: 14200,
            toward: 'al norte'),
        (label: 'Manta de nubes', realm: TitanRealm.cielo, d: 820,
            toward: 'al sureste'),
      ]),
      'En la aldea hablan de titanes: una Isla viva nada en el mar a unos '
      '14 km al norte y una Manta de nubes vuela sobre las nubes a unos '
      '800 m al sureste.',
    );
  });

  test('hacia dónde queda (el norte es +Y)', () {
    final me = Vector3(0, 0, 12500);
    expect(TitanHints.toward(me, Vector3(0, 300, 12500)), 'al norte');
    expect(TitanHints.toward(me, Vector3(0, -300, 12500)), 'al sur');
    // Derecha = arriba × norte = (0,0,1) × (0,1,0) = (−1,0,0).
    expect(TitanHints.toward(me, Vector3(-300, 0, 12500)), 'al este');
    expect(TitanHints.toward(me, Vector3(300, 300, 12500)), 'al noroeste');
  });

  test('el rumor va y vuelve en el JSON del libro', () {
    final b = TitanBond()..rumored = true;
    expect(b.toJson()['rumor'], true);
    expect(TitanBond.fromJson(b.toJson()).rumored, isTrue);
    expect(TitanBond().toJson().containsKey('rumor'), isFalse);
    expect(TitanBond.fromJson(TitanBond().toJson()).rumored, isFalse);
  });
}
