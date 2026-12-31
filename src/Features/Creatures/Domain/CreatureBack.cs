#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// La forma del lomo (`criaturas.md` §7.3.12), una sola para la piel y para
/// quien se sienta encima. Antes el jinete usaba un tubo parejo: en las de
/// cruz alta, giba o lana quedaba hundido hasta la cintura.
/// </summary>
public static class CreatureBack
{
    /// <summary>Aplanado del anillo: la manta, chata.</summary>
    public static double Flat(BodyPlan plan) => plan == BodyPlan.Manta ? 0.45 : 0.9;
    public static bool Woolly(SpeciesDef s) => s.Plan == BodyPlan.Quadruped && s.Coat == CoatStyle.Wool;

    /// <summary>Cuánto infla la lana a lo largo ([s] 0 cabeza, 1 cola).</summary>
    public static double WoolPuff(double s) => 1 + 0.35 * System.Math.Clamp((s - 0.05) / 0.15, 0, 1);

    /// <summary>
    /// Silueta de animal de pezuña: ancho relativo y cuánto se corre el punto en
    /// altura, según [up] (1 lomo, −1 vientre).
    /// </summary>
    public static (double, double) Ungulate(double s, double up, double r, double heavy, double hump)
    {
        double bump(double c, double w) { var t = (s - c) / w; return System.Math.Exp(-t * t); }
        double top = System.Math.Max(0.0, up), low = System.Math.Max(0.0, -up);
        double neck = bump(0.16, 0.12), chest = bump(0.4, 0.12), flank = bump(0.72, 0.12), rump = bump(0.9, 0.1);
        // El cuello es fino: el ancho y el alto se achican.
        // El pesado tiene cuello grueso: la papada es volumen, no lámina.
        double thin = 1 - 0.4 * neck * (1 - 0.8 * heavy);
        // El pesado, pecho ancho; el liviano, angosto.
        double width = (1 - (0.25 - 0.4 * heavy) * chest + 0.05 * rump) * thin;
        double dy = r * (top * ((0.1 + 0.16 * hump) * bump(0.36, 0.2) + 0.07 * rump - 0.4 * neck) + low * (0.4 * neck * (1 - hump) - 0.2 * chest * (1 - heavy) - 0.06 * hump * bump(0.28, 0.16) + 0.26 * flank));
        return (width, dy);
    }

    /// <summary>Medio ancho y alto del lomo sobre la columna, en veces su radio, en [s].</summary>
    public static (double Half, double Top) Shape(SpeciesDef sp, double s)
    {
        double half = 1, top = Flat(sp.Plan) + 0.07;
        if (sp.Foot == FootStyle.Hoof)
        {
            var heavy = BodyFit.Heaviness(sp);
            var (w, dy) = Ungulate(s, 1, 1, heavy, sp.Hump ?? heavy);
            half *= w;
            top = top * 1.1 + dy;
        }
        if (Woolly(sp)) { half *= WoolPuff(s); top *= WoolPuff(s); }
        return (half, top);
    }
}
