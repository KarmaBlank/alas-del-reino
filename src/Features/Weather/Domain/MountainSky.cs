#nullable disable
namespace Worldloom.Features.Weather.Domain;

/// <summary>
/// El cielo se abre alrededor de las montañas grandes (`clouds.md` §17.3): las nubes bajas
/// van a unas 50 u del suelo, y desde el valle la tapaban siempre. Cerca de la cumbre la
/// carga del aire baja de cero, y con ella la cobertura. Una tormenta pasa igual.
/// </summary>
public static class MountainSky
{
    /// <summary>Despejado hasta aquí de la cumbre, y como siempre desde aquí (u).</summary>
    public const double Clear = 1250, Usual = 1800;

    /// <summary>Lo que se corre hacia afuera en una cordillera: también se abre sobre su valle (§24).</summary>
    public const double Valley = 1000;

    /// <summary>Cuánto se abre en [p] (0–1).</summary>
    public static double Open(Massif[] massifs, Vector3 p, double radius)
    {
        if (massifs is null) return 0;
        double near = -1, len = p.Length;
        double chain = double.PositiveInfinity;
        foreach (var m in massifs)
            if (m.Half > 0) chain = System.Math.Min(chain, m.Away(p.X / len, p.Y / len, p.Z / len) - Valley);
            else near = System.Math.Max(near, (p.X * m.X + p.Y * m.Y + p.Z * m.Z) / len);
        if (near < System.Math.Cos(Usual / radius) && chain > Usual) return 0;
        double t = System.Math.Clamp((Usual - System.Math.Min(chain, System.Math.Acos(System.Math.Clamp(near, -1, 1)) * radius)) / (Usual - Clear), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>La carga que ve la nube: la de ese lugar, o bajo cero donde el cielo se abre.</summary>
    public static double Charge(double charge, double open)
    {
        double t = System.Math.Clamp((charge - 0.3) / 0.2, 0, 1);
        return charge + (-1 - charge) * open * (1 - t * t * (3 - 2 * t));
    }

    /// <summary>Cuánta cobertura se quita con esa carga (igual en `CoverOf` del shader).</summary>
    public const double Less = 0.36;
}
