// Traducido de features/creatures/domain/planet_codex.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Cómo arma su Códice un planeta (`fauna_por_planeta.md` §6).</summary>
public sealed partial class CodexMode : DartEnum
{
    /// <summary>El Códice fijo de siempre: las partidas que ya existían.</summary>
    public static readonly CodexMode Classic = new("classic", 0);
    /// <summary>Las 151 ranuras generadas por la semilla: los planetas nuevos.</summary>
    public static readonly CodexMode Planet = new("planet", 1);

    public static readonly DartList<CodexMode> Values = DartList<CodexMode>.Unmodifiable(new CodexMode[] { Classic, Planet });

    private CodexMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una sección del libro del Códice: su título y sus especies.</summary>
public partial class CodexSection
{
    public readonly string Title;
    public readonly DartList<SpeciesDef> Species;

    public CodexSection(string title, DartList<SpeciesDef> species)
    {
        this.Title = title;
        this.Species = species;
    }
}

/// <summary>
/// El Códice de un planeta: sus 143 especies (#001–#143) y sus 8
/// legendarios (#144–#151). Dart puro y determinista: la misma semilla da
/// el mismo Códice en cualquier máquina (el coop solo comparte la semilla
/// y el modo).
/// </summary>
public partial class PlanetCodex
{
    /// <summary>Ranuras de especies comunes y de legendarios.</summary>
    public const long CommonSlots = 143;
    /// <summary>Ranuras de especies comunes y de legendarios.</summary>
    public const long LegendSlots = 8;
    public static readonly PlanetCodex Classic = new PlanetCodex(default(PlanetCodex.CtorPrivate), 0L, CodexMode.Classic, CreatureFamilyLib.ClassicSpecies, LegendariesLib.ClassicLegends);
    [System.ThreadStatic] static PlanetCodex _activeOwn; [System.ThreadStatic] static bool _activeHas;
    public static PlanetCodex _active
    {
        get { if (!_activeHas) { _activeOwn = Classic; _activeHas = true; } return _activeOwn; }
        set { _activeOwn = value; _activeHas = true; }
    }
    [System.ThreadStatic] static long _generationOwn; [System.ThreadStatic] static bool _generationHas;
    public static long _generation
    {
        get { if (!_generationHas) { _generationOwn = 0; _generationHas = true; } return _generationOwn; }
        set { _generationOwn = value; _generationHas = true; }
    }
    [System.ThreadStatic] static DartMap<long, PlanetCodex> _cacheOwn; [System.ThreadStatic] static bool _cacheHas;
    public static DartMap<long, PlanetCodex> _cache
    {
        get { if (!_cacheHas) { _cacheOwn = new DartMap<long, PlanetCodex>(); _cacheHas = true; } return _cacheOwn; }
        set { _cacheOwn = value; _cacheHas = true; }
    }
    /// <summary>
    /// Biomas y cuántas ranuras tiene cada uno (143 en total), en el orden
    /// del Códice. Se reparten en montura, compañera y fauna.
    /// </summary>
    public static readonly DartList<(Habitat, long)> _plan = DartList<(Habitat, long)>.Unmodifiable(new (Habitat, long)[]
    {
        (Habitat.Meadow, 20L),
        (Habitat.Forest, 20L),
        (Habitat.Dryland, 18L),
        (Habitat.Frost, 18L),
        (Habitat.Wetland, 16L),
        (Habitat.Rocky, 16L),
        (Habitat.Peaks, 17L),
        (Habitat.Bay, 18L),
    });
    /// <summary>Auras suaves (oro, jade, cielo, rosa), nunca neón.</summary>
    public static readonly DartList<long> _auras = DartList<long>.Unmodifiable(new long[] { 0xffe6a0L, 0x9affc0L, 0xa0d8ffL, 0xffb8d0L });
    public readonly long Seed;
    public readonly CodexMode Mode;
    public readonly DartList<SpeciesDef> Species;
    public readonly DartList<Legend> Legends;

    public struct CtorPrivate { }
    public PlanetCodex(CtorPrivate _, long seed, CodexMode mode, DartList<SpeciesDef> species, DartList<Legend> legends)
    {
        this.Seed = seed;
        this.Mode = mode;
        this.Species = species;
        this.Legends = legends;
    }

    public bool IsClassic
    {
        get => Mode == CodexMode.Classic;
    }

    /// <summary>El del planeta cargado. Por defecto, el clásico (y en las pruebas).</summary>
    public static PlanetCodex Active
    {
        get => _active;
    }

