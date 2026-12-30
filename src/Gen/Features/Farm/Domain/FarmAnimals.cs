// Traducido de features/farm/domain/farm_animals.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Una especie de granja (`granja.md` §5.1): el cuerpo y la vida salen de
/// la fauna ([def]); aquí lo de la granja.
/// </summary>
public partial class FarmSpecies
{
    /// <summary>Id estable (`gallina`, `oveja`…): guardado, sala y objeto cargado.</summary>
    public readonly string Id;
    public readonly AnimalDef Def;
    /// <summary>Lo que come: atrae, enamora y hace crecer a la cría.</summary>
    public readonly DartSet<string> Foods;
    /// <summary>
    /// Lo que da (objeto) y cada cuántos segundos del mundo. Vacío: no da
    /// nada vivo (el ciervo, que se cría por carne y cuero).
    /// </summary>
    public readonly string Product;
    public readonly double Every;
    /// <summary>
    /// Un segundo producto vivo y su ritmo (las plumas de la gallina,
    /// `fauna_por_planeta.md` §3).
    /// </summary>
    public readonly string Extra;
    public readonly double ExtraEvery;

    public FarmSpecies(string id, AnimalDef def, DartSet<string> foods, string product, double every, string extra = null, double extraEvery = 0.0)
    {
        this.Id = id;
        this.Def = def;
        this.Foods = foods;
        this.Product = product;
        this.Every = every;
        this.Extra = extra;
        this.ExtraEvery = extraEvery;
    }

    /// <summary>
    /// El nombre que se muestra. En un planeta generado
    /// (`fauna_por_planeta.md` §6), el de la semilla con el rol entre
    /// paréntesis: «Tavua (vaca)». El rol sigue mandando en el ícono, la
    /// comida y lo que da; el id no cambia (guardado y sala).
    /// </summary>
    public string Name
    {
        get
        {
            var codex = PlanetCodex.Active;
            if (codex.IsClassic)
            {
                return Def.Name;
            }
            return $"{FarmAnimals.PlanetName(codex.Seed, this)} ({Role})";
        }
    }

    /// <summary>
    /// El nombre del animal cargado en un planeta generado: «Tavua
    /// (gallina) dormida».
    /// </summary>
    public string SleepingName
    {
        get => $"{Name} {(((Role == "cerdo") || (Role == "venado")) ? "dormido" : "dormida")}";
    }

    /// <summary>El rol en una palabra (vaca, oveja, cerdo, gallina…).</summary>
    public string Role
    {
        get => ((string)(Id switch
        {
            "uro" => "vaca",
            "ciervo" => "venado",
            _ => Id,
        }));
    }

    /// <summary>El objeto del animal cargado («dormido»).</summary>
    public string Item
    {
        get => FarmItems.Animal(Id);
    }

    public bool Eats(string item)
    {
        return (item is not null) && (Foods.Contains(item) || (Foods.Contains("*semilla") && DartString.StartsWith(item, "semilla_")));
    }
}

