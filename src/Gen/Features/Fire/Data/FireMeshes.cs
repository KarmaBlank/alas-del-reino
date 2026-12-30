// Traducido de features/fire/data/fire_meshes.dart.
#nullable disable
namespace Worldloom.Features.Fire.Data;


/// <summary>Una malla en arreglos planos con color RGBA por vértice.</summary>
public partial class FireArrays
{
    public readonly DartList<double> Pos = new DartList<double>();
    public readonly DartList<double> Nrm = new DartList<double>();
    public readonly DartList<double> Col = new DartList<double>();
    public readonly DartList<long> Idx = new DartList<long>();

    public float[] Positions
    {
        get => DartTyped.Float32ListFromList(Pos);
    }

    public float[] Normals
    {
        get => DartTyped.Float32ListFromList(Nrm);
    }

    public float[] Colors
    {
        get => DartTyped.Float32ListFromList(Col);
    }

    public uint[] Indices
    {
        get => DartTyped.Uint32ListFromList(Idx);
    }

    public long Vertices
    {
        get => D.DivInt(Pos.Length, 3);
    }

    public long _v(double x, double y, double z, DartList<double> c)
    {
        Pos.AddAll(DartList<double>.Of(new double[] { x, y, z }));
        Nrm.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
        Col.AddAll(c);
        return Vertices - 1;
    }
}

/// <summary>
/// Mallas del fuego (`fuego.md` §3), facetadas y sin luz: la llama y la
/// mancha de suelo quemado. El color de cada instancia las tiñe.
/// </summary>
public static partial class FireMeshes
{

    /// <summary>
    /// La llama: una punta de 6 caras de alto 1 y ancho 1 (base en y = 0),
    /// abombada en el medio. Abajo más oscura y opaca, la punta clara y
    /// transparente.
    /// </summary>
    public static FireArrays Flame()
    {
        var m = new FireArrays();
        const long sides = 6;
        var @base = DartList<double>.Of(new double[] { 0.9, 0.35, 0.1, 0.9 });
        var mid = DartList<double>.Of(new double[] { 1.0, 0.65, 0.2, 0.8 });
        var tip = DartList<double>.Of(new double[] { 1.0, 0.95, 0.6, 0.0 });
        DartList<long> b = new DartList<long>();
        DartList<long> md = new DartList<long>();
        for (long k = 0; k < sides; k++)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            // El medio girado media cara: se ve facetado, no liso.
            double a2 = a + (System.Math.PI / sides);
            b.Add(m._v(0.35 * System.Math.Cos(a), 0.0, 0.35 * System.Math.Sin(a), @base));
            md.Add(m._v(0.5 * System.Math.Cos(a2), 0.35, 0.5 * System.Math.Sin(a2), mid));
        }
        long t = m._v(0.0, 1.0, 0.0, tip);
        for (long k = 0; k < sides; k++)
        {
            long n = D.Mod((k + 1), sides);
            m.Idx.AddAll(DartList<long>.Of(new long[] { b[k], md[k], b[n], b[n], md[k], md[n] }));
            m.Idx.AddAll(DartList<long>.Of(new long[] { md[k], t, md[n] }));
        }
        return m;
    }

    /// <summary>
    /// La mancha quemada: un disco de radio 1 en el plano XZ, oscuro en el
    /// centro y transparente en el borde.
    /// </summary>
    public static FireArrays Scorch()
    {
        var m = new FireArrays();
        const long sides = 9;
        long c = m._v(0.0, 0.0, 0.0, DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 1.0 }));
        DartList<long> ring = new DartList<long>();
        DartList<long> edge = new DartList<long>();
        for (long k = 0; k < sides; k++)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            ring.Add(m._v(0.6 * System.Math.Cos(a), 0.0, 0.6 * System.Math.Sin(a), DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 0.9 })));
            edge.Add(m._v(System.Math.Cos(a + 0.3), 0.0, System.Math.Sin(a + 0.3), DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 0.0 })));
        }
        for (long k = 0; k < sides; k++)
        {
            long n = D.Mod((k + 1), sides);
            m.Idx.AddAll(DartList<long>.Of(new long[] { c, ring[n], ring[k] }));
            m.Idx.AddAll(DartList<long>.Of(new long[] { ring[k], ring[n], edge[k], ring[n], edge[n], edge[k] }));
        }
        return m;
    }

    /// <summary>
    /// Una bocanada de humo: un poliedro de 8 caras de radio 1, gris claro
    /// y algo transparente (el color de la instancia lo tiñe y lo apaga).
    /// </summary>
    public static FireArrays Smoke()
    {
        var m = new FireArrays();
        var c = DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0, 1.0 });
        var e = DartList<double>.Unmodifiable(new double[] { 0.85, 0.85, 0.85, 0.7 });
        long top = m._v(0.0, 1.0, 0.0, c);
        long bottom = m._v(0.0, -0.8, 0.0, e);
        DartList<long> ring = new DartList<long>();
        for (long k = 0; k < 4; k++)
        {
            double a = ((k * System.Math.PI) / 2L) + 0.4;
            ring.Add(m._v(System.Math.Cos(a), 0.1, System.Math.Sin(a), c));
        }
        for (long k = 0; k < 4; k++)
        {
            long n = D.Mod((k + 1), 4);
            m.Idx.AddAll(DartList<long>.Of(new long[] { ring[k], top, ring[n], ring[n], bottom, ring[k] }));
        }
        return m;
    }
}
