// Traducido de features/villages/domain/village_rules.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Una oferta de trueque (`aldeas_y_liga.md` §7).</summary>
public partial class TradeOffer
{
    public readonly string Id;
    public readonly string Give;
    public readonly long GiveCount;
    public readonly string Get;
    public readonly long GetCount;

    public TradeOffer(string id, string give, long giveCount, string get, long getCount)
    {
        this.Id = id;
        this.Give = give;
        this.GiveCount = giveCount;
        this.Get = get;
        this.GetCount = getCount;
    }

    public string Label
    {
        get => ($"{Items.Of(Give).Name} ×{GiveCount} → " + $"{Items.Of(Get).Name} ×{GetCount}");
    }
}

/// <summary>
/// Las reglas de las aldeas: charla, amistad, trueque, enseñanzas y
/// encargos. Todo sobre [VillageProgress]; nada de motor.
/// </summary>
public partial class VillageRules
{
    /// <summary>Usos de cada oferta por día del mundo.</summary>
    public const long TradesPerDay = 3;
    /// <summary>Amistad que piden la segunda oferta y la enseñanza del sabio.</summary>
    public const long SecondOfferAt = 30;
    /// <summary>Amistad que piden la segunda oferta y la enseñanza del sabio.</summary>
    public const long TeachAt = 60;
    public const long TalkGain = 5;
    public const long TradeGain = 2;
    public const long QuestGain = 15;

    /// <summary>
    /// Las ofertas de un comerciante (la segunda y la tercera se abren con
    /// la amistad).
    /// </summary>
    public static DartList<TradeOffer> Offers(Villager trader, Village v)
    {
        var c = Culture.Of(v.Culture);
        return D.Build(new DartList<TradeOffer>(), l1_ =>
        {
            for (long i = 0; i < c.Trades.Length; i++)
            {
                l1_.Add(new TradeOffer($"{trader.Id}:t{i}", c.Trades[i].Item1, c.Trades[i].Item2, c.Trades[i].Item3, c.Trades[i].Item4));
            }
        });
    }

    /// <summary>Cuántas ofertas ve el jugador (1, o todas con amistad ≥ 30).</summary>
    public static long VisibleOffers(Villager trader, VillageProgress p)
    {
        return (p.FriendOf(trader.Id) >= SecondOfferAt) ? 3L : 1L;
    }

    /// <summary>Usos que quedan hoy de [o].</summary>
    public static long UsesLeft(TradeOffer o, VillageProgress p, long day)
    {
        (long, long)? t = p.Trades.Get(o.Id);
        if ((t is null) || (t.Value.Item1 != day))
        {
            return TradesPerDay;
        }
        return TradesPerDay - t.Value.Item2;
    }

    /// <summary>Por qué no se puede (o null si se puede).</summary>
    public static string TradeBlocked(TradeOffer o, VillageProgress p, Inventory inv, long day)
    {
        if (UsesLeft(o, p, day) <= 0)
        {
            return "Agotado por hoy";
        }
        if (inv.Count(o.Give) < o.GiveCount)
        {
            return ($"Te faltan {o.GiveCount - inv.Count(o.Give)} " + $"{DartString.ToLowerCase(Items.Of(o.Give).Name)}");
        }
        if (inv.RoomFor(o.Get) < o.GetCount)
        {
            return "No tienes lugar";
        }
        return null;
    }

    /// <summary>Hace el trueque; true si se hizo.</summary>
    public static bool Trade(TradeOffer o, Villager trader, VillageProgress p, Inventory inv, long day)
    {
        if (TradeBlocked(o, p, inv, day) is not null)
        {
            return false;
        }
        inv.Remove(o.Give, o.GiveCount);
        inv.Add(o.Get, o.GetCount);
        (long, long)? t = p.Trades.Get(o.Id);
        p.Trades[o.Id] = (day, ((t is null) || (t.Value.Item1 != day)) ? 1L : t.Value.Item2 + 1);
        p.AddFriend(trader.Id, TradeGain);
        return true;
    }

    /// <summary>
    /// Charla: una línea según el carácter, la hora y la amistad. La
    /// primera del día sube la amistad.
    /// </summary>
    public static string Talk(Villager who, Village v, VillageProgress p, long day, double hour)
    {
        if (p.TalkedDay.Get(who.Id) != day)
        {
            p.TalkedDay[who.Id] = day;
            p.AddFriend(who.Id, TalkGain);
        }
        long f = p.FriendOf(who.Id);
        bool late = hour >= 18L || hour < 6L;
        DartList<string> lines = ((DartList<string>)(who.Temper switch
        {
            var c2_ when c2_ == Temper.Kind => DartList<string>.Of(new string[]
            {
                $"Bienvenido a {v.Name}. ¿Ya comiste algo?",
                late ? "Qué linda noche en la plaza." : "Hoy el viento viene suave.",
                "Si necesitas algo, aquí estamos.",
            }),
            var c3_ when c3_ == Temper.Grumpy => DartList<string>.Of(new string[]
            {
                "Mmh. Otro viajero.",
                late ? "Ya es tarde para charlas." : "Hay mucho que hacer, ¿sabes?",
                "Está bien, está bien… no eres tan molesto.",
            }),
            var c4_ when c4_ == Temper.Curious => DartList<string>.Of(new string[]
            {
                "¿De dónde vienes? ¿Volaste hasta aquí?",
                "¿Has visto criaturas raras por el camino?",
                "Cuéntame más de tus viajes.",
            }),
            var c5_ when c5_ == Temper.Shy => DartList<string>.Of(new string[] { "…hola.", "…me gusta tu criatura.", "Gracias por volver a saludarme." }),
        }));
        return lines[(f >= 40) ? 2L : ((f >= 15) ? 1L : 0L)];
    }

