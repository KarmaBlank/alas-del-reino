// Traducido de test/features/map/spyglass_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Map;

public static partial class SpyglassTestLib
{

    public static void MainOf()
    {
        const double r = 12500.0;
        Comprobar.Group("rayo del catalejo (mapa_y_marcas.md §6.2)", () =>
        {
            // Un planeta liso con una loma de 40 u en +X.
            double ground(Vector3 d)
            {
                return r + 40L * D.Clamp((double)((d.X > 0.999) ? (double)((d.X - 0.999) / 0.001) : (double)(0L)), 0L, 1L);
            }
            Comprobar.Test("mirando abajo da en el suelo, a la distancia justa", () =>
            {
                var eye = Vector3.Create(0.0, r + 10L, 0.0);
                var view = Vector3.Create(0.0, -1.0, 1.0);
                view.Normalize();
                var hit = SpyRayLib.SpyRay(eye, view, (Vector3 _1) => r);
                Comprobar.Expect(hit.Length, Comprobar.CloseTo(r, 1e-3));
                // Baja 10 u en 45°: ~14 u adelante.
                Comprobar.Expect(hit.DistanceTo(eye), Comprobar.CloseTo(14.14, 0.1));
            });
            Comprobar.Test("mirando al cielo no da en nada", () =>
            {
                var eye = Vector3.Create(0.0, r + 10L, 0.0);
                Comprobar.Expect(SpyRayLib.SpyRay(eye, Vector3.Create(0.0, 1.0, 0.0), (Vector3 _1) => r), Comprobar.IsNull);
            });
            Comprobar.Test("lejos (>4000 u) no da en nada", () =>
            {
                var eye = Vector3.Create(0.0, r + 2000L, 0.0);
                var view = Vector3.Create(0.0, -0.2, 1.0);
                view.Normalize();
                Comprobar.Expect(SpyRayLib.SpyRay(eye, view, (Vector3 _1) => r, reach: 4000.0), Comprobar.IsNull);
            });
            Comprobar.Test("da en la loma antes que en el suelo de atrás", () =>
            {
                // Desde arriba del polo +Y hacia +X, rasante: la loma de +X ataja.
                var eye = Vector3.Create(r * 0.04, r + 5L, 0.0);
                var target = Vector3.Create(1.0, 0.035, 0.0);
                target.Normalize();
                var view = ((target * (r + 30L)) - eye);
                view.Normalize();
                var hit = SpyRayLib.SpyRay(eye, view, ground, reach: 20000.0);
                Comprobar.Expect(hit, Comprobar.IsNotNull);
            });
        });
        Comprobar.Test("el catalejo: herramienta, con receta temprana a mano", () =>
        {
            var def = Items.Of(MapItems.Catalejo);
            Comprobar.Expect(def.Kind, ItemKind.Tool);
            Comprobar.Expect(Items.IsKnown(MapItems.Catalejo), Comprobar.IsTrue);
            var recipe = Recipes.ById(MapItems.Catalejo);
            Comprobar.Expect(recipe.Station, StationOfRecipes.Hand);
            Comprobar.Expect(recipe.Ingredients, new DartMap<string, long> { { Items.Resina, 2L }, { Items.Madera, 2L }, { Items.Cuerda, 1L } });
            Comprobar.Expect(recipe.LearnedBy, Comprobar.Contains(Items.Resina));
        });
    }
}
