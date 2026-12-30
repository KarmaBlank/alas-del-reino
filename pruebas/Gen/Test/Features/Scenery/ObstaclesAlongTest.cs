// Traducido de test/features/scenery/obstacles_along_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class ObstaclesAlongTestLib
{

    /// <summary>
    /// `combate.md` §18.30: la flecha contra árboles y construcciones sin
    /// saltarse un tronco fino entre dos pasos; `fuego.md` §2: qué hay en una
    /// celda.
    /// </summary>
    public static void MainOf()
    {
        float[] shapes(DartList<Obstacle> list)
        {
            DartList<double> @out = new DartList<double>();
            foreach (var o in list)
            {
                o.WriteTo(@out);
            }
            return DartTyped.Float32ListFromList(@out);
        }
        // Un tronco de radio 0,1 en z = 5 (de y = −1 a y = 1).
        var trunk = new Obstacle(Vector3.Create(0.0, 0.0, 5.0), Vector3.Create(0.0, 1.0, 0.0), 0.1, halfLength: 1.0);
        Comprobar.Test("el tramo encuentra el tronco aunque lo cruce entero en un paso", () =>
        {
            var o = new SceneryObstacles();
            o.Put("parche", shapes(DartList<Obstacle>.Of(new Obstacle[] { trunk })));
            (object Key, bool Rock, double T) hit = o.FirstAlong(Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 10.0), 0.01).Value;
            Comprobar.Expect(hit.Rock, Comprobar.IsFalse);
            Comprobar.Expect(hit.Key, "parche");
            // Toca a z ≈ 5 − 0,1 − 0,01.
            Comprobar.Expect(hit.T * 10L, Comprobar.CloseTo(4.89, 0.06));
            // Al lado no lo toca.
            Comprobar.Expect(o.FirstAlong(Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(1.0, 0.0, 10.0), 0.01), Comprobar.IsNull);
        });
        Comprobar.Test("de dos, el primero del tramo; con su clave", () =>
        {
            var o = new SceneryObstacles();
            o.Put("lejos", shapes(DartList<Obstacle>.Of(new Obstacle[] { trunk })));
            o.Put(("base", 1L), shapes(DartList<Obstacle>.Of(new Obstacle[]
            {
                new Obstacle(Vector3.Create(0.0, 0.0, 2.0), Vector3.Create(0.0, 1.0, 0.0), 0.1, halfLength: 1.0),
            })));
            (object Key, bool Rock, double T) hit = o.FirstAlong(Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 10.0), 0.01).Value;
            Comprobar.Expect(hit.Key, ("base", 1L));
            Comprobar.Expect(hit.T * 10L, Comprobar.CloseTo(1.89, 0.06));
        });
        Comprobar.Test("touching dice qué forma toca una esfera", () =>
        {
            var o = new SceneryObstacles();
            o.Put("parche", shapes(DartList<Obstacle>.Of(new Obstacle[] { trunk })));
            Comprobar.Expect((o.Touching(Vector3.Create(0.0, 0.0, 5.3), 0.25) is { } t1_ ? t1_.Key : default(object)), "parche");
            Comprobar.Expect(o.Touching(Vector3.Create(0.0, 0.0, 6.0), 0.25), Comprobar.IsNull);
        });
    }
}
