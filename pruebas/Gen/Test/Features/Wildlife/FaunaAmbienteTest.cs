// Traducido de test/features/wildlife/fauna_ambiente_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;


/// <summary>Fauna de ambiente (`pesca_y_cocina.md` §13.2).</summary>
public partial class FaunaAmbienteTestWorld : WaterGround
{
    public readonly double R;
    public readonly bool Water;

    public FaunaAmbienteTestWorld(double r, bool water = false)
    {
        this.R = r;
        this.Water = water;
    }

    public double FloorRadius(Vector3 d)
    {
        return Water ? R - 2L : R;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return Water;
    }
}
public static partial class FaunaAmbienteTestLib
{
    public const double _r = 200.0;
    public static readonly Vector3 _far = Vector3.Create(80.0, FaunaAmbienteTestLib._r, 0.0);

    public static void _flock(SparrowFlock f, double secs, Vector3 player, double speed = 0.0, double night = 0.0, FaunaAmbienteTestWorld g = null)
    {
        var w = g ?? new FaunaAmbienteTestWorld(FaunaAmbienteTestLib._r);
        for (long i = 0; i < D.Round((secs * 60L)); i++)
        {
            f.Step((double)1L / 60L, player, speed, null, night, w);
        }
    }

    public static void MainOf()
    {
        Comprobar.Test("la misma celda da la misma bandada; solo en pradera y borde", () =>
        {
            var grid = new SurfaceGrid(12500.0);
            var c = grid.CellOf(Vector3.Create(0.2, 1.0, 0.1).Normalized());
            long some = 0;
            for (long k = 0; k < 200; k++)
            {
                var cell = new SurfaceCell(c.Face, c.I + k, c.J);
                var a = AmbientSpawner.FlockIn(5L, cell, AnimalHabitat.Meadow);
                var b = AmbientSpawner.FlockIn(5L, cell, AnimalHabitat.Meadow);
                Comprobar.Expect((a is { } t1_ ? ((long?)t1_.Id) : default(long?)), (b is { } t2_ ? ((long?)t2_.Id) : default(long?)));
                Comprobar.Expect(AmbientSpawner.FlockIn(5L, cell, AnimalHabitat.Forest), Comprobar.IsNull);
                if (a is not null)
                {
                    some++;
                    Comprobar.Expect(a.Count, Comprobar.InInclusiveRange(6L, 12L));
                }
                Comprobar.Expect(AmbientSpawner.DucksIn(5L, cell, calm: false), Comprobar.IsNull);
            }
            Comprobar.Expect((double)some / 200, Comprobar.CloseTo(AmbientSpawner.FlockChance, 0.1));
        });
        Comprobar.Test("los gorriones despegan en cadena, vuelan y se vuelven a posar", () =>
        {
            var home = Vector3.Create(0.0, FaunaAmbienteTestLib._r, 0.0);
            var f = new SparrowFlock(id: 1L, home: home, count: 8L, seed: 3L);
            FaunaAmbienteTestLib._flock(f, 1.0, FaunaAmbienteTestLib._far);
            Comprobar.Expect(f.State, FlockState.Feeding);
            Comprobar.Expect(f.Birds.Every((FlockBird b) => b.OnGround), Comprobar.IsTrue);
            // El jugador pasa corriendo a 2 u.
            FaunaAmbienteTestLib._flock(f, 0.05, Vector3.Create(2.0, FaunaAmbienteTestLib._r, 0.0), speed: 5.0);
            Comprobar.Expect(f.State, FlockState.Flying);
            // En cadena: no todos despegan en el mismo cuadro.
            long up = f.Birds.Where((FlockBird b) => !b.OnGround).Length;
            Comprobar.Expect(up, Comprobar.LessThan(f.Birds.Length));
            FaunaAmbienteTestLib._flock(f, 0.5, FaunaAmbienteTestLib._far);
            Comprobar.Expect(f.Birds.Every((FlockBird b) => !b.OnGround), Comprobar.IsTrue);
            // Arriba de verdad.
            double high = f.Birds.Map((FlockBird b) => b.Position.Length - FaunaAmbienteTestLib._r).Reduce(System.Math.Max);
            Comprobar.Expect(high, Comprobar.GreaterThan(0.3));
            FaunaAmbienteTestLib._flock(f, 20.0, FaunaAmbienteTestLib._far);
            Comprobar.Expect(f.State, FlockState.Feeding);
            foreach (var b in f.Birds)
            {
                Comprobar.Expect(b.OnGround, Comprobar.IsTrue);
                Comprobar.Expect(b.Position.DistanceTo(home), Comprobar.LessThan(5L));
                Comprobar.Expect(b.Position.Length, Comprobar.CloseTo(FaunaAmbienteTestLib._r, 0.05));
            }
        });
        Comprobar.Test("al anochecer la bandada se va y se desvanece; al amanecer vuelve", () =>
        {
            var f = new SparrowFlock(id: 1L, home: Vector3.Create(0.0, FaunaAmbienteTestLib._r, 0.0), count: 6L, seed: 9L);
            FaunaAmbienteTestLib._flock(f, 2.0, FaunaAmbienteTestLib._far);
            Comprobar.Expect(f.Fade, 1L);
            FaunaAmbienteTestLib._flock(f, 8.0, FaunaAmbienteTestLib._far, night: 1.0);
            Comprobar.Expect(f.State, FlockState.Away);
            Comprobar.Expect(f.Fade, 0L);
            FaunaAmbienteTestLib._flock(f, 2.0, FaunaAmbienteTestLib._far, night: 0.0);
            Comprobar.Expect(f.State, FlockState.Feeding);
            Comprobar.Expect(f.Fade, Comprobar.GreaterThan(0.9));
        });
        Comprobar.Test("el pato se aleja nadando, despega si el ave pasa cerca y de noche duerme", () =>
        {
            var g = new FaunaAmbienteTestWorld(FaunaAmbienteTestLib._r, water: true);
            var d = new Duck(id: 1L, home: Vector3.Create(0.0, FaunaAmbienteTestLib._r, 0.0), seed: 4L);
            void run(double secs, Vector3 player, double speed = 0.0, Vector3 bird = null, double night = 0.0)
            {
                for (long i = 0; i < D.Round((secs * 60L)); i++)
                {
                    d.Step((double)1L / 60L, player, speed, bird, (bird is null) ? 0.0 : 8.0, night, g);
                }
            }
            run(1.0, FaunaAmbienteTestLib._far);
            Comprobar.Expect(d.State, Comprobar.IsIn(DartList<DuckState>.Of(new DuckState[] { DuckState.Paddle, DuckState.Dabble })));
            run(0.2, d.Position + Vector3.Create(2.0, 0.0, 0.0), speed: 0.5);
            Comprobar.Expect(d.State, DuckState.SwimAway);
            run(0.1, FaunaAmbienteTestLib._far, bird: d.Position + Vector3.Create(0.0, 0.0, 1.5));
            Comprobar.Expect(d.State, DuckState.Fly);
            run(0.8, FaunaAmbienteTestLib._far);
            Comprobar.Expect(d.Height, Comprobar.GreaterThan(0.3));
            run(5.0, FaunaAmbienteTestLib._far);
            Comprobar.Expect(d.State, Comprobar.IsNot(DuckState.Fly));
            Comprobar.Expect(d.Position.Length, Comprobar.CloseTo(FaunaAmbienteTestLib._r, 0.01));
            run(10.0, FaunaAmbienteTestLib._far, night: 1.0);
            Comprobar.Expect(d.State, DuckState.Sleep);
            Comprobar.Expect(d.SleepK, Comprobar.GreaterThan(0.9));
        });
        Comprobar.Test("los peces saltan en arco y salpican al salir y al caer", () =>
        {
            var j = new FishJumps(1L);
            var at = Vector3.Create(0.0, FaunaAmbienteTestLib._r, 0.0);
            bool sawJump = false;
            long maxSplash = 0;
            for (long i = 0; i < 60L * 20L; i++)
            {
                j.Step((double)1L / 60L, (DartRandom _1) => at, 0.0);
                if (j.Jumps.Any((FishJump x) => x.Active))
                {
                    sawJump = true;
                }
                maxSplash = System.Math.Max(maxSplash, j.Splashes.Where((Splash s) => s.Active).Length);
                foreach (var x in j.Jumps.Where((FishJump x2) => x2.Active))
                {
                    var p = new Vector3(default(Vector3.CtorZero));
                    var f = new Vector3(default(Vector3.CtorZero));
                    x.At(x.U, p, f);
                    Comprobar.Expect(p.Length, Comprobar.GreaterThanOrEqualTo(FaunaAmbienteTestLib._r - 1e-3));
                    Comprobar.Expect(f.Length, Comprobar.CloseTo(1L, 1e-6));
                }
            }
            Comprobar.Expect(sawJump, Comprobar.IsTrue);
            Comprobar.Expect(maxSplash, Comprobar.GreaterThanOrEqualTo(1L));
            Comprobar.Expect(j.Jumps.Where((FishJump x) => x.Active).Length, Comprobar.LessThanOrEqualTo(3L));
        });
        Comprobar.Test("de día mariposas, de noche luciérnagas, con fundido y solo cerca", () =>
        {
            var ins = new Insects(2L);
            var g = new FaunaAmbienteTestWorld(FaunaAmbienteTestLib._r);
            var player = Vector3.Create(0.0, FaunaAmbienteTestLib._r, 0.0);
            Vector3 spawn(Vector3 around, double dist, double a, bool b)
            {
                var o3_ = (around.Normalized() + (Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)) * (dist / FaunaAmbienteTestLib._r)));
                o3_.Normalize();
                o3_.Scale(FaunaAmbienteTestLib._r);
                return o3_;
            }
            for (long i = 0; i < 60L * 10L; i++)
            {
                ins.Step((double)1L / 60L, player, 0.0, g, spawn);
            }
            var bflies = ins.Butterflies.Where((Insect b) => b.Alive).ToList();
            Comprobar.Expect(bflies.Length, Insects.MaxButterflies);
            Comprobar.Expect(ins.Fireflies.Where((Insect f) => f.Alive), Comprobar.IsEmpty);
            foreach (var b in bflies)
            {
                Comprobar.Expect(b.Position.DistanceTo(player), Comprobar.LessThan(Insects.ButterflyRange + 3L));
                Comprobar.Expect(b.Position.Length, Comprobar.GreaterThanOrEqualTo(FaunaAmbienteTestLib._r));
            }
            for (long i = 0; i < 60L * 20L; i++)
            {
                ins.Step((double)1L / 60L, player, 1.0, g, spawn);
            }
            Comprobar.Expect(ins.Butterflies.Where((Insect b) => b.Alive), Comprobar.IsEmpty);
            var flies = ins.Fireflies.Where((Insect f) => f.Alive).ToList();
            Comprobar.Expect(flies.Length, Insects.MaxFireflies);
            foreach (var f in flies)
            {
                Comprobar.Expect(f.Glow, Comprobar.InInclusiveRange(0L, 1L));
                Comprobar.Expect(f.Position.Length - FaunaAmbienteTestLib._r, Comprobar.LessThan(2L));
            }
        });
        Comprobar.Test("las poses de gorrión, pato y mariposa no dan números raros", () =>
        {
            var @out = DartList<PartPose>.Generate(9L, (long _1) => new PartPose());
            void check(long n)
            {
                foreach (var p in @out.Take(n))
                {
                    foreach (double v in DartList<double>.Of(new double[] { p.X, p.Y, p.Z, p.Yaw, p.Pitch, p.Roll, p.Sx, p.Sy, p.Sz }))
                    {
                        Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
                    }
                }
            }
            foreach (var it4_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (1.2, 1.0), (-0.2, 1.0) }))
            {
                double w = it4_.Item1;
                double fly = it4_.Item2;
                AmbientRig.SparrowPose(0.04, w, fly, 0.5, 0.3, 2.0, @out);
                check(AmbientRig.SparrowParts);
                AmbientRig.DuckPose(0.09, w, fly, 1L - fly, 1.3, 2.0, @out);
                check(AmbientRig.DuckParts);
            }
            AmbientRig.ButterflyPose(0.05, 0.3, false, @out);
            check(AmbientRig.ButterflyParts);
            // Alas simétricas: misma altura a los dos lados.
            AmbientRig.SparrowPose(0.04, 1.0, 1.0, 0.0, -1.0, 0.0, @out);
            Comprobar.Expect(@out[4].Y, Comprobar.CloseTo(@out[5].Y, 1e-9));
            Comprobar.Expect(@out[4].X, Comprobar.CloseTo(-@out[5].X, 1e-9));
        });
    }
}
