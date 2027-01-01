// Traducido de features/worlds/domain/world_list.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Domain;


/// <summary>
/// Un mundo guardado (`mundos.md` §2): su nombre, su semilla y dónde
/// guarda. [folder] vacío: la raíz del guardado («Mi primer mundo», la
/// partida de antes de los mundos, que no se mueve).
/// </summary>
public partial class WorldEntry
{
    public readonly string Id;
    public string Name;
    public readonly long Seed;
    public readonly string Folder;
    /// <summary>Con qué terreno nació (`worldgen.md` §22.5). Uno guardado sin él es de antes: 1.</summary>
    public readonly long Terrain;
    public readonly DartDateTime Created;
    public DartDateTime LastPlayed;

    public WorldEntry(string id, string name, long seed, string folder = "", DartDateTime created = null, DartDateTime lastPlayed = null, long terrain = 1)
    {
        this.Terrain = terrain;
        this.Id = id;
        this.Name = name;
        this.Seed = seed;
        this.Folder = folder;
        this.LastPlayed = lastPlayed;
        this.Created = created ?? DartDateTime.Now();
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["id"] = Id;
            l1_["nombre"] = Name;
            l1_["semilla"] = Seed;
            l1_["carpeta"] = Folder;
            if (Terrain != 1) l1_["terreno"] = Terrain;
            l1_["creado"] = Created.ToIso8601String();
            if (LastPlayed is not null)
            {
                l1_["jugado"] = LastPlayed.ToIso8601String();
            }
        });
    }

    public static WorldEntry FromJson(object j)
    {
        if (!(D.IsMap(j)))
        {
            return null;
        }
        var id = D.AsMap<object, object>(j)["id"];
        var seed = D.AsMap<object, object>(j)["semilla"];
        if ((!(id is string)) || DartString.IsEmpty(((string)id)) || (!(D.IsNum(seed))))
        {
            return null;
        }
        var name = D.AsMap<object, object>(j)["nombre"];
        return new WorldEntry(id: ((string)id), name: ((name is string) && DartString.IsNotEmpty(DartString.Trim(((string)name)))) ? ((string)name) : "Mundo", seed: D.Whole(seed), folder: (D.AsMap<object, object>(j)["carpeta"] is string) ? (string)D.AsMap<object, object>(j)["carpeta"] : "", created: DartDateTime.TryParse($"{D.S(D.AsMap<object, object>(j)["creado"])}"), lastPlayed: DartDateTime.TryParse($"{D.S(D.AsMap<object, object>(j)["jugado"])}"), terrain: D.IsNum(D.AsMap<object, object>(j)["terreno"]) ? D.Whole(D.AsMap<object, object>(j)["terreno"]) : 1);
    }
}

/// <summary>
/// La lista de mundos (`mundos.md` §2–§3). Dart puro: el guardado lo hace
/// `WorldStore`.
/// </summary>
public partial class WorldList
{
    /// <summary>El mundo de antes de los mundos: la partida de siempre, en la raíz.</summary>
    public const string FirstId = "principal";
    public const string FirstName = "Mi primer mundo";
    public const long FirstSeed = 42;
    public readonly DartList<WorldEntry> Worlds;
    public string LastId;

    public WorldList(DartList<WorldEntry> worlds, string lastId = null)
    {
        this.Worlds = worlds;
        this.LastId = lastId;
    }

    /// <summary>
    /// La lista nueva (o migrada): solo «Mi primer mundo», con la partida
    /// de la raíz tal como está (semilla 42, Códice clásico si ya tenía).
    /// </summary>
    public static WorldList Initial(long terrain = 1, long seed = FirstSeed)
    {
        return new WorldList(DartList<WorldEntry>.Of(new WorldEntry[] { new WorldEntry(id: FirstId, name: FirstName, seed: seed, terrain: terrain) }), lastId: FirstId);
    }

    /// <summary>El último jugado (o el primero de la lista).</summary>
    public WorldEntry Last
    {
        get => ById(LastId) ?? (Worlds.IsEmpty ? ((WorldEntry)(object)WorldList.Initial().Worlds.First) : ((WorldEntry)(object)Worlds.First));
    }

    public WorldEntry ById(string id)
    {
        foreach (var w in Worlds)
        {
            if (w.Id == id)
            {
                return w;
            }
        }
        return null;
    }

    /// <summary>Los mundos, el último jugado primero.</summary>
    public DartList<WorldEntry> Sorted
    {
        get
        {
            var l = D.Build(new DartList<WorldEntry>(), l2_ =>
            {
                l2_.AddAll(Worlds);
            });
            l.Sort((WorldEntry a, WorldEntry b) => (b.LastPlayed ?? b.Created).CompareTo(a.LastPlayed ?? a.Created));
            return l;
        }
    }

    /// <summary>Agrega un mundo nuevo con su carpeta propia (`partidas\&lt;id&gt;\`).</summary>
    public WorldEntry Create(string name, long seed, DartDateTime now = null)
    {
        var t = now ?? DartDateTime.Now();
        var id = $"m{D.ToRadixString(t.MillisecondsSinceEpoch, 36L)}";
        long n = 2;
        while (ById(id) is not null)
        {
            id = $"m{D.ToRadixString(t.MillisecondsSinceEpoch, 36L)}_{n++}";
        }
        string clean = DartString.IsEmpty(DartString.Trim(name)) ? $"Mundo {Worlds.Length + 1}" : DartString.Trim(name);
        var w = new WorldEntry(id: id, name: clean, seed: seed, folder: id, created: t, terrain: global::Worldloom.Features.Planet.Domain.PlanetConfig.LatestTerrain);
        Worlds.Add(w);
        return w;
    }

    /// <summary>Marca [id] como el que se está jugando.</summary>
    public void Played(string id, DartDateTime now = null)
    {
        var w = ById(id);
        if (w is null)
        {
            return;
        }
        w.LastPlayed = now ?? DartDateTime.Now();
        LastId = id;
    }

    /// <summary>
    /// Una semilla al azar para un mundo nuevo (positiva, &lt; 2³⁰, como la
    /// de «planeta nuevo»).
    /// </summary>
    public static long RandomSeed(DartRandom r = null)
    {
        return (r ?? new DartRandom()).NextInt(D.Shl(1L, 30));
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "ultimo", LastId },
            { "mundos", D.Build(new DartList<DartMap<string, object>>(), l3_ =>
            {
                foreach (var w in Worlds)
                {
                    l3_.Add(w.ToJson());
                }
            }) },
        };
    }

    public static WorldList FromJson(object j)
    {
        if (!(D.IsMap(j)))
        {
            return WorldList.Initial();
        }
        var list = D.Build(new DartList<WorldEntry>(), l4_ =>
        {
            foreach (var e in (D.AsList<object>(D.AsMap<object, object>(j)["mundos"])) ?? new DartList<object>())
            {
                if (WorldEntry.FromJson(e) is { } t5_) l4_.Add(t5_);
            }
        });
        if (list.IsEmpty)
        {
            return WorldList.Initial();
        }
        // La partida de la raíz no se pierde aunque alguien la borre de la
        // lista a mano.
        if (!list.Any((WorldEntry w) => DartString.IsEmpty(w.Folder)))
        {
            list.Insert(0L, ((WorldEntry)(object)WorldList.Initial().Worlds.First));
        }
        return new WorldList(list, lastId: (string)D.AsMap<object, object>(j)["ultimo"]);
    }
}
