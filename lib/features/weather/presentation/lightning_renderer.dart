import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../domain/lightning.dart';

/// Dibuja el último rayo (`clima.md` §10.4): una cinta en zigzag con dos
/// ramas, de la base de las nubes al suelo, que mira a la cámara. Se arma
/// una malla por rayo (cada varios segundos) y se dibuja mientras
/// destella. Una llamada de dibujo; sin rayo, nada.
class LightningRenderer {
  LightningRenderer._(this._material, this.root);

  static Future<LightningRenderer> create() async {
    final material = await loadFmatMaterial('assets/materials/lightning.fmat');
    final node = Node(name: 'lightning')
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    final r = LightningRenderer._(material, node);
    // Una malla de muestra para precompilar el material en la carga.
    node.mesh = r._mesh(vm.Vector3(0, -1, 0), vm.Vector3(0, 1, 0),
        vm.Vector3(0, 0, 5), 1, 0.1);
    return r;
  }

  final PreprocessedMaterial _material;
  final Node root;
  LightningStrike? _strike;

  /// Empieza a dibujar [s]: baja desde [top] (u sobre el mar en la base
  /// de las nubes) hasta el suelo, visto desde [camera].
  void show(LightningStrike s, double seaRadius, double top,
      vm.Vector3 camera) {
    _strike = s;
    final up = s.ground.normalized();
    final from = up * (seaRadius + top);
    // Un poco bajo el mar: el terreno lo tapa donde toca tierra.
    final to = up * (seaRadius - 4);
    final dist = (s.ground - camera).length;
    root.mesh = _mesh(from, to, camera, s.seed, math.max(0.6, dist * 0.0028));
    root.visible = true;
  }

  /// Destello del rayo al tiempo [t] (lo apaga al terminar).
  void update(double t) {
    final s = _strike;
    if (s == null) return;
    final age = t - s.time;
    if (age < 0 || age > LightningField.flashTime) {
      root.visible = false;
      _strike = null;
      return;
    }
    final k = age / LightningField.flashTime;
    final glow = math.exp(-k * 4) *
        (0.5 + 0.5 * math.cos(k * math.pi * (5 + (s.seed % 3))).abs());
    _material.parameters
        .setVec4('glow', vm.Vector4(0.78, 0.86, 1.0, glow.clamp(0.0, 1.0)));
  }

  /// La cinta: un tronco de [_segments] tramos con desvíos al azar (cada
  /// vez más chicos, como un rayo de verdad) y dos ramas.
  Mesh _mesh(vm.Vector3 from, vm.Vector3 to, vm.Vector3 camera, int seed,
      double width) {
    final rnd = math.Random(seed);
    final trunk = _jagged(from, to, rnd, 0.06);
    final lines = <(List<vm.Vector3>, double, double)>[(trunk, width, 1.0)];
    for (var b = 0; b < 2; b++) {
      final i = 4 + rnd.nextInt(trunk.length ~/ 2);
      final start = trunk[i];
      final down = (to - from)..normalize();
      final side = _perp(down, rnd);
      final len = (to - from).length * (0.18 + 0.15 * rnd.nextDouble());
      final end = start + (down * 0.7 + side * 0.7).normalized() * len;
      lines.add((_jagged(start, end, rnd, 0.1), width * 0.55, 0.55));
    }
    var count = 0;
    for (final l in lines) {
      count += l.$1.length * 2;
    }
    final positions = Float32List(count * 3);
    final normals = Float32List(count * 3);
    final colors = Float32List(count * 4);
    final indices = <int>[];
    var v = 0;
    for (final (pts, w, power) in lines) {
      final first = v;
      for (var i = 0; i < pts.length; i++) {
        final p = pts[i];
        final dir = (i + 1 < pts.length ? pts[i + 1] - p : p - pts[i - 1])
          ..normalize();
        final across = dir.cross(camera - p);
        if (across.length2 < 1e-9) across.setValues(1, 0, 0);
        across.normalize();
        // Se afina hacia la punta.
        final taper = 1 - 0.6 * i / (pts.length - 1);
        for (var side = -1; side <= 1; side += 2) {
          final q = p + across * (side * w * taper);
          positions
            ..[v * 3] = q.x
            ..[v * 3 + 1] = q.y
            ..[v * 3 + 2] = q.z;
          normals[v * 3 + 1] = 1;
          colors
            ..[v * 4] = side.toDouble()
            ..[v * 4 + 1] = power
            ..[v * 4 + 3] = 1;
          v++;
        }
        if (i + 1 < pts.length) {
          final b = first + i * 2;
          indices.addAll([b, b + 1, b + 2, b + 1, b + 3, b + 2]);
        }
      }
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: Uint32List.fromList(indices),
    );
    return Mesh(MeshGeometry.fromMeshData(data), _material);
  }

  static const _segments = 24;

  /// Puntos de [a] a [b] con desvíos laterales de hasta [rough] × largo.
  static List<vm.Vector3> _jagged(
      vm.Vector3 a, vm.Vector3 b, math.Random rnd, double rough) {
    final dir = b - a;
    final len = dir.length;
    final down = dir / len;
    final pts = <vm.Vector3>[];
    final offset = vm.Vector3.zero();
    for (var i = 0; i <= _segments; i++) {
      final k = i / _segments;
      if (i > 0 && i < _segments) {
        offset.add(_perp(down, rnd) * (len * rough * 0.35 * rnd.nextDouble()));
        // Vuelve al eje hacia las puntas (nace en la nube, toca el suelo).
        offset.scale(1 - 0.25 * k * k);
      } else {
        offset.setZero();
      }
      pts.add(a + down * (len * k) + offset);
    }
    return pts;
  }

  static vm.Vector3 _perp(vm.Vector3 axis, math.Random rnd) {
    final r = vm.Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
        rnd.nextDouble() - 0.5);
    return (r - axis * r.dot(axis))..normalize();
  }
}
