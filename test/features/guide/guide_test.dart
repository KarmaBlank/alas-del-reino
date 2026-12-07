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

  test('avanza en orden: el santuario no cuenta si no caminaste', () {
    final g = Guide();
    expect(g.update(const GuideSnapshot(shrines: 1)), isFalse);
    expect(g.update(const GuideSnapshot(walked: 20, shrines: 1)), isTrue);
    expect(g.current!.title, 'Encuentra una criatura');
  });

  test('se empieza sin ave: todo lo de a pie va antes de volar', () {
    final ids = [for (final s in guideSteps) s.id];
    expect(ids.first, 'camina');
    for (final foot in ['santuario', 'criatura', 'vinculo', 'montar']) {
      expect(ids.indexOf(foot), lessThan(ids.indexOf('ave')));
      expect(ids.indexOf(foot), lessThan(ids.indexOf('volar')));
    }
    expect(ids.indexOf('ave'), lessThan(ids.indexOf('volar')));
    expect(ids.indexOf('volar'), lessThan(ids.indexOf('plumas')));
    expect(ids.toSet().length, ids.length);
    // Montar la criatura: 3 s encima.
    final g = Guide(index: ids.indexOf('montar'));
    expect(g.update(const GuideSnapshot(riddenSeconds: 2)), isFalse);
    expect(g.update(const GuideSnapshot(riddenSeconds: 3)), isTrue);
  });

  test('salta los pasos ya hechos de otra partida', () {
    final g = Guide();
    g.update(
      const GuideSnapshot(
        walked: 20,
        flownSeconds: 5,
        birdTamed: true,
        feathers: 4,
        shrines: 1,
        hasCampfireItem: true,
        campfirePlaced: true,
        seen: 3,
        bonded: 1,
      ),
    );
    expect(g.current!.title, 'Funda tu base');
    g.update(
      const GuideSnapshot(
        walked: 20,
        flownSeconds: 5,
        birdTamed: true,
        feathers: 4,
        shrines: 1,
        campfirePlaced: true,
        seen: 3,
        bonded: 1,
        bases: 1,
      ),
    );
    expect(g.finished, isTrue);
    expect(g.current, isNull);
  });

  test('tener la fogata armada cuenta como juntar materiales', () {
    final g = Guide(index: guideSteps.indexWhere((s) => s.id == 'materiales'));
    expect(g.update(const GuideSnapshot(hasCampfireItem: true)), isTrue);
    expect(g.current!.title, 'Arma y pon una fogata');
  });

  test('se guarda por id; lo viejo (solo número) se migra', () {
    final g = Guide(index: 3, hidden: true);
    final back = Guide.fromJson(g.toJson());
    expect(back.index, 3);
    expect(back.hidden, isTrue);
    final done = Guide(index: guideSteps.length);
    expect(Guide.fromJson(done.toJson()).finished, isTrue);
    expect(Guide.fromJson({'id': 'no-existe'}).index, 0);
    // Guardado viejo: terminada sigue terminada; a medias vuelve al
    // principio y salta sola lo hecho.
    expect(Guide.fromJson({'paso': 9}).finished, isTrue);
    expect(Guide.fromJson({'paso': 99}).finished, isTrue);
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
