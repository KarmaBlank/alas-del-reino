// Traducido de test/features/camp/camp_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;

public static partial class CampTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Reaparición (recursos.md §9.4)", () =>
        {
            RespawnSpot spot(long id)
            {
                return new RespawnSpot(id, "fogata", Vector3.Create((double)id, 0.0, 0.0), Vector3.Create(0.0, 1.0, 0.0));
            }
            Comprobar.Test("manda el último que sigue en pie; si no, el prado", () =>
            {
                var book = new RespawnBook();
                book.Set(spot(1L));
                book.Set(spot(2L));
                book.Set(spot(3L));
                var alive = DartSet<long>.Of(new long[] { 1L, 2L, 3L });
                Comprobar.Expect(book.Current(((a0) => alive.Contains(a0))).PlaceId, 3L);
                alive.Remove(3L);
                Comprobar.Expect(book.Current(((a0) => alive.Contains(a0))).PlaceId, 2L);
                alive.Clear();
                Comprobar.Expect(book.Current(((a0) => alive.Contains(a0))), Comprobar.IsNull);
            });
            Comprobar.Test("guarda los últimos 5 y vuelve igual", () =>
            {
                var book = new RespawnBook();
                for (long i = 0; i < 8; i++)
                {
                    book.Set(spot(i));
                }
                book.Set(spot(4L));
                Comprobar.Expect(book.Spots.Length, 5L);
                Comprobar.Expect(((RespawnSpot)(object)book.Spots.Last).PlaceId, 4L);
                var back = RespawnBook.FromJson(book.ToJson());
                Comprobar.Expect(back.Spots.Map((RespawnSpot s) => s.PlaceId), book.Spots.Map((RespawnSpot s) => s.PlaceId));
            });
        });
        Comprobar.Group("Noche y dormir (§9.1, §9.3)", () =>
        {
            var cycle = new DayCycle(axialTilt: 0.0);
            var up = Vector3.Create(1.0, 0.0, 0.0);
            Comprobar.Test("de noche a medianoche, de día a mediodía", () =>
            {
                double midnight = cycle.SecondsForLocalHour(up, 0.0, 0.0);
                double noon = cycle.SecondsForLocalHour(up, 0.0, 12.0);
                Comprobar.Expect(Night.IsNight(cycle, up, midnight), Comprobar.IsTrue);
                Comprobar.Expect(Night.IsNight(cycle, up, noon), Comprobar.IsFalse);
                Comprobar.Expect(Night.Factor(cycle, up, midnight), 1L);
                Comprobar.Expect(Night.Factor(cycle, up, noon), 0L);
            });
            Comprobar.Test("dormir lleva a las 6:00 locales, siempre hacia adelante", () =>
            {
                double night = cycle.SecondsForLocalHour(up, 0.0, 23.0);
                double wake = Night.WakeTime(cycle, up, night);
                Comprobar.Expect(wake, Comprobar.GreaterThan(night));
                Comprobar.Expect(cycle.LocalHour(up, wake), Comprobar.CloseTo(6L, 1e-6));
                Comprobar.Expect(wake - night, Comprobar.CloseTo(((double)7L / 24L) * cycle.DayLength, 1e-6));
            });
            Comprobar.Test("la noche pasa solo si todos están acostados", () =>
            {
                var vote = new SleepVote();
                vote.Set("yo", true);
                Comprobar.Expect(vote.Everyone(DartList<string>.Of(new string[] { "yo" })), Comprobar.IsTrue);
                Comprobar.Expect(vote.Everyone(DartList<string>.Of(new string[] { "yo", "ana" })), Comprobar.IsFalse);
                Comprobar.Expect(vote.Count(DartList<string>.Of(new string[] { "yo", "ana" })), 1L);
                vote.Set("ana", true);
                Comprobar.Expect(vote.Everyone(DartList<string>.Of(new string[] { "yo", "ana" })), Comprobar.IsTrue);
                vote.Forget("ana");
                Comprobar.Expect(vote.Everyone(DartList<string>.Of(new string[] { "yo", "ana" })), Comprobar.IsFalse);
            });
        });
    }
}
