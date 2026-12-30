// Traducido de test/features/digging/pared_irregular_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


/// <summary>
/// Una pared ondulada en z ≈ 1 (sólido del lado +z), con la densidad
/// multiplicada por [k] (no es una distancia).
/// </summary>
public partial class WavyWall : FlightWorld
{
    public readonly double K;

    public WavyWall(double k)
    {
        this.K = k;
    }

    public static double WallZ(double x, double y)
    {
        return 1L + 0.25 * System.Math.Sin(3L * x) + 0.15 * System.Math.Sin(7.3 * x + 1L) + 0.1 * System.Math.Sin(5L * y);
    }

    public double Density(Vector3 p)
    {
        return K * (p.Z - WallZ(p.X, p.Y - ParedIrregularTestLib._r));
    }

    public double SeaRadius
    {
        get => ParedIrregularTestLib._r - 10L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return ParedIrregularTestLib._r;
    }

    public double FloorRadius(Vector3 d)
    {
        return ParedIrregularTestLib._r;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return DigOps.WallPush(Density, p, r);
    }
}
public static partial class ParedIrregularTestLib
{
    /// <summary>
    /// Paredes irregulares de cueva (2026-12-16: «en paredes muy irregulares
    /// de cueva o roca el personaje se queda medio trabado»). La densidad de
    /// las cuevas de ruido no es una distancia (llega a ~5 × más empinada, y
    /// en otras partes es más tendida): [DigOps.wallPush] estima la distancia
    /// como densidad / |gradiente| y corrige varias veces.
    /// </summary>
    public const double _r = 12500.0;

    /// <summary>Arriba es +y; el suelo es la esfera de radio [_r].</summary>
    public static Vector3 _at(double x, double y, double z)
    {
        return Vector3.Create(x, ParedIrregularTestLib._r + y, z);
    }

    public static void MainOf()
    {
        Comprobar.Group("wallPush con densidad que no es distancia", () =>
        {
            // Pared plana z = 0 (sólido en z > 0); la esfera se mide un radio
            // arriba del centro, así que su centro de prueba es (0, r, z).
            foreach (double k in DartList<double>.Of(new double[] { 0.3, 1.0, 5.0 }))
            {
                Comprobar.Test($"pendiente {D.S(k)}: la saca justo hasta tocar, sin pasarse", () =>
                {
                    const double r = 0.15;
                    double dens(Vector3 p)
                    {
                        return k * p.Z;
                    }
                    // Metida 0,05 u en la pared.
                    var c = ParedIrregularTestLib._at(0.0, 0.0, (-r) + 0.05);
                    var push = DigOps.WallPush(dens, c, r);
                    Comprobar.Expect(push.Z, Comprobar.CloseTo(-0.05, 0.005));
                    Comprobar.Expect(System.Math.Abs(push.X) + System.Math.Abs(push.Y), Comprobar.LessThan(1e-3));
                });
            }
            Comprobar.Test("lejos de la pared empinada, nada", () =>
            {
                double dens(Vector3 p)
                {
                    return 5L * p.Z;
                }
                Comprobar.Expect(DigOps.WallPush(dens, ParedIrregularTestLib._at(0.0, 0.0, -0.3), 0.15), Comprobar.IsNull);
            });
            Comprobar.Test("en un rincón (dos paredes) sale de las dos", () =>
            {
                const double r = 0.15;
                // Sólido en z > 0 o en x > 0 (4 × la distancia). Más metida en la
                // de x: con una sola corrección quedaba dentro de la de z.
                double dens(Vector3 p)
                {
                    return System.Math.Max(4L * p.Z, 4L * p.X);
                }
                var c = ParedIrregularTestLib._at(-0.08, 0.0, -0.12);
                var push = DigOps.WallPush(dens, c, r);
                var @out = c + push + Vector3.Create(0.0, r, 0.0);
                // Afuera de las dos (a ~radio de cada una; junto al pliegue el
                // gradiente mezcla las dos caras: con tolerancia).
                Comprobar.Expect(@out.Z, Comprobar.LessThan((-r) + 0.03));
                Comprobar.Expect(@out.X, Comprobar.LessThan((-r) + 0.03));
            });
        });
        Comprobar.Test(("caminando en diagonal contra una pared ondulada y empinada, " + "se resbala por ella sin tirones hacia atrás ni meterse"), () =>
        {
            foreach (double k in DartList<double>.Of(new double[] { 0.4, 4.0 }))
            {
                var world = new WavyWall(k);
                var phys = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
                double a = (25L * System.Math.PI) / 180L;
                var w = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
                var s = new FlightState(position: ParedIrregularTestLib._at(0.0, 0.12, 0.3), forward: w);
                s.Mode = MotionMode.Grounded;
                double maxBack = 0.0;
                double maxIn = -1.0;
                var last = s.Position.Clone();
                for (long i = 0; i < 60L * 4L; i++)
                {
                    phys.Step(s, new FlightInput(walk: w, pitch: 1.0), (double)1L / 60L);
                    var mv = s.Position - last;
                    maxBack = System.Math.Max(maxBack, -mv.Dot(w));
                    var q = s.Position + Vector3.Create(0.0, 0.15, 0.0);
                    double gz = world.Density(q + Vector3.Create(0.0, 0.0, 0.01)) - world.Density(q - Vector3.Create(0.0, 0.0, 0.01));
                    double gx = world.Density(q + Vector3.Create(0.01, 0.0, 0.0)) - world.Density(q - Vector3.Create(0.01, 0.0, 0.0));
                    double dist = world.Density(q) / (System.Math.Sqrt(gz * gz + gx * gx) / 0.02);
                    maxIn = System.Math.Max(maxIn, dist + 0.15);
                    last = s.Position.Clone();
                }
                // Avanzó a lo largo de la pared (las ondas lo frenan, pero sigue).
                Comprobar.Expect(s.Position.X, Comprobar.GreaterThan(2.5), reason: $"k={D.S(k)}");
                // Sin el tirón hacia atrás (antes, con k = 4: 0,23 u en un cuadro)
                // ni metido en la roca (antes 0,13 u de un radio de 0,15).
                Comprobar.Expect(maxBack, Comprobar.LessThan(0.08), reason: $"k={D.S(k)}: rebotó hacia atrás");
                Comprobar.Expect(maxIn, Comprobar.LessThan(0.06), reason: $"k={D.S(k)}: se metió en la roca");
            }
        });
    }
}
