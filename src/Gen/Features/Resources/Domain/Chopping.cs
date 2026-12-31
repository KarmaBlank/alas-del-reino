// Traducido de features/resources/domain/chopping.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>Números de la tala (`recursos.md` §5).</summary>
public static partial class ChopTuning
{
    /// <summary>Un día de juego (s), como `DayCycle.dayLength`.</summary>
    public const double Day = 1440.0;
    /// <summary>Sin golpes en este tiempo, la muesca se cierra (§5.3).</summary>
    public const double NotchHeal = 60.0;
    /// <summary>El tocón rebrota a los 2 días y es árbol completo al 3.º (§5.6).</summary>
    public const double SproutAt = 2880.0;
    /// <summary>El tocón rebrota a los 2 días y es árbol completo al 3.º (§5.6).</summary>
    public const double GrownAt = 4320.0;
    /// <summary>Ramas, guijarros, matas, bayas y arbustos vuelven al día (§2).</summary>
    public const double SmallRegrow = 1440.0;
    /// <summary>
    /// Fundidos de la fruta del arbusto (s, §5.7.1): se va rápido al
    /// sacudirlo y vuelve, sin prisa, al recargarse.
    /// </summary>
    public const double BerryFadeOut = 0.35;
    /// <summary>
    /// Fundidos de la fruta del arbusto (s, §5.7.1): se va rápido al
    /// sacudirlo y vuelve, sin prisa, al recargarse.
    /// </summary>
    public const double BerryFadeIn = 1.2;
    /// <summary>Golpes para partir un tronco caído y para deshacer un tronco corto.</summary>
    public const long SplitHits = 4;
    /// <summary>Golpes para partir un tronco caído y para deshacer un tronco corto.</summary>
    public const long LogHits = 3;
    /// <summary>Golpes extra para romper el tocón y para cortar un arbusto.</summary>
    public const long StumpHits = 5;
    /// <summary>Golpes extra para romper el tocón y para cortar un arbusto.</summary>
    public const long BushHits = 2;
    /// <summary>Largo de un tronco corto (a escala del árbol de hoy).</summary>
    public const double LogLength = 1.0;
    /// <summary>
    /// Alcance del hacha a un árbol en pie (§5.10): del pecho al borde del
    /// tronco, de costado.
    /// </summary>
    public const double TreeReach = 1.0;
    /// <summary>Lo más bajo y lo más alto que corta el hacha (u sobre la base).</summary>
    public const double CutMin = 0.05;
    /// <summary>Lo más bajo y lo más alto que corta el hacha (u sobre la base).</summary>
    public const double CutMax = 0.5;
    /// <summary>
    /// Un golpe a más de esto (u) de las grietas abiertas abre otra ahí; más
    /// cerca, ensancha la que hay (`golpes_reales.md` §2).
    /// </summary>
    public const double NewNotchGap = 0.12;
    /// <summary>El sacudón de un tronco golpeado: dura [joltTime] s.</summary>
    public const double JoltTime = 0.28;
    /// <summary>Lo que dura el vaivén de un arbusto golpeado o sacudido (s, `recursos.md` §5.7.2).</summary>
    public const double BushTime = 1.0;

    /// <summary>
    /// Cuánto se inclina un arbusto a los [t] s: un resorte de 3 vueltas por
    /// segundo que llega a ~8° (0,14) y se apaga en 1 s.
    /// </summary>
    public static double BushSway(double t)
    {
        if (t < 0.0 || t >= BushTime)
        {
            return 0.0;
        }
        double left = 1.0 - t / BushTime;
        return 0.18 * System.Math.Sin(t * 6.0 * System.Math.PI) * System.Math.Exp(-2.5 * t) * left;
    }

    /// <summary>
    /// Golpes para derribar un árbol de tronco [radius] (§5.3): 4 a 8
    /// (chico 5, común 6, grande 8). Calibrado al grosor de los árboles de
    /// hoy (radio 0,1–0,22); antes eran 5–15 y 11 golpes sin aviso parecían
    /// «no se puede talar» (§5.10).
    /// </summary>
    public static long HitsToFell(double radius)
    {
        return D.Clamp(D.Round((4L + 25L * (radius - 0.07))), 4L, 8L);
    }

