import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/sight_line.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §5.2.1: vista más corta, esconderse y territorio.
void main() {
  CreatureBrain brain(Temperament t, {Vector3? home}) => CreatureBrain(
    temperament: t,
    active: ActiveTime.day,
    home: home ?? Vector3.zero(),
    size: 1,
    seed: 3,
  );
  final fwd = Vector3(0, 0, 1);

  PlayerSighting at(double z, PlayerMotion m, {bool hidden = false}) =>
      PlayerSighting(position: Vector3(0, 0, z), motion: m, hidden: hidden);

  test('la vista llega a 20 u de día (antes 35) y 10 de noche', () {
    expect(
      CreatureBrain.perceives(at(18, PlayerMotion.still), Vector3.zero(), fwd),
      isTrue,
    );
    expect(
      CreatureBrain.perceives(at(25, PlayerMotion.still), Vector3.zero(), fwd),
      isFalse,
    );
    expect(
      CreatureBrain.perceives(
        at(12, PlayerMotion.still),
        Vector3.zero(),
        fwd,
        nightness: 1,
      ),
      isFalse,
    );
  });

  test('escondido no te ve; solo te oye de cerca', () {
    final open = at(8, PlayerMotion.walking);
    final behind = at(8, PlayerMotion.walking, hidden: true);
    expect(CreatureBrain.perceives(open, Vector3.zero(), fwd), isTrue);
    expect(CreatureBrain.perceives(behind, Vector3.zero(), fwd), isFalse);
    // Corriendo a 5 u se oye aunque estés detrás de algo.
    expect(
      CreatureBrain.perceives(
        at(5, PlayerMotion.running, hidden: true),
        Vector3.zero(),
        fwd,
      ),
      isTrue,
    );
  });

  test('la territorial solo advierte si irrumpes a menos de 6 u', () {
    final far = brain(Temperament.territorial);
    far.decide(0.1, Vector3.zero(), fwd, [at(8, PlayerMotion.running)]);
    expect(far.state, isNot(BrainState.warn), reason: 'antes: a 10 u');
    final near = brain(Temperament.territorial);
    near.decide(0.1, Vector3.zero(), fwd, [at(5, PlayerMotion.running)]);
    expect(near.state, BrainState.warn);
  });

  test('fuera de su territorio no advierte ni te sigue', () {
    // Su hogar queda a 40 u: el jugador (a 5 u de ella) está fuera.
    final b = brain(Temperament.territorial, home: Vector3(0, 0, -40));
    expect(b.territory, 30);
    b.decide(0.1, Vector3(0, 0, -12), fwd, [
      PlayerSighting(position: Vector3(0, 0, -7), motion: PlayerMotion.running),
    ]);
    expect(b.state, isNot(BrainState.warn));
    final c = brain(Temperament.curious, home: Vector3(0, 0, -40));
    c.decide(0.1, Vector3(0, 0, -12), fwd, [
      PlayerSighting(position: Vector3(0, 0, -5), motion: PlayerMotion.walking),
    ]);
    expect(c.state, isNot(BrainState.curious));
  });

  test('si te escondes durante la advertencia, se calma', () {
    final b = brain(Temperament.territorial);
    b.decide(0.1, Vector3.zero(), fwd, [at(5, PlayerMotion.running)]);
    expect(b.state, BrainState.warn);
    b.decide(0.1, Vector3.zero(), fwd, [
      at(7, PlayerMotion.still, hidden: true),
    ]);
    expect(b.state, isNot(BrainState.warn));
    expect(b.state, isNot(BrainState.flee));
  });

  test('si se salió de su territorio, vuelve a casa', () {
    final b = brain(Temperament.curious);
    final pos = Vector3(0, 0, 45);
    b.decide(0.1, pos, fwd, [at(80, PlayerMotion.still)]);
    expect(b.state, BrainState.wander);
    final home = (Vector3.zero() - pos)..normalize();
    expect(b.desiredVelocity.normalized().dot(home), greaterThan(0.99));
  });

  group('Línea de vista', () {
    const r = 100.0;
    double flat(Vector3 d) => r;
    bool none(Vector3 p) => false;
    final eye = Vector3(0, r + 1, 0);
    final me = Vector3(10, r + 1, 0);

    test('en campo abierto se ve', () {
      expect(
        SightLine.hidden(eye, me, surfaceRadius: flat, blocked: none),
        isFalse,
      );
    });

    test('una loma en medio tapa', () {
      double hill(Vector3 d) =>
          d.x / d.y > 0.03 && d.x / d.y < 0.07 ? r + 3 : r;
      expect(
        SightLine.hidden(eye, me, surfaceRadius: hill, blocked: none),
        isTrue,
      );
    });

    test('un tronco en medio tapa', () {
      bool trunk(Vector3 p) => (p.x - 5).abs() < 0.3 && p.z.abs() < 0.3;
      expect(
        SightLine.hidden(eye, me, surfaceRadius: flat, blocked: trunk),
        isTrue,
      );
    });
  });
}
