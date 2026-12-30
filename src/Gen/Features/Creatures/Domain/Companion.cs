// Traducido de features/creatures/domain/companion.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Una criatura domada (`criaturas.md` §7). Se guarda en la partida del
/// jugador.
/// </summary>
public partial class Companion
{
    /// <summary>Nivel máximo (`criaturas.md` §17.5).</summary>
    public const long MaxLevel = 30;
    /// <summary>Cambia al crecer (tamaño y, al ser adulta, la etapa del Códice).</summary>
    public CreatureGenome Genome;
    /// <summary>Segundos de juego con ella desde que nació; null si ya es adulta.</summary>
    public double? Age;
    /// <summary>Salió de un huevo (su variante rara se sorteó 1 de 64).</summary>
    public readonly bool Hatched;
    public string Name;
    public long Level;
    /// <summary>
    /// Experiencia de pelea (`combate.md` §6.4): sube de nivel con 20 ×
    /// nivel.
    /// </summary>
    public long Xp;
    /// <summary>Vínculo 0–100 (5 corazones). Nunca baja.</summary>
    public double Bond;
    /// <summary>Rangos que se le subieron.</summary>
    public readonly CreatureUpgrades Upgrades;
    /// <summary>
    /// Lo que lleva puesto (`fauna_por_planeta.md` §5): silla, alforjas y
    /// dos amuletos.
    /// </summary>
    public readonly global::Worldloom.Features.Creatures.Domain.Gear Gear;

    public Companion(CreatureGenome genome, string name, long level = 1, long xp = 0, double? age = default, bool hatched = false, double bond = 60.0, CreatureUpgrades upgrades = null, global::Worldloom.Features.Creatures.Domain.Gear gear = null)
    {
        this.Genome = genome;
        this.Name = name;
        this.Level = level;
        this.Xp = xp;
        this.Age = age;
        this.Hatched = hatched;
        this.Bond = bond;
        this.Upgrades = upgrades ?? new CreatureUpgrades();
        this.Gear = gear ?? new global::Worldloom.Features.Creatures.Domain.Gear();
    }

    /// <summary>
    /// Una cría recién salida de [egg] (§16.5): confianza plena, nivel 1,
    /// tamaño de cría y la variante rara 1 de cada 64.
    /// </summary>
    public static Companion Hatch(CreatureEgg egg, string name = null)
    {
        return new Companion(genome: CreatureGenome.Create(egg.Def, egg.Seed, growth: Growth.Step(0.0), rareOdds: Growth.RareChance), name: name ?? egg.Def.Name, age: 0.0, hatched: true, bond: BondRules.Hatched);
    }