    /// <summary>
    /// Lo que enseña un sabio (con amistad ≥ 60): sus piezas y recetas y,
    /// si hay, la melodía de un legendario cercano.
    /// </summary>
    public static DartList<string> Teachings(Village v, string melody = null)
    {
        return D.Build(new DartList<string>(), l6_ =>
        {
            l6_.AddAll(Culture.Of(v.Culture).Teachings);
            if (melody is { } t7_) l6_.Add(t7_);
        });
    }

    public static string TeachBlocked(Villager sage, VillageProgress p, string what)
    {
        if (p.Learned.Contains(what))
        {
            return "Ya lo aprendiste";
        }
        if (p.FriendOf(sage.Id) < TeachAt)
        {
            return $"Cuando tengas {System.Math.Ceiling(TeachAt / 20.0)} corazones";
        }
        return null;
    }

    public static bool Teach(Villager sage, VillageProgress p, string what)
    {
        if (TeachBlocked(sage, p, what) is not null)
        {
            return false;
        }
        p.Learned.Add(what);
        return true;
    }

    /// <summary>
    /// Estado del encargo de [who] (offered si no lo aceptó todavía).
    /// [quest]: otro encargo suyo (el de comida, `pesca_y_cocina.md` §6.6).
    /// </summary>
    public static global::Worldloom.Features.Villages.Domain.QuestStatus QuestStatus(Villager who, VillageProgress p, QuestDef quest = null)
    {
        var q = quest ?? who.Quest;
        if (q is null)
        {
            return global::Worldloom.Features.Villages.Domain.QuestStatus.Done;
        }
        return p.Quests[q.Id] ?? global::Worldloom.Features.Villages.Domain.QuestStatus.Offered;
    }

    public static string QuestText(QuestDef q, System.Func<long, string> speciesName = null)
    {
        if (!q.IsShow)
        {
            return $"Tráeme {q.Count} {DartString.ToLowerCase(Items.Of(q.Item).Name)}";
        }
        if (q.Species is not null)
        {
            return $"Quiero ver a {((speciesName is { } t8_ ? t8_(q.Species.Value) : default(string)) ?? $"#{D.S(q.Species)}")}";
        }
        foreach (var f in CreatureFamilyId.Values) if (f.EnumName == q.Family) return $"Quiero ver una de estas: {DartString.ToLowerCase(f.Label)}";
        return "Quiero ver una criatura";
    }

    public static void Accept(Villager who, VillageProgress p, QuestDef quest = null)
    {
        var q = quest ?? who.Quest;
        if ((q is null) || p.Quests.ContainsKey(q.Id))
        {
            return;
        }
        p.Quests[q.Id] = global::Worldloom.Features.Villages.Domain.QuestStatus.Accepted;
    }

    /// <summary>
    /// Entrega el encargo si se cumple. [companion]: (especie, familia) de
    /// la compañera que está afuera y cerca, o null. Devuelve el texto de
    /// la recompensa, o null si todavía no.
    /// </summary>
    public static string TurnIn(Villager who, VillageProgress p, Inventory inv, (long, string)? companion, QuestDef quest = null)
    {
        var q = quest ?? who.Quest;
        if ((q is null) || (p.Quests[q.Id] != global::Worldloom.Features.Villages.Domain.QuestStatus.Accepted))
        {
            return null;
        }
        if (q.IsShow)
        {
            if (companion is null)
            {
                return null;
            }
            bool ok = (q.Species is not null) ? companion.Value.Item1 == q.Species : companion.Value.Item2 == q.Family;
            if (!ok)
            {
                return null;
            }
        }
        else
        {
            if (inv.Count(q.Item) < q.Count)
            {
                return null;
            }
            inv.Remove(q.Item, q.Count);
        }
        if (inv.RoomFor(q.RewardItem) < q.RewardCount)
        {
            // Sin lugar: se devuelve lo entregado y no se cierra.
            if (!q.IsShow)
            {
                inv.Add(q.Item, q.Count);
            }
            return null;
        }
        inv.Add(q.RewardItem, q.RewardCount);
        p.Quests[q.Id] = global::Worldloom.Features.Villages.Domain.QuestStatus.Done;
        p.AddFriend(who.Id, QuestGain);
        var reward = $"{Items.Of(q.RewardItem).Name} ×{q.RewardCount}";
        return (q.Hint is null) ? reward : $"{reward}. {D.S(q.Hint)}";
    }
}
