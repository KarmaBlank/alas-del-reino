// Traducido de features/villages/domain/village_progress.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>Estado de un encargo (`aldeas_y_liga.md` §7).</summary>
public sealed partial class QuestStatus : DartEnum
{
    public static readonly QuestStatus Offered = new("offered", 0);
    public static readonly QuestStatus Accepted = new("accepted", 1);
    public static readonly QuestStatus Done = new("done", 2);

    public static readonly DartList<QuestStatus> Values = DartList<QuestStatus>.Unmodifiable(new QuestStatus[] { Offered, Accepted, Done });

    private QuestStatus(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lo que un jugador hizo en aldeas y liga, por planeta (§12). JSON plano
/// para guardarlo y mandarlo por la sala del coop. Todo lo demás (aldeas,
/// gente, ofertas) sale de la semilla.
/// </summary>
public partial class VillageProgress
{
    /// <summary>Insignias (slot del maestro), consejo vencido (slot) y liga.</summary>
    public readonly DartSet<long> Badges = new DartSet<long>();
    public readonly DartSet<long> Council = new DartSet<long>();
    public bool LeagueWon = false;
    /// <summary>Amistad por aldeano (0–100).</summary>
    public readonly DartMap<string, long> Friendship = new DartMap<string, long>();
    /// <summary>Día del mundo en que se habló por última vez con cada aldeano.</summary>
    public readonly DartMap<string, long> TalkedDay = new DartMap<string, long>();
    /// <summary>Encargos aceptados o hechos, por id.</summary>
    public readonly DartMap<string, QuestStatus> Quests = new DartMap<string, QuestStatus>();
    /// <summary>Usos de cada oferta de trueque: id → (día, usos ese día).</summary>
    public readonly DartMap<string, (long, long)> Trades = new DartMap<string, (long, long)>();
    /// <summary>Piezas, recetas y melodías aprendidas (ids).</summary>
    public readonly DartSet<string> Learned = new DartSet<string>();
    /// <summary>
    /// Entrenadores vencidos: id → día del mundo (se pueden volver a retar
    /// al otro día).
    /// </summary>
    public readonly DartMap<string, long> TrainersBeaten = new DartMap<string, long>();
    /// <summary>Legendarios vistos y vencidos (número del Códice).</summary>
    public readonly DartSet<long> LegendSeen = new DartSet<long>();
    public readonly DartSet<long> LegendDefeated = new DartSet<long>();
    /// <summary>
    /// Arenas (id de la aldea) → último día del mundo en que se le ganó a
    /// su guardián (`carreras_tierra_agua.md` §6).
    /// </summary>
    public readonly DartMap<string, long> ArenaDay = new DartMap<string, long>();
    /// <summary>Asentamientos donde ya llegaste (id de la aldea, §14.5).</summary>
    public readonly DartSet<long> Visited = new DartSet<long>();
    /// <summary>Estelas leídas (`estela:&lt;aldea&gt;:&lt;k&gt;`, §14.3).</summary>
    public readonly DartSet<string> Lore = new DartSet<string>();
    /// <summary>Aldeanos cuya misión para mudarse aceptaste (id, §15.2).</summary>
    public readonly DartSet<string> RecruitMissions = new DartSet<string>();

    public VillageProgress()
    {
    }

    public static VillageProgress FromJson(DartMap<string, object> j)
    {
        var p = new VillageProgress();
        IEnumerable<long> ints(object v)
        {
            return D.WhereNum(((D.IsList(v)) ? D.AsList<object>(v) : new DartList<object>())).Map((double n) => D.ToInt(n));
        }
        DartMap<string, long> intMap(object v)
        {
            return D.Build(new DartMap<string, long>(), l1_ =>
            {
                if (D.IsMap(v))
                {
                    foreach (var e in D.AsMap<object, object>(v).Entries)
                    {
                        if (D.IsNum(e.Value))
                        {
                            l1_[$"{D.S(e.Key)}"] = D.ToInt((D.Num(e.Value)));
                        }
                    }
                }
            });
        }
        p.Badges.AddAll(ints(j["insignias"]));
        p.Council.AddAll(ints(j["consejo"]));
        p.LeagueWon = D.Eq(j["liga"], true);
        p.Friendship.AddAll(intMap(j["amistad"]));
        p.TalkedDay.AddAll(intMap(j["charla"]));
        var q = j["encargos"];
        if (D.IsMap(q))
        {
            foreach (var e in D.AsMap<object, object>(q).Entries)
            {
                var s = QuestStatus.Values.Where((QuestStatus v) => D.Eq(v.EnumName, e.Value));
                if (s.IsNotEmpty)
                {
                    p.Quests[$"{D.S(e.Key)}"] = ((QuestStatus)(object)s.First);
                }
            }
        }
        var t = j["trueque"];
        if (D.IsMap(t))
        {
            foreach (var e in D.AsMap<object, object>(t).Entries)
            {
                var v = e.Value;
                if ((D.IsList(v)) && (D.AsList<object>(v).Length == 2) && (D.IsNum(D.AsList<object>(v)[0])) && (D.IsNum(D.AsList<object>(v)[1])))
                {
                    p.Trades[$"{D.S(e.Key)}"] = (D.ToInt((D.Num(D.AsList<object>(v)[0]))), D.ToInt((D.Num(D.AsList<object>(v)[1]))));
                }
            }
        }
        p.Learned.AddAll(D.Build(new DartList<string>(), l2_ =>
        {
            foreach (var x in ((D.AsList<object>(j["aprendido"])) ?? new DartList<object>()))
            {
                l2_.Add($"{D.S(x)}");
            }
        }));
        p.TrainersBeaten.AddAll(intMap(j["entrenadores"]));
        p.LegendSeen.AddAll(ints(j["vistos"]));
        p.LegendDefeated.AddAll(ints(j["vencidos"]));
        p.ArenaDay.AddAll(intMap(j["arenas"]));
        p.Visited.AddAll(ints(j["visitados"]));
        p.RecruitMissions.AddAll(D.Build(new DartList<string>(), l3_ =>
        {
            foreach (var x in ((D.AsList<object>(j["reclutas"])) ?? new DartList<object>()))
            {
                l3_.Add($"{D.S(x)}");
            }
        }));
        p.Lore.AddAll(D.Build(new DartList<string>(), l4_ =>
        {
            foreach (var x in ((D.AsList<object>(j["cronica"])) ?? new DartList<object>()))
            {
                l4_.Add($"{D.S(x)}");
            }
        }));
        return p;
    }

    public long FriendOf(string villager)
    {
        return Friendship.Get(villager) ?? 0;
    }

    public void AddFriend(string villager, long amount)
    {
        Friendship[villager] = D.Clamp((FriendOf(villager) + amount), 0L, 100L);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "insignias", D.Also(Badges.ToList(), o5_ => { o5_.Sort(); }) },
            { "consejo", D.Also(Council.ToList(), o6_ => { o6_.Sort(); }) },
            { "liga", LeagueWon },
            { "amistad", Friendship },
            { "charla", TalkedDay },
            { "encargos", D.Build(new DartMap<string, string>(), l7_ =>
            {
                foreach (var e in Quests.Entries)
                {
                    l7_[((string)(object)e.Key)] = ((QuestStatus)(object)e.Value).EnumName;
                }
            }) },
            { "trueque", D.Build(new DartMap<string, DartList<long>>(), l8_ =>
            {
                foreach (var e in Trades.Entries)
                {
                    l8_[((string)(object)e.Key)] = DartList<long>.Of(new long[]
                    {
                        (((long, long))(object)e.Value).Item1,
                        (((long, long))(object)e.Value).Item2,
                    });
                }
            }) },
            { "aprendido", D.Also(Learned.ToList(), o9_ => { o9_.Sort(); }) },
            { "entrenadores", TrainersBeaten },
            { "vistos", D.Also(LegendSeen.ToList(), o10_ => { o10_.Sort(); }) },
            { "vencidos", D.Also(LegendDefeated.ToList(), o11_ => { o11_.Sort(); }) },
            { "arenas", ArenaDay },
            { "visitados", D.Also(Visited.ToList(), o12_ => { o12_.Sort(); }) },
            { "cronica", D.Also(Lore.ToList(), o13_ => { o13_.Sort(); }) },
            { "reclutas", D.Also(RecruitMissions.ToList(), o14_ => { o14_.Sort(); }) },
        };
    }
}
