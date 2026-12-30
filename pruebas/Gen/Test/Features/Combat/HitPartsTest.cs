// Traducido de test/features/combat/hit_parts_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class HitPartsTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("cada cuerpo da cabeza, torso, patas y cola (§18.12)", () =>
        {
            var species = D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Implemented && (s.Plan != BodyPlan.Bird))
                    {
                        l1_.Add(s);
                    }
                }
            }).Take(12L);
            foreach (var s in species)
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 2L), position: new Vector3(default(Vector3.CtorZero)));
                for (long i = 0; i < 60; i++)
                {
                    b.Step((double)1L / 60L);
                }
                var parts = b.HitSpheres();
                Comprobar.Expect((((JointKind, Vector3, double))(object)parts.First).Item1, JointKind.Head, reason: s.Name);
                Comprobar.Expect(parts.Where(((JointKind, Vector3, double) p) => p.Item1 == JointKind.Spine), Comprobar.IsNotEmpty);
                long legs = parts.Where(((JointKind, Vector3, double) p) => p.Item1 == JointKind.Thigh).Length;
                Comprobar.Expect(legs, s.LegCount, reason: s.Name);
                if (s.TailCount > 0)
                {
                    Comprobar.Expect(parts.Where(((JointKind, Vector3, double) p) => p.Item1 == JointKind.Tail), Comprobar.IsNotEmpty);
                }
                foreach (var it2_ in parts)
                {
                    var c = it2_.Item2;
                    double r = it2_.Item3;
                    Comprobar.Expect(r, Comprobar.GreaterThan(0.02));
                    Comprobar.Expect(double.IsFinite(c.X) && double.IsFinite(c.Y) && double.IsFinite(c.Z), Comprobar.IsTrue);
                }
                // La cabeza es la del cuerpo y el centro cae dentro de alguna.
                Comprobar.Expect((((JointKind, Vector3, double))(object)parts.First).Item2.DistanceTo(b.HeadPosition), Comprobar.LessThan(1e-9));
                Comprobar.Expect(parts.Any(((JointKind, Vector3, double) p) => p.Item2.DistanceTo(b.Center) <= p.Item3 + 1e-6), Comprobar.IsTrue, reason: s.Name);
            }
        });
        Comprobar.Test("la hoja toca la parte por donde pasa; la más metida gana", () =>
        {
            var parts = DartList<(Vector3 Center, BodyPart Part, double Radius)>.Of(new (Vector3 Center, BodyPart Part, double Radius)[]
            {
                (Center: Vector3.Create(0.0, 1.0, 2.0), Part: BodyPart.Head, Radius: 0.2),
                (Center: Vector3.Create(0.0, 0.6, 3.0), Part: BodyPart.Torso, Radius: 0.4),
                (Center: Vector3.Create(0.0, 0.2, 2.6), Part: BodyPart.Leg, Radius: 0.1),
            });
            var eye = new Vector3(default(Vector3.CtorZero));
            // Un tajo de derecha a izquierda a la altura de la cabeza.
            Vector3 dir(double x, double y)
            {
                var o3_ = Vector3.Create(x, y, 2.0);
                o3_.Normalize();
                return o3_;
            }
            (Vector3 At, Vector3 Center, BodyPart Part)? head = HitParts.Sweep(eye: eye, hand0: dir(1.0, 0.5), tip0: dir(1.5, 1.0), hand1: dir(-1.0, 0.5), tip1: dir(-1.5, 1.0), reach: 2.4, parts: parts);
            Comprobar.Expect((head is { } t4_ ? t4_.Part : default(BodyPart)), BodyPart.Head);
            // Bajo, por las patas.
            (Vector3 At, Vector3 Center, BodyPart Part)? leg = HitParts.Sweep(eye: eye, hand0: dir(0.6, 0.06), tip0: dir(0.8, 0.2), hand1: dir(-0.6, 0.06), tip1: dir(-0.8, 0.2), reach: 2.7, parts: parts);
            Comprobar.Expect((leg is { } t5_ ? t5_.Part : default(BodyPart)), BodyPart.Leg);
            // Por arriba de todo, nada.
            (Vector3 At, Vector3 Center, BodyPart Part)? none = HitParts.Sweep(eye: eye, hand0: dir(1.0, 2.0), tip0: dir(1.5, 2.5), hand1: dir(-1.0, 2.0), tip1: dir(-1.5, 2.5), reach: 2.4, parts: parts);
            Comprobar.Expect(none, Comprobar.IsNull);
            Comprobar.Expect(HitParts.Nearest(parts, Vector3.Create(0.0, 0.9, 2.0)), BodyPart.Head);
            Comprobar.Expect(HitParts.Nearest(parts, Vector3.Create(0.0, 0.6, 3.3)), BodyPart.Torso);
        });
        Comprobar.Test("la parte cambia el daño y el desequilibrio", () =>
        {
            var hit = new PlayerHit(@base: 10.0, mult: 1.5, poise: 2.0, heavy: true);
            var h = hit.Scaled(BodyPart.Head.Damage, BodyPart.Head.Poise);
            Comprobar.Expect(h.Mult, Comprobar.CloseTo(1.5 * 1.3, 1e-9));
            Comprobar.Expect(h.Poise, Comprobar.CloseTo(2L * 1.2, 1e-9));
            Comprobar.Expect(h.Heavy, Comprobar.IsTrue);
            Comprobar.Expect(BodyPart.Head.Damage, Comprobar.GreaterThan(BodyPart.Torso.Damage));
            Comprobar.Expect(BodyPart.Tail.Damage, Comprobar.LessThan(BodyPart.Leg.Damage));
            Comprobar.Expect(BodyPart.Leg.Poise, Comprobar.GreaterThan(1L), reason: "las patas tumban");
        });
    }
}
