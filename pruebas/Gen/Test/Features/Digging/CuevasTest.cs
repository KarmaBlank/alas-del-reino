// Traducido de test/features/digging/cuevas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasTestLib
{

    /// <summary>
    /// Las cuevas (`picar.md` §13 y §16): una red de túneles de esferas
    /// picadas por región, igual en todas las máquinas por semilla, conectada,
    /// con bocas en las laderas, y que nunca pasa la roca dura ni baja al mar.
    /// </summary>
    public static void MainOf()
    {
        const double sea = 12500.0;
        // Lomas de 20 u de alto cada ~90 u, 40 u sobre el mar.
        double ground(Vector3 d)
        {
            double x = d.X * sea;
            double z = d.Z * sea;
            double y = d.Y * sea;
            return sea + 40L + 20L * System.Math.Sin(x / 15L) * System.Math.Cos((z / 13L) + (y / 17L));
        }
        // Todas las cuevas de una franja de regiones de la cara 0.
        DartList<DigCave> sample(long seed)
        {
            return D.Build(new DartList<DigCave>(), l1_ =>
            {
                for (long a = 20; a < 28; a++)
                {
                    for (long b = 20; b < 28; b++)
                    {
                        if (DigCaves.NetworkOf(seed, (0L, a, b), ground, sea, chance: 0.5) is { } t2_) l1_.Add(t2_);
                    }
                }
            });
        }
        var caves = sample(7L);
        // Desde cuevas v2.1 la red es lo menor (`DigCaves.networkChance` 0,5):
        // la entrada de siempre son las bocas grandes y los barrancos.
        Comprobar.Test(("la mitad de las regiones con lomas tiene su red, y la misma " + "semilla arma las mismas"), () =>
        {
            Comprobar.Expect(caves.Length, Comprobar.InInclusiveRange(25L, 45L));
            var again = sample(7L);
            Comprobar.Expect(again.Length, caves.Length);
            for (long k = 0; k < caves.Length; k++)
            {
                Comprobar.Expect(again[k].Ops, caves[k].Ops);
            }
            var other = sample(8L);
            Comprobar.Expect(other.Map((DigCave c) => c.Region).ToSet(), Comprobar.IsNot(caves.Map((DigCave c) => c.Region).ToSet()));
        });
        Comprobar.Test("ninguna esfera pasa la roca dura ni baja al mar", () =>
        {
            long all = 0;
            long under = 0;
            foreach (var c in caves)
            {
                Comprobar.Expect(c.Ops.Length, Comprobar.GreaterThan(20L));
                foreach (var op in c.Ops)
                {
                    // Las columnas de la caverna suman roca: no cavan.
                    if (op.Kind == DigOpKind.Add)
                    {
                        continue;
                    }
                    var d = op.Center.Normalized();
                    // La caverna es un elipsoide aplanado: su fondo, a su medio alto.
                    double bottom = op.Center.Length - op.Rise;
                    // Las redes van a 12 u o menos; solo pasan más hondo bajo una
                    // pared, que sube más rápido que el túnel (`cuevas_v2.md` §13.11),
                    // y nunca hasta la roca dura.
                    all++;
                    if (ground(d) - bottom > DigCaves.NetworkFloor + 1e-6)
                    {
                        under++;
                    }
                    Comprobar.Expect(ground(d) - bottom, Comprobar.LessThanOrEqualTo(CaveField.BottomFull), reason: $"bajo la roca dura en {D.S(c.Region)}");
                    Comprobar.Expect(bottom, Comprobar.GreaterThanOrEqualTo(sea + DigCaves.SeaGap - 1e-6));
                }
            }
            // (En este terreno, muy ondulado, 18 %: laderas de más de 24°.)
            Comprobar.Expect((double)under / all, Comprobar.LessThan(0.25));
        });
        Comprobar.Test("las cavernas son amplias (picar.md §15.3)", () =>
        {
            var halls = D.Build(new DartList<(DigOp, double)>(), l3_ =>
            {
                foreach (var c in caves)
                {
                    foreach (var op in c.Ops)
                    {
                        if (CavernDecor.IsHall(op))
                        {
                            l3_.Add((op, ((DigOp)(object)c.Ops.First).Radius));
                        }
                    }
                }
            });
            Comprobar.Expect(halls.Length, Comprobar.GreaterThanOrEqualTo(caves.Length * 0.6));
            long big = halls.Where(((DigOp, double) h) => h.Item1.Radius >= 3L).Length;
            Comprobar.Expect((double)big / halls.Length, Comprobar.GreaterThan(0.6));
            // Donde cabe, de 5 u o más (el dueño pidió cavernas).
            long huge = halls.Where(((DigOp, double) h) => h.Item1.Radius >= 5L).Length;
            Comprobar.Expect(huge, Comprobar.GreaterThan(0L));
            foreach (var it4_ in halls)
            {
                var h = it4_.Item1;
                Comprobar.Expect(h.Radius, Comprobar.LessThanOrEqualTo(DigCaves.HallWant + 1e-9));
                // La amplia (no la chica de respaldo): el techo, bajo el suelo de
                // encima.
                if (!h.Flattened)
                {
                    continue;
                }
                double g = ground(h.Center.Normalized());
                // (Con el radio del túnel que llega: los de los costados son hasta
                // 0,85 × el del medio, y las ramas 0,85 × una esfera que ya puede
                // ser 0,85 × el suyo.)
                Comprobar.Expect(g - (h.Center.Length + h.Rise), Comprobar.GreaterThan(0.6 * DigCaves.MinRadius * 0.85 * 0.85 * 0.85 - 0.01));
                // float32 a 12 500 u
                // Más ancha que alta, hasta hallRise de medio alto.
                Comprobar.Expect(h.Rise, Comprobar.LessThanOrEqualTo(DigCaves.HallRise + 1e-9));
                Comprobar.Expect(h.Rise, Comprobar.LessThanOrEqualTo(h.Radius + 1e-9));
            }
        });
        Comprobar.Test("la red está conectada: cada hueco toca a los demás", () =>
        {
            foreach (var c in caves)
            {
                var holes = D.Build(new DartList<DigOp>(), l5_ =>
                {
                    foreach (var o in c.Ops)
                    {
                        if (o.Kind == DigOpKind.Carve)
                        {
                            l5_.Add(o);
                        }
                    }
                });
                Comprobar.Expect(CuevasTestLib.Components(holes), 1L, reason: $"red partida en {D.S(c.Region)}");
            }
        });
        Comprobar.Test(("con el terreno de verdad (semilla 42) la red también queda " + "conectada y sin pasar la roca dura"), () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var @base = DigBase.Of(config);
            double sea2 = config.Radius;
            double real(Vector3 d)
            {
                (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                return g.Wet ? sea2 : g.Radius;
            }
            long n = 0;
            for (long a = 10; a < 40; a += 3L)
            {
                for (long b = 10; b < 40; b += 3L)
                {
                    var c = DigCaves.NetworkOf(42L, (0L, a, b), real, sea2, chance: 0.5);
                    if (c is null)
                    {
                        continue;
                    }
                    n++;
                    var holes = D.Build(new DartList<DigOp>(), l6_ =>
                    {
                        foreach (var o in c.Ops)
                        {
                            if (o.Kind == DigOpKind.Carve)
                            {
                                l6_.Add(o);
                            }
                        }
                    });
                    Comprobar.Expect(CuevasTestLib.Components(holes), 1L, reason: $"red partida en {D.S(c.Region)}");
                    Comprobar.Expect(c.Entrances.Length + c.Shafts.Length, Comprobar.GreaterThan(0L));
                    foreach (var o in holes)
                    {
                        double g = real(o.Center.Normalized());
                        Comprobar.Expect(g - (o.Center.Length - o.Rise), Comprobar.LessThanOrEqualTo(CaveField.BottomFull));
                        Comprobar.Expect(o.Center.Length - o.Rise, Comprobar.GreaterThanOrEqualTo(sea2 + DigCaves.SeaGap - 0.01));
                    }
                }
            }
            Comprobar.Expect(n, Comprobar.GreaterThan(15L));
        });
        Comprobar.Test("cada red tiene bocas en la superficie, en las laderas", () =>
        {
            long slopes = 0;
            foreach (var c in caves)
            {
                Comprobar.Expect(c.Entrances.Length + c.Shafts.Length, Comprobar.GreaterThan(0L));
                Comprobar.Expect(c.Open, Comprobar.IsNotEmpty);
                foreach (var e in c.Entrances)
                {
                    // La primera esfera de la boca asoma sobre el suelo.
                    var op = c.Ops.FirstWhere((DigOp o) => o.Center.DistanceTo(e) < 1e-6);
                    Comprobar.Expect(op.Center.Length + op.Radius, Comprobar.GreaterThan(ground(e.Normalized())));
                    slopes++;
                }
                foreach ((Vector3 Foot, double Radius, Vector3 Top) s in c.Shafts)
                {
                    // El pozo sale arriba del pasto.
                    var top = c.Ops.Where((DigOp o) => (o.Radius == s.Radius) && o.Center.Normalized().DistanceTo(s.Top.Normalized()) < 1e-6);
                    Comprobar.Expect(top.Map((DigOp o) => o.Center.Length).Reduce(System.Math.Max), Comprobar.GreaterThan(ground(s.Top.Normalized()) + 0.3));
                }
            }
            Comprobar.Expect(slopes, Comprobar.GreaterThanOrEqualTo(caves.Length));
        });
        Comprobar.Test("hay cavernas, bifurcaciones, pozos y túneles largos", () =>
        {
            long halls = caves.Fold(0L, (long n, DigCave c) => n + c.Halls.Length);
            long forks = caves.Fold(0L, (long n, DigCave c) => n + c.Junctions.Length);
            long shafts = caves.Fold(0L, (long n, DigCave c) => n + c.Shafts.Length);
            Comprobar.Expect((double)halls / caves.Length, Comprobar.GreaterThanOrEqualTo(2.5));
            Comprobar.Expect((double)forks / caves.Length, Comprobar.GreaterThanOrEqualTo(0.6));
            Comprobar.Expect((double)shafts / caves.Length, Comprobar.InInclusiveRange(0.3, 1.0));
            foreach (var c in caves)
            {
                // Un túnel de punta a punta: más de 150 u de esferas.
                var tube = c.Ops.Where((DigOp o) => (o.Kind == DigOpKind.Carve) && (!o.Flattened));
                Comprobar.Expect(tube.Length * DigCaves.MinRadius * 0.75, Comprobar.GreaterThan(150L));
                Comprobar.Expect(((DigOp)(object)c.Halls.First).Center, c.Chamber);
            }
        });
        Comprobar.Test("las redes vecinas se juntan en el mismo punto del borde", () =>
        {
            var byRegion = D.Build(new DartMap<(long, long, long), DigCave>(), l7_ =>
            {
                foreach (var c in caves)
                {
                    l7_[c.Region] = c;
                }
            });
            long shared = 0;
            foreach (var c in caves)
            {
                var (f, a, b) = c.Region;
                foreach (var it8_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (0L, 1L) }))
                {
                    long da = it8_.Item1;
                    long db = it8_.Item2;
                    var p = DigCaves.LinkPoint(7L, f, a, b, da, db, ground, sea);
                    var q = DigCaves.LinkPoint(7L, f, a + da, b + db, -da, -db, ground, sea);
                    Comprobar.Expect(p is null, q is null);
                    if (p is null)
                    {
                        continue;
                    }
                    Comprobar.Expect(p.DistanceTo(q), Comprobar.LessThan(1e-9));
                    var other = byRegion[(f, a + da, b + db)];
                    if (other is null)
                    {
                        continue;
                    }
                    if ((!c.Links.Contains(p)) || (!other.Links.Contains(p)))
                    {
                        continue;
                    }
                    // Las dos llegan con una esfera justo ahí: un solo túnel.
                    var mine = c.Ops.Where((DigOp o) => o.Center.DistanceTo(p) < 1e-6);
                    var theirs = other.Ops.Where((DigOp o) => o.Center.DistanceTo(p) < 1e-6);
                    Comprobar.Expect(mine, Comprobar.IsNotEmpty);
                    Comprobar.Expect(theirs, Comprobar.IsNotEmpty);
                    Comprobar.Expect(CuevasTestLib.Components(D.Build(new DartList<DigOp>(), l9_ =>
                    {
                        l9_.AddAll(c.Ops);
                        l9_.AddAll(other.Ops);
                    }).Where((DigOp o) => o.Kind == DigOpKind.Carve).ToList()), 1L);
                    shared++;
                }
            }
            Comprobar.Expect(shared, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("adentro se camina y se pica: aire en el túnel, piedra a 12 u", () =>
        {
            foreach (var c in caves.Take(5L))
            {
                // Una esfera de túnel lejos de las cavernas (sus columnas suman roca).
                var tube = D.Build(new DartList<DigOp>(), l10_ =>
                {
                    foreach (var o in c.Ops)
                    {
                        if ((o.Kind == DigOpKind.Carve) && (!o.Flattened) && (!c.Open.Contains(o)) && c.Halls.Every((DigOp h) => h.Center.DistanceTo(o.Center) > h.Radius + o.Radius + 2L))
                        {
                            l10_.Add(o);
                        }
                    }
                });
                var mid = tube[D.DivInt(tube.Length, 3)];
                var d = mid.Center.Normalized();
                double g = ground(d);
                var ops = c.Ops;
                // En el centro del túnel, aire; bajo el piso, roca.
                Comprobar.Expect(DigOps.DensityWith(g, mid.X, mid.Y, mid.Z, ops), Comprobar.LessThan(0L));
                // El piso: la primera roca bajo el centro (las esferas se
                // solapan, el piso puede estar un poco más abajo que una sola).
                double dens(double r)
                {
                    return DigOps.DensityWith(g, d.X * r, d.Y * r, d.Z * r, ops);
                }
                double? floor = DigOps.SurfaceBelow(dens, mid.Center.Length, g - DigOps.MaxDepth - 0.6);
                Comprobar.Expect(floor, Comprobar.IsNotNull);
                Comprobar.Expect(mid.Center.Length - floor.Value, Comprobar.LessThan(mid.Radius * 2L));
                // Picar el piso de la cueva se puede salvo que ya sea la roca dura
                // (el fondo de las cuevas hondas, §3.1).
                double hit = floor.Value - 0.08;
                Comprobar.Expect(DigOps.CarveAt(d * hit, g) is null, g - hit >= DigOps.MaxDepth + 0.05);
                Comprobar.Expect(g - floor.Value, Comprobar.LessThanOrEqualTo(DigOps.MaxDepth + 0.05));
            }
        });
        Comprobar.Test("las regiones cercanas incluyen la propia y se arman rápido", () =>
        {
            var p = VoxelGrid.Direction(0L, (-1L) + ((24.5 * 2L) / DigCaves.Regions), (-1L) + ((24.5 * 2L) / DigCaves.Regions)) * sea;
            var rs = DigCaves.RegionsNear(p, 150.0);
            Comprobar.Expect(rs, Comprobar.Contains(DigCaves.RegionOf(p.Normalized())));
            var sw = new DartStopwatch();
            sw.Start();
            DigCaves.Near(7L, p, 150.0, ground, sea);
            Comprobar.Expect(sw.ElapsedMilliseconds, Comprobar.LessThan(50L));
        });
        Comprobar.Test(("en las operaciones: antes que todas, sin guardarse, hierba solo " + "en la boca"), () =>
        {
            var c = ((DigCave)(object)caves.First);
            var o = new DigOps(sea);
            var mine = DigOp.Carve(c.Ops[3].Center);
            o.Push(mine);
            o.SetNatural(c.Ops, open: c.Open);
            Comprobar.Expect(c.Open, Comprobar.IsNotEmpty);
            Comprobar.Expect(c.Open.Length, Comprobar.LessThan(c.Ops.Length));
            Comprobar.Expect(((DigOp)(object)o.All.First), ((DigOp)(object)c.Ops.First));
            Comprobar.Expect(((DigOp)(object)o.All.Last), mine);
            Comprobar.Expect(o.IsNatural(c.Ops[5]), Comprobar.IsTrue);
            Comprobar.Expect(o.IsNatural(mine), Comprobar.IsFalse);
            // El trozo de una esfera enterrada la tiene, antes que las propias.
            var buried = c.Ops.FirstWhere((DigOp op) => !c.Open.Contains(op));
            long k = D.L(o.Touched(buried).First);
            Comprobar.Expect(o.Chunks, Comprobar.Contains(k));
            // Preguntar por uno da lo mismo que armar el conjunto entero.
            foreach (long x in D.Build(new DartList<long>(), l11_ =>
            {
                l11_.AddAll(o.Chunks);
                for (long i = 1; i < 400; i++)
                {
                    l11_.Add(k + i);
                }
            }))
            {
                Comprobar.Expect(o.HasOps(x), o.Chunks.Contains(x));
            }
            Comprobar.Expect(o.OpsFor(k), Comprobar.Contains(buried));
            // El guardado no las lleva; cargar no las borra.
            var j = o.ToJson();
            Comprobar.Expect((D.AsList<object>(j["ops"])).Length, 1L);
            o.LoadJson(j);
            Comprobar.Expect(o.Natural.Length, c.Ops.Length);
            // La hierba: la boca sí, lo enterrado no.
            var m = ((DigOp)(object)c.Open.First);
            Comprobar.Expect(o.BareAt(m.Center), Comprobar.IsTrue);
            var b = buried.Center;
            var far = new DigOps(sea);
            far.SetNatural(DartList<DigOp>.Of(new DigOp[] { buried }));
            Comprobar.Expect(far.BareAt(b), Comprobar.IsFalse);
            Comprobar.Expect(far.Nearest(b), Comprobar.IsEmpty);
            Comprobar.Expect(far.IsEmpty, Comprobar.IsFalse);
            o.Clear();
            Comprobar.Expect(o.Natural, Comprobar.IsEmpty);
        });
        Comprobar.Test(("el índice del pasto se arma por partes: igual que de cero y sin " + "tirones al llegar cuevas (rendimiento, 2026-12-14)"), () =>
        {
            var o = new DigOps(sea);
            var rnd = new DartRandom(3L);
            // Puntos de prueba alrededor de las bocas y de lo picado.
            DartList<Vector3> probes = new DartList<Vector3>();
            foreach (var c in caves.Take(4L))
            {
                foreach (var m in c.Open.Take(20L))
                {
                    for (long i = 0; i < 6; i++)
                    {
                        probes.Add(m.Center + (Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5) * (m.Radius * 3L)));
                    }
                }
            }
            var mine = DigOp.Carve(((DigOp)(object)((DigCave)(object)caves.First).Open.First).Center + Vector3.Create(0.0, 0.5, 0.0));
            DartList<bool> answers()
            {
                return D.Build(new DartList<bool>(), l12_ =>
                {
                    foreach (var p in probes)
                    {
                        l12_.Add(o.BareAt(p));
                    }
                });
            }
            DartList<bool> fresh()
            {
                o.RebuildBare();
                return answers();
            }
            // Armado una vez, después solo lo que entra o sale.
            o.SetNatural(caves[0].Ops, open: caves[0].Open);
            answers();
            long worst = 0;
            for (long n = 1; n <= 4; n++)
            {
                var ops = D.Build(new DartList<DigOp>(), l13_ =>
                {
                    foreach (var c in caves.Take(n))
                    {
                        l13_.AddAll(c.Ops);
                    }
                });
                var open = D.Build(new DartSet<DigOp>(), l14_ =>
                {
                    foreach (var c in caves.Take(n))
                    {
                        l14_.AddAll(c.Open);
                    }
                });
                var changed = o.SetNatural(ops, open: open);
                Comprobar.Expect(changed.Length, caves[n - 1].Open.Length - ((n == 1) ? caves[0].Open.Length : 0L));
                var sw = new DartStopwatch();
                sw.Start();
                var inc = answers();
                worst = System.Math.Max(worst, sw.ElapsedMicroseconds);
                Comprobar.Expect(inc, fresh());
            }
            o.Push(mine);
            o.PushPending("a-1", DigOp.Carve(((Vector3)(object)probes.First)));
            Comprobar.Expect(answers(), fresh());
            // Al confirmarse, la pendiente sale del índice y entra la numerada.
            o.Confirm(1L, DigOp.Carve(((Vector3)(object)probes.First)), id: "a-1");
            Comprobar.Expect(answers(), fresh());
            // Se van las cuevas: sus bocas salen.
            o.SetNatural(caves[1].Ops, open: caves[1].Open);
            Comprobar.Expect(answers(), fresh());
            Comprobar.Expect(worst, Comprobar.LessThan(20000L));
        });
        Comprobar.Test("bajo techo de roca oscurece; en un pozo abierto no", () =>
        {
            // Al aire y apenas bajo el suelo: nada.
            Comprobar.Expect(DigOps.RoofCover(100.0, 100.0, 101.0), 0L);
            Comprobar.Expect(DigOps.RoofCover(100.0, 100.0, 99.9), 0L);
            // Pozo abierto: lo de más arriba es el fondo, bajo la cámara.
            Comprobar.Expect(DigOps.RoofCover(100.0, 90.0, 91.0), 0L);
            // Túnel: roca encima; sube suave hasta 1.
            double a = DigOps.RoofCover(100.0, 100.0, 99.2);
            double b = DigOps.RoofCover(100.0, 100.0, 98.5);
            Comprobar.Expect(a, Comprobar.GreaterThan(0L));
            Comprobar.Expect(b, Comprobar.GreaterThan(a));
            Comprobar.Expect(DigOps.RoofCover(100.0, 100.0, 96.0), 1L);
            // En la cueva de verdad, a media hondura.
            var c = ((DigCave)(object)caves.First);
            long hallAt = c.Ops.IndexWhere(CavernDecor.IsHall);
            var mid = c.Ops[D.DivInt(((hallAt > 0) ? hallAt : c.Ops.Length), 2)];
            var d = mid.Center.Normalized();
            double g = ground(d);
            double dens(double r)
            {
                return DigOps.DensityWith(g, d.X * r, d.Y * r, d.Z * r, c.Ops);
            }
            double top = DigOps.SurfaceBelow(dens, g + 3.6, g - 13L).Value;
            Comprobar.Expect(DigOps.RoofCover(g, top, mid.Center.Length), Comprobar.GreaterThan(0.5));
        });
        Comprobar.Test("la caverna aplanada: elipsoide de pared exacta, la esfera igual", () =>
        {
            var c = Vector3.Create(0.0, sea - 6L, 0.0);
            var hall = DigOp.Carve(c, radius: 6.0, rise: 4.0);
            Comprobar.Expect(hall.Flattened, Comprobar.IsTrue);
            Comprobar.Expect(hall.Rise, Comprobar.CloseTo(4L, 1e-9));
            // La pared: a 6 u de lado y a 4 u arriba y abajo.
            Comprobar.Expect(System.Math.Abs(hall.CarveDistance(6.0, sea - 6L, 0.0)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(System.Math.Abs(hall.CarveDistance(0.0, sea - 2L, 0.0)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(System.Math.Abs(hall.CarveDistance(0.0, sea - 10L, 0.0)), Comprobar.LessThan(1e-6));
            // A 5 u arriba ya es piedra (una esfera de 6 la cavaba).
            Comprobar.Expect(hall.Apply(1.0, 0.0, sea - 1L, 0.0, sea - 1L), Comprobar.GreaterThan(0L));
            Comprobar.Expect(hall.Apply(1.0, 0.0, sea - 3L, 0.0, sea - 3L), Comprobar.LessThan(0L));
            Comprobar.Expect(hall.Drop(0.0), Comprobar.CloseTo(4L, 1e-9));
            Comprobar.Expect(hall.Drop(6.0), Comprobar.CloseTo(0L, 1e-9));
            // Va y vuelve igual (al isolate de la malla).
            Comprobar.Expect(DigOp.FromList(hall.ToList()), hall);
            // Lo picado por el jugador sigue siendo esfera (plane 0).
            var hit = DigOp.Carve(c, radius: 0.25);
            Comprobar.Expect(hit.Flattened, Comprobar.IsFalse);
            Comprobar.Expect(hit.Plane, 0L);
            Comprobar.Expect(System.Math.Abs(hit.CarveDistance(0.0, sea - 5.75, 0.0)), Comprobar.LessThan(1e-6));
        });
    }

    /// <summary>Cuántos grupos de huecos que se tocan hay en [holes].</summary>
    public static long Components(DartList<DigOp> holes)
    {
        var parent = DartList<long>.Generate(holes.Length, (long i) => i);
        long find(long i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }
        for (long i = 0; i < holes.Length; i++)
        {
            var a = holes[i];
            for (long j = i + 1; j < holes.Length; j++)
            {
                var b = holes[j];
                double reach = a.Radius + b.Radius;
                if (System.Math.Abs((a.X - b.X)) > reach || System.Math.Abs((a.Y - b.Y)) > reach || System.Math.Abs((a.Z - b.Z)) > reach)
                {
                    continue;
                }
                // El centro de una, adentro de la otra crecida un 90 % de la suya.
                bool c = a.CarveDistance(b.X, b.Y, b.Z) < 0.9 * b.Rise || b.CarveDistance(a.X, a.Y, a.Z) < 0.9 * a.Rise;
                if (c)
                {
                    parent[find(i)] = find(j);
                }
            }
        }
        return D.Build(new DartSet<long>(), l15_ =>
        {
            for (long i = 0; i < holes.Length; i++)
            {
                l15_.Add(find(i));
            }
        }).Length;
    }
}
