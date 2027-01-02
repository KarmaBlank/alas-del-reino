// Traducido de features/colossi/domain/colossus_plan.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


public static partial class ColossusPlan
{
    /// <summary>Cómo camina: de tierra, de [ColossusShape.height] de alto.</summary>
    public static readonly ColossusGait Gait = ColossusGait.Land(ColossusShape.Height);
    /// <summary>Rapidez de crucero (u/s), la de `firstSighting`.</summary>
    public const double Speed = 3.0;
    /// <summary>Las especies de tierra de los otros continentes, en rueda (§12.1).</summary>
    public static readonly DartList<ColossusKind> LandKinds = DartList<ColossusKind>.Unmodifiable(new ColossusKind[]
    {
        ColossusKind.Escarcha,
        ColossusKind.Arboleda,
        ColossusKind.Cresta,
        ColossusKind.Duna,
    });
    /// <summary>Cuántos de mar y de cielo (§12.1).</summary>
    public const long SeaCount = 3;
    /// <summary>Cuántos de mar y de cielo (§12.1).</summary>
    public const long SkyCount = 3;
    /// <summary>
    /// Distancia del viajero a la que empieza el primero de cielo (u): a
    /// 3 u/s le pasa por encima a los ~2 min (§12.4; a los 5 min no se
    /// alcanzaba a ver).
    /// </summary>
    public const double SkyFirstStart = 400.0;

    /// <summary>
    /// Arma el mapa de costo y la primera ruta, a la vista de [viewer]
    /// (dirección). ~1 s: en un isolate.
    /// </summary>
    public static (TerrainCostMap, ColossusRoute) First(PlanetConfig config, DartList<ProtectedZone> zones, Vector3 viewer)
    {
        var map = TerrainCostMap.Build(config, zones: zones);
        var finder = new ColossusPathfinder(map, seed: config.Seed);
        return (map, finder.FirstSighting(viewer, Gait, speed: Speed));
    }

    /// <summary>
    /// La ruta siguiente, desde [from] (dirección) hasta una celda al azar
    /// de un corredor de su continente a 2–8 km (o, si no hay, cualquier
    /// celda caminable a esa distancia). [leg]: cuántas rutas lleva (para
    /// que cada una sea distinta y la misma en cualquier máquina).
    /// </summary>
    public static ColossusRoute Next(TerrainCostMap map, Vector3 from, long seed, long leg, ColossusGait gait = null)
    {
        var g = gait ?? ColossusPlan.Gait;
        var rng = new DartRandom(seed * 7919 + leg * 104729);
        var finder = new ColossusPathfinder(map, seed: seed);
        long here = map.CellOf(from.X, from.Y, from.Z);
        long continent = (long)map.Continents[here];
        DartList<long> candidates = new DartList<long>();
        Corridor corridor = g.Sea ? (Corridor)(null) : (Corridor)(map.Corridors[continent]);
        if (corridor is not null)
        {
            foreach (long c in corridor.Cells)
            {
                double d = map.Distance(here, c);
                if (d > 2000L && d < 8000L)
                {
                    candidates.Add(c);
                }
            }
        }
        if (candidates.IsEmpty)
        {
            for (long c = 0; c < map.CellCount; c++)
            {
                // Los de mar van por cualquier mar (§12.3).
                if ((!g.Sea) && ((long)map.Continents[c] != continent))
                {
                    continue;
                }
                if (!map.Standable(c, g))
                {
                    continue;
                }
                double d = map.Distance(here, c);
                if (d > 2000L && d < 8000L)
                {
                    candidates.Add(c);
                }
            }
        }
        // Unos intentos: un destino puede quedar encerrado.
        for (long t = 0; t < 6 && candidates.IsNotEmpty; t++)
        {
            long c = candidates[rng.NextInt(candidates.Length)];
            var route = finder.FindPath(from, map.Direction(c), g);
            if ((route is not null) && route.Length > 500L)
            {
                return route;
            }
        }
        return null;
    }

