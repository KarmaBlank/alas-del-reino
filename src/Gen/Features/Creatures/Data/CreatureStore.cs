// Traducido de features/creatures/data/creature_store.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Data;


/// <summary>
/// Partida de criaturas del jugador (`criaturas.md` §9.3), por planeta,
/// en `%APPDATA%\alas_del_reino\criaturas.json`:
/// `{"&lt;semilla&gt;": {"codice": {...}, "grupo": {...}, "domadas": [ids]}}`,
/// más `"huevos"` con los huevos (`criaturas.md` §16.5) y `"modo"`:
/// `"planeta"` si su Códice es el generado (`fauna_por_planeta.md` §6).
/// Una partida sin `"modo"` es de antes: sigue en modo clásico.
/// Si no se puede leer o escribir, sigue sin quejarse.
/// </summary>
public partial class CreatureStore
{
    public readonly DartFile _override;

    public CreatureStore(DartFile file = null)
    {
        this._override = file;
    }

    public DartFile _file
    {
        get
        {
            if (_override is not null)
            {
                return _override;
            }
            return SavePaths.WorldFile("criaturas.json");
        }
    }

    public DartMap<string, object> _readAll()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return new DartMap<string, object>();
            }
            var data = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(data)) ? D.AsMap<string, object>(data) : new DartMap<string, object>();
        }
        catch (System.Exception _)
        {
            return new DartMap<string, object>();
        }
    }

    /// <summary>
    /// El modo del Códice de [seed]: clásico si la partida ya existía sin
    /// modo; generado si es nueva o ya lo era.
    /// </summary>
    public CodexMode ModeOf(long seed)
    {
        var m = _readAll()[$"{seed}"];
        if (!(D.IsMap(m)))
        {
            return CodexMode.Planet;
        }
        return (D.Eq(D.AsMap<object, object>(m)["modo"], "planeta")) ? CodexMode.Planet : CodexMode.Classic;
    }

    public (Codex, CompanionParty, DartSet<string>) Load(long seed)
    {
        try
        {
            var m = _readAll()[$"{seed}"];
            if (!(D.IsMap(m)))
            {
                return (new Codex(), new CompanionParty(), new DartSet<string>());
            }
            Codex codex = (D.IsMap(D.AsMap<object, object>(m)["codice"])) ? Codex.FromJson((D.AsMap<object, object>(D.AsMap<object, object>(m)["codice"])).Cast<string, object>()) : new Codex();
            CompanionParty party = (D.IsMap(D.AsMap<object, object>(m)["grupo"])) ? CompanionParty.FromJson((D.AsMap<object, object>(D.AsMap<object, object>(m)["grupo"])).Cast<string, object>()) : new CompanionParty();
            var tamed = D.Build(new DartSet<string>(), l1_ =>
            {
                foreach (var x in ((D.AsList<object>(D.AsMap<object, object>(m)["domadas"])) ?? new DartList<object>()))
                {
                    l1_.Add($"{D.S(x)}");
                }
            });
            return (codex, party, tamed);
        }
        catch (System.Exception _)
        {
            return (new Codex(), new CompanionParty(), new DartSet<string>());
        }
    }

    /// <summary>Los huevos guardados de [seed] (`EggState.toJson`), o null.</summary>
    public DartMap<string, object> LoadEggs(long seed)
    {
        try
        {
            var m = _readAll()[$"{seed}"];
            if ((!(D.IsMap(m))) || (!(D.IsMap(D.AsMap<object, object>(m)["huevos"]))))
            {
                return null;
            }
            return (D.AsMap<object, object>(D.AsMap<object, object>(m)["huevos"])).Cast<string, object>();
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    public void Save(long seed, Codex codex, CompanionParty party, DartSet<string> tamed, DartMap<string, object> eggs = null)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            var all = _readAll();
            all[$"{seed}"] = D.Build(new DartMap<string, object>(), l2_ =>
            {
                l2_["codice"] = codex.ToJson();
                l2_["grupo"] = party.ToJson();
                l2_["domadas"] = D.Also(tamed.ToList(), o3_ => { o3_.Sort(); });
                if (eggs is { } t4_) l2_["huevos"] = t4_;
                l2_["modo"] = PlanetCodex.Active.IsClassic ? "clasico" : "planeta";
            });
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(all));
        }
        catch (System.Exception _)
        {
        }
    }
}