public static partial class FarmAnimals
{
    // Lo que come cada rol (`fauna_por_planeta.md` §3): la «hierba» es la
    // fibra que se junta del pasto.
    public static readonly FarmSpecies Hen = new FarmSpecies("gallina", Animals.Hen, DartSet<string>.Of(new string[] { "trigo_dorado", "*semilla" }), "huevo", 300.0, extra: "pluma", extraEvery: 450.0);
    public static readonly FarmSpecies Sheep = new FarmSpecies("oveja", Animals.Sheep, DartSet<string>.Of(new string[] { "trigo_dorado", "helecho_dulce", "fibra" }), FarmItems.Lana, 600.0);
    public static readonly FarmSpecies Goat = new FarmSpecies("cabra", Animals.Goat, DartSet<string>.Of(new string[] { "helecho_dulce", "hoja" }), FarmItems.Leche, 480.0);
    public static readonly FarmSpecies Pig = new FarmSpecies("cerdo", Animals.Pig, DartSet<string>.Of(new string[] { "papa_piedra", "nabo_claro", "calabaza_sendero", "baya" }), FarmItems.Trufa, 900.0);
    /// <summary>La vaca (§3): el uro se captura y da leche viva.</summary>
    public static readonly FarmSpecies Aurochs = new FarmSpecies("uro", Animals.Aurochs, DartSet<string>.Of(new string[] { "trigo_dorado", "fibra" }), FarmItems.Leche, 420.0);
    /// <summary>El venado (§3): no da nada vivo; se cría por carne y cuero.</summary>
    public static readonly FarmSpecies Deer = new FarmSpecies("ciervo", Animals.Deer, DartSet<string>.Of(new string[] { "hoja", "baya" }), "", 0.0);
    /// <summary>El orden es el del guardado de antes más los nuevos al final.</summary>
    public static readonly DartList<FarmSpecies> All = DartList<FarmSpecies>.Unmodifiable(new FarmSpecies[] { Hen, Sheep, Goat, Pig, Aurochs, Deer });
    public static readonly DartMap<string, FarmSpecies> _byId = D.Build(new DartMap<string, FarmSpecies>(), l2_ =>
    {
        foreach (var s in All)
        {
            l2_[s.Id] = s;
        }
    });
    [System.ThreadStatic] static DartMap<(long, string), string> _namesOwn; [System.ThreadStatic] static bool _namesHas;
    public static DartMap<(long, string), string> _names
    {
        get { if (!_namesHas) { _namesOwn = new DartMap<(long, string), string>(); _namesHas = true; } return _namesOwn; }
        set { _namesOwn = value; _namesHas = true; }
    }

    public static FarmSpecies Of(string id)
    {
        return _byId[id];
    }

    /// <summary>
    /// El nombre propio del ganado de [s] en el planeta [seed] (§6): con
    /// las sílabas de la pradera, nunca el de un animal real.
    /// </summary>
    public static string PlanetName(long seed, FarmSpecies s)
    {
        return (_names[(seed, s.Id)] ??= Phonotactics.Of(seed, 3L).Name(new DartRandom(CreatureGenomeLib.MixSeed(seed, 0xfa53 + All.IndexOf(s) * 7919))));
    }

    /// <summary>La especie de un objeto cargado (`animal_oveja`), o null.</summary>
    public static FarmSpecies OfItem(string item)
    {
        var id = FarmItems.SpeciesOf(item);
        return (id is null) ? (FarmSpecies)(null) : (FarmSpecies)(_byId[id]);
    }

    /// <summary>Las que viven en [h].</summary>
    public static DartList<FarmSpecies> LivingIn(AnimalHabitat h)
    {
        return D.Build(new DartList<FarmSpecies>(), l3_ =>
        {
            foreach (var s in All)
            {
                if (s.Def.Habitats.Contains(h))
                {
                    l3_.Add(s);
                }
            }
        });
    }

    /// <summary>
    /// Botín al cazarlo (§5.3) o al faenarlo en el corral
    /// (`fauna_por_planeta.md` §3).
    /// </summary>
    public static DartMap<string, long> Loot(FarmSpecies s)
    {
        return D.Build(new DartMap<string, long>(), l4_ =>
        {
            l4_.AddAll(s.Def.Loot);
        });
    }
}

/// <summary>Un animal de granja salvaje que nace en una celda (§5.2).</summary>
public partial class FarmSpawn
{
    public readonly long Id;
    public readonly FarmSpecies Species;
    public readonly SurfaceCell Cell;
    public readonly double Fu;
    public readonly double Fv;
    public readonly double Size;
    public readonly double Shade;
    public readonly long Seed;
    public readonly long Group;

    public FarmSpawn(long id, FarmSpecies species, SurfaceCell cell, double fu, double fv, double size, double shade, long seed, long group)
    {
        this.Id = id;
        this.Species = species;
        this.Cell = cell;
        this.Fu = fu;
        this.Fv = fv;
        this.Size = size;
        this.Shade = shade;
        this.Seed = seed;
        this.Group = group;
    }
}

