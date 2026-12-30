// Traducido de test/features/colossi/titan_forms_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanFormsTestLib
{
    public const double _r = 12500.0;

    /// <summary>`fauna_por_planeta.md` §7: titanes por planeta.</summary>
    public static void MainOf()
    {
        Comprobar.TearDown(() => TitanForms.Active = null);
        Comprobar.Test("cada planeta tiene de 4 a 6 titanes con los 4 roles", () =>
        {
            for (long seed = 1; seed <= 200; seed++)
            {
                var forms = TitanForms.Generate(seed * 7919);
                Comprobar.Expect(forms.Length, Comprobar.InInclusiveRange(4L, 6L), reason: $"semilla {seed}");
                var roles = D.Build(new DartSet<TitanRole>(), l1_ =>
                {
                    foreach (var f in forms.Values)
                    {
                        l1_.Add(f.Archetype.Role);
                    }
                });
                Comprobar.Expect(roles, TitanRole.Values.ToSet(), reason: $"semilla {seed}");
                // El del pueblo (la ranura del inicio) siempre está y camina.
                Comprobar.Expect((forms[ColossusKind.Tortuga] is { } t2_ ? t2_.Archetype.Role : default(TitanRole)), TitanRole.Walker);
                foreach (var f in forms.Values)
                {
                    Comprobar.Expect(f.Slot.Realm, f.Look.Realm);
                    Comprobar.Expect(Phonotactics.Pronounceable(f.Name), Comprobar.IsTrue, reason: f.Name);
                    Comprobar.Expect(f.SpeedScale, Comprobar.InInclusiveRange(0.5, 1.0));
                }
            }
        });
        Comprobar.Test("no son todos tortugas: varían los esqueletos entre planetas", () =>
        {
            var starts = D.Build(new DartSet<TitanArchetype>(), l3_ =>
            {
                for (long seed = 1; seed <= 60; seed++)
                {
                    l3_.Add(TitanForms.Generate(seed)[ColossusKind.Tortuga].Archetype);
                }
            });
            Comprobar.Expect(starts.Length, Comprobar.GreaterThanOrEqualTo(3L));
            var all = D.Build(new DartSet<TitanArchetype>(), l4_ =>
            {
                for (long seed = 1; seed <= 60; seed++)
                {
                    l4_.AddAll(TitanForms.Generate(seed).Values.Map((System.Func<TitanForm, TitanArchetype>)((TitanForm f) => f.Archetype)));
                }
            });
            Comprobar.Expect(all, TitanArchetype.Values.ToSet());
        });
        Comprobar.Test("determinista por semilla", () =>
        {
            var a = TitanForms.Generate(424242L);
            var b = TitanForms.Generate(424242L);
            Comprobar.Expect(a.Keys, b.Keys);
            foreach (var k in a.Keys)
            {
                Comprobar.Expect(a[k].Name, b[k].Name);
                Comprobar.Expect(a[k].Archetype, b[k].Archetype);
                Comprobar.Expect(a[k].Dims, b[k].Dims);
            }
        });
        Comprobar.Test("modo clásico: los titanes de siempre", () =>
        {
            TitanForms.Use(99L, classic: true);
            Comprobar.Expect(TitanForms.Active, Comprobar.IsNull);
            foreach (var k in ColossusKind.Values)
            {
                Comprobar.Expect(k.Dims, ColossusDims.Classic);
                Comprobar.Expect(k.Scale, k.BaseScale);
                Comprobar.Expect(k.ShellW, k.BaseShellW);
                Comprobar.Expect(k.Label, k.BaseLabel);
            }
            Comprobar.Expect(ColossusKind.Of(TitanRealm.Mar), DartList<ColossusKind>.Of(new ColossusKind[] { ColossusKind.Isla, ColossusKind.Caracola }));
            Comprobar.Expect(ColossusPlan.LandKindsNow, ColossusPlan.LandKinds);
        });
        Comprobar.Test("en un planeta generado el enum lee la forma del planeta", () =>
        {
            TitanForms.Use(777001L, classic: false);
            var forms = TitanForms.Active;
            foreach (var k in forms.Keys)
            {
                Comprobar.Expect(k.Label, forms[k].Name);
                Comprobar.Expect(k.Dims, forms[k].Dims);
            }
            foreach (var r in TitanRealm.Values)
            {
                Comprobar.Expect(ColossusKind.Of(r).ToSet(), D.Build(new DartSet<ColossusKind>(), l5_ =>
                {
                    foreach (var k in forms.Keys)
                    {
                        if (k.Realm == r)
                        {
                            l5_.Add(k);
                        }
                    }
                }));
            }
            Comprobar.Expect(ColossusPlan.LandKindsNow, Comprobar.IsNot(Comprobar.Contains(ColossusKind.Tortuga)));
        });
        Comprobar.Test("cada esqueleto camina con números finitos y pasos lentos", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L, 777001L, 20261214L }))
            {
                foreach (var f in TitanForms.Generate(seed).Values)
                {
                    double[] rest = ColossusWalker.RestFrames(f.Dims);
                    Comprobar.Expect(rest.Every((double v) => double.IsFinite(v)), Comprobar.IsTrue, reason: f.Name);
                    // Patas más largas, zancada más larga (y el mismo ritmo pesado).
                    Comprobar.Expect(f.Dims.LegScale, Comprobar.GreaterThan(0.3));
                }
            }
        });
        Comprobar.Test(("el lomo que se camina es el que se dibuja (lomos chatos y " + "segmentados)"), () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L, 777001L, 20261214L }))
            {
                TitanForms.Use(seed, classic: false);
                foreach (var k in TitanForms.Active.Keys)
                {
                    for (double th = 0.1; th < 1.2; th += 0.13)
                    {
                        for (double ph = 0.0; ph < 6.2; ph += 0.7)
                        {
                            var p = k.DomeAt(th, ph);
                            double u = k.Radial(p.X, p.Z);
                            Comprobar.Expect(u, Comprobar.CloseTo(System.Math.Sin(th), 1e-4), reason: k.Label);
                            if (u >= 1L || u <= k.Plaza)
                            {
                                continue;
                            }
                            Comprobar.Expect(k.ShellTop(p.X, p.Z), Comprobar.CloseTo(p.Y, 1e-3), reason: $"{k.Label} θ {D.S(th)} φ {D.S(ph)}");
                        }
                    }
                }
            }
        });
        Comprobar.Test("modo clásico: cuello, rodillas y lomo de siempre", () =>
        {
            Comprobar.Expect(ColossusDims.Classic.NeckPitch, 0.34);
            Comprobar.Expect(ColossusDims.Classic.KneeOut, 1L);
            foreach (var k in ColossusKind.Values)
            {
                var f = k.Form;
                Comprobar.Expect(f.Generated, Comprobar.IsFalse);
                Comprobar.Expect(f.BackPower, 2L);
                Comprobar.Expect(f.Segments, 0L);
                Comprobar.Expect(f.FlyHeight, Comprobar.IsNull);
                Comprobar.Expect(f.WidthAt(37.0), 1L);
            }
        });
        Comprobar.Test("cada esqueleto con su lomo y su postura (no todos tortugas)", () =>
        {
            for (long seed = 1; seed <= 80; seed++)
            {
                foreach (var f in TitanForms.Generate(seed).Values)
                {
                    switch (f.Archetype)
                    {
                        case var c6_ when c6_ == TitanArchetype.ForestBearer:
                            // Patas de columna bajo la cadera, cuello alto, lomo chato.
                            Comprobar.Expect(f.Dims.KneeOut, Comprobar.LessThan(0.5));
                            Comprobar.Expect(f.Dims.FootX, Comprobar.LessThan(f.Dims.HipX * 1.2));
                            Comprobar.Expect(f.Dims.NeckPitch, Comprobar.GreaterThan(0.6));
                            Comprobar.Expect(f.BackPower, Comprobar.GreaterThan(3L));
                            break;
                        case var c7_ when c7_ == TitanArchetype.MountainSerpent:
                            // Sin patas, angosta hacia las puntas y con su meseta.
                            Comprobar.Expect(f.Segments, Comprobar.GreaterThan(4L));
                            Comprobar.Expect(f.Dims.Legless, Comprobar.IsTrue);
                            Comprobar.Expect(f.ShellL / f.ShellW, Comprobar.GreaterThan(2.5));
                            Comprobar.Expect(f.WidthAt(f.ShellL * 0.95), Comprobar.LessThan(0.6));
                            Comprobar.Expect(f.Walkable, Comprobar.LessThan(f.Dims.WaveStill));
                            break;
                        case var c8_ when c8_ == TitanArchetype.Digger:
                            Comprobar.Expect(f.Dims.NeckPitch, Comprobar.LessThan(0.2));
                            break;
                        case var c9_ when (c9_ == TitanArchetype.CloudWhale || c9_ == TitanArchetype.SkyRay):
                            // Bajo las nubes altas.
                            Comprobar.Expect(f.FlyHeight, Comprobar.InInclusiveRange(150L, 300L));
                            break;
                        case var c10_ when c10_ == TitanArchetype.Conch:
                            Comprobar.Expect(f.Plaza, Comprobar.GreaterThan(0.5));
                            break;
                        default:
                            break;
                    }
                }
            }
        });
        Comprobar.Test("la serpiente ondula en S al andar y la meseta no se mueve", () =>
        {
            var f = TitanFormsTestLib._first(TitanArchetype.MountainSerpent);
            var d = f.Dims;
            var w = TitanFormsTestLib._walk((ColossusRoute r) => new ColossusWalker(r, (Vector3 _1) => TitanFormsTestLib._r, scale: f.Scale, dims: d));
            // Cada vértebra, corrida de costado respecto del cuerpo.
            double side(long j)
            {
                long o = j * 12;
                long b = ColossusShape.Body * 12;
                var p = Vector3.Create(w.Frames[o], w.Frames[o + 1], w.Frames[o + 2]);
                var c = Vector3.Create(w.Frames[b], w.Frames[b + 1], w.Frames[b + 2]);
                var x = Vector3.Create(w.Frames[b + 3], w.Frames[b + 4], w.Frames[b + 5]);
                x.Normalize();
                return (p - c).Dot(x);
            }
            var tips = DartList<double>.Of(new double[] { side(4L), side(11L) });
            Comprobar.Expect(tips.Map((double v) => System.Math.Abs(v)).Reduce(System.Math.Max), Comprobar.GreaterThan(5L));
            // Las del medio no salen de la meseta.
            for (long i = 0; i < 8; i++)
            {
                if (System.Math.Abs(d.SpineZ(i)) <= d.WaveStill * d.SpineL)
                {
                    Comprobar.Expect(System.Math.Abs(side(4 + i)), Comprobar.LessThan(1e-3));
                }
            }
            // Y la piel de la meseta va con el cuerpo.
            Comprobar.Expect(d.SpineJoint(0.0), 0L);
            Comprobar.Expect(d.SpineJoint(f.ShellL * 0.95), Comprobar.IsNot(0L));
        });
        Comprobar.Test("las aletas de la ballena nunca bajan de −30°", () =>
        {
            var f = TitanFormsTestLib._first(TitanArchetype.CloudWhale);
            var w = new ColossusFloater(ColossusPlan.SkyLine(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(System.Math.Sin(3000L / TitanFormsTestLib._r), System.Math.Cos(3000L / TitanFormsTestLib._r), 0.0), TitanFormsTestLib._r), (Vector3 _1) => TitanFormsTestLib._r - 300L, flies: true, seaRadius: TitanFormsTestLib._r - 10L, scale: f.Scale, dims: f.Dims, flyHeight: f.FlyHeight ?? ColossusFloater.SkyHeight);
            Vector3 axis(long j, long a)
            {
                var o11_ = Vector3.Create(w.Frames[j * 12 + a * 3], w.Frames[j * 12 + a * 3 + 1], w.Frames[j * 12 + a * 3 + 2]);
                o11_.Normalize();
                return o11_;
            }
            for (long i = 0; i < 600; i++)
            {
                w.Update((double)1L / 30L);
                var up = axis(ColossusShape.Body, 2L);
                foreach (long leg in DartList<long>.Of(new long[] { 0L, 1L }))
                {
                    var along = axis(ColossusShape.Thigh(leg) + 1, 2L);
                    double deg = (System.Math.Asin(D.Clamp((double)along.Dot(up), -1.0, 1.0)) * 180L) / System.Math.PI;
                    Comprobar.Expect(deg, Comprobar.GreaterThan(-30L));
                }
            }
        });
    }

    /// <summary>La primera forma de [a] en las semillas 1…200.</summary>
    public static TitanForm _first(TitanArchetype a)
    {
        for (long seed = 1; seed <= 200; seed++)
        {
            foreach (var f in TitanForms.Generate(seed).Values)
            {
                if (f.Archetype == a)
                {
                    return f;
                }
            }
        }
        throw new DartStateError($"sin {D.S(a)}");
    }

    /// <summary>Hace andar a [make] ~40 s por una ruta recta.</summary>
    public static ColossusWalker _walk(System.Func<ColossusRoute, ColossusWalker> make)
    {
        var route = ColossusPlan.SkyLine(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(System.Math.Sin(6000L / TitanFormsTestLib._r), System.Math.Cos(6000L / TitanFormsTestLib._r), 0.0), TitanFormsTestLib._r);
        var w = make(route);
        for (long i = 0; i < 1200; i++)
        {
            w.Update((double)1L / 30L);
        }
        return w;
    }
}
