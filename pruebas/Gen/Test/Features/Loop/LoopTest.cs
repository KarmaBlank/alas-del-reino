// Traducido de test/features/loop/loop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Loop;

public static partial class LoopTestLib
{

    public static void MainOf()
    {
        const double sea = 12500.0;
        // Suelo de prueba: lomas suaves según la dirección.
        double ground(Vector3 d)
        {
            return sea - 5L + (D.Mod((60L * System.Math.Abs((d.X * 3L))), 40L));
        }
        Comprobar.Group("FeatherField", () =>
        {
            FeatherField @field(long seed)
            {
                return new FeatherField(seed: seed, seaRadius: sea, surfaceRadius: ground, cloudBottom: sea + 50L, cloudTop: sea + 170L);
            }
            var here = Vector3.Create(0.0, sea, 0.0);
            Comprobar.Test("misma semilla, mismas plumas; otra semilla, otras", () =>
            {
                var a = @field(7L).Near(here, 900.0);
                var b = @field(7L).Near(here, 900.0);
                var c = @field(8L).Near(here, 900.0);
                Comprobar.Expect(a.Length, Comprobar.GreaterThan(10L));
                Comprobar.Expect(D.Build(new DartList<long>(), l1_ =>
                {
                    foreach ((long Id, FeatherKind Kind, Vector3 Position) f in a)
                    {
                        l1_.Add(f.Id);
                    }
                }), D.Build(new DartList<long>(), l2_ =>
                {
                    foreach ((long Id, FeatherKind Kind, Vector3 Position) f in b)
                    {
                        l2_.Add(f.Id);
                    }
                }));
                Comprobar.Expect(D.Build(new DartList<long>(), l3_ =>
                {
                    foreach ((long Id, FeatherKind Kind, Vector3 Position) f in a)
                    {
                        l3_.Add(f.Id);
                    }
                }), Comprobar.IsNot(D.Build(new DartList<long>(), l4_ =>
                {
                    foreach ((long Id, FeatherKind Kind, Vector3 Position) f in c)
                    {
                        l4_.Add(f.Id);
                    }
                })));
            });
            Comprobar.Test("números únicos y cerca del suelo o en las nubes", () =>
            {
                var all = @field(3L).Near(here, 1500.0);
                Comprobar.Expect(D.Build(new DartSet<long>(), l5_ =>
                {
                    foreach ((long Id, FeatherKind Kind, Vector3 Position) f in all)
                    {
                        l5_.Add(f.Id);
                    }
                }).Length, all.Length);
                foreach ((long Id, FeatherKind Kind, Vector3 Position) f in all)
                {
                    double h = f.Position.Length - sea;
                    if (f.Kind == FeatherKind.Cloud)
                    {
                        Comprobar.Expect(h, Comprobar.InInclusiveRange(50L, 170L));
                    }
                    else
                    {
                        double floor = ground(f.Position.Normalized());
                        Comprobar.Expect(f.Position.Length - ((floor > sea) ? floor : sea), Comprobar.InInclusiveRange(2L, 6L));
                    }
                }
            });
        });
        Comprobar.Test("niveles por plumas", () =>
        {
            Comprobar.Expect(new FlightProgress(0L).Level, 1L);
            Comprobar.Expect(new FlightProgress(9L).ToNext, 1L);
            Comprobar.Expect(new FlightProgress(10L).Level, 2L);
            Comprobar.Expect(new FlightProgress(60L).Level, 4L);
            Comprobar.Expect(new FlightProgress(150L).Level, 5L);
            Comprobar.Expect(new FlightProgress(150L).ToNext, 0L);
            Comprobar.Expect(new FlightProgress(30L).BoostScale, Comprobar.CloseTo(1.4, 1e-9));
        });
        Comprobar.Group("Santuarios", () =>
        {
            var shrines = new ShrineField(seed: 5L, seaRadius: sea, surfaceRadius: ground);
            Comprobar.Test("hay santuarios, sobre el mar, y se encuentran por su id", () =>
            {
                var list = shrines.Near(Vector3.Create(0.0, sea, 0.0), 4000.0);
                Comprobar.Expect(list, Comprobar.IsNotEmpty);
                foreach (var s in list)
                {
                    Comprobar.Expect(shrines.ById(s.Id), Comprobar.Same(s));
                    Comprobar.Expect(s.Position.Length, Comprobar.GreaterThanOrEqualTo(sea + 2L));
                }
            });
        });
        Comprobar.Test("progreso guardado por planeta", () =>
        {
            var dir = DartDirectory.SystemTemp.CreateTempSync("progreso");
            var store = new ProgressStore(file: new DartFile($"{dir.Path}/p.json"));
            var p = store.Load(42L);
            p.Feathers.AddAll(DartList<long>.Of(new long[] { 3L, 9L }));
            p.Shrines.Add(77L);
            p.Bonus = 5L;
            store.Save(42L, p);
            var back = store.Load(42L);
            Comprobar.Expect(back.Feathers, DartSet<long>.Of(new long[] { 3L, 9L }));
            Comprobar.Expect(back.Shrines, DartSet<long>.Of(new long[] { 77L }));
            Comprobar.Expect(back.Total, 7L);
            Comprobar.Expect(store.Load(43L).Total, 0L);
            dir.DeleteSync(recursive: true);
        });
    }
}
