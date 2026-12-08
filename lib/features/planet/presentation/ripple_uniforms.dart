import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/water_ripples.dart';

/// Los anillos de [WaterRipples] (`water.md` §11) para los materiales de
/// agua que no son el mar: los lagos de montaña (`lake.fmat`) y el agua de
/// celdas (`liquid.fmat`). Mismos uniformes que `water.fmat`
/// (`ripple0..23`, `ripple_str0..5`). Se arman una vez por cuadro y se
/// copian a cada material solo si cambiaron.
class RippleUniforms {
  final List<vm.Vector4> rings = List.generate(
      WaterRipples.capacity, (_) => vm.Vector4(0, 0, 0, -1));
  final List<double> strengths = List.filled(WaterRipples.capacity, 0);
  final List<vm.Vector4> _str = List.generate(
      WaterRipples.capacity ~/ 4, (_) => vm.Vector4.zero());

  /// Sube cada vez que cambian.
  int version = 0;
  bool _had = false;
  final Expando<int> _applied = Expando();

  /// Toma los anillos de [ripples] al tiempo [time] (sin anillos ni recién
  /// apagados, no hace nada).
  void update(WaterRipples ripples, double time) {
    final any = ripples.active.isNotEmpty;
    if (!any && !_had) return;
    _had = any;
    ripples.pack(time, rings, strengths);
    for (var k = 0; k < _str.length; k++) {
      _str[k].setValues(strengths[4 * k], strengths[4 * k + 1],
          strengths[4 * k + 2], strengths[4 * k + 3]);
    }
    version++;
  }

  /// Copia los anillos a [m] si cambiaron desde la última vez.
  void applyTo(PreprocessedMaterial m) {
    if (_applied[m] == version) return;
    _applied[m] = version;
    final p = m.parameters;
    for (var i = 0; i < rings.length; i++) {
      p.setVec4('ripple$i', rings[i]);
    }
    for (var k = 0; k < _str.length; k++) {
      p.setVec4('ripple_str$k', _str[k]);
    }
  }
}
