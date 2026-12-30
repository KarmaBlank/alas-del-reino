// Traducido de features/colossi/domain/titan_bond.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Qué hace un titán domado (`colosales.md` §11.4). El nombre va al
/// guardado y a la red: no renombrar.
/// </summary>
public sealed partial class TitanOrder : DartEnum
{
    /// <summary>Quieto (al terminar el paso).</summary>
    public static readonly TitanOrder Parado = new("parado", 0);
    /// <summary>Camina a [TitanBond.target] y ahí se para.</summary>
    public static readonly TitanOrder Ir = new("ir", 1);
    /// <summary>Sus rutas de siempre por su continente (§7.1).</summary>
    public static readonly TitanOrder Pasear = new("pasear", 2);

    public static readonly DartList<TitanOrder> Values = DartList<TitanOrder>.Unmodifiable(new TitanOrder[] { Parado, Ir, Pasear });

    private TitanOrder(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    public static TitanOrder ByName(object name)
    {
        foreach (var o in Values)
        {
            if (D.Eq(o.EnumName, name))
            {
                return o;
            }
        }
        return TitanOrder.Parado;
    }
}

/// <summary>
/// Lo que se sabe de un titán (`colosales.md` §11.5): si el viajero ya lo
/// vio, si es de la sala, su orden y, domado, dónde quedó. Dart puro,
/// serializable.
/// </summary>
public partial class TitanBond
{
    public bool Seen = false;
    public bool Tamed = false;
    /// <summary>
    /// Se oyó de él en una aldea (§11.8.1): sale en la brújula aunque no
    /// se haya visto.
    /// </summary>
    public bool Rumored = false;
    public TitanOrder Order = TitanOrder.Parado;
    /// <summary>Parar sin olvidar la orden (Seguir la retoma).</summary>
    public bool Paused = false;
    /// <summary>Adónde va con [TitanOrder.ir] (dirección unitaria).</summary>
    public Vector3 Target;
    /// <summary>Dónde quedó (dirección unitaria) y su rumbo, para volver a ponerlo.</summary>
    public Vector3 At;
    /// <summary>Dónde quedó (dirección unitaria) y su rumbo, para volver a ponerlo.</summary>
    public Vector3 Heading;

    /// <summary>Si debe estar quieto ahora.</summary>
    public bool Holds
    {
        get => Tamed && (Paused || (Order == TitanOrder.Parado));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["visto"] = Seen;
            l1_["domado"] = Tamed;
            if (Rumored)
            {
                l1_["rumor"] = true;
            }
            l1_["orden"] = Order.EnumName;
            if (Paused)
            {
                l1_["pausa"] = true;
            }
            if (Target is not null)
            {
                l1_["destino"] = _j(Target);
            }
            if (At is not null)
            {
                l1_["donde"] = _j(At);
            }
            if (Heading is not null)
            {
                l1_["rumbo"] = _j(Heading);
            }
        });
    }

    public static TitanBond FromJson(object m)
    {
        var b = new TitanBond();
        if (!(D.IsMap(m)))
        {
            return b;
        }
        b.Seen = D.Eq(D.AsMap<object, object>(m)["visto"], true);
        b.Tamed = D.Eq(D.AsMap<object, object>(m)["domado"], true);
        b.Rumored = D.Eq(D.AsMap<object, object>(m)["rumor"], true);
        b.Order = TitanOrder.ByName(D.AsMap<object, object>(m)["orden"]);
        b.Paused = D.Eq(D.AsMap<object, object>(m)["pausa"], true);
        b.Target = _v(D.AsMap<object, object>(m)["destino"]);
        b.At = _v(D.AsMap<object, object>(m)["donde"]);
        b.Heading = _v(D.AsMap<object, object>(m)["rumbo"]);
        return b;
    }

    public static DartList<double> _j(Vector3 v)
    {
        return DartList<double>.Of(new double[] { v.X, v.Y, v.Z });
    }

    public static Vector3 _v(object o)
    {
        if ((!(D.IsList(o))) || (D.AsList<object>(o).Length != 3))
        {
            return null;
        }
        var x = D.AsList<object>(o)[0];
        var y = D.AsList<object>(o)[1];
        var z = D.AsList<object>(o)[2];
        if ((!(D.IsNum(x))) || (!(D.IsNum(y))) || (!(D.IsNum(z))))
        {
            return null;
        }
        var v = Vector3.Create(D.Num(x), D.Num(y), D.Num(z));
        return (v.Length2 > 1e-12) ? (Vector3)(v) : (Vector3)(null);
    }
}

