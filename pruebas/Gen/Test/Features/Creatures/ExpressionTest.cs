// Traducido de test/features/creatures/expression_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class ExpressionTestLib
{
    public const double _dt = 0.016666666666666666;

    public static CreatureBody _body(long n, double growth = 1.0)
    {
        return new CreatureBody(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 3L, growth: growth), position: new Vector3(default(Vector3.CtorZero)));
    }

    public static long _eye(CreatureBody b, long side)
    {
        return b.Joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Eye) && (j.Side == side));
    }

    public static Vector3 _col(CreatureBody b, long j, long c)
    {
        return Vector3.Create(b.Frames[j * 12 + 3 + c * 3], b.Frames[j * 12 + 4 + c * 3], b.Frames[j * 12 + 5 + c * 3]);
    }

    /// <summary>`criaturas.md` §4.5.3 (ojos) y §16.5 (crías).</summary>
    public static void MainOf()
    {
        Comprobar.Test("parpadea cada pocos segundos y abre de nuevo", () =>
        {
            var b = ExpressionTestLib._body(17L);
            long e = ExpressionTestLib._eye(b, 1L);
            Comprobar.Expect(e, Comprobar.GreaterThan(0L));
            long closed = 0;
            double minY = 1.0;
            bool wasClosed = false;
            for (long i = 0; i < 60L * 10L; i++)
            {
                b.Step(ExpressionTestLib._dt);
                double y = ExpressionTestLib._col(b, e, 1L).Length;
                if (y < minY)
                {
                    minY = y;
                }
                bool c = b.EyeOpen < 0.3;
                if (c && (!wasClosed))
                {
                    closed++;
                }
                wasClosed = c;
            }
            Comprobar.Expect(closed, Comprobar.InInclusiveRange(1L, 8L), reason: "parpadeos en 10 s");
            Comprobar.Expect(minY, Comprobar.LessThan(0.3), reason: "el marco del ojo se aplasta");
            Comprobar.Expect(b.EyeOpen, Comprobar.GreaterThan(0.5));
        });
        Comprobar.Test("dormida cierra los ojos", () =>
        {
            var b = ExpressionTestLib._body(17L);
            b.Gesture = BodyGesture.Sleep;
            for (long i = 0; i < 60; i++)
            {
                b.Step(ExpressionTestLib._dt);
            }
            Comprobar.Expect(b.EyeOpen, Comprobar.LessThan(0.1));
        });
        Comprobar.Test("los ojos miran al jugador sin girar la cabeza", () =>
        {
            var b = ExpressionTestLib._body(17L);
            for (long i = 0; i < 30; i++)
            {
                b.Step(ExpressionTestLib._dt);
            }
            long e = ExpressionTestLib._eye(b, 1L);
            long head = b.Joints.IndexWhere((JointDef j) => j.Kind == JointKind.Head);
            var headZ = ExpressionTestLib._col(b, head, 2L);
            var headX = ExpressionTestLib._col(b, head, 0L);
            // A un costado de la cabeza (su +X), un poco adelante.
            b.GazeTarget = b.HeadPosition + (headX * 3.0) + (headZ * 2.0);
            for (long i = 0; i < 30; i++)
            {
                b.Step(ExpressionTestLib._dt);
            }
            var eyeZ = ExpressionTestLib._col(b, e, 2L);
            eyeZ.Normalize();
            Comprobar.Expect(eyeZ.Dot(headX), Comprobar.GreaterThan(0.2), reason: "gira hacia el lado");
        });
        Comprobar.Test("la cría tiene la cabeza y los ojos más grandes", () =>
        {
            var adult = ExpressionTestLib._body(34L);
            var baby = ExpressionTestLib._body(34L, growth: 0.4);
            double ratioBody = baby.Spine.Radii[0] / adult.Spine.Radii[0];
            double ratioHead = baby.HeadRadius / adult.HeadRadius;
            Comprobar.Expect(ratioHead / ratioBody, Comprobar.CloseTo(1.3, 1e-9));
            double eb = CreatureBody.EyeSpot(baby.Genome, 1.0, 1.0).Radius;
            double ea = CreatureBody.EyeSpot(adult.Genome, 1.0, 1.0).Radius;
            Comprobar.Expect(eb / ea, Comprobar.CloseTo(1.2, 1e-9));
        });
        Comprobar.Test("en la sala viaja el tamaño de la cría (byte 11)", () =>
        {
            var c = new CompanionSnapshot(species: 34L, seed: 9L, mode: 1L, dx: 1.0, dy: 0.0, dz: -1.0, heading: 0.5, growth: 0.55, hatched: true);
            var d = CompanionSnapshot.Decode(c.Encode());
            Comprobar.Expect(d.Growth, 0.55);
            Comprobar.Expect(d.Hatched, Comprobar.IsTrue);
            var adult = CompanionSnapshot.Decode(new CompanionSnapshot(species: 35L, seed: 9L, mode: 1L, dx: 0.0, dy: 0.0, dz: 0.0, heading: 0.0).Encode());
            Comprobar.Expect(adult.Growth, 1L);
            Comprobar.Expect(adult.Hatched, Comprobar.IsFalse);
        });
    }
}