    /// <summary>
    /// Largo del tronco caído (§5.11.2): del corte [cut] al fin del fuste
    /// [stemTop] (sin copa); sin fuste conocido, hasta el alto [height].
    /// Nunca menos de 0,3 u.
    /// </summary>
    public static double FallenLength(double height, double stemTop, double cut)
    {
        double top = (stemTop > cut + 0.3) ? System.Math.Min(stemTop, height) : height;
        return System.Math.Max(0.3, top - cut);
    }

    /// <summary>
    /// Altura del corte de un árbol de alto [treeHeight] cuando la hoja le
    /// pegó a [y] u de su base (§5.13): entre [cutMin] (un poco sobre la
    /// raíz) y el menor de [cutMax] (lo que alcanza el viajero con el
    /// hacha) y el 40 % del árbol.
    /// </summary>
    public static double CutAt(double y, double treeHeight)
    {
        return D.Clamp((double)y, CutMin, System.Math.Max(CutMin, System.Math.Min(CutMax, treeHeight * 0.4)));
    }

    /// <summary>
    /// Cuánto se inclina el árbol en pie (rad) a los [t] s del golpe: el
    /// mismo vaivén, muy chico (la copa se mueve ~0,1 u; §5.18.3).
    /// </summary>
    public static double Shiver(double t)
    {
        return Jolt(t) * 0.09;
    }

    /// <summary>
    /// Cuánto se corre el tronco (en radios) a los [t] s del golpe: un
    /// empujón del 35 % que rebota y se apaga.
    /// </summary>
    public static double Jolt(double t)
    {
        if (t < 0L || t >= JoltTime)
        {
            return 0.0;
        }
        double k = t / JoltTime;
        return 0.35 * System.Math.Sin(k * 3L * System.Math.PI) * (1L - k) * (1L - k);
    }
}

/// <summary>Lo que apunta el hacha (§5.17.1).</summary>
public sealed partial class ChopAimKind : DartEnum
{
    public static readonly ChopAimKind Tree = new("tree", 0);
    public static readonly ChopAimKind Stump = new("stump", 1);
    public static readonly ChopAimKind Log = new("log", 2);
    public static readonly ChopAimKind Other = new("other", 3);

    public static readonly DartList<ChopAimKind> Values = DartList<ChopAimKind>.Unmodifiable(new ChopAimKind[] { Tree, Stump, Log, Other });

    private ChopAimKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Números del pico en las piedras del mundo (`recursos.md` §5.12).</summary>
public static partial class RockTuning
{
    /// <summary>
    /// Alcance extra del pico por cada u de ancho: la cara de una piedra
    /// está a 0,8–1,2 anchos de su eje (el aviso se mide al eje).
    /// </summary>
    public const double ReachExtra = 0.45;
    /// <summary>Hasta dónde llega la punta del pico, del centro del cuerpo (u, §5.21).</summary>
    public const double PickReach = 0.9;
    /// <summary>Etapas de lascas: una al 25, 50 y 75 % de los golpes.</summary>
    public const long Stages = 4;

    /// <summary>
    /// Golpes para partir una piedra de [width] u de ancho: 3 a 12 (una de
    /// 0,35 u: 4; de 1 u: 6; una enorme de 3,5 u: 12).
    /// </summary>
    public static long HitsToBreak(double width)
    {
        return D.Clamp(D.Round((3L + 2.5 * width)), 3L, 12L);
    }

