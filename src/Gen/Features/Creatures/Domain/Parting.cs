#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>Cómo se va una criatura cuando la despides.</summary>
public enum PartingWay { Walk, Swim, Fly }

/// <summary>
/// Una despedida (`criaturas.md` §7.1.1): se aleja de ti con su cuerpo y se
/// funde con la distancia. No depende de nada del azar: en la sala cada uno la
/// hace en su PC y sale igual.
/// </summary>
public sealed class Parting
{
    /// <summary>Si algo la encierra, igual se termina de ir en este tiempo (s).</summary>
    public const double FadeAfter = 7.0, FadeSeconds = 2.0;
    /// <summary>Lo que tarda en subir al irse volando (u de alto).</summary>
    public const double FlyHeight = 9.0;
    /// <summary>Giros que prueba para no meterse donde no puede (rad).</summary>
    static readonly double[] Turns = { 0.0, 0.5, -0.5, 1.0, -1.0, 1.6, -1.6, 2.3, -2.3 };
    /// <summary>Cuánto mira adelante (u).</summary>
    static readonly double[] Ahead = { 1.5, 4.0 };

    public readonly PartingWay Way;
    /// <summary>Hacia dónde va (unitaria, tangente). Null: no tiene por dónde.</summary>
    public Vector3 Heading { get; private set; }
    /// <summary>Cuánto se ve (1 → 0). Nunca vuelve a subir.</summary>
    public double Shown { get; private set; } = 1.0;
    readonly Vector3 _from, _start;
    readonly double _near, _far;
    double _time;

    /// <summary>[from]: dónde estás tú; [at]: dónde está ella; [size]: su tamaño.</summary>
    public Parting(PartingWay way, Vector3 from, Vector3 at, double size)
    {
        Way = way;
        _from = from.Clone();
        _start = at.Clone();
        _near = 5.0 + 2.0 * size;
        _far = _near + 9.0;
    }

    /// <summary>Las de alas se van volando; las que nadan o están en el agua, nadando.</summary>
    public static PartingWay WayOf(SpeciesDef s, bool afloat)
    {
        if (CreatureFlight.CanFly(s)) return PartingWay.Fly;
        return s.Aquatic || afloat ? PartingWay.Swim : PartingWay.Walk;
    }

    /// <summary>Qué tan rápido se va (u/s), de su paso y su carrera.</summary>
    public static double Speed(PartingWay way, double size, double walk, double run)
        => way == PartingWay.Fly ? CreatureFlight.Speed(size) * 0.7 : D.Clamp(System.Math.Max(walk * 1.6, 2.6), 0.0, System.Math.Max(run, 2.6));

    /// <summary>
    /// Pasaron [dt] s y está en [at]. [open]: si puede pisar (o nadar) ahí;
    /// volando no se pregunta.
    /// </summary>
    public void Step(double dt, Vector3 at, System.Func<Vector3, bool> open)
    {
        _time += dt;
        double gone = at.DistanceTo(_start);
        double k = System.Math.Min(1.0 - (gone - _near) / (_far - _near), 1.0 - (_time - FadeAfter) / FadeSeconds);
        Shown = System.Math.Min(Shown, D.Clamp(k, 0.0, 1.0));
        var up = at.Normalized();
        var away = Flat(at - _from, up) ?? Flat(up.Cross(Vector3.Create(0.0, 1.0, 0.0)), up) ?? Flat(up.Cross(Vector3.Create(1.0, 0.0, 0.0)), up);
        // Sigue por donde iba mientras pueda: no zigzaguea.
        var going = Heading is null ? null : Flat(Heading, up);
        if (going is not null && (Way == PartingWay.Fly || Open(at, going, open))) { Heading = going; return; }
        Heading = null;
        foreach (double a in Turns)
        {
            var h = Quaternion.AxisAngle(up, a).Rotated(away);
            if (Way != PartingWay.Fly && !Open(at, h, open)) continue;
            Heading = h;
            return;
        }
    }

    static bool Open(Vector3 at, Vector3 heading, System.Func<Vector3, bool> open)
    {
        foreach (double d in Ahead) if (!open(at + heading * d)) return false;
        return true;
    }

    internal static Vector3 Flat(Vector3 v, Vector3 up)
    {
        var f = v - up * v.Dot(up);
        return f.Length2 < 1e-8 ? null : f.Normalized();
    }
}

/// <summary>
/// De dónde viene la que llamas (`criaturas.md` §7.1.1): fuera de lo que ves,
/// con el camino libre hasta su lugar.
/// </summary>
public static class SummonPath
{
    /// <summary>A qué distancia de ti entra (u), y en una pelea.</summary>
    public static readonly double[] Far = { 14.0, 10.0, 7.0 }, Close = { 7.0, 5.0 };
    /// <summary>De costado hacia atrás de la vista, o atrás del todo (rad).</summary>
    static readonly double[] Sides = { 2.0, -2.0, 2.4, -2.4, 2.8, -2.8, System.Math.PI };
    /// <summary>Cuánto dura como mucho su camino antes de seguirte (s).</summary>
    public const double MaxTime = 8.0;

    /// <summary>
    /// Un punto a la distancia de [ring] de [me], detrás de la vista [look], desde el
    /// que se llega a [to] por donde [open] deja. Null: no hay ninguno.
    /// </summary>
    public static Vector3 From(Vector3 to, Vector3 me, Vector3 look, double[] ring, System.Func<Vector3, bool> open)
    {
        var up = me.Normalized();
        var f = Parting.Flat(look, up);
        if (f is null) return null;
        foreach (double d in ring)
        {
            foreach (double a in Sides)
            {
                var p = me + Quaternion.AxisAngle(up, a).Rotated(f) * d;
                if (Clear(p, to, open)) return p;
            }
        }
        return null;
    }

    static bool Clear(Vector3 a, Vector3 b, System.Func<Vector3, bool> open)
    {
        long n = System.Math.Max(1L, D.Ceil(a.DistanceTo(b) / 1.5));
        for (long i = 0; i < n; i++) if (!open(a + (b - a) * ((double)i / n))) return false;
        return true;
    }
}
