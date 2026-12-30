// Traducido de test/features/building/v3_migration_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3MigrationTestLib
{

    /// <summary>
    /// Etapa 5b (`construccion_v3.md` §9): un mundo con bloques de antes de v3
    /// los devuelve en un cofre; el cimiento de bloques de una casa queda como
    /// cimiento de pieza.
    /// </summary>
    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        long id = 2;
        DartMap<string, object> piece(string type, double x, double z, double h)
        {
            return new DartMap<string, object>
            {
                { "i", id++ },
                { "b", 1L },
                { "o", type },
                { "x", x },
                { "z", z },
                { "h", h },
                { "g", 0.0 },
                { "j", "1" },
                { "t", 0.0 },
            };
        }
        DartMap<string, object> v2()
        {
            id = 2L;
            return new DartMap<string, object>
            {
                { "v", 2L },
                { "seq", 3L },
                { "next", 50L },
                { "bases", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    new DartMap<string, object>
                    {
                        { "b", 1L },
                        { "c", DartList<double>.Of(new double[] { 0.0, 12500.0, 0.0 }) },
                        { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
                        { "nombre", "Vieja" },
                    },
                }) },
                { "piezas", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    piece(Pieces.Suelo, 0.5 * c, 0.5 * c, l),
                    piece(Pieces.Pared, 0.5 * c, 0.0, l),
                    piece(Pieces.BloquePiedra, 0.5 * c, 0.5 * c, 0.0),
                    piece(Pieces.BloquePiedra, 0.5 * c, 0.5 * c, -l),
                    piece(Pieces.BloqueSillar, 3.5 * c, 0.5 * c, 0.0),
                }) },
                { "deshacer", new DartList<object>() },
            };
        }
        Comprobar.Test("los bloques vuelven en un cofre; el cimiento queda de pieza", () =>
        {
            var s = new BuildState();
            s.LoadJson(v2());
            Comprobar.Expect(s.Pieces.Values.Where((PieceRecord p) => Pieces.Of(p.Type).Category == PieceCategory.Blocks), Comprobar.IsEmpty);
            // El suelo y la pared siguen, con su id y lugar.
            Comprobar.Expect((s.Pieces[2L] is { } t1_ ? t1_.Type : default(string)), Pieces.Suelo);
            Comprobar.Expect((s.Pieces[3L] is { } t2_ ? t2_.Type : default(string)), Pieces.Pared);
            // Bajo el suelo, un cimiento en el lugar del bloque de arriba.
            var feet = s.Pieces.Values.Where((PieceRecord p) => p.Type == Pieces.CimientoPiedra).ToList();
            Comprobar.Expect(feet, Comprobar.HasLength(1L));
            Comprobar.Expect(((PieceRecord)(object)feet.Single).H, Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(((PieceRecord)(object)feet.Single).X, Comprobar.CloseTo(0.5 * c, 1e-9));
            // El cofre de devolución con lo que costaron los 3 bloques.
            var chests = s.Pieces.Values.Where((PieceRecord p) => p.Type == Pieces.Cofre);
            Comprobar.Expect(chests, Comprobar.HasLength(1L));
            var inv = s.Chests[((PieceRecord)(object)chests.Single).Id];
            var stone = Pieces.Of(Pieces.BloquePiedra).Cost;
            var ashlar = Pieces.Of(Pieces.BloqueSillar).Cost;
            foreach (var k in D.Build(new DartSet<string>(), l3_ =>
            {
                l3_.AddAll(stone.Keys);
                l3_.AddAll(ashlar.Keys);
            }))
            {
                Comprobar.Expect(inv.Count(k), 2 * (stone.Get(k) ?? 0) + (ashlar.Get(k) ?? 0), reason: k);
            }
            // Se guarda como v3 y al volver a cargar no cambia nada.
            var j = s.ToJson();
            Comprobar.Expect(j["v"], 3L);
            var again = new BuildState();
            again.LoadJson(j);
            Comprobar.Expect(again.Pieces.Length, s.Pieces.Length);
            Comprobar.Expect(again.Pieces.Values.Where((PieceRecord p) => p.Type == Pieces.Cofre), Comprobar.HasLength(1L));
        });
        Comprobar.Test("un guardado v2 no se vuelve a escalar", () =>
        {
            var s = new BuildState();
            s.LoadJson(v2());
            Comprobar.Expect(s.Pieces[3L].H, Comprobar.CloseTo(l, 1e-9));
        });
    }
}
