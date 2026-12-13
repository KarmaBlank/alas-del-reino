import 'package:alas_del_reino/features/building/domain/mount_gear.dart';
import 'package:alas_del_reino/features/cooking/domain/cooking.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/mount_stamina.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Flat implements FlightWorld {
  static const r = 400.0;
  @override
  double get seaRadius => r - 5;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

const dt = 1 / 60;

/// Corre [seconds] s con Shift sostenido; el boost lo decide la estamina,
/// como en `WorldGame._stepMountStamina`. Devuelve la rapidez final.
double ride(MountStamina st, double seconds, {double meal = 0}) {
  const t = FlightTuning();
  final p = FlightPhysics(world: _Flat(), tuning: t, canFly: false);
  final s = FlightState(
    position: Vector3(0, _Flat.r + t.groundOffset, 0),
    forward: Vector3(1, 0, 0),
  );
  for (var i = 0; i < (seconds / dt).round(); i++) {
    final ok = st.step(dt, wantsBoost: true, mealBonus: meal);
    p.step(s, FlightInput(walk: Vector3(1, 0, 0), boost: ok), dt);
  }
  return s.speed.abs();
}

/// Vacía de verdad (boosteando hasta el final): la espera de 0,6 s corre.
MountStamina drained() {
  final st = MountStamina();
  while (st.step(dt, wantsBoost: true)) {}
  return st;
}

double walkSpeed(double seconds) {
  const t = FlightTuning();
  final p = FlightPhysics(world: _Flat(), tuning: t, canFly: false);
  final s = FlightState(
    position: Vector3(0, _Flat.r + t.groundOffset, 0),
    forward: Vector3(1, 0, 0),
  );
  for (var i = 0; i < (seconds / dt).round(); i++) {
    p.step(s, FlightInput(walk: Vector3(1, 0, 0)), dt);
  }
  return s.speed.abs();
}

void main() {
  group('Estamina de la montura (loop_criaturas.md §4.2)', () {
    test('el boost gasta 25/s y se acaba en 4 s', () {
      final st = MountStamina();
      for (var i = 0; i < 60; i++) {
        expect(st.step(dt, wantsBoost: true), isTrue);
      }
      expect(st.value, closeTo(75, 0.5));
      var steps = 0;
      while (st.step(dt, wantsBoost: true)) {
        steps++;
      }
      expect(steps, closeTo(3 * 60, 2));
      expect(st.value, 0);
      expect(st.exhausted, isTrue);
      expect(st.step(dt, wantsBoost: true), isFalse);
    });

    test('sin estamina la montura va a su velocidad normal, sin frenarse', () {
      // Shift sostenido sin estamina (antes de que llegue a 20, ~2 s):
      // lo mismo que caminar sin Shift.
      final tired = ride(drained(), 1.5);
      expect(tired, closeTo(walkSpeed(1.5), 1e-6));
      expect(tired, greaterThan(0));
      // Con estamina, el galope es más rápido.
      expect(ride(MountStamina(), 1.5), greaterThan(tired * 1.2));
    });

    test('se recarga sola tras 0,6 s y el boost vuelve recién con 20', () {
      final st = drained();
      for (var i = 0; i < 30; i++) {
        st.step(dt, wantsBoost: false);
      }
      expect(st.value, 0, reason: 'todavía en la espera de 0,6 s');
      for (var i = 0; i < 60; i++) {
        st.step(dt, wantsBoost: false);
      }
      expect(st.value, closeTo(14 * (1.5 - 0.6), 0.5));
      expect(st.exhausted, isTrue);
      expect(st.step(dt, wantsBoost: true), isFalse);
      while (st.value < MountStamina.resumeAt) {
        st.step(dt, wantsBoost: false);
      }
      expect(st.exhausted, isFalse);
      expect(st.step(dt, wantsBoost: true), isTrue);
    });

    test('un bocado recarga 30 de golpe', () {
      final st = MountStamina()
        ..value = 5
        ..exhausted = true;
      st.eat();
      expect(st.value, 35);
      expect(st.exhausted, isFalse);
      st.eat();
      st.eat();
      st.eat();
      expect(st.value, MountStamina.base);
    });

    test('el plato de estamina sube la máxima y la recarga mientras dura', () {
      final meals = CreatureMeals();
      meals.mount.eat(
        Dishes.all.firstWhere(
          (d) => d.creature.any((e) => e.kind == MealEffectKind.stamina),
        ),
        creature: true,
      );
      final bonus = meals.mountStaminaBonus;
      expect(bonus, greaterThan(0));

      final plain = MountStamina(), fed = MountStamina();
      plain.step(dt, wantsBoost: false);
      fed.step(dt, wantsBoost: false, mealBonus: bonus);
      expect(fed.max, closeTo(MountStamina.base * (1 + bonus), 1e-9));
      expect(fed.arcScale, greaterThan(1));

      // Recarga: desde vacías, 3 s sin boost.
      while (plain.step(dt, wantsBoost: true)) {}
      while (fed.step(dt, wantsBoost: true, mealBonus: bonus)) {}
      for (var i = 0; i < 180; i++) {
        plain.step(dt, wantsBoost: false);
        fed.step(dt, wantsBoost: false, mealBonus: bonus);
      }
      expect(fed.value, closeTo(plain.value * (1 + bonus), 0.5));

      // Dura más el boost: con la máxima llena.
      fed.fill();
      var secs = 0.0;
      while (fed.step(dt, wantsBoost: true, mealBonus: bonus)) {
        secs += dt;
      }
      expect(secs, greaterThan(4 * (1 + bonus) - 0.1));

      // Al terminar el efecto, lo que sobra baja con fundido, no de golpe.
      fed.fill();
      final before = fed.value;
      fed.step(dt, wantsBoost: false);
      expect(fed.value, lessThan(before));
      expect(fed.value, greaterThan(MountStamina.base));
      for (var i = 0; i < 120; i++) {
        fed.step(dt, wantsBoost: false);
      }
      expect(fed.value, MountStamina.base);
    });

    test('el equipo: máxima, gasto y recarga', () {
      final g = MountGear()..worn[GearSlot.amulet] = GearItems.amuletoSaciedad;
      final fx = g.effects;
      expect(fx.staminaRegen, 1.25);
      final st = drained();
      final gear = StaminaGear(regen: fx.staminaRegen);
      for (var i = 0; i < 60 + 36; i++) {
        st.step(dt, wantsBoost: false, gear: gear);
      }
      expect(st.value, closeTo(14 * 1.25, 1));
    });
  });
}
