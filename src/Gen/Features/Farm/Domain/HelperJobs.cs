// Traducido de features/farm/domain/helper_jobs.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Las tareas de las ayudantes en la granja (`granja.md` §9.1). El orden
/// es el de la lista de tareas al asignar (§9.2).
/// </summary>
public sealed partial class FarmJob : DartEnum
{
    /// <summary>Ara las celdas con estaca (Tierra o Piedra; la gente).</summary>
    public static readonly FarmJob Till = new("till", 0);
    /// <summary>Siembra lo arado vacío con su plan, del saco de semillas (Planta).</summary>
    public static readonly FarmJob Sow = new("sow", 1);
    /// <summary>Riega la huerta (elemento Agua).</summary>
    public static readonly FarmJob Water = new("water", 2);
    /// <summary>Cosecha lo maduro y vuelve a sembrar (elemento Planta).</summary>
    public static readonly FarmJob Cultivate = new("cultivate", 3);
    /// <summary>
    /// Cuida los animales: lleva los productos de los corrales al cofre
    /// (montables de tierra, anfibias o grandes; antes «Cargar»).
    /// </summary>
    public static readonly FarmJob Carry = new("carry", 4);
    /// <summary>Piedra, pedernal y cristal (Tierra o Piedra; antes «traer piedras»).</summary>
    public static readonly FarmJob Mine = new("mine", 5);
    /// <summary>Un pez por vuelta si hay agua cerca (acuáticas o montura de agua).</summary>
    public static readonly FarmJob Fish = new("fish", 6);
    /// <summary>Mesa de trabajo (Planta o Tierra; carpinteras).</summary>
    public static readonly FarmJob Bench = new("bench", 7);
    /// <summary>Horno o fundición (Fuego; herreras).</summary>
    public static readonly FarmJob Smelt = new("smelt", 8);
    /// <summary>Yunque (Piedra, o Fuego y grande; herreras).</summary>
    public static readonly FarmJob Forge = new("forge", 9);
    /// <summary>Telar (Planta o Viento: fibras y plumas; tejedoras).</summary>
    public static readonly FarmJob Weave = new("weave", 10);
    /// <summary>
    /// Leñera: madera para el horno (Tierra, Piedra o grande; la gente de
    /// campo y las carpinteras, con hacha; `progresion_y_automatizacion.md`
    /// §4.1).
    /// </summary>
    public static readonly FarmJob Chop = new("chop", 11);

    public static readonly DartList<FarmJob> Values = DartList<FarmJob>.Unmodifiable(new FarmJob[] { Till, Sow, Water, Cultivate, Carry, Mine, Fish, Bench, Smelt, Forge, Weave, Chop });

