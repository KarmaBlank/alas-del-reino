// Traducido de features/creatures/domain/body_fit.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Proporciones creíbles (`criaturas.md` §19.2): patas que levantan el
/// cuerpo, grosor alométrico según la masa que cargan y un torso que las
/// patas aguantan. Lo usa el genoma: la malla, la física y el paso ven
/// los valores ya corregidos.
/// </summary>
public partial class BodyFit
{
    /// <summary>Sin corrección (sin patas): la pata vieja.</summary>
    public static readonly BodyFit None = new BodyFit(legFactor: 1.0, girthFactor: 1.0, legRadius: 0.0);
    /// <summary>
    /// Largo de pata mínimo, en radios del torso (de pie, ≥ 0,1 R de aire
    /// bajo el vientre); con caparazón, más bajo.
    /// </summary>
    public const double MinLegToTorso = 1.3;
    /// <summary>
    /// Largo de pata mínimo, en radios del torso (de pie, ≥ 0,1 R de aire
    /// bajo el vientre); con caparazón, más bajo.
    /// </summary>
    public const double MinLegToTorsoShell = 1.1;
    /// <summary>
    /// Los de pezuña (`fauna_por_planeta.md` §6): patas largas y torso
    /// hondo pero no de barril; la corrección va sobre todo al torso
    /// ([hoofLegShare] de la razón a la pata, el resto al torso).
    /// </summary>
    public const double MinLegToTorsoHoof = 4.0;
    /// <summary>
    /// Los de pezuña (`fauna_por_planeta.md` §6): patas largas y torso
    /// hondo pero no de barril; la corrección va sobre todo al torso
    /// ([hoofLegShare] de la razón a la pata, el resto al torso).
    /// </summary>
    public const double HoofLegShare = 0.3;
    /// <summary>Cuánta sección hace falta por volumen cargado: r² ≥ k·V/(patas·π).</summary>
    public const double Support = 0.16;
    /// <summary>Topes del grosor: en radios del torso y en largos de pata.</summary>
    public const double MaxToTorso = 0.45;
    /// <summary>Topes del grosor: en radios del torso y en largos de pata.</summary>
    public const double MaxToLeg = 0.28;
    /// <summary>
    /// Margen del centro de masa a cada par de patas (fracción del tramo
    /// entre hombros y caderas).
    /// </summary>
    public const double MassMargin = 0.1;
    /// <summary>Por cuánto se multiplica el largo de la pata.</summary>
    public readonly double LegFactor;
    /// <summary>Por cuánto se multiplica el radio de cada eslabón del torso.</summary>
    public readonly double GirthFactor;
    /// <summary>Radio de la pata (u), ya corregido.</summary>
    public readonly double LegRadius;

    public BodyFit(double legFactor, double girthFactor, double legRadius)
    {
        this.LegFactor = legFactor;
        this.GirthFactor = girthFactor;
        this.LegRadius = legRadius;
    }

    /// <summary>
    /// Cuán pesado es un animal de pezuña (0–1): cuello corto, cuerpo de
    /// toro. Da torso más hondo, giba y papada (`fauna_por_planeta.md` §6).
    /// </summary>
    public static double Heaviness(SpeciesDef s)
    {
        return D.Clamp((double)((0.32 - s.NeckLength) / 0.2), 0.0, 1.0);
    }

    /// <summary>Radio de la pata sin corregir (la fórmula de siempre).</summary>
    public static double RawLegRadius(double legLength, double thickness)
    {
        return ((legLength * thickness) / 0.8) * 1.2;
    }

    /// <summary>Volumen del torso (u³): cilindros entre eslabones.</summary>
    public static double Volume(DartList<double> radii, double spineLength)
    {
        if (radii.IsEmpty)
        {
            return 0.0;
        }
        double seg = spineLength / System.Math.Max((double)1L, (double)(radii.Length - 1));
        double v = 0.0;
        foreach (double r in radii)
        {
            v += System.Math.PI * r * r * seg;
        }
        return v;
    }

