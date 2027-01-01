// Traducido de features/combat/data/combat_store.dart.
#nullable disable
namespace Worldloom.Features.Combat.Data;


/// <summary>Lo que el combate guarda entre partidas (`combate.md` §12).</summary>
public partial class CombatSave
{
    public const long Version = 2;
    public readonly global::Worldloom.Features.Combat.Domain.Equipment Equipment;
    /// <summary>Aguante de las criaturas del jugador fuera de pelea (por semilla).</summary>
    public readonly DartMap<long, double> Hp;
    /// <summary>Estado del ave (`mount.md` §16): null en partidas viejas.</summary>
    public string Bird;
    /// <summary>
    /// Maná y hechizo elegido (`combate.md` §17.5); el Aura escudo que
    /// queda (lo que absorbe y cuánto dura, §17.6).
    /// </summary>
    public double? Mana;
    public string Spell;
    /// <summary>La flecha elegida (`combate_v3.md` §4).</summary>
    public string Arrow;
    public double Aura;
    public double AuraTime;

    public CombatSave(global::Worldloom.Features.Combat.Domain.Equipment equipment = null, DartMap<long, double> hp = null, string bird = null, double? mana = default, string spell = null, double aura = 0.0, double auraTime = 0.0, string arrow = null)
    {
        this.Bird = bird;
        this.Mana = mana;
        this.Spell = spell;
        this.Aura = aura;
        this.Arrow = arrow;
        this.AuraTime = auraTime;
        this.Equipment = equipment ?? new global::Worldloom.Features.Combat.Domain.Equipment();
        this.Hp = hp ?? new DartMap<long, double>();
    }

    public static CombatSave FromJson(DartMap<string, object> j)
    {
        var eq = j["equipo"];
        var hp = new DartMap<long, double>();
        var raw = j["hp"];
        if (D.IsMap(raw))
        {
            foreach (var e in D.AsMap<object, object>(raw).Entries)
            {
                long? k = DartInt.TryParse($"{D.S(e.Key)}");
                var v = e.Value;
                if ((k is not null) && (D.IsNum(v)))
                {
                    hp[k.Value] = D.Num(v);
                }
            }
        }
        return new CombatSave(equipment: (D.IsMap(eq)) ? global::Worldloom.Features.Combat.Domain.Equipment.FromJson(D.AsMap<object, object>(eq).Cast<string, object>()) : new global::Worldloom.Features.Combat.Domain.Equipment(), hp: hp, bird: (string)j["ave"], mana: ((D.NumOrNull(j["mana"])) is { } t1_ ? t1_ : default(double?)), spell: (string)j["hechizo"], aura: ((D.NumOrNull(((D.AsList<object>(j["aura"])) is { } t3_ ? t3_.First : default(object)))) is { } t2_ ? t2_ : default(double?)) ?? 0.0, auraTime: ((D.NumOrNull(((D.AsList<object>(j["aura"])) is { } t5_ ? t5_.Last : default(object)))) is { } t4_ ? t4_ : default(double?)) ?? 0.0, arrow: j["flecha"] as string);
    }

    /// <summary>
    /// El estado del ave guardado. Sin dato: una partida vieja ([oldGame])
    /// conserva su ave; una nueva la encuentra salvaje (`combate.md` §12).
    /// </summary>
    public global::Worldloom.Features.Mount.Domain.BirdStatus BirdStatus(bool oldGame)
    {
        return ((global::Worldloom.Features.Mount.Domain.BirdStatus)(Bird switch
        {
            "domada" => global::Worldloom.Features.Mount.Domain.BirdStatus.Tame,
            "descansa" => global::Worldloom.Features.Mount.Domain.BirdStatus.Resting,
            "salvaje" => global::Worldloom.Features.Mount.Domain.BirdStatus.Wild,
            _ => oldGame ? global::Worldloom.Features.Mount.Domain.BirdStatus.Tame : global::Worldloom.Features.Mount.Domain.BirdStatus.Wild,
        }));
    }

    public static string BirdName(global::Worldloom.Features.Mount.Domain.BirdStatus s)
    {
        return ((string)(s switch
        {
            var c7_ when c7_ == global::Worldloom.Features.Mount.Domain.BirdStatus.Tame => "domada",
            var c8_ when c8_ == global::Worldloom.Features.Mount.Domain.BirdStatus.Resting => "descansa",
            var c9_ when c9_ == global::Worldloom.Features.Mount.Domain.BirdStatus.Wild => "salvaje",
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l10_ =>
        {
            l10_["v"] = Version;
            l10_["equipo"] = Equipment.ToJson();
            if (Bird is { } t11_) l10_["ave"] = t11_;
            l10_["hp"] = D.Build(new DartMap<string, double>(), l12_ =>
            {
                foreach (var e in Hp.Entries)
                {
                    l12_[$"{D.L(e.Key)}"] = D.R(e.Value);
                }
            });
            if (Mana is { } t13_) l10_["mana"] = t13_;
            if (Spell is { } t14_) l10_["hechizo"] = t14_;
            if (Arrow is { } a14_) l10_["flecha"] = a14_;
            if (AuraTime > 0L)
            {
                l10_["aura"] = DartList<double>.Of(new double[] { Aura, AuraTime });
            }
        });
    }
}

/// <summary>
/// Guarda [CombatSave] en `%APPDATA%\alas_del_reino\combate.json`. Si
/// falla, sigue sin quejarse.
/// </summary>
public partial class CombatStore
{

    public DartFile _file
    {
        get
        {
            return SavePaths.WorldFile("combate.json");
        }
    }

    /// <summary>
    /// Ya hay una partida de antes de v2 (`criaturas.json` o
    /// `jugador.json`).
    /// </summary>
    public async Task<bool> OldGame()
    {
        try
        {
            var @base = SavePaths.World;
            if (@base is null)
            {
                return false;
            }
            var dir = $"{@base}{DartPlatform.PathSeparator}";
            return (await new DartFile($"{dir}criaturas.json").Exists()) || (await new DartFile($"{dir}jugador.json").Exists());
        }
        catch (System.Exception _)
        {
            return false;
        }
    }

    /// <summary>Null si no había archivo (partida vieja o nueva).</summary>
    public async Task<CombatSave> Load()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!(await f.Exists())))
            {
                return null;
            }
            var data = D.JsonDecode(await f.ReadAsString());
            return (D.IsMap(data)) ? (CombatSave)(CombatSave.FromJson(D.AsMap<object, object>(data).Cast<string, object>())) : (CombatSave)(null);
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    public async Task Save(CombatSave s)
    {
        if (TestMode.On)
        {
            return;
        }
        // `--prueba` no guarda (`guia.md` §6).
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            await f.Parent.Create(recursive: true);
            await f.WriteAsString(D.JsonEncode(s.ToJson()));
        }
        catch (System.Exception _)
        {
        }
    }
}
