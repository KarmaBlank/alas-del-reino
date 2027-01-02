// Traducido de features/planet/domain/terrain_lod.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Un trozo cuadrado de una cara del cubo, en un nivel del árbol.
///
/// El nivel 0 es la cara entera; cada nivel parte el trozo en 4. En
/// coordenadas de la cara (de -1 a 1) ocupa `[u0, u0 + size]` en el eje `a`
/// y `[v0, v0 + size]` en el eje `b`.
/// </summary>
public partial class PatchKey
{
    public readonly long Face;
    public readonly long Level;
    public readonly long X;
    public readonly long Y;

    public PatchKey(long face, long level, long x, long y)
    {
        this.Face = face;
        this.Level = level;
        this.X = x;
        this.Y = y;
    }

    public double Size
    {
        get => (double)2 / (D.Shl(1L, Level));
    }

    public double U0
    {
        get => (-1L) + X * Size;
    }

    public double V0
    {
        get => (-1L) + Y * Size;
    }

    public PatchKey Parent
    {
        get => (Level == 0) ? (PatchKey)(null) : (PatchKey)(new PatchKey(Face, Level - 1, D.Shr(X, 1), D.Shr(Y, 1)));
    }

    public DartList<PatchKey> Children
    {
        get => D.Build(new DartList<PatchKey>(), l1_ =>
        {
            for (long j = 0; j < 2; j++)
            {
                for (long i = 0; i < 2; i++)
                {
                    l1_.Add(new PatchKey(Face, Level + 1, X * 2 + i, Y * 2 + j));
                }
            }
        });
    }

    /// <summary>Dirección unitaria del punto (u, v) de esta cara.</summary>
    public Vector3 Direction(double u, double v)
    {
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[Face];
        return TerrainLodLib.CubeToSphere(f.N.X + u * f.A.X + v * f.B.X, f.N.Y + u * f.A.Y + v * f.B.Y, f.N.Z + u * f.A.Z + v * f.B.Z);
    }

    /// <summary>[direction] en un vector que ya existe (`rendimiento.md` §10.21).</summary>
    public void DirectionInto(double u, double v, Vector3 @out)
    {
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[Face];
        double x = f.N.X + u * f.A.X + v * f.B.X;
        double y = f.N.Y + u * f.A.Y + v * f.B.Y;
        double z = f.N.Z + u * f.A.Z + v * f.B.Z;
        double x2 = x * x;
        double y2 = y * y;
        double z2 = z * z;
        @out.SetValues(x * System.Math.Sqrt(1L - (y2 / 2L) - (z2 / 2L) + ((y2 * z2) / 3L)), y * System.Math.Sqrt(1L - (z2 / 2L) - (x2 / 2L) + ((z2 * x2) / 3L)), z * System.Math.Sqrt(1L - (x2 / 2L) - (y2 / 2L) + ((x2 * y2) / 3L)));
    }

    public Vector3 CenterDirection
    {
        get => Direction(U0 + (Size / 2L), V0 + (Size / 2L));
    }

    public override bool Equals(object other)
    {
        return (other is PatchKey) && (((PatchKey)other).Face == Face) && (((PatchKey)other).Level == Level) && (((PatchKey)other).X == X) && (((PatchKey)other).Y == Y);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Face, Level, X, Y));
    }

    public override string ToString()
    {
        return $"PatchKey({Face}, L{Level}, {X}, {Y})";
    }

    public static bool operator ==(PatchKey a, PatchKey b) => D.Eq(a, b);
    public static bool operator !=(PatchKey a, PatchKey b) => !D.Eq(a, b);
}

/// <summary>
/// Decide qué parches mostrar: finos cerca de la cámara, toscos lejos.
///
/// Es lógica pura (sin motor gráfico) para poder probarla. Un parche se
/// parte en 4 cuando la cámara está más cerca que [splitFactor] veces su
/// tamaño. El resultado siempre cubre la esfera entera, sin huecos ni
/// parches encimados.
/// </summary>
public partial class TerrainLod
{
    public readonly double Radius;
    public readonly long MaxLevel;
    public readonly double SplitFactor;
    /// <summary>
    /// Altura máxima del terreno: una montaña más allá del horizonte del mar
    /// todavía puede asomarse, así que el horizonte se alarga con esto.
    /// </summary>
    public readonly double MaxElevation;
    /// <summary>
    /// Cuántos niveles del árbol junta cada parche (`rendimiento.md` §4.5):
    /// un parche de nivel L hace de los 4^[merge] de nivel L + [merge]. Se
    /// parte si la cámara está cerca de CUALQUIERA de ellos, como hacía el
    /// árbol sin juntar. Antes se medía al centro del parche grande: con
    /// [merge] = 3 la cámara quedaba «lejos» del centro aunque estuviera
    /// encima y el terreno se quedaba en ~12 parches de nivel 1–2, con
    /// vértices cada ~38 u (sin hundirse bajo lo picado: tapaba barrancos
    /// y bocas; §4.8).
    /// </summary>
    public readonly long Merge;