/// <summary>Los titanes de un mundo (`titanes.json`).</summary>
public partial class TitanBook
{
    /// <summary>Por id de titán (§12.1: `especie@n`; la tortuga de inicio, `tortuga`).</summary>
    public readonly DartMap<string, TitanBond> Bonds = new DartMap<string, TitanBond>();

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["version"] = 2L;
            foreach (var e in Bonds.Entries)
            {
                l2_[((string)(object)e.Key)] = ((TitanBond)(object)e.Value).ToJson();
            }
        });
    }

    public static TitanBook FromJson(object m)
    {
        var book = new TitanBook();
        if (!(D.IsMap(m)))
        {
            return book;
        }
        foreach (var e in D.AsMap<object, object>(m).Entries)
        {
            var k = e.Key;
            if ((k is string) && (D.IsMap(e.Value)))
            {
                book.Bonds[((string)k)] = TitanBond.FromJson(e.Value);
            }
        }
        return book;
    }

    public TitanBond this[string id]
    {
        get
        {
            return Bonds.PutIfAbsent(id, (() => new TitanBond()));
        }
    }
}

/// <summary>Los ids de los titanes (§12.1): `especie@n` (o el nombre solo).</summary>
public static partial class TitanIds
{

    /// <summary>La especie de [id], o null.</summary>
    public static ColossusKind KindOf(object id)
    {
        if (!(id is string))
        {
            return null;
        }
        long at = DartString.IndexOf(((string)id), "@");
        return ColossusKind.ByName((at < 0) ? ((string)id) : DartString.Substring(((string)id), 0L, at));
    }
}

/// <summary>Cómo terminó un paso de la calma.</summary>
public sealed partial class RiteStep : DartEnum
{
    public static readonly RiteStep Calming = new("calming", 0);
    public static readonly RiteStep Broken = new("broken", 1);
    public static readonly RiteStep Done = new("done", 2);

    public static readonly DartList<RiteStep> Values = DartList<RiteStep>.Unmodifiable(new RiteStep[] { Calming, Broken, Done });

    private RiteStep(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La calma del rito del lomo (§11.2): 8 s a ≤ 4 u de la piedra, sobre el
/// lomo. Dart puro.
/// </summary>
public partial class TitanRite
{
    /// <summary>
    /// Cuánto dura, desde qué distancia de la piedra empieza (la E) y hasta
    /// cuál sigue.
    /// </summary>
    public const double Duration = 8.0;
    /// <summary>
    /// Cuánto dura, desde qué distancia de la piedra empieza (la E) y hasta
    /// cuál sigue.
    /// </summary>
    public const double StartReach = 2.0;
    /// <summary>
    /// Cuánto dura, desde qué distancia de la piedra empieza (la E) y hasta
    /// cuál sigue.
    /// </summary>
    public const double KeepReach = 4.0;
    public readonly ColossusKind Kind;
    public double Progress = 0.0;

    public TitanRite(ColossusKind kind)
    {
        this.Kind = kind;
    }

    /// <summary>Un paso: [distance] a la piedra y si va sobre el lomo.</summary>
    public RiteStep Step(double dt, double distance, bool onDeck)
    {
        if ((!onDeck) || distance > KeepReach)
        {
            return RiteStep.Broken;
        }
        Progress = System.Math.Min(Duration, Progress + dt);
        return (Progress >= Duration) ? RiteStep.Done : RiteStep.Calming;
    }

    public double Fraction
    {
        get => Progress / Duration;
    }
}

/// <summary>Geometría de las órdenes (§11.4). Dart puro.</summary>
public static partial class TitanCourse
{
    /// <summary>
    /// Hasta dónde va «Ir hacia donde miras» (u), y cuánto se aleja del
    /// punto pedido para encontrar dónde pararse.
    /// </summary>
    public const double AimDistance = 2500.0;
    /// <summary>
    /// Hasta dónde va «Ir hacia donde miras» (u), y cuánto se aleja del
    /// punto pedido para encontrar dónde pararse.
    /// </summary>
    public const double AimSlack = 600.0;

    /// <summary>
    /// El punto (dirección unitaria) a [distance] u de [from] (dirección)
    /// hacia [aim] (un vector del mundo; se usa su parte horizontal), en
    /// un planeta de radio [radius]. Null si [aim] es vertical.
    /// </summary>
    public static Vector3 AimTarget(Vector3 from, Vector3 aim, double radius, double distance = 2500.0)
    {
        var up = from.Normalized();
        var t = aim - (up * aim.Dot(up));
        if (t.Length2 < 1e-8)
        {
            return null;
        }
        t.Normalize();
        double a = distance / radius;
        var o3_ = ((up * System.Math.Cos(a)) + (t * System.Math.Sin(a)));
        o3_.Normalize();
        return o3_;
    }

    /// <summary>Distancia por la superficie (u) entre dos direcciones.</summary>
    public static double Arc(Vector3 a, Vector3 b, double radius)
    {
        return System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b.Normalized()), -1.0, 1.0)) * radius;
    }
}

