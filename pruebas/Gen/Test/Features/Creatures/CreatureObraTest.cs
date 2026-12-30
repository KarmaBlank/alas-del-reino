// Traducido de test/features/creatures/creature_obra_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class CreatureObraTestLib
{
    /// <summary>
    /// `criaturas.md` §4.7.5 y §7.2.3: las criaturas no atraviesan la obra
    /// (paredes, pisos altos y techos) y la compañera la rodea para seguirte.
    /// Piezas de verdad (`PieceRecords`), en una base sobre suelo liso.
    /// </summary>
    public const double _r = 12500.0;
    public const double C = 0.7;
    public const double Lv = 0.735;
    public static readonly BuildBase Base = new BuildBase(1L, Vector3.Create(0.0, CreatureObraTestLib._r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");

    public static BaseFrame F
    {
        get => CreatureObraTestLib.Base.Frame;
    }

    public static PieceRecord Pc(string t, double x, double z, double h = 0.0, double yaw = 0.0)
    {
        return new PieceRecord(id: 0L, @base: 1L, type: t, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
    }

    /// <summary>
    /// Lo sólido para las criaturas, como en el juego: las formas de siempre
    /// y las que solo chocan ellas (pisos altos y techos).
    /// </summary>
    public static System.Func<Vector3, double, Vector3> SolidsOf(DartList<PieceRecord> raw, DartSet<long> open = null)
    {
        open ??= new DartSet<long>();
        var ps = D.Build(new DartList<PieceRecord>(), l1_ =>
        {
            foreach (var it2_ in raw.Indexed)
            {
                long i = it2_.Item1;
                var p = it2_.Item2;
                l1_.Add(new PieceRecord(id: i + 1, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
            }
        });
        var all = new SceneryObstacles();
        all.Put("base", PieceRecords.Solids(CreatureObraTestLib.Base, ps, open: D.Build(new DartSet<long>(), l3_ =>
        {
            foreach (var p in ps)
            {
                if (open.Contains(p.Id - 1))
                {
                    l3_.Add(p.Id);
                }
            }
        }), groundAt: (double _1, double _2) => 0.0));
        all.Put("bichos", PieceRecords.CreatureSolids(CreatureObraTestLib.Base, ps));
        return all.Push;
    }

    /// <summary>
    /// Una pared de [n] celdas a lo largo del este en z = [z], de [levels]
    /// pisos.
    /// </summary>
    public static DartList<PieceRecord> WallX(double z, long from, long to, long levels = 2)
    {
        return D.Build(new DartList<PieceRecord>(), l4_ =>
        {
            for (long i = from; i <= to; i++)
            {
                for (long l = 0; l < levels; l++)
                {
                    l4_.Add(CreatureObraTestLib.Pc(Pieces.Pared, i * CreatureObraTestLib.C, z, h: l * CreatureObraTestLib.Lv));
                }
            }
        });
    }

    /// <summary>Lo mismo a lo largo del norte en x = [x].</summary>
    public static DartList<PieceRecord> WallZ(double x, long from, long to, long levels = 2)
    {
        return D.Build(new DartList<PieceRecord>(), l5_ =>
        {
            for (long j = from; j <= to; j++)
            {
                for (long l = 0; l < levels; l++)
                {
                    l5_.Add(CreatureObraTestLib.Pc(Pieces.Pared, x, j * CreatureObraTestLib.C, h: l * CreatureObraTestLib.Lv, yaw: System.Math.PI / 2L));
                }
            }
        });
    }

    /// <summary>
    /// Una casa de 3 × 3 celdas centrada en (0, [z]), de [levels] pisos;
    /// [door]: una puerta en la pared de −z. (De un piso: una pared alta
    /// sobre la puerta, sin piso al lado, baja su faldón hasta el suelo y
    /// tapa el hueco, `PieceRecords._skirt`.)
    /// </summary>
    public static DartList<PieceRecord> House(double z, bool door = false, long levels = 2)
    {
        return D.Build(new DartList<PieceRecord>(), l6_ =>
        {
            for (long i = -1; i <= 1; i++)
            {
                for (long l = 0; l < levels; l++)
                {
                    l6_.AddAll(D.Build(new DartList<PieceRecord>(), l7_ =>
                    {
                        if (!(door && (i == 0) && (l == 0)))
                        {
                            l7_.Add(CreatureObraTestLib.Pc(Pieces.Pared, i * CreatureObraTestLib.C, z - 1.5 * CreatureObraTestLib.C, h: l * CreatureObraTestLib.Lv));
                        }
                        l7_.Add(CreatureObraTestLib.Pc(Pieces.Pared, i * CreatureObraTestLib.C, z + 1.5 * CreatureObraTestLib.C, h: l * CreatureObraTestLib.Lv));
                        l7_.Add(CreatureObraTestLib.Pc(Pieces.Pared, (-1.5) * CreatureObraTestLib.C, z + i * CreatureObraTestLib.C, h: l * CreatureObraTestLib.Lv, yaw: System.Math.PI / 2L));
                        l7_.Add(CreatureObraTestLib.Pc(Pieces.Pared, 1.5 * CreatureObraTestLib.C, z + i * CreatureObraTestLib.C, h: l * CreatureObraTestLib.Lv, yaw: System.Math.PI / 2L));
                    }));
                }
            }
            if (door)
            {
                l6_.Add(CreatureObraTestLib.Pc(Pieces.Puerta, 0.0, z - 1.5 * CreatureObraTestLib.C));
            }
            for (long i = -1; i <= 1; i++)
            {
                for (long j = -1; j <= 1; j++)
                {
                    l6_.Add(CreatureObraTestLib.Pc(Pieces.Suelo, i * CreatureObraTestLib.C, z + j * CreatureObraTestLib.C));
                }
            }
        });
    }

    public static Vector3 GroundAt(Vector3 p)
    {
        return p.Normalized() * CreatureObraTestLib._r;
    }

    public static CreatureBody BodyOf(SpeciesDef s, Vector3 start, Vector3 heading, System.Func<Vector3, double, Vector3> solids)
    {
        var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: start + (CreatureObraTestLib.F.Up * 0.6), heading: heading, ground: LocalGround.Fit(start, CreatureObraTestLib.GroundAt, up: CreatureObraTestLib.F.Up, reach: 1.0));
        b.GroundSource = (Vector3 probe, double reach) => LocalGround.Fit(probe, CreatureObraTestLib.GroundAt, up: probe.Normalized(), reach: reach);
        b.FootQuery = CreatureObraTestLib.GroundAt;
        b.Solids = solids;
        return b;
    }

    /// <summary>Camina [seconds] s hacia [goal] (derecho, o por [route]).</summary>
    public static (double Dist, Vector3 End, double Over, double Planted, double Spine) Walk(SpeciesDef s, System.Func<Vector3, double, Vector3> solids, Vector3 start, Vector3 goal, SolidRoute route = null, double seconds = 10.0)
    {
        var b = CreatureObraTestLib.BodyOf(s, start, (goal - start).Normalized(), solids);
        double w = b.HalfWidth;
        // Como `CreatureController._bodyBlocked` para el camino
        // ([SolidRoute.widthShare] del ancho).
        bool blocked(Vector3 g2)
        {
            var up = g2.Normalized();
            double r = SolidRoute.WidthShare * w;
            double back = System.Math.Max(w + 0.05, b.Genome.LegLength * 0.85);
            return (solids(g2 + (up * (r + 0.02)), r) is not null) || (solids(g2 + (up * back), r) is not null);
        }
        double spine = 0.0;
        double planted = 0.0;
        double over = 0.0;
        long legStart = b.Spine.Count;
        double sp = 1.5 * System.Math.Max(0.6, s.MaxSize);
        for (long i = 0; i < seconds * 60L; i++)
        {
            var to = goal - b.Center;
            to.Sub(CreatureObraTestLib.F.Up * to.Dot(CreatureObraTestLib.F.Up));
            Vector3 dir = (to.Length < 0.4) ? (Vector3)(null) : (Vector3)(to.Normalized());
            if ((route is not null) && (dir is not null))
            {
                dir = route.Steer((double)1L / 60L, from: b.Center, goal: goal, up: CreatureObraTestLib.F.Up, cell: D.Clamp((double)w, 0.25, 0.6), blocked: blocked, ground: CreatureObraTestLib.GroundAt);
            }
            b.DesiredVelocity.SetFrom((dir is null) ? new Vector3(default(Vector3.CtorZero)) : dir * sp);
            b.Step((double)1L / 60L);
            var hs = b.HitSpheres();
            double worst = 0.0;
            for (long j = 0; j < hs.Length; j++)
            {
                var (_, p, r) = hs[j];
                var push = solids(p, r);
                if (push is null)
                {
                    continue;
                }
                double d = push.Length;
                worst = System.Math.Max(worst, d);
                if (j < legStart)
                {
                    spine = System.Math.Max(spine, d);
                }
                else
                {
                    long leg = D.DivInt((j - legStart), 2);
                    if (leg < b.Feet.Length && (!b.Feet[leg].Swinging))
                    {
                        planted = System.Math.Max(planted, d);
                    }
                }
            }
            if (worst > 0.1)
            {
                over += (double)1L / 60L;
            }
        }
        var end = b.Center;
        var g = goal - end;
        g.Sub(CreatureObraTestLib.F.Up * g.Dot(CreatureObraTestLib.F.Up));
        return (Dist: g.Length, End: end, Over: over, Planted: planted, Spine: spine);
    }

    public static void MainOf()
    {
        var legged = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && ((s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped))).ToList();
        legged.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(a.MaxSize, b.MaxSize));
        // Una chica, una del medio, la más grande y los ciervos (el de la foto
        // del dueño era un ciervo grande).
        var some = D.Build(new DartSet<SpeciesDef>(), l8_ =>
        {
            l8_.Add(legged[D.DivInt(legged.Length, 4)]);
            l8_.Add(legged[D.DivInt(legged.Length, 2)]);
            l8_.Add(((SpeciesDef)(object)legged.Last));
            l8_.AddAll(legged.Where((SpeciesDef s) => DartString.StartsWith(s.Name, "Ciervo")));
        }).ToList();
        void expectOut((double Dist, Vector3 End, double Over, double Planted, double Spine) r, string why)
        {
            Comprobar.Expect(r.Spine, Comprobar.LessThan(0.1), reason: $"{why}: columna o cabeza");
            Comprobar.Expect(r.Planted, Comprobar.LessThan(0.1), reason: $"{why}: pata apoyada");
            // Una pata en el aire puede rozar la punta de una pared un instante.
            Comprobar.Expect(r.Over, Comprobar.LessThan(0.4), reason: $"{why}: tiempo adentro");
        }
        Comprobar.Group("No atraviesa la obra (§4.7.5)", () =>
        {
            System.Func<Vector3, double, Vector3> wall = CreatureObraTestLib.SolidsOf(CreatureObraTestLib.WallX(3.0, -5L, 5L));
            foreach (var s in some)
            {
                Comprobar.Test($"{s.Name}: una pared de dos pisos de frente, a 45° y de costado", () =>
                {
                    expectOut(CreatureObraTestLib.Walk(s, wall, CreatureObraTestLib.F.ToWorld(0.3, 0.0), CreatureObraTestLib.F.ToWorld(0.3, 8.0)), "de frente");
                    expectOut(CreatureObraTestLib.Walk(s, wall, CreatureObraTestLib.F.ToWorld(-2.0, 0.0), CreatureObraTestLib.F.ToWorld(6.0, 8.0)), "a 45°");
                    expectOut(CreatureObraTestLib.Walk(s, wall, CreatureObraTestLib.F.ToWorld(-3.0, 2.2), CreatureObraTestLib.F.ToWorld(8.0, 4.0)), "de costado");
                });
                Comprobar.Test($"{s.Name}: una casa cerrada con la meta adentro", () =>
                {
                    (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, CreatureObraTestLib.SolidsOf(CreatureObraTestLib.House(3.0)), CreatureObraTestLib.F.ToWorld(-3.0, -1.0), CreatureObraTestLib.F.ToWorld(0.0, 3.0));
                    expectOut(r, "casa");
                    // Quedó afuera.
                    Comprobar.Expect(r.Dist, Comprobar.GreaterThan(1.5 * CreatureObraTestLib.C), reason: s.Name);
                });
                // Las chicas (< 1) pasan rozando bajo el borde: lo que las empuja
                // es de arriba y solo se corrigen de lado (§4.7.5).
                if (s.MaxSize >= 1L)
                {
                    Comprobar.Test($"{s.Name}: un piso alto a la altura del lomo no se atraviesa", () =>
                    {
                        // Una fila de pisos con la tapa a la altura del centro de su
                        // columna, cruzando el camino (un balcón, un entrepiso).
                        var probe = CreatureObraTestLib.BodyOf(s, CreatureObraTestLib.F.ToWorld(0.0, 0.0), CreatureObraTestLib.F.North, (Vector3 _1, double _2) => null);
                        for (long i = 0; i < 60; i++)
                        {
                            probe.Step((double)1L / 60L);
                        }
                        long mid = D.DivInt(probe.Spine.Count, 2);
                        double h = probe.Spine.HeightAt(probe.Ground, mid) - 0.03 * BaseRules.Scale;
                        var deck = D.Build(new DartList<PieceRecord>(), l9_ =>
                        {
                            for (long i = -4; i <= 4; i++)
                            {
                                for (long j = 0; j <= 2; j++)
                                {
                                    l9_.Add(CreatureObraTestLib.Pc(Pieces.Suelo, i * CreatureObraTestLib.C, 3L + j * CreatureObraTestLib.C, h: h));
                                }
                            }
                        });
                        (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, CreatureObraTestLib.SolidsOf(deck), CreatureObraTestLib.F.ToWorld(0.0, 0.0), CreatureObraTestLib.F.ToWorld(0.0, 8.0));
                        Comprobar.Expect(r.Spine, Comprobar.LessThan(0.15), reason: s.Name);
                        // No pasa: queda antes del borde (la cabeza puede asomar).
                        Comprobar.Expect((r.End - CreatureObraTestLib.F.Center).Dot(CreatureObraTestLib.F.North), Comprobar.LessThan(3L), reason: s.Name);
                    });
                }
            }
            Comprobar.Test("las formas solo de criaturas: pisos altos y techos, no al ras", () =>
            {
                float[] low = PieceRecords.CreatureSolids(CreatureObraTestLib.Base, DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    new PieceRecord(id: 1L, @base: 1L, type: Pieces.Suelo, x: 0.0, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0),
                }));
                Comprobar.Expect(low, Comprobar.IsEmpty);
                float[] high = PieceRecords.CreatureSolids(CreatureObraTestLib.Base, DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    new PieceRecord(id: 1L, @base: 1L, type: Pieces.Suelo, x: 0.0, z: 0.0, h: CreatureObraTestLib.Lv, yaw: 0.0, author: "", born: 0.0),
                    new PieceRecord(id: 2L, @base: 1L, type: Pieces.Techo, x: 0.0, z: 2L * CreatureObraTestLib.C, h: CreatureObraTestLib.Lv, yaw: 0.0, author: "", born: 0.0),
                }));
                Comprobar.Expect(high.Length, 6 * Obstacle.Stride);
                // La tapa del piso: la cara de arriba de la losa.
                double top = (double)high[1] + 0.1 - CreatureObraTestLib._r;
                Comprobar.Expect(top, Comprobar.CloseTo(CreatureObraTestLib.Lv + 0.03 * BaseRules.Scale, 0.02));
            });
        });
        Comprobar.Group("La compañera rodea la obra (§7.2.3)", () =>
        {
            var s = legged.FirstWhere((SpeciesDef s2) => s2.Name == "Ciervo de cedro");
            var small = legged[D.DivInt(legged.Length, 4)];
            Comprobar.Test("una pared larga entre ella y su meta: da la vuelta", () =>
            {
                System.Func<Vector3, double, Vector3> w = CreatureObraTestLib.SolidsOf(CreatureObraTestLib.WallX(3.0, -4L, 4L));
                (double Dist, Vector3 End, double Over, double Planted, double Spine) straight = CreatureObraTestLib.Walk(s, w, CreatureObraTestLib.F.ToWorld(0.0, 0.0), CreatureObraTestLib.F.ToWorld(0.0, 6.0));
                // Derecho queda contra la pared.
                Comprobar.Expect(straight.Dist, Comprobar.GreaterThan(2.5));
                var route = new SolidRoute();
                (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, w, CreatureObraTestLib.F.ToWorld(0.0, 0.0), CreatureObraTestLib.F.ToWorld(0.0, 6.0), route: route, seconds: 14.0);
                Comprobar.Expect(r.Dist, Comprobar.LessThan(1.0));
                expectOut(r, "rodeo");
            });
            Comprobar.Test("una pared en L: sale del rincón y llega", () =>
            {
                System.Func<Vector3, double, Vector3> w = CreatureObraTestLib.SolidsOf(D.Build(new DartList<PieceRecord>(), l10_ =>
                {
                    l10_.AddAll(CreatureObraTestLib.WallX(3.0, -4L, 2L));
                    l10_.AddAll(CreatureObraTestLib.WallZ(2.5 * CreatureObraTestLib.C, -2L, 3L));
                }));
                (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, w, CreatureObraTestLib.F.ToWorld(0.5, 0.0), CreatureObraTestLib.F.ToWorld(0.5, 6.0), route: new SolidRoute(), seconds: 16.0);
                Comprobar.Expect(r.Dist, Comprobar.LessThan(1.0));
                expectOut(r, "L");
            });
            Comprobar.Test("una casa con la puerta abierta: entra por la puerta", () =>
            {
                var ps = CreatureObraTestLib.House(3.0, door: true, levels: 1L);
                long doorIndex = ps.IndexWhere((PieceRecord p) => p.Type == Pieces.Puerta);
                System.Func<Vector3, double, Vector3> w = CreatureObraTestLib.SolidsOf(ps, open: DartSet<long>.Of(new long[] { doorIndex }));
                var route = new SolidRoute();
                (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(small, w, CreatureObraTestLib.F.ToWorld(2.0, -2.0), CreatureObraTestLib.F.ToWorld(0.0, 3.0), route: route, seconds: 14.0);
                Comprobar.Expect(r.Dist, Comprobar.LessThan(0.8), reason: small.Name);
                expectOut(r, "puerta");
            });
            Comprobar.Test("la casa cerrada: no hay camino y se frena afuera", () =>
            {
                System.Func<Vector3, double, Vector3> w = CreatureObraTestLib.SolidsOf(CreatureObraTestLib.House(3.0));
                var route = new SolidRoute();
                (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, w, CreatureObraTestLib.F.ToWorld(0.0, -1.5), CreatureObraTestLib.F.ToWorld(0.0, 3.0), route: route, seconds: 6.0);
                Comprobar.Expect(route.NoPath, Comprobar.IsTrue);
                Comprobar.Expect(r.Dist, Comprobar.GreaterThan(1.5 * CreatureObraTestLib.C));
                expectOut(r, "cerrada");
            });
            Comprobar.Test("sin nada en el medio va derecho y no arma camino", () =>
            {
                var route = new SolidRoute();
                (double Dist, Vector3 End, double Over, double Planted, double Spine) r = CreatureObraTestLib.Walk(s, CreatureObraTestLib.SolidsOf(CreatureObraTestLib.WallX(20.0, 0L, 1L)), CreatureObraTestLib.F.ToWorld(0.0, 0.0), CreatureObraTestLib.F.ToWorld(0.0, 5.0), route: route, seconds: 6.0);
                Comprobar.Expect(route.Path, Comprobar.IsNull);
                Comprobar.Expect(r.Dist, Comprobar.LessThan(0.8));
            });
        });
    }
}
