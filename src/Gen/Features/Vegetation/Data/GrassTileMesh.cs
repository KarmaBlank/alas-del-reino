// Traducido de features/vegetation/data/grass_tile_mesh.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// La malla de UNA tesela de hierba v2 (`grass_v2.md`), la misma para todo
/// el planeta: se sube a la GPU una vez. Las briznas no traen su forma
/// final; traen números que el shader (`grass_tiles.fmat`) convierte en
/// brizna sobre el suelo de cada instancia:
///
/// - position: (a, tipo, b): raíz en cuadros de la tesela (0..2); tipo 0
///   brizna, 1 centro de flor, 2 pétalo.
/// - normal: (ángulo, lado, al azar para la densidad); lado −1 / +1, en
///   la base y en la punta (las dos de la punta coinciden, salvo que el
///   shader le dé un píxel de ancho).
/// - uv: (0 base / 1 punta, rango). Con [buildGrassTileMesh] `rows` &gt; 1 hay
///   filas intermedias, para que la hoja se pueda curvar.
/// - uv1: (alto al azar, ancho al azar).
/// - tangent: (inclinación, separación de la raíz, alto de la brizna al
///   azar, color de la flor).
/// - color: blanco (el color de cada instancia lo multiplica).
/// </summary>
public partial class GrassTileMesh
{
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Uvs;
    public readonly float[] Uvs1;
    public readonly float[] Tangents;
    public readonly float[] Colors;
    public readonly uint[] Indices;

    public GrassTileMesh(float[] positions, float[] normals, float[] uvs, float[] uvs1, float[] tangents, float[] colors, uint[] indices)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Uvs = uvs;
        this.Uvs1 = uvs1;
        this.Tangents = tangents;
        this.Colors = colors;
        this.Indices = indices;
    }

    public long VertexCount
    {
        get => D.DivInt(Positions.Length, 3);
    }
}
public static partial class GrassTileMeshLib
{
    /// <summary>
    /// Qué parte de las matas lleva flor en la malla (la mitad se ve en el
    /// prado de siempre).
    /// </summary>
    public const double GrassFlowerShare = 0.1;

