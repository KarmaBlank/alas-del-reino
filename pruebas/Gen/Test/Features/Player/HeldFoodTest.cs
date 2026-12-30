// Traducido de test/features/player/held_food_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HeldFoodTestLib
{

    /// <summary>`primera_persona.md` §12.2: bayas y peces en la mano.</summary>
    public static void MainOf()
    {
        Comprobar.Test("las bayas y todos los peces tienen su malla en la mano", () =>
        {
            foreach (var id in D.Build(new DartList<string>(), l1_ =>
            {
                l1_.Add(Items.Baya);
                foreach (var f in FishCatalog.All)
                {
                    l1_.Add(f.ItemId);
                }
            }))
            {
                var m = ResourceMeshes.Held(id);
                Comprobar.Expect(m, Comprobar.IsNotNull, reason: id);
                Comprobar.Expect(m.Indices.Length, Comprobar.GreaterThan(30L), reason: id);
                // Del tamaño de lo que se empuña: cabe en la mano, se ve.
                var b = m.Bounds;
                var size = b.Max - b.Min;
                Comprobar.Expect(size.Y, Comprobar.InInclusiveRange(0.025, 0.11), reason: id);
                Comprobar.Expect(size.X, Comprobar.LessThan(0.06), reason: id);
                Comprobar.Expect(HeldFood.Shows(id), Comprobar.IsTrue, reason: id);
            }
            Comprobar.Expect(HeldFood.Shows(Items.Piedra), Comprobar.IsFalse);
            Comprobar.Expect(HeldFood.Shows(null), Comprobar.IsFalse);
        });
        Comprobar.Test("cada pez con el color de su especie", () =>
        {
            var a = ResourceMeshes.Held(FishCatalog.All[0].ItemId);
            var b = ResourceMeshes.Held(FishCatalog.All[1].ItemId);
            Comprobar.Expect(a.Colors, Comprobar.IsNot(Comprobar.Equals_(b.Colors)));
        });
        Comprobar.Test("el pez va de lado: plano en Z, la cabeza en el puño (+Y)", () =>
        {
            var m = ResourceMeshes.Held(((FishDef)(object)FishCatalog.All.First).ItemId);
            var size = m.Bounds.Max - m.Bounds.Min;
            Comprobar.Expect(size.Z, Comprobar.LessThan(size.X * 0.6));
            // El ojo (el punto más oscuro) del lado de la cabeza.
            float[] p = m.Positions;
            float[] c = m.Colors;
            double dark = 9.0;
            double eyeY = 0.0;
            for (long i = 0; i < (D.DivInt(p.Length, 3)); i++)
            {
                double v = (double)c[i * 3] + (double)c[i * 3 + 1] + (double)c[i * 3 + 2];
                if (v < dark)
                {
                    dark = v;
                    eyeY = (double)p[i * 3 + 1];
                }
            }
            double mid = (m.Bounds.Min.Y + m.Bounds.Max.Y) / 2L;
            Comprobar.Expect(eyeY, Comprobar.GreaterThan(mid));
        });
    }
}
