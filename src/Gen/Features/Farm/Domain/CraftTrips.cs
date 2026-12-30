// Traducido de features/farm/domain/craft_trips.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Una estación de la base con trabajo (`granja.md` §9.7), como la da la
/// cola de Recursos (`estaciones.md` §4.1, `StationState.openJobs`).
/// </summary>
public partial class StationJob
{
    /// <summary>La pieza de la estación (id de construcción).</summary>
    public readonly long Station;
    public readonly CraftStation Kind;
    /// <summary>El producto del pedido actual («Lingote de hierro»).</summary>
    public readonly string Label;
    /// <summary>Quién la atiende ya (`c:&lt;semilla&gt;`, `h:&lt;id&gt;`, o un jugador).</summary>
    public readonly DartSet<string> Attending;
    /// <summary>Al pedido actual le faltan materiales: no vale la pena ir.</summary>
    public readonly bool Missing;
    /// <summary>Pedido permanente: cuánto mantener y cuánto hay en los cofres.</summary>
    public readonly long? Keep;
    /// <summary>Pedido permanente: cuánto mantener y cuánto hay en los cofres.</summary>
    public readonly long? Have;

    public StationJob(long station, CraftStation kind, string label, DartSet<string> attending = null, bool missing = false, long? keep = default, long? have = default)
    {
        attending ??= new DartSet<string>();
        this.Station = station;
        this.Kind = kind;
        this.Label = label;
        this.Attending = attending;
        this.Missing = missing;
        this.Keep = keep;
        this.Have = have;
    }
}

/// <summary>
/// En qué tramo va un viaje (§9.7): al cofre por los materiales, a la
/// estación a trabajar y al cofre a dejar el producto.
/// </summary>
public sealed partial class CraftLeg : DartEnum
{
    public static readonly CraftLeg Fetch = new("fetch", 0);
    public static readonly CraftLeg Work = new("work", 1);
    public static readonly CraftLeg Deliver = new("deliver", 2);

    public static readonly DartList<CraftLeg> Values = DartList<CraftLeg>.Unmodifiable(new CraftLeg[] { Fetch, Work, Deliver });

    private CraftLeg(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El viaje de una ayudante a una estación. Solo es lo que se ve: los
/// materiales y el producto los mueve la estación (`estaciones.md` §4).
/// </summary>
public partial class CraftTrip
{
    /// <summary>Quién lo hace (`c:&lt;semilla&gt;` criatura, `h:&lt;id&gt;` gente).</summary>
    public readonly string Helper;
    public readonly long Base;
    public readonly long Station;
    public readonly CraftStation Kind;
    /// <summary>Lo que se está haciendo (para el cartelito).</summary>
    public string Label;
    /// <summary>
    /// El cofre al que va: por los materiales y, al final, donde quedó el
    /// producto. null: va directo a la estación.
    /// </summary>
    public long? Chest;
    public CraftLeg Leg = CraftLeg.Fetch;
    /// <summary>Segundos atendiendo la estación en este viaje.</summary>
    public double Worked = 0.0;

    public CraftTrip(string helper, long @base, long station, CraftStation kind, string label, long? chest = default)
    {
        this.Helper = helper;
        this.Base = @base;
        this.Station = station;
        this.Kind = kind;
        this.Label = label;
        this.Chest = chest;
    }

    /// <summary>
    /// Lleva un bulto: de camino a la estación y con el producto. En la
    /// leñera no hay materiales: solo con la madera, de camino al cofre.
    /// </summary>
    public bool Carrying
    {
        get => (Kind == CraftStation.Woodpile) ? Leg == CraftLeg.Deliver : (Leg != CraftLeg.Fetch) || (Chest is null);
    }

    /// <summary>Atiende la estación (manda `est_atender on`).</summary>
    public bool Attending
    {
        get => Leg == CraftLeg.Work;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["a"] = Helper;
            l1_["b"] = Base;
            l1_["e"] = Station;
            l1_["k"] = Kind.EnumName;
            l1_["n"] = Label;
            if (Chest is not null)
            {
                l1_["c"] = Chest;
            }
            l1_["l"] = Leg.EnumName;
            l1_["t"] = Worked;
        });
    }

    public static CraftTrip FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var kind = CraftStation.Values.AsNameMap()[D.As<string>(D.AsMap<object, object>(m)["k"])];
        long? station = ((D.NumOrNull(D.AsMap<object, object>(m)["e"])) is { } t2_ ? D.ToInt(t2_) : default(long?));
        if ((kind is null) || (station is null))
        {
            return null;
        }
        var o3_ = new CraftTrip(helper: $"{D.S(D.AsMap<object, object>(m)["a"] ?? "")}", @base: ((D.NumOrNull(D.AsMap<object, object>(m)["b"])) is { } t4_ ? D.ToInt(t4_) : default(long?)) ?? 0, station: station.Value, kind: kind, label: ((string)D.AsMap<object, object>(m)["n"]) ?? "", chest: ((D.NumOrNull(D.AsMap<object, object>(m)["c"])) is { } t5_ ? D.ToInt(t5_) : default(long?)));
        o3_.Leg = CraftLeg.Values.AsNameMap()[D.As<string>(D.AsMap<object, object>(m)["l"])] ?? CraftLeg.Fetch;
        o3_.Worked = ((D.NumOrNull(D.AsMap<object, object>(m)["t"])) is { } t6_ ? t6_ : default(double?)) ?? 0.0;
        return o3_;
    }
}