    public TerrainLod(double radius, long maxLevel, double splitFactor = 2.2, double maxElevation = 0.0, long merge = 0)
    {
        this.Radius = radius;
        this.MaxLevel = maxLevel;
        this.SplitFactor = splitFactor;
        this.MaxElevation = maxElevation;
        this.Merge = merge;
    }

    /// <summary>Tamaño aproximado en el mundo de un parche de ese nivel.</summary>
    public double WorldSize(long level)
    {
        return (Radius * (System.Math.PI / 2L)) / (D.Shl(1L, level));
    }

    /// <summary>
    /// Celdas por lado de un parche de nivel [level] si los más finos
    /// llevan [full] (`rendimiento.md` §7.3, 2026-12-17): los dos niveles
    /// más finos (hasta ~300 u de la cámara al ras), enteros; el siguiente,
    /// la mitad, y los demás, un cuarto. Lo de cerca no cambia, y la
    /// geometría del terreno, que con las copias de GLES era ~1,7 GB de la
    /// memoria, baja a ~40 %. La falda del borde crece con la celda, así
    /// que tapa también la rendija entre parches de distinta resolución.
    /// Con [rings] en false, todos enteros (para comparar).
    /// </summary>
    public long Resolution(long level, long full, bool rings = true)
    {
        if (!rings)
        {
            return full;
        }
        long rank = MaxLevel - level;
        if (rank <= 1)
        {
            return full;
        }
        if (rank == 2)
        {
            return System.Math.Max(8L, D.DivInt(full, 2));
        }
        return System.Math.Max(8L, D.DivInt(full, 4));
    }

    /// <summary>
    /// Las hojas del árbol vistas desde [camera]. [detail] multiplica el
    /// [splitFactor] (más de 1 = más detalle lejos, más parches).
    /// </summary>
    public DartSet<PatchKey> Leaves(Vector3 camera, double detail = 1.0)
    {
        double factor = SplitFactor * detail;
        var @out = new DartSet<PatchKey>();
        // Ángulo (desde el centro del planeta) hasta donde se puede ver algo:
        // el horizonte del mar más lo que asoma una montaña detrás de él.
        double camDist = camera.Length;
        var camDir = camera / camDist;
        double sea = (camDist > Radius) ? System.Math.Acos(Radius / camDist) : 0.0;
        double horizon = sea + System.Math.Acos(Radius / (Radius + System.Math.Min(MaxElevation, UsualTop)));
        // Lo alto de una montaña grande asoma desde más lejos; solo sus parches (`worldgen.md` §22.6).
        double farther = sea + System.Math.Acos(Radius / (Radius + MaxElevation));
        void visit(PatchKey k)
        {
            var center = k.CenterDirection * Radius;
            bool near = _near(k, center, camera, factor * WorldSize(k.Level));
            // Un parche que queda entero detrás del horizonte no se ve: no vale
            // la pena darle más detalle.
            double reach = (WorldSize(k.Level) / Radius) * 0.8;
            double angle = System.Math.Acos(D.Clamp((double)k.CenterDirection.Dot(camDir), -1.0, 1.0));
            bool hidden = angle - reach > horizon && (angle - reach > farther || !_tall(k.CenterDirection, reach));
            if (k.Level < MaxLevel && near && (!hidden))
            {
                k.Children.ForEach(visit);
            }
            else
            {
                @out.Add(k);
            }
        }
        for (long f = 0; f < TerrainLodLib.CubeFaces.Length; f++)
        {
            visit(new PatchKey(f, 0L, 0L, 0L));
        }
        return @out;
    }

    /// <summary>Lo más alto que llega el terreno fuera de las montañas grandes.</summary>
    public const double UsualTop = 230;
    /// <summary>Las montañas grandes del mundo.</summary>
    public Massif[] Massifs;

    bool _tall(Vector3 center, double reach)
    {
        if (Massifs is null) return false;
        foreach (var m in Massifs)
            if (center.X * m.X + center.Y * m.Y + center.Z * m.Z > System.Math.Cos(System.Math.Min(System.Math.PI, reach + ((m.Half > 0 ? m.Foot : Massif.Edge) + m.Half) / Radius))) return true;
        return false;
    }