    public static Companion FromJson(DartMap<string, object> j)
    {
        double? age = ((D.NumOrNull(j["age"])) is { } t1_ ? t1_ : default(double?));
        bool hatched = j["h"] is not null;
        return new Companion(genome: CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(D.ToInt((D.Num(j["n"])))), D.ToInt((D.Num(j["s"]))), growth: (age is null) ? 1.0 : Growth.Step(age.Value), rareOdds: hatched ? Growth.RareChance : CreatureGenomeLib.RareChance, coat: j["p"] is not null), name: ((string)j["name"]) ?? "", level: ((D.NumOrNull(j["lv"])) is { } t2_ ? D.ToInt(t2_) : default(long?)) ?? 1, xp: ((D.NumOrNull(j["xp"])) is { } t3_ ? D.ToInt(t3_) : default(long?)) ?? 0, age: age, hatched: hatched, bond: D.Clamp((double)(((D.NumOrNull(j["bond"])) is { } t4_ ? t4_ : default(double?)) ?? BondRules.Start), 0.0, 100.0), upgrades: CreatureUpgrades.FromJson(((D.AsMap<object, object>(j["up"])) is { } t5_ ? t5_.Cast<string, object>() : default(DartMap<string, object>))), gear: global::Worldloom.Features.Creatures.Domain.Gear.FromJson(j["gear"]));
    }

    public bool IsYoung
    {
        get => Age is not null;
    }

    /// <summary>Una cría no se monta hasta que es adulta (§16.5).</summary>
    public bool CanRide
    {
        get => Genome.Rideable;
    }

    /// <summary>'cría', 'joven' o 'adulta'.</summary>
    public string Stage
    {
        get => Growth.Stage(Age ?? Growth.AdultAt);
    }

    /// <summary>Si [grow] con [dt] cambiaría lo que se dibuja (sin crecer).</summary>
    public bool WouldChange(double dt)
    {
        double? a = Age;
        if (a is null)
        {
            return false;
        }
        return a.Value + dt >= Growth.AdultAt || (Growth.Step(a.Value + dt) != Genome.Growth);
    }

    /// <summary>
    /// Pasa [dt] s de juego. Devuelve true si cambió lo que se dibuja (un
    /// paso de 5 % de tamaño o la etapa siguiente): hay que rearmar la
    /// malla.
    /// </summary>
    public bool Grow(double dt)
    {
        double? a = Age;
        if (a is null)
        {
            return false;
        }
        double now = a.Value + dt;
        if (now >= Growth.AdultAt)
        {
            Age = null;
            var next = CreatureFamilyLib.SpeciesByNumber(Species.Adult ?? (-1));
            Genome = CreatureGenome.Create(next ?? Species, Genome.Seed, rareOdds: Genome.RareOdds, coat: Genome.Coat);
            return true;
        }
        Age = now;
        double step = Growth.Step(now);
        if (step == Genome.Growth)
        {
            return false;
        }
        Genome = CreatureGenome.Create(Species, Genome.Seed, growth: step, rareOdds: Genome.RareOdds, coat: Genome.Coat);
        return true;
    }

    /// <summary>Lleva el pelaje raro (`codice_v2.md` §2): se pone y se quita.</summary>
    public bool Coat
    {
        get => Genome.Coat;
        set
        {
            if (@value == Genome.Coat)
            {
                return;
            }
            Genome = CreatureGenome.Create(Species, Genome.Seed, growth: Genome.Growth, rareOdds: Genome.RareOdds, coat: @value);
        }
    }

    /// <summary>Experiencia para el nivel siguiente (0 en el máximo).</summary>
    public long XpToNext
    {
        get => (Level >= MaxLevel) ? 0L : 20 * Level;
    }

    /// <summary>
    /// Suma [points] de una pelea ganada (`combate.md` §8.5): también sube
    /// el vínculo (§17.4). Devuelve los niveles nuevos alcanzados.
    /// </summary>
    public DartList<long> GainXp(long points)
    {
        if (points > 0)
        {
            BondRules.FightWon(this);
        }
        if (Level >= MaxLevel)
        {
            Xp = 0L;
            return new DartList<long>();
        }
        Xp += points;
        DartList<long> reached = new DartList<long>();
        while (Level < MaxLevel && Xp >= 20 * Level)
        {
            Xp -= 20 * Level;
            Level++;
            reached.Add(Level);
        }
        if (Level >= MaxLevel)
        {
            Xp = 0L;
        }
        return reached;
    }

    /// <summary>Corazones llenos del vínculo (0–5).</summary>
    public long Hearts
    {
        get => global::Worldloom.Features.Creatures.Domain.Hearts.Of(Bond);
    }

    /// <summary>Los corazones en texto: `♥♥♥♡♡`.</summary>
    public string HeartsLabel
    {
        get => (DartString.Repeat("♥", Hearts)) + (DartString.Repeat("♡", (global::Worldloom.Features.Creatures.Domain.Hearts.Max - Hearts)));
    }

    /// <summary>Puntos de mejora libres.</summary>
    public long UpgradePoints
    {
        get => Upgrades.Points(Level);
    }

    /// <summary>Sube [stat] un rango si hay punto y el vínculo alcanza.</summary>
    public bool Raise(CreatureStat stat)
    {
        return Upgrades.Raise(stat, Level, Bond);
    }

    /// <summary>Se pone [id]. Devuelve (se pudo, lo que se quitó → al inventario).</summary>
    public (bool, string) Equip(string id, long? amulet = default)
    {
        (bool Ok, string Previous, GearRefusal Why) r = Gear.Equip(id, GearBody.Of(Species), amulet: amulet);
        return (r.Ok, r.Previous);
    }

    /// <summary>Quita lo de [slot] (vuelve al inventario).</summary>
    public string Unequip(GearSlot slot, long index = 0)
    {
        return Gear.Unequip(slot, index);
    }

    public SpeciesDef Species
    {
        get => Genome.Species;
    }

    /// <summary>Distancia a la que sigue al jugador (§7.2).</summary>
    public double FollowDistance
    {
        get => 1.5 + 1.2 * Genome.Size;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            l6_["n"] = Species.Number;
            l6_["s"] = Genome.Seed;
            l6_["name"] = Name;
            l6_["lv"] = Level;
            l6_["xp"] = Xp;
            if (Age is { } t7_) l6_["age"] = t7_;
            if (Hatched)
            {
                l6_["h"] = 1L;
            }
            if (Coat)
            {
                l6_["p"] = 1L;
            }
            l6_["bond"] = Bond;
            l6_["up"] = Upgrades.ToJson();
            l6_["gear"] = Gear.ToJson();
        });
    }
}