    /// <summary>Cuántas veces cambió (los cachés de las tablas lo miran).</summary>
    public static long Generation
    {
        get => _generation;
    }

    /// <summary>
    /// Pone el Códice de [seed] en [mode]. Llamar al cargar el planeta,
    /// antes de que nada mire las especies.
    /// </summary>
    public static void Use(long seed, CodexMode mode)
    {
        PlanetCodex next = (mode == CodexMode.Classic) ? Classic : Generate(seed);
        if (D.Identical(next, _active))
        {
            return;
        }
        _active = next;
        _generation++;
    }

    /// <summary>El Códice generado de [seed] (con caché).</summary>
    public static PlanetCodex Generate(long seed)
    {
        return (_cache[seed] ??= _build(seed));
    }

    /// <summary>Los nichos de las 143 ranuras de [seed].</summary>
    public static DartList<Niche> Niches(long seed)
    {
        DartList<Niche> @out = new DartList<Niche>();
        foreach (var it1_ in _plan)
        {
            var b = it1_.Item1;
            long n = it1_.Item2;
            var r = new DartRandom(PlanetNamesLib.MixSeed(seed, 0xc0de + b.Index));
            for (long i = 0; i < n; i++)
            {
                double t = (double)i / n;
                // ~20 % monturas, ~30 % compañeras, el resto fauna.
                NicheRole role = (t < 0.2) ? NicheRole.Mount : (t < 0.5) ? NicheRole.Companion : NicheRole.Fauna;
                Realm realm = ((Realm)(b switch
                {
                    var c2_ when (c2_ == Habitat.Bay || c2_ == Habitat.ShallowSea) => Realm.Water,
                    var c3_ when c3_ == Habitat.Peaks => D.IsEven(i) ? Realm.Air : Realm.Land,
                    var c4_ when (c4_ == Habitat.Forest || c4_ == Habitat.Meadow) => (r.NextDouble() < 0.12) ? Realm.Air : Realm.Land,
                    var c5_ when c5_ == Habitat.Wetland => (r.NextDouble() < 0.2) ? Realm.Water : Realm.Land,
                    _ => Realm.Land,
                }));
                Habitat biome = ((b == Habitat.Bay) && D.IsOdd(i)) ? Habitat.ShallowSea : b;
                @out.Add(new Niche(biome, realm, role));
            }
        }
        return @out;
    }

    public static PlanetCodex _build(long seed)
    {
        var ns = Niches(seed);
        var (raw, legends) = Unassigned(seed);
        return new PlanetCodex(default(PlanetCodex.CtorPrivate), seed, CodexMode.Planet, DartList<SpeciesDef>.Unmodifiable(PlanetFlight.Assign(ns, raw)), DartList<Legend>.Unmodifiable(PlanetFlight.AssignLegends(legends)));
    }

    /// <summary>
    /// Las especies y legendarias de [seed] antes de darles el aire
    /// (`criaturas.md` §20.6): la prueba de que el aire no cambia nombres,
    /// colores ni tamaños las compara con las del Códice.
    /// </summary>
    public static (DartList<SpeciesDef>, DartList<Legend>) Unassigned(long seed)
    {
        var ns = Niches(seed);
        return (D.Build(new DartList<SpeciesDef>(), l7_ =>
        {
            for (long i = 0; i < ns.Length; i++)
            {
                l7_.Add(PlanetSpecies.Make(seed, i + 1, ns[i]));
            }
        }), _legends(seed));
    }

    /// <summary>
    /// Las secciones del libro del Códice (§6.2), sin ninguna vacía:
    /// - en modo clásico, las familias de siempre («Zorros… · Japón»);
    /// - en un planeta generado, rol × bioma («Se monta · Pradera»): si se
    ///   monta, si no se monta o si es fauna, y después dónde vive.
    /// </summary>
    public DartList<CodexSection> Sections()
    {
        if (IsClassic)
        {
            return D.Build(new DartList<CodexSection>(), l8_ =>
            {
                foreach (var f in CreatureFamilyId.Values)
                {
                    if (Species.Any((SpeciesDef s) => s.Family == f))
                    {
                        l8_.Add(new CodexSection($"{f.Label} · {f.Culture}", D.Build(new DartList<SpeciesDef>(), l9_ =>
                        {
                            foreach (var s in Species)
                            {
                                if (s.Family == f)
                                {
                                    l9_.Add(s);
                                }
                            }
                        })));
                    }
                }
            });
        }
        // Primero si se monta (`loop_criaturas.md` §5.1), luego el bioma.
        var ns = Niches(Seed);
        DartList<CodexSection> @out = new DartList<CodexSection>();
        foreach (var role in NicheRole.Values)
        {
            foreach (var it10_ in _plan)
            {
                var b = it10_.Item1;
                var list = D.Build(new DartList<SpeciesDef>(), l11_ =>
                {
                    for (long i = 0; i < Species.Length && i < ns.Length; i++)
                    {
                        if (_sameBiome(ns[i].Biome, b) && ((Species[i].Rideable ? NicheRole.Mount : ns[i].Role) == role))
                        {
                            l11_.Add(Species[i]);
                        }
                    }
                });
                if (list.IsEmpty)
                {
                    continue;
                }
                @out.Add(new CodexSection($"{RoleTitle(role)} · {BiomeTitle(b)}", list));
            }
        }
        return @out;
    }