/// <summary>
/// Dónde salen (§5.2): por la semilla del mundo y la celda, igual en
/// todas las PCs.
/// </summary>
public static partial class FarmSpawner
{
    /// <summary>1 de cada 4 celdas con un grupo.</summary>
    public const double GroupChance = 0.25;
    /// <summary>Cerca de una base salen a la mitad.</summary>
    public const double NearBaseChance = 0.5;
    /// <summary>Tope de activos y alcance (u).</summary>
    public const long MaxActive = 12;
    public const double Range = 32.0;
    /// <summary>Vuelve a nacer a los 900 s de cazado o capturado.</summary>
    public const double RespawnSec = 900.0;
    public const long _salt = 6978074;

    public static DartList<FarmSpawn> SpawnsIn(long worldSeed, SurfaceCell c, double heightAboveSea, bool nearBase = false)
    {
        var habitat = Animals.HabitatAt(heightAboveSea, WildSpawner.CellRoll(worldSeed, c));
        if (habitat is null)
        {
            return new DartList<FarmSpawn>();
        }
        var kinds = FarmAnimals.LivingIn(habitat);
        if (kinds.IsEmpty)
        {
            return new DartList<FarmSpawn>();
        }
        var r = new DartRandom(CreatureGenomeLib.MixSeed(worldSeed, c.Face * 1000003 + c.I, c.J, _salt));
        if (r.NextDouble() >= GroupChance)
        {
            return new DartList<FarmSpawn>();
        }
        if (nearBase && r.NextDouble() >= NearBaseChance)
        {
            return new DartList<FarmSpawn>();
        }
        var s = kinds[r.NextInt(kinds.Length)];
        long n = s.Def.GroupMin + r.NextInt(s.Def.GroupMax - s.Def.GroupMin + 1);
        // Ids aparte de la fauna de caza (otra sal), estables por celda.
        long @base = (CreatureGenomeLib.MixSeed(worldSeed ^ _salt, c.Face, c.I, c.J) & 0x3ffffff) * 8;
        double cu = 0.2 + 0.6 * r.NextDouble();
        double cv = 0.2 + 0.6 * r.NextDouble();
        return D.Build(new DartList<FarmSpawn>(), l5_ =>
        {
            for (long k = 0; k < n; k++)
            {
                l5_.Add(new FarmSpawn(id: @base + k, species: s, cell: c, fu: D.Clamp((double)(cu + (r.NextDouble() - 0.5) * 0.25), 0.02, 0.98), fv: D.Clamp((double)(cv + (r.NextDouble() - 0.5) * 0.25), 0.02, 0.98), size: 0.9 + 0.2 * r.NextDouble(), shade: 0.92 + 0.16 * r.NextDouble(), seed: r.NextInt(D.Shl(1L, 30)), group: @base));
            }
        });
    }
}

/// <summary>
/// El lazo (`fauna_por_planeta.md` §3): se ata a ≤ [reach] u y se suelta
/// solo si el animal queda a más de [snapReach] u (se enganchó o la
/// montura fue de más). Al corral entra como con comida, sin gastar nada.
/// </summary>
public static partial class Lasso
{
    public const double Reach = 1.4;
    public const double SnapReach = 14.0;
}

/// <summary>Atraer con comida (§5.4 a). Por animal; Dart puro.</summary>
public partial class Lure
{
    public const double StartReach = 4.0;
    public const double KeepReach = 6.0;
    public const double LoseReach = 10.0;
    public const double SlowSpeed = 1.5;
    public const double FollowSec = 30.0;
    /// <summary>Segundos que le quedan de seguirte (0: no sigue).</summary>
    public double Left = 0.0;

    public bool Following
    {
        get => Left > 0L;
    }

    /// <summary>
    /// Un paso: [dist] al jugador, [speed] del jugador y si lleva en la mano
    /// algo que [eats]. Devuelve si sigue.
    /// </summary>
    public bool Step(double dt, double dist, double speed, bool holdsFood)
    {
        if ((!holdsFood) || dist > LoseReach)
        {
            Left = 0.0;
            return false;
        }
        if (Left > 0L)
        {
            Left = System.Math.Max(0.0, Left - dt);
            if (dist <= KeepReach)
            {
                Left = FollowSec;
            }
            return Left > 0L;
        }
        if (dist <= StartReach && speed < SlowSpeed)
        {
            Left = FollowSec;
        }
        return Left > 0L;
    }
}

