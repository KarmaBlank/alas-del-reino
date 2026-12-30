// Traducido de features/inventory/domain/loot_feed.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>Un aviso de botín (`recursos.md` §8.2): «+N Nombre» y el total.</summary>
public partial class LootEntry
{
    public readonly string Id;
    public long Amount;
    public long Total;
    /// <summary>Cuándo nació y cuándo se le sumó algo por última vez.</summary>
    public readonly double Born;
    public double Bumped;
    /// <summary>Cuándo empezó a irse (-1: todavía no) y cuánto tarda.</summary>
    public double Leaving = -1.0;
    /// <summary>Cuándo empezó a irse (-1: todavía no) y cuánto tarda.</summary>
    public double OutTime = LootFeed.FadeOut;

    public LootEntry(string id, long amount, long total, double born)
    {
        this.Id = id;
        this.Amount = amount;
        this.Total = total;
        this.Born = born;
        this.Bumped = born;
    }
}

/// <summary>
/// La pila de avisos de botín, abajo a la izquierda (§8.2). Dart puro:
/// el reloj lo da quien la usa.
/// </summary>
public partial class LootFeed
{
    public const long MaxShown = 5;
    public const double FadeIn = 0.25;
    public const double Hold = 3.0;
    public const double FadeOut = 0.4;
    public const double Evict = 0.2;
    public const double PulseTime = 0.3;
    /// <summary>De la más vieja (arriba) a la más nueva (abajo).</summary>
    public readonly DartList<LootEntry> Entries = new DartList<LootEntry>();

    /// <summary>Entró [n] de [id]; ahora llevas [total].</summary>
    public void Add(string id, long n, long total, double now)
    {
        if (n <= 0)
        {
            return;
        }
        foreach (var e in Entries)
        {
            if ((e.Id == id) && e.Leaving < 0L)
            {
                e.Amount += n;
                e.Total = total;
                e.Bumped = now;
                return;
            }
        }
        long active = Entries.Where((LootEntry e) => e.Leaving < 0L).Length;
        foreach (var e in Entries)
        {
            if (active < MaxShown)
            {
                break;
            }
            if (e.Leaving >= 0L)
            {
                continue;
            }
            e.Leaving = now;
            e.OutTime = Evict;
            active--;
        }
        Entries.Add(new LootEntry(id, n, total, now));
    }

    /// <summary>
    /// Avanza al tiempo [now]: los que cumplieron sus 3 s empiezan a irse
    /// y los que ya se fueron salen. true si queda algo que dibujar.
    /// </summary>
    public bool Step(double now)
    {
        foreach (var e in Entries)
        {
            if (e.Leaving < 0L && now - e.Bumped > FadeIn + Hold)
            {
                e.Leaving = now;
            }
        }
        Entries.RemoveWhere((LootEntry e) => e.Leaving >= 0L && now - e.Leaving >= e.OutTime);
        return Entries.IsNotEmpty;
    }

    /// <summary>Opacidad de [e] (0–1), con entrada y salida suaves.</summary>
    public static double Alpha(LootEntry e, double now)
    {
        double a = D.Clamp((double)((now - e.Born) / FadeIn), 0.0, 1.0);
        double b = (e.Leaving < 0L) ? 1.0 : 1L - D.Clamp((double)((now - e.Leaving) / e.OutTime), 0.0, 1.0);
        double t = a * b;
        return t * t * (3L - 2L * t);
    }

    /// <summary>Pulso al sumarse (0–1, se apaga en [pulseTime]).</summary>
    public static double Pulse(LootEntry e, double now)
    {
        if (e.Bumped == e.Born)
        {
            return 0.0;
        }
        return System.Math.Max(0.0, 1L - ((now - e.Bumped) / PulseTime));
    }
}
