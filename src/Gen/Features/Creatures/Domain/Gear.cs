// Traducido de features/creatures/domain/gear.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Las ranuras del equipo de cualquier criatura (`fauna_por_planeta.md`
/// §5): silla, alforjas y dos amuletos. Sirve igual para el ave, una
/// montura de tierra o agua y una compañera que solo te sigue.
/// </summary>
public sealed partial class GearSlot : DartEnum
{
    public static readonly GearSlot Saddle = new("saddle", 0);
    public static readonly GearSlot Bags = new("bags", 1);
    public static readonly GearSlot Amulet = new("amulet", 2);

    public static readonly DartList<GearSlot> Values = DartList<GearSlot>.Unmodifiable(new GearSlot[] { Saddle, Bags, Amulet });

    private GearSlot(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// A quién le va una pieza (§5): a cualquiera, por tipo de cuerpo o a una
/// especie del Códice.
/// </summary>
public sealed partial class GearFit : DartEnum
{
    public static readonly GearFit Any = new("any", 0);
    public static readonly GearFit Flyer = new("flyer", 1);
    public static readonly GearFit Swimmer = new("swimmer", 2);
    public static readonly GearFit Species = new("species", 3);

    public static readonly DartList<GearFit> Values = DartList<GearFit>.Unmodifiable(new GearFit[] { Any, Flyer, Swimmer, Species });

    private GearFit(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lo que importa del cuerpo para el equipo: si vuela, si nada, si se
/// monta y su número del Códice (0: el ave del jugador).
/// </summary>
public partial class GearBody
{
    /// <summary>El ave del jugador: vuela y se monta.</summary>
    public static readonly GearBody Bird = new GearBody(flies: true, rideable: true);
    public readonly bool Flies;
    public readonly bool Swims;
    public readonly bool Rideable;
    public readonly long Species;

    public GearBody(bool flies = false, bool swims = false, bool rideable = false, long species = 0)
    {
        this.Flies = flies;
        this.Swims = swims;
        this.Rideable = rideable;
        this.Species = species;
    }

    public static GearBody Of(SpeciesDef s)
    {
        return new GearBody(flies: (s.Mount == MountKind.Air) || s.Wings, swims: s.Aquatic || (s.Mount == MountKind.Water) || (s.Mount == MountKind.Amphibious), rideable: s.Rideable, species: s.Number);
    }
}

/// <summary>
/// Lo que cambia el equipo puesto. Todo vale 1 (o 0) sin nada; varias
/// piezas se multiplican. Lo leen la estamina de montura
/// (`loop_criaturas.md` §4.2), el vuelo, el nado y la pelea.
/// </summary>
public partial class GearEffects
{
    /// <summary>× de la estamina del impulso (silla: 0,85).</summary>
    public readonly double SprintCost;
    public readonly long ExtraSlots;
    /// <summary>× de la recarga de la estamina (amuleto de brío: 1,25).</summary>
    public readonly double StaminaRegen;
    /// <summary>× de la estamina máxima (amuleto de aliento: 1,2).</summary>
    public readonly double MaxStamina;
    /// <summary>× de lo que cae planeando (amuleto de planeo: 0,8).</summary>
    public readonly double GlideSink;
    /// <summary>× de la rapidez nadando (aletas).</summary>
    public readonly double SwimSpeed;
    /// <summary>× de la rapidez corriendo y montada.</summary>
    public readonly double Speed;
    /// <summary>× del daño de sus técnicas.</summary>
    public readonly double Damage;
    /// <summary>× del daño que recibe.</summary>
    public readonly double DamageTaken;
    /// <summary>× de la carga de la habilidad que sueltas (Q).</summary>
    public readonly double AbilityCharge;
    /// <summary>× de la recuperación de aguante fuera de pelea.</summary>
    public readonly double Recovery;

    public GearEffects(double sprintCost = 1.0, long extraSlots = 0, double staminaRegen = 1.0, double maxStamina = 1.0, double glideSink = 1.0, double swimSpeed = 1.0, double speed = 1.0, double damage = 1.0, double damageTaken = 1.0, double abilityCharge = 1.0, double recovery = 1.0)
    {
        this.SprintCost = sprintCost;
        this.ExtraSlots = extraSlots;
        this.StaminaRegen = staminaRegen;
        this.MaxStamina = maxStamina;
        this.GlideSink = glideSink;
        this.SwimSpeed = swimSpeed;
        this.Speed = speed;
        this.Damage = damage;
        this.DamageTaken = damageTaken;
        this.AbilityCharge = abilityCharge;
        this.Recovery = recovery;
    }

    public static GearEffects operator *(GearEffects a, GearEffects b) => a.OpMultiply(b);
    public GearEffects OpMultiply(GearEffects o)
    {
        return new GearEffects(sprintCost: SprintCost * o.SprintCost, extraSlots: ExtraSlots + o.ExtraSlots, staminaRegen: StaminaRegen * o.StaminaRegen, maxStamina: MaxStamina * o.MaxStamina, glideSink: GlideSink * o.GlideSink, swimSpeed: SwimSpeed * o.SwimSpeed, speed: Speed * o.Speed, damage: Damage * o.Damage, damageTaken: DamageTaken * o.DamageTaken, abilityCharge: AbilityCharge * o.AbilityCharge, recovery: Recovery * o.Recovery);
    }
}

/// <summary>Una pieza de equipo: datos fijos.</summary>
public partial class GearPiece
{
    public readonly string Id;
    public readonly string Name;
    public readonly GearSlot Slot;
    /// <summary>Qué hace, para el panel.</summary>
    public readonly string Effect;
    public readonly GearEffects Fx;
    public readonly GearFit Fit;
    /// <summary>Con [GearFit.species]: el número del Códice.</summary>
    public readonly long Species;

    public GearPiece(string id, string name, GearSlot slot, string effect, GearEffects fx, GearFit fit = null, long species = 0)
    {
        fit ??= GearFit.Any;
        this.Id = id;
        this.Name = name;
        this.Slot = slot;
        this.Effect = effect;
        this.Fx = fx;
        this.Fit = fit;
        this.Species = species;
    }

    public bool Fits(GearBody b)
    {
        if ((Slot == GearSlot.Saddle) && (!b.Rideable))
        {
            return false;
        }
        return ((bool)(Fit switch
        {
            var c1_ when c1_ == GearFit.Any => true,
            var c2_ when c2_ == GearFit.Flyer => b.Flies,
            var c3_ when c3_ == GearFit.Swimmer => b.Swims,
            var c4_ when c4_ == GearFit.Species => b.Species == Species,
        }));
    }

    /// <summary>Para quién es, para el panel («para voladoras»).</summary>
    public string ForWhom
    {
        get => ((string)(Fit switch
        {
            var c5_ when c5_ == GearFit.Any => "",
            var c6_ when c6_ == GearFit.Flyer => "para voladoras",
            var c7_ when c7_ == GearFit.Swimmer => "para nadadoras",
            var c8_ when c8_ == GearFit.Species => "solo su especie",
        }));
    }
}

/// <summary>
/// Los ids y el catálogo (§5). Los de la montura del ave conservan su id
/// (las partidas los guardan); las piezas de compañera de `criaturas.md`
/// §17.7 entran como sillas y amuletos.
/// </summary>
public static partial class GearItems
{
    public const string Silla = "silla_montura";
    public const string Alforjas = "alforjas";
    /// <summary>El amuleto de brío (antes «de saciedad»). Mismo id por las partidas.</summary>
    public const string AmuletoSaciedad = "amuleto_saciedad";
    public const string AmuletoAliento = "amuleto_aliento";
    public const string AmuletoPlaneo = "amuleto_planeo";
    // Por tipo de cuerpo (§5).
    public const string ArnesVuelo = "arnes_vuelo";
    public const string Aletas = "aletas";
    // De compañera (`criaturas.md` §17.7).
    public const string SillaCuero = "silla_cuero";
    // De compañera (`criaturas.md` §17.7).
    public const string SillaViaje = "silla_viaje";
    // De compañera (`criaturas.md` §17.7).
    public const string SillaJuncos = "silla_juncos";
    // De compañera (`criaturas.md` §17.7).
    public const string TesteraCorteza = "testera_corteza";
    // De compañera (`criaturas.md` §17.7).
    public const string PetoEscamas = "peto_escamas";
    // De compañera (`criaturas.md` §17.7).
    public const string Cascabel = "cascabel";
    // De compañera (`criaturas.md` §17.7).
    public const string CintaRoja = "cinta_roja";
    // De compañera (`criaturas.md` §17.7).
    public const string SemillaViva = "semilla_viva";
    // Por especie: raras del Códice.
    public const string YugoBronce = "yugo_bronce";
    // Por especie: raras del Códice.
    public const string BridasNube = "bridas_nube";
    // Por especie: raras del Códice.
    public const string VeloMarea = "velo_marea";
    public static readonly DartList<string> Amulets = DartList<string>.Unmodifiable(new string[] { AmuletoSaciedad, AmuletoAliento, AmuletoPlaneo });
    public static readonly DartList<GearPiece> All = DartList<GearPiece>.Unmodifiable(new GearPiece[]
    {
        new GearPiece(Silla, "Silla de montura", GearSlot.Saddle, "el impulso gasta 15 % menos", new GearEffects(sprintCost: 0.85)),
        new GearPiece(SillaCuero, "Silla de cuero", GearSlot.Saddle, "estamina +15 %", new GearEffects(maxStamina: 1.15)),
        new GearPiece(SillaViaje, "Silla de viaje", GearSlot.Saddle, "rapidez montada +8 %", new GearEffects(speed: 1.08)),
        new GearPiece(SillaJuncos, "Silla de juncos", GearSlot.Saddle, "recarga la estamina 25 % más rápido", new GearEffects(staminaRegen: 1.25)),
        new GearPiece(ArnesVuelo, "Arnés de vuelo", GearSlot.Saddle, "el impulso gasta 10 % menos y planea más lejos", new GearEffects(sprintCost: 0.9, glideSink: 0.85), fit: GearFit.Flyer),
        new GearPiece(YugoBronce, "Yugo de bronce", GearSlot.Saddle, "recibe 15 % menos daño y estamina +10 %", new GearEffects(damageTaken: 0.85, maxStamina: 1.1), fit: GearFit.Species, species: 72L),
        new GearPiece(BridasNube, "Bridas de nube", GearSlot.Saddle, "el impulso gasta 20 % menos y planea mucho más lejos", new GearEffects(sprintCost: 0.8, glideSink: 0.7), fit: GearFit.Species, species: 68L),
        new GearPiece(VeloMarea, "Velo de marea", GearSlot.Amulet, "nada 25 % más rápido", new GearEffects(swimSpeed: 1.25), fit: GearFit.Species, species: 25L),
        new GearPiece(Alforjas, "Alforjas", GearSlot.Bags, "casillas para cargar", new GearEffects()),
        new GearPiece(AmuletoSaciedad, "Amuleto de brío", GearSlot.Amulet, "recarga la estamina 25 % más rápido", new GearEffects(staminaRegen: 1.25)),
        new GearPiece(AmuletoAliento, "Amuleto de aliento", GearSlot.Amulet, "20 % más de aliento", new GearEffects(maxStamina: 1.2)),
        new GearPiece(AmuletoPlaneo, "Amuleto de planeo", GearSlot.Amulet, "planea más lejos", new GearEffects(glideSink: 0.8), fit: GearFit.Flyer),
        new GearPiece(Aletas, "Aletas", GearSlot.Amulet, "nada 15 % más rápido", new GearEffects(swimSpeed: 1.15), fit: GearFit.Swimmer),
        new GearPiece(TesteraCorteza, "Testera de corteza", GearSlot.Amulet, "recibe 10 % menos daño", new GearEffects(damageTaken: 0.9)),
        new GearPiece(PetoEscamas, "Peto de escamas", GearSlot.Amulet, "recibe 20 % menos daño, rapidez −5 %", new GearEffects(damageTaken: 0.8, speed: 0.95)),
        new GearPiece(Cascabel, "Cascabel", GearSlot.Amulet, "la habilidad que sueltas carga +20 %", new GearEffects(abilityCharge: 1.2)),
        new GearPiece(CintaRoja, "Cinta roja", GearSlot.Amulet, "daño de sus técnicas +10 %", new GearEffects(damage: 1.1)),
        new GearPiece(SemillaViva, "Semilla viva", GearSlot.Amulet, "recupera aguante el doble fuera de pelea", new GearEffects(recovery: 2.0)),
    });
    public static readonly DartMap<string, GearPiece> _byId = D.Build(new DartMap<string, GearPiece>(), l9_ =>
    {
        foreach (var g in All)
        {
            l9_[g.Id] = g;
        }
    });

    public static GearPiece ById(string id)
    {
        return (id is null) ? (GearPiece)(null) : (GearPiece)(_byId[id]);
    }

    public static GearSlot SlotOf(string id)
    {
        return (_byId[id] is { } t10_ ? t10_.Slot : default(GearSlot));
    }

    /// <summary>
    /// La pieza rara de la especie [number] (premio al estudiarla en el
    /// Códice, §5), o null si no tiene.
    /// </summary>
    public static GearPiece ForSpecies(long number)
    {
        foreach (var g in All)
        {
            if ((g.Fit == GearFit.Species) && (g.Species == number))
            {
                return g;
            }
        }
        return null;
    }

    /// <summary>Las piezas de [slot] que le van a [body].</summary>
    public static DartList<GearPiece> Options(GearSlot slot, GearBody body)
    {
        return D.Build(new DartList<GearPiece>(), l11_ =>
        {
            foreach (var g in All)
            {
                if ((g.Slot == slot) && g.Fits(body))
                {
                    l11_.Add(g);
                }
            }
        });
    }

    /// <summary>Nombre de la ranura, para el panel.</summary>
    public static string Label(GearSlot s)
    {
        return ((string)(s switch
        {
            var c12_ when c12_ == GearSlot.Saddle => "Silla",
            var c13_ when c13_ == GearSlot.Bags => "Alforjas",
            var c14_ when c14_ == GearSlot.Amulet => "Amuleto",
        }));
    }
}

/// <summary>Por qué no se pudo poner una pieza.</summary>
public sealed partial class GearRefusal : DartEnum
{
    public static readonly GearRefusal NotGear = new("notGear", 0);
    public static readonly GearRefusal DoesNotFit = new("doesNotFit", 1);
    public static readonly GearRefusal Duplicate = new("duplicate", 2);

    public static readonly DartList<GearRefusal> Values = DartList<GearRefusal>.Unmodifiable(new GearRefusal[] { NotGear, DoesNotFit, Duplicate });

    private GearRefusal(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El equipo de una criatura (§5): silla, alforjas, dos amuletos y lo
/// que llevan las alforjas. Uno por criatura (el ave del jugador y cada
/// compañera). Serializable; lee los dos formatos viejos.
/// </summary>
public partial class Gear
{
    public const long AmuletSlots = 2;
    public const long BagSlots = 10;
    /// <summary>Casillas que suma una compañera de carga afuera (`granja.md` §9.2).</summary>
    public const long HelperSlots = 4;
    public string Saddle;
    public string BagsWorn;
    public readonly DartList<string> Amulets = DartList<string>.Filled(AmuletSlots, null);
    /// <summary>
    /// Las casillas de las alforjas (solo valen con alforjas puestas). Las
    /// últimas [helperSlots] solo se llenan con [carrier].
    /// </summary>
    public readonly Inventory Bags = new Inventory(size: BagSlots + HelperSlots);
    /// <summary>Va afuera una compañera que carga (la engancha la granja).</summary>
    public bool Carrier = false;

    public Gear()
    {
    }

    public static Gear FromJson(object m)
    {
        var o15_ = new Gear();
        o15_.LoadJson(m);
        return o15_;
    }

    public bool HasBags
    {
        get => BagsWorn is not null;
    }

    public bool IsEmpty
    {
        get => (Saddle is null) && (BagsWorn is null) && Amulets.Every((string a) => a is null);
    }

    /// <summary>Lo puesto en [slot] ([index]: el amuleto).</summary>
    public string Worn(GearSlot slot, long index = 0)
    {
        return ((string)(slot switch
        {
            var c16_ when c16_ == GearSlot.Saddle => Saddle,
            var c17_ when c17_ == GearSlot.Bags => BagsWorn,
            var c18_ when c18_ == GearSlot.Amulet => Amulets[index],
        }));
    }

    /// <summary>Si lleva [id] en alguna ranura.</summary>
    public bool Wears(string id)
    {
        return (Saddle == id) || (BagsWorn == id) || Amulets.Contains(id);
    }

    /// <summary>Todo lo puesto.</summary>
    public IEnumerable<string> AllWorn
    {
        get => D.Build(new DartList<string>(), l19_ =>
        {
            if (Saddle is { } t20_) l19_.Add(t20_);
            if (BagsWorn is { } t21_) l19_.Add(t21_);
            foreach (var a in Amulets)
            {
                if (a is { } t22_) l19_.Add(t22_);
            }
        });
    }

    /// <summary>
    /// Pone [id] en [body]. El amuleto va al primer hueco, o a [amulet] si
    /// se dice (o al primero si los dos están llenos). Devuelve lo que se
    /// quitó (vuelve al inventario).
    /// </summary>
    public (bool Ok, string Previous, GearRefusal Why) Equip(string id, GearBody body, long? amulet = default)
    {
        var p = GearItems.ById(id);
        if (p is null)
        {
            return (Ok: false, Previous: (string)(null), Why: GearRefusal.NotGear);
        }
        if (!p.Fits(body))
        {
            return (Ok: false, Previous: (string)(null), Why: GearRefusal.DoesNotFit);
        }
        switch (p.Slot)
        {
            case var c23_ when c23_ == GearSlot.Saddle:
                var prev = Saddle;
                Saddle = id;
                return (Ok: true, Previous: prev, Why: (GearRefusal)(null));
            case var c24_ when c24_ == GearSlot.Bags:
                var prev2 = BagsWorn;
                BagsWorn = id;
                return (Ok: true, Previous: prev2, Why: (GearRefusal)(null));
            case var c25_ when c25_ == GearSlot.Amulet:
                long i = amulet ?? System.Math.Max(0L, Amulets.IndexOf(null));
                // Dos iguales no suman: el mismo amuleto, una vez.
                for (long k = 0; k < AmuletSlots; k++)
                {
                    if ((k != i) && (Amulets[k] == id))
                    {
                        return (Ok: false, Previous: (string)(null), Why: GearRefusal.Duplicate);
                    }
                }
                var prev3 = Amulets[i];
                Amulets[i] = id;
                return (Ok: true, Previous: prev3, Why: (GearRefusal)(null));
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Saca lo de [slot] ([index]: el amuleto). Las alforjas con cosas no
    /// se sacan.
    /// </summary>
    public string Unequip(GearSlot slot, long index = 0)
    {
        switch (slot)
        {
            case var c26_ when c26_ == GearSlot.Saddle:
                var id = Saddle;
                Saddle = null;
                return id;
            case var c27_ when c27_ == GearSlot.Bags:
                if (!Bags.IsEmpty)
                {
                    return null;
                }
                var id2 = BagsWorn;
                BagsWorn = null;
                return id2;
            case var c28_ when c28_ == GearSlot.Amulet:
                var id3 = Amulets[index];
                Amulets[index] = null;
                return id3;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Casillas que se pueden llenar ahora.</summary>
    public long OpenSlots
    {
        get => BagSlots + (Carrier ? HelperSlots : 0L);
    }

    /// <summary>
    /// Casillas que se muestran: las abiertas y las cerradas que aún tienen
    /// algo.
    /// </summary>
    public long ShownSlots
    {
        get
        {
            long n = OpenSlots;
            for (long i = n; i < Bags.Size; i++)
            {
                if (Bags.Slots[i] is not null)
                {
                    n = i + 1;
                }
            }
            return n;
        }
    }

    /// <summary>Cuántos [id] caben en las alforjas.</summary>
    public long BagRoom(string id)
    {
        long cap = Items.Of(id).Stack;
        long n = 0;
        for (long i = 0; i < Bags.Size; i++)
        {
            var s = Bags.Slots[i];
            if (s is null)
            {
                if (i < OpenSlots)
                {
                    n += cap;
                }
            }
            else if (s.Id == id)
            {
                n += cap - s.Count;
            }
        }
        return n;
    }

    /// <summary>Guarda [n] de [id] (hasta [bagRoom]); devuelve cuántos entraron.</summary>
    public long PutInBags(string id, long n)
    {
        long cap = Items.Of(id).Stack;
        long left = System.Math.Min(n, BagRoom(id));
        long put0 = left;
        for (long i = 0; i < Bags.Size && left > 0; i++)
        {
            var s = Bags.Slots[i];
            if ((s is null) || (s.Id != id) || s.Count >= cap)
            {
                continue;
            }
            long k = System.Math.Min(cap - s.Count, left);
            Bags.Slots[i] = s.WithCount(s.Count + k);
            left -= k;
        }
        for (long i = 0; i < OpenSlots && left > 0; i++)
        {
            if (Bags.Slots[i] is not null)
            {
                continue;
            }
            long k = System.Math.Min(cap, left);
            Bags.Slots[i] = new ItemStack(id, k);
            left -= k;
        }
        if (put0 > 0)
        {
            Bags.Revision++;
        }
        return put0 - left;
    }

    /// <summary>Todo lo puesto junto.</summary>
    public GearEffects Effects
    {
        get
        {
            var fx = new GearEffects(extraSlots: HasBags ? OpenSlots : 0L);
            foreach (var id in AllWorn)
            {
                var p = GearItems.ById(id);
                if (p is not null)
                {
                    fx = fx * p.Fx;
                }
            }
            return fx;
        }
    }

    /// <summary>Lo que da lo puesto, en una línea (para el panel).</summary>
    public string Describe()
    {
        var @out = D.Build(new DartList<string>(), l29_ =>
        {
            foreach (var id in AllWorn)
            {
                if (GearItems.ById(id) is var s30_ && s30_ is { } t31_ && t31_ is var p && (p.Slot != GearSlot.Bags))
                {
                    l29_.Add(p.Effect);
                }
            }
            if (HasBags)
            {
                l29_.Add($"{OpenSlots} casillas más");
            }
        });
        return @out.IsEmpty ? "Sin equipo" : @out.Join("  ·  ");
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "puesto", D.Build(new DartMap<string, object>(), l32_ =>
            {
                if (Saddle is { } t33_) l32_["saddle"] = t33_;
                if (BagsWorn is { } t34_) l32_["bags"] = t34_;
                l32_["amuletos"] = D.Build(new DartList<string>(), l35_ =>
                {
                    l35_.AddAll(Amulets);
                });
            }) },
            { "alforjas", Bags.ToJson() },
        };
    }

    /// <summary>
    /// Lee el formato de ahora y los dos viejos: el del ave (`MountGear`:
    /// `puesto` con un solo `amulet`) y el de compañera (`CreatureLoadout`:
    /// `saddle`, `armor`, `charm`; la protección y el amuleto pasan a los
    /// dos amuletos).
    /// </summary>
    public void LoadJson(object m)
    {
        Saddle = null;
        BagsWorn = null;
        Amulets.FillRange(0L, AmuletSlots, null);
        if (!(D.IsMap(m)))
        {
            return;
        }
        string known(object v)
        {
            return ((v is string) && (GearItems.ById(((string)v)) is not null)) ? (string)(((string)v)) : (string)(null);
        }
        var p = D.AsMap<object, object>(m)["puesto"];
        if (D.IsMap(p))
        {
            Saddle = known(D.AsMap<object, object>(p)["saddle"]);
            BagsWorn = known(D.AsMap<object, object>(p)["bags"]);
            var list = D.AsMap<object, object>(p)["amuletos"];
            if (D.IsList(list))
            {
                for (long i = 0; i < AmuletSlots && i < D.AsList<object>(list).Length; i++)
                {
                    Amulets[i] = known(D.AsList<object>(list)[i]);
                }
            }
            else
            {
                Amulets[0] = known(D.AsMap<object, object>(p)["amulet"]);
            }
            Bags.LoadJson(D.AsMap<object, object>(m)["alforjas"]);
            return;
        }
        // Compañera de antes (`criaturas.md` §17.7).
        Saddle = known(D.AsMap<object, object>(m)["saddle"]);
        Amulets[0] = known(D.AsMap<object, object>(m)["armor"]);
        Amulets[1] = known(D.AsMap<object, object>(m)["charm"]);
    }
}