    /// <summary>
    /// Las de tierra de los otros continentes en el planeta cargado: las
    /// de siempre en modo clásico; en uno generado, las suyas sin la del
    /// inicio (`fauna_por_planeta.md` §7).
    /// </summary>
    public static DartList<ColossusKind> LandKindsNow
    {
        get
        {
            if (TitanForms.Active is null)
            {
                return LandKinds;
            }
            var mine = D.Build(new DartList<ColossusKind>(), l1_ =>
            {
                foreach (var k in TitanForms.KindsOf(TitanRealm.Tierra))
                {
                    if (k != ColossusKind.Tortuga)
                    {
                        l1_.Add(k);
                    }
                }
            });
            return mine.IsEmpty ? DartList<ColossusKind>.Unmodifiable(new ColossusKind[] { ColossusKind.Tortuga }) : mine;
        }
    }

    /// <summary>
    /// El bioma pesa (`fauna_por_planeta.md` §7.1): en un planeta generado,
    /// la serpiente de montaña va al continente cuyo corredor va más alto y
    /// el excavador al más seco y caliente. Continente → especie.
    /// </summary>
    public static DartMap<long, ColossusKind> _byBiome(TerrainCostMap map, DartList<Corridor> all, long start, System.Func<Vector3, Climate> climate)
    {
        var @out = new DartMap<long, ColossusKind>();
        if (TitanForms.Active is null)
        {
            return @out;
        }
        var kinds = LandKindsNow;
        ColossusKind slot(TitanArchetype a)
        {
            foreach (var k in kinds)
            {
                if (k.Form.Archetype == a)
                {
                    return k;
                }
            }
            return null;
        }
        var open = D.Build(new DartList<Corridor>(), l2_ =>
        {
            foreach (var c in all)
            {
                if (c.Continent != start)
                {
                    l2_.Add(c);
                }
            }
        });
        double high(Corridor c)
        {
            double sum = 0.0;
            foreach (long cell in c.Cells)
            {
                sum += (double)map.Heights[cell];
            }
            return c.Cells.IsEmpty ? 0.0 : sum / c.Cells.Length;
        }
        double dry(Corridor c)
        {
            if ((climate is null) || c.Cells.IsEmpty)
            {
                return 0.0;
            }
            double sum = 0.0;
            const long n = 5;
            for (long i = 0; i < n; i++)
            {
                long cell = (long)c.Cells[D.DivInt((i * (c.Cells.Length - 1)), (n - 1))];
                var w = climate(map.Direction(cell));
                sum += w.Temperature - w.Humidity;
            }
            return sum / n;
        }
        void place(TitanArchetype a, System.Func<Corridor, double> score)
        {
            var k = slot(a);
            if ((k is null) || open.IsEmpty)
            {
                return;
            }
            var best = ((Corridor)(object)open.First);
            foreach (var c in open)
            {
                if (score(c) > score(best))
                {
                    best = c;
                }
            }
            @out[best.Continent] = k;
            open.Remove(best);
        }
        place(TitanArchetype.MountainSerpent, high);
        place(TitanArchetype.Digger, dry);
        return @out;
    }

    /// <summary>
    /// Los de tierra (§12.1): uno por cada continente con corredor que no
    /// es [startContinent] (el de la tortuga), del corredor más largo al más
    /// corto, cada uno de una punta de su corredor a la otra. La especie
    /// rota por [landKinds]. Determinista.
    /// </summary>
    public static DartList<(string Id, ColossusKind Kind, ColossusRoute Route)> Lands(TerrainCostMap map, long seed, long startContinent, System.Func<Vector3, Climate> climate = null)
    {
        var all = map.Corridors.Values.ToList();
        all.Sort((Corridor a, Corridor b) =>
        {
            long d = D.Compare(b.Length, a.Length);
            return (d != 0) ? d : D.Compare(a.Continent, b.Continent);
        });
        var finder = new ColossusPathfinder(map, seed: seed);
        DartList<(string Id, ColossusKind Kind, ColossusRoute Route)> @out = new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>();
        var picked = _byBiome(map, all, startContinent, climate);
        foreach (var c in all)
        {
            if (c.Continent == startContinent)
            {
                continue;
            }
            var kinds = LandKindsNow;
            var kind = picked[c.Continent] ?? kinds[D.Mod(@out.Length, kinds.Length)];
            var g = ColossusGait.Land(kind.Height);
            var route = finder.FindPath(map.Direction(c.A), map.Direction(c.B), g);
            if ((route is null) || route.Length <= 500L)
            {
                route = Next(map, map.Direction(c.A), seed, c.Continent, gait: g);
            }
            if (route is null)
            {
                continue;
            }
            @out.Add((Id: $"{kind.EnumName}@{c.Continent}", Kind: kind, Route: route));
        }
        return @out;
    }

