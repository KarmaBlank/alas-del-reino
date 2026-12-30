// Traducido de features/creatures/domain/spawn_table.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Hora del día para la tabla de aparición.</summary>
public sealed partial class DayPhase : DartEnum
{
    public static readonly DayPhase Day = new("day", 0);
    public static readonly DayPhase Dusk = new("dusk", 1);
    public static readonly DayPhase Night = new("night", 2);

    public static readonly DartList<DayPhase> Values = DartList<DayPhase>.Unmodifiable(new DayPhase[] { Day, Dusk, Night });

    private DayPhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una ranura que tiene criatura (`criaturas.md` §5.1).</summary>
public partial class SpawnPlan
{
    /// <summary>Id de 32 bits (celda + ranura + ciclo): cualquier PC lo reconstruye.</summary>
    public readonly long Id;
    public readonly SpeciesDef Species;
    public readonly long Seed;
    /// <summary>Punto de aparición (en la celda; el que llama lo baja al suelo).</summary>
    public readonly Vector3 Position;
    /// <summary>Cuántas en el grupo (1 si va sola; el cardumen cuenta como una).</summary>
    public readonly long GroupSize;

    public SpawnPlan(long id, SpeciesDef species, long seed, Vector3 position, long groupSize)
    {
        this.Id = id;
        this.Species = species;
        this.Seed = seed;
        this.Position = position;
        this.GroupSize = groupSize;
    }

    public CreatureGenome Genome
    {
        get => CreatureGenome.Create(Species, Seed);
    }
}

/// <summary>Aparición determinista por celdas (`criaturas.md` §5.1).</summary>
public partial class SpawnTable
{
    public const double CellSize = 256.0;
    /// <summary>
    /// 7 ranuras (antes 6) y 25 % vacías (antes 35 %): ~5,3 criaturas por
    /// celda en vez de ~3,9 (`criaturas.md` §5.1, 2026-12-07). El tope de
    /// [maxActive] no cambia: el presupuesto de la GTX 1060 sigue igual.
    /// </summary>
    public const long SlotsPerCell = 7;
    /// <summary>Cada cuánto cambian las criaturas de una ranura (s de juego).</summary>
    public const double CycleSeconds = 1200.0;
    /// <summary>Probabilidad de que una ranura esté vacía.</summary>
    public const double EmptyChance = 0.25;
    /// <summary>
    /// La ranura de la orilla (`criaturas.md` §5.1.1): la 0 de cada celda.
    /// Si cae en humedal (playa, orilla de lago, pantano) o en bahía, sale
    /// siempre una montura de agua o anfibia que se doma con peces (la
    /// comida que el jugador puede darle: la pesca con caña). Así hay un
    /// camino claro a la montura acuática en cualquier costa.
    /// </summary>
    public const long ShoreSlot = 0;
    [System.ThreadStatic] static DartMap<(Habitat, DayPhase, CultureId), DartList<(SpeciesDef, double)>> _candidatesOwn; [System.ThreadStatic] static bool _candidatesHas;
    public static DartMap<(Habitat, DayPhase, CultureId), DartList<(SpeciesDef, double)>> _candidates
    {
        get { if (!_candidatesHas) { _candidatesOwn = new DartMap<(Habitat, DayPhase, CultureId), DartList<(SpeciesDef, double)>>(); _candidatesHas = true; } return _candidatesOwn; }
        set { _candidatesOwn = value; _candidatesHas = true; }
    }
    [System.ThreadStatic] static long _codexGenOwn; [System.ThreadStatic] static bool _codexGenHas;
    public static long _codexGen
    {
        get { if (!_codexGenHas) { _codexGenOwn = -1; _codexGenHas = true; } return _codexGenOwn; }
        set { _codexGenOwn = value; _codexGenHas = true; }
    }
    /// <summary>La ranura 7 nunca sale en una celda: es la de la montura del inicio.</summary>
    public static readonly long StarterId = IdFor(0xffffffL, 7L, 31L);
    /// <summary>Distancia de la montura del inicio (`combate.md` §14.3: &lt; 150 u).</summary>
    public const double StarterMin = 40.0;
    /// <summary>Distancia de la montura del inicio (`combate.md` §14.3: &lt; 150 u).</summary>
    public const double StarterMax = 110.0;
    public readonly long PlanetSeed;
    /// <summary>
    /// El inicio del mundo: cerca, las grandes son raras
    /// (`progreso_doma.md` §5). Null: el mismo reparto en todas partes.
    /// </summary>
    public Vector3 Start;

