// Traducido de features/villages/domain/league.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Un rival de la liga (`aldeas_y_liga.md` §8): maestro, consejero o
/// campeón.
/// </summary>
public partial class LeagueMember
{
    public static readonly DartMap<string, string> ElementLabels = new DartMap<string, string>
    {
        { "fire", "fuego" },
        { "wind", "viento" },
        { "water", "agua" },
        { "plant", "planta" },
        { "earth", "tierra" },
        { "stone", "piedra" },
        { "light", "luz" },
        { "arrecife", "arrecife" },
    };
    /// <summary>0–7 maestros, 0–3 consejo, 0 campeón.</summary>
    public readonly long Slot;
    public readonly DuelKind Kind;
    public readonly string Name;
    /// <summary>La aldea del maestro (o la ciudad, para el consejo y el campeón).</summary>
    public readonly long VillageId;
    /// <summary>El aldeano que lo encarna (los maestros), o null.</summary>
    public readonly string VillagerId;
    /// <summary>Elemento (nombre de `CreatureElement`) o «arrecife».</summary>
    public readonly string Element;
    public readonly long Level;
    public readonly DartList<DuelCreature> Team;

    public LeagueMember(long slot, DuelKind kind, string name, long villageId, string element, long level, DartList<DuelCreature> team, string villagerId = null)
    {
        this.Slot = slot;
        this.Kind = kind;
        this.Name = name;
        this.VillageId = villageId;
        this.Element = element;
        this.Level = level;
        this.Team = team;
        this.VillagerId = villagerId;
    }

    public string Id
    {
        get => ((string)(Kind switch
        {
            var c1_ when c1_ == DuelKind.Master => $"maestro:{Slot}",
            var c2_ when c2_ == DuelKind.Council => $"consejo:{Slot}",
            _ => "campeon",
        }));
    }

    public string Title
    {
        get => ((string)(Kind switch
        {
            var c4_ when c4_ == DuelKind.Master => $"Maestro {Name} ({ElementLabel})",
            var c5_ when c5_ == DuelKind.Council => $"Consejo: {Name} ({ElementLabel})",
            _ => $"Campeón {Name}",
        }));
    }

    public string ElementLabel
    {
        get => ElementLabels[Element] ?? Element;
    }
}

/// <summary>
/// La liga del mundo: 8 maestros en cualquier orden, el consejo de 4 y el
/// campeón en la ciudad.
/// </summary>
public partial class League
{
    public const long BadgesNeeded = 8;
    public readonly DartList<LeagueMember> Masters;
    public readonly DartList<LeagueMember> Council;
    public readonly LeagueMember Champion;
    public readonly long CityId;

    public League(DartList<LeagueMember> masters, DartList<LeagueMember> council, LeagueMember champion, long cityId)
    {
        this.Masters = masters;
        this.Council = council;
        this.Champion = champion;
        this.CityId = cityId;
    }

    public LeagueMember Member(string id)
    {
        foreach (var m in D.Build(new DartList<LeagueMember>(), l7_ =>
        {
            l7_.AddAll(Masters);
            l7_.AddAll(Council);
            l7_.Add(Champion);
        }))
        {
            if (m.Id == id)
            {
                return m;
            }
        }
        return null;
    }

    /// <summary>Si [p] puede retar a [m] ahora (y si no, por qué).</summary>
    public string Blocked(LeagueMember m, VillageProgress p)
    {
        switch (m.Kind)
        {
            case var c8_ when c8_ == DuelKind.Master:
                return p.Badges.Contains(m.Slot) ? (string)("Ya tienes su insignia") : (string)(null);
            case var c9_ when c9_ == DuelKind.Council:
                if (p.Badges.Length < BadgesNeeded)
                {
                    return ($"El consejo pide las {BadgesNeeded} insignias " + $"(tienes {p.Badges.Length})");
                }
                return p.Council.Contains(m.Slot) ? (string)("Ya lo venciste") : (string)(null);
            default:
                if (p.Council.Length < Council.Length)
                {
                    return ("Primero vence al consejo " + $"({p.Council.Length}/{Council.Length})");
                }
                return p.LeagueWon ? (string)("Ya eres campeón") : (string)(null);
        }
    }

    /// <summary>Anota una victoria contra [m].</summary>
    public void Win(LeagueMember m, VillageProgress p)
    {
        if (Blocked(m, p) is not null)
        {
            return;
        }
        switch (m.Kind)
        {
            case var c10_ when c10_ == DuelKind.Master:
                p.Badges.Add(m.Slot);
                break;
            case var c11_ when c11_ == DuelKind.Council:
                p.Council.Add(m.Slot);
                break;
            default:
                p.LeagueWon = true;
                p.Learned.Add("pieza_estandarte_de_campeon");
                break;
        }
    }
}
