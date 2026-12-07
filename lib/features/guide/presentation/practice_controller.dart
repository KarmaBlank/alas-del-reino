import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../world/presentation/world_game.dart';
import '../data/practice_site.dart';
import '../domain/combat_course.dart';
import '../domain/practice_clearing.dart';
import 'guide_controller.dart';

/// El claro de práctica y su armero (`tutorial_combate.md` §2 y §5): lo
/// busca cuando hay mundo, pone las piezas, abre la tira de estilos con
/// E y le pasa al circuito lo que pasa en el combate.
class PracticeController {
  PracticeController({
    required this.game,
    required this.combat,
    required this.camp,
    required this.guide,
  }) {
    combat
      ..course = (() => guide.course)
      ..onCourse = guide.courseChanged
      ..highlightBars = (() => guide.highlightBars.value);
    _timer = Timer.periodic(const Duration(milliseconds: 250), (_) => _tick());
  }

  final WorldGame game;
  final CombatController combat;
  final CampController camp;
  final GuideController guide;

  /// La tira de 4 estilos abierta (E en el armero).
  final ValueNotifier<bool> choosing = ValueNotifier(false);

  /// Se toma el armero a menos de esto (u) y la tira se cierra lejos
  /// (§2.1: el aviso desde 3 u).
  static const reach = 3.0, closeAt = 4.5;

  Timer? _timer;
  ClearingLayout? _layout;
  int? _seed;

  /// Dónde está el armero (null mientras se busca el claro).
  vm.Vector3? get rackAt => _layout?.rack;

  vm.Vector3? get _me {
    final s = game.localState;
    return s.mounted ? null : s.rider.position;
  }

  /// El armero como objetivo de la E (`recursos.md` §5.1): abre la tira.
  Iterable<InteractOffer> interactOffers() sync* {
    final r = rackAt;
    if (r == null) return;
    yield InteractOffer(
      key: const ('armero', 0),
      point: r + r.normalized() * 0.35,
      radius: 0.45,
      reach: reach,
      label: 'E  Elegir estilo',
      name: 'Armero',
      act: () {
        choosing.value = !choosing.value;
        return true;
      },
    );
  }

  /// Para la brújula (el radar): el claro mientras dura el circuito
  /// (`tutorial_combate.md` §2.1), con su distancia en el borde si está
  /// lejos. Id −2: su color propio.
  List<({int id, String name, vm.Vector3 at})> radarBlips() {
    final r = rackAt;
    if (r == null || !guide.inCourse) return const [];
    return [(id: radarId, name: 'Claro de práctica', at: r)];
  }

  static const radarId = -2;

  /// Una marca en pantalla sobre el armero mientras toca elegir estilo
  /// (§2.1): adentro del claro la brújula ya no guía.
  List<({vm.Vector3 at, String name, double far})> tags() {
    final r = rackAt, me = _me;
    if (r == null || me == null || !guide.inCourse) return const [];
    if (guide.course.step != CourseStep.pick) return const [];
    final d = me.distanceTo(r);
    if (d > 60) return const [];
    return [
      (
        at: r + r.normalized() * 1.1,
        name: '⟡ Armero · E elegir estilo',
        far: (d / 60).clamp(0.0, 1.0),
      ),
    ];
  }

  /// Esc cierra la tira.
  bool close() {
    if (!choosing.value) return false;
    choosing.value = false;
    return true;
  }

  /// 1–4 en la tira ([index] 0–3; −1 si no es un número): toma ese
  /// estilo. true si la tecla era de la tira.
  bool choose(int index) {
    if (!choosing.value || index < 0) return false;
    if (index >= CourseStyle.values.length) return true;
    final s = CourseStyle.values[index];
    final c = guide.course;
    if (c.style == s) {
      camp.say('Ya llevas ${s.label.toLowerCase()}');
      return true;
    }
    final r = c.pick(s);
    if (r == null) {
      camp.say('Ya usaste tu cambio · los otros estilos se fabrican');
      return true;
    }
    final inv = camp.inventory;
    final take = r.take;
    if (take != null) inv.remove(take.itemId, 1);
    inv.add(s.itemId, 1);
    if (s == CourseStyle.bow) inv.add(CombatItems.flecha, 20);
    camp.say(take == null
        ? 'Tomaste ${s.label.toLowerCase()}'
        : 'Cambiaste a ${s.label.toLowerCase()}');
    choosing.value = false;
    guide.courseChanged();
    return true;
  }

  void _tick() {
    if (choosing.value && !_nearRackWide) choosing.value = false;
    final seed = game.planetSeed;
    if (seed != _seed) {
      // Otro mundo (o ninguno): se quita el claro y se busca de nuevo.
      _seed = seed;
      _place(null);
    }
    if (_layout != null || seed == null) return;
    // Del terreno y la semilla, el mismo que despeja la escenografía
    // (también en `--prueba`: queda a 12–24 u del inicio).
    _place(PracticeSite.of(game.flightWorld.sampler));
  }

  bool get _nearRackWide {
    final r = rackAt, me = _me;
    return r != null && me != null && me.distanceTo(r) < closeAt;
  }

  /// Pone (o quita) las piezas, cada una con los pies en el suelo.
  void _place(ClearingLayout? l) {
    _layout = l;
    if (l == null) {
      combat.clearing(null);
      combat.view.rack(null);
      return;
    }
    vm.Vector3 ground(vm.Vector3 p) {
      final d = p.normalized();
      return d * game.flightWorld.surfaceRadius(d);
    }

    combat.clearing((
      dummyA: ground(l.dummyA),
      dummyB: ground(l.dummyB),
      arm: ground(l.armDummy),
      target: ground(l.target),
      facing: l.forward,
    ));
    combat.view.rack(ground(l.rack), facing: l.forward);
  }

  void dispose() {
    _timer?.cancel();
    choosing.dispose();
  }
}