    public SpawnTable(long planetSeed, Vector3 start = null)
    {
        this.PlanetSeed = planetSeed;
        this.Start = start;
    }

    /// <summary>
    /// Puede salir en la ranura de la orilla de [habitat]: montura de agua
    /// o anfibia, favorita los peces y que pueda estar ahí (en el humedal,
    /// que es tierra, solo las anfibias; en la bahía, las que nadan y las
    /// anfibias).
    /// </summary>
    public static bool IsShoreMount(SpeciesDef s, Habitat habitat)
    {
        // Lo que sale en cada orilla no cambia porque ahora se monten más.
        if ((s.Favorite != Food.Fish) || s.MountByBody)
        {
            return false;
        }
        bool amphibious = s.Mount == MountKind.Amphibious;
        return ((bool)(habitat switch
        {
            var c1_ when c1_ == Habitat.Wetland => amphibious,
            var c2_ when c2_ == Habitat.Bay => amphibious || ((s.Mount == MountKind.Water) && s.Aquatic),
            _ => false,
        }));
    }

    public static (long, long, long) CellOf(Vector3 p)
    {
        return (D.Floor((p.X / CellSize)), D.Floor((p.Y / CellSize)), D.Floor((p.Z / CellSize)));
    }

    public static long CellKey(long cx, long cy, long cz)
    {
        return CreatureGenomeLib.MixSeed(cx, cy, cz);
    }

    public static long CycleAt(double worldSeconds)
    {
        return D.Floor((worldSeconds / CycleSeconds));
    }

    /// <summary>
    /// Las especies que pueden salir en [habitat] a esa hora, con su peso.
    /// [culture]: la del continente (§16.1); cada familia pesa más en el
    /// suyo.
    /// </summary>
    public static DartList<(SpeciesDef, double)> Candidates(Habitat habitat, DayPhase phase, CultureId culture = null)
    {
        return (_fresh()[(habitat, phase, culture)] ??= DartList<(SpeciesDef, double)>.Unmodifiable(_candidatesNow(habitat, phase, culture)));
    }

    public static DartMap<(Habitat, DayPhase, CultureId), DartList<(SpeciesDef, double)>> _fresh()
    {
        if (_codexGen != PlanetCodex.Generation)
        {
            _candidates.Clear();
            _codexGen = PlanetCodex.Generation;
        }
        return _candidates;
    }

    public static DartList<(SpeciesDef, double)> _candidatesNow(Habitat habitat, DayPhase phase, CultureId culture)
    {
        DartList<(SpeciesDef, double)> @out = new DartList<(SpeciesDef, double)>();
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if ((!s.Implemented) || (s.Plan == BodyPlan.Bird))
            {
                continue;
            }
            if (!s.Habitats.Contains(habitat))
            {
                continue;
            }
            double w = ((double)((s.Active, phase) switch
            {
                var c4_ when c4_.Item1 == ActiveTime.Always => 1.0,
                var c5_ when c5_.Item1 == ActiveTime.Day && c5_.Item2 == DayPhase.Day => 1.0,
                var c6_ when c6_.Item1 == ActiveTime.Night && c6_.Item2 == DayPhase.Night => 1.0,
                var c7_ when c7_.Item1 == ActiveTime.Dusk && c7_.Item2 == DayPhase.Dusk => 1.0,
                var c8_ when c8_.Item1 == ActiveTime.Dusk => 0.25,
                _ => 0.0,
            }));
            // Las grandes y montables son más raras.
            // (La que se monta por su cuerpo sale tanto como antes.)
            double rarity = (s.Rideable && (!s.MountByBody)) ? 0.35 : 1.0;
            // En un planeta generado el bioma ya decide dónde vive; la cultura
            // solo pone los nombres (§6).
            double home = PlanetCodex.Active.IsClassic ? CreatureRegions.Weight(s.Family, culture) : 1.0;
            if (w > 0L)
            {
                @out.Add((s, w * rarity * home));
            }
        }
        return @out;
    }