    /// <summary>
    /// La cámara está a menos de [reach] del centro de alguno de los
    /// 4^[merge] trozos que junta [k] ([center] es el de [k]).
    /// </summary>
    public bool _near(PatchKey k, Vector3 center, Vector3 camera, double reach)
    {
        double d = camera.DistanceTo(center);
        if ((Merge == 0) || d < reach)
        {
            return d < reach;
        }
        // Ni la esquina más lejana llega: la mitad de la diagonal, con el
        // estiramiento del cubo a la esfera (hasta ~1,3 veces en el centro
        // de una cara), queda por debajo del tamaño entero.
        if (d - WorldSize(k.Level) > reach)
        {
            return false;
        }
        long n = D.Shl(1L, Merge);
        double step = k.Size / n;
        for (long j = 0; j < n; j++)
        {
            for (long i = 0; i < n; i++)
            {
                var c = k.Direction(k.U0 + (i + 0.5) * step, k.V0 + (j + 0.5) * step);
                if (camera.DistanceTo(c * Radius) < reach)
                {
                    return true;
                }
            }
        }
        return false;
    }
}
public static partial class TerrainLodLib
{
    public static readonly DartList<(Vector3 A, Vector3 B, Vector3 N)> CubeFaces = DartList<(Vector3 A, Vector3 B, Vector3 N)>.Of(new (Vector3 A, Vector3 B, Vector3 N)[]
    {
        (A: Vector3.Create(0.0, 1.0, 0.0), B: Vector3.Create(0.0, 0.0, 1.0), N: Vector3.Create(1.0, 0.0, 0.0)),
        (A: Vector3.Create(0.0, 0.0, 1.0), B: Vector3.Create(0.0, 1.0, 0.0), N: Vector3.Create(-1.0, 0.0, 0.0)),
        (A: Vector3.Create(0.0, 0.0, 1.0), B: Vector3.Create(1.0, 0.0, 0.0), N: Vector3.Create(0.0, 1.0, 0.0)),
        (A: Vector3.Create(1.0, 0.0, 0.0), B: Vector3.Create(0.0, 0.0, 1.0), N: Vector3.Create(0.0, -1.0, 0.0)),
        (A: Vector3.Create(1.0, 0.0, 0.0), B: Vector3.Create(0.0, 1.0, 0.0), N: Vector3.Create(0.0, 0.0, 1.0)),
        (A: Vector3.Create(0.0, 1.0, 0.0), B: Vector3.Create(1.0, 0.0, 0.0), N: Vector3.Create(0.0, 0.0, -1.0)),
    });

    /// <summary>
    /// Del cubo [-1, 1]³ a la esfera unitaria (proyección "spherify", más
    /// uniforme que normalizar sin más).
    /// </summary>
    public static Vector3 CubeToSphere(double x, double y, double z)
    {
        double x2 = x * x;
        double y2 = y * y;
        double z2 = z * z;
        return Vector3.Create(x * System.Math.Sqrt(1L - (y2 / 2L) - (z2 / 2L) + ((y2 * z2) / 3L)), y * System.Math.Sqrt(1L - (z2 / 2L) - (x2 / 2L) + ((z2 * x2) / 3L)), z * System.Math.Sqrt(1L - (x2 / 2L) - (y2 / 2L) + ((x2 * y2) / 3L)));
    }

    /// <summary>
    /// Lo que ya se puede mostrar de [wanted] sin esperar a que estén todos
    /// (`rendimiento.md` §10.15): cada zona cambia cuando sus parches están
    /// [ready]; las demás siguen con lo de ahora ([shown]). Cubre siempre todo,
    /// sin huecos ni parches encimados, si [shown] también lo hace.
    /// </summary>
    public static DartSet<PatchKey> ReadyCover(DartSet<PatchKey> wanted, DartSet<PatchKey> shown, System.Func<PatchKey, bool> ready)
    {
        DartSet<PatchKey> above(DartSet<PatchKey> leaves)
        {
            var @out = new DartSet<PatchKey>();
            foreach (var k in leaves)
            {
                for (PatchKey p = k.Parent; (p is not null) && @out.Add(p); p = p.Parent)
                {
                }
            }
            return @out;
        }
        var split = above(shown);
        void keep(PatchKey k, DartList<PatchKey> @out)
        {
            if (shown.Contains(k))
            {
                @out.Add(k);
            }
            else
            {
                foreach (var c in k.Children)
                {
                    keep(c, @out);
                }
            }
        }
        DartList<PatchKey> visit(PatchKey k)
        {
            if (wanted.Contains(k))
            {
                if (ready(k))
                {
                    return DartList<PatchKey>.Of(new PatchKey[] { k });
                }
                if ((!shown.Contains(k)) && (!split.Contains(k)))
                {
                    return null;
                }
                DartList<PatchKey> out2 = new DartList<PatchKey>();
                keep(k, out2);
                return out2;
            }
            DartList<PatchKey> @out = new DartList<PatchKey>();
            foreach (var c in k.Children)
            {
                var part = visit(c);
                if (part is null)
                {
                    return shown.Contains(k) ? (DartList<PatchKey>)(DartList<PatchKey>.Of(new PatchKey[] { k })) : (DartList<PatchKey>)(null);
                }
                @out.AddAll(part);
            }
            return @out;
        }
        return D.Build(new DartSet<PatchKey>(), l2_ =>
        {
            for (long face = 0; face < TerrainLodLib.CubeFaces.Length; face++)
            {
                if (visit(new PatchKey(face, 0L, 0L, 0L)) is { } s3_) l2_.AddAll(s3_);
            }
        });
    }
}
