import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_state_codec.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

CreatureBody _body(int n, {double growth = 1}) => CreatureBody(
  CreatureGenome(speciesByNumber(n)!, 3, growth: growth),
  position: Vector3.zero(),
);

int _eye(CreatureBody b, int side) =>
    b.joints.indexWhere((j) => j.kind == JointKind.eye && j.side == side);

Vector3 _col(CreatureBody b, int j, int c) => Vector3(
  b.frames[j * 12 + 3 + c * 3],
  b.frames[j * 12 + 4 + c * 3],
  b.frames[j * 12 + 5 + c * 3],
);

/// `criaturas.md` §4.5.3 (ojos) y §16.5 (crías).
void main() {
  test('parpadea cada pocos segundos y abre de nuevo', () {
    final b = _body(17);
    final e = _eye(b, 1);
    expect(e, greaterThan(0));
    var closed = 0, minY = 1.0;
    var wasClosed = false;
    for (var i = 0; i < 60 * 10; i++) {
      b.step(_dt);
      final y = _col(b, e, 1).length;
      if (y < minY) minY = y;
      final c = b.eyeOpen < 0.3;
      if (c && !wasClosed) closed++;
      wasClosed = c;
    }
    expect(closed, inInclusiveRange(1, 8), reason: 'parpadeos en 10 s');
    expect(minY, lessThan(0.3), reason: 'el marco del ojo se aplasta');
    expect(b.eyeOpen, greaterThan(0.5));
  });

  test('dormida cierra los ojos', () {
    final b = _body(17)..gesture = BodyGesture.sleep;
    for (var i = 0; i < 60; i++) {
      b.step(_dt);
    }
    expect(b.eyeOpen, lessThan(0.1));
  });

  test('los ojos miran al jugador sin girar la cabeza', () {
    final b = _body(17);
    for (var i = 0; i < 30; i++) {
      b.step(_dt);
    }
    final e = _eye(b, 1);
    final head = b.joints.indexWhere((j) => j.kind == JointKind.head);
    final headZ = _col(b, head, 2);
    final headX = _col(b, head, 0);
    // A un costado de la cabeza (su +X), un poco adelante.
    b.gazeTarget = b.headPosition + headX * 3 + headZ * 2;
    for (var i = 0; i < 30; i++) {
      b.step(_dt);
    }
    final eyeZ = _col(b, e, 2)..normalize();
    expect(eyeZ.dot(headX), greaterThan(0.2), reason: 'gira hacia el lado');
  });

  test('la cría tiene la cabeza y los ojos más grandes', () {
    final adult = _body(34);
    final baby = _body(34, growth: 0.4);
    final ratioBody = baby.spine.radii[0] / adult.spine.radii[0];
    final ratioHead = baby.headRadius / adult.headRadius;
    expect(ratioHead / ratioBody, closeTo(1.3, 1e-9));
    final eb = CreatureBody.eyeSpot(baby.genome, 1, 1).radius;
    final ea = CreatureBody.eyeSpot(adult.genome, 1, 1).radius;
    expect(eb / ea, closeTo(1.2, 1e-9));
  });

  test('en la sala viaja el tamaño de la cría (byte 11)', () {
    final c = CompanionSnapshot(
      species: 34,
      seed: 9,
      mode: 1,
      dx: 1,
      dy: 0,
      dz: -1,
      heading: 0.5,
      growth: 0.55,
      hatched: true,
    );
    final d = CompanionSnapshot.decode(c.encode());
    expect(d.growth, 0.55);
    expect(d.hatched, isTrue);
    final adult = CompanionSnapshot.decode(
      CompanionSnapshot(
        species: 35,
        seed: 9,
        mode: 1,
        dx: 0,
        dy: 0,
        dz: 0,
        heading: 0,
      ).encode(),
    );
    expect(adult.growth, 1);
    expect(adult.hatched, isFalse);
  });
}