    /// <summary>
    /// Lo que hay en la ranura [slot] de la celda (o null si está vacía).
    /// [habitatAt] dice el hábitat en un punto (null: nada vive ahí).
    /// [near]: si se da y dice que no a la posición, null sin mirar el
    /// hábitat (lo caro); el resto de la ranura no cambia.
    /// </summary>
    public SpawnPlan Slot(long cx, long cy, long cz, long slot, long cycle, DayPhase phase, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt = null, System.Func<Vector3, bool> near = null)
    {
        long key = CellKey(cx, cy, cz);
        long seed = CreatureGenomeLib.MixSeed(PlanetSeed, key, slot, cycle);
        var r = new DartRandom(seed);
        if (r.NextDouble() < EmptyChance)
        {
            return null;
        }
        var pos = Vector3.Create((cx + r.NextDouble()) * CellSize, (cy + r.NextDouble()) * CellSize, (cz + r.NextDouble()) * CellSize);
        if ((near is not null) && (!near(pos)))
        {
            return null;
        }
        var habitat = habitatAt(pos);
        if (habitat is null)
        {
            return null;
        }
        double far = (Start is { } t10_ ? t10_.DistanceTo(pos) : default(double?)) ?? DartDouble.Infinity;
        var options = Candidates(habitat, phase, (cultureAt is { } t11_ ? t11_(pos) : default(CultureId)));
        // La ranura de la orilla (§5.1.1): en humedal o bahía es una montura
        // de agua que se doma con peces. Mismo azar: solo filtra la lista.
        if (slot == ShoreSlot)
        {
            var shore = D.Build(new DartList<(SpeciesDef, double)>(), l12_ =>
            {
                foreach ((SpeciesDef, double) o in options)
                {
                    if (IsShoreMount(o.Item1, habitat) && (MountClass.WeightAt(o.Item1, far) == 1))
                    {
                        l12_.Add(o);
                    }
                }
            });
            if (shore.IsNotEmpty)
            {
                options = shore;
            }
        }
        if (options.IsEmpty)
        {
            return null;
        }
        double total = 0.0;
        foreach ((SpeciesDef, double) o in options)
        {
            total += o.Item2 * MountClass.WeightAt(o.Item1, far);
        }
        double pick = r.NextDouble() * total;
        var species = (((SpeciesDef, double))(object)options.Last).Item1;
        foreach ((SpeciesDef, double) o in options)
        {
            pick -= o.Item2 * MountClass.WeightAt(o.Item1, far);
            if (pick <= 0L)
            {
                species = o.Item1;
                break;
            }
        }
        long group = species.GroupMin + r.NextInt(species.GroupMax - species.GroupMin + 1);
        return new SpawnPlan(id: IdFor(key, slot, cycle), species: species, seed: r.NextInt(D.Shl(1L, 31)), position: pos, groupSize: group);
    }

