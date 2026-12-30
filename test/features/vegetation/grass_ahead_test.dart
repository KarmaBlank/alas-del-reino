import 'dart:math';
import 'dart:typed_data';

import 'package:alas_del_reino/core/workers/frame_helper.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_ahead.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_ring_store.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_data.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El ayudante da lo mismo que el hilo que dibuja (`rendimiento.md` §10.18).
void main() {
  final rnd = Random(9);
  // Sin compilar de antemano, la primera cuenta tarda más de lo que se espera.
  FrameLane.patienceUs = 5000000;
  GrassRingStore field(int n) {
    final store = GrassRingStore();
    for (var i = 0; i < n; i++) {
      final m = Matrix4.translationValues(
          rnd.nextDouble() * 60 - 30, 0, rnd.nextDouble() * 60 - 30);
      if (rnd.nextInt(3) == 0) m.scaleByVector3(Vector3(-1, 1, 1));
      store.add(
          i,
          Float32List.fromList(
              [for (var k = 0; k < grassTileFloats; k++) rnd.nextDouble()]),
          m.storage);
    }
    return store;
  }

  Float64List look(double turn, {double near = 0.1}) {
    final f = Frustum.matrix(makePerspectiveMatrix(1, 1.7, near, 500) *
        makeViewMatrix(Vector3.zero(), Vector3(cos(turn), 0, sin(turn)),
            Vector3(0, 1, 0)) as Matrix4);
    return Float64List.fromList([
      for (final p in [
        f.plane0, f.plane1, f.plane2, f.plane3, f.plane4, f.plane5, //
      ]) ...[...p.normal.storage, p.constant],
    ]);
  }

  void check(GrassRingStore store, GrassAhead ahead, Float64List planes) {
    final want = <int>[];
    store.visible(Float64List.sublistView(planes, 0, 16), want);
    expect(want, isNotEmpty);
    expect(ahead.slots, want);
    Float32List records(int flip) => Float32List.fromList([
          for (final s in want)
            if (store.flipped[s] == flip)
              ...store.records.sublist(s * 32, s * 32 + 32),
        ]);
    expect(ahead.front, records(0));
    expect(ahead.back, records(1));
  }

  test('las mismas teselas y los mismos registros, vista por vista', () async {
    await FrameHelper.shared.start();
    expect(FrameHelper.shared.ready, isTrue);
    final store = field(700);
    final ahead = GrassAhead(store);
    for (var k = 0; k < 40; k++) {
      final planes = look(k * 0.4);
      ahead.post(planes);
      // El plano cercano puede cambiar después: no cuenta.
      expect(ahead.take(look(k * 0.4, near: 0.3)), isTrue);
      check(store, ahead, planes);
    }
  });

  test('no sirve si la vista o la hierba cambiaron', () async {
    await FrameHelper.shared.start();
    final store = field(300);
    final ahead = GrassAhead(store);
    ahead.post(look(1));
    expect(ahead.take(look(1.001)), isFalse);
    store.remove(5);
    expect(ahead.take(look(1)), isFalse);
  });

  test('crece y achica con la cuenta en camino, sin tocar memoria ajena',
      () async {
    await FrameHelper.shared.start();
    final store = field(100);
    final ahead = GrassAhead(store);
    var next = 100, good = 0;
    for (var k = 0; k < 60; k++) {
      final planes = look(k * 0.3);
      ahead.post(planes);
      // Con la anterior en camino no se manda otra: la hace el que dibuja.
      if (k.isEven && ahead.take(planes)) {
        check(store, ahead, planes);
        good++;
      }
      // Sin esperar: los datos viejos siguen vivos hasta que termine.
      for (var i = 0; i < 40; i++) {
        store.add(next++, Float32List(grassTileFloats),
            Matrix4.translationValues(i * 1.0, 0, k * 1.0).storage);
      }
    }
    expect(good, greaterThan(0));
  });
}
