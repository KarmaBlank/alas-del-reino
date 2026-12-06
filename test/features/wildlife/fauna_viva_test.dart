import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Fauna viva (`pesca_y_cocina.md` §13).
class _Flat implements AnimalGround {
  _Flat(this.r);
  final double r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
}

const _r = 100.0;
final _g = _Flat(_r);
final _far = Vector3(60, _r, 0);

AnimalAgent _agent(AnimalDef def, {int id = 1, int group = -1}) => AnimalAgent(
    id: id,
    def: def,
    home: Vector3(0, _r, 0),
    size: 1,
    seed: id * 7 + 1,
    group: group);

void _run(AnimalAgent a, double secs, Vector3 player,
    {double speed = 0, Vector3? bird, double birdSpeed = 0, double night = 0}) {
  final n = (secs * 60).round();
  for (var i = 0; i < n; i++) {
    a.step(1 / 60, player, speed, _g,
        bird: bird, birdSpeed: birdSpeed, night: night);
  }
}

void main() {
  test('hábitats: pradera, borde y bosque por el número de la celda', () {
    expect(Animals.habitatAt(20, 0.1), AnimalHabitat.meadow);
    expect(Animals.habitatAt(20, 0.4), AnimalHabitat.edge);
    expect(Animals.habitatAt(20, 0.8), AnimalHabitat.forest);
    final edge = Animals.livingIn(AnimalHabitat.edge).map((a) => a.kind);
    expect(edge, containsAll([AnimalKind.deer, AnimalKind.fox]));
    expect(Animals.livingIn(AnimalHabitat.meadow).map((a) => a.kind),
        contains(AnimalKind.aurochs));
    expect(Animals.of(AnimalKind.fox), Animals.fox);
    expect(Animals.of(AnimalKind.aurochs), Animals.aurochs);
  });

  test('horario: los de día duermen de noche, los de noche al revés', () {
    expect(Animals.awake(Animals.aurochs, 0, 0.5), isTrue);
    expect(Animals.awake(Animals.aurochs, 1, 0.5), isFalse);
    expect(Animals.awake(Animals.fox, 0, 0.5), isFalse);
    expect(Animals.awake(Animals.fox, 1, 0.5), isTrue);
    expect(Animals.awake(Animals.rabbit, 1, 0.5), isTrue);
  });

  test('de noche el uro se echa a dormir; si lo despiertas, huye', () {
    final a = _agent(Animals.aurochs);
    _run(a, 6, _far, night: 1);
    expect(a.state, AnimalState.sleep);
    expect(a.sleepK, greaterThan(0.9));
    // A 3 u no se entera (alerta × 0,35 = 1,75 u).
    _run(a, 1, Vector3(3, _r, 0), speed: 2, night: 1);
    expect(a.state, AnimalState.sleep);
    // A 1 u se levanta y huye.
    _run(a, 1.2, Vector3(1, _r, 0), speed: 2, night: 1);
    expect(a.state, AnimalState.flee);
    expect(a.sleepK, lessThan(0.5));
  });

  test('el zorro de día vuelve a su madriguera y se esconde', () {
    final a = _agent(Animals.fox);
    a.position.setValues(4, _r, 0);
    _run(a, 15, _far, night: 0);
    expect(a.hidden, isTrue);
  });

  test('el ave asusta más que el viajero (1,6× si vuela rápido)', () {
    // Ciervo: alerta 4 u. El ave a 5,5 u volando a 8 u/s lo alerta.
    final a = _agent(Animals.deer);
    _run(a, 0.2, _far, bird: Vector3(5.5, _r, 0), birdSpeed: 8);
    expect(a.state, AnimalState.alert);
    // El viajero a 5,5 u no.
    final b = _agent(Animals.deer);
    _run(b, 0.2, Vector3(5.5, _r, 0), speed: 4);
    expect(b.state, isNot(AnimalState.alert));
  });

  test('mira con la cabeza hacia la amenaza y, si no se acerca, vuelve a comer',
      () {
    final a = _agent(Animals.deer);
    // Rumbo inicial: tangente; la amenaza a su derecha o izquierda.
    final right = a.position.normalized().cross(a.heading)..normalize();
    final player = a.position + right * 3.0;
    _run(a, 0.5, player, speed: 0.5); // despacio: alerta 2 u... cerca igual
    final p2 = a.position + right * 1.9;
    _run(a, 0.4, p2, speed: 0.5);
    expect(a.state, AnimalState.alert);
    expect(a.lookYaw, greaterThan(0.3)); // + a la derecha
    // Quieto a 1,9 u (> 0,6 × 2): no huye, a los 4 s vuelve a comer.
    _run(a, 4.5, p2, speed: 0);
    expect(a.state, isNot(AnimalState.flee));
  });

  test('pasado el susto vuelve caminando a su casa', () {
    final a = _agent(Animals.rabbit);
    final player = Vector3(1, _r, 0);
    _run(a, 1, player, speed: 4);
    expect(a.state, AnimalState.flee);
    _run(a, 4, player, speed: 4);
    // El jugador se va: vuelve.
    _run(a, 25, _far);
    expect(a.position.distanceTo(Vector3(0, _r, 0)), lessThan(3.5));
    expect(a.state, isNot(AnimalState.flee));
  });

  test('manada: si uno huye, el resto huye poco después', () {
    final a = _agent(Animals.aurochs, id: 1, group: 9);
    final b = _agent(Animals.aurochs, id: 2, group: 9);
    b.panic(Vector3(2, _r, 0), 0.2);
    _run(b, 0.1, _far);
    expect(b.state, isNot(AnimalState.flee));
    _run(b, 0.2, _far);
    expect(b.state, AnimalState.flee);
    expect(a.state, isNot(AnimalState.flee));
  });

  test('las poses nuevas (dormido, agachado, mirando) no dan números raros',
      () {
    for (final d in Animals.all) {
      final out = [
        for (var i = 0; i < AnimalRig.count(d.kind); i++) PartPose(),
      ];
      for (final (speed, sleep, crouch, look) in [
        (0.0, 1.0, 0.0, 0.9),
        (d.walkSpeed, 0.0, 0.0, -0.5),
        (d.fleeSpeed, 0.0, 0.5, 1.2),
      ]) {
        AnimalRig.pose(d,
            len: d.length,
            speed: speed,
            gait: 0.37,
            headDown: 0.3,
            alertness: 0.4,
            t: 3.3,
            out: out,
            lookYaw: look,
            sleep: sleep,
            crouch: crouch);
        for (final p in out) {
          for (final v in [p.x, p.y, p.z, p.yaw, p.pitch, p.roll, p.sx, p.sy]) {
            expect(v.isFinite, isTrue, reason: '${d.name}');
          }
          expect(p.sy, greaterThan(0));
        }
      }
      final tilt = AnimalRig.bodyTilt(d, speed: d.fleeSpeed, gait: 0.2, turnRate: 3);
      expect(tilt.roll, inInclusiveRange(0.0, 0.35));
    }
  });

  test('echado, el cuerpo baja; al caminar, las patas no se mueven juntas', () {
    final d = Animals.deer;
    final out = [for (var i = 0; i < AnimalRig.count(d.kind); i++) PartPose()];
    double bodyY({double sleep = 0}) {
      AnimalRig.pose(d,
          len: 1,
          speed: 0,
          gait: 0,
          headDown: 0,
          alertness: 0,
          t: 0,
          out: out,
          sleep: sleep);
      return out.first.y;
    }

    expect(bodyY(sleep: 1), lessThan(bodyY() * 0.6));
    AnimalRig.pose(d,
        len: 1,
        speed: d.walkSpeed,
        gait: 0.1,
        headDown: 0,
        alertness: 0,
        t: 0,
        out: out);
    final legs = [
      for (var i = 0; i < out.length; i++)
        if (AnimalRig.parts[d.kind]![i].role == PartRole.leg) out[i].pitch,
    ];
    expect(legs.toSet().length, 4); // paso de 4 tiempos
  });
}