/// <summary>Cómo sube el vínculo de una compañera (`criaturas.md` §17.4).</summary>
public static partial class BondRules
{
    /// <summary>Domada por comida: el vínculo que tenía (al menos esto).</summary>
    public const double Start = 60.0;
    /// <summary>Absorbida tras pelear: 2 corazones (§17.3).</summary>
    public const double Absorbed = 40.0;
    /// <summary>Salida de un huevo: te conoce desde que nació.</summary>
    public const double Hatched = 80.0;
    public const double FavoriteFood = 4.0;
    public const double OtherFood = 1.0;
    public const double Fight = 3.0;
    /// <summary>+1 cada 2 min afuera o montada.</summary>
    public const double PerSecondOut = 0.008333333333333333;
    /// <summary>Cada cuánto vale darle de comer (s).</summary>
    public const double FoodCooldown = 10.0;

    public static void _add(Companion c, double d)
    {
        c.Bond = D.Clamp((double)(c.Bond + d), 0.0, 100.0);
    }

    /// <summary>
    /// Le das [given] (su favorita: [Companion.species]). Devuelve lo que
    /// sumó al vínculo (0 si aún no le toca: [sinceLast] &lt; 10 s).
    /// </summary>
    public static double Feed(Companion c, Food given, double sinceLast = 1000000000.0)
    {
        if (sinceLast < FoodCooldown)
        {
            return 0.0;
        }
        bool fav = given == c.Species.Favorite;
        double gain = fav ? FavoriteFood : OtherFood;
        _add(c, gain);
        return gain;
    }

    /// <summary>Ganó una pelea con ella afuera.</summary>
    public static void FightWon(Companion c)
    {
        _add(c, Fight);
    }

    /// <summary>[dt] s afuera o montada.</summary>
    public static void TimeOut(Companion c, double dt)
    {
        _add(c, PerSecondOut * dt);
    }
}

/// <summary>Dónde está parada (o montada) una criatura, para saber si puede salir.</summary>
public sealed partial class Terrain : DartEnum
{
    public static readonly Terrain Dry = new("dry", 0);
    public static readonly Terrain ShallowWater = new("shallowWater", 1);
    public static readonly Terrain DeepWater = new("deepWater", 2);

    public static readonly DartList<Terrain> Values = DartList<Terrain>.Unmodifiable(new Terrain[] { Dry, ShallowWater, DeepWater });

