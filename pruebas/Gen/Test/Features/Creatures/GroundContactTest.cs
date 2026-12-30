// Traducido de test/features/creatures/ground_contact_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class GroundContactTestLib
{
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>Cuánto del radio del lomo baja el vientre dibujado.</summary>
    public const double BellyFlat = 0.81;
    /// <summary>Qué parte se hundió más en la última medida.</summary>
    public static string LastPart = "";
    public static string WorstPart = "";
    public static double WorstT = 0.0;

    /// <summary>Lomas: altura del suelo en (x, z). Pendientes de hasta ~35°.</summary>
    public static double HillsOf(double x, double z)
    {
        return 2.6 * System.Math.Sin(x / 7.5) * System.Math.Cos(z / 9.0) + 1.1 * System.Math.Sin((x + z) / 5.0) + 0.5 * System.Math.Cos((x - 2L * z) / 3.7);
    }

    public static Vector3 GroundAt(Vector3 p)
    {
        return Vector3.Create(p.X, GroundContactTestLib.HillsOf(p.X, p.Z), p.Z);
    }

    /// <summary>
    /// Lo que más se mete un punto del cuerpo en el suelo (u, + = adentro).
    /// Eslabones con su radio; pies, en su punto.
    /// </summary>
    public static double Sink(CreatureBody b)
    {
        double worst = -DartDouble.Infinity;
        void at(double x, double y, double z, double r, string what)
        {
            double d = GroundContactTestLib.HillsOf(x, z) - (y - r);
            if (d > worst)
            {
                worst = d;
                GroundContactTestLib.LastPart = what;
            }
        }
        long ci = 0;
        foreach (var c in D.Build(new DartList<VerletChain>(), l1_ =>
        {
            l1_.Add(b.Spine);
            l1_.AddAll(b.Tails);
        }))
        {
            for (long i = 0; i < c.Count; i++)
            {
                // El vientre que se ve: la malla achata el anillo del lomo a
                // r × 0,9 × 0,9 hacia abajo (`creature_mesh.dart`); la cola, no.
                double r = c.Radii[i] * ((ci == 0) ? (double)(GroundContactTestLib.BellyFlat) : (double)(1L));
                at(c.Pos[i * 3], c.Pos[i * 3 + 1], c.Pos[i * 3 + 2], r, $"{((ci == 0) ? "columna" : "cola")} {i}/{c.Count}");
            }
            ci++;
        }
        for (long i = 0; i < b.Feet.Length; i++)
        {
            var p = b.Feet[i].Position;
            at(p.X, p.Y, p.Z, 0.0, $"pie {i}{(b.Feet[i].Swinging ? " en el aire" : "")}");
        }
        return worst;
    }

    /// <summary>
    /// Una huida: arranca quieta y corre [seconds] s con giros al azar, a
    /// [hz] (la banda de LOD). Devuelve lo que más se hundió.
    /// </summary>
    public static double FleeOf(SpeciesDef s, long seed, double hz, double seconds = 3.0, bool oldPlane = false)
    {
        var rnd = new DartRandom(seed);
        var g = CreatureGenome.Create(s, seed);
        var start = Vector3.Create(rnd.NextDouble() * 200L - 100L, 0.0, rnd.NextDouble() * 200L - 100L);
        start.Y = GroundContactTestLib.HillsOf(start.X, start.Z);
        var body = new CreatureBody(g, position: start, ground: LocalGround.Fit(start, GroundContactTestLib.GroundAt, up: GroundContactTestLib._up));
        body.FootQuery = GroundContactTestLib.GroundAt;
        if (!oldPlane)
        {
            body.GroundSource = (Vector3 p, double reach) => LocalGround.Fit(p, GroundContactTestLib.GroundAt, up: GroundContactTestLib._up, reach: reach);
        }
        var brain = new CreatureBrain(temperament: g.Temperament, active: s.Active, home: start, size: g.Size, seed: seed);
        double speed = brain.RunSpeed * (0.8 + rnd.NextDouble() * 0.7);
        double heading = rnd.NextDouble() * 2L * System.Math.PI;
        double dt = 1L / hz;
        double acc = 0.0;
        double worst = -DartDouble.Infinity;
        // Quieta un momento (se asienta) y sale corriendo.
        for (long i = 0; i < D.Round((seconds * hz)); i++)
        {
            double t = i * dt;
            if (t > 0.3)
            {
                heading += (rnd.NextDouble() - 0.5) * 2.5 * dt;
                body.DesiredVelocity.SetValues(System.Math.Sin(heading) * speed, 0.0, System.Math.Cos(heading) * speed);
            }
            if (oldPlane)
            {
                // Como antes: un plano sin curvatura, a 10 Hz, donde estaba.
                acc += dt;
                if (acc >= 0.1)
                {
                    acc = 0.0;
                    var c = body.Center;
                    var f = LocalGround.Fit(c, GroundContactTestLib.GroundAt, up: GroundContactTestLib._up);
                    var o2_ = body.Ground;
                    o2_.Point.SetFrom(f.Point);
                    o2_.Normal.SetFrom(f.Normal);
                }
            }
            body.Step(dt);
            // Como el controlador (§4.7): quieta, los pies buscan el suelo real.
            if (body.Speed < 0.2)
            {
                body.SettleFeet();
            }
            // Desde 0,5 s: a 15 Hz la cola todavía cae de la pose inicial al
            // arrancar (con las patas de §19.2 el cuerpo queda más alto).
            if (t > 0.5)
            {
                double d = GroundContactTestLib.Sink(body);
                if (d > worst)
                {
                    worst = d;
                    GroundContactTestLib.WorstPart = GroundContactTestLib.LastPart;
                    GroundContactTestLib.WorstT = t;
                }
            }
        }
        return worst;
    }

    /// <summary>`criaturas.md` §4.7.1: corriendo en lomas, nada atraviesa el suelo.</summary>
    public static void MainOf()
    {
        var runners = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && (s.Plan != BodyPlan.Bird) && (!s.Aquatic) && (s.Plan != BodyPlan.Fish) && (s.Plan != BodyPlan.Manta)).ToList();
        Comprobar.Test("1000 huidas en lomas: ningún punto baja del suelo más de 0,02 u", () =>
        {
            Comprobar.Expect(runners, Comprobar.IsNotEmpty);
            double worst = -DartDouble.Infinity;
            string who = default;
            for (long i = 0; i < 1000; i++)
            {
                var s = runners[D.Mod(i, runners.Length)];
                double hz = DartList<double>.Unmodifiable(new double[] { 60.0, 30.0, 15.0 })[D.Mod(i, 3)];
                double d = GroundContactTestLib.FleeOf(s, 1000 + i, hz: hz);
                if (d > worst)
                {
                    worst = d;
                    who = $"{s.Name} #{i} a {D.S(hz)} Hz ({GroundContactTestLib.WorstPart})";
                }
            }
            Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(0.02), reason: $"peor: {D.S(who)}");
        });
        Comprobar.Test("con el plano viejo a 10 Hz sí se hundían (la causa)", () =>
        {
            double worst = -DartDouble.Infinity;
            for (long i = 0; i < 30; i++)
            {
                var s = runners[D.Mod(i, runners.Length)];
                worst = System.Math.Max(worst, GroundContactTestLib.FleeOf(s, 1000 + i, hz: 60.0, oldPlane: true));
            }
            Comprobar.Expect(worst, Comprobar.GreaterThan(0.1));
        });
        Comprobar.Test("el parche curvo sigue al terreno donde manda", () =>
        {
            var rnd = new DartRandom(7L);
            const double reach = 1.5;
            const double near = 0.8999999999999999;
            double curved = 0.0;
            double flat = 0.0;
            for (long i = 0; i < 200; i++)
            {
                var c = Vector3.Create(rnd.NextDouble() * 100L, 0.0, rnd.NextDouble() * 100L);
                var g = LocalGround.Fit(c, GroundContactTestLib.GroundAt, up: GroundContactTestLib._up, reach: reach);
                var plane = new LocalGround(point: g.Point, normal: g.Normal);
                for (long k = 0; k < 20; k++)
                {
                    double a = rnd.NextDouble() * 2L * System.Math.PI;
                    double d = rnd.NextDouble() * near;
                    var p = c + Vector3.Create(System.Math.Cos(a) * d, 0.0, System.Math.Sin(a) * d);
                    p.Y = GroundContactTestLib.HillsOf(p.X, p.Z);
                    curved = System.Math.Max(curved, System.Math.Abs(g.HeightOf(p.X, p.Y, p.Z)));
                    flat = System.Math.Max(flat, System.Math.Abs(plane.HeightOf(p.X, p.Y, p.Z)));
                }
            }
            Comprobar.Expect(curved, Comprobar.LessThan(0.03));
            Comprobar.Expect(flat, Comprobar.GreaterThan(curved * 2L));
            // la curvatura sí ayuda
        });
        Comprobar.Test("sin curvatura, heightOf es el plano de siempre", () =>
        {
            var g = new LocalGround(point: Vector3.Create(0.0, 1.0, 0.0), normal: Vector3.Create(0.0, 1.0, 0.0));
            Comprobar.Expect(g.HeightOf(3.0, 2.5, -4.0), Comprobar.CloseTo(1.5, 1e-12));
            var f = new LocalGround(point: new Vector3(default(Vector3.CtorZero)));
            f.SetFrom(g);
            Comprobar.Expect(f.HeightOf(3.0, 2.5, -4.0), Comprobar.CloseTo(1.5, 1e-12));
        });
    }
}
