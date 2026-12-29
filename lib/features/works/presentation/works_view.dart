import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../energy/presentation/energy_view.dart';
import '../../wildlife/presentation/wild_view.dart';

/// Los hilos del cielo y la luz del corazón (`obras_grandes.md` §6).
class WorksView {
  WorksView(this.scene) {
    final (tube, bead) = EnergyView.glowParts();
    _threads = tube;
    _beads = bead;
    scene
      ..add(_threads.node)
      ..add(_beads.node);
  }

  final Scene scene;
  late final PartBatch _threads, _beads;

  static const height = 3000.0, _gold = 0xffb648, _white = 0xfff3d0;

  void begin() {
    _threads.begin();
    _beads.begin();
  }

  double _wide(vm.Vector3 p, vm.Vector3 eye, double least) =>
      math.max(least, 0.0032 * p.distanceTo(eye));

  /// El hilo que sube al cielo, crecido [k] (0–1), con cuentas que suben.
  void beam(vm.Vector3 tip, vm.Vector3 up, vm.Vector3 eye, double k,
      double clock) {
    if (k <= 0) return;
    const n = 14;
    // Tramos cada vez más largos: cerca se cuida el ancho.
    double h(int i) => height * k * math.pow(i / n, 2.4);
    for (var i = 0; i < n; i++) {
      final a = tip + up * h(i), b = tip + up * h(i + 1);
      final thin = 1 - 0.75 * (i + 0.5) / n;
      _threads.stretch(a, b, _wide((a + b) * 0.5, eye, 0.09) * thin, _gold);
    }
    for (var i = 0; i < 10; i++) {
      final t = (clock * 0.05 + i / 10) % 1.0;
      final p = tip + up * (height * k * 0.25 * t * t);
      final edge = math.min(1.0, math.min(t, 1 - t) * 8);
      final r = _wide(p, eye, 0.13) * 1.5 * edge;
      if (r < 0.002) continue;
      _beads.stretch(p - up * (r * 2), p + up * (r * 2), r, _white);
    }
  }

  /// Un arco de luz entre dos torres, crecido [k] desde [a].
  void arc(vm.Vector3 a, vm.Vector3 b, vm.Vector3 eye, double k) {
    const n = 24;
    final ra = a.length, rb = b.length;
    final da = a / ra, db = b / rb;
    final w = math.acos(da.dot(db).clamp(-1.0, 1.0));
    if (w < 1e-6) return;
    vm.Vector3 at(double t) {
      final d = (da * math.sin((1 - t) * w) + db * math.sin(t * w))
        ..scale(1 / math.sin(w));
      return d * (ra + (rb - ra) * t + 900 * math.sin(math.pi * t));
    }

    var p = at(0);
    for (var i = 1; i <= n; i++) {
      final t = i / n;
      if (t > k + 1 / n) break;
      final q = at(math.min(t, k));
      _threads.stretch(p, q, _wide((p + q) * 0.5, eye, 0.05), _gold);
      p = q;
    }
  }

  /// La luz que late sobre la piedra del corazón.
  void heart(vm.Vector3 foot, vm.Vector3 up, double clock, double k) {
    final beat = 0.85 + 0.15 * math.sin(clock * 1.8);
    final p = foot + up * (1.22 + 0.03 * math.sin(clock * 0.9));
    final r = 0.12 * (0.75 + 0.45 * k) * beat;
    _beads.stretch(p - up * (r * 1.4), p + up * (r * 1.4), r, _gold);
  }

  void end() {
    _threads.end();
    _beads.end();
  }

  void dispose() => scene
    ..remove(_threads.node)
    ..remove(_beads.node);
}
