import 'dart:typed_data';

import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:alas_del_reino/features/scenery/data/tree_cut.dart';
import 'package:alas_del_reino/features/scenery/presentation/scenery_piece.dart';
import 'package:alas_del_reino/features/scenery/presentation/tree_cut_view.dart';
import 'package:flutter_scene/scene.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Una pieza sin GPU: solo cuenta si sigue dibujada.
class _FakePiece implements CutPiece {
  _FakePiece(this.live);
  final Set<_FakePiece> live;

  @override
  void place(vm.Matrix4 m) {}

  @override
  void setValue(int i, double v) {}

  @override
  void dispose(Node parent) => live.remove(this);
}

/// La copia de la tala (`recursos.md` §5.11): si el fuste no se deja
/// morder, la copia se suelta. Antes quedaba tapando al árbol de la
/// escenografía y, al talarlo, quedaba en pie un árbol entero que no se
/// podía talar (bug del dueño, 2026-12-18).
void main() {
  final side = vm.Vector3(1, 0, 0);

  // Un árbol y una altura donde el fuste no se deja morder ni con el
  // respaldo del eje (~0,7 % de los golpes, robles y abedules: una pieza
  // de corteza soldada llega casi al eje), y otra altura donde sí.
  final (:tree, :bad, :good) = () {
    for (final k in [PlantKind.oak, PlantKind.birch, PlantKind.pine]) {
      for (var seed = 42; seed < 120; seed++) {
        final p = buildPlant(k, seed, 0);
        final m = TreeCutter.uprightTree(
            p.lod0, vm.Matrix3.identity(), vm.Matrix3.identity());
        double? bad, good;
        for (final y in [0.02, 0.05, 0.1, 0.12, 0.15, 0.2, 0.3]) {
          final b = TreeCutter.bite(
              TreeCutter.split(m, y, p.trunkRadius).band, y, p.trunkRadius,
              side);
          if (b == null) {
            bad ??= y;
          } else {
            good ??= y;
          }
        }
        if (bad != null && good != null) {
          return (tree: p, bad: bad, good: good);
        }
      }
    }
    throw StateError('ningún árbol sin mordida');
  }();
  final radius = tree.trunkRadius;
  const id = 7;

  ({TreeCutView view, Set<_FakePiece> live}) make() {
    final live = <_FakePiece>{};
    final record = Float32List(recordStride);
    final m = vm.Matrix4.identity();
    for (var i = 0; i < 16; i++) {
      record[i] = m.storage[i];
    }
    record[28] = 0; // prototipo 0: el árbol de prueba
    final view = TreeCutView.withPieces(
      (MeshArrays mesh, Float32List r, Node root, String name) {
        final p = _FakePiece(live);
        live.add(p);
        return p;
      },
      (proto) => proto == 0 ? tree.lod0 : null,
      (i) => i == id ? record : null,
    );
    return (view: view, live: live);
  }

  Future<void> settle(TreeCutView v) async {
    // El reparto del primer golpe llega de un isolate.
    for (var i = 0; i < 500; i++) {
      if (!v.ids.contains(id) || v.hides(id)) return;
      await Future<void>.delayed(const Duration(milliseconds: 10));
    }
  }

  // recursos.md §5.11.3: el fuste se muerde casi siempre (antes del
  // respaldo del eje fallaba ~1 de cada 5 golpes de pino a 0,10–0,15 u),
  // y la caída da tocón y madera.
  test('el fuste se deja morder en ≥ 99 % de los golpes', () {
    var total = 0, fails = 0;
    for (final k in PlantKind.values.where((k) => k.isTree)) {
      for (var seed = 42; seed < 52; seed++) {
        for (var v = 0; v < plantVariantsOf(k); v++) {
          final p = buildPlant(k, seed, v);
          for (final sc in [0.8, 1.3]) {
            final m = TreeCutter.uprightTree(p.lod0,
                vm.Matrix3.rotationY(0.7)..scale(sc), vm.Matrix3.identity());
            final r = p.trunkRadius * sc;
            for (final y in [0.02, 0.05, 0.1, 0.12, 0.15, 0.2, 0.3]) {
              total++;
              final s = TreeCutter.split(m, y, r);
              final b = TreeCutter.bite(
                  s.band, y, r, vm.Vector3(1, 0, 0.3)..normalize());
              if (b == null) {
                fails++;
                continue;
              }
              final n = TreeNotch(
                  center: b.center,
                  side: b.side,
                  radius: b.radius,
                  depth: 0.85 * b.radius);
              final f = TreeCutter.fell(TreeCutter.notch(s.band, n), n);
              expect(f.stump.isEmpty || f.wood.isEmpty, isFalse,
                  reason: '${k.name} $seed v$v y$y');
            }
          }
        }
      }
    }
    expect(fails, lessThanOrEqualTo(total ~/ 100),
        reason: '$fails de $total sin mordida');
  });

  test('sin mordida, la copia se suelta y el árbol vuelve a la escenografía',
      () async {
    final (:view, :live) = make();
    final rev = view.revision;
    // Primer golpe: el reparto va al isolate.
    view.notch(id,
        sideWorld: side, heightWorld: bad, depth01: 0.3, radiusWorld: radius);
    await settle(view);
    expect(view.ids, isNot(contains(id)), reason: 'la copia se soltó');
    expect(view.hides(id), isFalse,
        reason: 'la escenografía vuelve a dibujar el árbol');
    expect(live, isEmpty, reason: 'ninguna pieza de la copia queda dibujada');
    expect(view.revision, greaterThan(rev),
        reason: 'la escenografía vuelve a filtrar');

    // Más golpes a la misma altura: ni copia ni reparto nuevo.
    expect(
        view.notch(id,
            sideWorld: side,
            heightWorld: bad,
            depth01: 0.8,
            radiusWorld: radius),
        isFalse);
    expect(view.ids, isEmpty);

    // La caída: cae el tronco genérico y no queda ninguna copia en pie.
    expect(
        view.fell(id,
            sideWorld: side,
            cutPoint: vm.Vector3(0, bad, 0),
            radiusWorld: radius),
        isFalse);
    expect(view.ids, isEmpty);
    expect(view.hides(id), isFalse);
    expect(view.hasStump(id) || view.hasTop(id), isFalse);
    expect(live, isEmpty);
  });

  test('talado de un golpe sin mordida: tampoco queda copia', () {
    final (:view, :live) = make();
    expect(
        view.fell(id,
            sideWorld: side,
            cutPoint: vm.Vector3(0, bad, 0),
            radiusWorld: radius),
        isFalse);
    expect(view.ids, isEmpty);
    expect(view.hides(id), isFalse);
    expect(live, isEmpty);
  });

  test('con mordida: la copia tapa al árbol y al caer se parte entero',
      () async {
    final (:view, :live) = make();
    expect(
        view.notch(id,
            sideWorld: side,
            heightWorld: good,
            depth01: 0.3,
            radiusWorld: radius),
        isTrue);
    await settle(view);
    expect(view.hides(id), isTrue);
    expect(
        view.fell(id,
            sideWorld: side,
            cutPoint: vm.Vector3(0, good, 0),
            radiusWorld: radius),
        isTrue);
    expect(view.hasStump(id), isTrue);
    expect(view.hasTop(id), isTrue);
    // Se va la copa y el tocón: no queda nada de la copia.
    view
      ..dropTop(id)
      ..dropStump(id);
    expect(view.ids, isEmpty);
    expect(live, isEmpty);
  });
}
