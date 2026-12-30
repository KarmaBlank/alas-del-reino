// Traducido de features/scenery/data/impostor_cache.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;

public static partial class ImpostorCacheLib
{
    /// <summary>
    /// Versión del horneado (`impostor_baker.dart`). Súbela si cambia cómo se
    /// pinta una vista (rasterizador, recorte, relleno de huecos, formato):
    /// un cambio de las mallas ya cambia la huella sola.
    /// </summary>
    public const long ImpostorBakerVersion = 12;
    public const long _magic = 1229803570;
    // «IMP2»
    public const long _head = 32;

    /// <summary>
    /// Caché en disco de los impostores (`scenery_v2.md` §5 y §19): hornear
    /// cuesta ~1 s en cada carga; leerlo, unos pocos ms. La clave es una
    /// huella de las mallas de cerca de los árboles (forma, color y recorte)
    /// más el tamaño de vista y [impostorBakerVersion]: si cambia el árbol,
    /// cambia el archivo, nunca se ve un impostor viejo.
    ///
    /// Lo leído se valida entero (§19.5): marca, versión, tamaño, suma de
    /// control, cuántos árboles y de qué vista, y que el atlas sirva
    /// ([impostorAtlasLooksRight]). Si algo falla se borra y se vuelve a
    /// hornear: nunca se usa un atlas a medias (copas negras).
    ///
    /// Sin disco (o con un archivo roto) hornea igual, sin avisar.
    /// </summary>
    public static ImpostorAtlas BakeImpostorsCached(DartList<PlantVariant> trees, long frame = 64, DartDirectory dir = null)
    {
        var file = ImpostorCacheLib._file(dir, ImpostorCacheLib.ImpostorFingerprint(trees, frame));
        try
        {
            if ((file is not null) && file.ExistsSync())
            {
                var atlas2 = ImpostorCacheLib.DecodeImpostorAtlas(file.ReadAsBytesSync(), frame: frame, tiles: trees.Length);
                if ((atlas2 is not null) && ImpostorCacheLib.ImpostorAtlasLooksRight(atlas2))
                {
                    return atlas2;
                }
                file.DeleteSync();
            }
        }
        catch (System.Exception _)
        {
        }
        var atlas = ImpostorBakerLib.BakeImpostors(trees, frame: frame);
        try
        {
            if (file is { } t1_) t1_.Parent.CreateSync(recursive: true);
            // Primero a un temporal: dos cargas a la vez nunca dejan uno a medias.
            var tmp = new DartFile($"{file.Path}.{D.Pid}.tmp");
            tmp.WriteAsBytesSync(ImpostorCacheLib.EncodeImpostorAtlas(atlas));
            tmp.RenameSync(file.Path);
        }
        catch (System.Exception _)
        {
        }
        return atlas;
    }

