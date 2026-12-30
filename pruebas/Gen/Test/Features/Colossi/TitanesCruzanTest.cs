// Traducido de test/features/colossi/titanes_cruzan_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanesCruzanTestLib
{

    /// <summary>
    /// Los domados cruzan el planeta; los salvajes, en su continente
    /// (`colosales.md` §11.4, §12.3).
    /// </summary>
    public static void MainOf()
    {
        TerrainCostMap map = default;
        long home = default;
        Vector3 from = default;
        const long seed = 42;
        double h = ColossusKind.Tortuga.Height;
        Comprobar.SetUpAll(() =>
        {
            var config = new PlanetConfig(seed: seed);
            var atlas = AtlasBuilder.Build(config);
            config = config.WithAtlas(atlas);
            map = TerrainCostMap.Build(config, zones: ProtectedZones.FromAtlas(atlas));
            var s = TerrainSampler.StartDirection.Normalized();
            home = (long)map.Continents[map.CellOf(s.X, s.Y, s.Z)];
            var c = map.Corridors[home];
            from = map.Direction((long)c.Cells[D.DivInt(c.Cells.Length, 2)]);
        });
        long cellOf(Vector3 d)
        {
            return map.CellOf(d.X, d.Y, d.Z);
        }
        // Puntos cada ~1/4 de celda a lo largo de [r].
        IEnumerable<long> cellsAlong(ColossusRoute r)
        {
            double step = map.CellSize * 0.25;
            for (double s = 0.0; s <= r.Length; s += step)
            {
                yield return cellOf(r.At(s));
            }
        }
        Comprobar.Test("un domado de tierra llega a otro continente cruzando el mar", () =>
        {
            var others = D.Build(new DartList<Corridor>(), l1_ =>
            {
                foreach (var c in map.Corridors.Values)
                {
                    if (c.Continent != home)
                    {
                        l1_.Add(c);
                    }
                }
            });
            Comprobar.Expect(others, Comprobar.IsNotEmpty);
            long crossed = 0;
            foreach (var o in others)
            {
                var target = map.Direction((long)o.Cells[D.DivInt(o.Cells.Length, 2)]);
                var route = ColossusPlan.Toward(map, from, target, seed, ColossusGait.Tamed(h));
                Comprobar.Expect(route, Comprobar.IsNotNull, reason: $"al continente {o.Continent}");
                // Llega junto al destino (a veces la celda de llegada es de la
                // placa vecina pegada: la misma tierra).
                long end = cellOf(((Vector3)(object)route.Points.Last));
                Comprobar.Expect((long)map.Continents[end], Comprobar.IsNot(home));
                Comprobar.Expect(map.DistanceTo(end, target.X, target.Y, target.Z), Comprobar.LessThanOrEqualTo(TitanCourse.AimSlack));
                if (cellsAlong(route).Any((long c) => (long)map.Kinds[c] == CellKind.Deep.Index))
                {
                    crossed++;
                }
            }
            // Al menos una ruta pasa por agua honda (otro continente, otro mar).
            Comprobar.Expect(crossed, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("nadar es caro: si hay camino por tierra, va por tierra", () =>
        {
            var c = map.Corridors[home];
            var to = map.Direction((long)c.Cells[D.DivInt(c.Cells.Length, 5)]);
            var wild = new ColossusPathfinder(map, seed: seed).FindPath(from, to, ColossusGait.Land(h));
            var tamed = new ColossusPathfinder(map, seed: seed).FindPath(from, to, ColossusGait.Tamed(h));
            Comprobar.Expect(wild, Comprobar.IsNotNull);
            Comprobar.Expect(tamed, Comprobar.IsNotNull);
            Comprobar.Expect(cellsAlong(tamed).Where((long c2) => (long)map.Kinds[c2] == CellKind.Deep.Index), Comprobar.IsEmpty);
        });
        Comprobar.Test("un salvaje pasea en su continente y nunca entra al mar hondo", () =>
        {
            var g = ColossusGait.Land(h);
            // Paseando (lo único que hace un salvaje), sus rutas quedan en su
            // continente y nunca por agua honda.
            var at = from;
            for (long leg = 0; leg < 12; leg++)
            {
                var r = ColossusPlan.Next(map, at, seed, leg, gait: g);
                if (r is null)
                {
                    continue;
                }
                // (Puede pisar tierra de una placa vecina pegada: la misma masa de
                // tierra; el destino es siempre de la suya.)
                foreach (long c in cellsAlong(r))
                {
                    Comprobar.Expect((long)map.Kinds[c], Comprobar.IsNot(CellKind.Deep.Index));
                }
                // El destino: de su continente o de su corredor (que puede montar
                // un poco la placa vecina).
                long k = (long)map.Continents[cellOf(at)];
                long end = cellOf(((Vector3)(object)r.Points.Last));
                Comprobar.Expect(((long)map.Continents[end] == k) || ((map.Corridors[k] is { } t2_ ? D.Wide(t2_.Cells).Contains(end) : default(bool?)) ?? false), Comprobar.IsTrue);
                at = ((Vector3)(object)r.Points.Last);
            }
        });
        Comprobar.Test("los de mar llegan con «ir» a cualquier costa", () =>
        {
            // Empieza en lo más hondo (mar abierto) y marca su océano.
            long start = 0;
            for (long c = 1; c < map.CellCount; c++)
            {
                if ((double)map.Heights[c] < (double)map.Heights[start])
                {
                    start = c;
                }
            }
            var ocean = DartSet<long>.Of(new long[] { start });
            var queue = DartList<long>.Of(new long[] { start });
            for (long i = 0; i < queue.Length; i++)
            {
                for (long m = 0; m < 8; m++)
                {
                    long o = (long)map.Neighbors[queue[i] * 8 + m];
                    if (o >= 0 && map.Standable(o, ColossusGait.Ocean) && ocean.Add(o))
                    {
                        queue.Add(o);
                    }
                }
            }
            // Costas que dan a ese océano (agua de mar al lado y su agua honda a
            // menos de 4 holguras), una por continente.
            var coast = new DartMap<long, long>();
            for (long c = 0; c < map.CellCount; c++)
            {
                if ((long)map.Kinds[c] != CellKind.Land.Index)
                {
                    continue;
                }
                long k = (long)map.Continents[c];
                if (coast.ContainsKey(k))
                {
                    continue;
                }
                bool shore = false;
                for (long m = 0; m < 8 && (!shore); m++)
                {
                    long o = (long)map.Neighbors[c * 8 + m];
                    shore = o >= 0 && map.IsSea(o);
                }
                if (!shore)
                {
                    continue;
                }
                var d = map.Direction(c);
                foreach (long o in ocean)
                {
                    if (map.DistanceTo(o, d.X, d.Y, d.Z) < TitanCourse.AimSlack * 3.5)
                    {
                        coast[k] = c;
                        break;
                    }
                }
            }
            Comprobar.Expect(coast.Length, Comprobar.GreaterThan(1L));
            foreach (long c in coast.Values)
            {
                var t = map.Direction(c);
                var r = ColossusPlan.Toward(map, map.Direction(start), t, seed, ColossusGait.Ocean);
                Comprobar.Expect(r, Comprobar.IsNotNull, reason: $"a la costa de {(long)map.Continents[c]}");
                Comprobar.Expect(map.DistanceTo(cellOf(((Vector3)(object)r.Points.Last)), t.X, t.Y, t.Z), Comprobar.LessThanOrEqualTo(TitanCourse.AimSlack * 4L));
            }
        });
        Comprobar.Test("nadando: medio hundido, el lomo afuera, a la mitad y sin pisadas", () =>
        {
            const double r = 12500.0;
            var k = ColossusKind.Tortuga;
            var route = ColossusPlan.SkyLine(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(System.Math.Sin(4000L / r), System.Math.Cos(4000L / r), 0.0), r);
            // Fondo hondo (mar) y el de tierra que nada, como en el juego.
            double sink = k.RimY * k.Scale * 0.85;
            ColossusWalker make()
            {
                return new ColossusWalker(route, (Vector3 _1) => r - 300L, speed: 3.0, scale: k.Scale, dims: k.Dims);
            }
            var swim = make();
            swim.SwimWater = r;
            swim.SwimFloor = r - sink;
            var dry = new ColossusWalker(route, (Vector3 _1) => r, speed: 3.0, scale: k.Scale, dims: k.Dims);
            for (long i = 0; i < 1800; i++)
            {
                swim.Update((double)1L / 30L);
                dry.Update((double)1L / 30L);
                if (i > 300)
                {
                    // El borde del lomo, siempre sobre el agua.
                    long b = ColossusShape.Body * 12;
                    var o = Vector3.Create(swim.Frames[b], swim.Frames[b + 1], swim.Frames[b + 2]);
                    double rim = o.Length - k.Dims.HipHeight * k.Scale + k.RimY * k.Scale;
                    Comprobar.Expect(rim, Comprobar.GreaterThan(r + 5L));
                }
            }
            Comprobar.Expect(swim.Swimming, Comprobar.IsTrue);
            Comprobar.Expect(swim.Footfalls, Comprobar.IsEmpty);
            Comprobar.Expect(swim.CurrentSpeed / dry.CurrentSpeed, Comprobar.CloseTo(0.5, 0.05));
        });
    }
}
