import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/pour_arc.dart';

/// Un chorro del balde que se está viendo (`water.md` §12.12).
class _Stream {
  _Stream(this.land, this.up, this.fall, this.mouth, this.r0, this.onLand);
  final vm.Vector3 land, up;
  final double fall, r0;

  /// Se llama una vez, cuando la punta toca el suelo (ahí se moja).
  void Function()? onLand;

  /// La boca de ahora (la sigue mientras sale agua; después queda).
  vm.Vector3 mouth;
  double t = 0;
  final Node node = Node(name: 'chorro-balde')
    ..shadowCastingMode = ShadowCastingMode.off;
}

/// Los chorros del balde: un tubo de agua de la boca al suelo que sale,
/// cae y se corta por arriba (la cola cae detrás). Usa el material del
/// agua de celdas como cascada (espuma en rayas que bajan). Unos 60
/// vértices por chorro, rehechos solo mientras se ve (< 1 s).
class PourStreams {
  PourStreams(this.root);

  final Node root;
  final List<_Stream> _live = [];

  /// Cuántos chorros se ven (pruebas y fotos).
  int get count => _live.length;

  static const _rings = 12, _sides = 6;

  /// Echa un chorro de [mouth] (boca de radio [mouthRadius]) a [land]
  /// (arriba [up]); [onLand] se llama cuando el agua toca el suelo (ahí
  /// se moja). Devuelve cuánto tarda en llegar (s).
  double start(vm.Vector3 mouth, double mouthRadius, vm.Vector3 land,
      vm.Vector3 up, {void Function()? onLand}) {
    final drop = (mouth - land).dot(up.normalized());
    final fall = PourArc.fallTime(drop);
    final s = _Stream(land.clone(), up.normalized(), fall, mouth.clone(),
        mouthRadius, onLand);
    s.node.position = s.land.clone();
    _live.add(s);
    root.add(s.node);
    return PourArc.landAt(fall);
  }

  /// Avanza los chorros; [mouth] da dónde está la boca ahora (null: queda
  /// la de antes). [splash] se llama mientras el chorro pega en el suelo.
  /// Con [hold] (fotos) el chorro se queda a media caída.
  void step(double dt, Material material,
      {vm.Vector3? Function()? mouth,
      void Function(vm.Vector3 at)? splash,
      bool hold = false}) {
    for (final s in _live.toList()) {
      final stop = PourArc.heldAt(s.fall);
      s.t = hold && s.t <= stop ? math.min(stop, s.t + dt) : s.t + dt;
      if (s.t >= PourArc.endAt(s.fall)) {
        root.remove(s.node);
        _live.remove(s);
        continue;
      }
      final (tail, head) = PourArc.span(s.t, s.fall);
      if (tail <= 0) {
        final m = mouth?.call();
        if (m != null) s.mouth = m;
      }
      if (head >= 1) {
        final land = s.onLand;
        s.onLand = null;
        land?.call();
        if (tail < 1) splash?.call(s.land);
      }
      if (head - tail < 1e-3) {
        s.node.mesh = null;
        continue;
      }
      s.node.mesh = Mesh(_tube(s, tail, head), material);
    }
  }

  void dispose() {
    for (final s in _live) {
      root.remove(s.node);
    }
    _live.clear();
  }

  /// El tubo de [tail] a [head] (relativo a donde cae). Color de vértice
  /// como el agua de celdas: corriente hacia abajo y alfa 0 (cascada).
  Geometry _tube(_Stream s, double tail, double head) {
    const n = _rings * _sides;
    final pos = Float32List(n * 3), nor = Float32List(n * 3);
    final col = Float32List(n * 4);
    final idx = Uint32List((_rings - 1) * _sides * 6);
    final down = -s.up * 0.5;
    var prev = PourArc.point(s.mouth, s.land, s.up, tail);
    for (var r = 0; r < _rings; r++) {
      final f = tail + (head - tail) * r / (_rings - 1);
      final p = PourArc.point(s.mouth, s.land, s.up, f);
      final nx = PourArc.point(
          s.mouth, s.land, s.up, math.min(1.0, f + 0.02));
      var dir = r == 0 ? nx - p : p - prev;
      if (dir.length2 < 1e-10) dir = -s.up;
      dir.normalize();
      prev = p;
      var a = dir.cross(s.up);
      if (a.length2 < 1e-8) a = dir.cross(vm.Vector3(1, 0, 0));
      a.normalize();
      final b = dir.cross(a)..normalize();
      // Las puntas se afinan: no termina en un corte plano.
      final ends = math.min(1.0, math.min(r, _rings - 1 - r) / 2 + 0.25);
      final rad = PourArc.radius(f, s.r0) * ends;
      for (var k = 0; k < _sides; k++) {
        final ang = 2 * math.pi * k / _sides;
        final o = a * math.cos(ang) + b * math.sin(ang);
        final i = r * _sides + k;
        // Relativo al nodo (en el suelo): sin el temblor de float32 lejos
        // del centro del planeta.
        final v = p + o * rad - s.land;
        pos
          ..[i * 3] = v.x
          ..[i * 3 + 1] = v.y
          ..[i * 3 + 2] = v.z;
        nor
          ..[i * 3] = o.x
          ..[i * 3 + 1] = o.y
          ..[i * 3 + 2] = o.z;
        col
          ..[i * 4] = down.x + 0.5
          ..[i * 4 + 1] = down.y + 0.5
          ..[i * 4 + 2] = down.z + 0.5
          ..[i * 4 + 3] = 0;
      }
    }
    var w = 0;
    for (var r = 0; r < _rings - 1; r++) {
      for (var k = 0; k < _sides; k++) {
        final a = r * _sides + k, b = r * _sides + (k + 1) % _sides;
        final c = a + _sides, d = b + _sides;
        idx
          ..[w++] = a
          ..[w++] = c
          ..[w++] = b
          ..[w++] = b
          ..[w++] = c
          ..[w++] = d;
      }
    }
    return MeshGeometry.fromArrays(
      positions: pos,
      normals: nor,
      colors: col,
      indices: idx,
      retainCpuData: false,
    );
  }
}