    public static bool _sameBiome(Habitat a, Habitat b)
    {
        return (a == b) || ((b == Habitat.Bay) && (a == Habitat.ShallowSea));
    }

    public static string BiomeTitle(Habitat h)
    {
        return ((string)(h switch
        {
            var c12_ when c12_ == Habitat.Meadow => "Pradera",
            var c13_ when c13_ == Habitat.Forest => "Bosque",
            var c14_ when c14_ == Habitat.Dryland => "Meseta seca",
            var c15_ when c15_ == Habitat.Frost => "Tundra",
            var c16_ when c16_ == Habitat.Wetland => "Pantano",
            var c17_ when c17_ == Habitat.Rocky => "Roquedal",
            var c18_ when c18_ == Habitat.Peaks => "Cumbres",
            var c19_ when (c19_ == Habitat.Bay || c19_ == Habitat.ShallowSea) => "Bahía y mar",
        }));
    }

    public static string RoleTitle(NicheRole r)
    {
        return ((string)(r switch
        {
            var c20_ when c20_ == NicheRole.Mount => "Se monta",
            var c21_ when c21_ == NicheRole.Companion => "No se monta",
            var c22_ when c22_ == NicheRole.Fauna => "Fauna",
        }));
    }

    /// <summary>
    /// Los 8 legendarios (§6): reglas más estrictas que las comunes.
    /// - Tamaño de 2,6 a 3,2 (las monturas comunes llegan a 2,1).
    /// - Un aura: brillo propio en las marcas.
    /// - La condición de aparición de cada ranura es la del modo clásico
    ///   (la luna, la melodía, la noche nublada…), así las aldeas y los
    ///   sabios funcionan igual.
    /// </summary>
    public static DartList<Legend> _legends(long seed)
    {
        var biomes = DartList<Habitat>.Unmodifiable(new Habitat[]
        {
            Habitat.Forest,
            Habitat.Peaks,
            Habitat.Frost,
            Habitat.Dryland,
            Habitat.Meadow,
            Habitat.Bay,
            Habitat.Wetland,
            Habitat.Rocky,
        });
        DartList<Legend> @out = new DartList<Legend>();
        for (long i = 0; i < LegendSlots; i++)
        {
            long number = CommonSlots + 1 + i;
            var b = biomes[i];
            Realm realm = (b == Habitat.Bay) ? Realm.Water : ((b == Habitat.Peaks) ? Realm.Air : Realm.Land);
            var @base = PlanetSpecies.Make(seed, number, new Niche(b, realm, NicheRole.Mount));
            var r = new DartRandom(PlanetNamesLib.MixSeed(seed, 0x1e6e + i));
            double size = 2.6 + 0.6 * r.NextDouble();
            var p = @base.Palette;
            long glow = _auras[r.NextInt(_auras.Length)];
            var classicOne = LegendariesLib.ClassicLegends[i];
            var species = PlanetSpecies.Copy(@base, number: number, mythIdea: DartString.ReplaceFirst($"legendario {((string)(object)DartString.Split(@base.MythIdea, ",").First)}", "legendario montura", "legendario"), minSize: size * 0.97, maxSize: size, palette: new CreaturePalette(@base: p.Base, belly: p.Belly, marks: p.Marks, eye: p.Eye, glow: glow), temperament: classicOne.Species.Temperament, active: classicOne.Species.Active, group: GroupStyle.Solitary);
            @out.Add(new Legend(species, classicOne.Condition, bondedNeeded: classicOne.BondedNeeded));
        }
        return @out;
    }
}
