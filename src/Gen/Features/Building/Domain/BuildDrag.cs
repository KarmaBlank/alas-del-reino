// Traducido de features/building/domain/build_drag.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Seguir construyendo con el clic mantenido (`construccion_v3.md` §12):
/// la pieza recién puesta marca una línea o un plano, y arrastrar la
/// mirada pone la siguiente al lado, una tras otra y sin saltos.
///
/// - Un poste o pilar sigue en su **vertical** (hacia abajo por un
///   acantilado o hacia arriba).
/// - Una pared sigue en su **plano**: a lo largo y en alto. Una viga o una
///   cerca, solo a lo largo.
/// - Un piso o un techo sigue en su **nivel**, también sobre el vacío.
///
/// Cuenta lo que se movió la mirada desde el clic, no dónde pega: un clic
/// corto nunca pone de más. Dart puro.
/// </summary>
public partial class BuildDrag
{
    /// <summary>Lo más lejos que llega un arrastre (casillas).</summary>
    public const long Most = 40;
    public readonly PieceDef Def;
    public readonly Sheet _kind;
    /// <summary>El último lugar por el que pasó.</summary>
    public (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) At;
    public readonly double _a0;
    public readonly double _b0;
    public long _a = 0;
    public long _b = 0;

    public struct CtorPrivate { }
    public BuildDrag(CtorPrivate _, PieceDef def, Sheet _kind, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) at, double _a0, double _b0)
    {
        this.Def = def;
        this._kind = _kind;
        this.At = at;
        this._a0 = _a0;
        this._b0 = _b0;
    }

    /// <summary>
    /// Empieza en [place] mirando desde [eye] hacia [dir] (x, alto, z del
    /// marco de la obra). null: esa pieza no se arrastra.
    /// </summary>
    public static BuildDrag Start(PieceDef def, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place, (double, double, double) eye, (double, double, double) dir)
    {
        var kind = _kindOf(def, place);
        if (kind is null)
        {
            return null;
        }
        (double, double)? p = _look(kind, place, eye, dir);
        return (p is null) ? (BuildDrag)(null) : (BuildDrag)(new BuildDrag(default(BuildDrag.CtorPrivate), def, kind, place, p.Value.Item1, p.Value.Item2));
    }

    /// <summary>
    /// Si [d] se arrastra: lo que arma una obra. Las vallas y los caminos
    /// no (siguen el terreno), ni las puertas, muebles y máquinas.
    /// </summary>
    public static bool Works(PieceDef d)
    {
        return ((bool)(d.Category switch
        {
            var c1_ when ((((c1_ == PieceCategory.Floors || c1_ == PieceCategory.Blocks) || c1_ == PieceCategory.Walls) || c1_ == PieceCategory.Roofs) || c1_ == PieceCategory.Foundations) => (!d.IsPath) && (d.Walk != WalkShape.Stair) && (d.Snap != Snap.Free),
            _ => false,
        }));
    }

    /// <summary>Un poste, pilar o pilote: algo alto en una esquina de la grilla.</summary>
    public static bool IsPost(PieceDef d)
    {
        return Works(d) && (d.Snap == Snap.Vertex) && d.ModelRadius <= 0.3 && (d.ModelHeight / BaseRules.ModelLevel) > 0.75;
    }

    public static Sheet _kindOf(PieceDef d, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place)
    {
        if (place.Free || (place.Slot is null) || (!Works(d)))
        {
            return null;
        }
        bool tall = (d.ModelHeight / BaseRules.ModelLevel) > 0.75;
        return ((Sheet)(d.Snap switch
        {
            var c3_ when c3_ == Snap.Vertex => IsPost(d) ? (Sheet)(Sheet.Column) : (Sheet)(null),
            var c4_ when c4_ == Snap.Edge => (tall && (!BuildGrid.IsBeam(d))) ? Sheet.Wall : Sheet.Rail,
            var c5_ when c5_ == Snap.Cell => Sheet.Floor,
            var c6_ when c6_ == Snap.Free => null,
        }));
    }

    /// <summary>Adónde apunta la mirada en la línea o el plano, en casillas.</summary>
    public static (double, double)? _look(Sheet kind, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, (double, double, double) eye, (double, double, double) dir)
    {
        const double c = 0.7;
        const double l = 0.735;
        var (ex, eh, ez) = eye;
        var (dx, dh, dz) = dir;
        switch (kind)
        {
            case var c7_ when c7_ == Sheet.Column:
                // El punto de la vertical más cerca de la mirada (en el plano).
                double flat = dx * dx + dz * dz;
                if (flat < 1e-3)
                {
                    return null;
                }
                double t = ((p.X - ex) * dx + (p.Z - ez) * dz) / flat;
                if (t <= 0L)
                {
                    return null;
                }
                return (0.0, (eh + dh * t) / l);
            case var c8_ when (c8_ == Sheet.Wall || c8_ == Sheet.Rail):
                double ax = System.Math.Cos(p.Yaw);
                double az = System.Math.Sin(p.Yaw);
                // La normal de la pared, en el plano.
                double along = dx * (-az) + dz * ax;
                if (System.Math.Abs(along) < 0.03)
                {
                    return null;
                }
                double t2 = ((p.X - ex) * (-az) + (p.Z - ez) * ax) / along;
                if (t2 <= 0L)
                {
                    return null;
                }
                double u = ((ex + dx * t2) * ax + (ez + dz * t2) * az) / c;
                return (u, (kind == Sheet.Rail) ? 0.0 : (eh + dh * t2) / l);
            case var c9_ when c9_ == Sheet.Floor:
                if (System.Math.Abs(dh) < 0.03)
                {
                    return null;
                }
                double t3 = (p.H - eh) / dh;
                if (t3 <= 0L)
                {
                    return null;
                }
                return ((ex + dx * t3) / c, (ez + dz * t3) / c);
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// La casilla que sigue hacia donde se mira ahora, o null si ya está
    /// ahí. No avanza: eso lo hace [advance] cuando se puso (o ya había una).
    /// </summary>
    public (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)? Next((double, double, double) eye, (double, double, double) dir)
    {
        (double, double)? p = _look(_kind, At, eye, dir);
        if (p is null)
        {
            return null;
        }
        long da = D.Clamp(D.Round((p.Value.Item1 - _a0)), -Most, Most) - _a;
        long db = D.Clamp(D.Round((p.Value.Item2 - _b0)), -Most, Most) - _b;
        if ((da == 0) && (db == 0))
        {
            return null;
        }
        return (System.Math.Abs(da) > System.Math.Abs(db)) ? ((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)?)(_step(D.Sign(da), 0L)) : ((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)?)(_step(0L, D.Sign(db)));
    }

    public (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) _step(long a, long b)
    {
        const double c = 0.7;
        const double l = 0.735;
        double x = At.X;
        double z = At.Z;
        long level = At.Level;
        if (_kind == Sheet.Floor)
        {
            x += a * c;
            z += b * c;
        }
        else
        {
            x += a * c * System.Math.Cos(At.Yaw);
            z += a * c * System.Math.Sin(At.Yaw);
            level += b;
        }
        return (Free: false, H: At.H + (level - At.Level) * l, Level: level, Slot: BuildGrid.SlotOf(Def, x, z, At.Yaw, level), X: x, Yaw: At.Yaw, Z: z);
    }

    /// <summary>Pasa a [place] (el que dio [next]).</summary>
    public void Advance((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place)
    {
        const double c = 0.7;
        if (_kind == Sheet.Floor)
        {
            _a += D.Round(((place.X - At.X) / c));
            _b += D.Round(((place.Z - At.Z) / c));
        }
        else
        {
            double d = (place.X - At.X) * System.Math.Cos(At.Yaw) + (place.Z - At.Z) * System.Math.Sin(At.Yaw);
            _a += D.Round((d / c));
            _b += place.Level - At.Level;
        }
        At = place;
    }

    /// <summary>
    /// Si la pieza quedaría enterrada con el suelo a [ground]: ahí se corta
    /// el arrastre. Bajando un poste, si su pie ya queda bajo el suelo: el
    /// tramo de arriba se ajustó y ya lo toca.
    /// </summary>
    public bool Buried((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, double ground)
    {
        return ((_kind == Sheet.Column) && p.Level < At.Level && ground >= p.H) || ground > p.H + (((_kind == Sheet.Column) || (_kind == Sheet.Wall)) ? BuildGrid.Level - 0.05 : 0.35);
    }
}

public sealed partial class Sheet : DartEnum
{
    public static readonly Sheet Column = new("column", 0);
    public static readonly Sheet Wall = new("wall", 1);
    public static readonly Sheet Rail = new("rail", 2);
    public static readonly Sheet Floor = new("floor", 3);

    public static readonly DartList<Sheet> Values = DartList<Sheet>.Unmodifiable(new Sheet[] { Column, Wall, Rail, Floor });

    private Sheet(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