/// <summary>Las reglas de los viajes de fabricar (Dart puro).</summary>
public static partial class CraftTrips
{
    /// <summary>
    /// Ayudantes por estación (cada una vale ×0,75; la estación suma hasta
    /// ×2, `estaciones.md` §4).
    /// </summary>
    public const long PerStation = 2;
    /// <summary>Agacharse en el cofre al sacar o dejar (s).</summary>
    public const double PickTime = 1.0;
    /// <summary>Cada cuánto vuelve a mirar la cola una ayudante sin trabajo (s).</summary>
    public const double Rethink = 2.0;
    /// <summary>
    /// Lo que trabaja seguido antes de estirarse y volver (s): así el
    /// paseo se renueva y se ve que va y viene.
    /// </summary>
    public const double Shift = 40.0;
    /// <summary>Cartelito sobre la cabeza a ≤ esto de la cámara (u), y cuántos.</summary>
    public const double LabelReach = 10.0;
    /// <summary>Cartelito sobre la cabeza a ≤ esto de la cámara (u), y cuántos.</summary>
    public const long MaxLabels = 6;

    /// <summary>
    /// Qué estación toma [helper] entre [jobs], si sabe usar [knows]: las
    /// que no esperan materiales, con lugar (menos de [perStation] ayudantes
    /// además de ella), primero la que nadie atiende; a igualdad, la que
    /// toca por su [seed] (así no van todas a la misma).
    /// </summary>
    public static StationJob Pick(IEnumerable<StationJob> jobs, DartSet<CraftStation> knows, string helper, long seed)
    {
        StationJob best = default;
        long bestKey = D.Shl(1L, 30);
        long i = 0;
        var list = jobs.ToList();
        foreach (var j in list)
        {
            long k = i++;
            if ((!knows.Contains(j.Kind)) || j.Missing)
            {
                continue;
            }
            if (j.Attending.Contains(helper))
            {
                return j;
            }
            long others = j.Attending.Where(_isHelper).Length;
            if (others >= PerStation)
            {
                continue;
            }
            long key = j.Attending.Length * 1000 + (D.Mod((k - seed), list.Length));
            if (key < bestKey)
            {
                bestKey = key;
                best = j;
            }
        }
        return best;
    }

    public static bool _isHelper(string who)
    {
        return DartString.StartsWith(who, "c:") || DartString.StartsWith(who, "h:");
    }

    /// <summary>
    /// Llegó a la meta del tramo: al cofre → a la estación. En la estación
    /// suma [dt]; devuelve true si termina el turno ([shift]) y se va.
    /// Al cofre de salida: el viaje termina (true).
    /// </summary>
    public static bool Arrive(CraftTrip t, double dt = 0.0)
    {
        switch (t.Leg)
        {
            case var c7_ when c7_ == CraftLeg.Fetch:
                t.Leg = CraftLeg.Work;
                return false;
            case var c8_ when c8_ == CraftLeg.Work:
                t.Worked += dt;
                return t.Worked >= Shift;
            case var c9_ when c9_ == CraftLeg.Deliver:
                return true;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// La estación terminó una unidad y la dejó en [chest]: la ayudante que
    /// la atendía lleva el bulto ahí (si no hay cofre, sigue trabajando).
    /// </summary>
    public static void Done(CraftTrip t, long? chest)
    {
        if ((t.Leg != CraftLeg.Work) || (chest is null))
        {
            return;
        }
        var o10_ = t;
        o10_.Chest = chest.Value;
        o10_.Leg = CraftLeg.Deliver;
    }

    /// <summary>
    /// El pedido para atender o soltar la estación (`estaciones.md` §4.1).
    /// [fire]: una criatura de fuego, cuya llama calienta el horno
    /// (`progresion_y_automatizacion.md` §4.1).
    /// </summary>
    public static DartMap<string, object> Attend(long station, string helper, bool on, bool fire = false)
    {
        return D.Build(new DartMap<string, object>(), l11_ =>
        {
            l11_["k"] = "est_atender";
            l11_["i"] = station;
            l11_["w"] = helper;
            l11_["on"] = on;
            if (fire && on)
            {
                l11_["fuego"] = true;
            }
        });
    }

    /// <summary>
    /// El cartelito: «Lila · Lingote de hierro» y, si es permanente,
    /// «· 12/20».
    /// </summary>
    public static string Label(string name, string what, long? keep = default, long? have = default)
    {
        return ((keep is null) || (have is null)) ? $"{name} · {what}" : $"{name} · {what} · {D.Clamp(have.Value, 0L, keep.Value)}/{keep.Value}";
    }
}
