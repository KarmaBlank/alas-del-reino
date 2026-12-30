// Traducido de features/resources/domain/glow_lights.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Un grupo de plantas de luz cercanas que alumbra como **una** luz de
/// verdad (`lighting.md`, «Luz de verdad»): un racimo de hongos o las
/// flores de una poza no gastan una luz cada una.
/// </summary>
public partial class GlowCluster
{
    /// <summary>Clave estable para el elector de luces (el menor id del grupo).</summary>
    public long Key;
    /// <summary>De cueva (brilla también de día) o de la superficie (solo de noche).</summary>
    public readonly bool AlwaysOn;
    /// <summary>Dónde va la luz: el centro del grupo, apenas sobre las plantas.</summary>
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    /// <summary>Color (promedio, pesado por tamaño) y fuerza (suma de tamaños).</summary>
    public readonly Vector3 Color = new Vector3(default(Vector3.CtorZero));
    public double Weight = 0.0;
    public long Count = 0;
    /// <summary>Para promediar mientras se arma.</summary>
    public readonly Vector3 _sum = new Vector3(default(Vector3.CtorZero));
    /// <summary>Para promediar mientras se arma.</summary>
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));

    public GlowCluster(long key, bool alwaysOn)
    {
        this.Key = key;
        this.AlwaysOn = alwaysOn;
    }

    /// <summary>
    /// Alcance (u): más plantas, más lejos llega (3,5..6; las de cueva
    /// 6..10, así alumbran la roca de alrededor y no solo el piso,
    /// `cuevas_v2.md` §7).
    /// </summary>
    public double Range
    {
        get => AlwaysOn ? System.Math.Min(10.0, 6L + 1.0 * (Count - 1)) : System.Math.Min(6.0, 3.5 + 0.8 * (Count - 1));
    }

    /// <summary>
    /// Intensidad a pleno (el brillo de la planta ya aparte): crece con la
    /// raíz de cuántas son (un racimo no es tres veces una).
    /// </summary>
    public double Intensity
    {
        get => (AlwaysOn ? GlowLights.CaveIntensity : GlowLights.NightIntensity) * D.Clamp((double)System.Math.Sqrt(Weight), 0.6, 2.2);
    }
}

/// <summary>
/// Agrupa las plantas de luz en luces (Dart puro, `lighting.md`, «Luz de
/// verdad»).
/// </summary>
public static partial class GlowLights
{
    /// <summary>Plantas a menos de esto del centro de un grupo se suman a él.</summary>
    public const double Radius = 2.2;
    /// <summary>
    /// Intensidad de una planta sola: de la superficie (de noche) y de
    /// cueva (siempre). La antorcha de noche es 5 con alcance 6. La de cueva
    /// bajó de 3,5 a 1,6: en una caverna llena de hongos, 12 grupos de hasta
    /// 7,7 lavaban todo el piso de celeste pálido (`cuevas_v2.md` §7).
    /// </summary>
    public const double NightIntensity = 3.0;
    /// <summary>
    /// Intensidad de una planta sola: de la superficie (de noche) y de
    /// cueva (siempre). La antorcha de noche es 5 con alcance 6. La de cueva
    /// bajó de 3,5 a 1,6: en una caverna llena de hongos, 12 grupos de hasta
    /// 7,7 lavaban todo el piso de celeste pálido (`cuevas_v2.md` §7).
    /// </summary>
    public const double CaveIntensity = 1.6;
    /// <summary>
    /// Altura de la luz sobre el suelo (u): alumbra el piso alrededor sin
    /// quemar la planta.
    /// </summary>
    public const double Lift = 0.3;

    /// <summary>
    /// Los grupos de [plants] (en el orden de sus ids, así sale igual
    /// siempre). Junta solo plantas del mismo tipo (cueva o superficie).
    /// </summary>
    public static DartList<GlowCluster> Cluster(IEnumerable<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)> plants)
    {
        var sorted = plants.ToList();
        sorted.Sort(((Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up) a, (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up) b) => D.Compare(a.Id, b.Id));
        DartList<GlowCluster> @out = new DartList<GlowCluster>();
        double r2 = Radius * Radius;
        foreach ((Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up) p in sorted)
        {
            bool on = p.Species.AlwaysOn;
            GlowCluster into = default;
            double best = r2;
            foreach (var c in @out)
            {
                if (c.AlwaysOn != on)
                {
                    continue;
                }
                double d = c.Position.DistanceToSquared(p.Base);
                if (d <= best)
                {
                    best = d;
                    into = c;
                }
            }
            into ??= ((GlowCluster)(object)(D.Also(@out, o1_ => { o1_.Add(new GlowCluster(p.Id, on)); })).Last);
            double w = p.Scale * p.Species.Bright;
            into.Count += 1L;
            into.Weight += w;
            into.Key = System.Math.Min(into.Key, p.Id);
            into._sum.AddScaled(p.Base, w);
            into._up.Add(p.Up);
            into.Color.AddScaled(p.Species.Glow, w);
            // El centro de lo sumado hasta ahora (para juntar las que siguen).
            var o2_ = into.Position;
            o2_.SetFrom(into._sum);
            o2_.Scale(1L / into.Weight);
        }
        foreach (var c in @out)
        {
            c.Color.Scale(1L / c.Weight);
            var up = c._up.Normalized();
            c.Position.AddScaled(up, Lift);
        }
        return @out;
    }
}