    /// <summary>
    /// La primera montura asegurada (`combate.md` §14.3): cerca de [start],
    /// la **chica de tierra** que más aparece en ese lugar (bioma y
    /// cultura); si ahí no vive ninguna, la más chica del mundo
    /// (`progreso_doma.md` §5). Siempre la misma con la misma semilla. Null
    /// si cerca no hay tierra donde ponerla.
    /// </summary>
    public SpawnPlan StarterMount(Vector3 start, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt = null)
    {
        var r = new DartRandom(CreatureGenomeLib.MixSeed(PlanetSeed, 0x57a27L));
        var up = start.Normalized();
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        double radius = start.Length;
        SpawnPlan spare = default;
        for (long i = 0; i < 48; i++)
        {
            if (i >= 16 && (spare is not null))
            {
                break;
            }
            double a = r.NextDouble() * 2L * System.Math.PI;
            double d = StarterMin + r.NextDouble() * (StarterMax - StarterMin);
            var pos = (up + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (d / radius)));
            pos.Normalize();
            pos.Scale(radius);
            var habitat = habitatAt(pos);
            if ((habitat is null) || (habitat == Habitat.Bay) || (habitat == Habitat.ShallowSea))
            {
                continue;
            }
            SpeciesDef best = default;
            double bestW = 0.0;
            foreach (var it14_ in Candidates(habitat, DayPhase.Day, (cultureAt is { } t13_ ? t13_(pos) : default(CultureId))))
            {
                var sp = it14_.Item1;
                double w = it14_.Item2;
                if (!IsStarter(sp))
                {
                    continue;
                }
                if (w > bestW)
                {
                    best = sp;
                    bestW = w;
                }
            }
            SpawnPlan plan(SpeciesDef s)
            {
                return new SpawnPlan(id: StarterId, species: s, seed: CreatureGenomeLib.MixSeed(PlanetSeed, 0x5eedL) & 0x7fffffff, position: pos, groupSize: 1L);
            }
            if (best is not null)
            {
                return plan(best);
            }
            if (spare is null)
            {
                var all = D.Build(new DartList<SpeciesDef>(), l15_ =>
                {
                    foreach (var s in CreatureFamilyLib.CodexSpecies)
                    {
                        if (IsStarter(s))
                        {
                            l15_.Add(s);
                        }
                    }
                });
                all.Sort((SpeciesDef a2, SpeciesDef b) => D.Compare((a2.MinSize + a2.MaxSize), b.MinSize + b.MaxSize));
                if (all.IsNotEmpty)
                {
                    spare = plan(((SpeciesDef)(object)all.First));
                }
            }
        }
        return spare;
    }

    /// <summary>
    /// Puede ser la montura del inicio: chica, de tierra y que no pida
    /// riendas ni una comida rara.
    /// </summary>
    public static bool IsStarter(SpeciesDef s)
    {
        return s.Implemented && (s.Mount == MountKind.Land) && (!s.MountByBody) && (MountClass.Of(s) == MountClass.Small) && (Reins.Needed(s) == 0) && (!TameDiet.IsRare(s));
    }

    /// <summary>
    /// La salvaje de práctica de `--prueba` (`combate.md` §4.8): la de
    /// tierra que más sale en [habitat]; si no hay, la primera de tierra.
    /// </summary>
    public static SpeciesDef PracticeSpecies(Habitat habitat, CultureId culture = null)
    {
        SpeciesDef best = default;
        double bestW = 0.0;
        if (habitat is not null)
        {
            foreach (var it16_ in Candidates(habitat, DayPhase.Day, culture))
            {
                var sp = it16_.Item1;
                double w = it16_.Item2;
                if (sp.Aquatic || (sp.Plan == BodyPlan.Fish))
                {
                    continue;
                }
                // Mediana (`combate.md` §18.2): ni chica ni gigante.
                if (sp.MaxSize < 0.8 || sp.MinSize > 1.3)
                {
                    continue;
                }
                if (w > bestW)
                {
                    best = sp;
                    bestW = w;
                }
            }
        }
        if (best is not null)
        {
            return best;
        }
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if (s.Implemented && (s.Plan != BodyPlan.Bird) && (!s.Aquatic))
            {
                return s;
            }
        }
        return null;
    }

    /// <summary>
    /// La voladora de práctica de `--prueba` (`combate.md` §18.19): la
    /// territorial de cuatro patas con alas de tamaño más cerca de 1,5 (el
    /// grifo o el león alado), la misma en todos lados.
    /// </summary>
    public static SpeciesDef PracticeFlier()
    {
        SpeciesDef best = default;
        double bestD = DartDouble.Infinity;
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if ((!s.Implemented) || (!CreatureFlight.CanFly(s)))
            {
                continue;
            }
            if (s.Plan != BodyPlan.Quadruped)
            {
                continue;
            }
            if (s.Temperament != Temperament.Territorial)
            {
                continue;
            }
            double d = System.Math.Abs((((s.MinSize + s.MaxSize) / 2L) - 1.5));
            if (d < bestD)
            {
                best = s;
                bestD = d;
            }
        }
        return best;
    }

    /// <summary>Id compacto: 24 bits de celda, 3 de ranura y 5 de ciclo.</summary>
    public static long IdFor(long cellKey, long slot, long cycle)
    {
        return ((D.Shl((cellKey & 0xffffff), 8)) | (D.Shl((slot & 7), 5))) | (cycle & 31);
    }
}

