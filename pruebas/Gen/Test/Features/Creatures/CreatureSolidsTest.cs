// Traducido de test/features/creatures/creature_solids_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CreatureSolidsTestLib
{

    /// <summary>
    /// `criaturas.md` §4.7.2: las del Códice no atraviesan rocas, troncos ni
    /// cercas: se resbalan por el costado. Suelo plano (y = 0).
    /// Un tronco (cápsula de pie), una roca (elipsoide) o una cerca (cápsula
    /// acostada a lo largo de z, baja).
    /// </summary>
    public static SceneryObstacles SolidsOf(DartList<Obstacle> shapes)
    {
        DartList<double> @out = new DartList<double>();
        foreach (var o in shapes)
        {
            o.WriteTo(@out);
        }
        var o1_ = new SceneryObstacles();
        o1_.Put("x", DartTyped.Float32ListFromList(@out));
        return o1_;
    }

    /// <summary>Tronco, roca y cerca (lo que choca, como en el juego).</summary>
    public static Obstacle Trunk(double x, double z)
    {
        return new Obstacle(Vector3.Create(x, 1.5, z), Vector3.Create(0.0, 1.0, 0.0), 0.3, halfLength: 1.5);
    }

    public static Obstacle RockOf(double x, double z)
    {
        return new Obstacle(Vector3.Create(x, 0.3, z), Vector3.Create(0.0, 1.0, 0.0), 0.9, squash: 0.6);
    }

    /// <summary>
    /// Como la del corral (`PieceRecords.solids`): ~0,34 u de alto, con
    /// ~0,16 u libres por debajo.
    /// </summary>
    public static Obstacle Fence(double x)
    {
        return new Obstacle(Vector3.Create(x, 0.25, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.09, halfLength: 30.0);
    }

    /// <summary>
    /// Cuánto queda adentro de lado (la altura la manda el suelo: un lomo
    /// grande sobre una roca baja la toca por arriba).
    /// </summary>
    public static double SideOf(Vector3 push)
    {
        return (push is null) ? 0.0 : (push - (Vector3.Create(0.0, 1.0, 0.0) * push.Y)).Length;
    }

    /// <summary>
    /// Lo más que un eslabón probado (o su esfera de patas) quedó dentro de
    /// lo sólido (u), caminando [seconds] s hacia +x.
    /// </summary>
    public static (long Hits, double Inside, double X) WalkInto(SpeciesDef s, SceneryObstacles w, double seconds = 5.0, double hz = 60.0)
    {
        var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: Vector3.Create(0.0, 1.0, 0.0), heading: Vector3.Create(1.0, 0.0, 0.0), ground: new LocalGround());
        if (w is not null)
        {
            b.Solids = w.Push;
        }
        double sp = 2.0 * System.Math.Max(0.6, s.MaxSize);
        double inside = 0.0;
        long n = b.Spine.Count;
        var up = Vector3.Create(0.0, 1.0, 0.0);
        for (long i = 0; i < seconds * hz; i++)
        {
            b.DesiredVelocity.SetValues(sp, 0.0, 0.0);
            b.Step(1L / hz);
            if (w is null)
            {
                continue;
            }
            foreach (long k in DartSet<long>.Of(new long[] { 0L, D.DivInt(n, 4), D.DivInt(n, 2) }))
            {
                var p = b.Spine.Point(k);
                double r = b.Spine.Radii[k];
                inside = System.Math.Max(inside, CreatureSolidsTestLib.SideOf(w.Push(p, r)));
                double h = b.Spine.HeightAt(b.Ground, k);
                double rl = System.Math.Max(r, CreatureBody.SolidFeet);
                if (rl > r || h > rl + 0.02)
                {
                    inside = System.Math.Max(inside, CreatureSolidsTestLib.SideOf(w.Push(p - (up * (h - rl)), rl)));
                }
            }
        }
        return (Hits: b.SolidHits, Inside: inside, X: b.Center.X);
    }

    public static void MainOf()
    {
        var legged = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => (s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped)).ToList();
        legged.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(a.MaxSize, b.MaxSize));
        // La más chica, una del medio y la más grande.
        var some = DartList<SpeciesDef>.Of(new SpeciesDef[]
        {
            ((SpeciesDef)(object)legged.First),
            legged[D.DivInt(legged.Length, 2)],
            ((SpeciesDef)(object)legged.Last),
        });
        Comprobar.Test("sin choques, la atraviesa (el control)", () =>
        {
            foreach (var s in some)
            {
                (long Hits, double Inside, double X) r = CreatureSolidsTestLib.WalkInto(s, null);
                Comprobar.Expect(r.X, Comprobar.GreaterThan(5L), reason: s.Name);
            }
        });
        Comprobar.Test("un tronco de frente: se resbala por el costado y sigue", () =>
        {
            foreach (var s in some)
            {
                foreach (double hz in DartList<double>.Of(new double[] { 60.0, 30.0 }))
                {
                    // Un poco corrido: así sabe para qué lado resbalar.
                    var w = CreatureSolidsTestLib.SolidsOf(DartList<Obstacle>.Of(new Obstacle[] { CreatureSolidsTestLib.Trunk(4.0, 0.15) }));
                    (long Hits, double Inside, double X) r = CreatureSolidsTestLib.WalkInto(s, w, seconds: 8.0, hz: hz);
                    Comprobar.Expect(r.Hits, Comprobar.GreaterThan(0L), reason: s.Name);
                    Comprobar.Expect(r.Inside, Comprobar.LessThan(0.05), reason: $"{s.Name} a {D.S(hz)} Hz");
                    // Rodeó: no quedó pegada al tronco.
                    Comprobar.Expect(r.X, Comprobar.GreaterThan(5L), reason: $"{s.Name} a {D.S(hz)} Hz");
                }
            }
        });
        Comprobar.Test("una roca: no se mete adentro", () =>
        {
            foreach (var s in some)
            {
                (long Hits, double Inside, double X) r = CreatureSolidsTestLib.WalkInto(s, CreatureSolidsTestLib.SolidsOf(DartList<Obstacle>.Of(new Obstacle[] { CreatureSolidsTestLib.RockOf(4.0, 0.3) })), seconds: 8.0);
                Comprobar.Expect(r.Inside, Comprobar.LessThan(0.05), reason: s.Name);
            }
        });
        Comprobar.Test("una cerca baja y larga: no pasa por encima ni a través", () =>
        {
            foreach (var s in some)
            {
                (long Hits, double Inside, double X) r = CreatureSolidsTestLib.WalkInto(s, CreatureSolidsTestLib.SolidsOf(DartList<Obstacle>.Of(new Obstacle[] { CreatureSolidsTestLib.Fence(4.0) })));
                Comprobar.Expect(r.Inside, Comprobar.LessThan(0.05), reason: s.Name);
                // El centro queda de este lado (la cabeza va adelante).
                Comprobar.Expect(r.X, Comprobar.LessThan(4L), reason: s.Name);
            }
        });
    }
}
