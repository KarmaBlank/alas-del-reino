// Traducido de features/villages/domain/village_planner.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Las aldeas, la ciudad, los campamentos de entrenadores y la liga de un
/// planeta. Función pura de la semilla (`aldeas_y_liga.md` §4–§6).
/// </summary>
public partial class VillageWorld
{
    /// <summary>Las razas del mundo (§14.1).</summary>
    public readonly FolkRoster Roster;
    /// <summary>La historia de cada raza, en el orden de [FolkRoster.all] (§14.3).</summary>
    public readonly DartList<FolkChronicle> Chronicles;
    /// <summary>Aldeas, la ciudad y los campamentos de entrenadores (sin casas).</summary>
    public readonly DartList<global::Worldloom.Features.Villages.Domain.Village> Villages;
    public readonly global::Worldloom.Features.Villages.Domain.League League;
    /// <summary>Hogar de cada legendario (§9), en el orden de `legends`.</summary>
    public readonly DartList<LegendHome> LegendHomes;

    public VillageWorld(DartList<global::Worldloom.Features.Villages.Domain.Village> villages, global::Worldloom.Features.Villages.Domain.League league, DartList<LegendHome> legendHomes, FolkRoster roster = null, DartList<FolkChronicle> chronicles = null)
    {
        this.Villages = villages;
        this.League = league;
        this.LegendHomes = legendHomes;
        this.Roster = roster ?? FolkRoster.Of(0L);
        this.Chronicles = chronicles ?? new DartList<FolkChronicle>();
    }

    public global::Worldloom.Features.Villages.Domain.Village Village(long id)
    {
        return Villages[id];
    }

    /// <summary>Aldeas (no campamentos) a ≤ [range] u de [dir].</summary>
    public IEnumerable<global::Worldloom.Features.Villages.Domain.Village> Near(Vector3 dir, double range, double planetRadius)
    {
        var n = dir.Normalized();
        double cos = System.Math.Cos(range / planetRadius);
        return Villages.Where((global::Worldloom.Features.Villages.Domain.Village v) => v.X * n.X + v.Y * n.Y + v.Z * n.Z >= cos);
    }
}

