// Traducido de test/features/creatures/body_fit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class BodyFitTestLib
{

    /// <summary>Proporciones creíbles (`criaturas.md` §19.2), sobre el Códice entero.</summary>
    public static void MainOf()
    {
        var legged = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount > 0 && (s.Plan != BodyPlan.Bird))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Test("hay muchas con patas", () => { Comprobar.Expect(legged.Length, Comprobar.GreaterThan(80L)); });
        foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L }))
        {
            Comprobar.Test($"patas que levantan y sostienen el cuerpo (semilla {seed})", () =>
            {
                foreach (var s in legged)
                {
                    var g = CreatureGenome.Create(s, seed);
                    var radii = g.SpineRadii();
                    double torso = radii.Reduce(System.Math.Max);
                    double k = s.Shell ? BodyFit.MinLegToTorsoShell : BodyFit.MinLegToTorso;
                    Comprobar.Expect(g.LegLength, Comprobar.GreaterThanOrEqualTo(k * torso - 1e-9), reason: $"{s.Name}: pata {D.S(g.LegLength)} con torso {D.S(torso)}");
                    double need = BodyFit.Needed(BodyFit.Volume(radii, g.SpineLength), s.LegCount);
                    double cap = System.Math.Min(BodyFit.MaxToTorso * torso, BodyFit.MaxToLeg * g.LegLength);
                    double old = BodyFit.RawLegRadius(g.LegLength, s.LegThickness);
                    // Sostiene el peso (o llega al tope, sin adelgazar la que ya era
                    // gruesa).
                    Comprobar.Expect(g.LegRadius, Comprobar.GreaterThanOrEqualTo(System.Math.Min(need, cap) - 1e-9), reason: $"{s.Name}: grosor {D.S(g.LegRadius)}, hace falta {D.S(need)}");
                    Comprobar.Expect(g.LegRadius, Comprobar.GreaterThanOrEqualTo(old - 1e-9));
                    // Nada de pilares: el tope solo lo pasa la que ya era así.
                    Comprobar.Expect(g.LegRadius, Comprobar.LessThanOrEqualTo(System.Math.Max(cap, old) + 1e-9), reason: s.Name);
                }
            });
        }
        Comprobar.Test("las grandes tienen la pata más gruesa en proporción (alometría)", () =>
        {
            var small = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(45L), 1L);
            // Cachorro de jade
            var big = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(46L), 1L);
            // Jaguar de jade
            double ratio(CreatureGenome g)
            {
                return g.LegRadius / g.SpineRadii().Reduce(System.Math.Max);
            }
            Comprobar.Expect(ratio(big), Comprobar.GreaterThan(ratio(small)));
        });
        Comprobar.Test("el centro de masa queda entre hombros y caderas", () =>
        {
            long tight = 0;
            foreach (var s in legged)
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                double com = BodyFit.MassCenter(b.Spine.Radii);
                var anchors = b.LegAnchors;
                if (s.LegCount == 2)
                {
                    // La bípeda: la cadera bajo el centro de masa (o en la mitad).
                    long n = b.Spine.Count;
                    Comprobar.Expect(System.Math.Abs((D.R(anchors.First) - com)), Comprobar.LessThanOrEqualTo(System.Math.Max(0.0, (n - 1) * 0.5 - com) + 1e-9), reason: s.Name);
                    Comprobar.Expect(D.R(anchors.First), Comprobar.LessThan(n - 1 + 1e-9));
                    continue;
                }
                double front = D.R(anchors.First);
                double hind = D.R(anchors.Last);
                double span = hind - front;
                Comprobar.Expect(span, Comprobar.GreaterThan(0L), reason: s.Name);
                // Nunca delante de los hombros (5 % de holgura: las cabezonas de
                // cuerpo corto, con el hombro en el tope del 42 %) ni encima de la
                // cadera; con un 10 % de margen salvo donde la cabeza no deja
                // adelantar los hombros.
                Comprobar.Expect(com, Comprobar.InInclusiveRange(front - 0.05 * span, hind - 0.1 * span + 1e-9), reason: $"{s.Name}: centro {D.S(com)} entre {D.S(front)} y {D.S(hind)}");
                if (com < front + 0.1 * span - 1e-9)
                {
                    tight++;
                }
            }
            D.Print($"Con el centro de masa a < 10 % de los hombros: {tight}");
        });
        Comprobar.Test("cuáles se montan: texto claro para todas (§19.4)", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                var l = Codex.RideLabel(s);
                Comprobar.Expect(DartString.StartsWith(l, "✓ Se monta"), s.Rideable, reason: s.Name);
                if (!s.Rideable)
                {
                    Comprobar.Expect(l, "No se monta");
                }
            }
            Comprobar.Expect(Codex.RideLabel(CreatureFamilyLib.SpeciesByNumber(13L)), "No se monta");
        });
        Comprobar.Test("sin patas no cambia nada", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.LegCount > 0 && (s.Plan != BodyPlan.Bird))
                {
                    continue;
                }
                var g = CreatureGenome.Create(s, 1L);
                Comprobar.Expect(g.Fit.LegFactor, 1L);
                Comprobar.Expect(g.Fit.GirthFactor, 1L);
            }
        });
    }
}
