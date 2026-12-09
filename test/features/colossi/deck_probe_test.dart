import 'package:alas_del_reino/features/colossi/data/deck_probe.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:flutter_test/flutter_test.dart';

/// La prueba del lomo (`colosales.md` §12.6.2, pedido del dueño
/// 2026-12-09: «revisa bien las colisiones encima de los titanes»): en
/// cada especie, desde el centro del lomo en 8 rumbos hasta el borde, sin
/// caer y sin cruzar ninguna malla sólida.
void main() {
  for (final kind in ColossusKind.values) {
    test('${kind.label}: 8 rumbos por el lomo sin caer ni atravesar', () {
      final r = DeckProbe.run(kind);
      // ignore: avoid_print
      print(r.summary);
      expect(r.safe, 8, reason: r.summary);
      expect(r.crossings, 0, reason: r.summary);
    }, timeout: const Timeout(Duration(minutes: 5)));
  }
}
