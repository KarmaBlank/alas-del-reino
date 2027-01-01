// Traducido de features/combat/domain/real_blade.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// La hoja que se ve es la que pega (`golpes_reales.md` §3): el segmento
/// del arma dibujada, sin alargarla, contra las esferas del cuerpo. Dart
/// puro.
/// </summary>
public static partial class RealBlade
{
    /// <summary>Medio grosor de lo que corta (u): la hoja tiene que tocar.</summary>
    public const double Thickness = 0.03;
    /// <summary>Posiciones intermedias entre dos pasos fijos.</summary>
    public const long Substeps = 6;

    /// <summary>
    /// Del puño a la punta de lo que se lleva (u), como se dibuja en la mano:
    /// el largo de la malla (`ResourceMeshes.held`) por la escala de la vista.
    /// </summary>
    public static double Length(string id)
    {
        return ((double)(id switch
        {
            "" => 0.09,
            var c1_ when (c1_ == CombatItems.Espada || c1_ == CombatItems.EspadaEscudo) => 0.217,
            var c2_ when c2_ == CombatItems.Mandoble => 0.321,
            var c3_ when c3_ == CombatItems.Lanza => 0.302,
            var c4_ when c4_ == CombatItems.Maza => 0.183,
            var c5_ when c5_ == CombatItems.Baston => 0.358,
            var c6_ when c6_ == CombatItems.Varita => 0.135,
            "cana" => 0.308,
            _ => ForgedBlade.Of(id)?.SeenLength ?? 0.2,
        }));
    }

    /// <summary>
    /// El primer contacto al ir de la hoja [a0]–[b0] a [a1]–[b1] (mundo) con
    /// alguna de [parts]: la parte más metida en el primer paso que toca.
    /// </summary>
    public static (Vector3 At, Vector3 Center, BodyPart Part)? Sweep(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, DartList<(Vector3 Center, BodyPart Part, double Radius)> parts, long steps = 6)
    {
        for (long i = 0; i <= steps; i++)
        {
            double k = (double)i / steps;
            var a = a0 + ((a1 - a0) * k);
            var b = b0 + ((b1 - b0) * k);
            (Vector3 At, Vector3 Center, BodyPart Part)? best = default;
            double bestIn = Thickness;
            foreach ((Vector3 Center, BodyPart Part, double Radius) p in parts)
            {
                var q = BladeSweep.ClosestOnSegment(a, b, p.Center);
                double inside = q.DistanceTo(p.Center) - p.Radius;
                if (inside <= bestIn)
                {
                    bestIn = inside;
                    best = (At: q, Center: p.Center, Part: p.Part);
                }
            }
            if (best is not null)
            {
                return best.Value;
            }
        }
        return null;
    }
}

/// <summary>
/// El paso corto del golpe (`golpes_reales.md` §3.2): lo que falta para que
/// la hoja que se ve llegue al cuerpo, sin pasar del alcance de siempre.
/// </summary>
public static partial class SwingStep
{
    /// <summary>Cada cuánto se prueba (u) y cuánto se mete la hoja en el cuerpo.</summary>
    public const double Grain = 0.08;
    /// <summary>Cada cuánto se prueba (u) y cuánto se mete la hoja en el cuerpo.</summary>
    public const double Bite = 0.08;

    /// <summary>Lo más que se avanza con [w] (u): las armas largas entran de más lejos.</summary>
    public static double Most(WeaponProfile w)
    {
        return 0.55 * w.Reach;
    }

    /// <summary>
    /// Lo que hay que andar hacia [dir] para que la hoja, al recorrer
    /// [blade] (puño y punta en el mundo desde donde estás), toque alguna de
    /// [parts]. 0 si ya la toca; null si no llega con [most].
    /// </summary>
    public static double? Need(DartList<(Vector3, Vector3)> blade, Vector3 dir, DartList<(Vector3 Center, BodyPart Part, double Radius)> parts, double most)
    {
        for (double d = 0.0; d <= most + 1e-9; d += Grain)
        {
            var by = dir * d;
            for (long i = 1; i < blade.Length; i++)
            {
                (Vector3 At, Vector3 Center, BodyPart Part)? got = RealBlade.Sweep(a0: blade[i - 1].Item1 + by, b0: blade[i - 1].Item2 + by, a1: blade[i].Item1 + by, b1: blade[i].Item2 + by, parts: parts, steps: 2L);
                if (got is not null)
                {
                    return (d == 0) ? 0.0 : System.Math.Min(most, d + Bite);
                }
            }
        }
        return null;
    }
}
