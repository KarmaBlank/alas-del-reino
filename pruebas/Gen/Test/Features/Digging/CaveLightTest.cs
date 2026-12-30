// Traducido de test/features/digging/cave_light_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveLightTestLib
{

    /// <summary>Luz horneada (`cuevas_v2.md` §13): el llenado de cielo y de bloque.</summary>
    public static void MainOf()
    {
        // Un mundo de prueba: roca bajo z = 0; un pozo de 3 u de ancho baja de
        // la superficie hasta z = −12 y sigue en un túnel horizontal por x
        // hasta x = 60 (lejos de la boca, a oscuras). [dug]: un hueco extra.
        // A 1000 u del centro (el «abajo» de la rejilla es −z, como en el
        // planeta).
        const double cell = 2.0;
        const double z0 = 1000.0;
        double world(double x, double y, double zw, bool dug = false)
        {
            double z = zw - z0;
            if (z > 0L)
            {
                return -1.0;
            }
            double shaft = System.Math.Max(System.Math.Abs(x), System.Math.Abs(y)) - 1.5;
            double tunnel = System.Math.Max(System.Math.Max(System.Math.Abs(y), System.Math.Abs((z + 12L))) - 1.5, System.Math.Max((-x) - 1.5, x - 60L));
            double d = ((shaft <= 0L && z > (-13.5)) || tunnel <= 0L) ? -1.0 : 1.0;
            if (dug && System.Math.Abs((x - 30L)) < 1.5 && System.Math.Abs(y) < 1.5 && z > (-12L) && z < 0L)
            {
                d = -1.0;
            }
            return d;
        }
        CaveLight bake(double x0, double x1, bool dug = false)
        {
            return CaveLight.Bake(x0, -3.0, z0 - 15L, x1, 3.0, z0 + 3L, density: (double x, double y, double z) => world(x, y, z, dug: dug), open: (double x, double y, double z) => z > z0);
        }
        long at(CaveLight l, double x, double y, double z)
        {
            var (i, j, k) = CaveLight.CellOf(x, y, z + z0);
            return l.LightAt(i, j, k);
        }
        Comprobar.Test("el cielo da 15 en la boca y 0 en lo hondo sin fuentes", () =>
        {
            var l = bake(-5.0, 65.0);
            Comprobar.Expect(at(l, 0.0, 0.0, 0.5), CaveLight.Full, reason: "sobre la boca");
            // El pozo abierto, entero hasta el fondo (el cielo baja derecho).
            Comprobar.Expect(at(l, 0.0, 0.0, -11.0), CaveLight.Full);
            // Al doblar por el túnel, 2 menos por celda.
            Comprobar.Expect(at(l, 3L * cell, 0.0, -12.0), CaveLight.Full - 3 * CaveLight.Fall);
            // Al fondo del túnel, lejos: nada.
            Comprobar.Expect(at(l, 55.0, 0.0, -12.0), 0L);
            // La roca maciza: sin luz propia (la de sus vecinas solo en el borde).
            Comprobar.Expect(at(l, 30.0, 0.0, -6.0), 0L);
        });
        Comprobar.Test("un hongo ilumina en un radio de glow / fall celdas", () =>
        {
            var (si, sj, sk) = CaveLight.CellOf(45.0, 0.0, z0 - 12L);
            var l = CaveLight.Bake(-5.0, -3.0, z0 - 15L, 65.0, 3.0, z0 + 3L, density: (double x, double y, double z) => world(x, y, z), open: (double x, double y, double z) => z > z0, emitters: (CaveLight _1) => DartList<(long, long, long)>.Of(new (long, long, long)[] { (si, sj, sk) }));
            Comprobar.Expect(l.LightAt(si, sj, sk), CaveLight.Glow);
            for (long d = 1; d <= 7; d++)
            {
                long want = System.Math.Max(0L, CaveLight.Glow - CaveLight.Fall * d);
                Comprobar.Expect(l.LightAt(si + d, sj, sk), want, reason: $"a {d} celdas");
            }
            Comprobar.Expect(CaveLight.Reach(CaveLight.Glow), 4L);
        });
        Comprobar.Test("picar y re-hornear da lo mismo que hornear de cero", () =>
        {
            // Antes de picar, en x = 30 hay roca; después, un pozo nuevo con
            // cielo. Hornear la caja otra vez (lo que hace re-mallar
            // la sección) es igual a hornear el mundo picado de cero.
            var before = bake(20.0, 40.0);
            Comprobar.Expect(at(before, 30.0, 0.0, -4.5), 0L);
            var again = bake(20.0, 40.0, dug: true);
            var fresh = CaveLight.Bake(20.0, -3.0, z0 - 15L, 40.0, 3.0, z0 + 3L, density: (double x, double y, double z) => world(x, y, z, dug: true), open: (double x, double y, double z) => z > z0);
            Comprobar.Expect(again.Sky, fresh.Sky);
            Comprobar.Expect(again.Block, fresh.Block);
            // El pozo nuevo, iluminado hasta el fondo, y el túnel a su lado.
            Comprobar.Expect(at(again, 30.0, 0.0, -4.5), CaveLight.Full);
            Comprobar.Expect(at(again, 30L + 2L * cell, 0.0, -12.0), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("dos cajas que se pisan ven lo mismo en lo común (las costuras)", () =>
        {
            var a = bake(-5.0, 10.0);
            var b = bake(5.0, 20.0);
            for (double x = 6.0; x < 9L; x += cell)
            {
                for (double z = -14.0; z < 1L; z += cell)
                {
                    Comprobar.Expect(at(a, x, 0.0, z), at(b, x, 0.0, z), reason: $"en ({D.S(x)}, 0, {D.S(z)})");
                }
            }
        });
        Comprobar.Test("el canal del vértice: cielo y bloque de 0 a 1, por el AO", () =>
        {
            var l = bake(-5.0, 65.0);
            // En la boca, al aire: cielo entero, sin bloque.
            var (s, b) = l.Vertex(0.0, 0.0, z0 + 0.5, 0.0, 0.0, 1.0);
            Comprobar.Expect(s, Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(b, 0L);
            // Contra la pared del túnel (la normal hacia la roca): el AO baja.
            double open = l.Ao(1.0, 0.0, z0 - 12L, 0.0, 0.0, 1.0);
            double wall = l.Ao(1.0, 0.0, z0 - 13.4, 0.0, 0.0, -1.0);
            Comprobar.Expect(wall, Comprobar.LessThan(open));
            Comprobar.Expect(wall, Comprobar.GreaterThanOrEqualTo(CaveLight.AoFloor));
        });
    }
}