/// <summary>
/// Dónde se construye en la obra del lomo (`colosales.md` §11.3). Dart
/// puro.
/// </summary>
public static partial class TitanDeck
{
    /// <summary>Lejos del centro del pueblo (tortuga) y de la piedra (u).</summary>
    public const double TownClear = 10.0;
    /// <summary>Lejos del centro del pueblo (tortuga) y de la piedra (u).</summary>
    public const double StoneClear = 3.0;

    /// <summary>
    /// Las órdenes del panel (§11.4) con textos del reino (§12.3): tierra
    /// camina, mar nada, cielo vuela. [holds]: parado (la 2.ª es «Seguir»).
    /// </summary>
    public static DartList<(string Detail, string Label)> Orders(TitanRealm realm, bool holds)
    {
        return DartList<(string Detail, string Label)>.Of(new (string Detail, string Label)[]
        {
            (((string Detail, string Label))(realm switch
            {
                var c4_ when c4_ == TitanRealm.Tierra => (Detail: "Unos 2,5 km, por donde pueda pisar", Label: "Ir hacia donde miras"),
                var c5_ when c5_ == TitanRealm.Mar => (Detail: "Unos 2,5 km, por mar hondo", Label: "Nadar hacia donde miras"),
                var c6_ when c6_ == TitanRealm.Cielo => (Detail: "Unos 2,5 km, en línea, sobre las nubes", Label: "Volar hacia donde miras"),
            })),
            holds ? (Detail: "Retoma lo que hacía", Label: "Seguir") : (((string Detail, string Label))(realm switch
            {
                var c7_ when c7_ == TitanRealm.Tierra => (Detail: "Frena y se para al terminar el paso", Label: "Parar"),
                _ => (Detail: "Frena despacio y queda quieto", Label: "Parar"),
            })),
            (((string Detail, string Label))(realm switch
            {
                var c9_ when c9_ == TitanRealm.Tierra => (Detail: "Por los valles de su continente", Label: "Pasear a su aire"),
                var c10_ when c10_ == TitanRealm.Mar => (Detail: "Por los mares hondos", Label: "Nadar a su aire"),
                var c11_ when c11_ == TitanRealm.Cielo => (Detail: "Sobre las nubes, por todo el cielo", Label: "Planear a su aire"),
            })),
        });
    }

    /// <summary>El nombre de la obra del lomo de [kind].</summary>
    public static string BaseName(ColossusKind kind)
    {
        return $"Lomo de {kind.Label}";
    }

    /// <summary>
    /// Por qué no va una pieza en (x, z) del marco de la obra del lomo de
    /// [carrier] (el id del titán), o null. El marco de la obra es el del cuerpo
    /// corrido a [ColossusKind.baseCenter] (x a la derecha, z adelante).
    /// </summary>
    public static string Guard(string carrier, double x, double z)
    {
        var kind = TitanIds.KindOf(carrier);
        if (kind is null)
        {
            return null;
        }
        var c = kind.BaseCenter;
        double bx = x + c.X;
        double bz = z + c.Z;
        if (!kind.OnPlaza(bx, bz))
        {
            return "Fuera del claro del lomo";
        }
        if (kind.HasTown && System.Math.Sqrt(bx * bx + bz * bz) < TownClear)
        {
            return "Muy cerca del pueblo del lomo";
        }
        var s = kind.Stone;
        double dx = bx - s.X;
        double dz = bz - s.Z;
        if (dx * dx + dz * dz < StoneClear * StoneClear)
        {
            return "Muy cerca de la piedra del lomo";
        }
        return null;
    }
}
