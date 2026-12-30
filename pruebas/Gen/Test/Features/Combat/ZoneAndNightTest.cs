// Traducido de test/features/combat/zone_and_night_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ZoneAndNightTestLib
{

    public static void MainOf()
    {
        var center = Vector3.Create(0.0, 12500.0, 0.0);
        Comprobar.Group("Zona de pelea (§3)", () =>
        {
            Comprobar.Test("radio: 12 + 2 por combatiente, tope 24", () =>
            {
                Comprobar.Expect(FightZone.RadiusFor(2L), 16L);
                Comprobar.Expect(FightZone.RadiusFor(10L), 24L);
            });
            Comprobar.Test("dentro y fuera en las tres formas", () =>
            {
                var g = new FightZone(id: 1L, center: center, shape: ZoneShape.Ground, radius: 16.0);
                Comprobar.Expect(g.Contains(center + Vector3.Create(10.0, 2.0, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(g.Contains(center + Vector3.Create(17.0, 0.0, 0.0)), Comprobar.IsFalse);
                Comprobar.Expect(g.Contains(center + Vector3.Create(0.0, 9.0, 0.0)), Comprobar.IsFalse);
                var a = new FightZone(id: 2L, center: center, shape: ZoneShape.Air, radius: 16.0);
                Comprobar.Expect(a.Contains(center + Vector3.Create(0.0, 15.0, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(a.Contains(center + Vector3.Create(12.0, 12.0, 0.0)), Comprobar.IsFalse);
                var w = new FightZone(id: 3L, center: center, shape: ZoneShape.Water, radius: 16.0, waterDepth: 10.0);
                Comprobar.Expect(w.Contains(center + Vector3.Create(0.0, -10.0, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(w.Contains(center + Vector3.Create(0.0, 7.0, 0.0)), Comprobar.IsFalse);
            });
            Comprobar.Test("una nueva no se abre a menos de 30 u de otra; fundido 0,6 s", () =>
            {
                var zones = new FightZones();
                var z = zones.Open(center, ZoneShape.Ground, 16.0);
                Comprobar.Expect(zones.Open(center + Vector3.Create(50.0, 0.0, 0.0), ZoneShape.Ground, 16.0), Comprobar.IsNull);
                Comprobar.Expect(zones.Open(center + Vector3.Create(70.0, 0.0, 0.0), ZoneShape.Ground, 16.0), Comprobar.IsNotNull);
                zones.Step(0.3);
                Comprobar.Expect(z.Fade, Comprobar.CloseTo(0.5, 1e-9));
                zones.Step(0.4);
                Comprobar.Expect(z.Fade, 1L);
                z.Opening = false;
                zones.Step(0.7);
                Comprobar.Expect(zones.ById(z.Id), Comprobar.IsNull);
                Comprobar.Expect(FightZone.FromJson(z.ToJson()).ToJson(), z.ToJson());
            });
        });
        Comprobar.Group("Sala (§10)", () =>
        {
            Comprobar.Test("salvajes y compañera: ida y vuelta", () =>
            {
                var st = new WildCreatureState(id: 7L, x: 1.5, y: -2.0, z: 3.0, heading: 0.5, speed: 2.0, brainState: 3L, lookTarget: 0L, topTrust: 40L, flags: 2L);
                var msg = CombatNet.Wilds(DartList<double>.Of(new double[] { 1.0, 2.0, 3.0 }), DartList<(string Key, long Seed, long Species, WildCreatureState State)>.Of(new (string Key, long Seed, long Species, WildCreatureState State)[]
                {
                    (Key: "12:0", Seed: 99L, Species: 13L, State: st),
                }));
                var (origin, list) = CombatNet.ReadWilds(msg);
                Comprobar.Expect(origin, DartList<long>.Of(new long[] { 1L, 2L, 3L }));
                Comprobar.Expect((((string Key, long Seed, long Species, WildCreatureState State))(object)list.Single).Key, "12:0");
                Comprobar.Expect((((string Key, long Seed, long Species, WildCreatureState State))(object)list.Single).Species, 13L);
                Comprobar.Expect((((string Key, long Seed, long Species, WildCreatureState State))(object)list.Single).State.X, Comprobar.CloseTo(1.5, (double)1L / 64L));
                var c = new CompanionSnapshot(species: 13L, seed: 5L, mode: 1L, dx: 1.0, dy: 0.0, dz: -2.0, heading: 0.0);
                Comprobar.Expect(CombatNet.ReadCompanion(CombatNet.Companion(c)).Seed, 5L);
            });
        });
    }
}
