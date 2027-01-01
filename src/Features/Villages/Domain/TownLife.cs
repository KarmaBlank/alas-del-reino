#nullable disable
using System.Collections.Generic;
using M = System.Math;
namespace Worldloom.Features.Villages.Domain;

/// <summary>Lo que un pueblo guarda y gasta (`vida_y_economia.md` §13.1).</summary>
public enum Good { Food, Wood, Stone, Metal, Cloth, Tools }

/// <summary>El oficio de un vecino.</summary>
public enum Craft { Farmer, Fisher, Logger, Mason, Miner, Weaver, Smith }

/// <summary>Cosas que pasan.</summary>
public enum TownEvent { None, BadHarvest, Storm, BrokenTools, DryMine, BigCatch, Feast }

/// <summary>Lo que hay que saber de un pueblo para llevarle la cuenta.</summary>
public sealed record TownBrief(long Id, long Seed, int People, int Workers, FolkHome Home, bool Coast)
{
    public static TownBrief Of(Village v, FolkRoster roster, long seed)
    {
        int n = 0;
        foreach (var p in v.People) if (Works(p)) n++;
        var home = roster[v.Folk].Home;
        return new(v.Id, seed, (int)v.People.Length, n, home, home == FolkHome.Coast);
    }

    /// <summary>Si tiene oficio de vecino (ni comerciante, ni sabio, ni sereno).</summary>
    public static bool Works(Villager p) => p.Role == VillagerRole.Neighbor && !p.Night;
}

/// <summary>Un renglón de la libreta: lo que un jugador dio (+) o se llevó (−), en centésimos.</summary>
public readonly record struct TownNote(long Town, long Day, Good What, long Cents, long Nonce, bool Mine);

/// <summary>Algo que pasó y se cuenta.</summary>
public readonly record struct TownFact(long Day, TownEvent Event, int Switched, Craft From, Craft To, Good? Brought);

/// <summary>Cómo amanece un pueblo.</summary>
public sealed class TownState
{
    public const int Goods = 6;
    public long Day;
    public readonly double[] Stock = new double[Goods];
    public Craft[] Crafts;
    /// <summary>Días seguidos que falta cada cosa.</summary>
    public readonly int[] Lacking = new int[Goods];
    public TownEvent Now;
    public long Until, Switched = -99;
    public readonly List<TownFact> Facts = [];
}

/// <summary>
/// El almacén, los oficios y lo que pasa (`vida_y_economia.md` §13): función de la
/// semilla, el día y la libreta. Sin azar ni orden de llegada, para el coop.
/// </summary>
public sealed class TownLife
{
    /// <summary>Con menos de esto (de lleno) falta; con más, sobra; y el tope.</summary>
    public const double Short = 0.25, Plenty = 1.5, Cap = 2.5;
    static readonly double[] _each = [1.0, 0.4, 0.25, 0, 0.15, 0.08], _days = [8, 10, 10, 10, 10, 10], _makes = [4, 3, 3, 2, 1.5, 1];

    public readonly TownBrief Town;
    readonly List<TownNote> _notes = [];
    TownState _dawn;

    public TownLife(TownBrief town) => Town = town;

    public static Good MadeBy(Craft c) => c switch { Craft.Farmer or Craft.Fisher => Good.Food, Craft.Logger => Good.Wood, Craft.Mason => Good.Stone, Craft.Miner => Good.Metal, Craft.Weaver => Good.Cloth, _ => Good.Tools };

    double Use(Good g) => g == Good.Metal ? 0.7 : _each[(int)g] * Town.People;

    /// <summary>Cuánto es «lleno».</summary>
    public double Full(Good g) => M.Max(4, Use(g) * _days[(int)g]);

    /// <summary>El vecino hace lo de su tierra mejor que otro.</summary>
    double Knack(Craft c)
    {
        var h = Town.Home;
        if (h == FolkHome.Mountains && c is (Craft.Miner or Craft.Mason)) return 1.4;
        if (h == FolkHome.Forest && c is (Craft.Logger or Craft.Weaver)) return 1.3;
        if (h == FolkHome.Coast && c == Craft.Fisher) return 1.3;
        if (h == FolkHome.Plains && c == Craft.Farmer) return 1.2;
        return h == FolkHome.Peaks && c == Craft.Farmer ? 0.85 : 1;
    }

    Craft Maker(Good g, int nth) => g switch
    {
        Good.Food => Town.Coast && nth % 3 != 2 ? Craft.Fisher : Craft.Farmer,
        Good.Wood => Craft.Logger, Good.Stone => Craft.Mason, Good.Metal => Craft.Miner, Good.Cloth => Craft.Weaver, _ => Craft.Smith,
    };