    /// <summary>Radio de pata que sostiene [volume] repartido en [legs] patas.</summary>
    public static double Needed(double volume, long legs)
    {
        return (legs <= 0) ? 0.0 : System.Math.Sqrt((Support * volume) / (legs * System.Math.PI));
    }

    /// <summary>
    /// La corrección para una especie con estos valores crudos: radios del
    /// torso [radii] (u), largo de columna y de pata (u).
    /// </summary>
    public static BodyFit Of(SpeciesDef s, DartList<double> radii, double spineLength, double legLength)
    {
        long legs = s.LegCount;
        if ((legs == 0) || (s.Plan == BodyPlan.Bird) || radii.IsEmpty)
        {
            return new BodyFit(legFactor: 1.0, girthFactor: 1.0, legRadius: RawLegRadius(legLength, s.LegThickness));
        }
        double torso = 0.0;
        foreach (double r2 in radii)
        {
            torso = System.Math.Max(torso, r2);
        }
        double v0 = Volume(radii, spineLength);
        // 1. Que las patas levanten el cuerpo: mitad patas, mitad torso.
        bool hoof = s.Foot == FootStyle.Hoof;
        double k = hoof ? MinLegToTorsoHoof - 2.2 * Heaviness(s) - D.Clamp((double)((Heaviness(s) - 0.7) / 0.3), 0.0, 1.0) * 0.8 : (s.Shell ? MinLegToTorsoShell : MinLegToTorso);
        // El pesado (toro) conserva las patas cortas: se afina más el torso.
        double share = hoof ? HoofLegShare * (1L - 0.7 * Heaviness(s)) : 0.5;
        double legF = 1.0;
        double girthF = 1.0;
        if (legLength < k * torso && legLength > 0L)
        {
            double f = (k * torso) / legLength;
            legF = D.Pow(f, share);
            girthF = 1L / D.Pow(f, 1L - share);
        }
        double leg = legLength * legF;
        double raw = RawLegRadius(leg, s.LegThickness);
        // 2 y 3. Grosor que sostiene; si el tope por largo de pata no alcanza,
        // se afina el torso (lo necesario crece con el grosor del torso).
        double need = Needed(v0 * girthF * girthF, legs);
        double legCap = MaxToLeg * leg;
        if (need > legCap && need > 0L)
        {
            girthF *= legCap / need;
            need = legCap;
        }
        double cap = System.Math.Min(MaxToTorso * torso * girthF, legCap);
        double r = System.Math.Max(raw, System.Math.Min(need, cap));
        return new BodyFit(legFactor: legF, girthFactor: girthF, legRadius: r);
    }

    /// <summary>
    /// Centro de masa del torso como índice de la columna (con decimales):
    /// cada eslabón pesa según r².
    /// </summary>
    public static double MassCenter(DartList<double> radii)
    {
        double w = 0.0;
        double m = 0.0;
        for (long i = 0; i < radii.Length; i++)
        {
            double r2 = radii[i] * radii[i];
            w += r2;
            m += r2 * i;
        }
        return (w <= 0L) ? (double)(radii.Length - 1) / 2 : m / w;
    }

    /// <summary>
    /// Los hombros [front] (índice), adelantados si hace falta para que el
    /// centro de masa [com] quede a [massMargin] del tramo detrás de ellos
    /// (con las caderas en [hind]). Nunca antes de [minFront] (detrás de
    /// la cabeza, §4.3.1) ni del 20 % de la columna.
    /// </summary>
    public static double ShouldersFor(double front, double com, double hind, double minFront = 0.0)
    {
        double want = (com - MassMargin * hind) / (1L - MassMargin);
        return System.Math.Max(System.Math.Min(front, want), System.Math.Max(0.2 * hind, minFront));
    }

    /// <summary>
    /// Dónde cuelga la cadera de una bípeda: bajo el centro de masa (nunca
    /// antes de la mitad de la columna).
    /// </summary>
    public static double BipedHips(DartList<double> radii)
    {
        long n = radii.Length;
        if (n < 2)
        {
            return 0.0;
        }
        return D.Clamp((double)MassCenter(radii), (n - 1) * 0.5, (double)(n - 1));
    }
}
