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
/// escenografía y, al talarlo, quedaba en pie un pino entero que no se
/// podía talar (bug del dueño, 2026-12-18).
void main() {
  // Pino semilla 42, variante 1: a 0,12 u el fuste no se muerde; a
  // 0,05 u sí (medido con el reparto en franja, como el juego).
  final pine = buildPlant(PlantKind.pine, 42, 1);
  final radius = pine.trunkRadius;
  const id = 7;
  final side = vm.Vector3(1, 0, 0);

  ({TreeCutView view, Set<_FakePiece> live}) make() {
    final live = <_FakePiece>{};
    final record = Float32List(recordStride);
    final m = vm.Matrix4.identity();
    for (var i = 0; i < 16; i++) {
      record[i] = m.storage[i];
    }
    record[28] = 0; // prototipo 0: el pino
    final view = TreeCutView.withPieces(
      (MeshArrays mesh, Float32List r, Node root, String name) {
        final p = _FakePiece(live);
        live.add(p);
        return p;
      },
      (proto) => proto == 0 ? pine.lod0 : null,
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

  test('el caso de prueba: a 0,12 no se muerde y a 0,05 sí', () {
    final m = TreeCutter.uprightTree(
        pine.lod0, vm.Matrix3.identity(), vm.Matrix3.identity());
    expect(TreeCutter.bite(TreeCutter.split(m, 0.12, radius).band, 0.12,
        radius, side), isNull);
    expect(TreeCutter.bite(TreeCutter.split(m, 0.05, radius).band, 0.05,
        radius, side), isNotNull);
  });

  test('sin mordida, la copia se suelta y el árbol vuelve a la escenografía',
      () async {
    final (:view, :live) = make();
    final rev = view.revision;
    // Primer golpe: el reparto va al isolate.
    view.notch(id,
        sideWorld: side, heightWorld: 0.12, depth01: 0.3, radiusWorld: radius);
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
            heightWorld: 0.12,
            depth01: 0.8,
            radiusWorld: radius),
        isFalse);
    expect(view.ids, isEmpty);

    // La caída: cae el tronco genérico y no queda ninguna copia en pie.
    expect(
        view.fell(id,
            sideWorld: side,
            cutPoint: vm.Vector3(0, 0.12, 0),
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
            cutPoint: vm.Vector3(0, 0.12, 0),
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
            heightWorld: 0.05,
            depth01: 0.3,
            radiusWorld: radius),
        isTrue);
    await settle(view);
    expect(view.hides(id), isTrue);
    expect(
        view.fell(id,
            sideWorld: side,
            cutPoint: vm.Vector3(0, 0.05, 0),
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
