#nullable disable
using System.Collections.Generic;
using M = System.Math;
namespace Worldloom.Features.Villages.Domain;

/// <summary>Algo que le falta a un pueblo y quién lo pide (`vida_y_economia.md` §13.4).</summary>
public sealed record TownNeed(Good What, int Worker, string Item, long Count, string Reward, long RewardCount, long Cents);

/// <summary>Lo que falta, lo que vale cada cosa y lo que dice la gente: siempre de un hecho.</summary>
public static class TownNeeds
{
    public const string Ore = "mena_cobre";

    /// <summary>A qué bien del almacén va un objeto; null: a ninguno.</summary>
    public static Good? GoodOf(string item) => item switch
    {
        Items.Madera or Items.Palo => Good.Wood,
        Items.Piedra or Items.Pedernal => Good.Stone,
        Ore or "mena_hierro" or "lingote_cobre" or "lingote_hierro" => Good.Metal,
        Items.Fibra or FarmItems.Lana or Items.Cuerda => Good.Cloth,
        Items.Carne or Items.Huevo or Items.Baya => Good.Food,
        _ => HarvestBarter.Crops.Contains(item) || HarvestBarter.Fish.Contains(item) ? Good.Food : null,
    };

    static string ItemOf(TownLife t, Good g, long since) => g switch
    {
        Good.Food => Pick(t.Town.Coast ? HarvestBarter.Fish : Roots, t, since),
        Good.Wood => Items.Madera, Good.Stone => Items.Piedra, Good.Cloth => Items.Fibra, _ => Ore,
    };
    static readonly DartList<string> Roots = DartList<string>.Of([Items.Baya, Items.Baya, Items.Carne, .. HarvestBarter.Crops]);
    static string Pick(DartList<string> l, TownLife t, long since) => l[(long)(TownLife.Roll(t.Town.Seed, t.Town.Id, since, 91) * l.Length)];

    /// <summary>Lo que se le da a quien ayuda: de lo que aquí sobra.</summary>
    static (string, long) Thanks(TownLife t, long day, Good lacks, long since)
    {
        int best = -1; double most = 0.5;
        for (int g = 0; g < TownState.Goods; g++) if (g != (int)lacks && t.Level((Good)g, day) > most) (best, most) = (g, t.Level((Good)g, day));
        double r = TownLife.Roll(t.Town.Seed, t.Town.Id, since, 92);
        return best < 0 || r < 0.3 ? ("cristal", 1) : (Good)best switch
        {
            Good.Food => (HarvestBarter.RareSeeds[(long)(r * HarvestBarter.RareSeeds.Length)], 1),
            Good.Wood => (Items.Resina, 3), Good.Stone => ("cristal", 2), Good.Cloth => (Items.Cuerda, 4),
            _ => ("lingote_cobre", 2),
        };
    }

    /// <summary>Lo que falta hoy, de lo peor a lo menos grave.</summary>
    public static List<TownNeed> Of(TownLife t, long day)
    {
        var s = t.Dawn(day);
        var all = new List<TownNeed>();
        if (s.Crafts.Length == 0) return all;
        var taken = new HashSet<int>();
        for (int g = 0; g < TownState.Goods; g++)
        {
            var good = (Good)g;
            if (!t.Lacks(good, day)) continue;
            // Las herramientas las pide el herrero, si lo que le falta no es ya otro pedido.
            if (good == Good.Tools && (t.Lacks(Good.Metal, day) || t.Lacks(Good.Wood, day)) && System.Array.IndexOf(s.Crafts, Craft.Smith) >= 0) continue;
            long since = day - s.Lacking[g];
            double want = t.Full(good) * 0.7 - t.Has(good, day);
            // Quien lo sufre: el herrero si es metal; si no, uno cualquiera, siempre el mismo.
            int who = good is Good.Metal or Good.Tools ? System.Array.IndexOf(s.Crafts, Craft.Smith) : -1;
            if (who < 0) who = (int)(TownLife.Roll(t.Town.Seed, t.Town.Id, since, 93 + g) * s.Crafts.Length);
            for (int n = 0; n < s.Crafts.Length && !taken.Add(who); n++) who = (who + 1) % s.Crafts.Length;
            var (item, pay) = (ItemOf(t, good, since), Thanks(t, day, good, since));
            long count = (long)M.Clamp(M.Ceiling(t.Full(good) * 0.15), 4, 12);
            if (item == Ore) count = M.Min(count, 6);
            all.Add(new(good, who, item, count, pay.Item1, pay.Item2, (long)M.Ceiling(want * 100)));
        }
        return all;
    }

    /// <summary>Un trueque al precio de aquí (§13.4): lo que falta vale más.</summary>
    public static (TradeOffer Offer, string Note) Price(TradeOffer o, TownLife t, long day)
    {
        if (t is null) return (o, null);
        var (give, get) = (GoodOf(o.Give), GoodOf(o.Get));
        double wg = give is { } a ? t.Worth(a, day) : 1, wt = get is { } b ? t.Worth(b, day) : 1;
        long n = (long)M.Max(1, M.Round(o.GiveCount * M.Clamp(wt / wg, 0.5, 2)));
        string note = give is { } x && t.Lacks(x, day) && x != Good.Tools ? $"aquí falta {Name(x)}" : get is { } y && t.Spare(y, day) ? $"aquí sobra {Name(y)}" : null;
        return (new TradeOffer(o.Id, o.Give, n, o.Get, o.GetCount), note);
    }

