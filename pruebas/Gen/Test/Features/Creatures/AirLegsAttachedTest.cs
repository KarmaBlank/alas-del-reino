// Traducido de test/features/creatures/air_legs_attached_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirLegsAttachedTestLib
{

    /// <summary>
    /// Las aladas generadas de cada planeta (`criaturas.md` §4.3.3): al
    /// planear o volar rápido, ningún pie queda atrás del cuerpo.
    /// </summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }))
        {
            Comprobar.Test($"semilla {seed}: en vuelo las patas no se despegan", () =>
            {
                var winged = D.Build(new DartList<SpeciesDef>(), l1_ =>
                {
                    foreach (var s in PlanetCodex.Generate(seed).Species)
                    {
                        if (s.Wings && s.Rideable)
                        {
                            l1_.Add(s);
                        }
                    }
                });
                Comprobar.Expect(winged, Comprobar.IsNotEmpty);
                foreach (var s in winged)
                {
                    var g = CreatureGenome.Create(s, 1L);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                    for (long i = 0; i < 30; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    // De pie: lo más lejos que está un pie del centro del cuerpo.
                    double rest = 0.0;
                    foreach (var f in b.Feet)
                    {
                        rest = System.Math.Max(rest, f.Position.DistanceTo(b.Center));
                    }
                    b.Teleport(b.Center + Vector3.Create(0.0, 60.0, 0.0));
                    b.Airborne = true;
                    double far = 0.0;
                    double jump = 0.0;
                    DartList<Vector3> prev = new DartList<Vector3>();
                    for (long i = 0; i < 360; i++)
                    {
                        double t = (double)i / 60;
                        b.DesiredVelocity.SetValues(System.Math.Min(11.0, 4L * t + 4L), -1.2, 0.0);
                        b.Step((double)1L / 60L);
                        if (t < 1L)
                        {
                            continue;
                        }
                        var rel = D.Build(new DartList<Vector3>(), l2_ =>
                        {
                            foreach (var f in b.Feet)
                            {
                                l2_.Add(f.Position - b.Center);
                            }
                        });
                        for (long l = 0; l < rel.Length; l++)
                        {
                            far = System.Math.Max(far, rel[l].Length);
                            if (prev.IsNotEmpty)
                            {
                                jump = System.Math.Max(jump, rel[l].DistanceTo(prev[l]));
                            }
                        }
                        prev.Clear();
                        prev.AddAll(rel);
                    }
                    D.Print(($"{s.Name}: lejos {D.ToStringAsFixed((far / rest), 2L)}× · " + $"salto {D.ToStringAsFixed((jump / g.LegLength), 3L)} patas/cuadro"));
                    // Las traseras van estiradas hacia atrás (hasta ~1,4×); con el paso
                    // en el aire quedaban a 2,3–3,2×.
                    Comprobar.Expect(far, Comprobar.LessThan(rest * 1.5), reason: s.Name);
                    Comprobar.Expect(jump, Comprobar.LessThan(g.LegLength * 0.06), reason: s.Name);
                }
            });
        }
    }
}
