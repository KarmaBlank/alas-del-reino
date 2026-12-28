import 'package:alas_del_reino/features/guide/domain/combat_course.dart';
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

  test('el inicio son dos cosas y nada manda a un lugar', () {
    expect([for (final s in guideSteps) s.id], ['camina', 'recoge']);
    final g = Guide();
    expect(g.update(const GuideSnapshot(walked: 20)), isTrue);
    expect(g.current!.id, 'recoge');
    // Recoger sin mirar la mochila no alcanza.
    expect(g.update(const GuideSnapshot(items: 5)), isFalse);
    expect(g.update(const GuideSnapshot(items: 3, bagOpened: true)), isTrue);
    expect(g.finished, isTrue);
  });

  test('quien ya fabricó algo no repite lo de recoger', () {
    final g = Guide(index: 1);
    expect(g.update(const GuideSnapshot(settled: true)), isTrue);
  });

  test('el circuito sale al acercarse al claro y vuelve donde iba', () {
    final g = Guide();
    expect(g.inCourse, isFalse);
    expect(g.approach(20), isFalse);
    expect(g.approach(8), isTrue);
    expect(g.inCourse, isTrue);
    // Histéresis: no parpadea en el borde.
    expect(g.approach(12), isFalse);
    g.course.pick(CourseStyle.bow);
    // Con arma, la línea de tiro sigue dentro del claro.
    expect(g.approach(30), isFalse);
    expect(g.approach(40), isTrue);
    expect(g.inCourse, isFalse);
    expect(g.course.step, CourseStep.attack);
    g
      ..approach(5)
      ..course.skip();
    expect(g.inCourse, isFalse);
    // Montado o sin claro: afuera.
    expect(g.approach(null), isTrue);
  });

  test('se guarda por id, con los avisos vistos', () {
    final g = Guide(index: 1, hidden: true)..course.pick(CourseStyle.bow);
    g.tips.seen.add('hacha');
    final back = Guide.fromJson(g.toJson());
    expect(back.current!.id, 'recoge');
    expect(back.hidden, isTrue);
    expect(back.course.style, CourseStyle.bow);
    expect(back.tips.seen, {'hacha'});
    expect(back.tips.prime, isFalse);
    final done = Guide(index: guideSteps.length);
    expect(Guide.fromJson(done.toJson()).finished, isTrue);
  });

  test('los guardados de antes no repiten el inicio', () {
    // Los 13 pasos: del circuito sigue recogiendo; lo de después, listo.
    expect(Guide.fromJson({'id': 'combate'}).current!.id, 'recoge');
    for (final id in ['santuario', 'criatura', 'hacha', 'volar', 'base', 'fin']) {
      expect(Guide.fromJson({'id': id}).finished, isTrue, reason: id);
    }
    expect(Guide.fromJson({'id': 'santuario'}).course.legacy, isTrue);
    expect(Guide.fromJson({'id': 'camina'}).course.legacy, isFalse);
    expect(Guide.fromJson({'id': 'volar'}).tips.prime, isTrue);
    // Más viejo aún (solo el número).
    expect(Guide.fromJson({'paso': 9}).finished, isTrue);
    expect(Guide.fromJson({'paso': 4}).index, 0);
    expect(Guide.fromJson({}).index, 0);
  });

  test('el panel de controles no repite secciones y tiene F1', () {
    final titles = controlSections.map((s) => s.$1).toList();
    expect(titles.toSet().length, titles.length);
    expect(
      controlSections.expand((s) => s.$2).any((r) => r.$1 == 'F1'),
      isTrue,
    );
  });
}
