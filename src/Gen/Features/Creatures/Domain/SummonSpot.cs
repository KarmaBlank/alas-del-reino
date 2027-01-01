// Traducido de features/creatures/domain/summon_spot.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Lo que la invocación pregunta al mundo.</summary>
public interface SummonProbe
{

    /// <summary>
    /// Radio del piso en [dir] (unitaria): el terreno, o lo que haya encima
    /// y se pise (el lomo de un titán, el piso de una obra).
    /// </summary>
    double Floor(Vector3 dir);

    /// <summary>
    /// Radio de la superficie del agua sobre ese piso (el mar, un lago o
    /// agua puesta por el jugador), o null si ahí no hay agua.
    /// </summary>
    double? Water(Vector3 dir);

    /// <summary>Si una esfera de radio [r] en [p] toca algo sólido.</summary>
    bool Blocked(Vector3 p, double r);
}

/// <summary>Dónde está el jugador al invocar.</summary>
public sealed partial class SummonMedium : DartEnum
{
    public static readonly SummonMedium Ground = new("ground", 0);
    public static readonly SummonMedium Water = new("water", 1);
    public static readonly SummonMedium Air = new("air", 2);

    public static readonly DartList<SummonMedium> Values = DartList<SummonMedium>.Unmodifiable(new SummonMedium[] { Ground, Water, Air });

