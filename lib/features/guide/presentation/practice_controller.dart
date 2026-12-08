import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../coop/domain/radar.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/inventory.dart';
import '../../world/presentation/world_game.dart';
import '../data/practice_site.dart';
import '../domain/combat_course.dart';
import '../domain/practice_clearing.dart';
import 'guide_controller.dart';
import 'practice_marks.dart';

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

  /// Las piezas con los pies en el suelo (para las marcas).
  ({
    vm.Vector3 rack,
    vm.Vector3 dummyA,
    vm.Vector3 dummyB,
    vm.Vector3 arm,
    vm.Vector3 target,
  })? _pieces;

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

  /// Las metas ◇ en pantalla sobre la pieza del subpaso (§2.1): el
  /// armero hasta que eliges estilo, el muñeco para pegar, el de brazo
  /// para esquivar y defenderte, la diana con arco o bastón. Siempre a la
  /// vista ([PracticeMarks]), a cualquier distancia, con los metros que
  /// faltan; adentro del claro la brújula ya no guía, esta marca sí.
  List<PracticeGoal> goals() {
    final s = game.localState;
    final me = s.mounted ? s.bird.body.position : s.rider.position;
    final p = _pieces;
    if (p == null || !guide.inCourse) return const [];
    final c = guide.course;
    final melee = c.style?.melee ?? true;
    final List<(vm.Vector3, String, double)> marks = switch (c.step) {
      CourseStep.pick => [(p.rack, 'Armero · E elegir estilo', rackTop)],
      CourseStep.attack => melee
          ? [(_nearer(me, p.dummyA, p.dummyB), 'Muñeco · clic, clic, clic', dummyTop)]
          : [(p.target, 'Diana · 3 aciertos', targetTop)],
      CourseStep.heavy => melee
          ? [(_nearer(me, p.dummyA, p.dummyB), 'Muñeco · mantén clic y suelta', dummyTop)]
          : [(p.target, 'Diana · carga a tope', targetTop)],
      CourseStep.dodge => [(p.arm, 'Muñeco de brazo · Ctrl esquiva', dummyTop)],
      CourseStep.defend => switch (c.style) {
          CourseStyle.bow => [
              (p.target, 'Diana · desde 8 u', targetTop),
              (p.arm, 'Muñeco de brazo · Ctrl esquiva', dummyTop),
            ],
          CourseStyle.staff => [
              (p.target, 'Diana · 2 hechizos cargados', targetTop),
              (p.arm, 'Muñeco de brazo · clic derecho Barrera', dummyTop),
            ],
          _ => [(p.arm, 'Muñeco de brazo · clic derecho bloquea', dummyTop)],
        },
      CourseStep.bars => const [],
    };
    return [
      for (final (at, name, top) in marks)
        (
          at: at + at.normalized() * top,
          name: name,
          meters: me.distanceTo(at) * Radar.metersPerUnit,
        ),
    ];
  }

  /// Cuánto sobre los pies de cada pieza flota su marca (u): sobre el
  /// toldo del armero, la cabeza del muñeco y el disco de la diana.
  static const rackTop = 1.35, dummyTop = 0.95, targetTop = 1.0;

  /// Hacia dónde mira el viajero nuevo al aparecer (§2.1): al armero,
  /// mientras el circuito no termine (null: como siempre).
  vm.Vector3? spawnLookAt() {
    if (!guide.course.active || game.planetSeed == null) return null;
    return PracticeSite.of(game.flightWorld.sampler).rack;
  }

  static vm.Vector3 _nearer(vm.Vector3 me, vm.Vector3 a, vm.Vector3 b) =>
      me.distanceTo(a) <= me.distanceTo(b) ? a : b;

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
    // A la barra y a la mano (§5): con la barra llena, toma el lugar de
    // otra arma de pelea (la espada del kit) o, si no hay, de lo que
    // llevas en la mano.
    final slot = inv.bringToBar(s.itemId, swapWith: () {
      for (var i = 0; i < Inventory.hotbarSize; i++) {
        if (_weaponIds.contains(inv.slots[i]?.id)) return i;
      }
      return camp.selected.value;
    });
    if (slot != null) camp.select(slot);
    camp.say(take == null
        ? 'Tomaste ${s.label.toLowerCase()}'
        : 'Cambiaste a ${s.label.toLowerCase()}');
    choosing.value = false;
    guide.courseChanged();
    return true;
  }

  /// Las armas de pelea que el estilo elegido puede desplazar de la
  /// barra.
  static final _weaponIds = {
    CombatItems.espada,
    CombatItems.lanza,
    CombatItems.maza,
    for (final s in CourseStyle.values) s.itemId,
  };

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
    _pieces = null;
    if (l == null) {
      combat.clearing(null);
      combat.view.rack(null);
      return;
    }
    vm.Vector3 ground(vm.Vector3 p) {
      final d = p.normalized();
      return d * game.flightWorld.surfaceRadius(d);
    }

    final p = (
      rack: ground(l.rack),
      dummyA: ground(l.dummyA),
      dummyB: ground(l.dummyB),
      arm: ground(l.armDummy),
      target: ground(l.target),
    );
    _pieces = p;
    combat.clearing((
      dummyA: p.dummyA,
      dummyB: p.dummyB,
      arm: p.arm,
      target: p.target,
      facing: l.forward,
    ));
    combat.view.rack(p.rack, facing: l.forward);
  }

  void dispose() {
    _timer?.cancel();
    choosing.dispose();
  }
}
