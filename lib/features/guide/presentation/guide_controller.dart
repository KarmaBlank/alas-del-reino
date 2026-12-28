import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/guide_store.dart';
import '../domain/combat_course.dart';
import '../domain/first_tips.dart';
import '../domain/guide.dart';

/// Qué ve la tarjeta: el paso (o null si no hay que mostrar nada).
typedef GuideView = ({
  int number,
  int total,
  String title,
  String body,
  String keys,
  bool done,
  // Encabezado propio (el circuito de combate); null: «Primeros pasos».
  String? header,
  // El contador del paso (el circuito: «Diana 1/3 · Esquiva 0/1»); se ve
  // aunque la tarjeta esté plegada.
  String? progress,
});

/// Revisa la guía 4 veces por segundo (`guia.md` §3) y guarda el avance.
/// El juego entra por funciones, para no depender de cada controlador.
class GuideController {
  GuideController({
    required this.riderPosition,
    required this.snapshot,
    required this.facts,
  }) {
    // Partida nueva: primero el mensaje de inicio (`loop_criaturas.md`
    // §3), 12 s o hasta que camines.
    if (_guide.index == 0 && !_guide.hidden) _welcomeFor = welcomeTime;
    live = this;
    _publish();
    _timer = Timer.periodic(const Duration(milliseconds: 250), (_) => _tick());
  }

  /// Dónde está el viajero a pie (null: montado o sin mundo).
  final vm.Vector3? Function() riderPosition;

  /// El resto de lo que cuenta para los pasos (inventario).
  final GuideSnapshot Function(double walked) snapshot;

  /// Lo que miran los avisos de primera vez (null: aún no hay partida).
  final TipFacts? Function() facts;

  final Guide _guide = GuideStore.load();
  final ValueNotifier<GuideView?> view = ValueNotifier(null);
  final ValueNotifier<bool> controlsOpen = ValueNotifier(false);

  Timer? _timer;
  final vm.Vector3 _last = vm.Vector3.zero();
  bool _hasLast = false;
  double _walked = 0;
  double _doneFor = 0;

  /// Cuánto le queda al mensaje de inicio (`loop_criaturas.md` §3).
  double _welcomeFor = 0;
  static const welcomeTime = 12.0;

  /// El aviso del circuito (terminado o saltado) y cuánto le queda.
  CourseCard? _note;
  double _noteFor = 0;

  bool get hidden => _guide.hidden;

  /// Ya terminó el inicio y no hay tarjeta: las pistas del Códice toman su
  /// lugar (`codice_v2.md` §3).
  bool get idle => _guide.finished && !_guide.hidden && view.value == null;

  /// Aún está en los pasos del inicio.
  bool get starting => !_guide.finished;

  /// El circuito de combate (`tutorial_combate.md`): el armero y el claro
  /// le cuentan lo que haces.
  CombatCourse get course => _guide.course;

  /// Se está en el circuito (en el claro y sin terminarlo).
  bool get inCourse => _guide.inCourse;

  /// El claro dice a cuánto está el armero.
  void approachClearing(double? distance) {
    if (_guide.approach(distance)) _publish();
  }

  /// Ya se avisó que el circuito terminó.
  late bool _courseTold = course.over;

  /// Resaltar las barras de vida, estamina y maná (último subpaso, §4).
  final ValueNotifier<bool> highlightBars = ValueNotifier(false);

  void toggleHidden() {
    // Durante el circuito, F2 lo salta y lo dice (§6).
    if (_guide.inCourse) {
      course.skip();
      _showNote((
        title: 'Circuito saltado',
        body: 'El claro sigue ahí.',
        keys: '',
      ), 3);
      _courseTold = true;
      GuideStore.save(_guide);
      _publish();
      return;
    }
    _guide.hidden = !_guide.hidden;
    GuideStore.save(_guide);
    _publish();
  }

  /// El de la partida (para las fotos con `--prueba`).
  static GuideController? live;

  /// Para las fotos (`--prueba`): la guía en el circuito, en el paso
  /// [step] con [style].
  void photoCourse(CourseStep step, CourseStyle style) {
    _guide
      ..nearClearing = true
      ..hidden = false;
    _welcomeFor = 0;
    _guide.course
      ..done = false
      ..skipped = false
      ..legacy = false
      ..style = style
      ..step = step;
    _publish();
  }

  /// El circuito avanzó (o se eligió arma): guardar y mostrar. Si
  /// terminó, el aviso de §4 durante 6 s.
  void courseChanged() {
    if (course.done && !_courseTold) {
      _courseTold = true;
      _showNote((
        title: '¡Listo para pelear!',
        body: 'Los otros estilos se fabrican en la mesa.',
        keys: '',
      ), 6);
    }
    _guide.update(_snap());
    GuideStore.save(_guide);
    _publish();
  }

