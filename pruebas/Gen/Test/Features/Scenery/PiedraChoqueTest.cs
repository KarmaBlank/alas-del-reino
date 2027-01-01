// Traducido de test/features/scenery/piedra_choque_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class PiedraChoqueTestLib
{

    /// <summary>
    /// El choque de la piedra picada sigue a lo que queda (`recursos.md`
    /// §5.12; bug del dueño: «al picar una piedra se va achicando, pero el
    /// choque no: no deja acercarse para seguir picando»).
    /// </summary>
    public static void MainOf()
    {
        const long seed = 42;
        const long id = 77;
        const double r = 0.2;
        var hulls = RockVariantsLib.BuildRockHulls(seed);
        for (long variantLoop = 0; variantLoop < RockVariantsLib.RockVariantCount; variantLoop++)
        {
            long variant = variantLoop;
            Comprobar.Test($"variante {variant}: 6 golpes del mismo lado", () =>
            {
                var up = Vector3.Create(0.1, 1.0, 0.05);
                up.Normalize();
                var ground = up * 1000.0;
                const double width = 1.6;
                const double yaw = 0.7;
                var x = RockHull.SideAxis(up, yaw);
                var z = x.Cross(up);
                Vector3 world(Vector3 l)
                {
                    return ground + (((x * l.X) + (up * l.Y) + (z * l.Z)) * width);
                }
                Vector3 dirWorld(Vector3 l)
                {
                    var o1_ = ((x * l.X) + (up * l.Y) + (z * l.Z));
                    o1_.Normalize();
                    return o1_;
                }
                DartList<double> data = new DartList<double>();
                Obstacle.Rock(ground, up, width, variant, yaw).WriteTo(data);
                var obstacles = new SceneryObstacles();
                obstacles.RockHulls = hulls;
                obstacles.Put("parche", DartTyped.Float32ListFromList(data), DartTyped.Int64ListFromList(DartList<long>.Of(new long[] { id })));
                var full = RockSolid.Variant(seed, variant);
                var side = Vector3.Create(1.0, 0.0, 0.3);
                side.Normalize();
                DartList<Vector3> sides = new DartList<Vector3>();
                var rnd = new DartRandom(variant);
                for (long blow = 1; blow <= 6; blow++)
                {
                    sides.Add(side);
                    (float[] Planes, RockSolid Solid) cut = RockBreaker.Chip(full, sides);
                    obstacles.RockCuts[id] = cut.Planes;
                    float[] planes = cut.Planes;
                    if (planes.Length < 4)
                    {
                        continue;
                    }
                    // La cara nueva: la del último corte.
                    long k = planes.Length - 4;
                    var n = Vector3.Create((double)planes[k], (double)planes[k + 1], (double)planes[k + 2]);
                    var fresh = D.Build(new DartList<long>(), l2_ =>
                    {
                        for (long f = 0; f < cut.Solid.Faces.Length; f++)
                        {
                            if (cut.Solid.IsFresh(f))
                            {
                                l2_.Add(f);
                            }
                        }
                    });
                    Comprobar.Expect(fresh, Comprobar.IsNotEmpty);
                    var face = cut.Solid.Faces[fresh.Reduce((long a, long b) => (cut.Solid.Ids[a] > cut.Solid.Ids[b]) ? a : b)];
                    var c = face.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) => s + p)) / (double)face.Length;
                    var cw = world(c);
                    var nw = dirWorld(n);
                    // Llega a 0,04 u de la cara nueva sin que lo empuje nada…
                    Comprobar.Expect(obstacles.Push(cw + (nw * (r + 0.04)), r), Comprobar.IsNull, reason: $"golpe {blow}: lo frena roca que ya no está");
                    // …y la cara nueva sigue chocando.
                    Comprobar.Expect(obstacles.Push(cw + (nw * (r - 0.04)), r), Comprobar.IsNotNull, reason: $"golpe {blow}: la cara nueva no choca");
                    // Nada empuja desde lo que se llevó el pico: puntos de la piedra
                    // entera que quedan a más de r + 0,01 fuera de algún corte.
                    for (long t = 0; t < 300; t++)
                    {
                        var l = Vector3.Create(rnd.NextDouble() * 2L - 1L, rnd.NextDouble() * 1.2, rnd.NextDouble() * 2L - 1L);
                        if (!PiedraChoqueTestLib._inside(hulls[variant], l))
                        {
                            continue;
                        }
                        bool @out = false;
                        for (long i = 0; i + 3 < planes.Length; i += 4L)
                        {
                            double s = (double)planes[i] * l.X + (double)planes[i + 1] * l.Y + (double)planes[i + 2] * l.Z - (double)planes[i + 3];
                            if (s * width > r + 0.01)
                            {
                                @out = true;
                            }
                        }
                        if (!@out)
                        {
                            continue;
                        }
                        Comprobar.Expect(obstacles.Push(world(l), r), Comprobar.IsNull, reason: $"golpe {blow}: empuja roca que ya no está");
                    }
                }
                // Golpeada y aún sin lasca: choca entera y el pico la alcanza (0.29.0: un
                // golpe la dejaba sin choque y no se podía seguir picando).
                Worldloom.Features.Scenery.Presentation.RockBreakView.NoteCuts(obstacles.RockCuts, id, RockBreaker.Chip(full, new DartList<Vector3>()).Planes);
                Comprobar.Expect(obstacles.Push(world(full.Center), r), Comprobar.IsNotNull, reason: "un golpe sin lasca la deja sin choque");
                Comprobar.Expect(obstacles.Touching(world(full.Center), r, rock: true), Comprobar.IsNotNull, reason: "un golpe sin lasca la deja fuera del alcance del pico");
                // Partida: no queda choque fantasma.
                obstacles.RockCuts[id] = new float[0L];
                Comprobar.Expect(obstacles.Push(world(full.Center), r), Comprobar.IsNull);
                Comprobar.Expect(obstacles.Touching(world(full.Center), r), Comprobar.IsNull);
                // Sin cortes (nunca picada) choca entera.
                obstacles.RockCuts.Remove(id);
                Comprobar.Expect(obstacles.Push(world(full.Center), r), Comprobar.IsNotNull);
            });
        }
        Comprobar.Test(("la forma picada y su choque son la misma: los vértices de la " + "piedra picada quedan sobre el choque"), () =>
        {
            const long variant = 2;
            var full = RockSolid.Variant(seed, variant);
            (float[] Planes, RockSolid Solid) cut = RockBreaker.Chip(full, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(1.0, 0.0, 0.0),
                Vector3.Create(0.0, 0.0, 1.0),
                Vector3.Create(-1.0, 0.0, 0.2),
            }));
            float[] all = DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l3_ =>
            {
                l3_.AddAll(D.Wide(hulls[variant]));
                l3_.AddAll(D.Wide(cut.Planes));
            }));
            foreach (var v in cut.Solid.Vertices)
            {
                double worst = DartDouble.NegativeInfinity;
                for (long i = 0; i + 3 < all.Length; i += 4L)
                {
                    worst = System.Math.Max(worst, (double)all[i] * v.X + (double)all[i + 1] * v.Y + (double)all[i + 2] * v.Z - (double)all[i + 3]);
                }
                // Sobre la superficie (ningún plano lo deja afuera ni muy adentro).
                Comprobar.Expect(worst, Comprobar.CloseTo(0L, 1e-3));
            }
        });
    }

    public static bool _inside(float[] planes, Vector3 l)
    {
        for (long i = 0; i + 3 < planes.Length; i += 4L)
        {
            if ((double)planes[i] * l.X + (double)planes[i + 1] * l.Y + (double)planes[i + 2] * l.Z > (double)planes[i + 3])
            {
                return false;
            }
        }
        return true;
    }
}