    /// <summary>
    /// Los de mar (§12.1): [seaCount] en agua honda, lejos uno del otro
    /// (el primero, en el agua honda más cercana a [viewer] si lo hay
    /// (§11.8.1: que pase cerca de la costa del inicio), o al azar por la
    /// semilla; cada siguiente, el más lejano de los ya puestos). Nadan de
    /// ahí a otro mar a 2–8 km ([next]).
    /// </summary>
    public static DartList<(string Id, ColossusKind Kind, ColossusRoute Route)> Seas(TerrainCostMap map, long seed, Vector3 viewer = null)
    {
        var deep = D.Build(new DartList<long>(), l3_ =>
        {
            for (long c = 0; c < map.CellCount; c += 5L)
            {
                if (map.Standable(c, ColossusGait.Ocean))
                {
                    l3_.Add(c);
                }
            }
        });
        if (deep.IsEmpty)
        {
            return new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>();
        }
        var rng = new DartRandom(seed * 31 + 5);
        var kinds = ColossusKind.Of(TitanRealm.Mar);
        DartList<long> picks = new DartList<long>();
        DartList<(string Id, ColossusKind Kind, ColossusRoute Route)> @out = new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>();
        // Una ruta de 2–8 km desde [pick] (null si su mar es chico o cerrado).
        ColossusRoute swim(long pick, long n)
        {
            ColossusRoute route = default;
            for (long leg = 0; leg < 3 && (route is null); leg++)
            {
                route = Next(map, map.Direction(pick), seed, n + 10 * leg, gait: ColossusGait.Ocean);
            }
            return route;
        }
        void add(long pick, ColossusRoute route)
        {
            long n = 100 + @out.Length;
            var kind = kinds[D.Mod(@out.Length, kinds.Length)];
            @out.Add((Id: $"{kind.EnumName}@{n}", Kind: kind, Route: route));
        }
        // El primero, en el agua honda más cercana al inicio donde se pueda
        // nadar (§11.8.1): las más cercanas pueden ser un lago hondo cerrado,
        // así que se prueban en orden (saltando las vecinas de una que falló).
        if (viewer is not null)
        {
            long v = map.CellOf(viewer.X, viewer.Y, viewer.Z);
            var byNear = D.Build(new DartList<long>(), l4_ =>
            {
                l4_.AddAll(deep);
            });
            byNear.Sort((long a, long b) => D.Compare(map.Distance(a, v), map.Distance(b, v)));
            DartList<long> failed = new DartList<long>();
            foreach (long c in byNear)
            {
                if (failed.Length >= 10)
                {
                    break;
                }
                if (failed.Any((long f) => map.Distance(c, f) < 800L))
                {
                    continue;
                }
                var route = swim(c, 100L);
                if (route is null)
                {
                    failed.Add(c);
                    continue;
                }
                picks.Add(c);
                add(c, route);
                break;
            }
        }
        // Unos intentos: un mar puede quedar encerrado (se busca el siguiente
        // más lejano).
        for (long tries = 0; @out.Length < SeaCount && tries < 12; tries++)
        {
            long pick = default;
            if (picks.IsEmpty)
            {
                pick = deep[rng.NextInt(deep.Length)];
            }
            else
            {
                long best = -1;
                double far = -1.0;
                foreach (long c in deep)
                {
                    double near = DartDouble.Infinity;
                    foreach (long p in picks)
                    {
                        near = System.Math.Min(near, map.Distance(c, p));
                    }
                    if (near > far)
                    {
                        far = near;
                        best = c;
                    }
                }
                if (best < 0 || far < 3000L)
                {
                    break;
                }
                pick = best;
            }
            picks.Add(pick);
            var route = swim(pick, 100 + @out.Length);
            if (route is null)
            {
                continue;
            }
            add(pick, route);
        }
        return @out;
    }

