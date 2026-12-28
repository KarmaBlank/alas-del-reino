import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' show Size;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_horizon.dart';
import '../data/planet_flight_world.dart';

/// `ALAS_TAPADO=<archivo>` (`rendimiento.md` §10.11): cada 5 s, cuántos
/// dibujos de los que están en la vista quedan enteros detrás del terreno
/// (una loma). Solo cuenta: no cambia lo que se dibuja.
abstract final class HiddenCensus {
  static final String? _file = Platform.environment['ALAS_TAPADO'];
  static double _next = 20;
  static double _clock = 0;

  static void frame(
      Scene scene, PlanetFlightWorld world, double dt, String phase, String state) {
    final file = _file;
    if (file == null) return;
    _clock += dt;
    if (_clock < _next) return;
    _next = _clock + 5;
    final cam = scene.camera;
    if (cam == null) return;
    final eye = cam.position;
    final watch = Stopwatch()..start();
    // La altura de una celda de ~1 u se pregunta una sola vez.
    final heights = <(int, int, int), double>{};
    double ground(Vector3 p) {
      final d = p.normalized();
      final k = 0.5 * world.sampler.config.radius;
      return heights[(
        (d.x * k).round(),
        (d.y * k).round(),
        (d.z * k).round()
      )] ??= world.sampler.surfaceRadius(d.x, d.y, d.z);
    }

    // Si el terreno tapa el punto [p]: el rayo pasa medio metro por debajo
    // del suelo en algún lugar antes de llegar.
    bool blocked(Vector3 p) {
      final len = p.distanceTo(eye);
      if (len < 12) return false;
      final n = math.min(96, 8 + len ~/ 6);
      for (var i = 1; i < n; i++) {
        final t = i / n;
        final at = eye + (p - eye) * (t * t);
        if (at.distanceTo(p) < 3) break;
        if (ground(at) > at.length + 0.5) return true;
      }
      return false;
    }

    bool boxHidden(Aabb3 b, Matrix4 m) {
      for (var i = 0; i < 9; i++) {
        final p = i == 8
            ? b.center
            : Vector3(i & 1 == 0 ? b.min.x : b.max.x,
                i & 2 == 0 ? b.min.y : b.max.y, i & 4 == 0 ? b.min.z : b.max.z);
        if (!blocked(m.transformed3(p))) return false;
      }
      return true;
    }

    // Lo que atrapa el horizonte (§10.11) con el margen de estar quieto y de correr.
    final cfg = world.sampler.config;
    TerrainHorizon horizon(double slack) => TerrainHorizon.build(
          eye: eye,
          slack: slack,
          radius: cfg.radius,
          ground: (x, y, z) =>
              cfg.radius + world.sampler.elevation(x, y, z) * cfg.maxElevation);

    final tries = [horizon(0.6), horizon(1.2), horizon(4)];
    final caught = <String, List<int>>{};
    var branch = '';
    void tally(Aabb3 b, Matrix4 m) {
      final w = b.transformed(m, Aabb3());
      final c = caught[branch] ??= [0, 0, 0, 0];
      c[0]++;
      for (var i = 0; i < tries.length; i++) {
        if (tries[i].hides(
            w.min.x, w.min.y, w.min.z, w.max.x, w.max.y, w.max.z)) {
          c[i + 1]++;
        }
      }
    }

    // Por rama: dibujos en la vista, tapados, instancias y tapadas.
    final out = <String, List<int>>{};
    const size = Size(1920, 1080);
    void walk(Node n, List<int> into) {
      if (!n.visible) return;
      final mesh = n.mesh;
      final inst = n.getComponent<InstancedMeshComponent>()?.instancedMesh;
      if ((mesh != null || inst != null) && n.isVisibleTo(cam, size)) {
        final world = n.globalTransform;
        if (mesh != null) {
          final draws = mesh.primitives.length;
          into[0] += draws;
          // Con esqueleto, el nodo no dice dónde está: lo dicen los huesos.
          final bones = n.skin?.joints.nonNulls ?? const <Node>[];
          final b = mesh.localBounds;
          final hidden = bones.isNotEmpty
              ? bones.every((j) {
                  final at = j.globalTransform.getTranslation();
                  return blocked(at + at.normalized());
                })
              : b != null && boxHidden(b, world);
          if (hidden) {
            into[1] += draws;
            if (bones.isEmpty) tally(b!, world);
          }
        }
        if (inst != null) {
          into[0]++;
          final b = inst.geometry.localBounds;
          final f = cam.getFrustum(size);
          var seen = 0, hidden = 0;
          // ignore: invalid_use_of_internal_member
          final all = inst.instances;
          final step = math.max(1, all.length ~/ 250);
          for (var i = 0; b != null && i < all.length; i += step) {
            final m = world * all[i] as Matrix4;
            if (!f.intersectsWithAabb3(b.transformed(m, Aabb3()))) continue;
            seen++;
            if (boxHidden(b, m)) hidden++;
          }
          if (b != null && seen == hidden && seen > 0) {
            into[1]++;
            // ignore: invalid_use_of_internal_member
            if (inst.aggregateBounds case final a?) tally(a, world);
          }
          into[2] += seen * step;
          into[3] += hidden * step;
        }
      }
      for (final c in n.children) {
        walk(c, into);
      }
    }

    for (final top in scene.root.children) {
      branch = top.name;
      walk(top, out[top.name.isEmpty ? '(sin nombre)' : top.name] ??=
          [0, 0, 0, 0]);
    }
    final sum = [0, 0, 0, 0];
    for (final v in out.values) {
      for (var i = 0; i < 4; i++) {
        sum[i] += v[i];
      }
    }
    final above = eye.length - ground(eye);
    File(file).writeAsStringSync(
        '$phase alto=${above.toStringAsFixed(0)} total:${sum.join('/')} '
        '${out.entries.where((e) => e.value[0] > 0).map((e) => '${e.key}:${e.value.join('/')}').join(' ')} '
        '(${watch.elapsedMilliseconds} ms) horizonte=$state '
        '${caught.entries.map((e) => '${e.key}=${e.value.join('/')}').join(' ')}\n',
        mode: FileMode.append);
  }
}
