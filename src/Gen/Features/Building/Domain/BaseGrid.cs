// Traducido de features/building/domain/base_grid.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Números de la grilla y de las bases (`construccion.md` §2).</summary>
public static partial class BaseRules
{
    /// <summary>
    /// Cuánto se agrandó la obra para el viajero de 0,49 u (§3.1): las
    /// mallas y medidas de las piezas están en unidades de modelo y se
    /// multiplican por esto (los muebles, por [furnitureScale]).
    /// </summary>
    public const double Scale = 1.75;
    /// <summary>
    /// Cuánto se agrandó la obra para el viajero de 0,49 u (§3.1): las
    /// mallas y medidas de las piezas están en unidades de modelo y se
    /// multiplican por esto (los muebles, por [furnitureScale]).
    /// </summary>
    public const double FurnitureScale = 1.5;
    /// <summary>Celda y nivel en unidades de modelo (las de antes de §3.1).</summary>
    public const double ModelCell = 0.4;
    /// <summary>Celda y nivel en unidades de modelo (las de antes de §3.1).</summary>
    public const double ModelLevel = 0.42;
    /// <summary>Lado de una celda (u): 0,4 × 1,75.</summary>
    public const double Cell = 0.7;
    /// <summary>Alto de una pared (u): los techos van encima. 0,42 × 1,75.</summary>
    public const double WallHeight = 0.735;
    /// <summary>
    /// Sin zonas (`construccion_v3.md` §6): una pieza va a la obra que
    /// tiene una pieza a menos de [reach] (u); si no, funda una nueva ahí.
    /// </summary>
    public const double Reach = 8.0;
    /// <summary>
    /// Hasta dónde llega la grilla de una obra desde su centro (u): más
    /// allá el plano se aparta del planeta y empieza otra obra.
    /// </summary>
    public const double MaxSpan = 64.0;
    /// <summary>Tope por memoria, no por zona (§6).</summary>
    public const long MaxBases = 256;
    public const long MaxPieces = 2000;
    /// <summary>Pendiente máxima bajo una pieza (25°).</summary>
    public const double MaxSlope = 0.4363323129985824;
    /// <summary>Distancia mínima entre piezas libres (además de sus radios).</summary>
    public const double FreeGap = 0.15;
}

/// <summary>
/// El marco de una base: centro en el suelo, «arriba» y dos ejes del
/// plano (x este, z norte, de mano derecha con y arriba). Pasa del mundo
/// a la grilla y de vuelta.
/// </summary>
public partial class BaseFrame
{
    /// <summary>
    /// Los vectores no cambian de identidad: una obra que viaja los mueve
    /// en su lugar ([moveTo]) y quien los tenga ve el marco nuevo.
    /// </summary>
    public readonly Vector3 Center;
    /// <summary>
    /// Los vectores no cambian de identidad: una obra que viaja los mueve
    /// en su lugar ([moveTo]) y quien los tenga ve el marco nuevo.
    /// </summary>
    public readonly Vector3 Up;
    /// <summary>
    /// Los vectores no cambian de identidad: una obra que viaja los mueve
    /// en su lugar ([moveTo]) y quien los tenga ve el marco nuevo.
    /// </summary>
    public readonly Vector3 East;
    /// <summary>
    /// Los vectores no cambian de identidad: una obra que viaja los mueve
    /// en su lugar ([moveTo]) y quien los tenga ve el marco nuevo.
    /// </summary>
    public readonly Vector3 North;
    /// <summary>
    /// El de una balsa (`balsa_y_viento.md` §2): el suelo de la obra es la
    /// cubierta, no el terreno ni el agua.
    /// </summary>
    public bool Afloat = false;

    public BaseFrame(Vector3 center, Vector3 up) : this(default(CtorAxes), center, up, _eastFor(up.Normalized()))
    {
    }

    /// <summary>
    /// Con su eje x pedido ([east], se endereza al plano de [up]): el de
    /// una obra que viaja sobre un titán (`colosales.md` §11.3).
    /// </summary>
    public struct CtorAxes { }
    public BaseFrame(CtorAxes _, Vector3 center, Vector3 up, Vector3 east)
    {
        this.Center = center;
        this.Up = up.Normalized();
        this.East = new Vector3(default(Vector3.CtorZero));
        this.North = new Vector3(default(Vector3.CtorZero));
        _orient(east);
    }

    public static Vector3 _eastFor(Vector3 up)
    {
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var o1_ = up.Cross(@ref);
        o1_.Normalize();
        return o1_;
    }