    public static DartFile _file(DartDirectory dir, long hash)
    {
        try
        {
            var @base = (dir is { } t2_ ? t2_.Path : default(string)) ?? ($"{DartDirectory.SystemTemp.Path}" + $"{DartPlatform.PathSeparator}alas_impostores");
            return new DartFile(($"{@base}{DartPlatform.PathSeparator}" + $"i{D.ToRadixString(hash, 16L)}_v{ImpostorCacheLib.ImpostorBakerVersion}.bin"));
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    /// <summary>
    /// Huella (FNV-1a de 64 bits, recortada a 53 para la web) de lo que
    /// define cada impostor: posiciones, normales, colores y uv de la malla de
    /// cerca de cada árbol, en orden, más el tamaño de vista.
    /// </summary>
    public static long ImpostorFingerprint(DartList<PlantVariant> trees, long frame)
    {
        long h = unchecked((long)0xcbf29ce484222325);
        const long prime = 1099511628211;
        void eat(long x)
        {
            h ^= x & 0xffffffffL;
            h = (h * prime) & 0x7fffffffffffffffL;
        }
        eat(frame);
        eat(trees.Length);
        foreach (var t in trees)
        {
            var m = t.Lod0;
            foreach (var list in DartList<float[]>.Of(new float[][] { m.Positions, m.Normals, m.Colors, m.Uvs }))
            {
                eat(list.Length);
                uint[] bits = DartTyped.Uint32ListView(list.Buffer, list.OffsetInBytes, list.Length);
                foreach (long b in bits)
                {
                    eat(b);
                }
            }
            eat(m.Indices.Length);
        }
        return h & 0x1fffffffffffffL;
    }

    /// <summary>Suma de control (FNV-1a de 32 bits) de [bytes] desde [from].</summary>
    public static long _checksum(byte[] bytes, long from)
    {
        long h = 0x811c9dc5L;
        for (long i = from; i < bytes.Length; i++)
        {
            h = ((h ^ (long)bytes[i]) * 0x01000193) & 0xffffffffL;
        }
        return h;
    }

    /// <summary>
    /// Si el atlas sirve para dibujar: tiene cobertura y ningún píxel cubierto
    /// es negro (el color guarda √albedo de hojas y corteza: nunca 0).
    /// </summary>
    public static bool ImpostorAtlasLooksRight(ImpostorAtlas a)
    {
        long px = a.Width * a.Height;
        if ((a.Color.Length != (px * 4)) || (a.Normal.Length != (px * 4)))
        {
            return false;
        }
        long covered = 0;
        for (long i = 0; i < px; i++)
        {
            if ((long)a.Color[i * 4 + 3] < 128)
            {
                continue;
            }
            covered++;
            if ((long)a.Color[i * 4] + (long)a.Color[i * 4 + 1] + (long)a.Color[i * 4 + 2] < 6)
            {
                return false;
            }
        }
        return covered > (D.DivInt(px, 100));
    }

    /// <summary>
    /// El atlas en bytes: cabecera (marca, versión, tamaño, suma de control),
    /// cuadros y las dos imágenes.
    /// </summary>
    public static byte[] EncodeImpostorAtlas(ImpostorAtlas a)
    {
        var head = new DartByteData(ImpostorCacheLib._head + a.Tiles.Length * 24);
        head.SetUint32(0L, ImpostorCacheLib._magic);
        head.SetUint32(4L, ImpostorCacheLib.ImpostorBakerVersion);
        head.SetUint32(8L, a.Width);
        head.SetUint32(12L, a.Height);
        head.SetUint32(16L, a.Frame);
        head.SetUint32(20L, a.Tiles.Length);
        long o = ImpostorCacheLib._head;
        foreach ((Vector3 Center, double Radius, long X, long Y) t in a.Tiles)
        {
            head.SetInt32(o, t.X);
            head.SetInt32(o + 4, t.Y);
            head.SetFloat32(o + 8, t.Center.X);
            head.SetFloat32(o + 12, t.Center.Y);
            head.SetFloat32(o + 16, t.Center.Z);
            head.SetFloat32(o + 20, t.Radius);
            o += 24L;
        }
        byte[] bytes = (D.Also(new DartBytesBuilder(copy: false), o3_ =>
        {
            o3_.Add(head.Buffer.AsUint8List());
            o3_.Add(a.Color);
            o3_.Add(a.Normal);
        })).TakeBytes();
        var o4_ = DartByteData.SublistView(bytes);
        o4_.SetUint32(24L, bytes.Length);
        o4_.SetUint32(28L, ImpostorCacheLib._checksum(bytes, ImpostorCacheLib._head));
        return bytes;
    }

    /// <summary>
    /// Lo contrario de [encodeImpostorAtlas]; null si no cuadra algo: marca,
    /// versión, largo, suma de control o (si se dan) la vista [frame] y
    /// cuántos árboles [tiles].
    /// </summary>
    public static ImpostorAtlas DecodeImpostorAtlas(byte[] bytes, long? frame = default, long? tiles = default)
    {
        if (bytes.Length < ImpostorCacheLib._head)
        {
            return null;
        }
        var d = DartByteData.SublistView(bytes);
        if (d.GetUint32(0L) != ImpostorCacheLib._magic)
        {
            return null;
        }
        if (d.GetUint32(4L) != ImpostorCacheLib.ImpostorBakerVersion)
        {
            return null;
        }
        long w = d.GetUint32(8L);
        long h = d.GetUint32(12L);
        long fr = d.GetUint32(16L);
        long n = d.GetUint32(20L);
        if ((frame is not null) && (fr != frame.Value))
        {
            return null;
        }
        if ((tiles is not null) && (n != tiles.Value))
        {
            return null;
        }
        if ((w == 0) || (h == 0) || w > 8192 || h > 8192 || n > 4096)
        {
            return null;
        }
        long image = w * h * 4;
        long start = ImpostorCacheLib._head + n * 24;
        if (d.GetUint32(24L) != bytes.Length)
        {
            return null;
        }
        if (bytes.Length != (start + 2 * image))
        {
            return null;
        }
        if (d.GetUint32(28L) != ImpostorCacheLib._checksum(bytes, ImpostorCacheLib._head))
        {
            return null;
        }
        DartList<(Vector3 Center, double Radius, long X, long Y)> list = new DartList<(Vector3 Center, double Radius, long X, long Y)>();
        long o = ImpostorCacheLib._head;
        for (long k = 0; k < n; k++)
        {
            list.Add((Center: Vector3.Create(d.GetFloat32(o + 8), d.GetFloat32(o + 12), d.GetFloat32(o + 16)), Radius: d.GetFloat32(o + 20), X: d.GetInt32(o), Y: d.GetInt32(o + 4)));
            o += 24L;
        }
        return new ImpostorAtlas(w, h, fr, DartTyped.Uint8ListFromList(bytes.Sublist(start, start + image)), DartTyped.Uint8ListFromList(bytes.Sublist(start + image)), list);
    }
}