/// <summary>
/// Qué ranuras están activas cerca de los jugadores (§5.1): a &lt; 400 u se
/// activan, a &gt; 450 u se apagan (con fundido, lo hace la presentación);
/// tope de 48, primero las más cercanas. Las domadas no vuelven.
/// </summary>
public partial class WildPopulation
{
    public const double ActivateRadius = 400.0;
    public const double DeactivateRadius = 450.0;
    public const long MaxActive = 48;
    public readonly SpawnTable Table;
    /// <summary>Ids que ya no aparecen (domadas), de la lista de cambios del mundo.</summary>
    public readonly DartSet<long> Spent = new DartSet<long>();
    public readonly DartMap<long, SpawnPlan> Active = new DartMap<long, SpawnPlan>();

    public WildPopulation(SpawnTable table)
    {
        this.Table = table;
    }

    /// <summary>Recalcula las activas. Devuelve (nuevas, que se van).</summary>
    public (DartList<SpawnPlan>, DartList<long>) Update(DartList<Vector3> players, double worldSeconds, DayPhase phase, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt = null, SpawnPlan starter = null)
    {
        long cycle = SpawnTable.CycleAt(worldSeconds);
        var wanted = new DartMap<long, (SpawnPlan, double)>();
        // La montura del inicio (`combate.md` §14.3): a cualquier hora.
        if ((starter is not null) && (!Spent.Contains(starter.Id)))
        {
            double d = _nearest(starter.Position, players);
            bool keep = Active.ContainsKey(starter.Id) ? d < DeactivateRadius : d < ActivateRadius;
            if (keep)
            {
                wanted[starter.Id] = (starter, d);
            }
        }
        long reach = D.Ceil((ActivateRadius / SpawnTable.CellSize));
        // De las 875 ranuras del cubo de celdas, ~4 de cada 5 caen a más de
        // [deactivateRadius] y se descartaban después de mirar su hábitat
        // (12–20 ms al llegar a un lugar nuevo, `criaturas.md` §10).
        bool near(Vector3 pos)
        {
            return _nearest(pos, players) < DeactivateRadius;
        }
        foreach (var p in players)
        {
            var (cx, cy, cz) = SpawnTable.CellOf(p);
            for (long dx = -reach; dx <= reach; dx++)
            {
                for (long dy = -reach; dy <= reach; dy++)
                {
                    for (long dz = -reach; dz <= reach; dz++)
                    {
                        for (long s = 0; s < SpawnTable.SlotsPerCell; s++)
                        {
                            var plan = Table.Slot(cx + dx, cy + dy, cz + dz, s, cycle, phase, habitatAt, cultureAt: cultureAt, near: near);
                            if ((plan is null) || Spent.Contains(plan.Id))
                            {
                                continue;
                            }
                            double d = _nearest(plan.Position, players);
                            bool keep = Active.ContainsKey(plan.Id) ? d < DeactivateRadius : d < ActivateRadius;
                            if (!keep)
                            {
                                continue;
                            }
                            (SpawnPlan, double)? prev = wanted.Get(plan.Id);
                            if ((prev is null) || d < prev.Value.Item2)
                            {
                                wanted[plan.Id] = (plan, d);
                            }
                        }
                    }
                }
            }
        }
        var sorted = wanted.Values.ToList();
        sorted.Sort(((SpawnPlan, double) a, (SpawnPlan, double) b) => D.Compare(a.Item2, b.Item2));
        var keepIds = D.Build(new DartSet<long>(), l17_ =>
        {
            foreach ((SpawnPlan, double) w in sorted.Take(MaxActive))
            {
                l17_.Add(w.Item1.Id);
            }
        });
        var leaving = D.Build(new DartList<long>(), l18_ =>
        {
            foreach (long id in Active.Keys)
            {
                if (!keepIds.Contains(id))
                {
                    l18_.Add(id);
                }
            }
        });
        foreach (long id in leaving)
        {
            Active.Remove(id);
        }
        DartList<SpawnPlan> added = new DartList<SpawnPlan>();
        foreach ((SpawnPlan, double) w in sorted.Take(MaxActive))
        {
            if (Active.ContainsKey(w.Item1.Id))
            {
                continue;
            }
            Active[w.Item1.Id] = w.Item1;
            added.Add(w.Item1);
        }
        return (added, leaving);
    }

    public static double _nearest(Vector3 p, DartList<Vector3> players)
    {
        double best = DartDouble.Infinity;
        foreach (var q in players)
        {
            best = System.Math.Min(best, p.DistanceTo(q));
        }
        return best;
    }
}
