// Traducido de test/features/creatures/criatura_borde_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CriaturaBordeTestLib
{
    /// <summary>
    /// Criaturas en bordes y paredes de cueva (`criaturas.md` §4.7.1;
    /// 2026-12-16: las que caían a la cueva «hacen una explosión de
    /// polígonos»). Arriba es +y.
    /// </summary>
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>Un escalón: piso en y = 0 hasta x = [edge] y en y = -[drop] después.</summary>
    public static System.Func<Vector3, Vector3> _step(double edge, double drop)
    {
        return (Vector3 p) => Vector3.Create(p.X, (p.X < edge) ? 0.0 : -drop, p.Z);
    }

    public static CreatureBody _body(SpeciesDef s, System.Func<Vector3, Vector3> groundAt)
    {
        var at = Vector3.Create(0.0, 0.0, 0.0);
        var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: at + (CriaturaBordeTestLib._up * 0.6), heading: Vector3.Create(1.0, 0.0, 0.0), ground: LocalGround.Fit(at, groundAt, up: CriaturaBordeTestLib._up, reach: 1.0));
        // Como el juego (`CreatureController`): el parche y, para los pies y
        // los eslabones lejos del parche, el suelo de verdad.
        b.GroundSource = (Vector3 probe, double reach) => LocalGround.Fit(probe, groundAt, up: CriaturaBordeTestLib._up, reach: reach);
        b.FootQuery = groundAt;
        return b;
    }

    /// <summary>
    /// Lo peor de la columna en [seconds] s: lo más que un eslabón se movió
    /// en un paso y lo más que se estiró un eslabón (× su largo de antes).
    /// </summary>
    public static (double EndY, double Jump, double Stretch) _walk(CreatureBody b, double seconds = 5.0, double speed = 2.0)
    {
        long n = b.Spine.Count;
        for (long t = 0; t < 60; t++)
        {
            b.Step((double)1L / 60L);
        }
        var rest = D.Build(new DartList<double>(), l1_ =>
        {
            for (long i = 0; i < n - 1; i++)
            {
                l1_.Add(b.Spine.Point(i).DistanceTo(b.Spine.Point(i + 1)));
            }
        });
        var last = D.Build(new DartList<Vector3>(), l2_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l2_.Add(b.Spine.Point(i));
            }
        });
        double jump = 0.0;
        double stretch = 0.0;
        for (long t = 0; t < seconds * 60L; t++)
        {
            b.DesiredVelocity.SetValues(speed, 0.0, 0.0);
            b.Step((double)1L / 60L);
            for (long i = 0; i < n; i++)
            {
                var q = b.Spine.Point(i);
                double jj = q.DistanceTo(last[i]);
                jump = System.Math.Max(jump, jj);
                last[i] = q;
                if (i < n - 1)
                {
                    stretch = System.Math.Max(stretch, q.DistanceTo(b.Spine.Point(i + 1)) / rest[i]);
                }
            }
        }
        return (EndY: b.Center.Y, Jump: jump, Stretch: stretch);
    }

    public static void MainOf()
    {
        var legged = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => (s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped)).ToList();
        legged.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(a.MaxSize, b.MaxSize));
        var some = DartList<SpeciesDef>.Of(new SpeciesDef[]
        {
            ((SpeciesDef)(object)legged.First),
            legged[D.DivInt(legged.Length, 2)],
            ((SpeciesDef)(object)legged.Last),
        });
        foreach (var s in some)
        {
            Comprobar.Test($"{s.Name}: baja un escalón de 4 u sin estallar", () =>
            {
                // La mitad de cinco pasos distintos: con uno solo, que el parche
                // cambie de nivel con el cuerpo a medio cruzar es cosa de suerte
                // (el mismo gato daba 0,5 a 1,5 u/s y 2,8 a 1,4 u/s).
                var all = new DartList<(double EndY, double Jump, double Stretch)>();
                foreach (double v in new double[] { 1.0, 1.2, 1.5, 1.8, 2.4 })
                {
                    all.Add(CriaturaBordeTestLib._walk(CriaturaBordeTestLib._body(s, CriaturaBordeTestLib._step(1.5, 4.0)), speed: v));
                }
                double mid(System.Func<(double EndY, double Jump, double Stretch), double> of) => System.Linq.Enumerable.ElementAt(System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Select(all, of), x => x), 2);
                (double EndY, double Jump, double Stretch) r = (mid(x => x.EndY), mid(x => x.Jump), mid(x => x.Stretch));
                // Abajo, en el piso de abajo.
                Comprobar.Expect(r.EndY, Comprobar.LessThan(-2L));
                // Sin estirarse como goma (antes, con el suelo real de cada eslabón
                // como en el juego: × 48 la chica y × 10 la mediana, y saltos de
                // 1,3–1,6 u en un paso; ahora × 8 y × 2,5, y 0,4 u). La grande, que
                // cruza el borde con medio cuerpo arriba, todavía salta ~2 u cuando
                // el parche cambia de nivel (un solo plano no sigue un risco).
                Comprobar.Expect(r.Stretch, Comprobar.LessThan(9L));
                Comprobar.Expect(r.Jump, Comprobar.LessThan((s == ((SpeciesDef)(object)some.Last)) ? 2.6 : 0.8));
            });
            Comprobar.Test(($"{s.Name}: un suelo por encima de su centro (metida en la roca " + "de una pared) no la sube a través de ella"), () =>
            {
                bool buried = false;
                Vector3 groundAt(Vector3 p)
                {
                    return buried ? Vector3.Create(p.X, p.Y + 1.0, p.Z) : Vector3.Create(p.X, 0.0, p.Z);
                }
                var b = CriaturaBordeTestLib._body(s, groundAt);
                for (long t = 0; t < 60; t++)
                {
                    b.Step((double)1L / 60L);
                }
                double y0 = b.Center.Y;
                buried = true;
                for (long t = 0; t < 120; t++)
                {
                    b.DesiredVelocity.SetValues(1.0, 0.0, 0.0);
                    b.Step((double)1L / 60L);
                }
                // Antes subía ~1,35 u por consulta: 126–254 u en 2 s.
                Comprobar.Expect(b.Center.Y - y0, Comprobar.LessThan(0.5));
            });
        }
    }
}
