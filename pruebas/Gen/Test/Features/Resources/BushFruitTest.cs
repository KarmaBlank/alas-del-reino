// Traducido de test/features/resources/bush_fruit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class BushFruitTestLib
{
    /// <summary>
    /// La fruta del arbusto se ve o no (`recursos.md` §5.7.1, 2026-12-09):
    /// al sacudirlo se va con un fundido rápido y vuelve al día siguiente.
    /// </summary>
    public static readonly ResourceNode _node = new ResourceNode(id: 77L, kind: NodeKind.Bush, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 0.4, species: PlantKind.BerryBush.Index + 1, hasBerries: true);

    /// <summary>Sacude [_node] como el anfitrión en [t] y aplica en [worlds].</summary>
    public static void _shake(WorldAuthority a, double t, DartList<WorldChanges> worlds)
    {
        foreach (var c in a.Handle(new DartMap<string, object>
        {
            { "k", "tomar" },
            { "n", BushFruitTestLib._node.Id },
            { "node", WorldAuthorityLib.NodeJson(BushFruitTestLib._node) },
            { "j", "yo" },
        }, t))
        {
            foreach (var w in worlds)
            {
                w.Apply(c, me: "yo");
            }
        }
    }

    public static void MainOf()
    {
        const double @out = 0.35;
        const double back = 1.2;
        const double day = 1440.0;
        Comprobar.Test("sin sacudir, la fruta se ve entera", () =>
        {
            Comprobar.Expect(new WorldChanges().BerriesShown(BushFruitTestLib._node.Id, 1234.0), 1L);
        });
        Comprobar.Test("al sacudir se va con un fundido rápido y queda sin fruta", () =>
        {
            var w = new WorldChanges();
            BushFruitTestLib._shake(new WorldAuthority(w), 50.0, DartList<WorldChanges>.Of(new WorldChanges[] { w }));
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50.0), 1L);
            double mid = w.BerriesShown(BushFruitTestLib._node.Id, 50L + (@out / 2L));
            Comprobar.Expect(mid, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(w.BerriesFading(BushFruitTestLib._node.Id, 50L + (@out / 2L)), Comprobar.IsTrue);
            Comprobar.Expect(@out, Comprobar.LessThanOrEqualTo(0.5), reason: "el fundido es rápido");
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50L + @out), 0L);
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50L + day - 1L), 0L);
            Comprobar.Expect(w.BerriesFading(BushFruitTestLib._node.Id, 50L + day - 1L), Comprobar.IsFalse);
            // Sin fruta no se puede volver a sacudir (y no hay aviso que lo diga).
            Comprobar.Expect(w.CanShake(BushFruitTestLib._node.Id, 50L + day - 1L), Comprobar.IsFalse);
        });
        Comprobar.Test("vuelve al día siguiente, también con fundido", () =>
        {
            var w = new WorldChanges();
            BushFruitTestLib._shake(new WorldAuthority(w), 50.0, DartList<WorldChanges>.Of(new WorldChanges[] { w }));
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50L + day), 0L);
            Comprobar.Expect(w.CanShake(BushFruitTestLib._node.Id, 50L + day), Comprobar.IsTrue);
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50L + day + (back / 2L)), Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(w.BerriesFading(BushFruitTestLib._node.Id, 50L + day + (back / 2L)), Comprobar.IsTrue);
            Comprobar.Expect(w.BerriesShown(BushFruitTestLib._node.Id, 50L + day + back), 1L);
        });
        Comprobar.Test("se guarda y el invitado ve lo mismo", () =>
        {
            var host = new WorldChanges();
            var guest = new WorldChanges();
            BushFruitTestLib._shake(new WorldAuthority(host), 50.0, DartList<WorldChanges>.Of(new WorldChanges[] { host, guest }));
            var saved = new WorldChanges();
            saved.LoadJson(host.ToJson(60.0));
            foreach (double t in DartList<double>.Of(new double[] { 50.0, 50.1, 60.0, 50L + day + 0.3, 50L + day + 5L }))
            {
                double k = host.BerriesShown(BushFruitTestLib._node.Id, t);
                Comprobar.Expect(guest.BerriesShown(BushFruitTestLib._node.Id, t), k, reason: $"invitado en {D.S(t)}");
                Comprobar.Expect(saved.BerriesShown(BushFruitTestLib._node.Id, t), k, reason: $"guardado en {D.S(t)}");
            }
            // Con el reloj del invitado algo atrás, se ve entera hasta su hora.
            Comprobar.Expect(guest.BerriesShown(BushFruitTestLib._node.Id, 49.0), 1L);
        });
        Comprobar.Test("la mata de bayas trae su fruta aparte de la mata", () =>
        {
            for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(PlantKind.BerryBush); v++)
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.BerryBush, 7L, v);
                Comprobar.Expect(p.Berries, Comprobar.IsTrue);
                Comprobar.Expect(p.BerryMesh, Comprobar.IsNotNull);
                Comprobar.Expect(p.BerryMesh.TriangleCount, Comprobar.GreaterThan(0L));
            }
            Comprobar.Expect(PlantGeneratorLib.BuildPlant(PlantKind.RoundBush, 7L, 0L).BerryMesh, Comprobar.IsNull);
        });
    }
}
