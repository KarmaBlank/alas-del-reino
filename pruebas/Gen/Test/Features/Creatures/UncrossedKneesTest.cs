// Traducido de test/features/creatures/uncrossed_knees_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class UncrossedKneesTestLib
{

    /// <summary>
    /// `criaturas.md` §4.3.5: de pie, las rodillas de una cuadrúpeda de dos
    /// huesos no se cruzan en X (la delantera dobla atrás, la trasera
    /// adelante). Con las patas más largas que el cuerpo (Itor) se cruzaban:
    /// el lomo se hundía al medio y a 0,85 × la pata cada rodilla salía más
    /// de la mitad del espacio entre caderas.
    /// </summary>
    public static void MainOf()
    {
        var quads = D.Build(new DartSet<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.LegCount == 4))
                {
                    l1_.Add(s);
                }
            }
            foreach (long seed in DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }))
            {
                foreach (var s in PlanetCodex.Generate(seed).Species)
                {
                    if (s.LegCount == 4)
                    {
                        l1_.Add(s);
                    }
                }
            }
        }).Where((SpeciesDef s) => (s.Foot != FootStyle.Hoof) && (s.Foot != FootStyle.Talon));
        Comprobar.Test(("la regla: a 0,85 sin cruzar no cambia nada; si se cruzarían, más " + "estirada y nunca más de 0,97"), () =>
        {
            Comprobar.Expect(CreatureBody.StandFor(1.0, 10.0), 0.85);
            double need = CreatureBody.StandFor(1.36, 0.63);
            Comprobar.Expect(need, Comprobar.GreaterThan(1.36 * 0.85));
            Comprobar.Expect(need, Comprobar.LessThanOrEqualTo(1.36 * 0.97 + 1e-9));
        });
        long changed = 0;
        foreach (var s in quads)
        {
            var g = CreatureGenome.Create(s, 1L);
            if (CreatureBody.UncrossedStand(g) > 0L)
            {
                changed++;
            }
        }
        Comprobar.Test("cambia solo a las de patas largas (pocas)", () =>
        {
            D.Print($"más estiradas: {changed} de {quads.Length}");
            Comprobar.Expect(changed, Comprobar.LessThan(D.DivInt(quads.Length, 4)));
        });
        foreach (var s in quads)
        {
            Comprobar.Test($"{s.Name}: de pie, la rodilla delantera va delante de la trasera", () =>
            {
                var g = CreatureGenome.Create(s, 1L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                for (long i = 0; i < 120; i++)
                {
                    b.Step((double)1L / 60L);
                }
                long shin(long l)
                {
                    return b.Joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Thigh) && (j.Chain == l)) + 1;
                }
                Vector3 at(long j)
                {
                    return Vector3.Create(b.Frames[j * 12], b.Frames[j * 12 + 1], b.Frames[j * 12 + 2]);
                }
                // Adelante: de la cadera al hombro (con cuello alto, la cabeza puede
                // quedar sobre los hombros).
                var fwd = at(shin(0L) - 1) - at(shin(2L) - 1);
                fwd.Y = 0.0;
                fwd.Normalize();
                double along(long j)
                {
                    return at(j).Dot(fwd);
                }
                foreach (long side in DartList<long>.Unmodifiable(new long[] { 0L, 1L }))
                {
                    double front = along(shin(side));
                    double hind = along(shin(side + 2));
                    Comprobar.Expect(front, Comprobar.GreaterThan(hind), reason: ($"{s.Name}: rodilla delantera {D.ToStringAsFixed(front, 2L)}, " + $"trasera {D.ToStringAsFixed(hind, 2L)}"));
                }
                // Las que van más estiradas: la silla sube con ellas (el centro
                // del lomo, cerca de la altura de montado menos el radio del lomo).
                if (CreatureBody.UncrossedStand(g) > 0L)
                {
                    double mid = b.Spine.Point(D.DivInt(b.Spine.Count, 2)).Y;
                    var r = g.SpineRadii();
                    double want = MountTuning.SaddleHeight(g) - MountTuning.SeatGap - r[D.DivInt(r.Length, 2)];
                    Comprobar.Expect(mid, Comprobar.CloseTo(want, System.Math.Max(0.15, 0.12 * g.LegLength)), reason: s.Name);
                }
            });
        }
    }
}
