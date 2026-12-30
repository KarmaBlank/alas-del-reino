// Traducido de test/features/resources/tool_sweep_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class ToolSweepTestLib
{
    /// <summary>Golpe por física y recoger por imán (`recursos.md` §5.13 y §6.2).</summary>
    public const double _r = 100.0;
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>El viajero de pie en el suelo (centro sobre los pies).</summary>
    public static Vector3 _body(double x = 0.0, double z = 0.0)
    {
        return Vector3.Create(x, ToolSweepTestLib._r + TravelerBody.FeetBelowCenter, z);
    }

    public static ToolSweep _sweep(Vector3 look = null, Vector3 fwd = null)
    {
        var c = ToolSweepTestLib._body();
        var eye = c + (ToolSweepTestLib._up * TravelerBody.EyeAboveCenter());
        return new ToolSweep(center: c, up: ToolSweepTestLib._up, forward: fwd ?? Vector3.Create(1.0, 0.0, 0.0), eye: (look is null) ? (Vector3)(null) : (Vector3)(eye), look: (look is { } t1_ ? t1_.Normalized() : default(Vector3)));
    }

    public static void MainOf()
    {
        Comprobar.Group("Barrido de la hoja (§5.13)", () =>
        {
            Comprobar.Test("pega al tronco que tiene delante, sin depender del aviso", () =>
            {
                var h = ToolSweepTestLib._sweep().Trunk(Vector3.Create(0.5, ToolSweepTestLib._r, 0.0), ToolSweepTestLib._up, 0.12, 3.0);
                Comprobar.Expect(h, Comprobar.IsNotNull);
                Comprobar.Expect(h.Height, Comprobar.CloseTo(TravelerBody.ChopHeight, 1e-6));
            });
            Comprobar.Test("no llega a un tronco lejos ni a uno detrás", () =>
            {
                Comprobar.Expect(ToolSweepTestLib._sweep().Trunk(Vector3.Create(1.2, ToolSweepTestLib._r, 0.0), ToolSweepTestLib._up, 0.12, 3.0), Comprobar.IsNull);
                Comprobar.Expect(ToolSweepTestLib._sweep().Trunk(Vector3.Create(-0.5, ToolSweepTestLib._r, 0.0), ToolSweepTestLib._up, 0.12, 3.0), Comprobar.IsNull);
            });
            Comprobar.Test("alcanza de costado dentro del arco de 75°", () =>
            {
                double a60 = (60L * System.Math.PI) / 180L;
                double a95 = (95L * System.Math.PI) / 180L;
                Vector3 at(double a)
                {
                    return Vector3.Create(0.5 * System.Math.Cos(a), ToolSweepTestLib._r, 0.5 * System.Math.Sin(a));
                }
                Comprobar.Expect(ToolSweepTestLib._sweep().Trunk(at(a60), ToolSweepTestLib._up, 0.1, 3.0), Comprobar.IsNotNull);
                Comprobar.Expect(ToolSweepTestLib._sweep().Trunk(at(a95), ToolSweepTestLib._up, 0.1, 3.0), Comprobar.IsNull);
            });
            Comprobar.Test("la altura del corte sale de la mira, acotada", () =>
            {
                var @base = Vector3.Create(0.5, ToolSweepTestLib._r, 0.0);
                // Mirando abajo pega bajo; mirando arriba, alto; nunca fuera del rango.
                var low = ToolSweepTestLib._sweep(look: Vector3.Create(1.0, -0.6, 0.0)).Trunk(@base, ToolSweepTestLib._up, 0.12, 3.0);
                var high = ToolSweepTestLib._sweep(look: Vector3.Create(1.0, 0.1, 0.0)).Trunk(@base, ToolSweepTestLib._up, 0.12, 3.0);
                Comprobar.Expect(low.Height, Comprobar.LessThan(high.Height));
                Comprobar.Expect(low.Height, Comprobar.GreaterThanOrEqualTo(ToolSweep.MinHeight - 1e-9));
                Comprobar.Expect(high.Height, Comprobar.LessThanOrEqualTo(ToolSweep.MaxHeight + 1e-9));
                var sky = ToolSweepTestLib._sweep(look: Vector3.Create(1.0, 3.0, 0.0)).Trunk(@base, ToolSweepTestLib._up, 0.12, 3.0);
                Comprobar.Expect(sky.Height, Comprobar.CloseTo(ToolSweep.MaxHeight, 1e-9));
            });
            Comprobar.Test("en pendiente: el árbol más abajo se corta más arriba de su base", () =>
            {
                var lower = Vector3.Create(0.5, ToolSweepTestLib._r - 0.1, 0.0);
                var h = ToolSweepTestLib._sweep().Trunk(lower, ToolSweepTestLib._up, 0.12, 3.0);
                Comprobar.Expect(h.Height, Comprobar.CloseTo(TravelerBody.ChopHeight + 0.1, 1e-4));
            });
            Comprobar.Test("arbusto delante y tronco caído a los pies", () =>
            {
                Comprobar.Expect(ToolSweepTestLib._sweep().Round(Vector3.Create(0.6, ToolSweepTestLib._r, 0.1), 0.25, 0.4), Comprobar.IsNotNull);
                Comprobar.Expect(ToolSweepTestLib._sweep().Round(Vector3.Create(0.0, ToolSweepTestLib._r, 1.4), 0.25, 0.4), Comprobar.IsNull);
                var log = ToolSweepTestLib._sweep().Segment(Vector3.Create(0.4, ToolSweepTestLib._r + 0.1, -1.0), Vector3.Create(0.4, ToolSweepTestLib._r + 0.1, 1.0), 0.1);
                Comprobar.Expect(log, Comprobar.IsNotNull);
                Comprobar.Expect(log.Off, 0L);
            });
            Comprobar.Test("gana lo más centrado del arco", () =>
            {
                var s = ToolSweepTestLib._sweep();
                var center = s.Trunk(Vector3.Create(0.6, ToolSweepTestLib._r, 0.05), ToolSweepTestLib._up, 0.1, 3.0);
                var side = s.Trunk(Vector3.Create(0.3, ToolSweepTestLib._r, 0.35), ToolSweepTestLib._up, 0.1, 3.0);
                Comprobar.Expect(center.Off, Comprobar.LessThan(side.Off));
            });
        });
        Comprobar.Group("Imán de los sueltos (§6.2)", () =>
        {
            Comprobar.Test("pasar por encima lo recoge aunque esté a los pies", () =>
            {
                var c = ToolSweepTestLib._body();
                var onGround = Vector3.Create(0.05, ToolSweepTestLib._r + DropFall.Radius, 0.0);
                Comprobar.Expect(DropMagnet.Picks(DropMagnet.Distance(onGround, c, ToolSweepTestLib._up)), Comprobar.IsTrue);
            });
            Comprobar.Test("medio enterrado o en pendiente bajo los pies también", () =>
            {
                var c = ToolSweepTestLib._body();
                var buried = Vector3.Create(0.1, ToolSweepTestLib._r - 0.06, 0.1);
                Comprobar.Expect(DropMagnet.Picks(DropMagnet.Distance(buried, c, ToolSweepTestLib._up)), Comprobar.IsTrue);
            });
            Comprobar.Test("desde donde cayó, no desde donde lo soltó el anfitrión", () =>
            {
                // El botín de la copa sale a 2 u de alto: esa cuenta nunca llega.
                var c = ToolSweepTestLib._body();
                var released = Vector3.Create(0.1, ToolSweepTestLib._r + 2L, 0.0);
                Comprobar.Expect(DropMagnet.Picks(DropMagnet.Distance(released, c, ToolSweepTestLib._up)), Comprobar.IsFalse);
                var f = DropFall.Thrown(released, 7L);
                for (long i = 0; i < 120L * 6L && (!f.Asleep); i++)
                {
                    f.Step((double)1L / 120L, (Vector3 _1) => ToolSweepTestLib._r);
                }
                Comprobar.Expect(f.Asleep, Comprobar.IsTrue);
                // Parado donde cayó, se recoge.
                var there = f.Position + (ToolSweepTestLib._up * TravelerBody.FeetBelowCenter);
                Comprobar.Expect(DropMagnet.Picks(DropMagnet.Distance(f.Position, there, ToolSweepTestLib._up)), Comprobar.IsTrue);
            });
            Comprobar.Test("lo lejano no se recoge pero lo cercano tira", () =>
            {
                var c = ToolSweepTestLib._body();
                var far = Vector3.Create(0.9, ToolSweepTestLib._r, 0.0);
                var near = Vector3.Create(0.45, ToolSweepTestLib._r, 0.0);
                Comprobar.Expect(DropMagnet.Pull(DropMagnet.Distance(far, c, ToolSweepTestLib._up)), 0L);
                double d = DropMagnet.Distance(near, c, ToolSweepTestLib._up);
                Comprobar.Expect(DropMagnet.Picks(d), Comprobar.IsFalse);
                Comprobar.Expect(DropMagnet.Pull(d), Comprobar.GreaterThan(0L));
            });
        });
        Comprobar.Group("La muesca nace donde pegó el hacha (§5.13)", () =>
        {
            var tree = new ResourceNode(id: 9L, kind: NodeKind.Tree, @base: Vector3.Create(0.0, ToolSweepTestLib._r, 0.0), up: ToolSweepTestLib._up, height: 3.0, trunkRadius: 0.1);
            DartMap<string, object> hit(double y)
            {
                return new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", tree.Id },
                    { "a", 0.0 },
                    { "d", 1.0 },
                    { "y", y },
                    { "node", WorldAuthorityLib.NodeJson(tree) },
                    { "j", "yo" },
                };
            }
            Comprobar.Test("el primer golpe fija la altura; el tocón y el tronco la siguen", () =>
            {
                var w = new WorldChanges();
                var guest = new WorldChanges();
                var a = new WorldAuthority(w);
                long need = ChopTuning.HitsToFell(0.1);
                for (long i = 0; i < need; i++)
                {
                    // Los demás pegan cerca (a menos de newNotchGap): la ahondan, la
                    // muesca no se mueve.
                    foreach (var c in a.Handle(hit((i == 0) ? 0.32 : 0.25), (double)i))
                    {
                        w.Apply(c, me: "yo");
                        guest.Apply(c, me: "ana");
                    }
                    if (i == 0)
                    {
                        Comprobar.Expect(w.Hits[tree.Id].Height, Comprobar.CloseTo(0.32, 1e-9));
                    }
                }
                var back = new WorldChanges();
                back.LoadJson(w.ToJson((double)need));
                foreach (var x in DartList<WorldChanges>.Of(new WorldChanges[] { w, guest, back }))
                {
                    Comprobar.Expect(x.Felled[tree.Id].CutHeight, Comprobar.CloseTo(0.32, 1e-9));
                }
                var log = ((LogRecord)(object)w.Logs.Values.Single);
                Comprobar.Expect(log.Length, Comprobar.CloseTo(3L - 0.32, 1e-9));
                // El centro del tronco está sobre el corte.
                Comprobar.Expect((log.Center - tree.Base).Dot(ToolSweepTestLib._up), Comprobar.CloseTo(0.32 + (log.Length / 2L), 1e-4));
            });
            Comprobar.Test("acotada: ni en el suelo ni en la copa", () =>
            {
                Comprobar.Expect(ChopTuning.CutAt(0.0, 3.0), 0.05);
                Comprobar.Expect(ChopTuning.CutAt(2.0, 3.0), ChopTuning.CutMax);
                Comprobar.Expect(ChopTuning.CutAt(2.0, 0.6), Comprobar.CloseTo(0.24, 1e-9));
            });
            Comprobar.Test("sin altura (pedido viejo) queda la de siempre", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var req = D.Build(new DartMap<string, object>(), l2_ =>
                {
                    l2_.AddAll(hit(0.0));
                });
                req.Remove("y");
                for (long i = 0; i < ChopTuning.HitsToFell(0.1); i++)
                {
                    foreach (var c in a.Handle(req, (double)i))
                    {
                        w.Apply(c, me: "yo");
                    }
                }
                Comprobar.Expect(w.Felled[tree.Id].CutHeight, ResourceNode.CutHeight(3.0));
            });
            Comprobar.Test("la muesca curada empieza otra vez donde pegue el nuevo golpe", () =>
            {
                var hs = new TreeHits();
                hs.Hit(0.0, 1.0, 0.0, height: 0.3);
                hs.Hit(0.0, 1.0, 1.0, height: 0.22);
                Comprobar.Expect(hs.Height, 0.3);
                hs.Hit(0.0, 1.0, 1L + ChopTuning.NotchHeal + 1L, height: 0.12);
                Comprobar.Expect(hs.Height, 0.12);
                Comprobar.Expect(TreeHits.FromJson(hs.ToJson()).Height, 0.12);
            });
            // Tala [tree] pegando siempre a [y]; devuelve el mundo.
            WorldChanges fellAt(double y)
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                for (long i = 0; i < ChopTuning.HitsToFell(0.1); i++)
                {
                    foreach (var c in a.Handle(hit(y), (double)i))
                    {
                        w.Apply(c, me: "yo");
                    }
                }
                return w;
            }
            Comprobar.Test("pegar alto deja un tocón alto; bajo, uno bajo", () =>
            {
                var high = fellAt(0.45);
                var low = fellAt(0.08);
                Comprobar.Expect(high.Felled[tree.Id].CutHeight, Comprobar.CloseTo(0.45, 1e-9));
                Comprobar.Expect(low.Felled[tree.Id].CutHeight, Comprobar.CloseTo(0.08, 1e-9));
                // El tronco caído mide de la muesca hacia arriba.
                var lh = ((LogRecord)(object)high.Logs.Values.Single);
                var ll = ((LogRecord)(object)low.Logs.Values.Single);
                Comprobar.Expect(ll.Length - lh.Length, Comprobar.CloseTo(0.45 - 0.08, 1e-9));
                Comprobar.Expect((lh.Center - tree.Base).Dot(ToolSweepTestLib._up) - (lh.Length / 2L), Comprobar.CloseTo(0.45, 1e-4));
                Comprobar.Expect((ll.Center - tree.Base).Dot(ToolSweepTestLib._up) - (ll.Length / 2L), Comprobar.CloseTo(0.08, 1e-4));
            });
            Comprobar.Test("pegar claramente a otra altura abre otra grieta y la primera sigue", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                long need = ChopTuning.HitsToFell(0.1);
                double t = 0.0;
                void play(double y)
                {
                    foreach (var c in a.Handle(hit(y), t))
                    {
                        w.Apply(c, me: "yo");
                    }
                    t += 1L;
                }
                // Casi talado abajo…
                for (long i = 0; i < need - 1; i++)
                {
                    play(0.1);
                }
                Comprobar.Expect(w.Hits[tree.Id].Height, Comprobar.CloseTo(0.1, 1e-9));
                // …un golpe arriba (lejos) abre otra ahí, no lo voltea.
                play(0.1 + ChopTuning.NewNotchGap + 0.1);
                Comprobar.Expect(w.Felled, Comprobar.IsEmpty);
                var h = w.Hits[tree.Id];
                Comprobar.Expect(h.Height, Comprobar.CloseTo(0.32, 1e-9));
                Comprobar.Expect(h.Damage, 1L);
                Comprobar.Expect(h.Cuts, Comprobar.HasLength(2L));
                Comprobar.Expect(((ChopCut)(object)h.Cuts.First).Damage, need - 1);
                // La de abajo no se borró: un golpe más ahí y cae.
                play(0.1);
                Comprobar.Expect(w.Felled[tree.Id].CutHeight, Comprobar.CloseTo(0.1, 1e-9));
            });
            Comprobar.Test("mirando desde los ojos: arriba pega alto, abajo al pie", () =>
            {
                var @base = Vector3.Create(0.4, ToolSweepTestLib._r, 0.0);
                double at(double pitchDeg)
                {
                    double p = (pitchDeg * System.Math.PI) / 180L;
                    var s = ToolSweepTestLib._sweep(look: Vector3.Create(System.Math.Cos(p), System.Math.Sin(p), 0.0));
                    return s.Trunk(@base, ToolSweepTestLib._up, 0.1, 3.0).Height;
                }
                double up = at(25.0);
                double level = at(0.0);
                double down = at(-40.0);
                Comprobar.Expect(up, Comprobar.GreaterThan(level));
                Comprobar.Expect(level, Comprobar.GreaterThan(down));
                // De frente, a la altura de los ojos (dentro del alcance).
                Comprobar.Expect(level, Comprobar.CloseTo(System.Math.Min(ToolSweep.MaxHeight, TravelerBody.FeetBelowCenter + TravelerBody.EyeAboveCenter()), 1e-4));
                Comprobar.Expect(down, Comprobar.LessThan(0.15));
                Comprobar.Expect(up, ToolSweep.MaxHeight);
            });
        });
    }
}
