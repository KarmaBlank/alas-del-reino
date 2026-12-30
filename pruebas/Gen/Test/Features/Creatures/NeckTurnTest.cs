// Traducido de test/features/creatures/neck_turn_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class NeckTurnTestLib
{

    /// <summary>
    /// `criaturas.md` §4.5.6: el cuello tiene topes reales y el cuerpo gira
    /// para seguir lo que mira. Antes, al dar la vuelta, la cabeza iba
    /// directo hacia atrás y la columna se plegaba 180° sobre el cuerpo.
    /// Ángulo en planta (grados, con signo) de [d] respecto del frente.
    /// </summary>
    public static double _yawOf(CreatureBody b, Vector3 d)
    {
        var up = b.Ground.Normal;
        var t = d - (up * d.Dot(up));
        if (t.Length2 < 1e-12)
        {
            return 0.0;
        }
        t.Normalize();
        var f = b.Forward;
        return (System.Math.Atan2(up.Dot(f.Cross(t)), f.Dot(t)) * 180L) / System.Math.PI;
    }

    /// <summary>El cuello (cabeza respecto del eslabón siguiente).</summary>
    public static double _neck(CreatureBody b)
    {
        return System.Math.Abs(NeckTurnTestLib._yawOf(b, b.Spine.Point(0L) - b.Spine.Point(1L)));
    }

    /// <summary>La columna de punta a punta.</summary>
    public static double _spine(CreatureBody b)
    {
        return System.Math.Abs(NeckTurnTestLib._yawOf(b, b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1)));
    }

    public static void MainOf()
    {
        var legged = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => (s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped)).ToList();
        Comprobar.Test("hay especies con patas", () => { Comprobar.Expect(legged, Comprobar.IsNotEmpty); });
        Comprobar.Test("dar la vuelta y zigzaguear: el cuello no se pliega", () =>
        {
            foreach (var s in legged)
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: Vector3.Create(0.0, 3.0, 0.0), ground: new LocalGround());
                double sp = 2.0 * System.Math.Max(0.6, s.MaxSize);
                double neck = 0.0;
                double spine = 0.0;
                for (long i = 0; i < 60L * 9L; i++)
                {
                    double t = (double)i / 60;
                    if (t < 3L)
                    {
                        b.DesiredVelocity.SetValues(sp, 0.0, 0.0);
                    }
                    else if (t < 6L)
                    {
                        // De golpe hacia atrás.
                        b.DesiredVelocity.SetValues(-sp, 0.0, 0.0);
                    }
                    else
                    {
                        b.DesiredVelocity.SetValues(0.0, 0.0, ((D.Mod(t, 1L)) < 0.5) ? sp : -sp);
                    }
                    b.Step((double)1L / 60L);
                    if (t > 0.5)
                    {
                        neck = System.Math.Max(neck, NeckTurnTestLib._neck(b));
                        spine = System.Math.Max(spine, NeckTurnTestLib._spine(b));
                    }
                }
                // Antes: 180° en casi todas.
                Comprobar.Expect(neck, Comprobar.LessThan(80L), reason: $"{s.Name}: cuello {D.S(neck)}°");
                Comprobar.Expect(spine, Comprobar.LessThan(90L), reason: $"{s.Name}: columna {D.S(spine)}°");
            }
        });
        Comprobar.Test("pedirle ir atrás: gira primero, no recula", () =>
        {
            var b = new CreatureBody(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(15L), 1L), position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
            for (long i = 0; i < 120; i++)
            {
                b.DesiredVelocity.SetValues(0.0, 0.0, 2.0);
                b.Step((double)1L / 60L);
            }
            for (long i = 0; i < 180; i++)
            {
                b.DesiredVelocity.SetValues(0.0, 0.0, -2.0);
                b.Step((double)1L / 60L);
                // Nunca va hacia donde tiene la cola.
                if (b.Velocity.Length > 0.05)
                {
                    Comprobar.Expect(b.Velocity.Normalized().Dot(b.Forward), Comprobar.GreaterThan(0.5));
                }
            }
            Comprobar.Expect(b.Forward.Z, Comprobar.LessThan(-0.9), reason: "terminó dada vuelta");
        });
        Comprobar.Test("quieta, mira algo detrás: gira el cuerpo entero hacia ahí", () =>
        {
            foreach (long n in DartList<long>.Of(new long[] { 12L, 13L, 15L, 17L }))
            {
                var b = new CreatureBody(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 1L), position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                for (long i = 0; i < 60; i++)
                {
                    b.Step((double)1L / 60L);
                }
                var f0 = b.Forward.Clone();
                var side = Vector3.Create(-f0.Z, 0.0, f0.X);
                b.LookTarget = b.Center + (side * 4.0) - (f0 * 3.0) + Vector3.Create(0.0, 0.3, 0.0);
                for (long i = 0; i < 240; i++)
                {
                    b.Step((double)1L / 60L);
                }
                double turned = System.Math.Abs(NeckTurnTestLib._yawOf(b, f0));
                Comprobar.Expect(turned, Comprobar.GreaterThan(40L), reason: $"#{n} giró {D.S(turned)}°");
                // La columna giró con el cuerpo (no solo las patas).
                Comprobar.Expect(NeckTurnTestLib._spine(b), Comprobar.LessThan(15L), reason: $"#{n} columna");
                // Y la cabeza mira la meta, dentro de su tope.
                Comprobar.Expect(System.Math.Abs(b.LookYaw), Comprobar.LessThanOrEqualTo(b.LookYawMax + 1e-6));
                Comprobar.Expect(System.Math.Abs(NeckTurnTestLib._yawOf(b, b.LookTarget - b.Center)), Comprobar.LessThan((b.LookYawMax * 180L) / System.Math.PI));
            }
        });
    }
}
