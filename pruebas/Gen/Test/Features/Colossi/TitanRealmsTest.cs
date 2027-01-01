// Traducido de test/features/colossi/titan_realms_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanRealmsTestLib
{

    /// <summary>Titanes de mar y de cielo (`colosales.md` §12).</summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        var from = Vector3.Create(0.0, 1.0, 0.0);
        var to = Vector3.Create(System.Math.Sin(6000L / r), System.Math.Cos(6000L / r), 0.0);
        var line = ColossusPlan.SkyLine(from, to, r);
        double plazaRadius(ColossusWalker w, ColossusKind k)
        {
            return (w.Center + (w.Up * ((k.PlazaY - ColossusShape.HipHeight) * k.Scale))).Length;
        }
        Comprobar.Test("tres reinos y especies de siluetas distintas", () =>
        {
            foreach (var realm in TitanRealm.Values)
            {
                Comprobar.Expect(ColossusKind.Of(realm).Length, Comprobar.GreaterThanOrEqualTo(2L));
            }
            Comprobar.Expect(ColossusKind.Of(TitanRealm.Tierra).Length, 5L);
            foreach (var k in ColossusKind.Values)
            {
                Comprobar.Expect(k.Fins, k.Realm != TitanRealm.Tierra, reason: k.EnumName);
                Comprobar.Expect(k.Plaza, Comprobar.GreaterThan(0L), reason: k.EnumName);
            }
            // El cono de la caracola sube más que la cúpula a la misma altura.
            Comprobar.Expect(ColossusKind.Caracola.Profile(0.5), Comprobar.LessThan(System.Math.Sqrt(1L - 0.25)));
        });
        Comprobar.Test("nada: la plaza 5 u sobre el agua, sin hundirse", () =>
        {
            var k = ColossusKind.Isla;
            var w = new ColossusFloater(line, (Vector3 _1) => r - 300L, flies: false, seaRadius: r, waterY: k.PlazaY * k.Scale - 5L, scale: k.Scale);
            for (long t = 0; t < 120L * 30L; t++)
            {
                w.Update((double)1L / 30L);
                if ((D.Mod(t, 30)) == 0)
                {
                    Comprobar.Expect(plazaRadius(w, k), Comprobar.CloseTo(r + 5L, 3L));
                }
            }
            Comprobar.Expect(w.Distance, Comprobar.GreaterThan(200L));
            Comprobar.Expect(w.Footfalls, Comprobar.IsEmpty);
        });
        Comprobar.Test("vuela: 700 u sobre el mar y ≥ 450 u sobre una loma", () =>
        {
            var k = ColossusKind.Manta;
            // Una loma de 600 u de alto en medio de la ruta, suave.
            double ground(Vector3 d)
            {
                double a = System.Math.Acos(D.Clamp((double)d.Normalized().Dot(from), -1.0, 1.0)) * r;
                return r - 50L + 650L * System.Math.Exp(-D.Pow((a - 3000L) / 900L, 2L));
            }
            var w = new ColossusFloater(line, ground, flies: true, seaRadius: r, scale: k.Scale);
            double low = DartDouble.Infinity;
            for (long t = 0; t < 2600L * 30L; t++)
            {
                w.Update((double)1L / 30L);
                double body = w.Center.Length - ColossusShape.HipHeight * k.Scale;
                low = System.Math.Min(low, body - ground(w.Direction));
                if (w.AtEnd)
                {
                    break;
                }
            }
            Comprobar.Expect(low, Comprobar.GreaterThanOrEqualTo(ColossusFloater.SkyClear));
            Comprobar.Expect(w.AtEnd, Comprobar.IsTrue);
            Comprobar.Expect(w.Center.Length - ColossusShape.HipHeight * k.Scale, Comprobar.CloseTo(r + ColossusFloater.SkyHeight, 12L));
        });
        Comprobar.Test("barato: 60 s de avance barato = 60 s caminando (±1 u)", () =>
        {
            ColossusWalker make()
            {
                return new ColossusWalker(line, (Vector3 _1) => r, scale: 1.0);
            }
            var a = make();
            var b = make();
            for (long t = 0; t < 30L * 30L; t++)
            {
                a.Update((double)1L / 30L);
                b.Update((double)1L / 30L);
            }
            for (long t = 0; t < 60L * 30L; t++)
            {
                a.Update((double)1L / 30L);
                b.Coast((double)1L / 30L);
            }
            Comprobar.Expect(b.Distance, Comprobar.CloseTo(a.Distance, 1L));
            Comprobar.Expect(b.Center.DistanceTo(a.Center), Comprobar.LessThan(5L));
            // Al volver acomoda los pies y sigue.
            b.Update((double)1L / 30L);
            Comprobar.Expect(b.Distance, Comprobar.CloseTo(a.Distance, 1.2));
        });
        Comprobar.Test("vuelos del cielo: en línea, 2–8 km, deterministas", () =>
        {
            for (long leg = 0; leg < 10; leg++)
            {
                var route = ColossusPlan.SkyNext(from, 42L, leg, r);
                Comprobar.Expect(route.Length, Comprobar.InInclusiveRange(1990L, 8010L));
                Comprobar.Expect(((Vector3)(object)ColossusPlan.SkyNext(from, 42L, leg, r).Points.Last), ((Vector3)(object)route.Points.Last));
            }
        });
        Comprobar.Test("mallas de cada especie: dentro del presupuesto", () =>
        {
            foreach (var k in ColossusKind.Values)
            {
                var near = new ColossusMesh(kind: k);
                var far = new ColossusMesh(kind: k, reduced: true);
                D.Print(($"{k.EnumName}: {near.Arrays.TriangleCount} cerca, " + $"{far.Arrays.TriangleCount} lejos"));
                // Las de aletas no llevan pies ni garras: algo menos.
                Comprobar.Expect(near.Arrays.TriangleCount, Comprobar.InInclusiveRange(k.Fins ? 3000L : 4000L, 20000L));
                Comprobar.Expect(far.Arrays.TriangleCount, Comprobar.LessThan(2000L));
            }
        });
        Comprobar.Test("el primero del cielo pasa por encima del inicio a los ~2 min", () =>
        {
            var viewer = Vector3.Create(0.3, 0.9, 0.2);
            viewer.Normalize();
            (string Id, ColossusKind Kind, ColossusRoute Route) first = (((string Id, ColossusKind Kind, ColossusRoute Route))(object)ColossusPlan.Skies(42L, r, viewer).First);
            // Arranca a ~400 u y pasa por el viajero (§12.4).
            var start = ((Vector3)(object)first.Route.Points.First);
            Comprobar.Expect(System.Math.Acos(D.Clamp((double)start.Dot(viewer), -1.0, 1.0)) * r, Comprobar.CloseTo(ColossusPlan.SkyFirstStart, 5L));
            double closest = DartDouble.Infinity;
            double at = 0.0;
            for (double d = 0.0; d < first.Route.Length; d += 5L)
            {
                var p = first.Route.At(d);
                double x = System.Math.Acos(D.Clamp((double)p.Dot(viewer), -1.0, 1.0)) * r;
                if (x < closest)
                {
                    closest = x;
                    at = d;
                }
            }
            Comprobar.Expect(closest, Comprobar.LessThan(5L));
            // A 3 u/s: en ~2 min.
            Comprobar.Expect((at / 3L) / 60L, Comprobar.InInclusiveRange(1.5, 3L));
            Comprobar.Expect(first.Route.Length, Comprobar.GreaterThan(at + 1900L));
        });
        Comprobar.Test("vuela sin volcarse: se inclina ≤ 3,5° al girar", () =>
        {
            var k = ColossusKind.Manta;
            // Una ruta con una curva cerrada.
            var mid = Vector3.Create(System.Math.Sin(2000L / r), System.Math.Cos(2000L / r), 0.0);
            var end = Vector3.Create(System.Math.Sin(2000L / r), System.Math.Cos(4000L / r), System.Math.Sin(2000L / r));
            end.Normalize();
            var route = new ColossusRoute(D.Build(new DartList<Vector3>(), l1_ =>
            {
                l1_.AddAll(ColossusPlan.SkyLine(from, mid, r).Points);
                l1_.AddAll(ColossusPlan.SkyLine(mid, end, r).Points.Skip(1L));
            }), r);
            var w = new ColossusFloater(route, (Vector3 _1) => r - 50L, flies: true, seaRadius: r, scale: k.Scale);
            double most = 0.0;
            for (long t = 0; t < 1500L * 30L; t++)
            {
                w.Update((double)1L / 30L);
                double tilt = System.Math.Asin(D.Clamp((double)w.Right.Dot(w.Direction), -1.0, 1.0));
                most = System.Math.Max(most, System.Math.Abs(tilt));
                if (w.AtEnd)
                {
                    break;
                }
            }
            Comprobar.Expect(most, Comprobar.LessThan((3.5 * System.Math.PI) / 180L));
        });
        Comprobar.Test("el panel habla según el reino", () =>
        {
            var sky = TitanDeck.Orders(TitanRealm.Cielo, holds: false);
            Comprobar.Expect((((string Detail, string Label))(object)sky.First).Label, Comprobar.Contains("Volar"));
            Comprobar.Expect((((string Detail, string Label))(object)sky.Last).Detail, Comprobar.IsNot(Comprobar.Contains("continente")));
            var sea = TitanDeck.Orders(TitanRealm.Mar, holds: true);
            Comprobar.Expect((((string Detail, string Label))(object)sea.First).Label, Comprobar.Contains("Nadar"));
            Comprobar.Expect(sea[1].Label, "Seguir");
            Comprobar.Expect((((string Detail, string Label))(object)TitanDeck.Orders(TitanRealm.Tierra, holds: false).Last).Detail, Comprobar.Contains("continente"));
        });
    }
}