    private FarmJob(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las estaciones donde fabrican las ayudantes (§9.7). El nombre es el
/// que usa la cola de pedidos de Recursos.
/// </summary>
public sealed partial class CraftStation : DartEnum
{
    public static readonly CraftStation Bench = new("bench", 0);
    public static readonly CraftStation Kiln = new("kiln", 1);
    public static readonly CraftStation Loom = new("loom", 2);
    public static readonly CraftStation Anvil = new("anvil", 3);
    public static readonly CraftStation Woodpile = new("woodpile", 4);

    public static readonly DartList<CraftStation> Values = DartList<CraftStation>.Unmodifiable(new CraftStation[] { Bench, Kiln, Loom, Anvil, Woodpile });

    private CraftStation(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>El oficio de la gente contratada (§9.7). Se guarda con su nombre.</summary>
public sealed partial class HandTrade : DartEnum
{
    /// <summary>La huerta y los animales (lo de antes de §9.7).</summary>
    public static readonly HandTrade Campo = new("campo", 0);
    /// <summary>Horno y yunque.</summary>
    public static readonly HandTrade Herreria = new("herreria", 1);
    /// <summary>Telar.</summary>
    public static readonly HandTrade Tejido = new("tejido", 2);
    /// <summary>Mesa de trabajo.</summary>
    public static readonly HandTrade Carpinteria = new("carpinteria", 3);

    public static readonly DartList<HandTrade> Values = DartList<HandTrade>.Unmodifiable(new HandTrade[] { Campo, Herreria, Tejido, Carpinteria });

    private HandTrade(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La tarea asignada a una ayudante (§9.2): todo lo que sabe, una de sus
/// aptitudes o descansa. Se guarda como texto: `todo`, el nombre de la
/// tarea (`water`…) o `descansa`.
/// </summary>
public static partial class HelperTask
{
    public const string All = "todo";
    public const string Rest = "descansa";
}

/// <summary>
/// Qué hace cada compañera, cuánto y cómo se dice. Dart puro: no lee la
/// compañera entera (nivel y corazones llegan como números), así sirve
/// igual con la doma de hoy y la que venga.
/// </summary>
public static partial class HelperJobs
{
    /// <summary>Las grandes cargan aunque no se monten (tamaño en u).</summary>
    public const double CarrySize = 0.7;
    /// <summary>Tope trabajando por base (`mundo_vivo.md` §5.3).</summary>
    public const long MaxPerBase = 10;
    /// <summary>Vínculo: +1 cada tantas vueltas trabajando.</summary>
    public const long TripsPerBond = 10;
    /// <summary>Agua a ≤ esto del centro de la base para pescar (u).</summary>
    public const double FishReach = 30.0;
    /// <summary>Afuera contigo: la ventana de clavar de la pesca, 25 % más ancha.</summary>
    public const double FishingBonus = 0.25;
    /// <summary>
    /// Afuera contigo: uno de cada tantos bloques que rompes con el pico da
    /// uno más (la que mina).
    /// </summary>
    public const long MineEvery = 3;
    /// <summary>
    /// Lo que sabe hacer toda la gente contratada (§9.4): la huerta y los
    /// animales, no minar ni pescar.
    /// </summary>
    public static readonly DartSet<FarmJob> People = DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Till, FarmJob.Sow, FarmJob.Water, FarmJob.Cultivate, FarmJob.Carry });
    /// <summary>La gente trabaja como una compañera de este nivel.</summary>
    public const long PeopleLevel = 10;
    /// <summary>Gente por base (§9.1).</summary>
    public const long PeoplePerBase = 3;
    /// <summary>Estacas que ara cada ayudante por vuelta de 120 s (§9.3).</summary>
    public const long TillPerTrip = 4;
    /// <summary>Tope de cada semilla en el saco de la base.</summary>
    public const long SackMax = 30;
    /// <summary>Semillas que se guardan en el saco con un clic (§9.2).</summary>
    public const long SackPut = 5;
    /// <summary>La tarea de «¿despedir?» (solo la gente; no se guarda).</summary>
    public const string Fire = "despedir";

    /// <summary>El bloque número [broken] (desde 1) da uno más.</summary>
    public static bool MineBonus(long broken)
    {
        return broken > 0 && ((D.Mod(broken, MineEvery)) == 0);
    }

    /// <summary>Las aptitudes de una especie: salen de su elemento y su forma.</summary>
    public static DartSet<FarmJob> Of(IEnumerable<CreatureElement> elements, MountKind mount, bool aquatic, double size)
    {
        return D.Build(new DartSet<FarmJob>(), l1_ =>
        {
            foreach (var e in elements)
            {
                l1_.AddAll(((DartList<FarmJob>)(e switch
                {
                    var c2_ when c2_ == CreatureElement.Water => DartList<FarmJob>.Unmodifiable(new FarmJob[] { FarmJob.Water }),
                    var c3_ when c3_ == CreatureElement.Plant => DartList<FarmJob>.Unmodifiable(new FarmJob[]
                    {
                        FarmJob.Sow,
                        FarmJob.Cultivate,
                        FarmJob.Bench,
                        FarmJob.Weave,
                    }),
                    var c4_ when c4_ == CreatureElement.Earth => DartList<FarmJob>.Unmodifiable(new FarmJob[] { FarmJob.Till, FarmJob.Mine, FarmJob.Bench, FarmJob.Chop }),
                    var c5_ when c5_ == CreatureElement.Stone => DartList<FarmJob>.Unmodifiable(new FarmJob[] { FarmJob.Till, FarmJob.Mine, FarmJob.Forge, FarmJob.Chop }),
                    var c6_ when c6_ == CreatureElement.Fire => D.Build(new DartList<FarmJob>(), l7_ =>
                    {
                        l7_.Add(FarmJob.Smelt);
                        if (size >= CarrySize)
                        {
                            l7_.Add(FarmJob.Forge);
                        }
                    }),
                    var c8_ when c8_ == CreatureElement.Wind => DartList<FarmJob>.Unmodifiable(new FarmJob[] { FarmJob.Weave }),
                    _ => new DartList<FarmJob>(),
                })));
            }
            if ((mount == MountKind.Land) || (mount == MountKind.Amphibious) || size >= CarrySize)
            {
                l1_.Add(FarmJob.Carry);
            }
            if (size >= CarrySize)
            {
                l1_.Add(FarmJob.Chop);
            }
            if (aquatic || (mount == MountKind.Water))
            {
                l1_.Add(FarmJob.Fish);
            }
        });
    }

    /// <summary>Lo que sabe la gente con el oficio [t] (§9.7).</summary>
    public static DartSet<FarmJob> Trade(HandTrade t)
    {
        return ((DartSet<FarmJob>)(t switch
        {
            var c10_ when c10_ == HandTrade.Campo => D.Build(new DartSet<FarmJob>(), l11_ =>
            {
                l11_.AddAll(People);
                l11_.Add(FarmJob.Chop);
            }),
            var c12_ when c12_ == HandTrade.Herreria => DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Smelt, FarmJob.Forge }),
            var c13_ when c13_ == HandTrade.Tejido => DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Weave }),
            var c14_ when c14_ == HandTrade.Carpinteria => DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Bench, FarmJob.Chop }),
        }));
    }

    /// <summary>La estación de una tarea de fabricar (null: no es de estación).</summary>
    public static CraftStation StationOf(FarmJob j)
    {
        return ((CraftStation)(j switch
        {
            var c15_ when c15_ == FarmJob.Bench => CraftStation.Bench,
            var c16_ when c16_ == FarmJob.Smelt => CraftStation.Kiln,
            var c17_ when c17_ == FarmJob.Forge => CraftStation.Anvil,
            var c18_ when c18_ == FarmJob.Weave => CraftStation.Loom,
            var c19_ when c19_ == FarmJob.Chop => CraftStation.Woodpile,
            _ => null,
        }));
    }

    /// <summary>Las estaciones que sabe usar con [jobs].</summary>
    public static DartSet<CraftStation> Stations(DartSet<FarmJob> jobs)
    {
        return D.Build(new DartSet<CraftStation>(), l21_ =>
        {
            foreach (var j in jobs)
            {
                if (StationOf(j) is { } t22_) l21_.Add(t22_);
            }
        });
    }

    /// <summary>
    /// La lista de tareas para asignar (§9.2): todo, cada aptitud en orden,
    /// descansa y, si [canFire] (gente), «¿despedir?».
    /// </summary>
    public static DartList<string> Cycle(DartSet<FarmJob> skills, bool canFire = false)
    {
        return D.Build(new DartList<string>(), l23_ =>
        {
            l23_.Add(HelperTask.All);
            foreach (var j in FarmJob.Values)
            {
                if (skills.Contains(j))
                {
                    l23_.Add(j.EnumName);
                }
            }
            l23_.Add(HelperTask.Rest);
            if (canFire)
            {
                l23_.Add(Fire);
            }
        });
    }

    /// <summary>La tarea que sigue a [task] en la lista.</summary>
    public static string Next(DartSet<FarmJob> skills, string task, bool canFire = false)
    {
        var l = Cycle(skills, canFire: canFire);
        long i = l.IndexOf(task);
        return l[D.Mod((i + 1), l.Length)];
    }

    /// <summary>
    /// Qué hace con la tarea [task]: todo lo que sabe, una sola o nada.
    /// Una tarea que ya no sabe (o rara) cuenta como todo.
    /// </summary>
    public static DartSet<FarmJob> Active(DartSet<FarmJob> skills, string task)
    {
        if ((task == HelperTask.Rest) || (task == Fire))
        {
            return new DartSet<FarmJob>();
        }
        foreach (var j in FarmJob.Values)
        {
            if (j.EnumName == task)
            {
                return skills.Contains(j) ? DartSet<FarmJob>.Of(new FarmJob[] { j }) : skills;
            }
        }
        return skills;
    }

    /// <summary>El nombre de la tarea para los avisos.</summary>
    public static string Label(string task)
    {
        return ((string)(task switch
        {
            var c24_ when c24_ == HelperTask.All => "Todo lo que sabe",
            var c25_ when c25_ == HelperTask.Rest => "Descansa",
            var c26_ when c26_ == Fire => "¿Despedir? (E otra vez)",
            _ => ((string)(object)FarmJob.Values.Where((FarmJob j) => j.EnumName == task).Map(JobName).FirstOrNull) ?? "Todo lo que sabe",
        }));
    }

    public static string JobName(FarmJob j)
    {
        return ((string)(j switch
        {
            var c28_ when c28_ == FarmJob.Till => "Arar",
            var c29_ when c29_ == FarmJob.Sow => "Sembrar",
            var c30_ when c30_ == FarmJob.Water => "Regar",
            var c31_ when c31_ == FarmJob.Cultivate => "Cosechar",
            var c32_ when c32_ == FarmJob.Carry => "Cuidar animales",
            var c33_ when c33_ == FarmJob.Mine => "Minar",
            var c34_ when c34_ == FarmJob.Fish => "Pescar",
            var c35_ when c35_ == FarmJob.Bench => "Carpintería",
            var c36_ when c36_ == FarmJob.Smelt => "Fundir",
            var c37_ when c37_ == FarmJob.Forge => "Forjar",
            var c38_ when c38_ == FarmJob.Weave => "Tejer",
            var c39_ when c39_ == FarmJob.Chop => "Leñar",
        }));
    }

    /// <summary>Cuánto rinde a [level]: ×(1 + 0,02 · (nivel − 1)).</summary>
    public static double Scale(long level)
    {
        return 1L + 0.02 * D.Clamp((level - 1), 0L, 99L);
    }

    /// <summary>
    /// [n] por el nivel, redondeado por la tirada [roll] (la parte que
    /// sobra sale con esa probabilidad).
    /// </summary>
    public static long Scaled(long n, long level, long roll)
    {
        double x = n * Scale(level);
        long whole = D.Floor(x);
        double frac = x - whole;
        return whole + ((((double)(D.Mod(roll, 1000)) / 1000) < frac) ? 1L : 0L);
    }

    /// <summary>
    /// Una vuelta de minar: piedra 2–4, pedernal (1 de 2) y cristal (1 de
    /// 3). Con 4 corazones o más, una tirada extra de lo «a veces».
    /// </summary>
    public static DartMap<string, long> MineTrip(long level, long hearts, long roll)
    {
        var @out = new DartMap<string, long>();
        void add(string id, long n)
        {
            if (n > 0)
            {
                @out[id] = (@out.Get(id) ?? 0) + n;
            }
        }
        add("piedra", Scaled(2 + (D.Mod(roll, 3)), level, D.DivInt(roll, 3)));
        long tries = (hearts >= 4) ? 2L : 1L;
        for (long t = 0; t < tries; t++)
        {
            long r = PlantsLib.MixRoll(roll, t, 0x31L);
            if ((D.Mod(r, 2)) == 0)
            {
                add("pedernal", 1L);
            }
            if ((D.Mod((D.DivInt(r, 2)), 3)) == 0)
            {
                add("cristal", 1L);
            }
        }
        return @out;
    }

    /// <summary>
    /// Una vuelta de pescar en [water] (o nada si la base no tiene agua
    /// cerca).
    /// </summary>
    public static DartMap<string, long> FishTrip(FishWater water, long level, long roll, bool night)
    {
        if (water is null)
        {
            return new DartMap<string, long>();
        }
        var c = FishCatalog.Roll(water, night: night, power: 0.5, r1: (double)(D.Mod(roll, 997)) / 997, r2: (double)(D.Mod((D.DivInt(roll, 997)), 991)) / 991, r3: (double)(D.Mod((D.DivInt(roll, 7)), 89)) / 89);
        return new DartMap<string, long> { { c.Def.ItemId, Scaled(1L, level, D.DivInt(roll, 11)) } };
    }

    /// <summary>Multiplica lo cosechado por el nivel (§9.1, «progreso»).</summary>
    public static DartMap<string, long> Harvest(DartMap<string, long> got, long level, long roll)
    {
        return D.Build(new DartMap<string, long>(), l40_ =>
        {
            foreach (var e in got.Entries)
            {
                l40_[((string)(object)e.Key)] = Scaled(D.L(e.Value), level, PlantsLib.MixRoll(roll, D.Hash(((string)(object)e.Key))));
            }
        });
    }

    /// <summary>Vínculo ganado al pasar de [before] a [after] vueltas.</summary>
    public static long BondFrom(long before, long after)
    {
        return (D.DivInt(after, TripsPerBond)) - (D.DivInt(before, TripsPerBond));
    }

    /// <summary>
    /// El texto del oficio para la ficha (`menu_criaturas.md`): qué hace en
    /// la base y qué afuera contigo.
    /// </summary>
    public static DartList<(string Base, string Job, string Out)> Describe(DartSet<FarmJob> jobs)
    {
        return D.Build(new DartList<(string Base, string Job, string Out)>(), l41_ =>
        {
            foreach (var j in FarmJob.Values)
            {
                if (jobs.Contains(j))
                {
                    l41_.Add((((string Base, string Job, string Out))(j switch
                    {
                        var c42_ when c42_ == FarmJob.Till => (Base: "Ara las celdas con estaca", Job: "Arar", Out: "—"),
                        var c43_ when c43_ == FarmJob.Sow => (Base: "Siembra lo arado vacío con semillas del saco", Job: "Sembrar", Out: "—"),
                        var c44_ when c44_ == FarmJob.Water => (Base: "Moja la huerta y las macetas cada 2 min", Job: "Regar", Out: "—"),
                        var c45_ when c45_ == FarmJob.Cultivate => (Base: "Cosecha lo maduro y vuelve a sembrar", Job: "Cosechar", Out: "—"),
                        var c46_ when c46_ == FarmJob.Carry => (Base: "Junta huevos, lana y leche en el cofre, y saca de ahí comida para que críen", Job: "Cuidar animales", Out: "+4 casillas en las alforjas del ave"),
                        var c47_ when c47_ == FarmJob.Mine => (Base: "Trae piedra, pedernal y a veces cristal", Job: "Minar", Out: "1 de cada 3 bloques que picas da uno más"),
                        var c48_ when c48_ == FarmJob.Fish => (Base: "Trae un pez si hay agua cerca de la base", Job: "Pescar", Out: "La picada dura 25 % más"),
                        var c49_ when c49_ == FarmJob.Bench => (Base: "Hace los pedidos de la mesa de trabajo", Job: "Carpintería", Out: "—"),
                        var c50_ when c50_ == FarmJob.Smelt => (Base: "Hace los pedidos del horno", Job: "Fundir", Out: "—"),
                        var c51_ when c51_ == FarmJob.Forge => (Base: "Hace los pedidos del yunque", Job: "Forjar", Out: "—"),
                        var c52_ when c52_ == FarmJob.Weave => (Base: "Hace los pedidos del telar", Job: "Tejer", Out: "—"),
                        var c53_ when c53_ == FarmJob.Chop => (Base: "Hace leña en la leñera (la gente, con hacha)", Job: "Leñar", Out: "—"),
                    })));
                }
            }
        });
    }
}
