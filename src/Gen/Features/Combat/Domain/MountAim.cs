// Traducido de features/combat/domain/mount_aim.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// A quién le pega la montura (`combate.md` §9.2). Dart puro.
///
/// En 3.ª persona montado la cámara no mira lo que tienes pegado al
/// costado: el cono no se mide desde la cámara sino desde la montura,
/// en el plano del suelo, y es ancho. Lo que está casi encima (a menos de
/// [close] u de su borde) recibe siempre, y si en el cono no hay nadie
/// pero sí al alcance, apunta solo a la más cercana.
/// </summary>
public static partial class MountAim
{
    /// <summary>Lo que está a menos de esto del borde de la montura recibe siempre.</summary>
    public const double Close = 1.2;
    /// <summary>
    /// Medio ángulo del cono (desde la montura, hacia donde mira la
    /// cámara, en el suelo).
    /// </summary>
    public const double HalfCone = 0.7853981633974483;

    /// <summary>
    /// Los índices de [targets] (centro y radio) que reciben el golpe desde
    /// [from] (centro de la montura, [mountRadius] su medio cuerpo) con
    /// alcance [reach] (u desde el centro), mirando a [look].
    /// </summary>
    public static DartList<long> Pick(Vector3 from, Vector3 look, DartList<(Vector3, double)> targets, double reach, double mountRadius = 0.0, double cone = 0.7853981633974483)
    {
        var up = from.Normalized();
        Vector3 flat(Vector3 v)
        {
            return v - (up * v.Dot(up));
        }
        var fwd = flat(look);
        bool hasFwd = fwd.Length2 > 1e-8;
        if (hasFwd)
        {
            fwd.Normalize();
        }
        DartList<long> inReach = new DartList<long>();
        DartList<long> @out = new DartList<long>();
        for (long i = 0; i < targets.Length; i++)
        {
            var (c, r) = targets[i];
            double gap = c.DistanceTo(from) - r;
            if (gap > reach)
            {
                continue;
            }
            inReach.Add(i);
            if (gap - mountRadius <= Close)
            {
                @out.Add(i);
                continue;
            }
            var to = flat(c - from);
            if ((!hasFwd) || to.Length2 < 1e-8)
            {
                @out.Add(i);
                continue;
            }
            if (to.Normalized().Dot(fwd) >= System.Math.Cos(cone))
            {
                @out.Add(i);
            }
        }
        if (@out.IsEmpty && inReach.IsNotEmpty)
        {
            inReach.Sort((long a, long b) => D.Compare((targets[a].Item1.DistanceTo(from) - targets[a].Item2), targets[b].Item1.DistanceTo(from) - targets[b].Item2));
            @out.Add(D.L(inReach.First));
        }
        return @out;
    }
}
