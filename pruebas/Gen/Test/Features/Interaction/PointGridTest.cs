// Traducido de test/features/interaction/point_grid_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class PointGridTestLib
{

    /// <summary>Rejilla del objetivo de la E (`recursos.md` §5.1).</summary>
    public static void MainOf()
    {
        Comprobar.Test(("encuentra todo lo que está en el radio, también con coordenadas " + "negativas y del tamaño del planeta"), () =>
        {
            var rand = new DartRandom(3L);
            var grid = new PointGrid<long>(4.0);
            DartList<Vector3> pts = new DartList<Vector3>();
            var center = Vector3.Create(-8000.0, 9000.0, -3500.0);
            for (long i = 0; i < 2000; i++)
            {
                var p = center + (Vector3.Create(rand.NextDouble() - 0.5, rand.NextDouble() - 0.5, rand.NextDouble() - 0.5) * 60.0);
                pts.Add(p);
                grid.Add(i, p);
            }
            Comprobar.Expect(grid.Length, 2000L);
            for (long k = 0; k < 50; k++)
            {
                var at = pts[rand.NextInt(pts.Length)] + Vector3.Create(0.3, -0.2, 0.1);
                const double r = 4.0;
                var seen = new DartSet<long>();
                grid.Near(at, r, ((a0) => seen.Add(a0)));
                for (long i = 0; i < pts.Length; i++)
                {
                    if (pts[i].DistanceTo(at) <= r)
                    {
                        Comprobar.Expect(seen, Comprobar.Contains(i));
                    }
                }
                // Mira pocas celdas, no todo.
                Comprobar.Expect(seen.Length, Comprobar.LessThan(D.DivInt(pts.Length, 4)));
            }
        });
        Comprobar.Test("al limpiar no queda nada y se puede volver a llenar", () =>
        {
            var grid = new PointGrid<string>(2.0);
            grid.Add("a", Vector3.Create(1.0, 1.0, 1.0));
            grid.Clear();
            Comprobar.Expect(grid.Length, 0L);
            DartList<string> seen = new DartList<string>();
            grid.Near(Vector3.Create(1.0, 1.0, 1.0), 3.0, ((a0) => seen.Add(a0)));
            Comprobar.Expect(seen, Comprobar.IsEmpty);
            grid.Add("b", Vector3.Create(-1.0, -1.0, -1.0));
            grid.Near(Vector3.Create(0.0, 0.0, 0.0), 2.0, ((a0) => seen.Add(a0)));
            Comprobar.Expect(seen, DartList<string>.Of(new string[] { "b" }));
        });
    }
}
