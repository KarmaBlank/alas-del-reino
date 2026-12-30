// Traducido de features/villages/domain/recruit.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Cómo se convenció a un aldeano de mudarse a tu base
/// (`aldeas_y_liga.md` §15).
/// </summary>
public sealed partial class RecruitWay : DartEnum
{
    public static readonly RecruitWay Friendship = new("friendship", 0);
    public static readonly RecruitWay Payment = new("payment", 1);
    public static readonly RecruitWay Mission = new("mission", 2);

    public static readonly DartList<RecruitWay> Values = DartList<RecruitWay>.Unmodifiable(new RecruitWay[] { Friendship, Payment, Mission });

    private RecruitWay(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Qué sabe fabricar en la base (§15.4); la granja decide en qué
/// estación trabaja cada oficio.
/// </summary>
public sealed partial class RecruitCraft : DartEnum
{
    /// <summary>Huerta (lo de `granja.md` §9.1).</summary>
    public static readonly RecruitCraft Farmer = new("farmer", 0);
    /// <summary>Yunque y horno.</summary>
    public static readonly RecruitCraft Smith = new("smith", 1);
    /// <summary>Telar.</summary>
    public static readonly RecruitCraft Weaver = new("weaver", 2);
    /// <summary>Mesa de trabajo.</summary>
    public static readonly RecruitCraft Carpenter = new("carpenter", 3);

    public static readonly DartList<RecruitCraft> Values = DartList<RecruitCraft>.Unmodifiable(new RecruitCraft[] { Farmer, Smith, Weaver, Carpenter });

    private RecruitCraft(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Qué pide la misión de un aldeano antes de mudarse (§15.2).</summary>
public sealed partial class RecruitMissionKind : DartEnum
{
    /// <summary>Traer [RecruitMission.count] de [RecruitMission.item].</summary>
    public static readonly RecruitMissionKind Fetch = new("fetch", 0);
    /// <summary>Ir a conocer el asentamiento [RecruitMission.village].</summary>
    public static readonly RecruitMissionKind Visit = new("visit", 1);
    /// <summary>Leer una estela de las ruinas [RecruitMission.village].</summary>
    public static readonly RecruitMissionKind Read = new("read", 2);

    public static readonly DartList<RecruitMissionKind> Values = DartList<RecruitMissionKind>.Unmodifiable(new RecruitMissionKind[] { Fetch, Visit, Read });

    private RecruitMissionKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class RecruitMission
{
    public readonly RecruitMissionKind Kind;
    public readonly string Item;
    public readonly long Count;
    /// <summary>Id del asentamiento o ruinas (visitar, leer), o −1.</summary>
    public readonly long Village;
    /// <summary>«Tráeme 6 cuero», «Ve a conocer Tirvanel (pueblo, al norte)».</summary>
    public readonly string Text;

    public struct CtorFetch { }
    public RecruitMission(CtorFetch _, string item, long count, string text)
    {
        this.Item = item;
        this.Count = count;
        this.Text = text;
        this.Kind = RecruitMissionKind.Fetch;
        this.Village = -1L;
    }

    public struct CtorVisit { }
    public RecruitMission(CtorVisit _, long village, string text)
    {
        this.Village = village;
        this.Text = text;
        this.Kind = RecruitMissionKind.Visit;
        this.Item = null;
        this.Count = 0L;
    }

    public struct CtorRead { }
    public RecruitMission(CtorRead _, long village, string text)
    {
        this.Village = village;
        this.Text = text;
        this.Kind = RecruitMissionKind.Read;
        this.Item = null;
        this.Count = 0L;
    }
}

/// <summary>Lo que pide un aldeano para mudarse (§15.2): las tres vías a la vez.</summary>
public partial class RecruitTerms
{
    /// <summary>Pago en objetos (no hay monedas en el juego).</summary>
    public readonly DartMap<string, long> Pay;
    public readonly RecruitMission Mission;

    public RecruitTerms(DartMap<string, long> pay, RecruitMission mission)
    {
        this.Pay = pay;
        this.Mission = mission;
    }
}

/// <summary>Reglas de reclutar aldeanos (§15). Dart puro.</summary>
public static partial class RecruitRules
{
    /// <summary>Amistad que alcanza para que se mude sin pedir nada.</summary>
    public const long FriendNeeded = 60;
    /// <summary>Amistad mínima para que te escuche (pago o misión).</summary>
    public const long ListenFrom = 20;

    /// <summary>
    /// Quién se puede mudar: vecinos, comerciantes y entrenadores de los
    /// asentamientos con gente. Los maestros y los sabios no dejan su lugar;
    /// el ermitaño tampoco.
    /// </summary>
    public static bool CanRecruit(Village v, Villager p)
    {
        if (!v.Inhabited)
        {
            return false;
        }
        if ((v.Kind == VillageKind.Hamlet) && v.People.Length < 2)
        {
            return false;
        }
        return ((bool)(p.Role switch
        {
            var c1_ when ((c1_ == VillagerRole.Neighbor || c1_ == VillagerRole.Trader) || c1_ == VillagerRole.Trainer) => true,
            _ => false,
        }));
    }

    public static long _hash(string s)
    {
        long h = 0x811c9dc5L;
        foreach (long c in DartString.CodeUnits(s))
        {
            h = ((h ^ c) * 0x01000193) & 0x7fffffff;
        }
        return h;
    }

    /// <summary>Su oficio en palabras («comerciante», «vecina de la huerta»…).</summary>
    public static string Trade(Village v, Villager p)
    {
        return ((string)(p.Role switch
        {
            var c3_ when c3_ == VillagerRole.Trader => "comerciante",
            var c4_ when c4_ == VillagerRole.Trainer => "entrenador",
            var c5_ when (v.Kind == VillageKind.Hamlet) => "hortelano",
            var c6_ when p.Night => "sereno",
            _ => "vecino",
        }));
    }

    /// <summary>
    /// Su oficio en la base (§15.4): los de caserío y el sereno, la
    /// huerta; los comerciantes tejen; los de montaña y cumbres, herreros;
    /// los del bosque, carpinteros; los demás, por su id.
    /// </summary>
    public static RecruitCraft Craft(VillageWorld w, Village v, Villager p)
    {
        if (p.Role == VillagerRole.Trader)
        {
            return RecruitCraft.Weaver;
        }
        if (v.Kind == VillageKind.Hamlet)
        {
            return RecruitCraft.Farmer;
        }
        var folk = FolkOf(w, v, p);
        long h = _hash(p.Id);
        return ((RecruitCraft)(folk.Home switch
        {
            var c8_ when (c8_ == FolkHome.Mountains || c8_ == FolkHome.Peaks) && ((D.Mod(h, 3)) != 0) => RecruitCraft.Smith,
            var c9_ when c9_ == FolkHome.Forest && ((D.Mod(h, 3)) != 0) => RecruitCraft.Carpenter,
            _ => RecruitCraft.Values[D.Mod(h, RecruitCraft.Values.Length)],
        }));
    }

    /// <summary>Nombre del oficio, neutro (lo dice el panel de la granja).</summary>
    public static string CraftLabel(RecruitCraft c)
    {
        return ((string)(c switch
        {
            var c11_ when c11_ == RecruitCraft.Farmer => "huerta",
            var c12_ when c12_ == RecruitCraft.Smith => "herrería",
            var c13_ when c13_ == RecruitCraft.Weaver => "telar",
            var c14_ when c14_ == RecruitCraft.Carpenter => "carpintería",
        }));
    }

    /// <summary>Lo que trae cada raza de su tierra (para el pago).</summary>
    public static string _homeItem(FolkHome h)
    {
        return ((string)(h switch
        {
            var c15_ when c15_ == FolkHome.Coast => Items.Concha,
            var c16_ when c16_ == FolkHome.Forest => Items.Resina,
            var c17_ when c17_ == FolkHome.Mountains => Items.Pedernal,
            var c18_ when c18_ == FolkHome.Peaks => Items.Piedra,
            var c19_ when c19_ == FolkHome.Plains => Items.Fibra,
        }));
    }

    public static Folk FolkOf(VillageWorld w, Village v, Villager p)
    {
        return w.Roster[(p.Folk >= 0) ? p.Folk : v.Folk];
    }

    /// <summary>Lo que pide (siempre lo mismo para la misma semilla).</summary>
    public static RecruitTerms Terms(VillageWorld w, Village v, Villager p)
    {
        var rng = new DartRandom(_hash(p.Id) ^ 0x5eed);
        var folk = FolkOf(w, v, p);
        var pay = new DartMap<string, long>
        {
            { Items.Madera, 8 + rng.NextInt(5L) },
            { Items.Cuerda, 2 + rng.NextInt(3L) },
            { _homeItem(folk.Home), 4 + rng.NextInt(4L) },
        };
        if (p.Role == VillagerRole.Trader)
        {
            pay[Items.Cuero] = 2 + rng.NextInt(2L);
        }
        return new RecruitTerms(pay, _mission(w, v, p, rng));
    }

    public static RecruitMission _mission(VillageWorld w, Village v, Villager p, DartRandom rng)
    {
        long roll = rng.NextInt(3L);
        // Lo más cercano de cada tipo (por la dirección, sin radio).
        Village nearest(System.Func<Village, bool> ok)
        {
            Village best = default;
            double bd = -2.0;
            foreach (var o in w.Villages)
            {
                if ((o.Id == v.Id) || (!ok(o)))
                {
                    continue;
                }
                double d = o.Direction.Dot(v.Direction);
                if (d > bd)
                {
                    bd = d;
                    best = o;
                }
            }
            return best;
        }
        if (roll == 1)
        {
            var ruin = nearest((Village o) => (o.Kind == VillageKind.Ruin) && o.Buildings.Any((Building b) => b.Kind == BuildingKind.Stele));
            if (ruin is not null)
            {
                return new RecruitMission(default(RecruitMission.CtorRead), ruin.Id, $"Lee una estela de las ruinas de {ruin.Name} y cuéntame");
            }
        }
        if (roll != 0)
        {
            var other = nearest((Village o) => o.Inhabited && (o.Kind != VillageKind.Camp) && o.People.Length > 1);
            if (other is not null)
            {
                return new RecruitMission(default(RecruitMission.CtorVisit), other.Id, $"Ve a conocer {other.Name} ({other.KindLabel}) y vuelve");
            }
        }
        var (item, count) = (((string, long))(rng.NextInt(4L) switch
        {
            0 => (Items.Cuero, 4 + rng.NextInt(3L)),
            1 => (Items.Carne, 4 + rng.NextInt(3L)),
            2 => (Items.Pluma, 6 + rng.NextInt(4L)),
            _ => (Items.Baya, 10 + rng.NextInt(6L)),
        }));
        return new RecruitMission(default(RecruitMission.CtorFetch), item, count, $"Tráeme {DartString.ToLowerCase(Items.Of(item).Name)} ×{count}");
    }

    /// <summary>La misión de [p] está aceptada.</summary>
    public static bool MissionTaken(Villager p, VillageProgress pr)
    {
        return pr.RecruitMissions.Contains(p.Id);
    }

    /// <summary>
    /// Si ya la cumplió (sin contar lo que se entrega a mano: [has] dice si
    /// llevas los objetos de una misión de traer).
    /// </summary>
    public static bool MissionDone(RecruitMission m, VillageProgress pr, System.Func<string, long, bool> has)
    {
        return ((bool)(m.Kind switch
        {
            var c21_ when c21_ == RecruitMissionKind.Fetch => has(m.Item, m.Count),
            var c22_ when c22_ == RecruitMissionKind.Visit => pr.Visited.Contains(m.Village),
            var c23_ when c23_ == RecruitMissionKind.Read => pr.Lore.Any((string id) => DartString.StartsWith(id, $"estela:{m.Village}:")),
        }));
    }

    /// <summary>Por qué todavía no se muda por esa vía, o null si sí.</summary>
    public static string Blocked(RecruitWay way, RecruitTerms t, Villager p, VillageProgress pr, System.Func<string, long, bool> has)
    {
        long f = pr.FriendOf(p.Id);
        switch (way)
        {
            case var c24_ when c24_ == RecruitWay.Friendship:
                return (f >= FriendNeeded) ? (string)(null) : (string)($"Todavía no te conoce tanto (amistad {f} de {FriendNeeded})");
            case var c25_ when c25_ == RecruitWay.Payment:
                if (f < ListenFrom)
                {
                    return $"Charlen unos días primero (amistad {ListenFrom})";
                }
                foreach (var e in t.Pay.Entries)
                {
                    if (!has(((string)(object)e.Key), D.L(e.Value)))
                    {
                        return $"Te falta {DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)} ×{D.L(e.Value)}";
                    }
                }
                return null;
            case var c26_ when c26_ == RecruitWay.Mission:
                if (f < ListenFrom)
                {
                    return $"Charlen unos días primero (amistad {ListenFrom})";
                }
                if (!MissionTaken(p, pr))
                {
                    return "Primero acepta la misión";
                }
                return MissionDone(t.Mission, pr, has: has) ? (string)(null) : (string)($"Todavía no: {t.Mission.Text}");
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Lo que se le entrega al mudarse por [way] (se saca de la mochila).</summary>
    public static DartMap<string, long> Cost(RecruitWay way, RecruitTerms t)
    {
        return ((DartMap<string, long>)(way switch
        {
            var c27_ when c27_ == RecruitWay.Payment => t.Pay,
            var c28_ when c28_ == RecruitWay.Mission && (t.Mission.Kind == RecruitMissionKind.Fetch) => new DartMap<string, long> { { t.Mission.Item, t.Mission.Count } },
            _ => new DartMap<string, long>(),
        }));
    }

    /// <summary>Quién se muda, con su raza y su aspecto.</summary>
    public static (RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide) RecruitOf(VillageWorld w, Village v, Villager p, RecruitWay way)
    {
        var folk = FolkOf(w, v, p);
        return D.Let<(string, long, string, string, long, string, long, long, double, double, string, RecruitCraft, RecruitWay), (RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide)>((p.Id, v.Id, v.Name, p.Name, folk.Id, folk.Name, p.Tint, folk.Skin, folk.Height, folk.Girth, Trade(v, p), Craft(w, v, p), way), static r_ => (Craft: r_.Item12, Folk: r_.Item5, FolkName: r_.Item6, Name: r_.Item4, Skin: r_.Item8, Tall: r_.Item9, Tint: r_.Item7, Trade: r_.Item11, VillageId: r_.Item2, VillageName: r_.Item3, VillagerId: r_.Item1, Way: r_.Item13, Wide: r_.Item10));
    }
}

/// <summary>
/// Cómo se tiñe la cabeza de `PersonMesh` para una piel (§14.1): la malla
/// trae la piel de los Llaneros; las demás razas multiplican canal por
/// canal por su piel dividida por esa, en lineal.
/// </summary>
public static partial class RecruitLook
{
    public const long MeshSkin = 14463118;

    public static double _lin(long c)
    {
        return D.Pow((double)c / 255, 2.2);
    }

    /// <summary>Multiplicador (r, g, b) para el color de instancia de la cabeza.</summary>
    public static (double, double, double) HeadTint(long skin)
    {
        double ch(long shift)
        {
            return D.Clamp((double)(_lin((D.Shr(skin, shift)) & 255) / _lin((D.Shr(MeshSkin, shift)) & 255)), 0.0, 1.6);
        }
        return (ch(16L), ch(8L), ch(0L));
    }
}
