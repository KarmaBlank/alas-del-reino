import 'package:alas_del_reino/features/combat/domain/wild_strike.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;
final _up = Vector3(0, 1, 0);

/// Un mundo plano: la criatura va hacia su meta a la rapidez pedida y el
/// jugador se mueve con [move] (devuelve su posición y altura).
class _Sim {
  _Sim(this.s, {Vector3? at}) : me = at ?? Vector3.zero();
  final WildStrike s;
  final Vector3 me;
  final Vector3 player = Vector3(5, 0, 0);
  double alt = 0;
  bool dodging = false;
  int strikes = 0;
  bool? lastHit;

  void run(double seconds, [void Function(double t)? move]) {
    var t = 0.0;
    while (t < seconds && !s.finished) {
      move?.call(t);
      player.y = alt;
      if (s.step(_dt, me, player, alt, _up, 4)) {
        strikes++;
        lastHit = s.hits(player, alt, _up, dodging: dodging);
        s.resolve(hit: lastHit!);
      }
      final to = s.goal - me
        ..y = 0;
      final l = to.length;
      final v = s.speed * _dt;
      if (l > 1e-6) me.addScaled(to, (v < l ? v : l) / l);
      t += _dt;
    }
  }
}

/// `combate.md` §2.1: la zona se abre solo si el tajo conecta.
void main() {
  test('advierte, carga y conecta si te quedas cerca', () {
    final sim = _Sim(WildStrike('a', size: 1));
    sim.run(3.2);
    expect(sim.s.phase, isNot(StrikePhase.warn), reason: 'ya cargó');
    sim.run(10);
    expect(sim.strikes, 1);
    expect(sim.lastHit, isTrue);
    expect(sim.s.end, StrikeEnd.hit);
  });

  test('el amago avanza 1,5 u y se planta', () {
    final sim = _Sim(WildStrike('a', size: 1));
    sim.run(2.5);
    expect(sim.me.x, closeTo(WildStrike.feint, 0.05));
    expect(sim.s.phase, StrikePhase.warn);
  });

  test('si te alejas durante la advertencia, se calma', () {
    final sim = _Sim(WildStrike('a', size: 1));
    sim.run(5, (t) => sim.player.x = 5 + t * 6);
    expect(sim.strikes, 0);
    expect(sim.s.end, StrikeEnd.calmed);
  });

  test('a más de 8 u al final de la advertencia no carga', () {
    final sim = _Sim(WildStrike('a', size: 1))..player.x = 10;
    sim.run(5);
    expect(sim.strikes, 0);
    expect(sim.s.end, StrikeEnd.calmed);
  });

  test('volando por encima de su tajo solo gruñe', () {
    final s = WildStrike('a', size: 1);
    final sim = _Sim(s)..alt = WildStrike.heightFor(1) + 0.5;
    sim.player.x = 3;
    sim.run(10);
    expect(sim.strikes, 0);
    expect(s.end, StrikeEnd.tooHigh);
  });

  test('esquivar el tajo: no pasa nada', () {
    final sim = _Sim(WildStrike('a', size: 1))..dodging = true;
    sim.run(12);
    expect(sim.strikes, 1);
    expect(sim.lastHit, isFalse);
    expect(sim.s.end, StrikeEnd.missed);
    expect(sim.s.finished, isTrue);
  });

  test('salir de la marca durante la anticipación: no conecta', () {
    final s = WildStrike('a', size: 1);
    final sim = _Sim(s);
    var moved = false;
    sim.run(12, (t) {
      if (s.phase == StrikePhase.windup && !moved) {
        moved = true;
        // 0,7 s para moverse unas 3 u de lado (a pie corriendo).
      }
      if (moved) sim.player.z += 5 * _dt;
    });
    expect(moved, isTrue);
    expect(sim.lastHit, isFalse);
  });

  test('pasar de largo corriendo nunca abre pelea', () {
    final s = WildStrike('a', size: 1);
    final sim = _Sim(s)..player.setValues(-6, 0, 4);
    // A 8 u/s en línea recta: pasa a 4 u y sigue.
    sim.run(20, (t) => sim.player.x = -6 + 8 * t);
    expect(sim.strikes, 0);
    expect(s.end, StrikeEnd.calmed);
  });

  test('la carga se rinde si te alejas a más de 16 u', () {
    final s = WildStrike('a', size: 1);
    final sim = _Sim(s)..player.x = 7;
    sim.run(20, (t) {
      if (s.phase == StrikePhase.charge) sim.player.x += 9 * _dt;
    });
    expect(sim.strikes, 0);
    expect(s.end, StrikeEnd.gaveUp);
  });

  test('anticipación + tajo = 1 s desde que aparece la marca', () {
    final s = WildStrike('a', size: 1);
    final sim = _Sim(s)..dodging = true;
    double? markAt, strikeAt;
    var t = 0.0;
    sim.run(12, (_) {
      if (s.phase == StrikePhase.windup) markAt ??= t;
      if (s.phase == StrikePhase.recover) strikeAt ??= t;
      t += _dt;
    });
    expect(strikeAt! - markAt!, closeTo(1.0, 2 * _dt));
  });

  test('la nocturna carga sin advertir y repite tras fallar', () {
    final s = WildStrike('n', size: 1, hunting: true);
    final sim = _Sim(s)
      ..player.x = 20
      ..dodging = true;
    sim.run(12);
    expect(sim.strikes, greaterThanOrEqualTo(2));
    expect(s.finished, isFalse);
    sim.dodging = false;
    sim.run(8);
    expect(s.end, StrikeEnd.hit);
  });

  test('la nocturna te pierde a más de 30 u', () {
    final s = WildStrike('n', size: 1, hunting: true);
    final sim = _Sim(s)..player.x = 31;
    sim.run(1);
    expect(s.end, StrikeEnd.gaveUp);
  });

  test('montado: el radio de la montura cuenta', () {
    final s = WildStrike('a', size: 1)..mark.setValues(0, 0, 0);
    final p = Vector3(2.2, 0, 0);
    expect(s.hits(p, 0, _up, dodging: false), isFalse);
    expect(s.hits(p, 0, _up, dodging: false, targetRadius: 0.8), isTrue);
  });

  test('pasos grandes: la lógica avanza a paso fijo', () {
    final b = WildStrike('a', size: 1);
    final me = Vector3.zero(), pl = Vector3(5, 0, 0);
    // Un solo paso de 1 s = 30 pasos de 1/30: el mismo reloj.
    b.step(1.0, me, pl, 0, _up, 4);
    expect(b.timer, closeTo(WildStrike.warnTime - 1, 1e-9));
    expect(b.phase, StrikePhase.warn);
  });

  test('en --medir la territorial no advierte (sin peleas)', () {
    CreatureBrain b() => CreatureBrain(
      temperament: Temperament.territorial,
      active: ActiveTime.day,
      home: Vector3.zero(),
      size: 1,
      seed: 1,
    );
    final p = [
      PlayerSighting(
        position: Vector3(0, 0, 4),
        motion: PlayerMotion.flyingLow,
      ),
    ];
    final calm = b(), normal = b();
    for (var i = 0; i < 20; i++) {
      calm.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), p, peaceful: true);
      expect(calm.state, isNot(BrainState.warn));
    }
    normal.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), p);
    expect(normal.state, BrainState.warn);
  });
}