    private Terrain(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>El grupo del jugador (§7.1): 4 además del ave, el resto al establo.</summary>
public partial class CompanionParty
{
    public const long Size = 4;
    public readonly DartList<Companion> Party = new DartList<Companion>();
    public readonly DartList<Companion> Stable = new DartList<Companion>();
    /// <summary>Índice en [party] de la que está fuera (null: ninguna).</summary>
    public long? OutIndex;
    /// <summary>La última que salió (V la saca o la guarda).</summary>
    public long _last = 0;
    /// <summary>La última afuera fue el ave (V la invoca a ella, §7.1.1).</summary>
    public bool BirdLast = false;

    public CompanionParty()
    {
    }

    public static CompanionParty FromJson(DartMap<string, object> j)
    {
        var p = new CompanionParty();
        foreach (var c in ((D.AsList<object>(j["party"])) ?? new DartList<object>()))
        {
            p.Party.Add(Companion.FromJson((D.AsMap<object, object>(c)).Cast<string, object>()));
        }
        foreach (var c in ((D.AsList<object>(j["stable"])) ?? new DartList<object>()))
        {
            p.Stable.Add(Companion.FromJson((D.AsMap<object, object>(c)).Cast<string, object>()));
        }
        long? @out = ((D.NumOrNull(j["out"])) is { } t8_ ? D.ToInt(t8_) : default(long?));
        if ((@out is not null) && @out.Value >= 0 && @out.Value < p.Party.Length)
        {
            p.OutIndex = @out.Value;
        }
        p._last = D.Clamp((((D.NumOrNull(j["last"])) is { } t9_ ? D.ToInt(t9_) : default(long?)) ?? 0), 0L, D.Shl(1L, 20));
        p.BirdLast = j["bird"] is not null;
        return p;
    }

    /// <summary>La que V invoca: el índice de la última compañera.</summary>
    public long Last
    {
        get => Party.IsEmpty ? 0L : D.Clamp(_last, 0L, Party.Length - 1);
    }

    public Companion Out
    {
        get => (OutIndex is null) ? (Companion)(null) : (Companion)(Party[OutIndex.Value]);
    }

    /// <summary>Suma una recién domada: al grupo si hay lugar, si no al establo.</summary>
    public void Add(Companion c)
    {
        if (Party.Length < Size)
        {
            Party.Add(c);
        }
        else
        {
            Stable.Add(c);
        }
    }

    /// <summary>V: saca la última o guarda la que está fuera.</summary>
    public Companion Toggle()
    {
        if (OutIndex is not null)
        {
            OutIndex = null;
            return null;
        }
        if (Party.IsEmpty)
        {
            return null;
        }
        OutIndex = Last;
        BirdLast = false;
        return Out;
    }

    /// <summary>La equipada (§7.4): la que V llama. null: el ave.</summary>
    public Companion Equipped
    {
        get => Out ?? ((BirdLast || Party.IsEmpty) ? (Companion)(null) : Party[Last]);
    }

    /// <summary>
    /// Equipa [c] (null: el ave). Una del establo entra al grupo; con el grupo
    /// lleno, cambia lugar con la equipada, que va al establo.
    /// </summary>
    public void Equip(Companion c)
    {
        if (c is null)
        {
            BirdLast = true;
            return;
        }
        long i = Party.IndexOf(c);
        if (i < 0)
        {
            long s = Stable.IndexOf(c);
            if (s < 0)
            {
                return;
            }
            if (Party.Length < Size)
            {
                Stable.RemoveAt(s);
                Party.Add(c);
                i = Party.Length - 1;
            }
            else
            {
                i = Last;
                if (OutIndex == i)
                {
                    OutIndex = null;
                }
                Stable[s] = Party[i];
                Party[i] = c;
            }
        }
        _last = i;
        BirdLast = false;
    }

    /// <summary>
    /// Saca la [index] del grupo. Devuelve false si no puede estar ahí (§7.4).
    /// </summary>
    public bool Choose(long index, Terrain here)
    {
        if (index < 0 || index >= Party.Length)
        {
            return false;
        }
        if (!CanBeAt(Party[index].Species, here))
        {
            return false;
        }
        OutIndex = index;
        _last = index;
        BirdLast = false;
        return true;
    }

    /// <summary>
    /// Una acuática no sale en tierra seca; una terrestre sí sale en el agua
    /// (va lenta), salvo que sea honda y la saques montado.
    /// </summary>
    public static bool CanBeAt(SpeciesDef s, Terrain here)
    {
        bool swims = (s.Mount == MountKind.Water) || s.Aquatic;
        return ((bool)(here switch
        {
            var c10_ when c10_ == Terrain.Dry => !swims,
            var c11_ when c11_ == Terrain.ShallowWater => true,
            var c12_ when c12_ == Terrain.DeepWater => swims || (s.Mount == MountKind.Amphibious) || (s.Mount == MountKind.Air),
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l13_ =>
        {
            l13_["v"] = 1L;
            l13_["party"] = D.Build(new DartList<DartMap<string, object>>(), l14_ =>
            {
                foreach (var c in Party)
                {
                    l14_.Add(c.ToJson());
                }
            });
            l13_["stable"] = D.Build(new DartList<DartMap<string, object>>(), l15_ =>
            {
                foreach (var c in Stable)
                {
                    l15_.Add(c.ToJson());
                }
            });
            if (OutIndex is { } t16_) l13_["out"] = t16_;
            l13_["last"] = _last;
            if (BirdLast)
            {
                l13_["bird"] = 1L;
            }
        });
    }
}

/// <summary>Velocidad de una montura en el agua (§7.3, §4.4 del paraguas).</summary>
public static partial class MountWater
{
    /// <summary>Una acuática en tierra se arrastra al 15 %.</summary>
    public const double WaterMountOnLand = 0.15;

    /// <summary>
    /// Factor de velocidad de una terrestre según la hondura relativa a su
    /// altura de lomo (0 = seco, 1 = el agua le llega al lomo).
    /// </summary>
    public static double LandMountInWater(double depthOverBack)
    {
        if (depthOverBack <= 0L)
        {
            return 1.0;
        }
        // Patas (~0,35 del lomo) 70 %, pecho (~0,7) 35 %, lomo (1) 10 %.
        var pts = DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (0.0, 1.0),
            (0.35, 0.7),
            (0.7, 0.35),
            (1.0, 0.1),
        });
        for (long i = 1; i < pts.Length; i++)
        {
            var (x1, y1) = pts[i];
            if (depthOverBack <= x1)
            {
                var (x0, y0) = pts[i - 1];
                double t = (depthOverBack - x0) / (x1 - x0);
                return y0 + (y1 - y0) * t;
            }
        }
        return 0.1;
    }

    /// <summary>Factor de velocidad de [s] según dónde está.</summary>
    public static double Factor(SpeciesDef s, Terrain here, double depthOverBack)
    {
        bool swims = (s.Mount == MountKind.Water) || s.Aquatic;
        if (s.Mount == MountKind.Amphibious)
        {
            return 0.6;
        }
        if (swims)
        {
            return (here == Terrain.Dry) ? WaterMountOnLand : 1.0;
        }
        return LandMountInWater(System.Math.Max(0.0, depthOverBack));
    }
}