    /// <summary>
    /// Arma la tesela con las matas de rango menor a [maxRank] (1 = todas).
    /// Las tres versiones (completa, media, rala) salen de la misma lista de
    /// matas, así una mata es la misma en las tres y no salta al cambiar.
    /// [quadSize]: lado de un cuadro del terreno en u (para la densidad).
    /// [amount]: cuántas matas respecto de siempre; como salen en orden, con
    /// menos quedan las primeras y con más se agregan al final: las de siempre
    /// no se mueven.
    /// [rows]: en cuántos tramos va cada hoja a lo largo (1 = recta).
    /// </summary>
    public static GrassTileMesh BuildGrassTileMesh(double quadSize, double maxRank = 1.0, long rows = 1, double amount = 1.0)
    {
        double area = (2L * quadSize) * (2L * quadSize);
        long count = D.Round((area * GrassPatchBuilderLib.GrassDensity * amount));
        var rng = new DartRandom(1234L);
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        DartList<double> uv1 = new DartList<double>();
        DartList<double> tan = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        long vertices = 0;
        void vertex(double a, double kind, double b, double angle, double side, double keep, double tip, double rank, double tall, double width, double lean, double radial, double height, double flower)
        {
            pos.AddAll(DartList<double>.Of(new double[] { a, kind, b }));
            nor.AddAll(DartList<double>.Of(new double[] { angle, side, keep }));
            uv.AddAll(DartList<double>.Of(new double[] { tip, rank }));
            uv1.AddAll(DartList<double>.Of(new double[] { tall, width }));
            tan.AddAll(DartList<double>.Of(new double[] { lean, radial, height, flower }));
            vertices++;
        }
        for (long n = 0; n < count; n++)
        {
            // Siempre se sacan los mismos números aunque la mata no entre: así la
            // versión rala tiene exactamente las mismas matas de rango bajo.
            double a = rng.NextDouble() * 2L;
            double b = rng.NextDouble() * 2L;
            double yaw = rng.NextDouble() * 2L * System.Math.PI;
            double rank = rng.NextDouble();
            double tall = rng.NextDouble();
            double keep = rng.NextDouble();
            double flowerRoll = rng.NextDouble();
            long flowerKind = rng.NextInt(4L);
            var blades = D.Build(new DartList<(double Angle, double Height, double Lean, double Radial, double Width)>(), l1_ =>
            {
                for (long k = 0; k < 4; k++)
                {
                    l1_.Add(D.Let<(double, double, double, double, double), (double Angle, double Height, double Lean, double Radial, double Width)>((yaw + ((k * 2 * System.Math.PI) / 4L) + (rng.NextDouble() - 0.5), rng.NextDouble(), rng.NextDouble(), rng.NextDouble(), rng.NextDouble()), static r_ => (Angle: r_.Item1, Height: r_.Item2, Lean: r_.Item4, Radial: r_.Item5, Width: r_.Item3)));
                }
            });
            if (rank > maxRank)
            {
                continue;
            }
            foreach ((double Angle, double Height, double Lean, double Radial, double Width) bl in blades)
            {
                long v0 = vertices;
                foreach (var it3_ in D.Build(new DartList<(double, double)>(), l2_ =>
                {
                    for (long r = 0; r <= rows; r++)
                    {
                        l2_.AddAll(DartList<(double, double)>.Of(new (double, double)[] { (-1.0, (double)r / rows), (1.0, (double)r / rows) }));
                    }
                }))
                {
                    double side = it3_.Item1;
                    double tip = it3_.Item2;
                    vertex(a, 0.0, b, angle: bl.Angle, side: side, keep: keep, tip: tip, rank: rank, tall: tall, width: bl.Width, lean: bl.Lean, radial: bl.Radial, height: bl.Height, flower: 0.0);
                }
                // Los dos lados como triángulos de frente: a una cara de atrás el
                // motor le quita el sol y la mitad de las hojas salía oscura.
                for (long r = 0; r < rows; r++)
                {
                    long v = v0 + r * 2;
                    idx.AddAll(DartList<long>.Of(new long[] { v, v + 1, v + 3, v, v + 3, v + 2 }));
                    idx.AddAll(DartList<long>.Of(new long[] { v + 1, v, v + 3, v + 3, v, v + 2 }));
                }
            }
            // Flores mezcladas, pocas: un centro y 5 pétalos en copa. La malla
            // trae el 10 % de las matas con flor y la tirada en `radial`: el
            // prado de siempre muestra solo las de tirada < 0,05 (las mismas de
            // antes); el WW (§3.15), todas, en manchones (`grass_tiles.fmat`).
            if (flowerRoll < GrassTileMeshLib.GrassFlowerShare)
            {
                long v0 = vertices;
                vertex(a, 1.0, b, angle: yaw, side: 0.0, keep: keep, tip: 1.0, rank: rank, tall: tall, width: 0.0, lean: 0.0, radial: flowerRoll, height: 0.0, flower: (double)flowerKind);
                for (long k = 0; k < 5; k++)
                {
                    vertex(a, 2.0, b, angle: yaw + ((k * 2 * System.Math.PI) / 5L), side: 0.0, keep: keep, tip: 1.0, rank: rank, tall: tall, width: 0.0, lean: 0.0, radial: flowerRoll, height: 0.0, flower: (double)flowerKind);
                }
                for (long k = 0; k < 5; k++)
                {
                    long p = v0 + 1 + k;
                    long q = v0 + 1 + (D.Mod((k + 1), 5));
                    idx.AddAll(DartList<long>.Of(new long[] { v0, p, q, v0, q, p }));
                }
            }
        }
        float[] colors = new float[vertices * 4];
        colors.FillRange(0L, vertices * 4, 1.0);
        return new GrassTileMesh(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), uvs: DartTyped.Float32ListFromList(uv), uvs1: DartTyped.Float32ListFromList(uv1), tangents: DartTyped.Float32ListFromList(tan), colors: colors, indices: DartTyped.Uint32ListFromList(idx));
    }
}
