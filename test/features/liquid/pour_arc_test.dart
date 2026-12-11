import 'package:alas_del_reino/features/liquid/domain/pour_arc.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final up = Vector3(0, 1, 0);
  final mouth = Vector3(0, 1.2, 0), land = Vector3(0, 0, 1.5);

  test('el chorro va de la boca al suelo y cae cada vez más parado', () {
    expect(PourArc.point(mouth, land, up, 0), mouth);
    expect(PourArc.point(mouth, land, up, 1).distanceTo(land), lessThan(1e-9));
    // Al salir avanza más de lo que cae; al llegar cae más de lo que avanza.
    final a = PourArc.point(mouth, land, up, 0.1) - mouth;
    final b = land - PourArc.point(mouth, land, up, 0.9);
    expect(a.z.abs(), greaterThan(-a.y));
    expect(-b.y, greaterThan(b.z.abs()));
  });

  test('sale, cae entero y se corta por arriba', () {
    final fall = PourArc.fallTime(1.2);
    expect(fall, inInclusiveRange(0.12, 0.6));
    // Antes de salir: nada.
    var (tail, head) = PourArc.span(0.05, fall);
    expect(head, 0);
    // Saliendo: la punta baja, la cola sigue en la boca.
    (tail, head) = PourArc.span(PourArc.delay + fall / 2, fall);
    expect(tail, 0);
    expect(head, closeTo(0.5, 1e-9));
    // Tocó el suelo: el chorro entero.
    (tail, head) = PourArc.span(PourArc.landAt(fall) + 0.05, fall);
    expect((tail, head), (0.0, 1.0));
    // Al final la cola también llegó.
    (tail, head) = PourArc.span(PourArc.endAt(fall), fall);
    expect(tail, closeTo(1, 1e-9));
    // En las fotos queda entero.
    (tail, head) = PourArc.span(PourArc.heldAt(fall), fall);
    expect((tail, head), (0.0, 1.0));
  });

  test('moja recién cuando llega: de más alto tarda más', () {
    expect(PourArc.fallTime(2), greaterThan(PourArc.fallTime(0.5)));
    expect(PourArc.landAt(PourArc.fallTime(1)), greaterThan(PourArc.delay));
  });

  test('grosor: el de la boca arriba y se afina abajo', () {
    expect(PourArc.radius(0, 0.04), closeTo(0.028, 1e-9));
    expect(PourArc.radius(1, 0.04), PourArc.landRadius);
    // En 1.ª persona la boca es chica (pegada al ojo): el chorro también.
    expect(PourArc.radius(0, 0.004), lessThan(0.01));
  });
}
