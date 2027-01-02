#nullable disable
namespace Worldloom.Features.Digging.Domain;

/// <summary>Dónde pararse para ver una cueva (`herramientas_dev.md` §5). Puro.</summary>
public static class CaveVisit
{
    /// <summary>Delante de la boca, ladera abajo, y lo que se mira: la entrada.</summary>
    public static (Vector3 At, Vector3 Look) Mouth(Grotto g, System.Func<Vector3, double> ground)
    {
        var d = (g.Mouth - g.Inward * 7).Normalized();
        return (d * ground(d), g.Mouth + g.Mouth.Normalized() * 0.7);
    }

    /// <summary>De pie en la caverna, sobre su piso o su orilla, mirando el centro. Null si no se halla piso.</summary>
    public static (Vector3 At, Vector3 Look) Cavern(Grotto g, System.Func<Vector3, double> density)
    {
        var up = g.Cavern.Normalized();
        var back = g.Path[^2] - g.Cavern;
        back = (back - up * back.Dot(up)).Normalized();
        // Del costado por donde se llega hacia adentro: lo primero en seco.
        for (double away = g.Length * 0.7; away > 0; away -= 1)
        {
            var d = (g.Cavern + back * away).Normalized();
            for (double h = 4; h > -6; h -= 0.1)
            {
                var p = d * (g.Cavern.Length + h);
                if (density(p) < 0 || density(p + d * 0.7) >= 0 || density(p + d * 1.6) >= 0) continue;
                return (p, g.Cavern + up * (g.Height * 0.35));
            }
        }
        return default;
    }
}
