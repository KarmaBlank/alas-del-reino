// Traducido de test/features/creatures/proportions_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class ProportionsTestLib
{

    /// <summary>`criaturas.md` §4.3.1 (hombros), §4.5.3 (ojos) y §4.5.4 (cuello).</summary>
    public static void MainOf()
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
        });
        var quads = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in species)
            {
                if (s.LegCount == 4)
                {
                    l2_.Add(s);
                }
            }
        });
        Comprobar.Test("ojos hundidos: el globo asoma poco y la cuenca menos", () =>
        {
            foreach (var s in species)
            {
                var g = CreatureGenome.Create(s, 1L);
                foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    (Vector3 Center, Vector3 Gaze, Vector3 Normal, Vector3 OnSkull, double Radius) e = CreatureBody.EyeSpot(g, 1.0, side);
                    double @out = (e.Center - e.OnSkull).Dot(e.Normal) + e.Radius;
                    Comprobar.Expect(@out, Comprobar.LessThanOrEqualTo(0.35 * e.Radius + 1e-9), reason: $"{s.Name}: el globo asoma {D.S(@out / e.Radius)} radios");
                    // La cuenca asoma menos que el ojo (no lo tapa) y su aro, sobre el
                    // cráneo, es apenas más ancho que el del ojo.
                    double socket = (-CreatureBody.SocketSink) + CreatureBody.SocketScale;
                    Comprobar.Expect(socket, Comprobar.LessThan(1L - CreatureBody.EyeSink));
                    double ring(double sink, double rad)
                    {
                        return System.Math.Sqrt(System.Math.Max((double)0L, rad * rad - sink * sink));
                    }
                    Comprobar.Expect(ring(CreatureBody.SocketSink, CreatureBody.SocketScale), Comprobar.GreaterThanOrEqualTo(ring(CreatureBody.EyeSink, 1.0)));
                    // El párpado tapa la parte de arriba del globo, no el centro.
                    Comprobar.Expect(CreatureBody.LidRise - CreatureBody.LidHeight, Comprobar.InInclusiveRange(0.1, 0.4));
                }
            }
        });
        Comprobar.Test("las pupilas miran al frente y al mismo lado (no virolas)", () =>
        {
            var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(17L), 1L);
            var l = CreatureBody.EyeSpot(g, 1.0, -1.0).Gaze;
            var r = CreatureBody.EyeSpot(g, 1.0, 1.0).Gaze;
            Comprobar.Expect(l.Z, Comprobar.GreaterThan(0.85));
            Comprobar.Expect(r.Z, Comprobar.GreaterThan(0.85));
            double apart = System.Math.Acos(D.Clamp((double)l.Dot(r), -1.0, 1.0));
            Comprobar.Expect(apart, Comprobar.LessThan((40L * System.Math.PI) / 180L));
        });
        Comprobar.Test("la cabeza nunca gira más allá del cuello, ni da la vuelta", () =>
        {
            foreach (var s in D.Build(new DartList<SpeciesDef>(), l3_ =>
            {
                l3_.Add(((SpeciesDef)(object)species.First));
                l3_.AddAll(quads.Take(4L));
            }))
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 2L), position: new Vector3(default(Vector3.CtorZero)));
                double maxYaw = 0.0;
                // El objetivo da dos vueltas completas alrededor, y luego salta de
                // un lado al otro por detrás.
                for (long i = 0; i < 60L * 8L; i++)
                {
                    double a = ((double)i / (60L * 8L)) * 4L * System.Math.PI;
                    b.LookTarget = b.Center + (Vector3.Create(System.Math.Sin(a), 0.2, System.Math.Cos(a)) * 5.0);
                    b.Step((double)1L / 60L);
                    maxYaw = System.Math.Max(maxYaw, System.Math.Abs(b.LookYaw));
                    Comprobar.Expect(System.Math.Abs(b.LookPitch), Comprobar.LessThanOrEqualTo(1.4));
                }
                Comprobar.Expect(maxYaw, Comprobar.LessThanOrEqualTo(b.LookYawMax + 1e-9), reason: s.Name);
                double last = b.LookYaw;
                for (long i = 0; i < 120; i++)
                {
                    double side = D.IsEven((D.DivInt(i, 20))) ? 0.05 : -0.05;
                    b.LookTarget = b.Center + Vector3.Create(side, 0.0, -5.0);
                    b.Step((double)1L / 60L);
                    // Paso a paso, sin saltos (no cruza la nuca de golpe): como
                    // mucho 360°/s (`combate.md` §4.6.1).
                    Comprobar.Expect(System.Math.Abs((b.LookYaw - last)), Comprobar.LessThanOrEqualTo((CreatureBody.LookMaxSpeed / 60L) + 1e-9));
                    last = b.LookYaw;
                    Comprobar.Expect(System.Math.Abs(b.LookYaw), Comprobar.LessThanOrEqualTo(b.LookYawMax + 1e-9));
                }
            }
        });
        Comprobar.Test("hombros detrás del cuello, lejos del anca y al ancho del pecho", () =>
        {
            Comprobar.Expect(quads, Comprobar.IsNotEmpty);
            foreach (var s in quads)
            {
                var g = CreatureGenome.Create(s, 1L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                long n = b.Spine.Count;
                double len = g.SpineLength;
                var at = b.LegAnchors;
                double shoulder = (at[0] / (n - 1)) * len;
                double hip = (at[2] / (n - 1)) * len;
                // Detrás de la cabeza, salvo en las cabezonas de cuerpo corto,
                // donde manda el tope del 42 % del largo.
                Comprobar.Expect(shoulder, Comprobar.GreaterThanOrEqualTo(System.Math.Min(b.Spine.Radii[0] * 1.15 * g.HeadScale * 1.2, len * 0.42) - 1e-9), reason: $"{s.Name}: hombro dentro de la cabeza");
                Comprobar.Expect(shoulder / len, Comprobar.InInclusiveRange(0.2 - 1e-9, 0.42 + 1e-9));
                Comprobar.Expect((hip - shoulder) / len, Comprobar.GreaterThanOrEqualTo(0.55), reason: $"{s.Name}: patas apiñadas");
                double chest = 0.0;
                for (long i = 0; i <= (D.DivInt(n, 2)); i++)
                {
                    chest = System.Math.Max(chest, b.Spine.Radii[i]);
                }
                Comprobar.Expect(b.LegSpread[0], Comprobar.CloseTo(CreatureBody.ShoulderWidth * chest, 1e-9));
                // Más cuello, hombros más atrás.
                if (s.NeckLength > 0.3)
                {
                    Comprobar.Expect(shoulder / len, Comprobar.GreaterThan(0.25), reason: s.Name);
                }
            }
        });
        Comprobar.Test("las patas siguen sosteniendo: el lomo no toca el suelo", () =>
        {
            foreach (var s in quads.Take(5L))
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 3L), position: new Vector3(default(Vector3.CtorZero)));
                for (long i = 0; i < 240; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, (i < 120) ? 0.6 : 0.0);
                    b.Step((double)1L / 60L);
                }
                Comprobar.Expect(b.Center.Y, Comprobar.GreaterThan(b.Genome.LegLength * 0.4), reason: s.Name);
            }
        });
    }
}
