// Traducido de test/features/stations/puestos_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Stations;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


public partial class Post
{
    public readonly BuildState Build;
    public readonly StationState State = new StationState();
    private StationAuthority HostLate;
    private bool HostLateSet;
    public StationAuthority Host
    {
        get
        {
            if (!HostLateSet) { HostLate = new StationAuthority(State, Build, host: "0"); HostLateSet = true; }
            return HostLate;
        }
        set { HostLate = value; HostLateSet = true; }
    }

    public Post(bool tools = false)
    {
        this.Build = PuestosTestLib._base(tools: tools);
    }

    public void Ask(DartMap<string, object> r)
    {
        foreach (var c in Host.Handle(r))
        {
            State.Apply(c, Build, me: "0");
        }
    }

    public void Run(double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += 0.1)
        {
            foreach (var c in Host.Tick(0.1))
            {
                State.Apply(c, Build, me: "0");
            }
        }
    }

    public void Order(long station, string recipe, long n = 1, long? keep = default)
    {
        Ask(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["k"] = "est_pedir";
            l1_["i"] = station;
            l1_["r"] = recipe;
            l1_["n"] = n;
            if (keep is { } t2_) l1_["m"] = t2_;
            l1_["j"] = "0";
        }));
    }

    public void Attend(long station, string who, bool fire = false)
    {
        Ask(D.Also(CraftTrips.Attend(station, who, true, fire: fire), o3_ => { o3_["j"] = "0"; }));
    }

    public long Count(long chest, string id)
    {
        return Build.Chests[chest].Count(id);
    }
}
public static partial class PuestosTestLib
{
    // Fase B de `progresion_y_automatizacion.md` (§4): puestos, leñera y
    // logística agnóstica.
    public const long _lenera = 20;
    // Fase B de `progresion_y_automatizacion.md` (§4): puestos, leñera y
    // logística agnóstica.
    public const long _hornoA = 21;
    // Fase B de `progresion_y_automatizacion.md` (§4): puestos, leñera y
    // logística agnóstica.
    public const long _hornoB = 22;
    public const long _cofre = 30;
    public const long _cofreLejos = 31;
    public const long _cofreHerr = 32;

