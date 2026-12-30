// Traducido de features/creatures/domain/eggs.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Un huevo: la especie (siempre la primera etapa de su línea) y la
/// semilla del individuo que va a nacer (`criaturas.md` §16.5).
/// </summary>
public partial class CreatureEgg
{
    public readonly long Species;
    public readonly long Seed;

    public CreatureEgg(long species, long seed)
    {
        this.Species = species;
        this.Seed = seed;
    }

    public static CreatureEgg FromJson(DartMap<string, object> j)
    {
        return new CreatureEgg(D.ToInt((D.Num(j["n"]))), D.ToInt((D.Num(j["s"]))));
    }

    public SpeciesDef Def
    {
        get => CreatureFamilyLib.SpeciesByNumber(Species);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "n", Species }, { "s", Seed } };
    }
}

/// <summary>Un nido salvaje con un huevo, cerca de un sitio del atlas.</summary>
public partial class EggNest
{
    /// <summary>Id de 32 bits (sitio y ciclo): cualquier PC lo reconstruye.</summary>
    public readonly long Id;
    /// <summary>Dirección unitaria del nido (el que llama lo baja al suelo).</summary>
    public readonly Vector3 Direction;
    public readonly CreatureEgg Egg;

    public EggNest(long id, Vector3 direction, CreatureEgg egg)
    {
        this.Id = id;
        this.Direction = direction;
        this.Egg = egg;
    }
}

/// <summary>
/// Nidos deterministas (§16.5): cada sitio del atlas tiene un nido con
/// huevo 1 de cada 3 ciclos de 20 min, a unos pasos del borde del sitio.
/// </summary>
public static partial class EggNests
{
    /// <summary>Cada cuánto cambian (s de juego): como las ranuras (§5.1).</summary>
    public const double CycleSeconds = 1200.0;
    /// <summary>A qué distancia del jugador se buscan (u).</summary>
    public const double Reach = 600.0;
    [System.ThreadStatic] static DartList<SpeciesDef> _hatchableOwn; [System.ThreadStatic] static bool _hatchableHas;
    public static DartList<SpeciesDef> _hatchable
    {
        get { if (!_hatchableHas) { _hatchableOwn = new DartList<SpeciesDef>(); _hatchableHas = true; } return _hatchableOwn; }
        set { _hatchableOwn = value; _hatchableHas = true; }
    }
    [System.ThreadStatic] static long _hatchGenOwn; [System.ThreadStatic] static bool _hatchGenHas;
    public static long _hatchGen
    {
        get { if (!_hatchGenHas) { _hatchGenOwn = -1; _hatchGenHas = true; } return _hatchGenOwn; }
        set { _hatchGenOwn = value; _hatchGenHas = true; }
    }

    /// <summary>
    /// Las especies que salen de un huevo: la primera etapa de cada línea
    /// (las que crecen hacia otra y nadie crece hacia ellas) y las que no
    /// tienen etapas.
    /// </summary>
    public static DartList<SpeciesDef> Hatchable
    {
        get
        {
            if (_hatchGen != PlanetCodex.Generation)
            {
                _hatchable = _hatchableNow();
                _hatchGen = PlanetCodex.Generation;
            }
            return _hatchable;
        }
    }