    public void _orient(Vector3 x)
    {
        var o2_ = East;
        o2_.SetFrom(x);
        o2_.AddScaled(Up, -x.Dot(Up));
        o2_.Normalize();
        // z = x × y: (x, y, z) de mano derecha.
        var o3_ = North;
        o3_.SetFrom(East.Cross(Up));
        o3_.Normalize();
    }

    /// <summary>Mueve el marco (la obra del lomo, cada cuadro con la pose del titán).</summary>
    public void MoveTo(Vector3 center, Vector3 up, Vector3 east)
    {
        this.Center.SetFrom(center);
        var o4_ = this.Up;
        o4_.SetFrom(up);
        o4_.Normalize();
        _orient(east);
    }

    /// <summary>(x, z, h) del punto [p]: sobre el plano y alto sobre el centro.</summary>
    public (double H, double X, double Z) ToLocal(Vector3 p)
    {
        var d = p - Center;
        return D.Let<(double, double, double), (double H, double X, double Z)>((d.Dot(East), d.Dot(North), d.Dot(Up)), static r_ => (H: r_.Item3, X: r_.Item1, Z: r_.Item2));
    }

    public Vector3 ToWorld(double x, double z, double h = 0.0)
    {
        return Center + (East * x) + (North * z) + (Up * h);
    }

    /// <summary>El giro [yaw] (radianes, desde el este hacia el norte) como dirección.</summary>
    public Vector3 Direction(double yaw)
    {
        return (East * System.Math.Cos(yaw)) + (North * System.Math.Sin(yaw));
    }
}

/// <summary>El encaje de §4 (Dart puro).</summary>
public static partial class GridSnap
{
    public const double C = 0.7;

    public static long _f(double v)
    {
        return D.Floor((v / C));
    }

    /// <summary>Encaja una pieza [def] apuntando a (x, z) con el giro pedido [yaw].</summary>
    public static (string Slot, double X, double Yaw, double Z) Snap(PieceDef def, double x, double z, double yaw)
    {
        switch (def.Snap)
        {
            case var c5_ when c5_ == global::Worldloom.Features.Building.Domain.Snap.Cell:
                long i = _f(x);
                long j = _f(z);
                long q = Quarter(yaw);
                return (Slot: $"c:{i}:{j}:{def.Layer.Index}", X: (i + 0.5) * C, Yaw: (def.Layer == CellLayer.Roof) ? (q * System.Math.PI) / 2L : 0.0, Z: (j + 0.5) * C);
            case var c6_ when c6_ == global::Worldloom.Features.Building.Domain.Snap.Edge:
                var (i2, j2, o) = NearestEdge(x, z);
                // R la da vuelta (§15): media vuelta más, el mismo lugar.
                double flip = (Quarter(yaw) >= 2) ? System.Math.PI : 0.0;
                return (Slot: $"e:{i2}:{j2}:{o}", X: (o == 0) ? (i2 + 0.5) * C : i2 * C, Yaw: ((o == 0) ? (double)(0L) : (double)(System.Math.PI / 2L)) + flip, Z: (o == 0) ? j2 * C : (j2 + 0.5) * C);
            case var c7_ when c7_ == global::Worldloom.Features.Building.Domain.Snap.Vertex:
                long i3 = D.Round((x / C));
                long j3 = D.Round((z / C));
                return (Slot: (string)(null), X: i3 * C, Yaw: (Quarter(yaw) * System.Math.PI) / 2L, Z: j3 * C);
            case var c8_ when c8_ == global::Worldloom.Features.Building.Domain.Snap.Free:
                double step = def.YawStep;
                return (Slot: (string)(null), X: D.Round((x / 0.1)) * 0.1, Yaw: D.Round((yaw / step)) * step, Z: D.Round((z / 0.1)) * 0.1);
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// El lado de celda más cercano a (x, z): (i, j, o). o = 0 es el lado
    /// horizontal (corre en x) en z = j·c; o = 1 el vertical en x = i·c.
    /// </summary>
    public static (long, long, long) NearestEdge(double x, double z)
    {
        long i = _f(x);
        long j = _f(z);
        double fx = (x / C) - i;
        double fz = (z / C) - j;
        (long, long, long) best = (i, j, 1L);
        double d = fx;
        if (1L - fx < d)
        {
            d = 1L - fx;
            best = (i + 1, j, 1L);
        }
        if (fz < d)
        {
            d = fz;
            best = (i, j, 0L);
        }
        if (1L - fz < d)
        {
            best = (i, j + 1, 0L);
        }
        return best;
    }

    /// <summary>Cuartos de vuelta (0..3) de [yaw].</summary>
    public static long Quarter(double yaw)
    {
        return D.Mod(((D.Mod(D.Round((yaw / (System.Math.PI / 2L))), 4)) + 4), 4);
    }
}
