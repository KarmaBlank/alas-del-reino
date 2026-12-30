// Traducido de features/threads/domain/hook_prey.dart.
#nullable disable
namespace Worldloom.Features.Threads.Domain;


/// <summary>
/// Una criatura tuya a la que se puede tirar el gancho para montarla de
/// una (`santuarios_y_mazmorras.md` §3.2).
/// </summary>
public partial class HookPrey
{
    /// <summary>Las esferas de su cuerpo ahora (centro y radio).</summary>
    public readonly DartList<(Vector3, double)> Spheres;
    /// <summary>Dónde está su cuerpo en cada momento (se mueve).</summary>
    public readonly System.Func<Vector3> At;
    /// <summary>A qué distancia ya se monta (u).</summary>
    public readonly double Arrive;
    public readonly System.Func<bool> Valid;
    public readonly System.Action Mount;

    public HookPrey(DartList<(Vector3, double)> spheres, System.Func<Vector3> at, double arrive, System.Func<bool> valid, System.Action mount)
    {
        this.Spheres = spheres;
        this.At = at;
        this.Arrive = arrive;
        this.Valid = valid;
        this.Mount = mount;
    }

    /// <summary>
    /// La distancia del rayo a la que pasa junto a ella, con un poco de
    /// ayuda para apuntarle (más, cuanto más lejos), o null. [seen] dice si
    /// se ve esa parte de su cuerpo: basta con que asome una.
    /// </summary>
    public double? Along(Vector3 from, Vector3 dir, double reach, System.Func<Vector3, double, bool> seen = null)
    {
        double? best = default;
        foreach (var it1_ in Spheres)
        {
            var c = it1_.Item1;
            double r = it1_.Item2;
            var to = c - from;
            double t = to.Dot(dir);
            if (t <= 0L || t > reach)
            {
                continue;
            }
            double off = (to - (dir * t)).Length;
            if (off > r + 0.15 + 0.03 * t)
            {
                continue;
            }
            if ((best is not null) && t >= best.Value)
            {
                continue;
            }
            if ((seen is null) || seen(c, r))
            {
                best = t;
            }
        }
        return best;
    }
}
