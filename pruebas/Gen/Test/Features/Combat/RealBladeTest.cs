// Traducido de test/features/combat/real_blade_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class RealBladeTestLib
{

    /// <summary>`golpes_reales.md` §3: pega la hoja que se ve, con un paso corto.</summary>
    public static void MainOf()
    {
        var melees = DartList<string>.Unmodifiable(new string[]
        {
            CombatItems.Espada,
            CombatItems.EspadaEscudo,
            CombatItems.Mandoble,
            CombatItems.Lanza,
            CombatItems.Maza,
            // De la forja: katana, mandoble, daga y una con escudo (`forja_y_hechizos.md` §2.5).
            "forja_50311230",
            "forja_83010030",
            "forja_01002020",
            "forja_32000034",
        });
        Comprobar.Test("el largo de cada arma es el de su malla en la mano", () =>
        {
            foreach (var id in D.Build(new DartList<string>(), l1_ =>
            {
                l1_.AddAll(melees);
                l1_.Add(CombatItems.Baston);
                l1_.Add(CombatItems.Varita);
            }))
            {
                float[] p = ResourceMeshes.Held(id).Positions;
                double low = 0.0;
                for (long i = 1; i < p.Length; i += 3L)
                {
                    low = System.Math.Min(low, (double)p[i]);
                }
                double seen = (-low) * TravelerBody.Scale * HandView.HandScale * HandView.ViewItemScale.Y;
                Comprobar.Expect(RealBlade.Length(id), Comprobar.CloseTo(seen, 0.02), reason: id);
            }
        });
        // Un tajo de [k] contra un cuerpo cuyo frente está a [front] u, con el
        // paso corto de por medio, a [hz] pasos por segundo.
        (double Gap, double Step)? hit(WeaponProfile w, SwingKind k, double front, double hz)
        {
            const double r = 0.35;
            double @long = RealBlade.Length(w.Id);
            var m = new Melee(w);
            m.Swing = k;
            m.Phase = MeleePhase.Active;
            var body = DartList<(Vector3 Center, BodyPart Part, double Radius)>.Of(new (Vector3 Center, BodyPart Part, double Radius)[]
            {
                (Center: Vector3.Create(0.0, -0.12, front + r), Part: BodyPart.Torso, Radius: r),
            });
            double whole = m.PhaseDuration;
            double? step = SwingStep.Need(blade: D.Build(new DartList<(Vector3, Vector3)>(), l2_ =>
            {
                for (long i = 0; i <= 6; i++)
                {
                    l2_.Add(HandView.BladeInEye(WeaponPose.Of(D.Also(m, o3_ => { o3_.T = (whole * i) / 6L; })), @long));
                }
            }), dir: Vector3.Create(0.0, 0.0, 1.0), parts: body, most: SwingStep.Most(w));
            if (step is null)
            {
                return null;
            }
            var at = Vector3.Create(0.0, 0.0, step.Value);
            (Vector3, Vector3) blade(double t)
            {
                m.T = t;
                var (a, b) = HandView.BladeInEye(WeaponPose.Of(m), @long);
                return (a + at, b + at);
            }
            var (a0, b0) = blade(0.0);
            for (double t = 1L / hz; t < whole + (1L / hz); t += 1L / hz)
            {
                var (a1, b1) = blade(System.Math.Min(t, whole));
                (Vector3 At, Vector3 Center, BodyPart Part)? got = RealBlade.Sweep(a0: a0, b0: b0, a1: a1, b1: b1, parts: body);
                if (got is not null)
                {
                    return (Gap: got.Value.At.DistanceTo((((Vector3 Center, BodyPart Part, double Radius))(object)body.First).Center) - r, Step: step.Value);
                }
                a0 = a1;
                b0 = b1;
            }
            return null;
        }
        Comprobar.Test("en el alcance, todo golpe toca el cuerpo con la hoja que se ve", () =>
        {
            foreach (var id in melees)
            {
                var w = Weapons.Of(id);
                foreach (var k in SwingKind.Values)
                {
                    foreach (double front in DartList<double>.Of(new double[] { 0.35, 0.6, 0.9, 1.05 }))
                    {
                        foreach (double hz in DartList<double>.Of(new double[] { 60.0, 120.0 }))
                        {
                            (double Gap, double Step)? h = hit(w, k, front, hz);
                            Comprobar.Expect(h, Comprobar.IsNotNull, reason: $"{id} {D.S(k)} a {D.S(front)} u, {D.S(hz)} Hz");
                            Comprobar.Expect(h.Value.Gap, Comprobar.LessThanOrEqualTo(0.03), reason: $"{id} {D.S(k)} {D.S(front)}");
                            Comprobar.Expect(h.Value.Step, Comprobar.LessThanOrEqualTo(SwingStep.Most(w)));
                        }
                    }
                }
            }
        });
        Comprobar.Test("más allá no hay golpe ni paso", () =>
        {
            foreach (var id in melees)
            {
                Comprobar.Expect(hit(Weapons.Of(id), SwingKind.Light1, 3.0, 120.0), Comprobar.IsNull);
            }
        });
        Comprobar.Test("a un costado no se avanza", () =>
        {
            var w = Weapons.Of(CombatItems.Espada);
            var m = new Melee(w);
            m.Phase = MeleePhase.Active;
            double? step = SwingStep.Need(blade: D.Build(new DartList<(Vector3, Vector3)>(), l4_ =>
            {
                for (long i = 0; i <= 6; i++)
                {
                    l4_.Add(HandView.BladeInEye(WeaponPose.Of(D.Also(m, o5_ => { o5_.T = (m.PhaseDuration * i) / 6L; })), RealBlade.Length(w.Id)));
                }
            }), dir: Vector3.Create(0.0, 0.0, 1.0), parts: DartList<(Vector3 Center, BodyPart Part, double Radius)>.Of(new (Vector3 Center, BodyPart Part, double Radius)[]
            {
                (Center: Vector3.Create(1.2, 0.0, 1.0), Part: BodyPart.Torso, Radius: 0.35),
            }), most: SwingStep.Most(w));
            Comprobar.Expect(step, Comprobar.IsNull);
        });
    }
}
