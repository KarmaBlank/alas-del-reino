// Traducido de test/features/resources/drop_floor_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class DropFloorTestLib
{

    /// <summary>
    /// Ningún suelto nace bajo el terreno (`recursos.md` §6.1): la copa de
    /// un árbol que cae hacia la ladera apuntaba hasta 1,3 u bajo tierra.
    /// </summary>
    public static void MainOf()
    {
        const double r0 = 12500.0;
        // Un hoyo: el suelo sube 0,5 u por cada u que se aleja del árbol,
        // hacia cualquier lado (caiga a donde caiga, cae ladera arriba).
        double slope(Vector3 d)
        {
            return r0 + 0.5 * System.Math.Sqrt(d.X * d.X + d.Z * d.Z) * r0;
        }
        // Tala con golpes a [cutY] un árbol de 5,4 u en la ladera y devuelve
        // cuánto sobre el suelo quedó cada suelto.
        DartList<double> fell(double cutY, bool withFloor)
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w, floor: withFloor ? (System.Func<Vector3, double>)(slope) : (System.Func<Vector3, double>)(null));
            var dir = Vector3.Create(0.0, 1.0, 0.0);
            var n = new ResourceNode(id: 9L, kind: NodeKind.Tree, @base: dir * slope(dir), up: dir, height: 5.4, trunkRadius: 0.16);
            for (long k = 0; k < 30 && w.Drops.IsEmpty; k++)
            {
                foreach (var c in a.Handle(new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", n.Id },
                    { "a", System.Math.PI },
                    { "d", 1.0 },
                    { "y", cutY },
                    { "node", WorldAuthorityLib.NodeJson(n) },
                    { "j", "yo" },
                }, k * 0.5))
                {
                    w.Apply(c, me: "yo");
                }
            }
            Comprobar.Expect(w.Drops, Comprobar.IsNotEmpty, reason: "el árbol no cayó");
            return D.Build(new DartList<double>(), l1_ =>
            {
                foreach (var d in w.Drops.Values)
                {
                    l1_.Add(d.Position.Length - slope(d.Position.Normalized()));
                }
            });
        }
        Comprobar.Test("la copa que cae ladera arriba nacía enterrada", () =>
        {
            // Sin suelo (como antes) algún suelto queda bajo la ladera.
            var above = fell(0.3, withFloor: false);
            Comprobar.Expect(above.Reduce(System.Math.Min), Comprobar.LessThan(-0.1));
        });
        foreach (double y in DartList<double>.Of(new double[] { 0.05, 0.12, 0.25, 0.39, 0.5 }))
        {
            Comprobar.Test($"talado a {D.S(y)} u: todo el botín nace sobre el suelo", () =>
            {
                foreach (double h in fell(y, withFloor: true))
                {
                    Comprobar.Expect(h, Comprobar.GreaterThanOrEqualTo(WorldAuthority.DropLift - 0.003));
                }
            });
        }
        Comprobar.Test("lo que ya está sobre el suelo no se mueve", () =>
        {
            var a = new WorldAuthority(new WorldChanges(), floor: (Vector3 _1) => r0);
            var high = Vector3.Create(0.0, r0 + 2L, 0.0);
            Comprobar.Expect(a.OnFloor(high), high);
            var low = Vector3.Create(0.0, r0 - 1L, 0.0);
            Comprobar.Expect(a.OnFloor(low).Length, Comprobar.CloseTo(r0 + WorldAuthority.DropLift, 0.003));
        });
        Comprobar.Test("la copa que cae ladera abajo no nace en el aire", () =>
        {
            // Un cerro: el suelo baja 0,5 u por cada u que se aleja del árbol.
            double hill(Vector3 d)
            {
                return r0 - 0.5 * System.Math.Sqrt(d.X * d.X + d.Z * d.Z) * r0;
            }
            var w = new WorldChanges();
            var a = new WorldAuthority(w, floor: hill);
            var dir = Vector3.Create(0.0, 1.0, 0.0);
            var n = new ResourceNode(id: 9L, kind: NodeKind.Tree, @base: dir * hill(dir), up: dir, height: 5.4, trunkRadius: 0.16);
            for (long k = 0; k < 30 && w.Drops.IsEmpty; k++)
            {
                foreach (var c in a.Handle(new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", n.Id },
                    { "a", System.Math.PI },
                    { "d", 1.0 },
                    { "y", 0.3 },
                    { "node", WorldAuthorityLib.NodeJson(n) },
                    { "j", "yo" },
                }, k * 0.5))
                {
                    w.Apply(c, me: "yo");
                }
            }
            Comprobar.Expect(w.Drops, Comprobar.IsNotEmpty);
            foreach (var d in w.Drops.Values)
            {
                double above = d.Position.Length - hill(d.Position.Normalized());
                // A radio 12 500 los floats dan ~0,3 mm de error.
                Comprobar.Expect(above, Comprobar.CloseTo(WorldAuthority.DropLift, 1e-3));
            }
        });
    }
}