/// <summary>
/// El dardo de sueño (§5.4 b): vuela recto a paso fijo y duerme al
/// primer animal de granja que toca.
/// </summary>
public partial class SleepDart
{
    public const double Speed = 18.0;
    public const double Range = 10.0;
    public const double Step = 0.016666666666666666;
    /// <summary>Cuánto duerme.</summary>
    public const double SleepSec = 45.0;
    public readonly Vector3 Position;
    public readonly Vector3 _dir;
    public double _traveled = 0.0;
    public double _acc = 0.0;
    public bool Done = false;

    public SleepDart(Vector3 from, Vector3 dir)
    {
        this.Position = from.Clone();
        this._dir = dir.Normalized();
    }

    public Vector3 Direction
    {
        get => _dir;
    }

    /// <summary>
    /// Avanza [dt] en pasos de [step]. [hit] dice si a ese punto toca algo
    /// (devuelve su id, o null). Devuelve el id tocado.
    /// </summary>
    public long? Advance(double dt, System.Func<Vector3, long?> hit, System.Func<Vector3, bool> ground = null)
    {
        if (Done)
        {
            return null;
        }
        _acc += dt;
        while (_acc >= Step && (!Done))
        {
            _acc -= Step;
            Position.AddScaled(_dir, Speed * Step);
            _traveled += Speed * Step;
            long? id = hit(Position);
            if (id is not null)
            {
                Done = true;
                return id.Value;
            }
            if (_traveled >= Range || ((ground is { } t6_ ? t6_(Position) : default(bool?)) ?? false))
            {
                Done = true;
            }
        }
        return null;
    }
}

/// <summary>Una jaula armada (§5.4 c).</summary>
public partial class CageState
{
    public readonly long Id;
    public readonly Vector3 At;
    /// <summary>Hora del mundo en que se armó (o se vació por última vez).</summary>
    public double Since;

    public CageState(long id, Vector3 at, double since)
    {
        this.Id = id;
        this.At = at;
        this.Since = since;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "i", Id },
            { "p", DartList<double>.Of(new double[] { At.X, At.Y, At.Z }) },
            { "t", Since },
        };
    }

    public static CageState FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var p = D.AsMap<object, object>(m)["p"];
        if ((!(D.IsList(p))) || (D.AsList<object>(p).Length != 3))
        {
            return null;
        }
        return new CageState(((D.NumOrNull(D.AsMap<object, object>(m)["i"])) is { } t7_ ? D.ToInt(t7_) : default(long?)) ?? 0, Vector3.Create((D.Num(D.AsList<object>(p)[0])), (D.Num(D.AsList<object>(p)[1])), (D.Num(D.AsList<object>(p)[2]))), ((D.NumOrNull(D.AsMap<object, object>(m)["t"])) is { } t8_ ? t8_ : default(double?)) ?? 0.0);
    }
}

public static partial class CageRules
{
    public const double ReadySec = 360.0;
    public const double NearBaseSec = 720.0;
    public const long MaxPerWorld = 12;
    public const double PlaceReach = 3.0;

    public static bool Ready(double since, double now, bool nearBase = false)
    {
        return now - since >= (nearBase ? NearBaseSec : ReadySec);
    }

    /// <summary>
    /// Qué atrapa la jaula [id] armada a [since] en [habitat] (null: nada,
    /// aquí no pasan animales de granja).
    /// </summary>
    public static FarmSpecies CatchOf(long id, double since, AnimalHabitat habitat)
    {
        if (habitat is null)
        {
            return null;
        }
        var kinds = FarmAnimals.LivingIn(habitat);
        if (kinds.IsEmpty)
        {
            return null;
        }
        long h = CreatureGenomeLib.MixSeed(id, D.Floor(since), 0x1a6aL);
        return kinds[D.Mod((h & 0x7fffffff), kinds.Length)];
    }
}
