// Traducido de test/features/scenery/tree_groove_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class TreeGrooveTestLib
{

    /// <summary>
    /// La grieta tallada donde entró el filo (`golpes_reales.md` §2), en las 5
    /// especies que se talan.
    /// </summary>
    public static void MainOf()
    {
        Vector3 dir(double a)
        {
            return Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
        }
        // La franja que se talla de un árbol, como en el juego.
        (double R, TreeTrunk Trunk) treeOf(PlantKind k, long seed, double scale, long variant = 0)
        {
            var p = PlantGeneratorLib.BuildPlant(k, seed, variant);
            double r = p.TrunkRadius * scale;
            var m = TreeCutter.UprightTree(p.Lod0, D.Also(Matrix3.RotationY(seed * 0.37), o1_ => { o1_.Scale(scale); }), Matrix3.Identity());
            return (R: r, Trunk: new TreeTrunk(TreeCutter.Split(m, 0.05, r, top: 0.5).Band));
        }
        DartList<TreeNotch> notchesOf(TreeTrunk t, double r, TreeHits h, long need)
        {
            return D.Build(new DartList<TreeNotch>(), l2_ =>
            {
                foreach ((double Angle, double Depth, double Height) b in h.Bites(need, 0.2))
                {
                    l2_.Add(t.Bite(b.Height, r, dir(b.Angle), b.Depth));
                }
            });
        }
        double deg(double a)
        {
            return (System.Math.Abs(ChopAround.Wrap(a)) * 180L) / System.Math.PI;
        }
        double around(Vector3 p, Vector3 c)
        {
            return System.Math.Atan2(p.Z - c.Z, p.X - c.X);
        }
        foreach (var k in PlantKind.Values.Where((PlantKind k2) => k2.IsTree))
        {
            Comprobar.Group(k.EnumName, () =>
            {
                Comprobar.Test("la grieta queda en el ángulo y la altura del contacto", () =>
                {
                    DartList<double> mouth = new DartList<double>();
                    long roots = 0;
                    long through = 0;
                    for (long seed = 1; seed < 7; seed++)
                    {
                        foreach (double scale in DartList<double>.Of(new double[] { 0.6, 1.3 }))
                        {
                            var r3_ = treeOf(k, seed, scale);
                            var trunk = r3_.Trunk;
                            double r = r3_.R;
                            var whole = trunk.Carve(new DartList<TreeNotch>());
                            for (long a = 0; a < 16; a++)
                            {
                                double angle = a * 0.41;
                                double y = 0.06 + ((0.43 * (D.Mod((a * 7), 16))) / 15L);
                                var contact = (dir(angle) * r) + Vector3.Create(0.0, y, 0.0);
                                var n = trunk.Bite(y, r, dir(angle), ChopAround.DepthOf((double)1L / 6L));
                                var c = trunk.CenterAt(y, r);
                                if ((n.Entry - c).Length > 1.3 * r)
                                {
                                    roots++;
                                }
                                var cut = trunk.Carve(DartList<TreeNotch>.Of(new TreeNotch[] { n }));
                                // Por la línea del golpe, la corteza que había ya no está:
                                // se ve madera más adentro.
                                var v = (n.Entry - c).Normalized();
                                var o = c + (v * (r * 9L));
                                // Un pelo arriba de la arista del fondo, para no caer justo en
                                // ella.
                                var up = Vector3.Create(0.0, r * 0.01, 0.0);
                                double t0 = TreeCutProbeLib.FirstHit(whole, o + up, -v).Value.T;
                                double t1 = TreeCutProbeLib.FirstHit(cut, o + up, -v).Value.T;
                                Comprobar.Expect(t1 - t0, Comprobar.GreaterThan(n.Depth * 0.5));
                                // Entró por el ángulo y a la altura del contacto.
                                Comprobar.Expect(deg(around(o - (v * t0), c) - around(contact, c)), Comprobar.LessThan(5L));
                                Comprobar.Expect(System.Math.Abs((n.Apex.Y - y)), Comprobar.LessThan(0.02));
                                // Y lo más hondo de la madera tallada está a esa altura,
                                // medido en la malla.
                                bool wood(long t)
                                {
                                    return System.Math.Abs(((double)cut.Colors[(long)cut.Indices[t * 3] * 4 + 3] - SurfaceMark.CutWood)) < 1e-4;
                                }
                                // Se mira por el eje de la mordida (se abre de frente a la
                                // corteza, no siempre al centro). Si el filo cruzó la raíz
                                // entera, el fondo queda en el aire entre ella y el tronco:
                                // no hay arista que medir.
                                var q = n.Entry + (n.Side * (r * 8L));
                                (bool Front, double T)? woodAt(double dy)
                                {
                                    var p = q + Vector3.Create(0.0, dy, 0.0);
                                    (bool Front, double T)? h = TreeCutProbeLib.FirstHit(cut, p, -n.Side, where: wood);
                                    return ((h is null) || h.Value.T > TreeCutProbeLib.FirstHit(cut, p, -n.Side).Value.T + 1e-6) ? ((bool Front, double T)?)(null) : ((bool Front, double T)?)(h.Value);
                                }
                                if (woodAt(3e-4) is null)
                                {
                                    through++;
                                }
                                else
                                {
                                    double deep = -1.0;
                                    double at = 0.0;
                                    for (long i = -20; i <= 20; i++)
                                    {
                                        double dy = i * 0.005 + 0.0003;
                                        (bool Front, double T)? h = woodAt(dy);
                                        if ((h is not null) && h.Value.T > deep)
                                        {
                                            deep = h.Value.T;
                                            at = dy;
                                        }
                                    }
                                    Comprobar.Expect(System.Math.Abs(at), Comprobar.LessThan(0.02), reason: $"semilla {seed} a {a}");
                                }
                                (Vector3 A, Vector3 B) m = TreeCutProbeLib.MouthAt(whole, cut, n.Entry, v, r).Value;
                                mouth.Add(deg(around((m.A + m.B) * 0.5, c) - around(contact, c)));
                            }
                        }
                    }
                    mouth.Sort();
                    D.Print(($"{k.EnumName}: medio de la boca a " + $"{D.ToStringAsFixed(mouth[D.DivInt(mouth.Length, 2)], 1L)}° del contacto " + $"(p95 {D.ToStringAsFixed(mouth[D.DivInt((mouth.Length * 95), 100)], 1L)}°), " + $"{roots} de {mouth.Length} en una raíz, {through} la cruzan"));
                    // El medio de la boca a la vista (la corteza de al lado no es
                    // pareja): la mayoría a menos de 5°.
                    Comprobar.Expect(mouth[D.DivInt(mouth.Length, 2)], Comprobar.LessThan(5L));
                    Comprobar.Expect(through, Comprobar.LessThan(D.DivInt(mouth.Length, 5)));
                    if (k != PlantKind.Pine)
                    {
                        Comprobar.Expect(roots, Comprobar.GreaterThan(0L));
                    }
                });
                Comprobar.Test("dos grietas opuestas y dos alturas: quedan todas", () =>
                {
                    var r4_ = treeOf(k, 3L, 1.0);
                    var trunk = r4_.Trunk;
                    double r = r4_.R;
                    var whole = trunk.Carve(new DartList<TreeNotch>());
                    var h = new TreeHits();
                    h.Hit(0.5, 1.0, 0.0, height: 0.12);
                    h.Hit(0.5 + System.Math.PI, 1.0, 1.0, height: 0.12);
                    h.Hit(0.5, 1.0, 2.0, height: 0.42);
                    var ns = notchesOf(trunk, r, h, 6L);
                    Comprobar.Expect(ns, Comprobar.HasLength(3L));
                    var cut = trunk.Carve(ns);
                    foreach (var n in ns)
                    {
                        var v = Vector3.Create(n.Entry.X, 0.0, n.Entry.Z) - (D.Also(trunk.CenterAt(n.Entry.Y, r), o5_ => { o5_.Y = 0.0; }));
                        v.Normalize();
                        var o = n.Entry + (v * (r * 6L)) + Vector3.Create(0.0, r * 0.01, 0.0);
                        Comprobar.Expect(TreeCutProbeLib.FirstHit(cut, o, -v).Value.T - TreeCutProbeLib.FirstHit(whole, o, -v).Value.T, Comprobar.GreaterThan(n.Depth * 0.5));
                    }
                });
                Comprobar.Test("sin huecos ni astillas flotando", () =>
                {
                    long rays = 0;
                    long bad = 0;
                    long loose = 0;
                    for (long seed = 1; seed < 7; seed++)
                    {
                        var r6_ = treeOf(k, seed, D.IsEven(seed) ? 0.6 : 1.3);
                        var trunk = r6_.Trunk;
                        double r = r6_.R;
                        var whole = trunk.Carve(new DartList<TreeNotch>());
                        for (long c = 0; c < 4; c++)
                        {
                            var rng = new DartRandom(c);
                            var h = new TreeHits();
                            for (long i = 0; i < 7; i++)
                            {
                                h.Hit((c == 0) ? 0.1 * i : i * 2.4 + c, 1.0, 0.0, height: (c < 2) ? 0.15 : 0.06 + 0.4 * rng.NextDouble());
                            }
                            var ns = notchesOf(trunk, r, h, 8L);
                            var cut = trunk.Carve(ns);
                            foreach (var n in ns)
                            {
                                (long Leaks, long Rays) l = TreeCutProbeLib.Leaks(whole, cut, n.Apex, n.Side, r, count: 60L, seed: c);
                                rays += l.Rays;
                                bad += l.Leaks;
                            }
                            if (TreeCutProbeLib.Floating(cut, r, 0.1) > 0)
                            {
                                loose = System.Math.Max(loose, TreeCutProbeLib.Floating(cut, r, 0.04));
                            }
                        }
                    }
                    D.Print(($"{k.EnumName}: {bad} de {rays} rayos por un hueco; lo suelto más " + $"grande, {loose} cubitos de 0,04 radios"));
                    Comprobar.Expect(rays, Comprobar.GreaterThan(5000L));
                    Comprobar.Expect(bad, Comprobar.LessThanOrEqualTo(D.DivInt(rays, 5000)));
                    // Un pedacito de menos de 0,1 radios de lado (1–2 cm).
                    Comprobar.Expect(loose, Comprobar.LessThanOrEqualTo(15L));
                });
                Comprobar.Test("tallar cuesta ≤ 2 ms por golpe", () =>
                {
                    var r7_ = treeOf(k, 3L, 1.0);
                    var trunk = r7_.Trunk;
                    double r = r7_.R;
                    DartList<long> med = new DartList<long>();
                    DartList<long> best = new DartList<long>();
                    // Dando la vuelta (lo más caro), de 1 a 7 golpes: con el 8.º cae.
                    for (long hits = 1; hits <= 7; hits++)
                    {
                        var h = new TreeHits();
                        for (long i = 0; i < hits; i++)
                        {
                            h.Hit(i * 2.4, 1.0, 0.0, height: 0.2 + 0.03 * ((D.Mod(i, 3)) - 1));
                        }
                        DartList<long> us = new DartList<long>();
                        for (long i = 0; i < 300; i++)
                        {
                            var w = new DartStopwatch();
                            w.Start();
                            trunk.Carve(notchesOf(trunk, r, h, 8L));
                            us.Add(w.ElapsedMicroseconds);
                        }
                        us.Sort();
                        med.Add(us[D.DivInt(us.Length, 2)]);
                        best.Add(D.L(us.First));
                    }
                    D.Print($"{k.EnumName}: µs por golpe (1 a 7), mediana {D.S(med)}, mejor {D.S(best)}");
                    // El mejor de 300: con la PC ocupada la mediana sube 1,7 veces.
                    Comprobar.Expect(best.Reduce(System.Math.Max), Comprobar.LessThanOrEqualTo(2000L));
                });
            });
        }
    }
}
