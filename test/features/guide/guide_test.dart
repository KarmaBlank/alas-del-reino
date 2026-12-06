import 'package:alas_del_reino/features/guide/domain/controls.dart';
import 'package:alas_del_reino/features/guide/domain/guide.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('empieza en el primer paso y no avanza sin hacer nada', () {
    final g = Guide();
    expect(g.update(const GuideSnapshot()), isFalse);
    expect(g.index, 0);
    expect(g.current!.title, 'Camina y mira');
  });

  test('avanza en orden: volar no cuenta si no caminaste', () {
    final g = Guide();
    expect(g.update(const GuideSnapshot(flownSeconds: 10)), isFalse);
    expect(g.update(const GuideSnapshot(walked: 20, flownSeconds: 10)),
        isTrue);
    expect(g.index, 2);
  });

  test('salta los pasos ya hechos de otra partida', () {
    final g = Guide();
    g.update(const GuideSnapshot(
      walked: 20,
      flownSeconds: 5,
      feathers: 4,
      shrines: 1,
      hasCampfireItem: true,
      campfirePlaced: true,
      seen: 3,
      bonded: 1,
    ));
    expect(g.current!.title, 'Funda tu base');
    g.update(const GuideSnapshot(
      walked: 20, flownSeconds: 5, feathers: 4, shrines: 1,
      campfirePlaced: true, seen: 3, bonded: 1, bases: 1,
    ));
    expect(g.finished, isTrue);
    expect(g.current, isNull);
  });

  test('tener la fogata armada cuenta como juntar materiales', () {
    final g = Guide(index: 4);
    expect(g.update(const GuideSnapshot(hasCampfireItem: true)), isTrue);
    expect(g.current!.title, 'Arma y pon una fogata');
  });

  test('se guarda y se lee, y un paso fuera de rango se acota', () {
    final g = Guide(index: 3, hidden: true);
    final back = Guide.fromJson(g.toJson());
    expect(back.index, 3);
    expect(back.hidden, isTrue);
    expect(Guide.fromJson({'paso': 99}).finished, isTrue);
    expect(Guide.fromJson({}).index, 0);
  });

  test('el panel de controles no repite secciones y tiene F1', () {
    final titles = controlSections.map((s) => s.$1).toList();
    expect(titles.toSet().length, titles.length);
    expect(
        controlSections.expand((s) => s.$2).any((r) => r.$1 == 'F1'), isTrue);
  });
}