    public static DartList<SpeciesDef> _hatchableNow()
    {
        var grownInto = D.Build(new DartSet<long>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Adult is not null)
                {
                    l1_.Add(s.Adult.Value);
                }
            }
        });
        return D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.Plan != BodyPlan.Bird) && (!grownInto.Contains(s.Number)) && s.MaxSize < 2.2)
                {
                    l2_.Add(s);
                }
            }
        });
    }

    public static long CycleAt(double worldSeconds)
    {
        return D.Floor((worldSeconds / CycleSeconds));
    }

    /// <summary>
    /// Los nidos con huevo cerca de [me] en este ciclo. [habitatAt] y
    /// [cultureAt] dicen qué especies pueden salir ahí; [taken], los ids de
    /// los que ya se llevaron.
    /// </summary>
    public static DartList<EggNest> Near(long planetSeed, IEnumerable<(Vector3 Direction, long Index, double Radius)> sites, Vector3 me, double planetRadius, long cycle, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt = null, DartSet<long> taken = null)
    {
        taken ??= new DartSet<long>();
        DartList<EggNest> @out = new DartList<EggNest>();
        var here = me.Normalized();
        foreach ((Vector3 Direction, long Index, double Radius) s in sites)
        {
            double d = System.Math.Acos(D.Clamp((double)s.Direction.Dot(here), -1.0, 1.0)) * planetRadius;
            if (d > Reach + s.Radius)
            {
                continue;
            }
            long seed = CreatureGenomeLib.MixSeed(planetSeed, s.Index, cycle, 0xe66L);
            if ((D.Mod(seed, 3)) != 0)
            {
                continue;
            }
            long id = IdFor(s.Index, cycle);
            if (taken.Contains(id))
            {
                continue;
            }
            var r = new DartRandom(seed);
            // A unos pasos del borde del sitio, en una dirección al azar.
            var dir = _offset(s.Direction, (s.Radius + 15L + r.NextDouble() * 25L) / planetRadius, r.NextDouble() * 2L * System.Math.PI);
            if (dir.DistanceTo(here) * planetRadius > Reach)
            {
                continue;
            }
            var p = dir * planetRadius;
            var habitat = habitatAt(p);
            if (habitat is null)
            {
                continue;
            }
            var culture = (cultureAt is { } t3_ ? t3_(p) : default(CultureId));
            var pick = _pick(r, habitat, culture);
            if (pick is null)
            {
                continue;
            }
            @out.Add(new EggNest(id, dir, new CreatureEgg(pick.Number, r.NextInt(D.Shl(1L, 31)))));
        }
        return @out;
    }

    public static SpeciesDef _pick(DartRandom r, Habitat habitat, CultureId c)
    {
        double total = 0.0;
        DartList<(SpeciesDef, double)> options = new DartList<(SpeciesDef, double)>();
        foreach (var s in Hatchable)
        {
            if (!s.Habitats.Contains(habitat))
            {
                continue;
            }
            double w = PlanetCodex.Active.IsClassic ? CreatureRegions.Weight(s.Family, c) : 1.0;
            options.Add((s, w));
            total += w;
        }
        if (options.IsEmpty)
        {
            return null;
        }
        double x = r.NextDouble() * total;
        foreach ((SpeciesDef, double) o in options)
        {
            x -= o.Item2;
            if (x <= 0L)
            {
                return o.Item1;
            }
        }
        return (((SpeciesDef, double))(object)options.Last).Item1;
    }

    /// <summary>Id compacto: 26 bits de sitio y 5 de ciclo.</summary>
    public static long IdFor(long site, long cycle)
    {
        return (D.Shl((site & 0x3ffffff), 5)) | (cycle & 31);
    }

    /// <summary>[dir] corrido [angle] rad sobre la esfera, hacia el rumbo [bearing].</summary>
    public static Vector3 _offset(Vector3 dir, double angle, double bearing)
    {
        var t = dir.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-9)
        {
            t = dir.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = dir.Cross(t);
        b.Normalize();
        var way = (t * System.Math.Cos(bearing)) + (b * System.Math.Sin(bearing));
        var o4_ = ((dir * System.Math.Cos(angle)) + (way * System.Math.Sin(angle)));
        o4_.Normalize();
        return o4_;
    }
}

/// <summary>Un huevo que se incuba (§16.5): dónde y desde cuándo (s de juego).</summary>
public partial class IncubatingEgg
{
    /// <summary>Lo que tarda en nacer (s de juego).</summary>
    public const double HatchSeconds = 900.0;
    public readonly CreatureEgg Egg;
    /// <summary>`nido:&lt;id de pieza&gt;` o `fogata:&lt;id&gt;`.</summary>
    public readonly string Place;
    public double StartedAt;
    /// <summary>Dónde se dibuja (punto del mundo), si se sabe.</summary>
    public readonly Vector3 At;

    public IncubatingEgg(CreatureEgg egg, string place, double startedAt, Vector3 at = null)
    {
        this.Egg = egg;
        this.Place = place;
        this.StartedAt = startedAt;
        this.At = at;
    }

