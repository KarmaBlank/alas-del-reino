import 'package:alas_del_reino/features/guide/presentation/practice_marks.dart';
import 'package:flutter_test/flutter_test.dart';

/// Las marcas ◇ del claro: cómo se escribe la distancia y que nunca
/// tapen la barra de abajo.
void main() {
  test('la distancia se escribe en m o en km', () {
    expect(formatDistance(8.4), '8 m');
    expect(formatDistance(342), '340 m');
    expect(formatDistance(998), '1 km');
    expect(formatDistance(1640), '1,6 km');
    expect(formatDistance(3000), '3 km');
    expect(formatDistance(162490), '162 km');
  });

  const w = 1920.0, h = 1080.0, reserve = 180.0;

  test('una meta detrás queda arriba de la barra, no encima', () {
    // Detrás y al frente de la cámara: iría al borde de abajo al centro,
    // justo sobre los números de la barra.
    final s = markSpot(
      x: w / 2,
      y: h * 0.4,
      behind: true,
      w: w,
      h: h,
      bottomReserve: reserve,
    );
    expect(s.arrow, isNotNull);
    // El pie del texto (66 px bajo el punto) no entra en la reserva.
    expect(s.y + 66, lessThanOrEqualTo(h - reserve));
  });

  test('una meta en cuadro pero sobre la barra sube', () {
    final s = markSpot(
      x: w / 2,
      y: h - 60,
      behind: false,
      w: w,
      h: h,
      bottomReserve: reserve,
    );
    expect(s.y + 66, lessThanOrEqualTo(h - reserve));
  });

  test('una meta en cuadro y lejos de la barra no se mueve', () {
    final s = markSpot(
      x: 700,
      y: 400,
      behind: false,
      w: w,
      h: h,
      bottomReserve: reserve,
    );
    expect(s.x, 700);
    expect(s.y, 400);
    expect(s.arrow, isNull);
  });

  // Las metas no tapan el centro (`ui.md` §12, punto 5).
  test('cerca y al centro la marca se atenúa; lejos o en el borde, entera',
      () {
    double at(double x, double y, double m, {bool edge = false}) =>
        markOpacity(x: x, y: y, w: 1920, h: 1080, meters: m, edge: edge);
    expect(at(960, 540, 2), closeTo(markDimmest, 1e-9));
    expect(at(960, 540, 30), 1);
    expect(at(200, 200, 2), 1);
    expect(at(960, 540, 2, edge: true), 1);
    expect(at(1040, 560, 6), inExclusiveRange(markDimmest, 1));
  });
}