    /// <summary>La etapa (0..3) con [damage] golpes de [need].</summary>
    public static long StageOf(double damage, long need)
    {
        return D.Clamp(D.Floor(((damage * Stages) / need)), 0L, Stages - 1);
    }
}

/// <summary>
/// Los golpes que lleva un tronco, un tocón o una piedra: cuánto daño,
/// desde qué lados y cuándo fue el último. Los árboles en pie llevan
/// además sus grietas (`TreeHits`).
/// </summary>
public partial class HitState
{
    public double Damage;
    /// <summary>
    /// Altura de la grieta de un árbol sobre la base (§5.13). Null: la de
    /// siempre (`ResourceNode.cutHeight`).
    /// </summary>
    public double? Height;
    /// <summary>Ángulo de cada golpe alrededor del tronco (rad).</summary>
    public readonly DartList<double> Sides;
    public double LastHit;

    public HitState(double damage = 0.0, DartList<double> sides = null, double lastHit = 0.0, double? height = default)
    {
        this.Damage = damage;
        this.LastHit = lastHit;
        this.Height = height;
        this.Sides = sides ?? new DartList<double>();
    }

    /// <summary>El lado promedio de los golpes (media circular).</summary>
    public virtual double Side
    {
        get
        {
            if (Sides.IsEmpty)
            {
                return 0.0;
            }
            double x = 0.0;
            double y = 0.0;
            foreach (double a in Sides)
            {
                x += System.Math.Cos(a);
                y += System.Math.Sin(a);
            }
            return System.Math.Atan2(y, x);
        }
    }

    /// <summary>Hondura de la muesca (0..1) para un total de [needed].</summary>
    public double Depth(long needed)
    {
        return D.Clamp((double)(Damage / needed), 0.0, 1.0);
    }

    /// <summary>La muesca ya se cerró (nadie la golpeó en [ChopTuning.notchHeal]).</summary>
    public bool Healed(double now)
    {
        return now - LastHit > ChopTuning.NotchHeal;
    }

    /// <summary>[heals]: false en una piedra (sus lascas no se curan, §5.12).</summary>
    public virtual void Hit(double angle, double amount, double now, bool heals = true, double? height = default)
    {
        if (heals && Healed(now))
        {
            Damage = 0.0;
            Sides.Clear();
        }
        Damage += amount;
        Sides.Add(angle);
        if (Sides.Length > 16)
        {
            Sides.RemoveAt(0L);
        }
        LastHit = now;
    }