    public static IncubatingEgg FromJson(DartMap<string, object> j)
    {
        return new IncubatingEgg(CreatureEgg.FromJson(j), ((string)j["p"]) ?? "fogata", ((D.NumOrNull(j["t"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0, ((Vector3)(j["at"] switch
        {
            var c6_ when D.ListIf(c6_) is { } t7_ && t7_.Length == 3 && D.NumIf(t7_[0]) is { } x && D.NumIf(t7_[1]) is { } y && D.NumIf(t7_[2]) is { } z => Vector3.Create(x, y, z),
            _ => null,
        })));
    }

    public double Progress(double now)
    {
        return D.Clamp((double)((now - StartedAt) / HatchSeconds), 0.0, 1.0);
    }

    public bool Ready(double now)
    {
        return now - StartedAt >= HatchSeconds;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l9_ =>
        {
            l9_.AddAll(Egg.ToJson());
            l9_["p"] = Place;
            l9_["t"] = StartedAt;
            if (At is not null)
            {
                l9_["at"] = DartList<double>.Of(new double[] { At.X, At.Y, At.Z });
            }
        });
    }
}

/// <summary>
/// Los huevos del jugador (§16.5): los que lleva, los que se incuban y
/// los nidos de este ciclo que ya vació. Se guarda con las criaturas.
/// </summary>
public partial class EggState
{
    /// <summary>Cuántos huevos puede llevar encima.</summary>
    public const long MaxCarried = 3;
    public readonly DartList<CreatureEgg> Carried = new DartList<CreatureEgg>();
    public readonly DartList<IncubatingEgg> Incubating = new DartList<IncubatingEgg>();
    public readonly DartSet<long> Taken = new DartSet<long>();
    public long Cycle = -1;

    public EggState()
    {
    }

    public static EggState FromJson(DartMap<string, object> j)
    {
        var s = new EggState();
        s.Cycle = ((D.NumOrNull(j["ciclo"])) is { } t10_ ? D.ToInt(t10_) : default(long?)) ?? (-1);
        DartMap<string, object> m(object o)
        {
            return (D.AsMap<object, object>(o)).Cast<string, object>();
        }
        foreach (var e in ((D.AsList<object>(j["llevas"])) ?? new DartList<object>()))
        {
            s.Carried.Add(CreatureEgg.FromJson(m(e)));
        }
        foreach (var e in ((D.AsList<object>(j["incuban"])) ?? new DartList<object>()))
        {
            s.Incubating.Add(IncubatingEgg.FromJson(m(e)));
        }
        foreach (var t in ((D.AsList<object>(j["tomados"])) ?? new DartList<object>()))
        {
            s.Taken.Add(D.ToInt((D.Num(t))));
        }
        return s;
    }

    /// <summary>Cambió el ciclo de los nidos: los vaciados vuelven a contar.</summary>
    public void EnterCycle(long c)
    {
        if (c == Cycle)
        {
            return;
        }
        Cycle = c;
        Taken.Clear();
    }

    /// <summary>Toma el huevo de [nest]. false si ya lleva demasiados.</summary>
    public bool Take(EggNest nest)
    {
        if (Carried.Length >= MaxCarried || Taken.Contains(nest.Id))
        {
            return false;
        }
        Carried.Add(nest.Egg);
        Taken.Add(nest.Id);
        return true;
    }

    /// <summary>Lo que se incuba en [place], o null.</summary>
    public IncubatingEgg At(string place)
    {
        foreach (var e in Incubating)
        {
            if (e.Place == place)
            {
                return e;
            }
        }
        return null;
    }

    /// <summary>Pone a incubar el primer huevo que lleva en [place] (uno por lugar).</summary>
    public IncubatingEgg Incubate(string place, double now, Vector3 where = null)
    {
        if (Carried.IsEmpty || (At(place) is not null))
        {
            return null;
        }
        var e = new IncubatingEgg(Carried.RemoveAt(0L), place, now, where);
        Incubating.Add(e);
        return e;
    }

    /// <summary>
    /// Saca los que ya nacen a [now]. Si el reloj volvió atrás (otra
    /// partida), el huevo sigue desde ahí sin perder lo que llevaba.
    /// </summary>
    public DartList<IncubatingEgg> Hatch(double now)
    {
        DartList<IncubatingEgg> @out = new DartList<IncubatingEgg>();
        Incubating.RemoveWhere((IncubatingEgg e) =>
        {
            if (now < e.StartedAt)
            {
                e.StartedAt = now;
            }
            if (!e.Ready(now))
            {
                return false;
            }
            @out.Add(e);
            return true;
        });
        return @out;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "llevas", D.Build(new DartList<DartMap<string, object>>(), l11_ =>
            {
                foreach (var e in Carried)
                {
                    l11_.Add(e.ToJson());
                }
            }) },
            { "incuban", D.Build(new DartList<DartMap<string, object>>(), l12_ =>
            {
                foreach (var e in Incubating)
                {
                    l12_.Add(e.ToJson());
                }
            }) },
            { "tomados", D.Also(Taken.ToList(), o13_ => { o13_.Sort(); }) },
            { "ciclo", Cycle },
        };
    }
}

/// <summary>
/// Cómo crece una cría (§16.5): cría → joven a los 30 min y joven →
/// adulta a los 90, de 40 % a 100 % del tamaño. Se agranda en pasos de
/// 5 % (se rearma la malla) para que no se note.
/// </summary>
public static partial class Growth
{
    public const double YoungAt = 1800.0;
    public const double AdultAt = 5400.0;
    public const double HatchScale = 0.4;
    public const double YoungScale = 0.7;
    /// <summary>Variante rara de una cría (más que en la salvaje).</summary>
    public const double RareChance = 0.015625;

    /// <summary>Escala (0,4–1) a [age] s de vida.</summary>
    public static double Scale(double age)
    {
        if (age >= AdultAt)
        {
            return 1.0;
        }
        if (age >= YoungAt)
        {
            return YoungScale + (((1L - YoungScale) * (age - YoungAt)) / (AdultAt - YoungAt));
        }
        return HatchScale + (((YoungScale - HatchScale) * System.Math.Max(0.0, age)) / YoungAt);
    }

    /// <summary>La escala redondeada al paso de 5 % (la que se dibuja).</summary>
    public static double Step(double age)
    {
        return System.Math.Floor((double)(Scale(age) * 20L)) / 20L;
    }

    public static string Stage(double age)
    {
        return (age >= AdultAt) ? "adulta" : (age >= YoungAt) ? "joven" : "cría";
    }
}
