// Traducido de test/features/colossi/colossi_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class ColossiTestLib
{

    /// <summary>`colosales.md` §6.</summary>
    public static void MainOf()
    {
        var maps = new DartMap<long, TerrainCostMap>();
        TerrainCostMap mapFor(long seed)
        {
            return maps.PutIfAbsent(seed, () =>
            {
                var config = new PlanetConfig(seed: seed);
                var atlas = AtlasBuilder.Build(config);
                config = config.WithAtlas(atlas);
                var sw = new DartStopwatch();
                sw.Start();
                var villages = VillagePlanner.Build(config);
                var zones = D.Build(new DartList<ProtectedZone>(), l1_ =>
                {
                    l1_.AddAll(ProtectedZones.FromAtlas(atlas));
                    l1_.AddAll(ProtectedZones.FromVillages(villages));
                });
                var map = TerrainCostMap.Build(config, zones: zones);
                D.Print(($"semilla {seed}: mapa {sw.ElapsedMilliseconds} ms " + $"(con aldeas), {zones.Length} zonas, " + $"{map.Corridors.Length} corredores"));
                return map;
            });
        }
        var gait = ColossusGait.Land(40.0);
        // Revisa cada tramo cada media celda.
        void expectWalkable(TerrainCostMap map, ColossusRoute r, ColossusGait g, DartSet<long> blocked = null)
        {
            blocked ??= new DartSet<long>();
            long? prev = default;
            for (double d = 0.0; d <= r.Length; d += map.CellSize * 0.5)
            {
                var p = r.At(d);
                long c = map.CellOf(p.X, p.Y, p.Z);
                Comprobar.Expect(map.Standable(c, g, blocked), Comprobar.IsTrue, reason: $"celda {c} ({D.S(map.KindOf(c))}) a {D.S(d)} u");
                if ((prev is not null) && (prev.Value != c) && (!g.Sea))
                {
                    double slope = System.Math.Abs(((double)map.Heights[c] - (double)map.Heights[prev.Value])) / map.Distance(prev.Value, c);
                    Comprobar.Expect(slope, Comprobar.LessThanOrEqualTo(g.MaxSlope + 1e-6));
                }
                prev = c;
            }
        }
        Comprobar.Test("misma semilla, mismo mapa", () =>
        {
            var a = mapFor(42L);
            var b = TerrainCostMap.Build(new PlanetConfig(seed: 42L).WithAtlas(AtlasBuilder.Build(new PlanetConfig(seed: 42L))));
            Comprobar.Expect(b.Heights, a.Heights);
            Comprobar.Expect(b.Kinds, a.Kinds);
            Comprobar.Expect(b.Continents, a.Continents);
        });
        Comprobar.Test(("corredor ancho por continente: ≥ 1500 u (grandes), ≥ 1000 u " + "(medianos)"), () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 42L, 99L, 1234L }))
            {
                var map = mapFor(seed);
                var land = new DartMap<long, long>();
                for (long c = 0; c < map.CellCount; c++)
                {
                    if ((long)map.Kinds[c] == CellKind.Land.Index)
                    {
                        land[(long)map.Continents[c]] = (land.Get((long)map.Continents[c]) ?? 0) + 1;
                    }
                }
                foreach (var e in land.Entries)
                {
                    if (D.L(e.Value) < 800)
                    {
                        continue;
                    }
                    var corridor = map.Corridors[D.L(e.Key)];
                    double need = (D.L(e.Value) >= 2000) ? 1500.0 : 1000.0;
                    Comprobar.Expect(corridor, Comprobar.IsNotNull, reason: $"semilla {seed} cont. {D.L(e.Key)}");
                    Comprobar.Expect(corridor.Length, Comprobar.GreaterThanOrEqualTo(need), reason: $"semilla {seed} cont. {D.L(e.Key)} ({D.L(e.Value)} celdas)");
                }
            }
        });
        Comprobar.Test("rutas: sin agua, sin zonas, sin pendientes de más; una base desvía", () =>
        {
            var map = mapFor(42L);
            var finder = new ColossusPathfinder(map, seed: 42L);
            var corridor = map.Corridors.Values.Reduce((Corridor a, Corridor b) => (a.Length > b.Length) ? a : b);
            var from = map.Direction(corridor.A);
            var to = map.Direction(corridor.B);
            var sw = new DartStopwatch();
            sw.Start();
            var route = finder.FindPath(from, to, gait);
            double ms = (double)sw.ElapsedMicroseconds / 1000;
            Comprobar.Expect(route, Comprobar.IsNotNull);
            expectWalkable(map, route, gait);
            D.Print(($"ruta {D.Round(route.Length)} u, {route.Points.Length} puntos, " + $"{D.S(ms)} ms"));
            Comprobar.Expect(ms, Comprobar.LessThan(30L));
            // Una base en medio del camino: la ruta la rodea.
            var mid = route.At(route.Length / 2L);
            var @base = new ProtectedZone(default(ProtectedZone.CtorAt), mid, 300.0);
            var around = finder.FindPath(from, to, gait, extraZones: DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }));
            Comprobar.Expect(around, Comprobar.IsNotNull);
            var blocked = finder.BlockedBy(DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }));
            expectWalkable(map, around, gait, blocked: blocked);
            Comprobar.Expect(around.Length, Comprobar.GreaterThan(route.Length));
        });
        Comprobar.Test("colosal de mar: solo agua honda", () =>
        {
            var map = mapFor(42L);
            var finder = new ColossusPathfinder(map, seed: 42L);
            var deep = D.Build(new DartList<long>(), l2_ =>
            {
                for (long c = 0; c < map.CellCount; c += 97L)
                {
                    if ((long)map.Kinds[c] == CellKind.Deep.Index)
                    {
                        l2_.Add(c);
                    }
                }
            });
            // Del primer mar hondo a otro a 4–8 km por el mismo océano.
            ColossusRoute route = default;
            foreach (long a in deep.Take(20L))
            {
                foreach (long b in deep)
                {
                    double d = map.Distance(a, b);
                    if (d < 4000L || d > 8000L)
                    {
                        continue;
                    }
                    route = finder.FindPath(map.Direction(a), map.Direction(b), ColossusGait.Ocean);
                    if (route is not null)
                    {
                        break;
                    }
                }
                if (route is not null)
                {
                    break;
                }
            }
            Comprobar.Expect(route, Comprobar.IsNotNull);
            expectWalkable(map, route, ColossusGait.Ocean);
        });
        Comprobar.Test("se ve pronto: W a 1–3 km, aparece a ≥ 4 km, llega en 10–20 min", () =>
        {
            var start = TerrainSampler.StartDirection;
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 42L, 99L, 1234L }))
            {
                var map = mapFor(seed);
                var finder = new ColossusPathfinder(map, seed: seed);
                var sw = new DartStopwatch();
                sw.Start();
                var route = finder.FirstSighting(start, gait);
                long ms = sw.ElapsedMilliseconds;
                Comprobar.Expect(route, Comprobar.IsNotNull, reason: $"semilla {seed}");
                expectWalkable(map, route, gait);
                double distTo(Vector3 p)
                {
                    return System.Math.Acos(D.Clamp((double)p.Dot(start.Normalized()), -1.0, 1.0)) * map.PlanetRadius;
                }
                var w = route.At(route.SightingDistance);
                double minutes = (route.SightingDistance / 3L) / 60L;
                D.Print(($"semilla {seed}: aparece a {D.Round(distTo(((Vector3)(object)route.Points.First)))} u, " + $"pasa a {D.Round(distTo(w))} u a los {D.ToStringAsFixed(minutes, 1L)} " + $"min, ruta {D.Round(route.Length)} u ({ms} ms)"));
                Comprobar.Expect(distTo(((Vector3)(object)route.Points.First)), Comprobar.GreaterThanOrEqualTo(4000L));
                Comprobar.Expect(distTo(w), Comprobar.InInclusiveRange(1000L, 3000L + map.CellSize));
                Comprobar.Expect(minutes, Comprobar.InInclusiveRange(10L, 20L));
                // Y si el jugador se va: se acerca a donde está.
                var there = finder.Approach(route.At(route.Length), start, gait);
                if (there is not null)
                {
                    expectWalkable(map, there, gait);
                }
            }
        });
    }
}