    public virtual DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["d"] = Damage;
            l1_["l"] = Sides;
            l1_["t"] = LastHit;
            if (Height is { } t2_) l1_["y"] = t2_;
        });
    }

    public static HitState FromJson(DartMap<string, object> m)
    {
        return new HitState(damage: ((D.NumOrNull(m["d"])) is { } t3_ ? t3_ : default(double?)) ?? 0.0, sides: D.Build(new DartList<double>(), l4_ =>
        {
            foreach (var v in (D.AsList<object>(m["l"])) ?? new DartList<object>())
            {
                if (D.IsNum(v))
                {
                    l4_.Add(D.Num(v));
                }
            }
        }), lastHit: ((D.NumOrNull(m["t"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0, height: ((D.NumOrNull(m["y"])) is { } t6_ ? t6_ : default(double?)));
    }
}

/// <summary>
/// Cuánto sueltan las cosas (§5.4–5.7). [roll] es un número fijo por nodo
/// (0..1) para que todas las PCs den lo mismo.
/// </summary>
public static partial class Yields
{
    /// <summary>Qué parte del árbol queda en pie, chamuscada, al quemarse.</summary>
    public const double BurntStump = 0.3;
    /// <summary>Bayas al sacudir un arbusto que las tiene.</summary>
    public const long BerriesPerShake = 3;

    /// <summary>Troncos cortos que salen de un árbol de alto [height].</summary>
    public static long LogsFor(double height)
    {
        return D.Clamp(D.Round(((height / ChopTuning.LogLength) * 0.8)), 2L, 4L);
    }

    /// <summary>Madera de un tronco corto.</summary>
    public static long WoodPerLog(double roll)
    {
        return 4 + D.Clamp(D.Floor((roll * 3L)), 0L, 2L);
    }

    public static (long Leaves, long Resin, long Sticks) Crown(double roll, bool pine)
    {
        return (Leaves: 3 + D.Clamp(D.Floor((roll * 4L)), 0L, 3L), Resin: (pine && roll < 0.2) ? 1L : 0L, Sticks: 2 + D.Clamp(D.Floor((D.Mod((roll * 7L), 3L))), 0L, 2L));
    }

    /// <summary>Carbón de un árbol quemado (`fuego.md` §7.1): 2–4, más el grande.</summary>
    public static long Charcoal(double roll, double height)
    {
        return 2 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L) + ((height > 2.5) ? 1L : 0L);
    }

    public static (long Resin, long Wood) Stump(double roll, bool pine)
    {
        return (Resin: pine ? 1 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L) : 0L, Wood: 2L);
    }

    /// <summary>
    /// Al cortar un arbusto: palos 1–2 y hojas 2–3; el de rama seca
    /// (arrancado) palos 3–4 y hojas 0–1 (§5.7).
    /// </summary>
    public static (long Leaves, long Sticks) Bush(double roll, bool dry = false)
    {
        return dry ? (Leaves: D.Clamp(D.Floor((roll * 2L)), 0L, 1L), Sticks: 3 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L)) : (Leaves: 2 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L), Sticks: 1 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L));
    }

    /// <summary>Palos al sacudir un arbusto (§5.7): 1–2; el de rama seca 2–3.</summary>
    public static long ShakeSticks(double roll, bool dry = false)
    {
        return (dry ? 2L : 1L) + D.Clamp(D.Floor((roll * 2L)), 0L, 1L);
    }

    public static long Fiber(double roll)
    {
        return 1 + D.Clamp(D.Floor((roll * 2L)), 0L, 1L);
    }

    /// <summary>
    /// Lo que da una piedra de [width] u al partirse (§5.12), contando la
    /// piedra de cada lasca (3): 4–10 piedras; pedernal 1 de cada 3
    /// piedras de 1 u o más (2 en las enormes).
    /// </summary>
    public static (long Flint, long Stone) Rock(double width, double roll)
    {
        return (Flint: (width >= 1L && roll < ((double)1L / 3L)) ? ((width >= 1.8) ? 2L : 1L) : 0L, Stone: D.Clamp(D.Round((2L + 2.5 * width)), 4L, 10L));
    }

    /// <summary>1 de cada 4 guijarros es pedernal.</summary>
    public static bool IsFlint(double roll)
    {
        return roll < 0.25;
    }
}
public static partial class ChoppingLib
{

    /// <summary>
    /// Hacia dónde cae un árbol (`golpes_reales.md` §2): al lado más cortado,
    /// con ±10° que salen del id (los mismos en todas las PCs).
    /// </summary>
    public static double FallAngle(double cutSide, long nodeId)
    {
        double jitter = (double)((D.Mod((D.Shr((nodeId * 2654435761L), 7)), 2001)) - 1000) / 1000;
        return cutSide + ((jitter * 10L * System.Math.PI) / 180L);
    }

    /// <summary>
    /// Un número fijo 0..1 por id (para lo que debe salir igual en todas las
    /// PCs).
    /// </summary>
    public static double RollOf(long id, long salt = 0)
    {
        long h = (id ^ (salt * 0x9E3779B9L)) & 0x7FFFFFFFFFFFFFFFL;
        h = (h ^ (D.Shr(h, 33))) * 0x7f51afd7ed558ccdL;
        h = h ^ (D.Shr(h, 29));
        return (double)(h & 0xFFFFFF) / 0x1000000;
    }

    /// <summary>Lo que pasa al golpear un nodo con [kind]: cuántos golpes pide.</summary>
    public static long HitsFor(ResourceNode n)
    {
        return ((long)(n.Kind switch
        {
            var c7_ when c7_ == NodeKind.Tree => ChopTuning.HitsToFell(n.TrunkRadius * n.Scale),
            var c8_ when c8_ == NodeKind.Bush => ChopTuning.BushHits,
            var c9_ when c9_ == NodeKind.Rock => RockTuning.HitsToBreak(n.Scale),
            _ => 1L,
        }));
    }
}