    private SummonMedium(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Qué cabe: el cuerpo de una criatura como caja (u).</summary>
public partial class SummonNeed
{
    public readonly double Length;
    public readonly double Width;
    public readonly double Height;
    /// <summary>Puede salir en el agua, en el suelo, en el aire.</summary>
    public readonly bool Swims;
    /// <summary>Puede salir en el agua, en el suelo, en el aire.</summary>
    public readonly bool Walks;
    /// <summary>Puede salir en el agua, en el suelo, en el aire.</summary>
    public readonly bool Flies;

    public SummonNeed(double length, double width, double height, bool swims, bool walks, bool flies)
    {
        this.Length = length;
        this.Width = width;
        this.Height = height;
        this.Swims = swims;
        this.Walks = walks;
        this.Flies = flies;
    }

    /// <summary>
    /// De una del Códice: largo de la columna, ancho del lomo y alto de
    /// pie.
    /// </summary>
    public static SummonNeed Of(CreatureGenome g)
    {
        var s = g.Species;
        var radii = g.SpineRadii();
        double r = 0.0;
        foreach (double x in radii)
        {
            r = System.Math.Max(r, x);
        }
        bool swims = s.Aquatic || (s.Mount == MountKind.Water);
        bool flies = (s.Mount == MountKind.Air) || s.Wings;
        return new SummonNeed(length: System.Math.Max(g.SpineLength, 2L * r), width: 2L * r, height: ((s.LegCount > 0) ? (double)(g.LegLength) : (double)(0L)) + 2L * r, swims: swims || (s.Mount == MountKind.Amphibious), walks: !swims, flies: flies);
    }

    /// <summary>
    /// El ave (posada, alas plegadas): cola–pecho y ancho del cuerpo
    /// (`mount.md` §15.7). Se posa en tierra y flota posada sobre el agua.
    /// </summary>
    public static SummonNeed Bird(double size)
    {
        return new SummonNeed(length: 0.9 * size + 0.72 * size, width: 0.72 * size, height: 1.1 * size, swims: true, walks: true, flies: true);
    }

    /// <summary>Hondura mínima del agua para la que nada: media altura.</summary>
    public double Depth
    {
        get => 0.5 * Height;
    }
}

/// <summary>El lugar elegido.</summary>
public partial class SummonPlace
{
    /// <summary>Pies (en el suelo) o superficie del agua bajo su centro.</summary>
    public readonly Vector3 Point;
    /// <summary>Hacia dónde mira al salir (unitaria, tangente).</summary>
    public readonly Vector3 Forward;
    /// <summary>En qué sale: suelo o agua (en el aire sale volando junto a ti).</summary>
    public readonly SummonMedium Medium;

    public SummonPlace(Vector3 point, Vector3 forward, SummonMedium medium)
    {
        this.Point = point;
        this.Forward = forward;
        this.Medium = medium;
    }
}

/// <summary>Por qué no salió.</summary>
public sealed partial class SummonRefusal : DartEnum
{
    /// <summary>El medio no es el suyo («Aquí no puede salir»).</summary>
    public static readonly SummonRefusal Medium = new("medium", 0);
    /// <summary>Es su medio pero no cabe («No hay espacio para X aquí»).</summary>
    public static readonly SummonRefusal Space = new("space", 1);

    public static readonly DartList<SummonRefusal> Values = DartList<SummonRefusal>.Unmodifiable(new SummonRefusal[] { Medium, Space });

    private SummonRefusal(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>La regla (§7.1.1).</summary>
public static partial class SummonSpot
{
    /// <summary>Del jugador al borde de su cuerpo al salir: ~3 m.</summary>
    public const double Gap = 0.9;
    /// <summary>
    /// Y el centro, a tu nivel: a ≤ max(1,5 u, alto + 0,5 u) de ti.
    ///
    /// Desnivel aceptado entre el centro y la huella: el 35 % del largo
    /// (lomas suaves sí, un escalón o un acantilado no), al menos 0,3 u.
    /// </summary>
    public const double Slope = 0.35;
    /// <summary>
    /// Agua más baja que esto sobre el piso cuenta como suelo (un charco
    /// no tapa la huella de una terrestre).
    /// </summary>
    public const double Puddle = 0.3;
    /// <summary>Giros alrededor del jugador que prueba si delante no cabe (rad).</summary>
    public static readonly DartList<double> Turns = DartList<double>.Unmodifiable(new double[] { 0.0, 0.6, -0.6, 1.2, -1.2, 1.9, -1.9, System.Math.PI });

    /// <summary>Cuánto más arriba o más abajo que tú puede salir (u).</summary>
    public static double Level(SummonNeed need) => System.Math.Max(1.5, need.Height + 0.5);

    /// <summary>Si [need] puede salir con el jugador en [here] (sin mirar el lugar).</summary>
    public static bool AllowedIn(SummonNeed need, SummonMedium here)
    {
        return ((bool)(here switch
        {
            var c1_ when c1_ == SummonMedium.Air => need.Flies,
            var c2_ when c2_ == SummonMedium.Water => need.Swims,
            var c3_ when c3_ == SummonMedium.Ground => need.Walks || need.Flies,
        }));
    }

    /// <summary>
    /// Busca dónde sale [need] delante de [me] (mirando a [forward], con la
    /// vertical [up]). Devuelve el lugar, o por qué no.
    /// </summary>
    public static (SummonPlace, SummonRefusal) Find(SummonProbe probe, SummonNeed need, Vector3 me, Vector3 forward, SummonMedium here)
    {
        if (!AllowedIn(need, here))
        {
            return ((SummonPlace)(null), SummonRefusal.Medium);
        }
        var up = me.Normalized();
        var f = forward - (up * forward.Dot(up));
        if (f.Length2 < 1e-8)
        {
            f.SetFrom(up.Cross(Vector3.Create(0.0, 0.0, 1.0)));
            if (f.Length2 < 1e-8)
            {
                f.SetFrom(up.Cross(Vector3.Create(1.0, 0.0, 0.0)));
            }
        }
        f.Normalize();
        double reach = Gap + 0.5 * need.Length;
        bool sawMedium = false;
        foreach (double a in Turns)
        {
            var dir = (D.Also(Quaternion.AxisAngle(up, a), o4_ => { o4_.Normalize(); })).Rotated(f);
            foreach (double k in DartList<double>.Unmodifiable(new double[] { 1.0, 1.6 }))
            {
                var c = me + (dir * (reach * k));
                var (place, mediumOk) = _fits(probe, need, c, dir, me.Length);
                sawMedium = sawMedium || mediumOk;
                if (place is not null)
                {
                    return (place, (SummonRefusal)(null));
                }
            }
        }
        return ((SummonPlace)(null), sawMedium ? SummonRefusal.Space : SummonRefusal.Medium);
    }

    /// <summary>
    /// Si cabe con su centro sobre [c], largo a lo largo de [dir].
    /// Devuelve el lugar (o null) y si al menos el medio era el suyo.
    /// </summary>
    public static (SummonPlace, bool) _fits(SummonProbe probe, SummonNeed need, Vector3 c, Vector3 dir, double meR)
    {
        var d0 = c.Normalized();
        double floor0 = probe.Floor(d0);
        double? water0 = probe.Water(d0);
        double deep0 = (water0 is null) ? 0.0 : water0.Value - floor0;
        bool inWater = deep0 > Puddle;
        // El agua manda para las que nadan; el suelo para las que caminan.
        SummonMedium medium = default;
        if (inWater && need.Swims)
        {
            medium = SummonMedium.Water;
        }
        else if ((!inWater) && (need.Walks || need.Flies))
        {
            medium = SummonMedium.Ground;
        }
        else
        {
            return ((SummonPlace)(null), false);
        }
        // A tu nivel: no abajo de un acantilado ni del lomo de un titán.
        double base0 = (medium == SummonMedium.Water) ? water0.Value : floor0;
        if (System.Math.Abs((base0 - meR)) > Level(need))
        {
            return ((SummonPlace)(null), true);
        }
        var up = d0;
        var fw = (dir - (up * dir.Dot(up)));
        fw.Normalize();
        var side = up.Cross(fw);
        side.Normalize();
        double hl = 0.5 * need.Length;
        double hw = 0.5 * need.Width;
        double tol = System.Math.Max(0.3, Slope * need.Length);
        // La huella: 5 × 3 puntos, del morro a la cola y de lado a lado.
        for (long i = 0; i < 5; i++)
        {
            double along = (-hl) + ((2L * hl * i) / 4L);
            for (long j = 0; j < 3; j++)
            {
                double across = (-hw) + hw * j;
                var p = c + (fw * along) + (side * across);
                var d = p.Normalized();
                double fl = probe.Floor(d);
                double? w = probe.Water(d);
                double deep = (w is null) ? 0.0 : w.Value - fl;
                if (medium == SummonMedium.Water)
                {
                    // Agua conectada y honda en toda la huella: un charco no basta.
                    if (deep < need.Depth)
                    {
                        return ((SummonPlace)(null), true);
                    }
                }
                else
                {
                    if (deep > Puddle)
                    {
                        return ((SummonPlace)(null), true);
                    }
                    if (System.Math.Abs((fl - floor0)) > tol)
                    {
                        return ((SummonPlace)(null), true);
                    }
                }
            }
        }
        // Altura libre: esferas a lo largo del cuerpo, a media altura.
        double @base = base0;
        double r = System.Math.Max(0.05, System.Math.Min(hw, 0.5 * need.Height));
        double mid = (medium == SummonMedium.Water) ? 0.0 : System.Math.Max(r, 0.5 * need.Height) + 0.02;
        double top = need.Height - r;
        long n = System.Math.Max(2L, D.Ceil((need.Length / System.Math.Max(r, 0.1))));
        for (long i = 0; i <= n; i++)
        {
            double along = (-hl) + r + ((D.Clamp((double)(2L * hl - 2L * r), 0.0, 1e9) * i) / n);
            foreach (double h in D.Build(new DartSet<double>(), l5_ =>
            {
                l5_.Add(mid);
                if (top > mid)
                {
                    l5_.Add(top);
                }
            }))
            {
                var p = (up * (@base + h)) + (fw * along);
                if (probe.Blocked(p, r))
                {
                    return ((SummonPlace)(null), true);
                }
            }
        }
        return (new SummonPlace(up * @base, fw, medium), true);
    }
}
