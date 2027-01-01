#nullable disable
namespace Worldloom.Features.Combat.Domain;

/// <summary>
/// Los acorazados (`combate_v3.md` §7): las de piedra o tierra paran de frente
/// los golpes de poco quiebre. Se pasa pegando fuerte, por detrás, abriéndole la
/// guardia o con magia.
/// </summary>
public static class Carapace
{
    /// <summary>Desde este quiebre el golpe entra: pesada, maza, mandoble, pico o cargado.</summary>
    public const double Breaks = 2.5;
    public const double Damage = 0.4;
    public const double Poise = 0.5;
    /// <summary>Medio cono de delante (coseno): 75° a cada lado.</summary>
    public const double FrontCos = 0.26;

    public static bool Has(DartList<CreatureElement> elements)
    {
        if (elements.IsEmpty) return false;
        CreatureElement first = elements[0];
        return first == CreatureElement.Stone || first == CreatureElement.Earth;
    }

    /// <summary>Si [attacker] le pega de frente a quien está en [at] mirando a [forward].</summary>
    public static bool InFront(Vector3 at, Vector3 forward, Vector3 attacker)
    {
        var to = attacker - at;
        var up = at.Length2 > 1e-6 ? at.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
        to.AddScaled(up, -to.Dot(up));
        return to.Length2 > 1e-6 && to.Normalized().Dot(forward) > FrontCos;
    }

    /// <summary>Si la coraza para [hit]. [open]: tambaleada o con la guardia rota.</summary>
    public static bool Stops(PlayerHit hit, bool front, bool open) =>
        front && !open && hit.Spell is null && hit.Poise < Breaks;
}