    /// <summary>Azar fijo de [0, 1): el mismo para el mismo pueblo, día y asunto.</summary>
    public static double Roll(long seed, long town, long day, long salt)
    {
        ulong z = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)town * 0xBF58476D1CE4E5B9UL + (ulong)day * 0x94D049BB133111EBUL + (ulong)salt * 0xD6E8FEB86659FD93UL);
        z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL); z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
        return ((z ^ (z >> 31)) >> 11) * (1.0 / (1UL << 53));
    }
    double Roll(long day, long salt) => Roll(Town.Seed, Town.Id, day, salt);

    TownState First()
    {
        var s = new TownState { Day = 0, Crafts = new Craft[Town.Workers] };
        var made = new double[TownState.Goods];
        var count = new int[TownState.Goods];
        for (int i = 0; i < Town.Workers; i++)
        {
            // El próximo hace lo que peor está cubierto; la comida primero.
            int worst = 0; double least = double.MaxValue;
            for (int g = 0; g < TownState.Goods; g++)
            {
                double use = Use((Good)g);
                if (g == (int)Good.Metal && count[(int)Good.Tools] == 0) continue;
                double covered = made[g] / use * (g == 0 ? 0.75 : 1) + (g == 0 ? 0 : 0.02 * g);
                if (covered < least) (worst, least) = (g, covered);
            }
            var c = Maker((Good)worst, count[worst]);
            s.Crafts[i] = c;
            count[worst]++;
            made[worst] += _makes[worst] * Knack(c);
        }
        for (int g = 0; g < TownState.Goods; g++) s.Stock[g] = Full((Good)g) * (0.35 + 0.9 * Roll(-1, g));
        return s;
    }

    public void Note(TownNote n)
    {
        if (_notes.Exists(o => o.Nonce == n.Nonce && o.Day == n.Day)) return;
        _notes.Add(n);
        // Algo de un día que ya pasó: se vuelve a contar desde el principio.
        if (_dawn is not null && n.Day < _dawn.Day) _dawn = null;
    }

    public IReadOnlyList<TownNote> Notes => _notes;

    /// <summary>Cómo amaneció el día [day].</summary>
    public TownState Dawn(long day)
    {
        day = M.Max(0, day);
        if (_dawn is null || _dawn.Day > day) _dawn = First();
        while (_dawn.Day < day) Step(_dawn);
        return _dawn;
    }

    /// <summary>Lo que hay ahora: lo del amanecer más lo de la libreta de hoy.</summary>
    public double Has(Good g, long day) => M.Clamp(Dawn(day).Stock[(int)g] + Written(day, g), 0, Full(g) * Cap);
    /// <summary>Qué tan lleno está, de 0 a [Cap].</summary>
    public double Level(Good g, long day) => Has(g, day) / Full(g);
    public bool Lacks(Good g, long day) => Level(g, day) < Short && (g != Good.Metal || Smiths(day));
    public bool Spare(Good g, long day) => Level(g, day) > Plenty;
    bool Smiths(long day) => System.Array.IndexOf(Dawn(day).Crafts, Craft.Smith) >= 0;

    double Written(long day, Good g)
    {
        long sum = 0;
        foreach (var n in _notes) if (n.Day == day && n.What == g) sum += n.Cents;
        return sum / 100.0;
    }

    /// <summary>Si ese oficio tiene hoy con qué trabajar.</summary>
    public bool CanWork(Craft c, long day)
    {
        var s = Dawn(day);
        if (c == Craft.Miner && s.Now == TownEvent.DryMine && day < s.Until) return false;
        return c != Craft.Smith || Has(Good.Metal, day) >= 0.5 && Has(Good.Wood, day) >= 0.5;
    }

    /// <summary>El precio de algo aquí: 0,5 si sobra, 1 normal, 2 si falta.</summary>
    public double Worth(Good g, long day)
    {
        double l = Level(g, day);
        return l < 1 ? 1 + M.Min(1, (1 - l) / (1 - Short)) * 1.0 : 1 - M.Min(1, (l - 1) / (Plenty - 1)) * 0.5;
    }

    void Step(TownState s)
    {
        long day = s.Day;
        for (int g = 0; g < TownState.Goods; g++) s.Stock[g] = M.Clamp(s.Stock[g] + Written(day, (Good)g), 0, Full((Good)g) * Cap);
        if (day >= s.Until) s.Now = TownEvent.None;
        bool tools = s.Stock[(int)Good.Tools] > 0.5;
        double pace = tools ? 1 : 0.5;
        foreach (var c in s.Crafts)
        {
            int g = (int)MadeBy(c);
            double make = _makes[g] * Knack(c) * pace * (0.85 + 0.3 * Roll(day, 40 + g));
            if (c == Craft.Farmer && s.Now == TownEvent.BadHarvest) make *= 0.25;
            if (c == Craft.Fisher && s.Now == TownEvent.BigCatch) make *= 2;
            if (c == Craft.Miner && s.Now == TownEvent.DryMine) make = 0;
            // Con el almacén lleno se trabaja con calma.
            double level = s.Stock[g] / Full((Good)g);
            if (level > 1) make *= M.Max(0.15, 1 - (level - 1) * 0.6);
            if (c == Craft.Smith)
            {
                double able = M.Min(M.Min(1, s.Stock[(int)Good.Metal] / 0.7), s.Stock[(int)Good.Wood] / 0.5);
                make *= able;
                s.Stock[(int)Good.Metal] -= 0.7 * able * M.Min(1, make);
                s.Stock[(int)Good.Wood] -= 0.5 * able * M.Min(1, make);
            }
            s.Stock[g] += make;
        }
        for (int g = 0; g < TownState.Goods; g++)
            if (g != (int)Good.Metal) s.Stock[g] -= Use((Good)g) * (g == 0 && s.Now == TownEvent.Feast ? 2 : 1);

        day = ++s.Day;
        Happen(s, day);
        if (D.Mod(day + Town.Id, 5) == 0) Trip(s, day);
        for (int g = 0; g < TownState.Goods; g++)
        {
            s.Stock[g] = M.Clamp(s.Stock[g], 0, Full((Good)g) * Cap);
            bool lacks = s.Stock[g] < Full((Good)g) * Short && (g != (int)Good.Metal || System.Array.IndexOf(s.Crafts, Craft.Smith) >= 0);
            s.Lacking[g] = lacks ? s.Lacking[g] + 1 : 0;
        }
        Switch(s, day);
        while (s.Facts.Count > 0 && s.Facts[0].Day < day - 8) s.Facts.RemoveAt(0);
    }

    void Happen(TownState s, long day)
    {
        if (s.Now != TownEvent.None || Roll(day, 1) > 0.125) return;
        var e = (TownEvent)(1 + (int)(Roll(day, 2) * 6));
        if (e == TownEvent.BadHarvest && System.Array.IndexOf(s.Crafts, Craft.Farmer) < 0) e = TownEvent.Storm;
        if (e == TownEvent.BigCatch && System.Array.IndexOf(s.Crafts, Craft.Fisher) < 0) e = TownEvent.Storm;
        if (e == TownEvent.DryMine && System.Array.IndexOf(s.Crafts, Craft.Miner) < 0) e = TownEvent.BrokenTools;
        s.Now = e;
        s.Until = day + e switch { TownEvent.BadHarvest => 5, TownEvent.DryMine => 6, TownEvent.BigCatch => 3, TownEvent.Feast => 1, _ => 2 };
        if (e == TownEvent.Storm)
        {
            s.Stock[(int)Good.Wood] -= Full(Good.Wood) * (0.4 + 0.4 * Roll(day, 3));
            s.Stock[(int)Good.Stone] -= Full(Good.Stone) * 0.3;
            s.Stock[(int)Good.Cloth] -= Full(Good.Cloth) * 0.5 * Roll(day, 4);
        }
        if (e == TownEvent.BrokenTools) s.Stock[(int)Good.Tools] -= Full(Good.Tools) * (0.5 + 0.4 * Roll(day, 3));
        s.Facts.Add(new(day, e, -1, default, default, null));
    }

    /// <summary>Alguien fue a cambiar a otro pueblo: trae de lo que falta y deja de lo que sobra.</summary>
    void Trip(TownState s, long day)
    {
        for (int n = 0; n < 3; n++)
        {
            int worst = -1; double least = 0.4;
            for (int g = 0; g < TownState.Goods; g++) { double l = M.Max(0, s.Stock[g] / Full((Good)g)) - (g == 0 ? 0.1 : 0); if (l < least) (worst, least) = (g, l); }
            if (worst < 0) return;
            s.Stock[worst] = Full((Good)worst) * M.Max(0.45, least + 0.3);
            int most = 0; double top = 0;
            for (int g = 0; g < TownState.Goods; g++) { double l = s.Stock[g] / Full((Good)g); if (l > top) (most, top) = (g, l); }
            if (top > 1) s.Stock[most] -= Full((Good)most) * 0.2;
            if (n == 0) s.Facts.Add(new(day, TownEvent.None, -1, default, default, (Good)worst));
        }
    }

    void Switch(TownState s, long day)
    {
        if (day - s.Switched < 6) return;
        for (int g = 0; g < TownState.Goods; g++)
        {
            if (s.Lacking[g] < 4) continue;
            // Deja su oficio quien hace lo que más sobra, si no es el único que da de comer.
            int who = -1; double most = 0.6;
            int fed = 0;
            foreach (var c in s.Crafts) if (MadeBy(c) == Good.Food) fed++;
            for (int i = 0; i < s.Crafts.Length; i++)
            {
                var own = MadeBy(s.Crafts[i]);
                if ((int)own == g || own == Good.Food && fed < 2) continue;
                double l = s.Stock[(int)own] / Full(own) + 0.01 * Roll(day, 70 + i);
                if (l > most) (who, most) = (i, l);
            }
            if (who < 0) continue;
            var to = Maker((Good)g, (int)day);
            s.Facts.Add(new(day, TownEvent.None, who, s.Crafts[who], to, null));
            s.Crafts[who] = to;
            (s.Switched, s.Lacking[g]) = (day, 0);
            return;
        }
    }
}
