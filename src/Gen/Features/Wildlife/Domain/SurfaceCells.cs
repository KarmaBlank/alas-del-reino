// Traducido de features/wildlife/domain/surface_cells.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Una celda de la superficie del planeta (`pesca_y_cocina.md` §3.2):
/// cara del cubo y casilla (i, j). Unas 16 u de lado. Sirve para la fauna
/// y los cardúmenes: lo que nace en una celda sale igual en cualquier
/// máquina.
/// </summary>
public partial class SurfaceCell
{
    public readonly long Face;
    public readonly long I;
    public readonly long J;

    public SurfaceCell(long face, long i, long j)
    {
        this.Face = face;
        this.I = i;
        this.J = j;
    }

    public override bool Equals(object other)
    {
        return (other is SurfaceCell) && (((SurfaceCell)other).Face == Face) && (((SurfaceCell)other).I == I) && (((SurfaceCell)other).J == J);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Face, I, J));
    }

    public override string ToString()
    {
        return $"SurfaceCell({Face}, {I}, {J})";
    }

    public static bool operator ==(SurfaceCell a, SurfaceCell b) => D.Eq(a, b);
    public static bool operator !=(SurfaceCell a, SurfaceCell b) => !D.Eq(a, b);
}

/// <summary>La grilla de celdas para un planeta de radio [radius].</summary>
public partial class SurfaceGrid
{
    public readonly double Radius;
    public readonly double CellSize;
    /// <summary>Casillas por lado de cada cara.</summary>
    public readonly long PerFace;

    public SurfaceGrid(double radius, double cellSize = 16.0)
    {
        this.Radius = radius;
        this.CellSize = cellSize;
        this.PerFace = System.Math.Max(1L, D.Ceil((((System.Math.PI / 2L) * radius) / cellSize)));
    }

    /// <summary>La celda de la dirección [d] (no hace falta que sea unitaria).</summary>
    public SurfaceCell CellOf(Vector3 d)
    {
        var (face, u, v) = _faceUv(d);
        return new SurfaceCell(face, _index(u), _index(v));
    }

    public long _index(double t)
    {
        return D.Clamp(D.Floor((((t + 1L) / 2L) * PerFace)), 0L, PerFace - 1);
    }

    /// <summary>
    /// Dirección unitaria del punto (fu, fv) ∈ [0, 1]² dentro de [c]
    /// (0,5 y 0,5 es el centro).
    /// </summary>
    public Vector3 Direction(SurfaceCell c, double fu, double fv, Vector3 @out = null)
    {
        double u = ((c.I + fu) / PerFace) * 2L - 1L;
        double v = ((c.J + fv) / PerFace) * 2L - 1L;
        var o = @out ?? new Vector3(default(Vector3.CtorZero));
        switch (c.Face)
        {
            case 0:
                o.SetValues(1.0, u, v);
                break;
            case 1:
                o.SetValues(-1.0, u, v);
                break;
            case 2:
                o.SetValues(u, 1.0, v);
                break;
            case 3:
                o.SetValues(u, -1.0, v);
                break;
            case 4:
                o.SetValues(u, v, 1.0);
                break;
            default:
                o.SetValues(u, v, -1.0);
                break;
        }
        o.Normalize();
        return o;
    }

    /// <summary>
    /// Las celdas cuyo centro está a ≤ [range] u de [p] (sobre la
    /// superficie). Solo en la cara de [p]: en las aristas del cubo puede
    /// faltar una franja, sin importancia para la fauna.
    /// </summary>
    public DartList<SurfaceCell> CellsNear(Vector3 p, double range)
    {
        var c = CellOf(p);
        long k = D.Ceil((range / CellSize)) + 1;
        DartList<SurfaceCell> @out = new DartList<SurfaceCell>();
        var at = p.Normalized() * Radius;
        var tmp = new Vector3(default(Vector3.CtorZero));
        double lim = (range + CellSize) * (range + CellSize);
        for (long di = -k; di <= k; di++)
        {
            for (long dj = -k; dj <= k; dj++)
            {
                long i = c.I + di;
                long j = c.J + dj;
                if (i < 0 || j < 0 || i >= PerFace || j >= PerFace)
                {
                    continue;
                }
                var cell = new SurfaceCell(c.Face, i, j);
                Direction(cell, 0.5, 0.5, tmp);
                tmp.Scale(Radius);
                if (tmp.DistanceToSquared(at) <= lim)
                {
                    @out.Add(cell);
                }
            }
        }
        return @out;
    }

    public static (long, double, double) _faceUv(Vector3 d)
    {
        double ax = System.Math.Abs(d.X);
        double ay = System.Math.Abs(d.Y);
        double az = System.Math.Abs(d.Z);
        if (ax >= ay && ax >= az)
        {
            return ((d.X >= 0L) ? 0L : 1L, d.Y / ax, d.Z / ax);
        }
        if (ay >= az)
        {
            return ((d.Y >= 0L) ? 2L : 3L, d.X / ay, d.Z / ay);
        }
        return ((d.Z >= 0L) ? 4L : 5L, d.X / az, d.Y / az);
    }
}
