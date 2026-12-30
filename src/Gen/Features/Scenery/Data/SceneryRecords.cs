// Traducido de features/scenery/data/scenery_records.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Capas del reparto (`scenery_v2.md` §2).</summary>
public static partial class SceneryLayer
{
    public const long Canopy = 0;
    public const long Understory = 1;
    public const long Rocks = 2;
}
public static partial class SceneryRecordsLib
{
    /// <summary>
    /// Registro de un objeto instanciado de la escenografía v2 (árbol,
    /// arbusto o piedra; `scenery_v2.md` §5), de a [recordStride] números en
    /// un `Float32List`:
    ///
    /// - 0..15: la matriz (columnas): ejes × escala y la base en el suelo;
    /// - 16..19 `fade`: nacimiento (lo pone quien lo muestra), inicio y fin
    ///   del fundido de salida, nivel (lo pone quien lo muestra);
    /// - 20..23 `look`: tono (rgb) y cuánto musgo (a; solo piedras);
    /// - 24..27 `moss`: color del musgo (rgb) y cuánto lo mece el viento (w);
    /// - 28: prototipo (especie y variante: índice en su capa);
    /// - 29: alto del objeto en el mundo (u); 30: radio del tronco (u);
    /// - 31: 1 si tiene bayas.
    /// </summary>
    public const long RecordStride = 32;
    /// <summary>Primer número de los atributos de instancia de `scenery.fmat`.</summary>
    public const long RecordAttributesOffset = 16;
    /// <summary>Cuántos números de atributos (fade, look, moss).</summary>
    public const long RecordAttributesLength = 12;

    /// <summary>
    /// Id estable de un objeto: parche + capa + celda (`scenery_v2.md` §2).
    /// Lo usa la tala (fase 3) y viaja en el coop.
    /// </summary>
    public static long SceneryObjectId(PatchKey key, long layer, long cell)
    {
        return ((((key.Face * 1024 + key.X) * 1024 + key.Y) * 4 + layer) * 1024) + cell;
    }

    /// <summary>El parche de un id (con el nivel de los parches de escenografía).</summary>
    public static PatchKey SceneryPatchOf(long id, long level)
    {
        long rest = D.DivInt(id, (1024L * 4L));
        long y = D.Mod(rest, 1024);
        long x = D.Mod((D.DivInt(rest, 1024)), 1024);
        long face = D.DivInt(rest, (1024L * 1024L));
        return new PatchKey(face, level, x, y);
    }

    /// <summary>
    /// Escribe en [out] la matriz de un objeto con ejes [x], [up], [z] (de
    /// mano derecha), escala [scale] (en el alto, [upScale] si se da) y base
    /// [base].
    /// </summary>
    public static void AddMatrix(DartList<double> @out, Vector3 x, Vector3 up, Vector3 z, double scale, Vector3 @base, double? upScale = default)
    {
        double sy = upScale ?? scale;
        var o1_ = @out;
        o1_.AddAll(DartList<double>.Of(new double[] { x.X * scale, x.Y * scale, x.Z * scale, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { up.X * sy, up.Y * sy, up.Z * sy, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { z.X * scale, z.Y * scale, z.Z * scale, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { @base.X, @base.Y, @base.Z, 1.0 }));
    }

    /// <summary>Prototipo del registro en [offset].</summary>
    public static long PrototypeOf(float[] records, long offset)
    {
        return D.Round((double)records[offset + 28]);
    }

    /// <summary>Base (en el suelo) del registro en [offset].</summary>
    public static Vector3 BaseOf(float[] records, long offset)
    {
        return Vector3.Create((double)records[offset + 12], (double)records[offset + 13], (double)records[offset + 14]);
    }

    /// <summary>"Arriba" (sin escala) del registro en [offset].</summary>
    public static Vector3 UpOf(float[] records, long offset)
    {
        return Vector3.Create((double)records[offset + 4], (double)records[offset + 5], (double)records[offset + 6]).Normalized();
    }

    /// <summary>Escala (de lado) del registro en [offset].</summary>
    public static double ScaleOf(float[] records, long offset)
    {
        return Vector3.Create((double)records[offset], (double)records[offset + 1], (double)records[offset + 2]).Length;
    }

    /// <summary>Una tangente cualquiera a [up].</summary>
    public static Vector3 TangentOf(Vector3 up)
    {
        var t = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        t.Normalize();
        return t;
    }

    /// <summary>
    /// Ejes (x, arriba, z) de mano derecha alrededor de [up], girados [yaw].
    /// Si no son de mano derecha la malla sale espejada y sus caras miran
    /// hacia adentro.
    /// </summary>
    public static (Vector3, Vector3, Vector3) FrameAround(Vector3 up, double yaw)
    {
        var t1 = SceneryRecordsLib.TangentOf(up);
        var t2 = up.Cross(t1);
        var x = (t1 * System.Math.Cos(yaw)) + (t2 * System.Math.Sin(yaw));
        var z = x.Cross(up);
        return (x, up, z);
    }
}