    /// <summary>
    /// En línea de [from] por encima de [viewer] (direcciones) y 2 km más
    /// allá (§12.4: su sombra le pasa por encima).
    /// </summary>
    public static ColossusRoute SkyOver(Vector3 from, Vector3 viewer, double radius)
    {
        var a = from.Normalized();
        var v = viewer.Normalized();
        // El rumbo con que llega, en el viajero.
        var dir = v - a;
        dir.Sub(v * dir.Dot(v));
        if (dir.Length2 < 1e-12)
        {
            return SkyNext(a, 0L, 0L, radius);
        }
        dir.Normalize();
        double ang = 2000L / radius;
        var beyond = ((v * System.Math.Cos(ang)) + (dir * System.Math.Sin(ang)));
        beyond.Normalize();
        var first = SkyLine(a, v, radius);
        return new ColossusRoute(D.Build(new DartList<Vector3>(), l5_ =>
        {
            l5_.AddAll(first.Points);
            l5_.AddAll(SkyLine(v, beyond, radius).Points.Skip(1L));
        }), radius);
    }

    /// <summary>
    /// Los de cielo (§12.1): [skyCount] repartidos por un gran círculo al
    /// azar (a 120° uno del otro), cada uno en línea a 2–8 km ([skyNext]).
    /// El primero, si hay [viewer], empieza a [skyFirstStart] de él y le
    /// pasa por encima (§12.4: que se vea su gran sombra al empezar).
    /// </summary>
    public static DartList<(string Id, ColossusKind Kind, ColossusRoute Route)> Skies(long seed, double radius, Vector3 viewer = null)
    {
        var rng = new DartRandom(seed * 37 + 11);
        var a = _randomDir(rng);
        var axis = a.Cross(_randomDir(rng));
        if (axis.Length2 < 1e-6)
        {
            axis = a.Cross(Vector3.Create(0.0, 1.0, 0.3));
        }
        axis.Normalize();
        var kinds = ColossusKind.Of(TitanRealm.Cielo);
        return D.Build(new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>(), l6_ =>
        {
            for (long iLoop = 0; iLoop < SkyCount; iLoop++)
            {
                long i = iLoop;
                l6_.Add(((System.Func<(string Id, ColossusKind Kind, ColossusRoute Route)>)(() =>
                {
                    var kind = kinds[D.Mod(i, kinds.Length)];
                    var from = Quaternion.AxisAngle(axis, (i * 2 * System.Math.PI) / SkyCount).Rotated(a.Clone());
                    from.Normalize();
                    var v = viewer;
                    if ((i == 0) && (v is not null))
                    {
                        // Del lado de un rumbo al azar, a [skyFirstStart] del viajero.
                        var up = v.Normalized();
                        var e = Vector3.Create(0.0, 1.0, 0.0).Cross(up);
                        if (e.Length2 < 1e-6)
                        {
                            e = Vector3.Create(1.0, 0.0, 0.0).Cross(up);
                        }
                        e.Normalize();
                        var n = up.Cross(e);
                        double b = rng.NextDouble() * 2L * System.Math.PI;
                        var side = (e * System.Math.Cos(b)) + (n * System.Math.Sin(b));
                        double ang = SkyFirstStart / radius;
                        var start = ((up * System.Math.Cos(ang)) + (side * System.Math.Sin(ang)));
                        start.Normalize();
                        return (Id: $"{kind.EnumName}@{200 + i}", Kind: kind, Route: SkyOver(start, up, radius));
                    }
                    return (Id: $"{kind.EnumName}@{200 + i}", Kind: kind, Route: SkyNext(from, seed, 200 + i, radius));
                }))());
            }
        });
    }

    public static Vector3 _randomDir(DartRandom rng)
    {
        double z = rng.NextDouble() * 2L - 1L;
        double t = rng.NextDouble() * 2L * System.Math.PI;
        double r = System.Math.Sqrt(1L - z * z);
        return Vector3.Create(r * System.Math.Cos(t), z, r * System.Math.Sin(t));
    }

