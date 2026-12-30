// Traducido de features/creatures/domain/mount_pickup.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


public static partial class MountPickup
{
    /// <summary>
    /// Con E (`criaturas.md` §7.2.1, `mount.md` §15.7): del jugador al
    /// borde de su cuerpo (el eslabón más cercano, en planta), ~1,5 m. Y
    /// solo si es el objetivo bajo el punto de mira.
    /// </summary>
    public const double BodyGap = 0.5;
    /// <summary>
    /// Medio ángulo (rad) en planta de «mirándola»: estar a su lado y
    /// mirar hacia ella, a cualquier altura.
    /// </summary>
    public const double FacingHalf = 0.8726646259971648;
    /// <summary>
    /// Medio ángulo (rad) del cono de apuntar a una parte del cuerpo: el
    /// de la E (7,5°) más el tamaño de la parte, como cualquier objetivo.
    /// </summary>
    public const double AimHalf = 0.1308996938995747;

    /// <summary>
    /// Distancia (u, del centro del cuerpo al jugador) desde la que te
    /// monta sola al recogerte (el silbido).
    /// </summary>
    public static double Reach(double size)
    {
        return 1.2 + 1.6 * size;
    }

    /// <summary>
    /// El eslabón de la columna ([pos] x, y, z por eslabón; [radii]) más
    /// cerca de [me] en planta (sin la altura: el lomo va alto) y cuánto
    /// queda de [me] a su borde.
    /// </summary>
    public static (long, double) NearestLink(double[] pos, double[] radii, Vector3 me)
    {
        double ul = me.Length;
        double ux = me.X / ul;
        double uy = me.Y / ul;
        double uz = me.Z / ul;
        long best = 0;
        double gap = DartDouble.Infinity;
        for (long i = 0; i < radii.Length; i++)
        {
            double dx = pos[i * 3] - me.X;
            double dy = pos[i * 3 + 1] - me.Y;
            double dz = pos[i * 3 + 2] - me.Z;
            double h = dx * ux + dy * uy + dz * uz;
            dx -= ux * h;
            dy -= uy * h;
            dz -= uz * h;
            double g = System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - radii[i];
            if (g < gap)
            {
                gap = g;
                best = i;
            }
        }
        return (best, gap);
    }

    /// <summary>
    /// A qué distancia al costado del jugador corre cuando viene a
    /// recogerte (u, sobre el suelo). Bien dentro de [reach] aun sumando
    /// la altura del lomo: el punto de seguir de siempre (detrás y al
    /// costado, ~1,1 × (1,5 + 1,2 × tamaño)) queda fuera y nunca llegaba.
    /// </summary>
    public static double Gap(double size)
    {
        return 0.3 * size;
    }

    /// <summary>
    /// Rapidez (de la de correr) con que viene: a tope lejos, frena al
    /// final para no pasarse.
    /// </summary>
    public static double Pace(double d)
    {
        return D.Clamp((double)(d / 2L), 0.3, 1.0);
    }

    /// <summary>
    /// A cuánto del jinete se aparta la montura al bajarse (u), según su
    /// tamaño [size]: fuera de su cuerpo, así la cámara no queda adentro.
    /// </summary>
    public static double Aside(double size)
    {
        return 0.6 * size + 0.7;
    }

    /// <summary>
    /// Cuánto del borde de su cuerpo vale para montar con E (u), según su
    /// tamaño [size] (`criaturas.md` §7.2.2): [bodyGap] más un poco por
    /// cada unidad de tamaño. Al lado de una alta, la cabeza y el lomo
    /// quedan lejos y arriba; su pata o su flanco, cerca.
    /// </summary>
    public static double GapFor(double size)
    {
        return BodyGap + 0.3 * size;
    }

    /// <summary>
    /// Dónde montar con E (`criaturas.md` §7.2.2, dueño obra-v3: «que sea
    /// fácil con cualquier tamaño»). [spheres]: las partes de su cuerpo
    /// (cabeza, columna, patas, colas; centro y radio). Vale:
    ///
    /// 1. **Apuntar a cualquier parte** (la pata, el flanco, el cuello, la
    ///    cabeza): la más centrada en la vista, si el jugador está a ≤
    ///    [gapFor] del borde de su cuerpo (en planta).
    /// 2. **Estar al lado y mirándola**: aunque la vista pase por encima o
    ///    por debajo (la alta: el lomo a 3 u), si en planta miras hacia
    ///    ella (≤ [facingHalf]); el punto es el de la vista a la
    ///    profundidad de su cuerpo, así la E la elige como de frente.
    ///
    /// null si estás lejos o le das la espalda. Devuelve el punto, su
    /// radio y si fue por apuntar (true) o por estar al lado.
    /// </summary>
    public static (Vector3, double, bool)? Aim(DartList<(Vector3, double)> spheres, Vector3 eye, Vector3 forward, Vector3 traveler, double size)
    {
        if (spheres.IsEmpty)
        {
            return null;
        }
        var up = traveler.Normalized();
        Vector3 flat(Vector3 v)
        {
            return v - (up * v.Dot(up));
        }
        // Lo más cerca del borde, en planta.
        double gap = DartDouble.Infinity;
        (Vector3, double) near = (((Vector3, double))(object)spheres.First);
        foreach ((Vector3, double) sp in spheres)
        {
            double g = flat(sp.Item1 - traveler).Length - sp.Item2;
            if (g < gap)
            {
                gap = g;
                near = sp;
            }
        }
        if (gap > GapFor(size))
        {
            return null;
        }
        // 1. Apuntando a una parte.
        (Vector3, double)? best = default;
        double bestOff = DartDouble.Infinity;
        foreach ((Vector3, double) sp in spheres)
        {
            var r = sp.Item1 - eye;
            double d = r.Length;
            if (d < 1e-6)
            {
                return (sp.Item1.Clone(), sp.Item2, true);
            }
            double along = r.Dot(forward) / d;
            if (along <= 0L)
            {
                continue;
            }
            double off = System.Math.Max(0.0, System.Math.Acos(D.Clamp((double)along, -1.0, 1.0)) - System.Math.Asin(D.Clamp((double)(sp.Item2 / d), 0.0, 1.0)));
            if (off <= AimHalf && off < bestOff)
            {
                bestOff = off;
                best = sp;
            }
        }
        if (best is not null)
        {
            return (best.Value.Item1.Clone(), best.Value.Item2, true);
        }
        // 2. Al lado y mirándola (en planta).
        var to = flat(near.Item1 - traveler);
        var look = flat(forward);
        if (look.Length2 < 1e-8)
        {
            return null;
        }
        if (to.Length2 > 1e-8)
        {
            double cos = to.Normalized().Dot(look.Normalized());
            if (cos < System.Math.Cos(FacingHalf))
            {
                return null;
            }
        }
        double depth = System.Math.Max(0.2, (near.Item1 - eye).Dot(forward));
        return (eye + (forward * depth), near.Item2, false);
    }
}
