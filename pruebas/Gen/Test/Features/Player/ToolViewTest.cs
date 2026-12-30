// Traducido de test/features/player/tool_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class ToolViewTestLib
{

    /// <summary>
    /// `combate.md` §18.29: las herramientas en reposo, a la orilla de la
    /// vista, el mango casi derecho y el filo al frente (pantalla 1456 × 819
    /// con la vista a 65°).
    /// </summary>
    public static void MainOf()
    {
        const double w = 1456.0;
        const double h = 819.0;
        double f = (h / 2L) / System.Math.Tan(HandView.ViewFov / 2L);
        Vector2 screen(Vector3 p)
        {
            return Vector2.Create((w / 2L) + ((f * p.X) / p.Z), (h / 2L) - ((f * p.Y) / p.Z));
        }
        (Quaternion Arm, Vector3 At, Quaternion Item) r = HandView.RightPlace(WeaponPose.Rest, tool: true);
        var q = r.Arm * r.Item;
        // Los vértices de [mesh] en la pantalla, como los pone la vista.
        DartList<(Vector2, double)> project(string name, DartList<double> pos)
        {
            double fit = HandView.ViewFit.Get(name) ?? 1.0;
            var g = HandView.ViewItemScale;
            return D.Build(new DartList<(Vector2, double)>(), l1_ =>
            {
                for (long i = 0; i < pos.Length; i += 3L)
                {
                    l1_.Add((screen(D.Also((D.Also(Vector3.Create(pos[i] * g.X, pos[i + 1] * g.Y * fit, pos[i + 2] * g.Z), o3_ =>
                    {
                        o3_.Scale(TravelerBody.Scale);
                        o3_.ApplyQuaternion(r.Item);
                        o3_.Scale(HandView.HandScale);
                        o3_.ApplyQuaternion(r.Arm);
                    })), o2_ => { o2_.Add(r.At); })), pos[i + 1]));
                }
            });
        }
        var tools = new DartMap<string, float[]>
        {
            { "hacha-vista", ResourceMeshes.Axe().Positions },
            { "pico-vista", DigMeshes.Pick().Positions },
            { "vista-azada", ResourceMeshes.Held(FarmItems.Azada).Positions },
        };
        Comprobar.Test("son herramientas de trabajo, no armas", () =>
        {
            Comprobar.Expect(HandView.ToolViews, Comprobar.ContainsAll(tools.Keys));
            Comprobar.Expect(HandView.ToolViews, Comprobar.Contains("martillo-vista"));
            Comprobar.Expect(HandView.ToolViews.Any((string n) => DartString.Contains(n, "espada")), Comprobar.IsFalse);
        });
        Comprobar.Test("la cabeza a la orilla: a la derecha del 62 % y bajo la mitad", () =>
        {
            var fist = screen(r.At);
            Comprobar.Expect(fist.X, Comprobar.InInclusiveRange(w * 0.72, w * 0.88));
            Comprobar.Expect(fist.Y, Comprobar.InInclusiveRange(h * 0.88, h * 1.02));
            foreach (var it4_ in tools.Entries)
            {
                var name = it4_.Key;
                var pos = it4_.Value;
                var pts = project(name, D.Wide(pos));
                double minY = pts.Map(((Vector2, double) p) => p.Item2).Reduce(System.Math.Min);
                var head = new Vector2(default(Vector2.CtorZero));
                long n = 0;
                foreach (var it5_ in pts)
                {
                    var s = it5_.Item1;
                    double y = it5_.Item2;
                    // Nada pasa por el círculo de la mira (15 % del alto).
                    Comprobar.Expect(s.DistanceTo(Vector2.Create(w / 2L, h / 2L)), Comprobar.GreaterThan(0.15 * h), reason: name);
                    Comprobar.Expect(s.X, Comprobar.GreaterThan(w * 0.58), reason: name);
                    Comprobar.Expect(s.Y, Comprobar.GreaterThan(h * 0.42), reason: name);
                    if (y < minY * 0.85)
                    {
                        head.Add(s);
                        n++;
                    }
                }
                head.Scale((double)1 / n);
                Comprobar.Expect(head.X, Comprobar.GreaterThan(w * 0.62), reason: name);
                Comprobar.Expect(head.Y, Comprobar.GreaterThan(h * 0.5), reason: name);
            }
        });
        Comprobar.Test("el mango casi derecho, ~20–30° hacia adentro y apenas adelante", () =>
        {
            var up = Vector3.Create(0.0, -1.0, 0.0);
            up.ApplyQuaternion(q);
            var fist = screen(r.At);
            var top = screen(r.At + (up * 0.1));
            double lean = (System.Math.Atan2(fist.X - top.X, fist.Y - top.Y) * 180L) / System.Math.PI;
            Comprobar.Expect(lean, Comprobar.InInclusiveRange(15L, 32L));
            Comprobar.Expect(up.Z, Comprobar.InInclusiveRange(0L, 0.3));
        });
        Comprobar.Test("el filo al frente, girado un poco hacia adentro", () =>
        {
            var edge = Vector3.Create(1.0, 0.0, 0.0);
            edge.ApplyQuaternion(q);
            Comprobar.Expect(edge.Z, Comprobar.GreaterThan(0.8));
            Comprobar.Expect(edge.X, Comprobar.InInclusiveRange(-0.5, -0.2));
            // Se ve algo de la cara (la silueta), no solo el canto.
            var face = Vector3.Create(0.0, 0.0, 1.0);
            face.ApplyQuaternion(q);
            Comprobar.Expect(System.Math.Abs(face.Z), Comprobar.InInclusiveRange(0.25, 0.7));
        });
        Comprobar.Test("el golpe queda igual: la herramienta llega a la misma pose", () =>
        {
            var (toolArm, toolIn) = HandView.ToolGuard;
            var (armGuard, itemIn, _) = HandView.GuardPoses;
            var (strike, _) = HandView.StrikePoses;
            // En el golpe la herramienta va igual en el mundo con las dos guardias.
            var weaponHit = strike * itemIn;
            var toolHit = HandView.WeaponArm(new WeaponPose(extend: 1.0), tool: true) * toolIn;
            foreach (var v in DartList<Vector3>.Of(new Vector3[] { Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 1.0, 0.0) }))
            {
                var a2 = weaponHit.AsRotationMatrix().Transformed(v);
                var b2 = toolHit.AsRotationMatrix().Transformed(v);
                Comprobar.Expect(a2.DistanceTo(b2), Comprobar.LessThan(1e-4));
            }
            // Y la guardia de las armas no se movió de la suya.
            var a = armGuard.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0));
            var b = toolArm.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0));
            Comprobar.Expect(a.DistanceTo(b), Comprobar.GreaterThan(0.1));
        });
    }
}