    /// <summary>
    /// Un vuelo (§12.3): de [from] en línea (gran círculo) a 2–8 km hacia
    /// un rumbo al azar. Sin mapa: al instante y el mismo en cualquier
    /// máquina.
    /// </summary>
    public static ColossusRoute SkyNext(Vector3 from, long seed, long leg, double radius, System.Func<Vector3, double> ground = null)
    {
        if (ground is not null)
        {
            // De seis rumbos, el que menos montaña cruza (§12.3.1): prefiere
            // rodear una cordillera a pasarle por encima.
            ColossusRoute best = null;
            double least = double.PositiveInfinity;
            for (long k = 0; k < 6; k++)
            {
                var one = SkyNext(from, seed, leg + k * 7700001, radius);
                double top = 0;
                for (double s = 0; s <= one.Length; s += 200)
                {
                    // Lo de cerca pesa más: ahí no hay tiempo de subir.
                    top = System.Math.Max(top, (ground(one.At(s)) - radius) * (s < 1500 ? 1.5 : 1.0));
                }
                if (top < least - 50) { least = top; best = one; }
            }
            return best;
        }
        var rng = new DartRandom(seed * 7919 + leg * 104729 + 17);
        var up = from.Normalized();
        var east = Vector3.Create(0.0, 1.0, 0.0).Cross(up);
        if (east.Length2 < 1e-6)
        {
            east = Vector3.Create(1.0, 0.0, 0.0).Cross(up);
        }
        east.Normalize();
        var north = up.Cross(east);
        double bearing = rng.NextDouble() * 2L * System.Math.PI;
        var dir = (east * System.Math.Cos(bearing)) + (north * System.Math.Sin(bearing));
        double d = 2000L + rng.NextDouble() * 6000L;
        double ang = d / radius;
        var to = ((up * System.Math.Cos(ang)) + (dir * System.Math.Sin(ang)));
        to.Normalize();
        return SkyLine(up, to, radius);
    }

    /// <summary>
    /// Línea por el gran círculo de [from] a [to] (direcciones), con un
    /// punto cada ~250 u.
    /// </summary>
    public static ColossusRoute SkyLine(Vector3 from, Vector3 to, double radius)
    {
        var a = from.Normalized();
        var b = to.Normalized();
        double ang = System.Math.Acos(D.Clamp((double)a.Dot(b), -1.0, 1.0));
        long n = System.Math.Max(1L, D.Ceil(((ang * radius) / 250L)));
        double s = System.Math.Sin(ang);
        return new ColossusRoute(D.Build(new DartList<Vector3>(), l7_ =>
        {
            for (long k = 0; k <= n; k++)
            {
                if (s < 1e-9)
                {
                    l7_.Add(a.Clone());
                }
                else
                {
                    l7_.Add(D.Also(((a * (System.Math.Sin((1L - ((double)k / n)) * ang) / s)) + (b * (System.Math.Sin(((double)k / n) * ang) / s))), o8_ => { o8_.Normalize(); }));
                }
            }
        }), radius);
    }

    /// <summary>
    /// «Ir hacia donde miras» (§11.4): de [from] a la celda caminable más
    /// cercana a [target] (direcciones), a ≤ [TitanCourse.aimSlack] u de
    /// él. Null si no hay celda o camino.
    /// </summary>
    public static ColossusRoute Toward(TerrainCostMap map, Vector3 from, Vector3 target, long seed, ColossusGait gait)
    {
        // Los de mar buscan más lejos: entre la orilla y el agua honda puede
        // haber un bajío ancho (llegan a cualquier costa).
        double slack = TitanCourse.AimSlack * (gait.Sea ? 4L : 1L);
        var finder = new ColossusPathfinder(map, seed: seed);
        return finder.FindPathNear(from, target, gait, slack);
    }

    /// <summary>Que lo vea pronto (§11.1): de [from] a 1–3 km de [viewer].</summary>
    public static ColossusRoute Approach(TerrainCostMap map, Vector3 from, Vector3 viewer, long seed, ColossusGait gait)
    {
        return new ColossusPathfinder(map, seed: seed).Approach(from, viewer, gait);
    }

    /// <summary>La tortuga y todos los demás (§12.1) en un solo isolate (~1–2 s).</summary>
    public static (TerrainCostMap, ColossusRoute, DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>) All(PlanetConfig config, DartList<ProtectedZone> zones, Vector3 viewer)
    {
        var (map, first) = First(config, zones, viewer);
        long start = (long)map.Continents[map.CellOf(viewer.X, viewer.Y, viewer.Z)];
        TerrainSampler sampler = (TitanForms.Active is null) ? (TerrainSampler)(null) : (TerrainSampler)(new TerrainSampler(config));
        return (map, first, D.Build(new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>(), l9_ =>
        {
            l9_.AddAll(Lands(map, config.Seed, start, climate: (sampler is null) ? (System.Func<Vector3, Climate>)(null) : (System.Func<Vector3, Climate>)((Vector3 d) => sampler.Climate(d.X, d.Y, d.Z))));
            l9_.AddAll(Seas(map, config.Seed, viewer));
            l9_.AddAll(Skies(config.Seed, map.PlanetRadius, viewer));
        }));
    }
}
