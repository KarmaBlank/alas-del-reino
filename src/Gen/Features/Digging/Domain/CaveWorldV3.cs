// Traducido de features/digging/domain/cave_world_v3.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Las cuevas v3 de un planeta (`cuevas_v3.md` §6.1, paso 3): la red de
/// cada región y el campo muestreado por trozos de 32 u, armados a pedido
/// y guardados mientras se usan. Lo leen el mallador (en su isolate) y la
/// física (en el del juego): cada uno arma lo suyo, igual en los dos
/// porque todo sale de la semilla.
///
/// Las piezas de una red no salen de su región (medido en 30 regiones), así
/// que un trozo pide solo las redes de las regiones que pisa.
/// </summary>
public partial class CaveWorldV3
{
    /// <summary>
    /// Lo más cerca del suelo que llega una cueva v3 (u): el techo queda a
    /// ≥ [CaveNetwork.minCover] y un hueco de faceta sube hasta
    /// [FacetRock.maxRecessDrop] más. Sobre esto no se pregunta.
    /// </summary>
    public const double Top = 9.0;
    /// <summary>
    /// Lo más hondo (u bajo el suelo): [CaveNetwork.maxDepth] más la altura
    /// de una sala.
    /// </summary>
    public const double Bottom = 100.0;
    /// <summary>
    /// Hasta dónde abre el suelo una boca (u, en la esfera del mar): el
    /// tramo de la bajada que pasa [top] mide hasta
    /// 2 × [CaveNetwork.mouthSpan] y el pasillo se aparta
    /// [CaveRamp.radius] de su eje.
    /// </summary>
    public const double MouthRadius = 18.0;
    /// <summary>
    /// Trozos guardados a la vez (~120 KB el peor): al pasarse se sueltan
    /// todos (el mallado y la física piden siempre los de alrededor).
    /// </summary>
    public const long MaxChunks = 96;
    public readonly CaveGeology Geology;
    /// <summary>
    /// El radio del suelo natural en una dirección unitaria (el agua cuenta
    /// como el mar: ninguna galería pasa bajo un lago).
    /// </summary>
    public readonly System.Func<double, double, double, double> Ground;
    public readonly DartMap<long, CaveNetwork> _networks = new DartMap<long, CaveNetwork>();
    public readonly DartMap<long, CaveChunkField> _chunks = new DartMap<long, CaveChunkField>();
    public CaveChunkField _last;
    public long _lastKey = -1;
    /// <summary>
    /// En el hilo del juego: nunca arma una red (20–60 ms, rompe los 60
    /// FPS). Las redes llegan armadas de un isolate ([adopt]); hasta
    /// entonces el campo de esa región es «roca lejos» (siempre con dato) y
    /// no tiene bocas.
    /// </summary>
    public bool WaitForNetworks = false;

    public CaveWorldV3(CaveGeology geology, System.Func<double, double, double, double> ground)
    {
        this.Geology = geology;
        this.Ground = ground;
    }

    /// <summary>Cuántos trozos y redes hay armados (para medir).</summary>
    public long ChunkCount
    {
        get => _chunks.Length;
    }

    public long NetworkCount
    {
        get => _networks.Length;
    }

    public static long _netKey(long face, long ra, long rb)
    {
        return (face * CaveNetwork.Regions + ra) * CaveNetwork.Regions + rb;
    }

    /// <summary>La red de la región (face, ra, rb); la arma si falta.</summary>
    public CaveNetwork Network(long face, long ra, long rb)
    {
        return _networks.PutIfAbsent(_netKey(face, ra, rb), () => new CaveNetwork(Geology, (face, ra, rb), Ground));
    }

    /// <summary>
    /// La red de la región si se puede tener sin esperar: ya armada, o
    /// armada aquí si no hay que esperar.
    /// </summary>
    public CaveNetwork _netOrNull(long face, long ra, long rb)
    {
        return WaitForNetworks ? _networks[_netKey(face, ra, rb)] : Network(face, ra, rb);
    }

    /// <summary>Si la red de la región ya está.</summary>
    public bool HasNetwork((long, long, long) r)
    {
        return _networks.ContainsKey(_netKey(r.Item1, r.Item2, r.Item3));
    }

