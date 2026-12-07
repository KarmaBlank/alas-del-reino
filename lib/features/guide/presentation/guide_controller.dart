import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/guide_store.dart';
import '../domain/guide.dart';

/// Qué ve la tarjeta: el paso (o null si no hay que mostrar nada).
typedef GuideView = ({
  int number,
  int total,
  String title,
  String body,
  String keys,
  bool done,
});

/// Revisa la guía 4 veces por segundo (`guia.md` §3) y guarda el avance.
/// El juego entra por funciones, para no depender de cada controlador.
class GuideController {
  GuideController({
    required this.riderPosition,
    required this.flying,
    required this.snapshot,
    this.ridingCreature,
  }) {
    _publish();
    _timer = Timer.periodic(const Duration(milliseconds: 250), (_) => _tick());
  }

  /// Dónde está el viajero a pie (null: montado o sin mundo).
  final vm.Vector3? Function() riderPosition;

  /// Si va montado en el ave y en el aire.
  final bool Function() flying;

  /// Si va montado en una criatura (no el ave).
  final bool Function()? ridingCreature;

  /// El resto de lo que cuenta (plumas, inventario, Códice, bases).
  final GuideSnapshot Function(double walked, double flown) snapshot;

  final Guide _guide = GuideStore.load();
  final ValueNotifier<GuideView?> view = ValueNotifier(null);
  final ValueNotifier<bool> controlsOpen = ValueNotifier(false);

  Timer? _timer;
  final vm.Vector3 _last = vm.Vector3.zero();
  bool _hasLast = false;
  double _walked = 0, _flown = 0, _ridden = 0;
  double _doneFor = 0;

  bool get hidden => _guide.hidden;

  void toggleHidden() {
    _guide.hidden = !_guide.hidden;
    GuideStore.save(_guide);
    _publish();
  }

  void toggleControls() => controlsOpen.value = !controlsOpen.value;

  bool closeControls() {
    if (!controlsOpen.value) return false;
    controlsOpen.value = false;
    return true;
  }

  void _tick() {
    const dt = 0.25;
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
    if (flying()) _flown += dt;
    if (ridingCreature?.call() ?? false) _ridden += dt;

    if (_doneFor > 0) {
      _doneFor -= dt;
      if (_doneFor <= 0) _publish();
      return;
    }
    if (_guide.finished) return;
    if (_guide.update(snapshot(_walked, _flown).withRidden(_ridden))) {
      GuideStore.save(_guide);
      if (_guide.finished) _doneFor = 6;
      _publish();
    }
  }

  void _publish() {
    final n = _guide.steps.length;
    if (_guide.hidden) {
      view.value = null;
    } else if (_doneFor > 0) {
      view.value = (
        number: n,
        total: n,
        title: '¡Listo! Ya sabes lo básico',
        body:
            'Explora, completa el Códice y despierta santuarios. '
            'F1: todos los controles.',
        keys: '',
        done: true,
      );
    } else {
      final s = _guide.current;
      view.value = s == null
          ? null
          : (
              number: _guide.index + 1,
              total: n,
              title: s.title,
              body: s.body,
              keys: s.keys,
              done: false,
            );
    }
  }

  void dispose() {
    _timer?.cancel();
    view.dispose();
    controlsOpen.dispose();
  }
}
