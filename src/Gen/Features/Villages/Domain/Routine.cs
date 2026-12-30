// Traducido de features/villages/domain/routine.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Dónde está un aldeano a cierta hora (`aldeas_y_liga.md` §6). Se
/// reutiliza para no reservar memoria por cuadro.
/// </summary>
public partial class VillagerPose
{
    public double U = 0.0;
    public double V = 0.0;
    public double H = 0.0;
    /// <summary>Hacia dónde mira, en el plano de la aldea (radianes, 0 = +u).</summary>
    public double Heading = 0.0;
    public bool Moving = false;
    /// <summary>Llegó a su trabajo y trabaja (se agacha y se alza, §14.4).</summary>
    public bool Working = false;
    /// <summary>
    /// De noche está en su casa: no se dibuja (salvo en una casa de piezas,
    /// §16.6).
    /// </summary>
    public bool Visible = true;
}

/// <summary>
/// La rutina: 6–18 h en su trabajo, 18–21 h en la plaza, de noche en su
/// casa. Cada tramo empieza caminando por su camino a [speed] u/s (en las
/// aldeas del mundo, × su escala: [pace]).
/// Es función de la hora: en coop todos ven lo mismo.
/// </summary>
public partial class Routine
{
    public const double Speed = 0.25;
    public const double WorkAt = 6.0;
    public const double PlazaAt = 18.0;
    public const double HomeAt = 21.0;

    /// <summary>
    /// Escribe en [out] la pose de [p] a la hora local [hour] (0–24), con
    /// [secondsPerHour] segundos de juego por hora.
    /// </summary>
    public static void Pose(Villager p, double hour, double secondsPerHour, VillagerPose @out, double pace = 0.25)
    {
        // El sereno vive corrido 12 h: trabaja de noche (§14.4).
        double hh = D.Mod(((D.Mod((hour - p.Shift - (p.Night ? 12L : 0L)), 24L)) + 24L), 24L);
        long leg = default;
        double since = default;
        if (hh >= WorkAt && hh < PlazaAt)
        {
            leg = 0L;
            since = hh - WorkAt;
        }
        else if (hh >= PlazaAt && hh < HomeAt)
        {
            leg = 1L;
            since = hh - PlazaAt;
        }
        else
        {
            leg = 2L;
            since = (hh >= HomeAt) ? hh - HomeAt : hh + 24L - HomeAt;
        }
        float[] path = p.Legs[leg];
        double walked = since * secondsPerHour * pace;
        bool arrived = _along(path, walked, @out);
        @out.Working = false;
        float[] patrol = p.Patrol;
        if ((leg == 0) && arrived && (patrol is not null))
        {
            // Da vueltas: sigue caminando por su ronda cerrada.
            double loop = Length(patrol);
            if (loop > 1e-6)
            {
                _along(patrol, D.Mod((walked - Length(path)), loop), @out);
                arrived = false;
            }
        }
        else if ((leg == 0) && arrived && ((p.Role == VillagerRole.Neighbor) || (p.Role == VillagerRole.Trader)))
        {
            @out.Working = true;
        }
        @out.Moving = !arrived;
        // Llegó a casa de noche: adentro. En una casa de piezas se lo sigue
        // viendo, junto a su lecho (§16.6).
        @out.Visible = p.Indoors || (!((leg == 2) && arrived));
    }

    /// <summary>Largo de un camino (u, v, h por punto), en el plano.</summary>
    public static double Length(float[] path)
    {
        double sum = 0.0;
        for (long i = 0; i + 5 < path.Length; i += 3L)
        {
            double du = (double)path[i + 3] - (double)path[i];
            double dv = (double)path[i + 4] - (double)path[i + 1];
            sum += System.Math.Sqrt(du * du + dv * dv);
        }
        return sum;
    }

    /// <summary>
    /// Pone [out] a [dist] u del comienzo de [path] (u, v, h por punto);
    /// true si ya llegó al final.
    /// </summary>
    public static bool _along(float[] path, double dist, VillagerPose @out)
    {
        long n = D.DivInt(path.Length, 3);
        double left = dist;
        for (long i = 0; i < n - 1; i++)
        {
            double au = (double)path[i * 3];
            double av = (double)path[i * 3 + 1];
            double ah = (double)path[i * 3 + 2];
            double bu = (double)path[i * 3 + 3];
            double bv = (double)path[i * 3 + 4];
            double bh = (double)path[i * 3 + 5];
            double du = bu - au;
            double dv = bv - av;
            double len = System.Math.Sqrt(du * du + dv * dv);
            if (len > 1e-6)
            {
                @out.Heading = System.Math.Atan2(dv, du);
            }
            if (left <= len)
            {
                double t = (len < 1e-6) ? 1.0 : left / len;
                var o1_ = @out;
                o1_.U = au + du * t;
                o1_.V = av + dv * t;
                o1_.H = ah + (bh - ah) * t;
                return false;
            }
            left -= len;
        }
        var o2_ = @out;
        o2_.U = (double)path[(n - 1) * 3];
        o2_.V = (double)path[(n - 1) * 3 + 1];
        o2_.H = (double)path[(n - 1) * 3 + 2];
        return true;
    }
}