/// <summary>Arma el [VillageWorld] (en un isolate: ~0,1–0,3 s).</summary>
public partial class VillagePlanner
{
    /// <summary>Separación mínima entre aldeas (u).</summary>
    public const double Spacing = 3000.0;
    /// <summary>Pendiente máxima bajo una casa.</summary>
    public const double MaxSlope = 0.35;
    /// <summary>Asentamientos al azar (§14.2): separación y tope.</summary>
    public const double ScatterSpacing = 900.0;
    /// <summary>Asentamientos al azar (§14.2): separación y tope.</summary>
    public const double CitySpacing = 1200.0;
    public const long MaxScattered = 90;
    public const long MaxCities = 3;
    // ---------------------------------------------------------------------
    // Equipos.
    public static readonly DartList<SpeciesDef> _implemented = D.Build(new DartList<SpeciesDef>(), l1_ =>
    {
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if (s.Implemented)
            {
                l1_.Add(s);
            }
        }
    });
    // ---------------------------------------------------------------------
    // Encargos (§7).
    public static readonly DartList<string> _bring = DartList<string>.Unmodifiable(new string[] { "madera", "piedra", "fibra", "baya", "hoja", "resina" });
    public readonly WorldAtlas Atlas;
    public readonly TerrainSampler Sampler;
    public readonly double Radius;
    public readonly long Seed;
    /// <summary>Las razas de este mundo (§14.1).</summary>
    private FolkRoster RosterLate;
    private bool RosterLateSet;
    public FolkRoster Roster
    {
        get
        {
            if (!RosterLateSet) { RosterLate = FolkRoster.Of(Seed); RosterLateSet = true; }
            return RosterLate;
        }
        set { RosterLate = value; RosterLateSet = true; }
    }

    public VillagePlanner(PlanetConfig config)
    {
        this.Atlas = config.Atlas;
        this.Sampler = new TerrainSampler(config);
        this.Radius = config.Radius;
        this.Seed = config.Seed;
    }

    public static VillageWorld Build(PlanetConfig config)
    {
        return new VillagePlanner(config).Plan();
    }

    public double Ground(Vector3 d)
    {
        return Sampler.Elevation(d.X, d.Y, d.Z) * Sampler.Config.MaxElevation;
    }

    public bool Wet(Vector3 d)
    {
        double h = Ground(d);
        if (h < 0.6)
        {
            return true;
        }
        double? lake = Sampler.LakeLevel(d.X, d.Y, d.Z);
        return (lake is not null) && h < lake.Value + 0.3;
    }

    public VillageWorld Plan()
    {
        var start = TerrainSampler.StartDirection;
        // 1. Sitios candidatos, por continente, del más plano al menos.
        var byContinent = new DartMap<long, DartList<Site>>();
        foreach (var s in Atlas.Sites)
        {
            if (s.Kind != SiteKind.Settlement)
            {
                continue;
            }
            var d = s.Direction;
            if (Wet(d) || Ground(d) < 2L)
            {
                continue;
            }
            var c = Atlas.ContinentAt(d);
            (byContinent[c.Id] ??= new DartList<Site>()).Add(s);
        }
        foreach (var l in byContinent.Values)
        {
            l.Sort((Site a, Site b) =>
            {
                long f = D.Compare(b.Flatness, a.Flatness);
                return (f != 0) ? f : D.Compare(a.Id, b.Id);
            });
        }
        var plates = Atlas.Continents.Plates;
        // 2. El continente central: el de más sitios, sin contar el mar abierto.
        long central = -1;
        foreach (var e in byContinent.Entries)
        {
            if (plates[D.L(e.Key)].Character == ContinentCharacter.OpenSea)
            {
                continue;
            }
            if (central < 0 || ((DartList<Site>)(object)e.Value).Length > byContinent[central].Length || ((((DartList<Site>)(object)e.Value).Length == byContinent[central].Length) && D.L(e.Key) < central))
            {
                central = D.L(e.Key);
            }
        }
        DartList<(Site, VillageKind, long)> chosen = new DartList<(Site, VillageKind, long)>();
        bool farFromAll(Site s)
        {
            return chosen.Every(((Site, VillageKind, long) c) => Atlas.Distance(c.Item1.Direction, s.Direction) >= Spacing);
        }
        if (central >= 0)
        {
            chosen.Add((((Site)(object)byContinent[central].First), VillageKind.City, central));
        }
        var ids = byContinent.Keys.ToList();
        ids.Sort();
        foreach (long cid in ids)
        {
            var list = byContinent[cid];
            long want = (list.Length < 3) ? 1L : 2L;
            long got = 0;
            foreach (var s in list)
            {
                if (got >= want)
                {
                    break;
                }
                if (!farFromAll(s))
                {
                    continue;
                }
                chosen.Add((s, VillageKind.Village, cid));
                got++;
            }
        }
        // 3. Armar cada aldea.
        DartList<Village> villages = new DartList<Village>();
        foreach (var it2_ in chosen)
        {
            var site = it2_.Item1;
            var kind = it2_.Item2;
            long cid = it2_.Item3;
            CultureId culture = (kind == VillageKind.City) ? Culture.ForCity(Seed) : Culture.ForContinent(plates[cid], Seed);
            villages.Add(_layout(villages.Length, site.Direction, kind, culture, cid, _zoneLevel(site.Direction, start), folk: _leagueFolk(site.Direction)));
        }
        // 3b. Caseríos, pueblos y ciudades al azar (§14.2).
        _scatter(villages, start);
        // 4. La liga: 8 maestros en continentes distintos (luego repite).
        var candidates = D.Build(new DartList<Village>(), l3_ =>
        {
            foreach (var v in villages)
            {
                if (v.Kind == VillageKind.Village)
                {
                    l3_.Add(v);
                }
            }
        });
        var rng = new DartRandom(Seed * 131 + 7);
        DartList<Village> picked = new DartList<Village>();
        var usedContinents = new DartSet<long>();
        var shuffled = D.Build(new DartList<Village>(), l4_ =>
        {
            l4_.AddAll(candidates);
        });
        shuffled.Shuffle(rng);
        foreach (var v in shuffled)
        {
            if (picked.Length == 8)
            {
                break;
            }
            if (usedContinents.Add(v.ContinentId))
            {
                picked.Add(v);
            }
        }
        foreach (var v in shuffled)
        {
            if (picked.Length == 8)
            {
                break;
            }
            if (!picked.Contains(v))
            {
                picked.Add(v);
            }
        }
        picked.Sort((Village a, Village b) => D.Compare(Atlas.Distance(a.Direction, start), Atlas.Distance(b.Direction, start)));
        var elements = DartList<string>.Of(new string[] { "fire", "wind", "water", "plant", "earth", "stone", "light", "arrecife" });
        elements.Shuffle(rng);
        DartList<LeagueMember> masters = new DartList<LeagueMember>();
        for (long i = 0; i < picked.Length; i++)
        {
            var v = picked[i];
            long level = D.Round((8L + ((32 * i) / System.Math.Max((double)1L, (double)(picked.Length - 1)))));
            long hall = v.Buildings.IndexWhere((Building b) => b.Kind == BuildingKind.MasterHall);
            var person = _addMaster(v, i, elements[i], level, hall);
            v.MasterSlot = i;
            masters.Add(new LeagueMember(slot: i, kind: DuelKind.Master, name: person.Name, villageId: v.Id, villagerId: person.Id, element: elements[i], level: level, team: person.Team));
        }
        // Las aldeas sin maestro usan su casa grande como vivienda.
        foreach (var v in candidates)
        {
            if (v.MasterSlot is not null)
            {
                continue;
            }
            for (long i = 0; i < v.Buildings.Length; i++)
            {
                if (v.Buildings[i].Kind == BuildingKind.MasterHall)
                {
                    v.Buildings[i] = v.Buildings[i].As(BuildingKind.House);
                }
            }
        }
        var city = villages.FirstWhere((Village v) => v.Kind == VillageKind.City, orElse: () => ((Village)(object)villages.First));
        var cityNames = new NameGen(Culture.Of(city.Culture), Seed * 17 + 3);
        var councilElements = D.Build(new DartList<string>(), l5_ =>
        {
            l5_.AddAll(elements.Take(4L));
        });
        // El consejo y el campeón esperan en el estadio (en círculo).
        var stadium = ((Building)(object)city.Buildings.Where((Building b) => b.Kind == BuildingKind.Stadium).FirstOrNull);
        Villager stand(string id, string name, long k, long level, string element, DartList<DuelCreature> team)
        {
            double ang = ((double)k / 5) * System.Math.PI * 2L;
            double cu = ((stadium is { } t6_ ? ((double?)t6_.U) : default(double?)) ?? 0.0) + System.Math.Cos(ang) * 1.6 * VillageScale.K;
            double cv = ((stadium is { } t7_ ? ((double?)t7_.V) : default(double?)) ?? 0.0) + System.Math.Sin(ang) * 1.6 * VillageScale.K;
            var (e1, e2) = VillageLib.TangentBasis(city.Direction);
            var d = (city.Direction + (((e1 * cu) + (e2 * cv)) / Radius));
            d.Normalize();
            double h = (stadium is { } t8_ ? ((double?)t8_.Floor) : default(double?)) ?? Ground(d);
            var at = Vector3.Create(cu, cv, h);
            float[] still = DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { cu, cv, h, cu, cv, h }));
            var c = Culture.Of(city.Culture);
            var p = new Villager(id: id, name: name, role: VillagerRole.Master, temper: Temper.Values[D.Mod(k, Temper.Values.Length)], home: at, work: at, plaza: at, legs: DartList<float[]>.Of(new float[][] { still, still, still }), team: team, level: level, shift: 0.0, tint: c.Cloth[D.Mod(k, c.Cloth.Length)], element: element);
            city.People.Add(p);
            return p;
        }
        DartList<LeagueMember> council = new DartList<LeagueMember>();
        for (long i = 0; i < 4; i++)
        {
            long level = 45 + i * 2;
            var team = _team(rng, 3L, level, element: councilElements[i]);
            var p = stand($"liga:consejo:{i}", cityNames.Name(@long: true), i, level, councilElements[i], team);
            council.Add(new LeagueMember(slot: i, kind: DuelKind.Council, name: p.Name, villageId: city.Id, villagerId: p.Id, element: councilElements[i], level: level, team: team));
        }
        var champTeam = _team(rng, 3L, 56L);
        var champ = stand("liga:campeon", cityNames.Name(@long: true), 4L, 56L, elements[4], champTeam);
        var champion = new LeagueMember(slot: 0L, kind: DuelKind.Champion, name: champ.Name, villageId: city.Id, villagerId: champ.Id, element: elements[4], level: 56L, team: champTeam);
        // 5. Entrenadores en pistas y arenas cerca de una aldea.
        foreach (var s in Atlas.Sites)
        {
            if ((s.Kind != SiteKind.Track) && (s.Kind != SiteKind.Arena))
            {
                continue;
            }
            var d = s.Direction;
            Village home = default;
            double best = 2000.0;
            foreach (var v in villages)
            {
                if (!v.LeagueSite)
                {
                    continue;
                }
                double dist = Atlas.Distance(d, v.Direction);
                if (dist < best)
                {
                    best = dist;
                    home = v;
                }
            }
            if ((home is null) || Wet(d))
            {
                continue;
            }
            villages.Add(_camp(villages.Length, d, home, _zoneLevel(d, start)));
        }
        var homes = _legendHomes(villages, city, start);
        var chronicles = D.Build(new DartList<FolkChronicle>(), l9_ =>
        {
            foreach (var f in Roster.All)
            {
                l9_.Add(FolkChronicle.Of(f, Roster, Seed, creature: _implemented[D.Mod(System.Math.Abs((Seed * 13 + f.Id * 7)), _implemented.Length)].Name));
            }
        });
        // 6. Ruinas de las razas que existieron y su sobreviviente (§14.3).
        _ruins(villages, homes, chronicles, start);
        // 7. Lo que se cuenta de los lugares cercanos (§14.4).
        _rumors(villages, chronicles);
        return new VillageWorld(villages, new League(masters: masters, council: council, champion: champion, cityId: city.Id), homes, roster: Roster, chronicles: chronicles);
    }

    /// <summary>Qué terreno es [d] para una raza (§14.2).</summary>
    public FolkHome HomeAt(Vector3 d)
    {
        double h = Ground(d);
        // Los sitios de asentamiento son llanos y bajos (mediana ~6 u): los
        // umbrales salen de medir la semilla 42.
        if (h > 16L)
        {
            return FolkHome.Peaks;
        }
        if (h > 10L)
        {
            return FolkHome.Mountains;
        }
        if (h < 3L)
        {
            return FolkHome.Coast;
        }
        var (e1, e2) = VillageLib.TangentBasis(d);
        foreach (var it10_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (1.0, 0.0),
            (-1.0, 0.0),
            (0.0, 1.0),
            (0.0, -1.0),
        }))
        {
            double a = it10_.Item1;
            double b = it10_.Item2;
            var p = (d + (((e1 * a) + (e2 * b)) * (40L / Radius)));
            p.Normalize();
            if (Ground(p) < 0.6)
            {
                return FolkHome.Coast;
            }
        }
        var c = Sampler.Climate(d.X, d.Y, d.Z);
        if (c.Humidity > 0.25 && c.Temperature > (-0.3))
        {
            return FolkHome.Forest;
        }
        return FolkHome.Plains;
    }

    /// <summary>
    /// La raza de una aldea de la liga: la de su terreno, o los Llaneros si
    /// esa ya no existe (la liga siempre tiene gente).
    /// </summary>
    public long _leagueFolk(Vector3 d)
    {
        var f = Roster.CommonOf(HomeAt(d));
        return f.Alive ? f.Id : 0L;
    }

    public bool _farFrom(DartList<Village> all, Vector3 d, double gap)
    {
        foreach (var v in all)
        {
            if (v.Kind == VillageKind.Camp)
            {
                continue;
            }
            double need = ((v.Kind == VillageKind.City) || (v.Kind == VillageKind.Metropolis)) ? System.Math.Max(gap, CitySpacing) : gap;
            if (Atlas.Distance(v.Direction, d) < need)
            {
                return false;
            }
        }
        return true;
    }

    public void _scatter(DartList<Village> villages, Vector3 start)
    {
        var rng = new DartRandom(Seed * 6151 + 11);
        var plates = Atlas.Continents.Plates;
        // Ánimo de poblado por continente: unos llenos, otros casi vacíos.
        var busy = D.Build(new DartList<double>(), l11_ =>
        {
            foreach (var p in plates)
            {
                l11_.Add((p.Character == ContinentCharacter.OpenSea) ? 0.15 : 0.25 + 0.75 * rng.NextDouble());
            }
        });
        var sites = D.Build(new DartList<Site>(), l12_ =>
        {
            foreach (var s in Atlas.Sites)
            {
                if (s.Kind == SiteKind.Settlement)
                {
                    l12_.Add(s);
                }
            }
        });
        sites.Shuffle(rng);
        long added = 0;
        long cities = 0;
        foreach (var s in sites)
        {
            if (added >= MaxScattered)
            {
                break;
            }
            double roll = rng.NextDouble();
            double sizeRoll = rng.NextDouble();
            double rareRoll = rng.NextDouble();
            long pickRoll = rng.NextInt(D.Shl(1L, 20));
            var d = s.Direction;
            var cont = Atlas.ContinentAt(d);
            // Puede que sí, puede que no.
            if (roll > 0.5 * busy[cont.Id])
            {
                continue;
            }
            if (Ground(d) < 2L || Wet(d))
            {
                continue;
            }
            if (!_farFrom(villages, d, ScatterSpacing))
            {
                continue;
            }
            VillageKind kind = (sizeRoll < 0.08 && s.Flatness > 0.6 && cities < MaxCities) ? VillageKind.Metropolis : ((sizeRoll < 0.4) ? VillageKind.Town : VillageKind.Hamlet);
            if ((kind == VillageKind.Metropolis) && (!_farFrom(villages, d, CitySpacing)))
            {
                kind = VillageKind.Town;
            }
            var home = HomeAt(d);
            Folk folk = default;
            if ((kind == VillageKind.Hamlet) && rareRoll < 0.15)
            {
                var rare = Roster.RareOf(home);
                folk = rare[D.Mod(pickRoll, rare.Length)];
            }
            else
            {
                folk = Roster.CommonOf(home);
            }
            // Su raza ya no existe: aquí no vive nadie.
            if (!folk.Alive)
            {
                continue;
            }
            var v = _layout(villages.Length, d, kind, Culture.ForContinent(plates[cont.Id], Seed), cont.Id, _zoneLevel(d, start), folk: folk.Id);
            if (v.Buildings.Length < 2)
            {
                continue;
            }
            villages.Add(v);
            added++;
            if (kind == VillageKind.Metropolis)
            {
                cities++;
            }
        }
    }

    public void _ruins(DartList<Village> villages, DartList<LegendHome> homes, DartList<FolkChronicle> chronicles, Vector3 start)
    {
        var rng = new DartRandom(Seed * 4513 + 3);
        var plates = Atlas.Continents.Plates;
        var sites = D.Build(new DartList<Site>(), l13_ =>
        {
            foreach (var s in Atlas.Sites)
            {
                if (s.Kind == SiteKind.Ruin)
                {
                    l13_.Add(s);
                }
            }
        });
        sites.Shuffle(rng);
        bool clearOfLegends(Vector3 d)
        {
            return homes.Every((LegendHome h) => Atlas.Distance(Vector3.Create(h.X, h.Y, h.Z), d) >= 80L);
        }
        long next = 0;
        foreach (var folk in Roster.Extinct)
        {
            var story = chronicles[folk.Id];
            long want = 2 + rng.NextInt(3L);
            // la ciudad muerta y 1–3 chicas
            long made = 0;
            Village deadCity = default;
            while (made < want && next < sites.Length)
            {
                var s = sites[next++];
                var d = s.Direction;
                if (Ground(d) < 2L || Wet(d))
                {
                    continue;
                }
                if ((!_farFrom(villages, d, ScatterSpacing)) || (!clearOfLegends(d)))
                {
                    continue;
                }
                var cont = Atlas.ContinentAt(d);
                var v = _layout(villages.Length, d, VillageKind.Ruin, Culture.ForContinent(plates[cont.Id], Seed), cont.Id, _zoneLevel(d, start), folk: folk.Id, name: (made == 0) ? (string)(story.City) : (string)(null));
                if (v.Buildings.Where((Building b) => b.Kind == BuildingKind.Stele).IsEmpty)
                {
                    continue;
                }
                villages.Add(v);
                deadCity ??= v;
                made++;
            }
            // Un sobreviviente, a veces, cerca de su ciudad muerta.
            if ((deadCity is null) || rng.NextDouble() >= 0.5)
            {
                continue;
            }
            var (e1, e2) = deadCity.Basis;
            for (long t = 0; t < 12; t++)
            {
                double a = rng.NextDouble() * System.Math.PI * 2L;
                double dist = 120L + rng.NextDouble() * 200L;
                var d = (deadCity.Direction + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (dist / Radius)));
                d.Normalize();
                if (Ground(d) < 2L || Wet(d))
                {
                    continue;
                }
                var cont = Atlas.ContinentAt(d);
                var v = _hermit(villages.Length, d, Culture.ForContinent(plates[cont.Id], Seed), cont.Id, _zoneLevel(d, start), folk, story);
                if (v is null)
                {
                    continue;
                }
                villages.Add(v);
                break;
            }
        }
    }

    /// <summary>Un ermitaño de una raza extinta: una casa y él (§14.3).</summary>
    public Village _hermit(long id, Vector3 d, CultureId cid, long continentId, long level, Folk folk, FolkChronicle story)
    {
        var @base = _layout(id, d, VillageKind.Hamlet, cid, continentId, level, folk: folk.Id, name: $"Choza de {story.Last}");
        var house = ((Building)(object)@base.Buildings.Where((Building b) => b.Kind == BuildingKind.House).FirstOrNull);
        if ((house is null) || @base.People.IsEmpty)
        {
            return null;
        }
        var p = ((Villager)(object)@base.People.First);
        // Su choza es de piezas, como las demás (§16.1): la primera casa.
        var plan = ((FolkPlan)(object)@base.Plans.Where((FolkPlan x) => (x.House is not null) && (@base.Buildings[x.Building] == house)).FirstOrNull);
        return new Village(id: id, name: @base.Name, kind: VillageKind.Hamlet, culture: cid, continentId: continentId, x: d.X, y: d.Y, z: d.Z, ground: @base.Ground, radius: System.Math.Sqrt(house.U * house.U + house.V * house.V) + house.Width, buildings: DartList<Building>.Of(new Building[] { house }), people: DartList<Villager>.Of(new Villager[]
        {
            new Villager(id: p.Id, name: story.Last, role: VillagerRole.Sage, temper: Temper.Shy, home: p.Home, work: p.Work, plaza: p.Plaza, legs: p.Legs, team: p.Team, level: level, shift: p.Shift, tint: p.Tint, folk: folk.Id, indoors: p.Indoors),
        }), level: level, folk: folk.Id, scale: VillageScale.K, plans: D.Build(new DartList<FolkPlan>(), l14_ =>
        {
            if (plan is not null)
            {
                l14_.Add(plan.Of(0L));
            }
        }), rumors: D.Build(new DartList<string>(), l15_ =>
        {
            l15_.Add($"Soy el último de los {folk.Name}.");
            l15_.AddAll(story.Chapters.Skip(2L));
        }));
    }

    /// <summary>Rumores: el asentamiento más cercano y las ruinas más cercanas.</summary>
    public void _rumors(DartList<Village> villages, DartList<FolkChronicle> chronicles)
    {
        string about(double d)
        {
            return $"{D.Round((d / 100L)) * 100} u";
        }
        foreach (var v in villages)
        {
            if (!v.Inhabited)
            {
                continue;
            }
            Village near = default;
            Village ruin = default;
            double dn = 2500.0;
            double dr = 5000.0;
            foreach (var o in villages)
            {
                if (D.Identical(o, v) || (o.Kind == VillageKind.Camp))
                {
                    continue;
                }
                double d = Atlas.Distance(v.Direction, o.Direction);
                if (o.Kind == VillageKind.Ruin)
                {
                    if (d < dr)
                    {
                        dr = d;
                        ruin = o;
                    }
                }
                else if (d < dn && d > 50L)
                {
                    dn = d;
                    near = o;
                }
            }
            if (near is not null)
            {
                v.Rumors.Add(($"Hay {near.KindWithArticle} {Roster[near.Folk].OfThem} a unas " + $"{about(dn)} {Compass(v.Direction, near.Direction)}."));
            }
            if (ruin is not null)
            {
                var f = Roster[ruin.Folk];
                v.Rumors.Add(($"Dicen que {DartString.ReplaceFirst(f.OfThem, "de los", "los")} vivían " + $"{Compass(v.Direction, ruin.Direction)}, a unas {about(dr)}. " + "Ya no queda nadie."));
            }
        }
    }

    // ---------------------------------------------------------------------
    // Hogares de los legendarios (§9).
    public DartList<LegendHome> _legendHomes(DartList<Village> villages, Village city, Vector3 start)
    {
        var plates = Atlas.Continents.Plates;
        long startId = Atlas.Continents.StartId;
        ContinentCharacter charOf(Vector3 d)
        {
            return Atlas.ContinentAt(d).Character;
        }
        DartList<Site> sites(SiteKind k)
        {
            return D.Build(new DartList<Site>(), l16_ =>
            {
                foreach (var s in Atlas.Sites)
                {
                    if ((s.Kind == k) && (!Wet(s.Direction)))
                    {
                        l16_.Add(s);
                    }
                }
            });
        }
        double far(Vector3 d)
        {
            return Atlas.Distance(d, start);
        }
        var used = new DartSet<long>();
        Site pick(DartList<Site> list, System.Func<Site, bool> where = null, bool farthest = false)
        {
            Site best = default;
            foreach (var s in list)
            {
                if (used.Contains(s.Id) || ((where is not null) && (!where(s))))
                {
                    continue;
                }
                if ((best is null) || (farthest ? far(s.Direction) > far(best.Direction) : far(s.Direction) < far(best.Direction)))
                {
                    best = s;
                }
            }
            if (best is not null)
            {
                used.Add(best.Id);
            }
            return best;
        }
        var sanct = sites(SiteKind.Sanctuary);
        var ruins = sites(SiteKind.Ruin);
        var nests = sites(SiteKind.Nest);
        long? teacher(Vector3 d)
        {
            Village best = default;
            foreach (var v in villages)
            {
                if (!v.LeagueSite)
                {
                    continue;
                }
                if ((best is null) || Atlas.Distance(d, v.Direction) < Atlas.Distance(d, best.Direction))
                {
                    best = v;
                }
            }
            return (best is { } t17_ ? ((long?)t17_.Id) : default(long?));
        }
        LegendHome home(long n, Vector3 d, bool melody = false, double lift = 0.0)
        {
            return new LegendHome(n, d.X, d.Y, d.Z, System.Math.Max(Ground(d), (double)0L) + lift, teacherVillage: melody ? (long?)(teacher(d)) : (long?)(null));
        }
        Vector3 orStart(Site s)
        {
            return (s is { } t18_ ? t18_.Direction : default(Vector3)) ?? start;
        }
        DartList<LegendHome> @out = new DartList<LegendHome>();
        // 144: santuario del continente de inicio.
        @out.Add(home(144L, orStart(pick(sanct, where: (Site s) => Atlas.ContinentAt(s.Direction).Id == startId) ?? pick(sanct))));
        // 145: santuario de montaña.
        @out.Add(home(145L, orStart(pick(sanct, where: (Site s) =>
        {
            var c = charOf(s.Direction);
            return (c == ContinentCharacter.Highlands) || (c == ContinentCharacter.Fjords);
        }) ?? pick(sanct))));
        // 146 y 147: ruinas (mesetas o volcánico; luego otro continente).
        var r146 = pick(ruins, where: (Site s) =>
        {
            var c = charOf(s.Direction);
            return (c == ContinentCharacter.Mesas) || (c == ContinentCharacter.Volcanic);
        }) ?? pick(ruins);
        @out.Add(home(146L, orStart(r146), melody: true));
        long c146 = (r146 is null) ? -1L : Atlas.ContinentAt(r146.Direction).Id;
        @out.Add(home(147L, orStart(pick(ruins, where: (Site s) => Atlas.ContinentAt(s.Direction).Id != c146) ?? pick(ruins)), melody: true));
        // 148: un farallón del mar abierto, flotando sobre él.
        Landmark stack = default;
        foreach (var l in Atlas.Landmarks)
        {
            if ((l.Kind != LandmarkKind.SeaStack) && (l.Kind != LandmarkKind.FlagshipIsland))
            {
                continue;
            }
            bool open = plates[Atlas.ContinentAt(l.Direction).Id].Character == ContinentCharacter.OpenSea;
            if ((stack is null) || (open && (plates[Atlas.ContinentAt(stack.Direction).Id].Character != ContinentCharacter.OpenSea)))
            {
                stack = l;
            }
        }
        var d148 = (stack is { } t19_ ? t19_.Direction : default(Vector3)) ?? start;
        @out.Add(new LegendHome(148L, d148.X, d148.Y, d148.Z, ((stack is { } t20_ ? ((double?)t20_.TopHeight) : default(double?)) ?? 0.0) + 12L));
        // 149: el estadio de la ciudad.
        var stadium = ((Building)(object)city.Buildings.Where((Building b) => b.Kind == BuildingKind.Stadium).FirstOrNull);
        Vector3 d149 = (stadium is null) ? city.Direction : city.At(stadium.U, stadium.V, Radius);
        @out.Add(home(149L, d149));
        // 150: el nido más alto.
        Site nest = default;
        foreach (var s in nests)
        {
            if ((nest is null) || s.Height > nest.Height)
            {
                nest = s;
            }
        }
        @out.Add(home(150L, orStart(nest)));
        // 151: el santuario más lejano del inicio.
        @out.Add(home(151L, orStart(pick(sanct, farthest: true))));
        return @out;
    }

    public long _zoneLevel(Vector3 d, Vector3 start)
    {
        return D.Round((5L + ((35L * Atlas.Distance(d, start)) / (System.Math.PI * Radius))));
    }

    public DartList<DuelCreature> _team(DartRandom rng, long size, long level, string element = null)
    {
        var pool = _implemented;
        if (element == "arrecife")
        {
            pool = D.Build(new DartList<SpeciesDef>(), l21_ =>
            {
                foreach (var s in _implemented)
                {
                    if (s.Family == CreatureFamilyId.Reef)
                    {
                        l21_.Add(s);
                    }
                }
            });
        }
        else if (element is not null)
        {
            pool = D.Build(new DartList<SpeciesDef>(), l22_ =>
            {
                foreach (var s in _implemented)
                {
                    if (s.Elements.Any((CreatureElement e) => e.EnumName == element))
                    {
                        l22_.Add(s);
                    }
                }
            });
        }
        if (pool.IsEmpty)
        {
            pool = _implemented;
        }
        return D.Build(new DartList<DuelCreature>(), l23_ =>
        {
            for (long i = 0; i < size; i++)
            {
                l23_.Add(new DuelCreature(pool[rng.NextInt(pool.Length)].Number, System.Math.Max(1L, level - (size - 1 - i) * 2 + rng.NextInt(3L) - 1), rng.NextInt(D.Shl(1L, 30))));
            }
        });
    }

    // ---------------------------------------------------------------------
    // Trazado de una aldea (§5).
    public Village _layout(long id, Vector3 center, VillageKind kind, CultureId cid, long continentId, long level, long folk = 0, string name = null)
    {
        const double k = 2.45;
        var culture = Culture.Of(cid);
        var rng = new DartRandom(Seed * 7919 + id * 104729 + 1);
        var names = new NameGen(culture, Seed * 31 + id * 977);
        bool city = kind == VillageKind.City;
        bool league = (kind == VillageKind.Village) || city;
        bool metro = kind == VillageKind.Metropolis;
        bool town = kind == VillageKind.Town;
        bool hamlet = kind == VillageKind.Hamlet;
        bool ruin = kind == VillageKind.Ruin;
        bool big = city || metro;
        // Las casas de la liga no cambian de forma; las nuevas, con la escala
        // de su raza. Todo × k: a la medida del viajero (§14.10).
        double scale = (league ? 1.0 : Roster[folk].HouseScale) * k;
        var (e1, e2) = VillageLib.TangentBasis(center);
        Vector3 at(double u, double v)
        {
            var o24_ = (center + (((e1 * u) + (e2 * v)) / Radius));
            o24_.Normalize();
            return o24_;
        }
        double h(double u, double v)
        {
            return Ground(at(u, v));
        }
        // Casas de piezas (§16.1): la casa de cada edificio y su ancho en
        // celdas (3–5) según un número del generador (el mismo que antes daba
        // el ancho: así no se corre lo que sigue).
        const double cell = 0.7;
        var planOf = DartMap<Building, FolkPlan>.Identity();
        long houseTry = 0;
        long cellsOf(double t)
        {
            return 3 + D.Clamp(D.Floor((t * 3L)), 0L, 2L);
        }
        const double houseH = 1.205;
        DartList<Building> buildings = new DartList<Building>();
        DartList<float[]> streets = new DartList<float[]>();
        DartList<float[]> streetGround = new DartList<float[]>();
        float[] plazaGround = null;
        DartList<(double, double, double)> circles = new DartList<(double, double, double)>();
        // u, v, radio
        double clear = (city ? 2.6 : metro ? 2.2 : hamlet ? 1.0 : 1.4) * k;
        double gap = 0.15 * k;
        bool hits(double u, double v, double r)
        {
            return circles.Any(((double, double, double) c) =>
            {
                double du = u - c.Item1;
                double dv = v - c.Item2;
                return du * du + dv * dv <= (r + c.Item3 + gap) * (r + c.Item3 + gap);
            });
        }
        bool free(double u, double v, double r)
        {
            return u * u + v * v > clear * clear + r * r && (!hits(u, v, r));
        }
        // Pone un edificio en (u, v) mirando a [yaw]; null si cae al agua, en
        // pendiente o encima de otro.
        Building placeAt(BuildingKind bk, double u, double v, double yaw, double w, double d, double ht, long color = 0, double slope = 0.35, bool plazaOk = false, double? radius = default, bool register = true, long cells = 0)
        {
            // Las casas en fila usan un radio chico (la calle las ordena); los
            // tramos de muralla no se anotan (van pegados uno al otro).
            double rad = radius ?? (System.Math.Sqrt(w * w + d * d) / 2L);
            if (plazaOk ? hits(u, v, rad) : !free(u, v, rad))
            {
                return null;
            }
            double cy = System.Math.Cos(yaw);
            double sy = System.Math.Sin(yaw);
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            // El suelo bajo todo el zócalo (esquinas, medios de cada lado y el
            // centro, un poco más afuera que la pared), §14.11: en ladera el
            // zócalo de piedra tapa el desnivel sin huecos ni paredes enterradas.
            double hd = (d / 2L) + 0.05 * k;
            double hw = (w / 2L) + 0.05 * k;
            foreach (double a in DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 1.0 }))
            {
                foreach (double b2 in DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 1.0 }))
                {
                    double lu = a * hd;
                    double lv = b2 * hw;
                    double pu = u + lu * cy - lv * sy;
                    double pv = v + lu * sy + lv * cy;
                    var p = at(pu, pv);
                    if (Wet(p))
                    {
                        return null;
                    }
                    double g = Ground(p);
                    lo = System.Math.Min(lo, g);
                    hi = System.Math.Max(hi, g);
                }
            }
            if (((hi - lo) / System.Math.Sqrt(w * w + d * d)) > slope)
            {
                return null;
            }
            // Delante de la puerta (+f), donde van los escalones.
            double du = (d / 2L) + 0.35 * k;
            double door2 = Ground(at(u + du * cy, v + du * sy));
            // La casa de piezas, asentada como un plano del jugador (§16.1):
            // si pide demasiado cimiento, no va aquí.
            FolkPlan plan = default;
            if ((bk == BuildingKind.House) && cells > 0)
            {
                var hr = new DartRandom(Seed * 7919 + id * 104729 + 7 * (++houseTry));
                var style = FolkHouses.StyleFor(culture.RoofStyle, hr, FolkCraft.Of(Roster, folk));
                plan = FolkHouses.Seat(u: u, v: v, yaw: yaw, width: cells, style: style, heightAt: h, twoStory: (town || metro) && (cells == 4) && hr.NextDouble() < 0.35);
                if (plan is null)
                {
                    return null;
                }
            }
            if (register)
            {
                circles.Add((u, v, rad));
            }
            var b = new Building(kind: bk, u: u, v: v, yaw: yaw, width: w, depth: d, height: ht, @base: lo - 0.3 * k, floor: (plan is { } t25_ ? ((double?)t25_.H0) : default(double?)) ?? (hi + 0.05 * k), windows: 1 + rng.NextInt(3L), color: color, door: (plan is { } t26_ ? ((double?)t26_.H0) : default(double?)) ?? System.Math.Min(door2, hi + 0.05 * k));
            if (plan is not null)
            {
                planOf[b] = plan;
            }
            return b;
        }
        // La huerta [b], recién puesta, en tierra que se pueda arar (`granja.md` §4.8).
        Building field(Building b, System.Func<double, double, double, bool> fits)
        {
            (double, double, double) mine = circles.RemoveLast();
            var o = GardenSpot.Seat(b, k, h, (double u, double v) => Wet(at(u, v)), fits);
            circles.Add((o.U, o.V, mine.Item3));
            return o;
        }
        // Intenta poner un edificio en el anillo [ring], mirando a la plaza.
        Building place(BuildingKind bk, double ring, double w, double d, double ht, long color = 0, long cells = 0)
        {
            for (long t = 0; t < 14; t++)
            {
                double ang = rng.NextDouble() * System.Math.PI * 2L;
                double r = ring + (rng.NextDouble() - 0.5) * 0.8 * k;
                double u = System.Math.Cos(ang) * r;
                double v = System.Math.Sin(ang) * r;
                var b = placeAt(bk, u, v, System.Math.Atan2(-v, -u), w, d, ht, color: color, cells: cells);
                if (b is not null)
                {
                    return b;
                }
            }
            return null;
        }
        void put(Building b)
        {
            if (b is not null)
            {
                buildings.Add(b);
            }
        }
        // Una calle de (u0, v0) a (u1, v1), con un punto por unidad.
        double streetW = 0.0;
        void street(double u0, double v0, double u1, double v1)
        {
            double len = System.Math.Sqrt((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0));
            long n = System.Math.Max(1L, D.Ceil(len));
            float[] @out = new float[(n + 1) * 3];
            // El suelo a lo ancho de la calle, de una orilla a la otra: la calle va
            // apoyada en él, sin terraplén (§19.6).
            const int across = Village.StreetAcross;
            float[] ground = new float[(n + 1) * across];
            double half = streetW / 2L;
            double su = (len < 1e-9) ? 0.0 : ((-(v1 - v0)) / len) * half;
            double sv = (len < 1e-9) ? 0.0 : ((u1 - u0) / len) * half;
            for (long i = 0; i <= n; i++)
            {
                double u = u0 + (((u1 - u0) * i) / n);
                double v = v0 + (((v1 - v0) * i) / n);
                @out[i * 3] = (float)(u);
                @out[i * 3 + 1] = (float)(v);
                for (int x = 0; x < across; x++)
                {
                    double e = 2.0 * x / (across - 1) - 1;
                    ground[i * across + x] = (float)h(u + su * e, v + sv * e);
                }
                @out[i * 3 + 2] = ground[i * across + across / 2];
            }
            streets.Add(@out);
            streetGround.Add(ground);
        }
        double size(double a, double b)
        {
            return a + rng.NextDouble() * (b - a);
        }
        double ring0 = (big ? 3.6 : 2.8) * k;
        double plazaR = (city ? 2.0 : (metro ? 1.8 : 1.0)) * k;
        // Trabajo de los vecinos de un caserío: la huerta.
        DartList<Building> fields = new DartList<Building>();
        if (league || ruin)
        {
            // ── Anillos alrededor de la plaza (la liga, §5; las ruinas, §14.3).
            if (city)
            {
                // El estadio: un anillo de gradas de 3 u de radio (× k).
                put(place(BuildingKind.Stadium, 7.5 * k, 6.2 * k, 6.2 * k, 0.6 * k));
            }
            if (league)
            {
                foreach (var it27_ in DartList<(BuildingKind, long)>.Of(new (BuildingKind, long)[]
                {
                    (BuildingKind.Market, culture.Cloth[0]),
                    (BuildingKind.Sage, culture.Trim),
                }))
                {
                    var bk = it27_.Item1;
                    long color = it27_.Item2;
                    put(place(bk, ring0, size(0.7, 0.9) * scale, size(0.6, 0.8) * scale, size(0.5, 0.6) * scale, color: color));
                }
            }
            if (kind == VillageKind.Village)
            {
                // Reserva para el maestro (si a la aldea le toca uno, §4).
                put(place(BuildingKind.MasterHall, ring0 + 1.6 * k, 1.3 * k, 1.1 * k, 0.8 * k, color: culture.Cloth[1]));
            }
            if (ruin)
            {
                // Torres rotas, altas (se ven de lejos), y tres estelas (§14.3).
                long n = (name is not null) ? 2L : 1L;
                for (long t = 0; t < n; t++)
                {
                    for (long tries = 0; tries < 3; tries++)
                    {
                        var b = place(BuildingKind.Tower, (3.2 + t * 2.4 + tries * 1.4) * k, 0.8 * scale, 0.8 * scale, size(3.0, 6.0) * k, color: culture.Cloth[D.Mod(t, culture.Cloth.Length)]);
                        if (b is null)
                        {
                            continue;
                        }
                        buildings.Add(b);
                        break;
                    }
                }
                for (long t = 0; t < 3; t++)
                {
                    put(place(BuildingKind.Stele, 1.7 * k, 0.3 * k, 0.12 * k, 0.55 * k));
                }
            }
            long want = ((long)(kind switch
            {
                var c28_ when c28_ == VillageKind.City => 26 + rng.NextInt(9L),
                var c29_ when c29_ == VillageKind.Village => 8 + rng.NextInt(7L),
                _ => ((name is not null) ? 18L : 7L) + rng.NextInt(6L),
            }));
            DartList<double> rings = (city || (ruin && (name is not null))) ? DartList<double>.Unmodifiable(new double[] { 4.6, 6.0, 7.4, 8.8, 10.2, 11.6, 13.0, 14.4, 15.8 }) : DartList<double>.Unmodifiable(new double[] { 2.8, 4.2, 5.6, 7.0, 8.2 });
            long ri = 0;
            long misses = 0;
            while (buildings.Length < want && misses < 60)
            {
                Building b = ruin ? place(BuildingKind.Ruin, rings[D.Mod(ri, rings.Length)] * k, size(0.6, 1.2) * scale, size(0.55, 1.0) * scale, size(0.15, 0.55) * scale) : ((System.Func<Building>)(() =>
                {
                    // Ancho en celdas; fondo y alto, los de la grilla (§16.1).
                    long wc = cellsOf(rng.NextDouble());
                    rng.NextDouble();
                    rng.NextDouble();
                    return place(BuildingKind.House, rings[D.Mod(ri, rings.Length)] * k, wc * cell, 2L * cell, houseH, cells: wc);
                }))();
                ri++;
                if (b is null)
                {
                    misses++;
                }
                else
                {
                    buildings.Add(b);
                }
            }
        }
        else if (hamlet)
        {
            // ── Caserío: 3–6 casas juntas alrededor de un patio, con huerta.
            long n = 3 + rng.NextInt(4L);
            double turn = rng.NextDouble() * System.Math.PI * 2L;
            for (long i = 0; i < n; i++)
            {
                for (long t = 0; t < 4; t++)
                {
                    double ang = turn + ((i + rng.NextDouble() * 0.3) / n) * System.Math.PI * 2L;
                    double r = (2.0 + rng.NextDouble() * 0.6 + t * 0.5) * k;
                    double u = System.Math.Cos(ang) * r;
                    double v = System.Math.Sin(ang) * r;
                    long wc = cellsOf(rng.NextDouble());
                    rng.NextDouble();
                    rng.NextDouble();
                    var b = placeAt(BuildingKind.House, u, v, System.Math.Atan2(-v, -u), wc * cell, 2L * cell, houseH, cells: wc);
                    if (b is null)
                    {
                        continue;
                    }
                    buildings.Add(b);
                    break;
                }
            }
            // Una o dos huertas afuera del patio.
            for (long g = 0; g < 1 + rng.NextInt(2L); g++)
            {
                for (long t = 0; t < 8; t++)
                {
                    double ang = rng.NextDouble() * System.Math.PI * 2L;
                    double r = (3.6 + t * 0.3) * k;
                    double u = System.Math.Cos(ang) * r;
                    double v = System.Math.Sin(ang) * r;
                    var b = placeAt(BuildingKind.Garden, u, v, System.Math.Atan2(-v, -u), 1.4 * k, 1.0 * k, 0.12 * k);
                    if (b is null)
                    {
                        continue;
                    }
                    b = field(b, free);
                    buildings.Add(b);
                    fields.Add(b);
                    break;
                }
            }
            // Un sendero que sale del patio.
            double @out = rng.NextDouble() * System.Math.PI * 2L;
            streetW = 0.5 * k;
            street(0.0, 0.0, System.Math.Cos(@out) * 6L * k, System.Math.Sin(@out) * 6L * k);
            // Las razas raras solo tienen caseríos: ahí va su torre (§19.4),
            // del lado contrario al sendero y sin gastar azar.
            if (!Roster[folk].Base)
            {
                for (long t = 0; t < 18; t++)
                {
                    double ang = @out + System.Math.PI + (D.IsOdd(t) ? 1 : -1) * D.DivInt((t % 9) + 1, 2) * 0.45;
                    double r = (3.4 + (t / 9) * 1.0) * k;
                    double u = System.Math.Cos(ang) * r;
                    double v = System.Math.Sin(ang) * r;
                    var b = placeAt(BuildingKind.Tower, u, v, System.Math.Atan2(-v, -u), 0.62 * k, 0.62 * k, 1.9 * k, color: culture.Cloth[0], slope: 0.6);
                    if (b is null) continue;
                    buildings.Add(b);
                    break;
                }
            }
        }
        else
        {
            // ── Pueblo (una calle con plaza) o ciudad (cuadrícula, plaza grande,
            // muralla con puertas y torres), §14.10.
            double theta = rng.NextDouble() * System.Math.PI;
            double au = System.Math.Cos(theta);
            double av = System.Math.Sin(theta);
            // a lo largo
            double nu = -av;
            double nv = au;
            // de costado
            (double, double) xy(double a, double n)
            {
                return (au * a + nu * n, av * a + nv * n);
            }
            streetW = (metro ? 1.0 : 0.9) * k;
            plazaR = (metro ? 2.2 : 1.6) * k;
            double reachHalf = metro ? (7.5 + rng.NextDouble() * 1.5) * k : 0.0;
            double block = 3.8 * k;
            // Edificios de la plaza: mercado y sabio a los lados, torres en las
            // esquinas.
            foreach (var it31_ in DartList<(BuildingKind, double, long)>.Of(new (BuildingKind, double, long)[]
            {
                (BuildingKind.Market, 1.0, culture.Cloth[0]),
                (BuildingKind.Sage, -1.0, culture.Trim),
            }))
            {
                var bk = it31_.Item1;
                double side = it31_.Item2;
                long color = it31_.Item3;
                double d = size(0.7, 0.85) * scale;
                var (u, v) = xy(0.0, side * (plazaR + (d / 2L) + 0.2 * k));
                put(placeAt(bk, u, v, System.Math.Atan2(-v, -u), size(0.9, 1.1) * scale, d, size(0.55, 0.65) * scale, color: color, plazaOk: true));
            }
            long towers = metro ? 2L : 1L;
            for (long t = 0; t < towers; t++)
            {
                double c = (t == 0) ? 1.0 : -1.0;
                var (u, v) = xy(c * (plazaR + 0.6 * k), c * (plazaR + 0.6 * k));
                put(placeAt(BuildingKind.Tower, u, v, System.Math.Atan2(-v, -u), 0.8 * scale, 0.8 * scale, size(2.5, 4.0) * scale, color: culture.Cloth[D.Mod(t, culture.Cloth.Length)], slope: 0.6, plazaOk: true));
            }
            // Calles: el pueblo, una; la ciudad, tres a lo largo y tres de costado.
            DartList<(bool, double, double)> lines = new DartList<(bool, double, double)>();
            // (a lo largo, desvío, medio largo)
            if (metro)
            {
                foreach (double off in DartList<double>.Of(new double[] { 0.0, -block, block }))
                {
                    lines.Add((true, off, reachHalf));
                    lines.Add((false, off, reachHalf));
                }
            }
            else
            {
                lines.Add((true, 0.0, (4.5 + rng.NextDouble() * 2.5) * k));
            }
            foreach (var it32_ in lines)
            {
                bool along = it32_.Item1;
                double off = it32_.Item2;
                double half = it32_.Item3;
                var (u0, v0) = along ? xy((-half) - 1L * k, off) : xy(off, (-half) - 1L * k);
                var (u1, v1) = along ? xy(half + 1L * k, off) : xy(off, half + 1L * k);
                street(u0, v0, u1, v1);
            }
            long want = metro ? 40 + rng.NextInt(20L) : 9 + rng.NextInt(6L);
            bool crossing(double a, double n, double margin)
            {
                if (!metro)
                {
                    return false;
                }
                foreach (double off in DartList<double>.Of(new double[] { 0.0, -block, block }))
                {
                    if (System.Math.Abs((a - off)) < (streetW / 2L) + margin)
                    {
                        return true;
                    }
                }
                return false;
            }
            // Casas a los dos lados de cada calle, mirando a la calle.
            foreach (var it33_ in lines)
            {
                bool along = it33_.Item1;
                double off = it33_.Item2;
                double half = it33_.Item3;
                foreach (double sideSign in DartList<double>.Of(new double[] { 1.0, -1.0 }))
                {
                    double t = -half;
                    while (t < half && buildings.Length < want + towers + 2)
                    {
                        long wc = cellsOf(rng.NextDouble());
                        rng.NextDouble();
                        double w = wc * cell;
                        double d = 2L * cell;
                        double a = t + (w / 2L);
                        double n = off + sideSign * ((streetW / 2L) + 0.15 * k + (d / 2L));
                        // Un pasillo entre casa y casa (§16.2): cada una se lee sola.
                        t += w + size(0.3, 0.6) * k;
                        // Ni en la plaza ni en los cruces.
                        double pa = along ? a : n;
                        double pn = along ? n : a;
                        if (System.Math.Abs(pa) < plazaR + 0.6 * k && System.Math.Abs(pn) < plazaR + 0.6 * k)
                        {
                            continue;
                        }
                        if (crossing(a, n, (w / 2L) + 0.1 * k))
                        {
                            continue;
                        }
                        var (u, v) = along ? xy(a, n) : xy(n, a);
                        // Mira a la calle.
                        var (fu, fv) = along ? xy(0.0, -sideSign) : xy(-sideSign, 0.0);
                        rng.NextDouble();
                        put(placeAt(BuildingKind.House, u, v, System.Math.Atan2(fv, fu), w, d, houseH, plazaOk: true, radius: System.Math.Min(w, d) / 2L, cells: wc));
                    }
                }
            }
            if (metro)
            {
                // Muralla: cuatro lados con puertas donde salen las calles
                // principales y torres en las puertas y las esquinas.
                double r = reachHalf + 1.6 * k;
                const double seg = 1.4;
                double thick = 0.28 * k;
                double tall = 0.8 * k;
                for (long side = 0; side < 4; side++)
                {
                    bool along = D.IsEven(side);
                    double sign = (side < 2) ? 1.0 : -1.0;
                    for (double t = -r; t < r - 0.1; t += seg * k)
                    {
                        double mid = t + ((seg * k) / 2L);
                        bool gate = System.Math.Abs(mid) < (streetW / 2L) + 0.7 * k;
                        var (u, v) = along ? xy(mid, sign * r) : xy(sign * r, mid);
                        double yaw = along ? System.Math.Atan2((-sign) * nv, (-sign) * nu) : System.Math.Atan2((-sign) * av, (-sign) * au);
                        if (gate)
                        {
                            continue;
                        }
                        put(placeAt(BuildingKind.Wall, u, v, yaw, seg * k * 1.02, thick, tall, color: culture.Trim, slope: 0.6, plazaOk: true, radius: thick, register: false));
                    }
                    foreach (double t in DartList<double>.Of(new double[] { -r, (streetW / 2L) + 0.75 * k, -((streetW / 2L) + 0.75 * k) }))
                    {
                        var (u, v) = along ? xy(t, sign * r) : xy(sign * r, t);
                        put(placeAt(BuildingKind.Tower, u, v, System.Math.Atan2(-v, -u), 0.7 * k, 0.7 * k, 1.6 * k, color: culture.Cloth[D.Mod(side, culture.Cloth.Length)], slope: 0.6, plazaOk: true));
                    }
                }
            }
        }
        // ── Lo de piezas que no es casa (§16.2): la plaza del pozo, huertas
        // con valla en el pueblo y faroles en la calle. Con su propio
        // generador, para no correr lo que sigue.
        DartList<FolkPlan> extras = new DartList<FolkPlan>();
        var extra = new DartRandom(Seed * 6131 + id * 271 + 5);
        // El edificio que tapa (u, v) con [m] de margen, o null.
        Building buildingAt(double u, double v, double m, DartSet<Building> skip = null, DartList<Building> among = null)
        {
            foreach (var b in among ?? buildings)
            {
                if ((skip is not null) && skip.Contains(b))
                {
                    continue;
                }
                // Una casa de piezas: su huella y la escalera delante de la puerta.
                if (planOf[b] is var s34_ && s34_ is { } t35_ && t35_ is var p)
                {
                    var hs = p.House;
                    double du2 = u - p.U;
                    double dv2 = v - p.V;
                    double sn = System.Math.Sin(p.Yaw);
                    double cs = System.Math.Cos(p.Yaw);
                    double x = du2 * sn - dv2 * cs;
                    double z = (-du2) * cs - dv2 * sn;
                    if (System.Math.Abs(x) < hs.HalfWidth + m && System.Math.Abs(z) < hs.HalfDepth + m)
                    {
                        return b;
                    }
                    if (System.Math.Abs((x - hs.Threshold.X)) < (cell / 2L) + m && z < 0L && z > hs.Outside.Z - m)
                    {
                        return b;
                    }
                    continue;
                }
                double du = u - b.U;
                double dv = v - b.V;
                double a = du * System.Math.Cos(b.Yaw) + dv * System.Math.Sin(b.Yaw);
                double c = (-du) * System.Math.Sin(b.Yaw) + dv * System.Math.Cos(b.Yaw);
                if (a > ((-b.Depth) / 2L) - m && a < (b.Depth / 2L) + m && System.Math.Abs(c) < (b.Width / 2L) + m)
                {
                    return b;
                }
            }
            return null;
        }
        bool inBuilding(double u, double v, double m)
        {
            return buildingAt(u, v, m) is not null;
        }
        bool onStreet(double u, double v, double m)
        {
            double r = (streetW / 2L) + m;
            foreach (var line in streets)
            {
                for (long i = 0; i + 1 < line.Length; i += 3L)
                {
                    double du = u - (double)line[i];
                    double dv = v - (double)line[i + 1];
                    if (du * du + dv * dv < r * r)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        // ── Casas con carácter (§17.4): ocupan el lugar de una casa común (y
        // de la que quede debajo), con su frente en la misma línea.
        var taste = new DartRandom(Seed * 8053 + id * 389 + 11);
        bool grandAt(Building old, string gid)
        {
            const double c = 0.7;
            var bp = FolkHouses.GrandPlan(gid);
            double w = bp.Width * c;
            double d = bp.Depth * c;
            double cy = System.Math.Cos(old.Yaw);
            double sy = System.Math.Sin(old.Yaw);
            (double, DartSet<Building>, double, double, double)? best = default;
            double span = (System.Math.Sqrt(w * w + d * d) / 2L) + 1.5;
            var near = D.Build(new DartList<Building>(), l36_ =>
            {
                foreach (var b2 in buildings)
                {
                    if (System.Math.Sqrt((b2.U - old.U) * (b2.U - old.U) + (b2.V - old.V) * (b2.V - old.V)) < span + 4L * c + (d / 2L) + System.Math.Sqrt(b2.Width * b2.Width + b2.Depth * b2.Depth))
                    {
                        l36_.Add(b2);
                    }
                }
            });
            var road = D.Build(new DartList<(double, double)>(), l37_ =>
            {
                foreach (var line in streets)
                {
                    for (long i = 0; i + 1 < line.Length; i += 3L)
                    {
                        if (System.Math.Abs(((double)line[i] - old.U)) < span + 4L * c + d && System.Math.Abs(((double)line[i + 1] - old.V)) < span + 4L * c + d)
                        {
                            l37_.Add(((double)line[i], (double)line[i + 1]));
                        }
                    }
                }
            });
            double half2 = (streetW * streetW) / 4L;
            for (long t = 0; t < 9; t++)
            {
                // Corrida a lo largo del frente: 0, 1, −1, 2, −2… celdas.
                double slide = (D.IsOdd(t) ? 1L : -1L) * (D.DivInt((t + 1), 2)) * c;
                double back = (old.Depth / 2L) - (d / 2L);
                double cu2 = old.U + cy * back - sy * slide;
                double cv2 = old.V + sy * back + cy * slide;
                var gone2 = DartSet<Building>.Of(new Building[] { old });
                bool ok = true;
                // Primero lo barato de descartar: agua o demasiado desnivel.
                double lo2 = DartDouble.Infinity;
                double hi = -DartDouble.Infinity;
                foreach (double a in DartList<double>.Unmodifiable(new double[] { -0.5, 0.0, 0.5 }))
                {
                    foreach (double s in DartList<double>.Unmodifiable(new double[] { -0.5, 0.0, 0.5 }))
                    {
                        var p = at(cu2 + cy * a * d - sy * s * w, cv2 + sy * a * d + cy * s * w);
                        if (Wet(p))
                        {
                            ok = false;
                        }
                        double g = Ground(p);
                        lo2 = System.Math.Min(lo2, g);
                        hi = System.Math.Max(hi, g);
                    }
                }
                if ((!ok) || hi - lo2 > PlanSeat.TallFooting)
                {
                    continue;
                }
                // La huella con un paso alrededor; adelante, además, la entrada.
                for (double a = ((-d) / 2L) - 0.4; ok && a <= (d / 2L) + 1.0; a += 0.35)
                {
                    for (double s = ((-w) / 2L) - 0.4; ok && s <= (w / 2L) + 0.4; s += 0.35)
                    {
                        double pu = cu2 + cy * a - sy * s;
                        double pv = cv2 + sy * a + cy * s;
                        bool inside = a <= (d / 2L);
                        if (inside && (pu * pu + pv * pv < (plazaR + 0.3) * (plazaR + 0.3) || road.Any(((double, double) q) => (pu - q.Item1) * (pu - q.Item1) + (pv - q.Item2) * (pv - q.Item2) < half2)))
                        {
                            ok = false;
                        }
                        else if (buildingAt(pu, pv, 0.1, skip: gone2, among: near) is var s38_ && s38_ is { } t39_ && t39_ is var b2)
                        {
                            bool plain = (b2.Kind == BuildingKind.House) && ((planOf[b2] is { } t41_ && t41_.House is { } t40_ ? t40_.Grand : default(string)) is null);
                            if (plain && gone2.Length < 3)
                            {
                                gone2.Add(b2);
                            }
                            else
                            {
                                ok = false;
                            }
                        }
                    }
                }
                if (!ok)
                {
                    continue;
                }
                double cost = gone2.Length + 0.01 * t;
                if ((best is null) || cost < best.Value.Item1)
                {
                    best = (cost, gone2, cu2, cv2, lo2);
                }
                if (gone2.Length == 1)
                {
                    break;
                }
            }
            if (best is null)
            {
                return false;
            }
            var (_, gone, cu, cv, lo) = best.Value;
            // Que siga habiendo casas comunes: la aldea no se vacía.
            long plainLeft = buildings.Where((Building b2) => (b2.Kind == BuildingKind.House) && (!gone.Contains(b2))).Length;
            if (plainLeft < (hamlet ? 2L : 4L))
            {
                return false;
            }
            var plan = FolkHouses.Grand(id: gid, u: cu, v: cv, yaw: old.Yaw, heightAt: h);
            if (plan is null)
            {
                return false;
            }
            double top = plan.House.WallTop;
            var b = new Building(kind: old.Kind, u: cu, v: cv, yaw: old.Yaw, width: w, depth: d, height: top - d * 0.35, @base: lo - 0.4 * k, floor: plan.H0, windows: old.Windows, color: old.Color, door: plan.H0);
            circles.RemoveWhere(((double, double, double) q) => gone.Any((Building g) => (g.U == q.Item1) && (g.V == q.Item2)));
            for (double a = ((-d) / 2L) + c; a < (d / 2L); a += 2L * c)
            {
                for (double s = ((-w) / 2L) + c; s < (w / 2L); s += 2L * c)
                {
                    circles.Add((cu + cy * a - sy * s, cv + sy * a + cy * s, c * 1.4));
                }
            }
            buildings[buildings.IndexOf(old)] = b;
            buildings.RemoveWhere(((a0) => gone.Contains(a0)));
            planOf[b] = plan;
            return true;
        }
        if (!ruin)
        {
            // Las de la plaza, en la casa común más cercana al centro donde
            // entren; la granja, en la más lejana. La del sabio, en su lugar.
            void settle(string gid, bool far = false)
            {
                var spots = D.Build(new DartList<Building>(), l42_ =>
                {
                    foreach (var b in buildings)
                    {
                        if ((b.Kind == BuildingKind.House) && ((planOf[b] is { } t44_ && t44_.House is { } t43_ ? t43_.Grand : default(string)) is null))
                        {
                            l42_.Add(b);
                        }
                    }
                });
                spots.Sort((Building a, Building b) => (far ? -1L : 1L) * D.Compare((a.U * a.U + a.V * a.V), b.U * b.U + b.V * b.V));
                foreach (var b in spots.Take(8L))
                {
                    if (grandAt(b, gid))
                    {
                        return;
                    }
                }
            }
            if (hamlet)
            {
                if (taste.NextDouble() < 0.6)
                {
                    settle(FolkHouses.Farm, far: true);
                }
            }
            else
            {
                var wise = ((Building)(object)buildings.Where((Building b) => b.Kind == BuildingKind.Sage).FirstOrNull);
                if (wise is not null)
                {
                    grandAt(wise, FolkHouses.Sage);
                }
                settle(FolkHouses.Inn);
                settle(FolkHouses.Forge);
                settle(FolkHouses.Farm, far: true);
            }
        }
        // El mercado, el sabio y el maestro también son casas de piezas y se entra
        // (§16.10). Con su propio azar: nada más se mueve.
        for (int i = 0; i < buildings.Length; i++)
        {
            var old = buildings[i];
            if (ruin || planOf[old] is not null || (old.Kind != BuildingKind.Market && old.Kind != BuildingKind.Sage && old.Kind != BuildingKind.MasterHall)) continue;
            var dice = new DartRandom(Seed * 7927 + id * 104729 + i);
            var style = FolkHouses.StyleFor(culture.RoofStyle, dice, FolkCraft.Of(Roster, folk));
            for (long wide = old.Kind == BuildingKind.MasterHall ? 4 : 3; wide >= 3; wide--)
            {
                var plan = FolkHouses.Seat(u: old.U, v: old.V, yaw: old.Yaw, width: wide, style: style, heightAt: h);
                if (plan is null) continue;
                // El zócalo, bajo la esquina más honda de la casa nueva; en ladera queda la de antes.
                double hw = wide * FolkHouses.C / 2, hd = FolkHouses.Depth * FolkHouses.C / 2, cy = System.Math.Cos(old.Yaw), sy = System.Math.Sin(old.Yaw), low = double.MaxValue;
                foreach (var (a, w) in new[] { (-hd, -hw), (hd, -hw), (hd, hw), (-hd, hw) }) low = System.Math.Min(low, h(old.U + a * cy - w * sy, old.V + a * sy + w * cy));
                if (plan.H0 - low - 0.05 * k > MaxSlope * 2 * System.Math.Sqrt(hw * hw + hd * hd)) continue;
                var b = new Building(kind: old.Kind, u: old.U, v: old.V, yaw: old.Yaw, width: wide * FolkHouses.C, depth: FolkHouses.Depth * FolkHouses.C, height: plan.House.WallTop, @base: low - 0.3 * k, floor: plan.H0, windows: old.Windows, color: old.Color, door: plan.H0);
                buildings[i] = b;
                planOf[b] = plan;
                break;
            }
        }
        if (hamlet || town || metro)
        {
            extras.Add(FolkHouses.Plaza(h));
            const int side = Village.PlazaSide;
            plazaGround = new float[side * side];
            for (var i = 0; i < side; i++)
            {
                for (var j = 0; j < side; j++) plazaGround[i * side + j] = (float)h((i - side / 2) * FolkHouses.C / 2, (j - side / 2) * FolkHouses.C / 2);
            }
            // Los aldeanos no se paran dentro del pozo.
            circles.Add((0.0, 0.0, 2.6));
        }
        if (town)
        {
            // Una o dos huertas detrás de las casas, fuera de las calles.
            for (long g = 0; g < 1 + extra.NextInt(2L); g++)
            {
                for (long t = 0; t < 12; t++)
                {
                    double ang = extra.NextDouble() * System.Math.PI * 2L;
                    double r = (3.2 + t * 0.35 + extra.NextDouble()) * k;
                    double u = System.Math.Cos(ang) * r;
                    double v = System.Math.Sin(ang) * r;
                    if (inBuilding(u, v, 2.3) || onStreet(u, v, 2.3))
                    {
                        continue;
                    }
                    var b = placeAt(BuildingKind.Garden, u, v, System.Math.Atan2(-v, -u), 1.4 * k, 1.0 * k, 0.12 * k, plazaOk: true);
                    if (b is null)
                    {
                        continue;
                    }
                    b = field(b, (double x, double y, double z) => !hits(x, y, z) && !inBuilding(x, y, 2.3) && !onStreet(x, y, 2.3));
                    buildings.Add(b);
                    fields.Add(b);
                    break;
                }
            }
        }
        foreach (var b in fields)
        {
            extras.Add(FolkHouses.Fence(u: b.U, v: b.V, yaw: b.Yaw, w: D.Ceil((b.Width / cell)), d: D.Ceil((b.Depth / cell)), heightAt: h));
        }
        if (town || metro)
        {
            // Un farol cada ~6 u a lo largo de cada calle, alternando el lado.
            DartList<(double, double)> lamps = new DartList<(double, double)>();
            foreach (var line in streets)
            {
                double side = 1.0;
                double walked = 3.0;
                for (long i = 0; i + 5 < line.Length; i += 3L)
                {
                    double du = (double)line[i + 3] - (double)line[i];
                    double dv = (double)line[i + 4] - (double)line[i + 1];
                    double len = System.Math.Sqrt(du * du + dv * dv);
                    if (len < 1e-6)
                    {
                        continue;
                    }
                    walked += len;
                    if (walked < 6L)
                    {
                        continue;
                    }
                    // Al borde de la calle, entre las escaleras de las casas.
                    double off = (streetW / 2L) - 0.15;
                    double pu = (double)line[i] - (dv / len) * off * side;
                    double pv = (double)line[i + 1] + (du / len) * off * side;
                    side = -side;
                    if (pu * pu + pv * pv < (plazaR + 0.5 * k) * (plazaR + 0.5 * k))
                    {
                        continue;
                    }
                    if (inBuilding(pu, pv, 0.25) || Wet(at(pu, pv)))
                    {
                        continue;
                    }
                    // En un cruce no cae sobre la otra calle.
                    bool crossing = false;
                    foreach (var other in streets)
                    {
                        if (D.Identical(other, line))
                        {
                            continue;
                        }
                        for (long j = 0; j + 1 < other.Length; j += 3L)
                        {
                            double eu = pu - (double)other[j];
                            double ev = pv - (double)other[j + 1];
                            if (eu * eu + ev * ev < ((streetW * streetW) / 4L))
                            {
                                crossing = true;
                            }
                        }
                    }
                    if (crossing)
                    {
                        continue;
                    }
                    walked = 0.0;
                    lamps.Add((pu, pv));
                }
            }
            if (lamps.IsNotEmpty)
            {
                extras.Add(FolkHouses.Lamps(lamps, h));
            }
        }
        double reach = 2.0 * k;
        foreach (var b in buildings)
        {
            reach = System.Math.Max(reach, System.Math.Sqrt(b.U * b.U + b.V * b.V) + b.Width);
        }
        if (ruin)
        {
            return new Village(id: id, name: name ?? names.Name(@long: true), kind: kind, culture: cid, continentId: continentId, x: center.X, y: center.Y, z: center.Z, ground: Ground(center), radius: reach, buildings: buildings, people: new DartList<Villager>(), level: level, folk: folk, scale: k);
        }
        // Aldeanos (§6).
        DartList<Villager> people = new DartList<Villager>();
        Vector3 point(double u, double v)
        {
            return Vector3.Create(u, v, h(u, v));
        }
        Vector3 door(Building b)
        {
            if (planOf[b] is var s45_ && s45_ is { } t46_ && t46_ is var p && (p.House is not null))
            {
                return p.VillagePoint(p.House.Outside);
            }
            double off = (b.Kind == BuildingKind.Stadium) ? 3.3 * k : (b.Depth / 2L) + 0.18 * k;
            double u = b.U + System.Math.Cos(b.Yaw) * off;
            double v = b.V + System.Math.Sin(b.Yaw) * off;
            return point(u, v);
        }
        float[] leg(Vector3 a, Vector3 b)
        {
            double len = System.Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            long n = System.Math.Max(1L, D.Ceil((len / (0.5 * k))));
            float[] @out = new float[(n + 1) * 3];
            for (long i = 0; i <= n; i++)
            {
                double t = (double)i / n;
                double u = a.X + (b.X - a.X) * t;
                double v = a.Y + (b.Y - a.Y) * t;
                @out[i * 3] = (float)(u);
                @out[i * 3 + 1] = (float)(v);
                @out[i * 3 + 2] = (float)((i == 0) ? a.Z : ((i == n) ? b.Z : h(u, v)));
            }
            return @out;
        }
        // Los tres caminos de la rutina (§6). Con casa de piezas (§16.6), la
        // casa queda adentro y los caminos cruzan la puerta: adentro → umbral
        // → afuera (pasada la escalera) → trabajo, y al revés de noche.
        DartList<float[]> legsOf(FolkPlan plan, Vector3 home, Vector3 work, Vector3 plaza)
        {
            var hs = (plan is { } t47_ ? t47_.House : default(FolkHouse));
            if ((plan is null) || (hs is null))
            {
                return DartList<float[]>.Of(new float[][] { leg(home, work), leg(work, plaza), leg(plaza, home) });
            }
            var thr = plan.VillagePoint(hs.Threshold);
            var @out = plan.VillagePoint(hs.Outside);
            var way = D.Build(new DartList<Vector3>(), l48_ =>
            {
                foreach ((double H, double X, double Z) p in hs.Approach)
                {
                    l48_.Add(plan.VillagePoint(p));
                }
            });
            float[] join(DartList<Vector3> head, float[] mid, DartList<Vector3> tail)
            {
                float[] r = new float[(head.Length + tail.Length) * 3 + mid.Length];
                long o = 0;
                foreach (var p in head)
                {
                    r[o++] = (float)(p.X);
                    r[o++] = (float)(p.Y);
                    r[o++] = (float)(p.Z);
                }
                r.SetAll(o, mid);
                o += mid.Length;
                foreach (var p in tail)
                {
                    r[o++] = (float)(p.X);
                    r[o++] = (float)(p.Y);
                    r[o++] = (float)(p.Z);
                }
                return r;
            }
            return DartList<float[]>.Of(new float[][]
            {
                join(D.Build(new DartList<Vector3>(), l49_ =>
                {
                    l49_.Add(home);
                    l49_.Add(thr);
                    l49_.AddAll(way);
                }), leg(@out, work), new DartList<Vector3>()),
                leg(work, plaza),
                join(new DartList<Vector3>(), leg(plaza, @out), D.Build(new DartList<Vector3>(), l50_ =>
                {
                    l50_.AddAll(way.Reversed);
                    l50_.Add(thr);
                    l50_.Add(home);
                })),
            });
        }
        Vector3 freeSpot(double r0, double r1)
        {
            for (long t = 0; t < 12; t++)
            {
                double ang = rng.NextDouble() * System.Math.PI * 2L;
                double r = r0 + rng.NextDouble() * (r1 - r0);
                double u = System.Math.Cos(ang) * r;
                double v = System.Math.Sin(ang) * r;
                if ((!Wet(at(u, v))) && (!hits(u, v, 0.05 * k)))
                {
                    return point(u, v);
                }
            }
            return point(0.8 * k, 0.0);
        }
        var houses = D.Build(new DartList<Building>(), l51_ =>
        {
            foreach (var b in buildings)
            {
                if (b.Kind == BuildingKind.House)
                {
                    l51_.Add(b);
                }
            }
        });
        var roles = D.Build(new DartList<VillagerRole>(), l52_ =>
        {
            if (!hamlet)
            {
                l52_.AddAll(DartList<VillagerRole>.Of(new VillagerRole[] { VillagerRole.Trader, VillagerRole.Sage }));
            }
            if (league)
            {
                for (long i = 0; i < (city ? 2L : 2 + rng.NextInt(2L)); i++)
                {
                    l52_.Add(VillagerRole.Trainer);
                }
            }
            if (town && rng.NextBool())
            {
                l52_.Add(VillagerRole.Trainer);
            }
            if (metro)
            {
                for (long i = 0; i < 1 + rng.NextInt(2L); i++)
                {
                    l52_.Add(VillagerRole.Trainer);
                }
            }
        });
        long count = ((long)(kind switch
        {
            var c53_ when c53_ == VillageKind.City => 20L,
            var c54_ when c54_ == VillageKind.Village => 6 + rng.NextInt(7L),
            var c55_ when c55_ == VillageKind.Hamlet => 3 + rng.NextInt(4L),
            var c56_ when c56_ == VillageKind.Town => 10 + rng.NextInt(5L),
            _ => 28 + rng.NextInt(9L),
        }));
        while (roles.Length < count)
        {
            roles.Add(VillagerRole.Neighbor);
        }
        // Raza de cada uno: las ciudades mezclan (§14.1). Con su propio
        // generador, para no mover lo que ya salía en las aldeas de la liga.
        var mix = new DartRandom(Seed * 3907 + id * 61 + 17);
        var others = D.Build(new DartList<long>(), l58_ =>
        {
            foreach (var f in Roster.Living)
            {
                if (f.Id != folk)
                {
                    l58_.Add(f.Id);
                }
            }
        });
        long folkOf()
        {
            return (big && others.IsNotEmpty && mix.NextDouble() < 0.3) ? others[mix.NextInt(others.Length)] : -1L;
        }
        for (long iLoop = 0; iLoop < roles.Length; iLoop++)
        {
            long i = iLoop;
            var role = roles[i];
            Building own = default;
            if (role == VillagerRole.Trader)
            {
                own = ((Building)(object)buildings.Where((Building b) => b.Kind == BuildingKind.Market).FirstOrNull);
            }
            else if (role == VillagerRole.Sage)
            {
                own = ((Building)(object)buildings.Where((Building b) => b.Kind == BuildingKind.Sage).FirstOrNull);
            }
            var homeB = own ?? (houses.IsEmpty ? (Building)(null) : (Building)(houses[D.Mod(i, houses.Length)]));
            FolkPlan homePlan = (homeB is null) ? (FolkPlan)(null) : (FolkPlan)(planOf[homeB]);
            Vector3 home = (homeB is null) ? freeSpot(2L * k, 4L * k) : ((homePlan is { } t59_ ? t59_.House : default(FolkHouse)) is not null) ? homePlan.VillagePoint(homePlan.House.Stand) : door(homeB);
            Vector3 work = ((Vector3)(role switch
            {
                var c60_ when c60_ == VillagerRole.Trainer => freeSpot(reach + 0.6 * k, reach + 4L * k),
                var c61_ when (own is not null) => door(own),
                var c62_ when fields.IsNotEmpty => ((System.Func<Vector3>)(() =>
                {
                    // En la huerta, a lo largo de un surco.
                    var f = fields[D.Mod(i, fields.Length)];
                    double s = (rng.NextDouble() - 0.5) * f.Width * 0.8;
                    return point(f.U - System.Math.Sin(f.Yaw) * s, f.V + System.Math.Cos(f.Yaw) * s);
                }))(),
                _ => freeSpot(1.6 * k, reach),
            }));
            var plaza = freeSpot(plazaR + 0.3 * k, plazaR + 1.4 * k);
            var pid = $"aldea:{id}:{i}";
            var team = _team(rng, ((long)(role switch
            {
                var c64_ when c64_ == VillagerRole.Trainer => 2L,
                var c65_ when c65_ == VillagerRole.Neighbor => 1L,
                _ => 1 + rng.NextInt(2L),
            })), (role == VillagerRole.Trainer) ? System.Math.Max(3L, D.Round((level * 0.9))) : level);
            people.Add(new Villager(id: pid, name: names.Name(), role: role, temper: Temper.Values[rng.NextInt(Temper.Values.Length)], home: home, work: work, plaza: plaza, legs: legsOf(homePlan, home, work, plaza), indoors: (homePlan is { } t67_ ? t67_.House : default(FolkHouse)) is not null, team: team, level: level, shift: (rng.NextDouble() - 0.5) * 0.8, tint: culture.Cloth[rng.NextInt(culture.Cloth.Length)], quest: _quest(rng, pid, role, culture, continentId, center), folk: folkOf()));
        }
        if (town || metro)
        {
            // El sereno: de noche da vueltas a la plaza (§14.4).
            double ringR = plazaR + 0.9 * k;
            float[] loop = new float[13L * 3L];
            for (long j = 0; j <= 12; j++)
            {
                double a = ((double)j / 12) * System.Math.PI * 2L;
                double u = System.Math.Cos(a) * ringR;
                double v = System.Math.Sin(a) * ringR;
                loop[j * 3] = (float)(u);
                loop[j * 3 + 1] = (float)(v);
                loop[j * 3 + 2] = (float)(h(u, v));
            }
            var work = Vector3.Create((double)loop[0], (double)loop[1], (double)loop[2]);
            Building homeB = houses.IsEmpty ? (Building)(null) : (Building)(((Building)(object)houses.Last));
            FolkPlan homePlan = (homeB is null) ? (FolkPlan)(null) : (FolkPlan)(planOf[homeB]);
            Vector3 home = (homeB is null) ? freeSpot(2L * k, 4L * k) : ((homePlan is { } t68_ ? t68_.House : default(FolkHouse)) is not null) ? homePlan.VillagePoint(homePlan.House.Stand) : door(homeB);
            var plaza = freeSpot(plazaR + 0.3 * k, plazaR + 1.4 * k);
            people.Add(new Villager(id: $"aldea:{id}:sereno", name: names.Name(), role: VillagerRole.Neighbor, temper: Temper.Values[rng.NextInt(Temper.Values.Length)], home: home, work: work, plaza: plaza, legs: legsOf(homePlan, home, work, plaza), indoors: (homePlan is { } t69_ ? t69_.House : default(FolkHouse)) is not null, team: _team(rng, 1L, level), level: level, shift: 0.0, tint: culture.Trim, night: true, patrol: loop));
        }
        return new Village(id: id, name: name ?? names.Name(@long: rng.NextBool()), kind: kind, culture: cid, continentId: continentId, x: center.X, y: center.Y, z: center.Z, ground: Ground(center), radius: reach, buildings: buildings, people: people, level: level, folk: folk, scale: k, streets: streets, streetWidth: streetW, plans: D.Build(new DartList<FolkPlan>(), l70_ =>
        {
            foreach (var it71_ in buildings.Indexed)
            {
                long i = it71_.Item1;
                var b = it71_.Item2;
                if (planOf[b] is var s72_ && s72_ is { } t73_ && t73_ is var p)
                {
                    l70_.Add(p.Of(i));
                }
            }
            l70_.AddAll(extras);
        })) { StreetGround = streetGround, PlazaGround = plazaGround };
    }

    /// <summary>Pone al maestro en la aldea [v] (en su casa grande, o en la plaza).</summary>
    public Villager _addMaster(Village v, long slot, string element, long level, long hall)
    {
        var rng = new DartRandom(Seed * 409 + slot * 31 + v.Id);
        var culture = Culture.Of(v.Culture);
        var names = new NameGen(culture, Seed * 53 + slot);
        Building b = (hall >= 0) ? (Building)(v.Buildings[hall]) : (Building)(null);
        var (e1, e2) = VillageLib.TangentBasis(v.Direction);
        double h(double u, double w)
        {
            var d = (v.Direction + (((e1 * u) + (e2 * w)) / Radius));
            d.Normalize();
            return Ground(d);
        }
        Vector3 at = (b is null) ? Vector3.Create(1.2 * VillageScale.K, 0.0, h(1.2 * VillageScale.K, 0.0)) : ((System.Func<Vector3>)(() =>
        {
            double off = (b.Depth / 2L) + 0.25 * VillageScale.K;
            double u = b.U + System.Math.Cos(b.Yaw) * off;
            double w = b.V + System.Math.Sin(b.Yaw) * off;
            return Vector3.Create(u, w, h(u, w));
        }))();
        float[] still = DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { at.X, at.Y, at.Z, at.X, at.Y, at.Z }));
        var m = new Villager(id: $"aldea:{v.Id}:maestro", name: names.Name(@long: true), role: VillagerRole.Master, temper: Temper.Values[rng.NextInt(Temper.Values.Length)], home: at, work: at, plaza: at, legs: DartList<float[]>.Of(new float[][] { still, still, still }), team: _team(rng, 3L, level, element: element), level: level, shift: 0.0, tint: culture.Cloth[1], element: element);
        v.People.Add(m);
        return m;
    }

    /// <summary>Un entrenador solo, en una pista o arena (§4).</summary>
    public Village _camp(long id, Vector3 d, Village home, long level)
    {
        var rng = new DartRandom(Seed * 2741 + id);
        var culture = Culture.Of(home.Culture);
        double g = Ground(d);
        var at = Vector3.Create(0.0, 0.0, g);
        float[] still = DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { 0.0, 0.0, g, 0.0, 0.0, g }));
        var names = new NameGen(culture, Seed * 89 + id);
        return new Village(id: id, name: home.Name, kind: VillageKind.Camp, culture: home.Culture, continentId: home.ContinentId, x: d.X, y: d.Y, z: d.Z, ground: g, radius: 1.0, buildings: new DartList<Building>(), people: DartList<Villager>.Of(new Villager[]
        {
            new Villager(id: $"campo:{id}", name: names.Name(), role: VillagerRole.Trainer, temper: Temper.Values[rng.NextInt(Temper.Values.Length)], home: at, work: at, plaza: at, legs: DartList<float[]>.Of(new float[][] { still, still, still }), team: _team(rng, 2L, level), level: level, shift: 0.0, tint: culture.Cloth[rng.NextInt(culture.Cloth.Length)]),
        }), level: level);
    }

    public QuestDef _quest(DartRandom rng, string pid, VillagerRole role, Culture culture, long continentId, Vector3 center)
    {
        if ((role != VillagerRole.Neighbor) && (role != VillagerRole.Sage))
        {
            return null;
        }
        if (rng.NextDouble() > 0.6)
        {
            return null;
        }
        (string, long, string, long) reward = culture.Trades[rng.NextInt(culture.Trades.Length)];
        string hint = (rng.NextDouble() < 0.35) ? (string)(_nestHint(center)) : (string)(null);
        if (rng.NextBool())
        {
            return new QuestDef(id: $"encargo:{pid}", item: _bring[rng.NextInt(_bring.Length)], count: 3 + rng.NextInt(6L), rewardItem: reward.Item3, rewardCount: 1 + rng.NextInt(3L), hint: hint);
        }
        var s = _implemented[rng.NextInt(_implemented.Length)];
        bool byFamily = rng.NextBool();
        return new QuestDef(id: $"encargo:{pid}", species: byFamily ? (long?)(null) : (long?)(s.Number), family: byFamily ? (string)(s.Family.EnumName) : (string)(null), rewardItem: reward.Item3, rewardCount: 2 + rng.NextInt(3L), hint: hint);
    }

    /// <summary>«Dicen que hay un nido a unas 1800 u al noreste».</summary>
    public string _nestHint(Vector3 center)
    {
        Site best = default;
        double bd = DartDouble.Infinity;
        foreach (var s in Atlas.SitesNear(center, 6000.0, kinds: DartSet<SiteKind>.Of(new SiteKind[] { SiteKind.Nest })))
        {
            double d = Atlas.Distance(center, s.Direction);
            if (d < bd)
            {
                bd = d;
                best = s;
            }
        }
        if (best is null)
        {
            return null;
        }
        return ($"Dicen que hay un nido a unas {D.Round((bd / 100L)) * 100} u " + $"{Compass(center, best.Direction)}.");
    }

    /// <summary>
    /// Rumbo de [from] a [to] en palabras («al noreste»). El norte es el
    /// polo +Y.
    /// </summary>
    public static string Compass(Vector3 from, Vector3 to)
    {
        var up = from.Normalized();
        var north = Vector3.Create(0.0, 1.0, 0.0) - (up * up.Y);
        if (north.Length2 < 1e-8)
        {
            north = Vector3.Create(0.0, 0.0, 1.0) - (up * up.Z);
        }
        north.Normalize();
        var east = north.Cross(up);
        east.Normalize();
        var d = to - from;
        double ang = System.Math.Atan2(d.Dot(east), d.Dot(north));
        var names = DartList<string>.Unmodifiable(new string[]
        {
            "al norte",
            "al noreste",
            "al este",
            "al sureste",
            "al sur",
            "al suroeste",
            "al oeste",
            "al noroeste",
        });
        long k = D.Mod(((D.Mod(D.Round((ang / (System.Math.PI / 4L))), 8)) + 8), 8);
        return names[k];
    }
}
