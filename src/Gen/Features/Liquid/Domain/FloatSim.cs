// Traducido de features/liquid/domain/float_sim.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>
/// Lo que un objeto que flota pregunta del agua (`water.md` §12.11). La
/// implementa el controlador del agua con las celdas y el agua natural;
/// las pruebas usan una de juguete.
/// </summary>
public interface FloatWater
{

    /// <summary>
    /// El radio de la superficie del agua en la dirección [unitDirection]
    /// (celdas o natural), o null si ahí no hay agua.
    /// </summary>
    double? Surface(Vector3 unitDirection);

    /// <summary>El radio del fondo (donde se apoya lo que se hunde).</summary>
    double Floor(Vector3 unitDirection);

    /// <summary>La velocidad del agua en [position] (u/s, tangente al planeta).</summary>
    Vector3 Current(Vector3 position);
}

/// <summary>
/// Un objeto en el agua: flota en la superficie y lo arrastra la
/// corriente, o se hunde despacio hasta el fondo (`water.md` §12.11).
/// </summary>
public partial class FloatBody
{
    /// <summary>La clave del objeto (el id del suelto): fija la fase del mecerse.</summary>
    public readonly long Id;
    /// <summary>Si flota (madera, hojas, comida) o se hunde (piedra, metal).</summary>
    public readonly bool Floats;
    public Vector3 Position;
    public Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    /// <summary>Ya llegó al fondo (se hunde y queda quieto ahí).</summary>
    public bool Resting = false;

    public FloatBody(long id, Vector3 position, bool floats)
    {
        this.Id = id;
        this.Floats = floats;
        this.Position = position.Clone();
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "i", Id },
            { "f", Floats },
            { "p", DartList<double>.Of(new double[] { Position.X, Position.Y, Position.Z }) },
            { "v", DartList<double>.Of(new double[] { Velocity.X, Velocity.Y, Velocity.Z }) },
            { "r", Resting },
        };
    }

    public static FloatBody FromJson(DartMap<string, object> j)
    {
        var i = j["i"];
        var p = j["p"];
        var v = j["v"];
        if ((!(D.IsNum(i))) || (!(D.IsList(p))) || D.AsList<object>(p).Length < 3)
        {
            return null;
        }
        double at(DartList<object> l, long k)
        {
            return (D.Num(l[k]));
        }
        var b = new FloatBody(D.ToInt(D.Num(i)), Vector3.Create(at(D.AsList<object>(p), 0L), at(D.AsList<object>(p), 1L), at(D.AsList<object>(p), 2L)), floats: !D.Eq(j["f"], false));
        if ((D.IsList(v)) && D.AsList<object>(v).Length >= 3)
        {
            b.Velocity = Vector3.Create(at(D.AsList<object>(v), 0L), at(D.AsList<object>(v), 1L), at(D.AsList<object>(v), 2L));
        }
        b.Resting = D.Eq(j["r"], true);
        return b;
    }
}

/// <summary>
/// Las reglas de flotar (`water.md` §12.11). Dart puro, a paso fijo
/// ([hz], el mismo de `LiquidSim`): con el mismo agua da lo mismo en
/// todas las PCs.
/// </summary>
public static partial class FloatRules
{
    /// <summary>Pasos por segundo.</summary>
    public const long Hz = 10;
    /// <summary>Cuánto se acerca la velocidad a la del agua por paso (0..1).</summary>
    public const double Follow = 0.3;
    /// <summary>En agua quieta se frena (por paso).</summary>
    public const double Drag = 0.75;
    /// <summary>Tope de velocidad (u/s).</summary>
    public const double MaxSpeed = 1.6;
    /// <summary>Lo que se hunde baja a esto (u/s).</summary>
    public const double SinkSpeed = 0.35;
    /// <summary>Mecerse (solo se dibuja): alto (u), vueltas por segundo.</summary>
    public const double BobHeight = 0.012;
    /// <summary>Mecerse (solo se dibuja): alto (u), vueltas por segundo.</summary>
    public const double BobHz = 0.55;
    /// <summary>Lo que cuelga bajo la superficie lo que flota (u).</summary>
    public const double Draft = 0.01;
    /// <summary>Lo que se hunde: piedra, metal, conchas y cristal.</summary>
    public static readonly DartSet<string> Sinkers = DartSet<string>.Of(new string[] { "piedra", "pedernal", "cristal", "concha", "hacha_piedra", "espada", "espada_escudo", "mandoble", "maza", "catalejo" });

    /// <summary>Si el objeto [item] flota.</summary>
    public static bool Floats(string item)
    {
        return (!Sinkers.Contains(item)) && (!DartString.Contains(item, "piedra"));
    }

    /// <summary>
    /// Un paso de 1/[hz] s. false: salió del agua (quedó en la orilla o el
    /// agua se secó) y vuelve a ser un objeto suelto que cae.
    /// </summary>
    public static bool Step(FloatBody b, FloatWater water)
    {
        const double dt = 0.1;
        var dir = b.Position.Normalized();
        double? top = water.Surface(dir);
        if (top is null)
        {
            return false;
        }
        if (!b.Floats)
        {
            // Se hunde: baja despacio, sin corriente, hasta el fondo.
            double bottom = water.Floor(dir);
            double r = b.Position.Length;
            if (r <= bottom + 1e-4)
            {
                b.Resting = true;
                b.Velocity.SetZero();
                return true;
            }
            b.Velocity.SetZero();
            b.Position.SetFrom(dir * System.Math.Max(bottom, r - SinkSpeed * dt));
            return true;
        }
        var want = water.Current(b.Position);
        if (want.Length2 < 1e-6)
        {
            b.Velocity.Scale(Drag);
        }
        else
        {
            b.Velocity = b.Velocity + ((want - b.Velocity) * Follow);
        }
        // Siempre tangente al planeta y con tope.
        b.Velocity.AddScaled(dir, -b.Velocity.Dot(dir));
        double s = b.Velocity.Length;
        if (s > MaxSpeed)
        {
            b.Velocity.Scale(MaxSpeed / s);
        }
        if (s < 1e-4)
        {
            b.Velocity.SetZero();
        }
        var next = b.Position + (b.Velocity * dt);
        var nd = next.Normalized();
        double? nextTop = water.Surface(nd);
        if (nextTop is null)
        {
            // La orilla lo frena: se queda donde está (y se mece).
            b.Velocity.SetZero();
            b.Position.SetFrom(dir * (top.Value - Draft));
            return true;
        }
        b.Position.SetFrom(nd * (nextTop.Value - Draft));
        return true;
    }

    /// <summary>
    /// Cuánto sube y baja al mecerse a la hora [time] (solo se dibuja; no
    /// cambia la posición que se guarda ni se comparte).
    /// </summary>
    public static double Bob(long id, double time)
    {
        double phase = (double)((id * 2654435761L) & 0xffff) / 0xffff;
        return BobHeight * System.Math.Sin(2L * System.Math.PI * (BobHz * time + phase));
    }
}
