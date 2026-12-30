// Traducido de test/features/resources/fallen_log_length_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class FallenLogLengthTestLib
{

    /// <summary>
    /// El tronco caído mide lo que el fuste del árbol en pie
    /// (`recursos.md` §5.11.2), en todas las especies.
    /// </summary>
    public static void MainOf()
    {
        const long seed = 7;
        // Hasta dónde llega la corteza del tronco (cerca del eje) en la malla
        // del árbol en pie, como fracción de su alto: el fuste que se ve.
        double barkOnAxis(PlantVariant p)
        {
            var m = p.Lod0;
            double top = 0.0;
            for (long i = 0; i < m.VertexCount; i++)
            {
                if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - 0.3)) > 0.05)
                {
                    continue;
                }
                // corteza
                var v = m.Position(i);
                // Cerca del eje (el pino a veces se inclina un poco).
                if (System.Math.Sqrt(v.X * v.X + v.Z * v.Z) > p.TrunkRadius * 6L)
                {
                    continue;
                }
                top = System.Math.Max(top, v.Y);
            }
            return top / p.Height;
        }
        // Tala con la autoridad un árbol de [height] u y fuste [stemTop].
        double fell(double height, double stemTop)
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w);
            var n = new ResourceNode(id: 5L, kind: NodeKind.Tree, @base: Vector3.Create(0.0, 12500.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: height, trunkRadius: 0.18, stemTop: stemTop);
            for (long k = 0; k < 20 && w.Logs.IsEmpty; k++)
            {
                foreach (var c in a.Handle(new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", n.Id },
                    { "a", 0.3 },
                    { "d", 1.0 },
                    { "node", WorldAuthorityLib.NodeJson(n) },
                    { "j", "yo" },
                }, k * 0.5))
                {
                    w.Apply(c, me: "yo");
                }
            }
            Comprobar.Expect(w.Logs, Comprobar.IsNotEmpty);
            return ((LogRecord)(object)w.Logs.Values.Single).Length;
        }
        foreach (var kind in PlantKind.Values.Where((PlantKind k) => k.IsTree))
        {
            Comprobar.Test($"{kind.EnumName}: el tronco caído mide el fuste en pie (±10 %)", () =>
            {
                for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(kind); v++)
                {
                    long proto = PlantGeneratorLib.PlantPrototype(kind, v);
                    double share = PlantGeneratorLib.PlantStemShare(seed, proto);
                    var plant = PlantGeneratorLib.BuildPlant(kind, seed, v);
                    // El fuste que dice la escenografía es el del árbol armado: hasta
                    // donde empieza su copa, o en el pino hasta donde llega la
                    // corteza del eje.
                    double standing = (kind == PlantKind.Pine) ? barkOnAxis(plant) : (plant.CrownCenter.Y - plant.CrownRadii.Y) / plant.Height;
                    Comprobar.Expect(share, Comprobar.CloseTo(standing, standing * 0.1), reason: ($"{kind.EnumName} v{v}: fuste {D.ToStringAsFixed(share, 2L)}, " + $"en pie {D.ToStringAsFixed(standing, 2L)}"));
                    // Y el tronco caído mide eso, del corte para arriba.
                    double h = plant.Height;
                    double stem = h * share;
                    double cut = ResourceNode.CutHeight(h);
                    double log = fell(h, stem);
                    Comprobar.Expect(log, Comprobar.CloseTo(stem - cut, (stem - cut) * 0.1), reason: $"{kind.EnumName} v{v}");
                    // Nunca el árbol entero cuando tiene copa arriba del fuste.
                    if (share < 0.8)
                    {
                        Comprobar.Expect(log, Comprobar.LessThan((h - cut) * 0.7));
                    }
                }
            });
        }
        Comprobar.Test("sin fuste conocido (un pedido viejo), el alto de siempre", () =>
        {
            Comprobar.Expect(ChopTuning.FallenLength(6.0, 0.0, 0.2), Comprobar.CloseTo(5.8, 1e-9));
            Comprobar.Expect(ChopTuning.FallenLength(6.0, 2.5, 0.2), Comprobar.CloseTo(2.3, 1e-9));
            Comprobar.Expect(ChopTuning.FallenLength(6.0, 0.3, 0.2), Comprobar.CloseTo(5.8, 1e-9));
        });
    }
}
