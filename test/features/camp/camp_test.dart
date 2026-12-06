import 'package:alas_del_reino/features/camp/domain/night.dart';
import 'package:alas_del_reino/features/camp/domain/respawn.dart';
import 'package:alas_del_reino/features/sky/domain/day_cycle.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('Reaparición (recursos.md §9.4)', () {
    RespawnSpot spot(int id) =>
        RespawnSpot(id, 'fogata', Vector3(id.toDouble(), 0, 0), Vector3(0, 1, 0));

    test('manda el último que sigue en pie; si no, el prado', () {
      final book = RespawnBook()
        ..set(spot(1))
        ..set(spot(2))
        ..set(spot(3));
      final alive = {1, 2, 3};
      expect(book.current(alive.contains)!.placeId, 3);
      alive.remove(3);
      expect(book.current(alive.contains)!.placeId, 2);
      alive.clear();
      expect(book.current(alive.contains), isNull);
    });

    test('guarda los últimos 5 y vuelve igual', () {
      final book = RespawnBook();
      for (var i = 0; i < 8; i++) {
        book.set(spot(i));
      }
      book.set(spot(4));
      expect(book.spots.length, 5);
      expect(book.spots.last.placeId, 4);
      final back = RespawnBook.fromJson(book.toJson());
      expect(back.spots.map((s) => s.placeId), book.spots.map((s) => s.placeId));
    });
  });

  group('Noche y dormir (§9.1, §9.3)', () {
    const cycle = DayCycle(axialTilt: 0);
    final up = Vector3(1, 0, 0);

    test('de noche a medianoche, de día a mediodía', () {
      final midnight = cycle.secondsForLocalHour(up, 0, 0);
      final noon = cycle.secondsForLocalHour(up, 0, 12);
      expect(Night.isNight(cycle, up, midnight), isTrue);
      expect(Night.isNight(cycle, up, noon), isFalse);
      expect(Night.factor(cycle, up, midnight), 1);
      expect(Night.factor(cycle, up, noon), 0);
    });

    test('dormir lleva a las 6:00 locales, siempre hacia adelante', () {
      final night = cycle.secondsForLocalHour(up, 0, 23);
      final wake = Night.wakeTime(cycle, up, night);
      expect(wake, greaterThan(night));
      expect(cycle.localHour(up, wake), closeTo(6, 1e-6));
      expect(wake - night, closeTo(7 / 24 * cycle.dayLength, 1e-6));
    });

    test('la noche pasa solo si todos están acostados', () {
      final vote = SleepVote()..set('yo', true);
      expect(vote.everyone(['yo']), isTrue);
      expect(vote.everyone(['yo', 'ana']), isFalse);
      expect(vote.count(['yo', 'ana']), 1);
      vote.set('ana', true);
      expect(vote.everyone(['yo', 'ana']), isTrue);
      vote.forget('ana');
      expect(vote.everyone(['yo', 'ana']), isFalse);
    });
  });
}