    /// <summary>
    /// Una base con leñera, dos hornos y tres cofres: uno al lado de todo,
    /// uno lejos (a 20 u) y otro de tipo Herramientas junto a la leñera.
    /// </summary>
    public static BuildState _base(bool tools = false)
    {
        var b = new BuildState();
        b.Apply(new DartMap<string, object>
        {
            { "k", "fundada" },
            { "b", 1L },
            { "c", DartList<double>.Of(new double[] { 0.0, 100.0, 0.0 }) },
            { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
            { "s", 1L },
        }, me: "0");
        long s = 1;
        void put(long id, string type, double x, double z = 0.0)
        {
            b.Apply(new DartMap<string, object>
            {
                { "k", "construida" },
                { "i", id },
                { "b", 1L },
                { "o", type },
                { "x", x },
                { "z", z },
                { "h", 0.0 },
                { "g", 0.0 },
                { "l", true },
                { "s", (++s) },
            }, me: "0");
        }
        put(PuestosTestLib._lenera, "lenera", -2.0);
        put(PuestosTestLib._hornoA, "horno", 0.5);
        put(PuestosTestLib._hornoB, "horno", 2.0);
        put(PuestosTestLib._cofre, "cofre", 0.0, 1.5);
        put(PuestosTestLib._cofreLejos, "cofre", 20.0);
        if (tools)
        {
            put(PuestosTestLib._cofreHerr, "cofre", -2.5, 0.5);
            b.MetaOf(PuestosTestLib._cofreHerr).Tag = StorageCategory.Tools;
        }
        return b;
    }

    public static void MainOf()
    {
        Comprobar.Group("las estaciones que duermen (`rendimiento.md` §10.12)", () =>
        {
            Comprobar.Test("hacen lo mismo que si preguntaran en cada paso", () =>
            {
                // Dos mundos iguales con lo mismo al azar: en uno nadie duerme.
                var a = new Post(tools: true);
                var b = new Post(tools: true);
                var r = new DartRandom(11L);
                var items = DartList<string>.Unmodifiable(new string[] { "madera", "mena_hierro", "carbon", "palo", "hacha_piedra" });
                long slept = 0;
                long changes = 0;
                for (long k = 0; k < 4000; k++)
                {
                    long roll = r.NextInt(100L);
                    long station = 20 + r.NextInt(3L);
                    long chest = 30 + r.NextInt(3L);
                    long n = 1 + r.NextInt(4L);
                    var item = items[r.NextInt(items.Length)];
                    var who = DartList<string>.Of(new string[] { "h:1", "c:7", "h:2" })[r.NextInt(3L)];
                    bool on = r.NextBool();
                    foreach (var p in DartList<Post>.Of(new Post[] { a, b }))
                    {
                        if (roll < 6)
                        {
                            p.Order(station, (station == PuestosTestLib._lenera) ? "lena" : "lingote_hierro", n: n, keep: on ? (long?)(n) : (long?)(null));
                        }
                        else if (roll < 12)
                        {
                            p.Ask(D.Also(CraftTrips.Attend(station, who, on, fire: who == "c:7"), o4_ => { o4_["j"] = "0"; }));
                        }
                        else if (roll < 18)
                        {
                            if (on)
                            {
                                if (p.Build.Chests[chest] is { } t5_) t5_.Add(item, n);
                            }
                            else
                            {
                                if (p.Build.Chests[chest] is { } t6_) t6_.Remove(item, n);
                            }
                        }
                        else if (roll == 18)
                        {
                            var c = p.Build.Chests[chest];
                            if (c is not null)
                            {
                                p.Build.Chests[chest] = ChestRules.Resize(c, c.Size + 1);
                            }
                        }
                        else if ((roll == 19) && k > 3000)
                        {
                            p.Build.Pieces.Remove(PuestosTestLib._cofreHerr);
                            p.Build.Chests.Remove(PuestosTestLib._cofreHerr);
                        }
                    }
                    foreach (var q in b.State.Queues.Values)
                    {
                        q.Revision++;
                    }
                    slept += a.State.Queues.Values.Where((StationQueue q) => q.Asleep(a.Build)).Length;
                    var ca = a.Host.Tick(0.5);
                    var cb = b.Host.Tick(0.5);
                    Comprobar.Expect($"{D.S(ca)}", $"{D.S(cb)}", reason: $"paso {k}");
                    changes += ca.Length;
                    foreach (var c in ca)
                    {
                        a.State.Apply(c, a.Build, me: "0");
                    }
                    foreach (var c in cb)
                    {
                        b.State.Apply(c, b.Build, me: "0");
                    }
                }
                Comprobar.Expect(changes, Comprobar.GreaterThan(50L));
                Comprobar.Expect(slept, Comprobar.GreaterThan(500L));
                Comprobar.Expect($"{D.S(a.State.ToJson())}", $"{D.S(b.State.ToJson())}");
            });
        });
        Comprobar.Group("logística agnóstica (§4.2)", () =>
        {
            Comprobar.Test("la estación solo conoce los cofres a ≤ 8 u, del más cercano", () =>
            {
                var p = new Post();
                var near = PostRules.ChestsFor(p.Build, PuestosTestLib._hornoA);
                Comprobar.Expect(D.Build(new DartList<long>(), l7_ =>
                {
                    foreach (var it8_ in near)
                    {
                        long id = it8_.Item1;
                        l7_.Add(id);
                    }
                }), DartList<long>.Of(new long[] { PuestosTestLib._cofre }));
            });
            Comprobar.Test("sin cofres al lado, usa los de la base (como antes)", () =>
            {
                var p = new Post();
                // La leñera mueve: el cofre de al lado se desarma.
                p.Build.Chests.Remove(PuestosTestLib._cofre);
                p.Build.Pieces.Remove(PuestosTestLib._cofre);
                var all = PostRules.ChestsFor(p.Build, PuestosTestLib._hornoA);
                Comprobar.Expect(D.Build(new DartList<long>(), l9_ =>
                {
                    foreach (var it10_ in all)
                    {
                        long id = it10_.Item1;
                        l9_.Add(id);
                    }
                }), DartList<long>.Of(new long[] { PuestosTestLib._cofreLejos }));
            });
            Comprobar.Test("los materiales del cofre lejano no llegan al horno", () =>
            {
                var p = new Post();
                var o11_ = p.Build.Chests[PuestosTestLib._cofreLejos];
                o11_.Add("mena_hierro", 4L);
                o11_.Add("carbon", 4L);
                p.Order(PuestosTestLib._hornoB, "lingote_hierro");
                p.Attend(PuestosTestLib._hornoB, "h:1");
                p.Run(30.0);
                Comprobar.Expect(p.Count(PuestosTestLib._cofreLejos, "mena_hierro"), 4L);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "lingote_hierro"), 0L);
            });
            Comprobar.Test("el producto va al cofre de al lado que lo acepta (su tipo)", () =>
            {
                var p = new Post(tools: true);
                p.Order(PuestosTestLib._lenera, "lena");
                p.Attend(PuestosTestLib._lenera, "c:7");
                p.Run(25.0);
                // El de herramientas está más cerca, pero la madera no es de ahí.
                Comprobar.Expect(p.Count(PuestosTestLib._cofreHerr, "madera"), 0L);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "madera"), 1L);
            });
        });
        Comprobar.Group("la leñera (§4.1)", () =>
        {
            Comprobar.Test("una criatura leña sin herramienta", () =>
            {
                var p = new Post();
                p.Order(PuestosTestLib._lenera, "lena", n: 3L);
                p.Attend(PuestosTestLib._lenera, "c:7");
                // 15 s por unidad a ×0,75: 20 s cada una.
                p.Run(61.0);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "madera"), 3L);
            });
            Comprobar.Test("la gente sin hacha no leña", () =>
            {
                var p = new Post();
                p.Order(PuestosTestLib._lenera, "lena", n: 3L);
                p.Attend(PuestosTestLib._lenera, "h:1");
                p.Run(60.0);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "madera"), 0L);
                Comprobar.Expect(p.State.Queues[PuestosTestLib._lenera].Speed, 0L);
            });
            Comprobar.Test("la gente toma el mejor hacha del cofre de al lado", () =>
            {
                var p = new Post();
                var o12_ = p.Build.Chests[PuestosTestLib._cofre];
                o12_.Add(ToolTiers.HachaRoca, 1L);
                o12_.Add(ToolTiers.HachaHierro, 1L);
                p.Order(PuestosTestLib._lenera, "lena", keep: 50L);
                p.Attend(PuestosTestLib._lenera, "h:1");
                p.Run(1.0);
                var q = p.State.Queues[PuestosTestLib._lenera];
                Comprobar.Expect(q.Axe, ToolTiers.HachaHierro);
                Comprobar.Expect(q.AxeLeft, PostRules.AxeUses);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, ToolTiers.HachaHierro), 0L);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, ToolTiers.HachaRoca), 1L);
                // Hierro ×2: 0,75 · 2 = 1,5.
                Comprobar.Expect(q.Speed, Comprobar.CloseTo(1.5, 1e-9));
            });
            Comprobar.Test("el tier del hacha manda: hierro rinde más que piedra", () =>
            {
                long woodWith(string axe)
                {
                    var p = new Post();
                    p.Build.Chests[PuestosTestLib._cofre].Add(axe, 1L);
                    p.Order(PuestosTestLib._lenera, "lena", keep: 99L);
                    p.Attend(PuestosTestLib._lenera, "h:1");
                    p.Run(120.0);
                    return p.Count(PuestosTestLib._cofre, "madera");
                }
                Comprobar.Expect(woodWith(ToolTiers.HachaHierro), Comprobar.GreaterThan(woodWith(ToolTiers.HachaRoca)));
            });
            Comprobar.Test("el hacha se gasta con las unidades y se acaba", () =>
            {
                var p = new Post();
                p.Build.Chests[PuestosTestLib._cofre].Add(ToolTiers.HachaHierro, 1L);
                p.Order(PuestosTestLib._lenera, "lena", keep: 99L);
                p.Attend(PuestosTestLib._lenera, "h:1");
                p.Run(10.5 * 10L);
                var q = p.State.Queues[PuestosTestLib._lenera];
                long made = p.Count(PuestosTestLib._cofre, "madera");
                Comprobar.Expect(made, Comprobar.GreaterThanOrEqualTo(9L));
                Comprobar.Expect(q.AxeLeft, PostRules.AxeUses - made);
                // Hasta gastarla del todo: sin hacha y sin otra, para.
                p.Run(10.0 * (PostRules.AxeUses - made) + 12L);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "madera"), PostRules.AxeUses);
                Comprobar.Expect(q.HasAxe, Comprobar.IsFalse);
                Comprobar.Expect(q.Speed, 0L);
            });
            Comprobar.Test("el hacha se guarda con la cola y vuelve si se desarma", () =>
            {
                var p = new Post();
                p.Build.Chests[PuestosTestLib._cofre].Add(ToolTiers.HachaCobre, 1L);
                p.Order(PuestosTestLib._lenera, "lena", keep: 99L);
                p.Attend(PuestosTestLib._lenera, "h:1");
                p.Run(1.0);
                var copy = new StationState();
                copy.LoadJson(p.State.ToJson());
                Comprobar.Expect(copy.Queues[PuestosTestLib._lenera].Axe, ToolTiers.HachaCobre);
                Comprobar.Expect(copy.Queues[PuestosTestLib._lenera].AxeLeft, PostRules.AxeUses);
                // Se desarma la leñera: el hacha vuelve a un cofre.
                p.Build.Pieces.Remove(PuestosTestLib._lenera);
                p.Run(0.2);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, ToolTiers.HachaCobre), 1L);
            });
        });
        Comprobar.Group("la llama de las criaturas de fuego (§4.1)", () =>
        {
            Comprobar.Test("un lingote sin combustible en los cofres", () =>
            {
                var p = new Post();
                p.Build.Chests[PuestosTestLib._cofre].Add("mena_hierro", 2L);
                p.Order(PuestosTestLib._hornoB, "lingote_hierro");
                p.Attend(PuestosTestLib._hornoB, "c:9", fire: true);
                // Una madera de calor cada 30 s, y 12 s de unidad a ×0,75.
                p.Run(48.0);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "lingote_hierro"), 1L);
            });
            Comprobar.Test("sin llama ni combustible, el horno espera", () =>
            {
                var p = new Post();
                p.Build.Chests[PuestosTestLib._cofre].Add("mena_hierro", 2L);
                p.Order(PuestosTestLib._hornoB, "lingote_hierro");
                p.Attend(PuestosTestLib._hornoB, "c:9");
                p.Run(60.0);
                Comprobar.Expect(p.Count(PuestosTestLib._cofre, "lingote_hierro"), 0L);
            });
            Comprobar.Test("la llama solo calienta un horno", () =>
            {
                var p = new Post();
                p.Order(PuestosTestLib._lenera, "lena");
                p.Attend(PuestosTestLib._lenera, "c:9", fire: true);
                Comprobar.Expect(p.State.Queues[PuestosTestLib._lenera].Flames, Comprobar.IsEmpty);
            });
        });
        Comprobar.Test("la cadena: leña → carbón vegetal → horno → lingote (§4)", () =>
        {
            var p = new Post();
            p.Build.Chests[PuestosTestLib._cofre].Add("mena_hierro", 6L);
            p.Order(PuestosTestLib._lenera, "lena", keep: 30L);
            p.Order(PuestosTestLib._hornoA, "carbon", keep: 4L);
            p.Order(PuestosTestLib._hornoB, "lingote_hierro", n: 3L);
            // Una criatura de tierra leña; una persona atiende cada horno.
            p.Attend(PuestosTestLib._lenera, "c:3");
            p.Attend(PuestosTestLib._hornoA, "h:1");
            p.Attend(PuestosTestLib._hornoB, "h:2");
            p.Run(400.0);
            Comprobar.Expect(p.Count(PuestosTestLib._cofre, "lingote_hierro"), 3L);
            Comprobar.Expect(p.Count(PuestosTestLib._cofre, "mena_hierro"), 0L);
            // Nadie llevó combustible: salió de la leñera.
            Comprobar.Expect(p.Count(PuestosTestLib._cofreLejos, "madera"), 0L);
        });
        Comprobar.Group("quién leña (§4.1)", () =>
        {
            Comprobar.Test("Tierra, Piedra o grande; la gente de campo y carpintería", () =>
            {
                DartSet<FarmJob> of(DartList<CreatureElement> e, double size)
                {
                    return HelperJobs.Of(elements: e, mount: MountKind.None, aquatic: false, size: size);
                }
                Comprobar.Expect(of(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Earth }), 0.3), Comprobar.Contains(FarmJob.Chop));
                Comprobar.Expect(of(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone }), 0.3), Comprobar.Contains(FarmJob.Chop));
                Comprobar.Expect(of(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), 0.3), Comprobar.IsNot(Comprobar.Contains(FarmJob.Chop)));
                Comprobar.Expect(of(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), 0.9), Comprobar.Contains(FarmJob.Chop));
                Comprobar.Expect(HelperJobs.Trade(HandTrade.Campo), Comprobar.Contains(FarmJob.Chop));
                Comprobar.Expect(HelperJobs.Trade(HandTrade.Carpinteria), Comprobar.Contains(FarmJob.Chop));
                Comprobar.Expect(HelperJobs.Trade(HandTrade.Tejido), Comprobar.IsNot(Comprobar.Contains(FarmJob.Chop)));
                Comprobar.Expect(HelperJobs.StationOf(FarmJob.Chop), CraftStation.Woodpile);
            });
            Comprobar.Test("la leñera es una estación con su receta de leña", () =>
            {
                Comprobar.Expect(StationRules.OfPiece("lenera"), StationOfRecipes.Woodpile);
                var r = Recipes.ById("lena");
                Comprobar.Expect(r.Station, StationOfRecipes.Woodpile);
                Comprobar.Expect(r.Ingredients, Comprobar.IsEmpty);
                Comprobar.Expect(r.Result, "madera");
                Comprobar.Expect(ChestRules.MaxLevel, Comprobar.GreaterThan(0L));
            });
        });
    }
}