    /// <summary>
    /// Una red armada en otro isolate. Los trozos ya guardados no la
    /// miraban: se sueltan.
    /// </summary>
    public void Adopt((long, long, long) r, CaveNetwork net)
    {
        _networks[_netKey(r.Item1, r.Item2, r.Item3)] = net;
        _chunks.Clear();
        _last = null;
        _lastKey = -1L;
    }

    /// <summary>La región (cara y celda de [CaveNetwork.regions] por lado) del punto.</summary>
    public static (long, long, long) RegionOf(double x, double y, double z)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
        long cell(double u)
        {
            return D.Clamp(D.Floor((((u + 1L) / 2L) * CaveNetwork.Regions)), 0L, CaveNetwork.Regions - 1);
        }
        return (f.Face, cell(f.U), cell(f.V));
    }

    /// <summary>
    /// El trozo (cx, cy, cz), sin armar sus ladrillos hasta que se pidan;
    /// null si falta la red de alguna región que pisa ([waitForNetworks]).
    /// </summary>
    public CaveChunkField Chunk(long cx, long cy, long cz)
    {
        long key = _key(cx, cy, cz);
        if (key == _lastKey)
        {
            return _last;
        }
        var c = _chunks[key];
        if (c is null)
        {
            // Las regiones que pisa el trozo (sus 8 esquinas).
            const double s = 32.0;
            var regions = new DartSet<(long, long, long)>();
            for (long k = 0; k < 8; k++)
            {
                regions.Add(RegionOf((cx + (k & 1)) * s, (cy + ((D.Shr(k, 1)) & 1)) * s, (cz + (D.Shr(k, 2))) * s));
            }
            DartList<CaveNetwork> nets = new DartList<CaveNetwork>();
            foreach ((long, long, long) r in regions)
            {
                var n = _netOrNull(r.Item1, r.Item2, r.Item3);
                if (n is null)
                {
                    return null;
                }
                nets.Add(n);
            }
            if (_chunks.Length >= MaxChunks)
            {
                _chunks.Clear();
            }
            c = _chunks[key] = new CaveChunkField(default(CaveChunkField.CtorLazy), cx, cy, cz, nets);
        }
        _last = c;
        _lastKey = key;
        return c;
    }

    /// <summary>
    /// Si puede haber cueva a menos de [radius] de (x, y, z), por las cotas
    /// de las piezas (sin armar ladrillos): la ocupación de las secciones.
    /// [radius] debe quedar dentro del trozo del punto más un trozo.
    /// </summary>
    public bool Reaches(double x, double y, double z, double radius)
    {
        const double s = 32.0;
        long cx = D.Floor((x / s));
        long cy = D.Floor((y / s));
        long cz = D.Floor((z / s));
        // El trozo del punto y, si la esfera se sale, los vecinos que toca.
        double fx = (x / s) - cx;
        double fy = (y / s) - cy;
        double fz = (z / s) - cz;
        double m = radius / s;
        for (long a = (fx < m) ? -1L : 0L; a <= ((fx > 1L - m) ? 1L : 0L); a++)
        {
            for (long b = (fy < m) ? -1L : 0L; b <= ((fy > 1L - m) ? 1L : 0L); b++)
            {
                for (long c = (fz < m) ? -1L : 0L; c <= ((fz > 1L - m) ? 1L : 0L); c++)
                {
                    if ((Chunk(cx + a, cy + b, cz + c) is { } t1_ ? t1_.Reaches(x, y, z, radius) : default(bool?)) ?? true)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Las bocas (en la esfera del mar) a menos de [range] u de la
    /// dirección de (x, y, z). Cada boca queda a ≥ [CaveNetwork.mouthInset]
    /// u del borde de su región: con [range] hasta eso basta mirar la región
    /// del punto.
    /// </summary>
    public DartList<Vector3> MouthsNear(double x, double y, double z, double range)
    {
        (long, long, long) r = RegionOf(x, y, z);
        var net = _netOrNull(r.Item1, r.Item2, r.Item3);
        if ((net is null) || net.Mouths.IsEmpty)
        {
            return new DartList<Vector3>();
        }
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double k = Geology.Sea / len;
        double px = x * k;
        double py = y * k;
        double pz = z * k;
        DartList<Vector3> @out = new DartList<Vector3>();
        foreach ((double, double, double) m in net.Mouths)
        {
            double dx = m.Item1 - px;
            double dy = m.Item2 - py;
            double dz = m.Item3 - pz;
            if (dx * dx + dy * dy + dz * dz < range * range)
            {
                @out.Add(Vector3.Create(m.Item1, m.Item2, m.Item3));
            }
        }
        return @out;
    }

    /// <summary>
    /// La boca más cercana a (x, y, z) en su región y las 8 de alrededor
    /// (para las herramientas y la foto), o null.
    /// </summary>
    public Vector3 NearestMouth(double x, double y, double z)
    {
        (long, long, long) r = RegionOf(x, y, z);
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double k = Geology.Sea / len;
        var p = Vector3.Create(x * k, y * k, z * k);
        Vector3 best = default;
        double bd = DartDouble.Infinity;
        for (long i = -1; i <= 1; i++)
        {
            for (long j = -1; j <= 1; j++)
            {
                long a = r.Item2 + i;
                long b = r.Item3 + j;
                if (a < 0 || b < 0 || a >= CaveNetwork.Regions || b >= CaveNetwork.Regions)
                {
                    continue;
                }
                foreach ((double, double, double) m in (_netOrNull(r.Item1, a, b) is { } t2_ ? t2_.Mouths : default(DartList<(double, double, double)>)) ?? new DartList<(double, double, double)>())
                {
                    var v = Vector3.Create(m.Item1, m.Item2, m.Item3);
                    double d = v.DistanceToSquared(p);
                    if (d < bd)
                    {
                        bd = d;
                        best = v;
                    }
                }
            }
        }
        return best;
    }

    public static long _key(long cx, long cy, long cz)
    {
        return ((D.Shl((cx + 1024), 22)) | (D.Shl((cy + 1024), 11))) | (cz + 1024);
    }

    /// <summary>
    /// La distancia con signo a la pared en (x, y, z) (negativa en el aire),
    /// interpolada de la rejilla de 0,5 u (lo mismo que ven la malla y la
    /// física, §7). Siempre con dato: arma lo que falte. Lejos de toda
    /// pared da ±[CaveChunkField.clampDistance].
    /// </summary>
    public double Distance(double x, double y, double z)
    {
        const double cell = 0.5;
        const long per = 64;
        // nodos por trozo y lado
        double fx = x / cell;
        double fy = y / cell;
        double fz = z / cell;
        long i = D.Floor(fx);
        long j = D.Floor(fy);
        long l = D.Floor(fz);
        // Lo común: los 8 nodos en el mismo trozo.
        // Sin la red todavía (en el hilo del juego): «roca lejos».
        if (((i & 63) != 63) && ((j & 63) != 63) && ((l & 63) != 63))
        {
            return (Chunk(D.Shr(i, 6), D.Shr(j, 6), D.Shr(l, 6)) is { } t3_ ? t3_.Sample(x, y, z) : default(double?)) ?? CaveChunkField.ClampDistance;
        }
        double tx = fx - i;
        double ty = fy - j;
        double tz = fz - l;
        double at(long a, long b, long c)
        {
            long gi = i + a;
            long gj = j + b;
            long gl = l + c;
            return (Chunk(D.Shr(gi, 6), D.Shr(gj, 6), D.Shr(gl, 6)) is { } t4_ ? t4_.Node(gi & (per - 1), gj & (per - 1), gl & (per - 1)) : default(double?)) ?? CaveChunkField.ClampDistance;
        }
        double c00 = at(0L, 0L, 0L) * (1L - tx) + at(1L, 0L, 0L) * tx;
        double c10 = at(0L, 1L, 0L) * (1L - tx) + at(1L, 1L, 0L) * tx;
        double c01 = at(0L, 0L, 1L) * (1L - tx) + at(1L, 0L, 1L) * tx;
        double c11 = at(0L, 1L, 1L) * (1L - tx) + at(1L, 1L, 1L) * tx;
        return (c00 * (1L - ty) + c10 * ty) * (1L - tz) + (c01 * (1L - ty) + c11 * ty) * tz;
    }
}