  void _showNote(CourseCard c, double seconds) {
    _note = c;
    _noteFor = seconds;
  }

  GuideSnapshot _snap() => snapshot(_walked);

  void toggleControls() => controlsOpen.value = !controlsOpen.value;

  bool closeControls() {
    if (!controlsOpen.value) return false;
    controlsOpen.value = false;
    return true;
  }

  void _tick() {
    const dt = 0.25;
    // Cargando el mundo o en la pantalla de inicio nada corre: la
    // bienvenida gastaba sus 12 s detrás de la carga.
    final f = facts();
    if (f == null) return;
    final p = riderPosition();
    if (p != null && p.x.isFinite && p.y.isFinite && p.z.isFinite) {
      if (_hasLast) {
        final d = p.distanceTo(_last);
        // Un salto grande es reaparecer o viajar, no caminar.
        if (d < 5) _walked += d;
      }
      _last.setFrom(p);
      _hasLast = true;
    } else {
      _hasLast = false;
    }

    if (_noteFor > 0) {
      _noteFor -= dt;
      if (_noteFor <= 0) {
        _note = null;
        _publish();
      }
    }
    if (_guide.inCourse && course.tick(dt)) courseChanged();
    final bars = _guide.inCourse && course.step == CourseStep.bars;
    if (highlightBars.value != bars) highlightBars.value = bars;
    if (_welcomeFor > 0) {
      _welcomeFor -= dt;
      if (_walked > 2) _welcomeFor = 0;
      if (_welcomeFor <= 0) _publish();
    }
    if (_doneFor > 0) {
      _doneFor -= dt;
      if (_doneFor <= 0) _publish();
    } else if (!_guide.finished && _guide.update(_snap())) {
      GuideStore.save(_guide);
      if (_guide.finished) _doneFor = doneTime;
      _publish();
    }
    // Los avisos de primera vez, cuando no hay otra tarjeta en su lugar.
    if (_guide.tips.update(
          f,
          dt,
          blocked:
              _welcomeFor > 0 || _doneFor > 0 || _note != null || inCourse,
          silent: _guide.hidden,
        )) {
      GuideStore.save(_guide);
      _publish();
    }
  }

  /// Cuánto se ve el cierre del inicio (s).
  static const doneTime = 8.0;

  void _publish() {
    final n = _guide.steps.length;
    final note = _note;
    if (note != null) {
      view.value = (
        number: 0,
        total: 0,
        title: note.title,
        body: note.body,
        keys: note.keys,
        done: true,
        header: 'Combate',
        progress: null,
      );
    } else if (_guide.hidden) {
      view.value = null;
    } else if (_welcomeFor > 0) {
      view.value = (
        number: 0,
        total: n,
        title: 'Este mundo es tuyo. Explora libremente.',
        body: 'Tres cosas rápidas para empezar. Lo demás te lo explico '
            'cuando lo hagas por primera vez.',
        keys: 'WASD caminar · ratón mirar · F1 controles',
        done: true,
        header: 'Worldloom',
        progress: null,
      );
    } else if (_doneFor > 0) {
      view.value = (
        number: n,
        total: n,
        title: '¡Listo! Lo demás te lo explico cuando lo hagas',
        body:
            'Tu meta es llenar el Códice: encuentra las criaturas de este '
            'mundo y dómalas. Consigue mejores herramientas y haz tu base.',
        keys: 'J Códice · F1 todos los controles',
        done: true,
        header: null,
        progress: null,
      );
    } else {
      final s = _guide.current;
      if (_guide.inCourse) {
        final c = course.card();
        view.value = (
          number: 0,
          total: n,
          title: c.title,
          body: c.body,
          keys: c.keys,
          done: false,
          header: 'Combate · ${course.step.index + 1} de '
              '${CourseStep.values.length}',
          progress: course.progress(),
        );
        return;
      }
      if (_guide.tips.current case final t?) {
        view.value = (
          number: 0,
          total: 0,
          title: t.title,
          body: t.body,
          keys: t.keys,
          done: true,
          header: 'Primera vez',
          progress: null,
        );
        return;
      }
      view.value = s == null
          ? null
          : (
              number: _guide.index + 1,
              total: n,
              title: s.title,
              body: s.body,
              keys: s.keys,
              done: false,
              header: null,
              progress: null,
            );
    }
  }

  void dispose() {
    if (identical(live, this)) live = null;
    _timer?.cancel();
    view.dispose();
    controlsOpen.dispose();
    highlightBars.dispose();
  }
}