    public static string Name(Good g) => g switch { Good.Food => "comida", Good.Wood => "madera", Good.Stone => "piedra", Good.Metal => "metal", Good.Cloth => "tela", _ => "herramientas" };
    public static string Label(Craft c) => c switch { Craft.Farmer => "siembra", Craft.Fisher => "pesca", Craft.Logger => "tala", Craft.Mason => "corta piedra", Craft.Miner => "saca metal", Craft.Weaver => "teje", _ => "forja" };
    static string Did(Craft c) => c switch { Craft.Farmer => "sembraba", Craft.Fisher => "pescaba", Craft.Logger => "talaba", Craft.Mason => "cortaba piedra", Craft.Miner => "sacaba metal", Craft.Weaver => "tejía", _ => "forjaba" };
    static string Do(Craft c) => c switch { Craft.Farmer => "siembro", Craft.Fisher => "pesco", Craft.Logger => "talo", Craft.Mason => "corto piedra", Craft.Miner => "saco metal", Craft.Weaver => "tejo", _ => "forjo" };

    /// <summary>Por qué lo pide, en su voz.</summary>
    public static string Ask(TownNeed n, TownState s, Temper temper)
    {
        string why = n.What switch
        {
            Good.Food => s.Now == TownEvent.BadHarvest ? "La cosecha salió mala y ya casi no queda comida." : "Queda poca comida en el almacén.",
            Good.Wood => Recent(s, TownEvent.Storm) ? "La tormenta se llevó techos y no queda madera." : "Nos quedamos sin madera.",
            Good.Stone => Recent(s, TownEvent.Storm) ? "Hay muros caídos y no queda piedra." : "No queda piedra para arreglar nada.",
            Good.Metal => s.Now == TownEvent.DryMine ? "De la mina no sale nada. La fragua está apagada." : "Sin metal no puedo encender la fragua.",
            Good.Cloth => "No hay con qué tejer y refresca de noche.",
            _ => "Las herramientas se rompieron y sin ellas todo va lento.",
        };
        return (temper == Temper.Grumpy ? "Mal momento. " : temper == Temper.Shy ? "Eh… " : temper == Temper.Curious ? "¿Vienes de lejos? " : "") + why;
    }

    static bool Recent(TownState s, TownEvent e) => s.Facts.Exists(f => f.Event == e);

    /// <summary>Lo que se cuenta hoy en el pueblo; [worker]: quién habla, entre los que tienen oficio (−1: otro).</summary>
    public static List<string> Talk(TownLife t, long day, int worker, System.Func<int, string> name)
    {
        var s = t.Dawn(day);
        var o = new List<string>();
        for (int n = s.Facts.Count - 1; n >= 0; n--)
        {
            var f = s.Facts[n];
            if (f.Switched >= 0) o.Add(f.Switched == worker ? $"Antes {Did(f.From)}. Ahora {Do(f.To)}, que hace más falta." : $"{name(f.Switched)} dejó lo suyo y ahora {Label(f.To)}.");
            else if (f.Brought is { } g) o.Add(day - f.Day < 4 ? $"Volvieron del otro pueblo con {Name(g)}." : null);
            else o.Add(f.Event switch
            {
                TownEvent.BadHarvest => s.Now == f.Event ? "La cosecha salió mala este año." : "Ya pasó lo peor de la mala cosecha.",
                TownEvent.Storm => "La tormenta se llevó medio techo.",
                TownEvent.BrokenTools => "Se rompieron casi todas las herramientas.",
                TownEvent.DryMine => s.Now == f.Event ? "La mina no da nada hace días." : "¡La mina volvió a dar!",
                TownEvent.BigCatch => "¡Nunca vi tantos peces juntos!",
                _ => day == f.Day ? "¡Hoy hay fiesta!" : "Todavía me duelen los pies de bailar.",
            });
        }
        foreach (var n in t.Notes)
            if (n.Mine && n.Cents > 0 && day - n.Day is >= 0 and < 6) o.Add(n.What switch
            {
                Good.Food => "Gracias a ti esta semana comemos todos.", Good.Wood => "Con la madera que trajiste ya hay techos.", Good.Stone => "El muro que ves es de tu piedra.",
                Good.Metal => "La fragua arde otra vez, gracias a ti.", Good.Cloth => "Con lo que trajiste ya hay abrigo.", _ => "Con herramientas buenas se trabaja distinto. Gracias.",
            });
        if (worker >= 0 && worker < s.Crafts.Length && !t.CanWork(s.Crafts[worker], day)) o.Add("Hoy no hay con qué trabajar.");
        for (int g = 0; g < TownState.Goods; g++)
        {
            if (t.Lacks((Good)g, day)) o.Add($"Falta {Name((Good)g)}. Se nota, ¿no?".Replace("Falta herramientas", "Faltan herramientas"));
            else if (t.Level((Good)g, day) > 2) o.Add((Good)g == Good.Tools ? "Sobran herramientas." : $"Este año sobra {Name((Good)g)}.");
        }
        o.RemoveAll(x => x is null);
        return o;
    }
}
