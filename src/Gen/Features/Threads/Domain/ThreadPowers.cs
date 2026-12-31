// Traducido de features/threads/domain/thread_powers.dart.
#nullable disable
namespace Worldloom.Features.Threads.Domain;


/// <summary>Lo que se gana al despertar un santuario.</summary>
public sealed partial class ThreadGain : DartEnum
{
    public static readonly ThreadGain Glide = new("glide", 0);
    public static readonly ThreadGain Hook = new("hook", 1);
    public static readonly ThreadGain GlideUp = new("glideUp", 2);
    public static readonly ThreadGain HookUp = new("hookUp", 3);
    public static readonly ThreadGain Life = new("life", 4);
    public static readonly ThreadGain Travel = new("travel", 5);

    public static readonly DartList<ThreadGain> Values = DartList<ThreadGain>.Unmodifiable(new ThreadGain[] { Glide, Hook, GlideUp, HookUp, Life, Travel });

    private ThreadGain(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Los hilos del telar (`santuarios_y_mazmorras.md` §3): los poderes del
/// viajero salen de **cuántos santuarios despertó**, sin importar cuáles.
/// Así no hay nada nuevo que guardar y los mundos de antes ya los traen.
/// </summary>
public partial class ThreadPowers
{
    /// <summary>
    /// El orden: planear, el gancho y, de ahí, una mejora por santuario.
    /// Después de estos, cada uno da vida.
    /// </summary>
    public static readonly DartList<ThreadGain> Order = DartList<ThreadGain>.Unmodifiable(new ThreadGain[]
    {
        ThreadGain.Glide,
        ThreadGain.Hook,
        ThreadGain.GlideUp,
        ThreadGain.HookUp,
        ThreadGain.GlideUp,
        ThreadGain.HookUp,
        ThreadGain.HookUp,
    });
    /// <summary>Vida de más por cada santuario después de [order].</summary>
    public const double LifeStep = 10.0;
    /// <summary>Cuántos dan vida. Con el planeta entero (~850) la vida no tenía tope.</summary>
    public const long LifeShrines = 5;
    /// <summary>
    /// Con cuántos santuarios ya tienes todo tu poder: los demás son puntos
    /// de viaje (§2.1).
    /// </summary>
    public static readonly long Needed = Order.Length + LifeShrines;
    /// <summary>Todo lo que hay, para `--prueba`.</summary>
    public static readonly ThreadPowers Full = new ThreadPowers(Order.Length);
    public readonly long Shrines;

    public ThreadPowers(long shrines)
    {
        this.Shrines = shrines;
    }

    /// <summary>Lo que da el santuario número [n] (desde 1).</summary>
    public static ThreadGain GainOf(long n)
    {
        return (n <= Order.Length) ? Order[n - 1] : (n <= Needed) ? ThreadGain.Life : ThreadGain.Travel;
    }

    /// <summary>Lo que se dice al despertar el número [n].</summary>
    public static (string Detail, string Title) WordsOf(long n)
    {
        return (n == Needed) ? (Detail: ($"+{D.Round(LifeStep)} de vida. Desde ahora cada santuario es un " + "punto de viaje rápido gratis (Y)"), Title: "Alcanzaste tu máximo poder") : Words(GainOf(n));
    }

    public long _count(ThreadGain a, ThreadGain b)
    {
        return D.Build(new DartList<ThreadGain>(), l1_ =>
        {
            foreach (var g in Order.Take(Shrines))
            {
                if ((g == a) || (g == b))
                {
                    l1_.Add(g);
                }
            }
        }).Length;
    }

    /// <summary>Niveles, 0 (todavía no) en adelante.</summary>
    public long Glide
    {
        get => _count(ThreadGain.Glide, ThreadGain.GlideUp);
    }

    public long Hook
    {
        get => _count(ThreadGain.Hook, ThreadGain.HookUp);
    }

    public global::Worldloom.Features.Flight.Domain.GlideLevel GlideLevel
    {
        get => FootGlide.Level(Glide);
    }

    public global::Worldloom.Features.Flight.Domain.HookLevel HookLevel
    {
        get => GrappleTuning.Level(Hook);
    }

    public double BonusLife
    {
        get => LifeStep * D.Clamp((Shrines - Order.Length), 0L, LifeShrines);
    }

    /// <summary>Qué dice el juego al ganarlo: título y las teclas (o qué cambia).</summary>
    public static (string Detail, string Title) Words(ThreadGain g)
    {
        return (((string Detail, string Title))(g switch
        {
            var c2_ when c2_ == ThreadGain.Glide => (Detail: "En el aire, mantén Espacio. Suéltalo para dejarte caer", Title: "Hilo de Viento: ahora planeas"),
            var c3_ when c3_ == ThreadGain.Hook => (Detail: ("Mantén Q mirando una roca, un árbol o tu criatura. " + "Suéltalo para salir volando"), Title: "Hilo de Amarre: ahora tienes un gancho"),
            var c4_ when c4_ == ThreadGain.GlideUp => (Detail: "Bajas más lento y avanzas más rápido al planear", Title: "Tu tela creció"),
            var c5_ when c5_ == ThreadGain.HookUp => (Detail: "Llega más lejos y te jala más rápido", Title: "Tu gancho creció"),
            var c6_ when c6_ == ThreadGain.Life => (Detail: $"+{D.Round(LifeStep)} de vida", Title: "Eres más fuerte"),
            var c7_ when c7_ == ThreadGain.Travel => (Detail: "Llega gratis desde otro santuario o una fogata, con Y", Title: "Nuevo punto de viaje rápido"),
        }));
    }
}
