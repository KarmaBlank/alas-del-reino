// Traducido de test/features/creatures/functional_anatomy_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Un llano seco.</summary>
public partial class FunctionalAnatomyTestFlat : FlightWorld
{
    public const double R = 400.0;

    public double SeaRadius
    {
        get => R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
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
        return null;
    }
}
public static partial class FunctionalAnatomyTestLib
{

    /// <summary>
    /// Montada, cae desde [height] u corriendo hacia adelante: lo más rápido
    /// que baja después de los primeros 2 s y lo que avanza hasta el suelo.
    /// </summary>
    public static (double Distance, double Sink) CliffJump(SpeciesDef s, double height)
    {
        var g = CreatureGenome.Create(s, 1L);
        var t = MountTuning.ForGenome(g);
        var p = new FlightPhysics(world: new FunctionalAnatomyTestFlat(), tuning: t, canFly: false);
        var start = Vector3.Create(0.0, FunctionalAnatomyTestFlat.R + t.GroundOffset + height, 0.0);
        var st = new FlightState(position: start.Clone(), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Falling, speed: t.RunSpeed);
        st.Hop = true;
        double sink = 0.0;
        for (long i = 0; i < 60L * 60L && st.IsFalling; i++)
        {
            p.Step(st, new FlightInput(), (double)1L / 60L);
            // El planeo ya asentado (desde los 3 s): al abrir las alas frena
            // de una caída más rápida (`criaturas.md` §20.4).
            if (i > 180)
            {
                sink = (sink < (-st.Climb)) ? -st.Climb : sink;
            }
        }
        var a = start.Normalized();
        var b = st.Position.Normalized();
        return (Distance: a.AngleTo(b) * FunctionalAnatomyTestFlat.R, Sink: sink);
    }

    public static void MainOf()
    {
        // `criaturas.md` §17.13: toda parte del cuerpo tiene una función que se
        // ve. Las alas: vuela (en la pelea, `CreatureFlight`) o planea montada.
        Comprobar.Test("toda criatura con alas vuela o planea", () =>
        {
            var useless = D.Build(new DartList<string>(), l1_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Wings && (s.Plan != BodyPlan.Manta) && (!CreatureFlight.CanFly(s)) && (!MountTuning.Glides(s)))
                    {
                        l1_.Add(s.Name);
                    }
                }
            });
            Comprobar.Expect(useless, Comprobar.IsEmpty);
        });
        var gliders = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && MountTuning.Glides(s))
                {
                    l2_.Add(s);
                }
            }
        });
        var plain = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.Land) && (!s.Wings));
        // La lista clásica (`criaturas.md` §20.8): la Esfinge menor planea; el
        // Caballo alado, el Grifo, el León alado y el Toro alado vuelan.
        Comprobar.Test("ninguna alada de tierra se queda en solo planear (§20.11)", () =>
        {
            foreach (var s in gliders) Comprobar.Expect(s.Mount == MountKind.Land, false, reason: s.Name);
            Comprobar.Expect(MountTuning.Flies(CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == 58)), true);
        });
        Comprobar.Test("las clásicas aladas vuelan con jinete", () =>
        {
            var flyers = D.Build(new DartList<long>(), l3_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (MountTuning.Flies(s))
                    {
                        l3_.Add(s.Number);
                    }
                }
            });
            Comprobar.Expect(flyers, Comprobar.ContainsAll(DartList<object>.Of(new object[] { 68L, 70L, 134L, 135L })));
        });
        foreach (var s in gliders)
        {
            Comprobar.Test($"{s.Name} montada salta de 30 u y baja planeando", () =>
            {
                (double Distance, double Sink) g = FunctionalAnatomyTestLib.CliffJump(s, 30.0);
                (double Distance, double Sink) w = FunctionalAnatomyTestLib.CliffJump(plain, 30.0);
                Comprobar.Expect(g.Sink, Comprobar.LessThan(MountTuning.GlideSink + 0.1), reason: s.Name);
                Comprobar.Expect(w.Sink, Comprobar.GreaterThan(8L), reason: plain.Name);
                // Llega mucho más lejos que una sin alas.
                Comprobar.Expect(g.Distance, Comprobar.GreaterThan(3L * w.Distance), reason: s.Name);
            });
        }
        Comprobar.Test("un salto en el llano no planea (no se queda flotando)", () =>
        {
            var s = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef x) => x.Number == 58);
            var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
            var p = new FlightPhysics(world: new FunctionalAnatomyTestFlat(), tuning: t, canFly: false);
            var st = new FlightState(position: Vector3.Create(0.0, FunctionalAnatomyTestFlat.R + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            p.Step(st, new FlightInput(action: true), (double)1L / 60L);
            long frames = 0;
            while ((!st.IsGrounded) && frames < 600)
            {
                p.Step(st, new FlightInput(), (double)1L / 60L);
                frames++;
            }
            // Lo mismo que sin alas: 2 × subida / gravedad ≈ 1,3 s.
            Comprobar.Expect((double)frames / 60, Comprobar.LessThan(((2L * t.JumpLift) / t.Gravity) + 0.2));
        });
    }
}
