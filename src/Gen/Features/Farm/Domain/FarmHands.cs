// Traducido de features/farm/domain/farm_hands.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Una persona contratada para trabajar en una base (`granja.md` §9.4):
/// un pariente de un vecino de una aldea. Lo decide el anfitrión y todas
/// las PCs la tienen igual.
/// </summary>
public partial class FarmHand
{
    public readonly long Id;
    public readonly string Name;
    /// <summary>Color de la ropa (0xRRGGBB, el del vecino que la recomendó).</summary>
    public readonly long Tint;
    /// <summary>Base donde trabaja.</summary>
    public long Base;
    /// <summary>Id del vecino que la recomendó (cada uno recomienda a uno solo).</summary>
    public readonly string From;
    /// <summary>Quién la contrató (su PC la hace trabajar, §9.6).</summary>
    public readonly string Who;
    /// <summary>La tarea asignada (§9.2, `HelperTask`).</summary>
    public string Task_;
    /// <summary>Hora del mundo en que llegó (entra con fundido).</summary>
    public readonly double HiredAt;
    /// <summary>Su oficio (§9.7): qué sabe hacer.</summary>
    public readonly HandTrade Trade;
    /// <summary>
    /// Aldeana reclutada (`aldeas_y_liga.md` §15): piel (0xRRGGBB; null,
    /// la de la malla), cuerpo de su raza (relativo a `PersonMesh`) y el
    /// nombre de su aldea. [from] es entonces el id de la aldeana misma.
    /// </summary>
    public readonly long? Skin;
    public readonly double Tall;
    public readonly double Wide;
    public readonly string Village;

    public FarmHand(long id, string name, long tint, long @base, string from, string who, string task = null, double hiredAt = 0.0, HandTrade trade = null, long? skin = default, double tall = 1.0, double wide = 1.0, string village = "")
    {
        task ??= HelperTask.All;
        trade ??= HandTrade.Campo;
        this.Id = id;
        this.Name = name;
        this.Tint = tint;
        this.Base = @base;
        this.From = from;
        this.Who = who;
        this.Task_ = task;
        this.HiredAt = hiredAt;
        this.Trade = trade;
        this.Skin = skin;
        this.Tall = tall;
        this.Wide = wide;
        this.Village = village;
    }

    /// <summary>Se mudó ella misma (y no un pariente de §9.4): necesita cama.</summary>
    public bool Recruit
    {
        get => DartString.IsNotEmpty(Village);
    }

    public DartSet<FarmJob> Skills
    {
        get => HelperJobs.Trade(Trade);
    }

    public DartSet<FarmJob> Jobs
    {
        get => HelperJobs.Active(Skills, Task_);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["i"] = Id;
            l1_["n"] = Name;
            l1_["c"] = Tint;
            l1_["b"] = Base;
            l1_["de"] = From;
            l1_["j"] = Who;
            l1_["ta"] = Task_;
            l1_["h"] = HiredAt;
            if (Trade != HandTrade.Campo)
            {
                l1_["of"] = Trade.EnumName;
            }
            if (Skin is not null)
            {
                l1_["pi"] = Skin;
            }
            if (Tall != 1)
            {
                l1_["al"] = Tall;
            }
            if (Wide != 1)
            {
                l1_["an"] = Wide;
            }
            if (DartString.IsNotEmpty(Village))
            {
                l1_["ald"] = Village;
            }
        });
    }

    public static FarmHand FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        long? id = ((D.NumOrNull(D.AsMap<object, object>(m)["i"])) is { } t2_ ? D.ToInt(t2_) : default(long?));
        var name = (string)D.AsMap<object, object>(m)["n"];
        if ((id is null) || (name is null))
        {
            return null;
        }
        return new FarmHand(id: id.Value, name: name, tint: ((D.NumOrNull(D.AsMap<object, object>(m)["c"])) is { } t3_ ? D.ToInt(t3_) : default(long?)) ?? 0x8a6a4a, @base: ((D.NumOrNull(D.AsMap<object, object>(m)["b"])) is { } t4_ ? D.ToInt(t4_) : default(long?)) ?? 0, from: ((string)D.AsMap<object, object>(m)["de"]) ?? "", who: $"{D.S(D.AsMap<object, object>(m)["j"] ?? "")}", task: ((string)D.AsMap<object, object>(m)["ta"]) ?? HelperTask.All, hiredAt: ((D.NumOrNull(D.AsMap<object, object>(m)["h"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0, trade: HandTrade.Values.AsNameMap()[D.As<string>(D.AsMap<object, object>(m)["of"])] ?? HandTrade.Campo, skin: ((D.NumOrNull(D.AsMap<object, object>(m)["pi"])) is { } t6_ ? D.ToInt(t6_) : default(long?)), tall: ((D.NumOrNull(D.AsMap<object, object>(m)["al"])) is { } t7_ ? t7_ : default(double?)) ?? 1.0, wide: ((D.NumOrNull(D.AsMap<object, object>(m)["an"])) is { } t8_ ? t8_ : default(double?)) ?? 1.0, village: ((string)D.AsMap<object, object>(m)["ald"]) ?? "");
    }
}
