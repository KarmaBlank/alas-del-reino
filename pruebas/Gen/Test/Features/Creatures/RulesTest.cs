// Traducido de test/features/creatures/rules_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class RulesTestLib2
{

    public static void MainOf()
    {
        Comprobar.Group("Genoma (§2)", () =>
        {
            Comprobar.Test("misma semilla, mismo individuo", () =>
            {
                var s = CreatureFamilyLib.SpeciesByNumber(15L);
                var a = CreatureGenome.Create(s, 42L);
                var b = CreatureGenome.Create(s, 42L);
                Comprobar.Expect(a.Size, b.Size);
                Comprobar.Expect(a.HueShift, b.HueShift);
                Comprobar.Expect(a.StatPotentials, b.StatPotentials);
            });
            Comprobar.Test("1000 individuos dentro de sus rangos; la rara sale ~1/256", () =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s2) => s2.Implemented))
                {
                    long rare = 0;
                    for (long seed = 0; seed < 1000; seed++)
                    {
                        var g = CreatureGenome.Create(s, seed);
                        Comprobar.Expect(g.Size, Comprobar.InInclusiveRange(s.MinSize, s.MaxSize));
                        Comprobar.Expect(g.LengthScale, Comprobar.InInclusiveRange(0.92, 1.08));
                        Comprobar.Expect(System.Math.Abs(g.HueShift), Comprobar.LessThanOrEqualTo(0.03));
                        if (g.Rare)
                        {
                            rare++;
                        }
                        if (s.Rideable)
                        {
                            Comprobar.Expect(g.StatPotentials, Comprobar.HasLength(4L));
                            Comprobar.Expect(g.StatPotentials.Every((long v) => v >= 1 && v <= 5), Comprobar.IsTrue);
                        }
                    }
                    Comprobar.Expect(rare, Comprobar.InInclusiveRange(0L, 12L));
                }
            });
            Comprobar.Test("el Códice va del #001 al #143, con números únicos", () =>
            {
                var nums = CreatureFamilyLib.CodexSpecies.Map((SpeciesDef s) => s.Number).ToList();
                Comprobar.Expect(nums.ToSet().Length, nums.Length);
                Comprobar.Expect(nums.ToSet(), D.Build(new DartSet<long>(), l1_ =>
                {
                    for (long n = 1; n <= 143; n++)
                    {
                        l1_.Add(n);
                    }
                }));
                // Fase 10 (§16.4): todas hechas salvo las aves #005–#011.
                Comprobar.Expect(CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => !s.Implemented).Map((SpeciesDef s) => s.Number), DartList<long>.Of(new long[] { 5L, 6L, 7L, 8L, 9L, 10L, 11L }));
            });
        });
        Comprobar.Group("Confianza (§6.1)", () =>
        {
            Comprobar.Test("acercarse agachado suma +2/s; de espaldas no", () =>
            {
                var s = new TrustState();
                TrustRules.Tick(s, Temperament.Territorial, new TrustContext(distance: 5.0, crouched: true), 1.0);
                Comprobar.Expect(s.Value, Comprobar.CloseTo(2L, 1e-9));
                TrustRules.Tick(s, Temperament.Territorial, new TrustContext(distance: 5.0, crouched: true, behind: true), 1.0);
                Comprobar.Expect(s.Value, Comprobar.CloseTo(2L, 1e-9));
            });
            Comprobar.Test("la tímida huye y pierde 15 si corres cerca", () =>
            {
                var s = new TrustState(value: 40.0);
                var r = TrustRules.Tick(s, Temperament.Shy, new TrustContext(distance: 6.0, abrupt: true), 0.1);
                Comprobar.Expect(r, TrustReaction.Flee);
                Comprobar.Expect(s.Value, 25L);
            });
            Comprobar.Test("la favorita suma 20 (un corazón) una vez cada 10 s", () =>
            {
                var s = new TrustState();
                Comprobar.Expect(TrustRules.Feed(s, Food.Honey, Food.Honey), 20L);
                Comprobar.Expect(TrustRules.Feed(s, Food.Honey, Food.Honey), 0L);
                TrustRules.Tick(s, Temperament.Curious, new TrustContext(distance: 50.0), 10.0);
                Comprobar.Expect(TrustRules.Feed(s, Food.Berries, Food.Honey), 5L);
            });
            Comprobar.Test("la calma tras pelear multiplica ×4", () =>
            {
                var s = new TrustState();
                TrustRules.Tick(s, Temperament.Territorial, new TrustContext(distance: 5.0, crouched: true, calmWindow: true), 1.0);
                Comprobar.Expect(s.Value, Comprobar.CloseTo(8L, 1e-9));
            });
            Comprobar.Test("al alejarse se enfría el corazón a medias, no los llenos (§17.1)", () =>
            {
                var s = new TrustState(value: 35.0);
                TrustRules.Feed(s, Food.Fish, Food.Fish);
                Comprobar.Expect(s.Value, 55L);
                Comprobar.Expect(s.Memory, 20L);
                TrustRules.Tick(s, Temperament.Curious, new TrustContext(distance: 99.0), 1000.0);
                Comprobar.Expect(s.Value, 40L);
                var j = TrustState.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(s.ToJson())))).Cast<string, object>());
                Comprobar.Expect(j.Memory, 20L);
            });
        });
        Comprobar.Group("Códice (§8)", () =>
        {
            Comprobar.Test("vista → conocida → vinculada, nunca baja, con hitos", () =>
            {
                var c = new Codex();
                Comprobar.Expect(c.MarkSeen(13L), Comprobar.IsTrue);
                Comprobar.Expect(c.MarkSeen(13L), Comprobar.IsFalse);
                c.MarkKnown(13L, sawEating: true);
                Comprobar.Expect(c.Entry(13L).FavoriteKnown, Comprobar.IsTrue);
                c.MarkSeen(13L);
                Comprobar.Expect(c.LevelOf(13L), CodexLevel.Known);
                long? milestone = default;
                for (long n = 12; n < 22; n++)
                {
                    milestone = c.MarkBonded(n) ?? milestone;
                }
                Comprobar.Expect(milestone, 10L);
                var back = Codex.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(c.ToJson())))).Cast<string, object>());
                Comprobar.Expect(back.LevelOf(13L), CodexLevel.Bonded);
                Comprobar.Expect(back.BondedSpecies, 10L);
            });
            Comprobar.Test("las reservadas se ven como ???", () =>
            {
                Comprobar.Expect(Codex.DisplayName(CreatureFamilyLib.SpeciesByNumber(7L), CodexLevel.Bonded), "???");
                Comprobar.Expect(Codex.DisplayName(CreatureFamilyLib.SpeciesByNumber(15L), CodexLevel.Seen), "Nuevefaroles");
            });
        });
        Comprobar.Group("Aparición (§5.1)", () =>
        {
            Habitat forest(Vector3 p)
            {
                return Habitat.Forest;
            }
            Comprobar.Test("misma semilla y celda, mismas criaturas en dos máquinas", () =>
            {
                var a = new SpawnTable(1234L);
                var b = new SpawnTable(1234L);
                for (long s = 0; s < SpawnTable.SlotsPerCell; s++)
                {
                    var pa = a.Slot(3L, 0L, -2L, s, 0L, DayPhase.Night, forest);
                    var pb = b.Slot(3L, 0L, -2L, s, 0L, DayPhase.Night, forest);
                    Comprobar.Expect((pa is { } t2_ ? ((long?)t2_.Id) : default(long?)), (pb is { } t3_ ? ((long?)t3_.Id) : default(long?)));
                    Comprobar.Expect((pa is { } t4_ ? ((long?)t4_.Species.Number) : default(long?)), (pb is { } t5_ ? ((long?)t5_.Species.Number) : default(long?)));
                    Comprobar.Expect((pa is { } t6_ ? ((long?)t6_.Seed) : default(long?)), (pb is { } t7_ ? ((long?)t7_.Seed) : default(long?)));
                }
            });
            Comprobar.Test(("en un bosque de tierra japonesa salen sobre todo zorros; " + "nunca más de 48 activas"), () =>
            {
                var pop = new WildPopulation(new SpawnTable(7L));
                var (added, _) = pop.Update(DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(900.0, 0.0, 0.0) }), 0.0, DayPhase.Night, forest, cultureAt: (Vector3 _1) => CultureId.Japan);
                Comprobar.Expect(pop.Active.Length, Comprobar.LessThanOrEqualTo(48L));
                Comprobar.Expect(added, Comprobar.IsNotEmpty);
                long foxes = added.Where((SpawnPlan p) => p.Species.Family == CreatureFamilyId.FoxSpirits).Length;
                Comprobar.Expect((double)foxes / added.Length, Comprobar.GreaterThan(0.5));
                // Y las de otras tierras también salen, raras.
                Comprobar.Expect(added.Every((SpawnPlan p) => p.Species.Habitats.Contains(Habitat.Forest)), Comprobar.IsTrue);
            });
            Comprobar.Test(("el repoblado no mira el hábitat de lo lejano y da lo mismo " + "que contar todas las ranuras"), () =>
            {
                long looked = 0;
                Habitat counted(Vector3 p)
                {
                    looked++;
                    return Habitat.Forest;
                }
                var player = Vector3.Create(300.0, -200.0, 100.0);
                var pop = new WildPopulation(new SpawnTable(11L));
                var (added, _) = pop.Update(DartList<Vector3>.Of(new Vector3[] { player }), 0.0, DayPhase.Day, counted);
                // Las 875 ranuras del cubo de celdas, sin filtro.
                var table = new SpawnTable(11L);
                var (cx, cy, cz) = SpawnTable.CellOf(player);
                var all = new DartMap<long, (SpawnPlan, double)>();
                for (long dx = -2; dx <= 2; dx++)
                {
                    for (long dy = -2; dy <= 2; dy++)
                    {
                        for (long dz = -2; dz <= 2; dz++)
                        {
                            for (long s = 0; s < SpawnTable.SlotsPerCell; s++)
                            {
                                var plan = table.Slot(cx + dx, cy + dy, cz + dz, s, 0L, DayPhase.Day, (Vector3 _1) => Habitat.Forest);
                                if (plan is null)
                                {
                                    continue;
                                }
                                double d = plan.Position.DistanceTo(player);
                                if (d < WildPopulation.ActivateRadius)
                                {
                                    all[plan.Id] = (plan, d);
                                }
                            }
                        }
                    }
                }
                var want = (D.Also(all.Values.ToList(), o8_ =>
                {
                    o8_.Sort(((SpawnPlan, double) a, (SpawnPlan, double) b) => D.Compare(a.Item2, b.Item2));
                })).Take(WildPopulation.MaxActive).Map(((SpawnPlan, double) w) => w.Item1.Id).ToSet();
                Comprobar.Expect(added.Map((SpawnPlan p) => p.Id).ToSet(), want);
                Comprobar.Expect(looked, Comprobar.LessThan(875L * 0.4));
            });
            Comprobar.Test("una domada no vuelve a salir", () =>
            {
                var pop = new WildPopulation(new SpawnTable(7L));
                pop.Update(DartList<Vector3>.Of(new Vector3[] { new Vector3(default(Vector3.CtorZero)) }), 0.0, DayPhase.Night, forest);
                long id = D.L(pop.Active.Keys.First);
                pop.Spent.Add(id);
                var (_, leaving) = pop.Update(DartList<Vector3>.Of(new Vector3[] { new Vector3(default(Vector3.CtorZero)) }), 0.0, DayPhase.Night, forest);
                Comprobar.Expect(leaving, Comprobar.Contains(id));
                Comprobar.Expect(pop.Active.ContainsKey(id), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Cerebro (§5.2)", () =>
        {
            CreatureBrain brain(Temperament t)
            {
                return new CreatureBrain(temperament: t, active: ActiveTime.Always, home: new Vector3(default(Vector3.CtorZero)), size: 0.5, seed: 1L);
            }
            Comprobar.Test("la tímida huye del jugador que corre", () =>
            {
                var b = brain(Temperament.Shy);
                b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), DartList<PlayerSighting>.Of(new PlayerSighting[]
                {
                    new PlayerSighting(position: Vector3.Create(0.0, 0.0, 5.0), motion: PlayerMotion.Running),
                }));
                Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Flee);
                Comprobar.Expect(b.DesiredVelocity.Z, Comprobar.LessThan(0L));
            });
            Comprobar.Test("la dormilona no se despierta con el jugador agachado", () =>
            {
                var b = new CreatureBrain(temperament: Temperament.Sleepy, active: ActiveTime.Day, home: new Vector3(default(Vector3.CtorZero)), size: 0.5, seed: 1L);
                b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), new DartList<PlayerSighting>(), nightness: 1.0);
                Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Sleep);
                b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), DartList<PlayerSighting>.Of(new PlayerSighting[]
                {
                    new PlayerSighting(position: Vector3.Create(0.0, 0.0, 2.0), motion: PlayerMotion.Crouched),
                }), nightness: 1.0);
                Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Sleep);
            });
            Comprobar.Test("la territorial amaga y a los 3 s se aparta", () =>
            {
                var b = brain(Temperament.Territorial);
                var p = DartList<PlayerSighting>.Of(new PlayerSighting[]
                {
                    new PlayerSighting(position: Vector3.Create(0.0, 0.0, 4.0), motion: PlayerMotion.Running),
                });
                b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), p);
                Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Warn);
                var walking = DartList<PlayerSighting>.Of(new PlayerSighting[]
                {
                    new PlayerSighting(position: Vector3.Create(0.0, 0.0, 4.0), motion: PlayerMotion.Walking),
                });
                for (long i = 0; i < 31; i++)
                {
                    b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), walking);
                }
                Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Flee);
            });
        });
        Comprobar.Group("Compañeras (§7)", () =>
        {
            Comprobar.Test("grupo de 4 y el resto al establo; ida y vuelta", () =>
            {
                var party = new CompanionParty();
                for (long i = 0; i < 6; i++)
                {
                    party.Add(new Companion(genome: CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(13L), i), name: $"Zorro {i}"));
                }
                Comprobar.Expect(party.Party, Comprobar.HasLength(4L));
                Comprobar.Expect(party.Stable, Comprobar.HasLength(2L));
                Comprobar.Expect((party.Toggle() is { } t9_ ? t9_.Name : default(string)), "Zorro 0");
                Comprobar.Expect(party.Toggle(), Comprobar.IsNull);
                var back = CompanionParty.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(party.ToJson())))).Cast<string, object>());
                Comprobar.Expect(back.Party[3].Genome.Seed, 3L);
                Comprobar.Expect(back.Stable[1].Name, "Zorro 5");
            });
            Comprobar.Test("equipar: del grupo, del establo y el ave (§7.4)", () =>
            {
                var party = new CompanionParty();
                for (long i = 0; i < 20; i++)
                {
                    party.Add(new Companion(genome: CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(13L), i), name: $"Zorro {i}"));
                }
                party.Equip(party.Party[2]);
                Comprobar.Expect(party.Equipped.Name, "Zorro 2");
                Comprobar.Expect(party.Toggle().Name, "Zorro 2");
                party.Equip(null);
                party.OutIndex = null;
                Comprobar.Expect(party.Equipped, Comprobar.IsNull);
                // Lleno: la del establo cambia lugar con la equipada.
                party.Equip(party.Party[2]);
                party.Equip(party.Stable[15]);
                Comprobar.Expect(party.Equipped.Name, "Zorro 19");
                Comprobar.Expect(party.Party, Comprobar.HasLength(4L));
                Comprobar.Expect(party.Stable, Comprobar.HasLength(16L));
                Comprobar.Expect(party.Stable[15].Name, "Zorro 2");
                var back = CompanionParty.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(party.ToJson())))).Cast<string, object>());
                Comprobar.Expect(back.Equipped.Name, "Zorro 19");
            });
            Comprobar.Test("una acuática no sale en tierra seca", () =>
            {
                Comprobar.Expect(CompanionParty.CanBeAt(CreatureFamilyLib.SpeciesByNumber(25L), Terrain.Dry), Comprobar.IsFalse);
                Comprobar.Expect(CompanionParty.CanBeAt(CreatureFamilyLib.SpeciesByNumber(25L), Terrain.DeepWater), Comprobar.IsTrue);
                Comprobar.Expect(CompanionParty.CanBeAt(CreatureFamilyLib.SpeciesByNumber(17L), Terrain.DeepWater), Comprobar.IsFalse);
            });
            Comprobar.Test("la terrestre en el agua: 70 %, 35 %, 10 %", () =>
            {
                Comprobar.Expect(MountWater.LandMountInWater(0.35), Comprobar.CloseTo(0.7, 1e-9));
                Comprobar.Expect(MountWater.LandMountInWater(0.7), Comprobar.CloseTo(0.35, 1e-9));
                Comprobar.Expect(MountWater.LandMountInWater(1.5), Comprobar.CloseTo(0.1, 1e-9));
                Comprobar.Expect(MountWater.Factor(CreatureFamilyLib.SpeciesByNumber(25L), Terrain.Dry, 0.0), MountWater.WaterMountOnLand);
            });
        });
        Comprobar.Group("Coop (§9)", () =>
        {
            Comprobar.Test("salvaje: 16 bytes de ida y vuelta", () =>
            {
                var s = new WildCreatureState(id: 0xdeadbeefL, x: 12.5, y: -3.25, z: 100.0, heading: 1.0, speed: 4.0, brainState: BrainStateOfCreatureBrain.Flee.Index, lookTarget: 77L, topTrust: 64L, flags: WildFlags.Rare | WildFlags.Asleep);
                byte[] bytes = s.Encode();
                Comprobar.Expect(bytes, Comprobar.HasLength(16L));
                var d = WildCreatureState.Decode(bytes);
                Comprobar.Expect(d.Id, 0xdeadbeefL);
                Comprobar.Expect(d.X, Comprobar.CloseTo(12.5, (double)1L / 64L));
                Comprobar.Expect(d.Y, Comprobar.CloseTo(-3.25, (double)1L / 64L));
                Comprobar.Expect(d.Z, Comprobar.CloseTo(100L, (double)1L / 64L));
                Comprobar.Expect(d.Heading, Comprobar.CloseTo(1.0, 0.03));
                Comprobar.Expect(d.Speed, Comprobar.CloseTo(4L, 0.2));
                Comprobar.Expect(d.BrainState, BrainStateOfCreatureBrain.Flee.Index);
                Comprobar.Expect(d.LookTarget, 77L);
                Comprobar.Expect(d.TopTrust, 64L);
                Comprobar.Expect(d.Flags, WildFlags.Rare | WildFlags.Asleep);
            });
            Comprobar.Test("compañera: 12 bytes de ida y vuelta", () =>
            {
                var c = new CompanionSnapshot(species: 25L, seed: 123456789L, mode: 2L, dx: -1.5, dy: 0.25, dz: 3.0, heading: -2.0);
                byte[] bytes = c.Encode();
                Comprobar.Expect(bytes, Comprobar.HasLength(12L));
                var d = CompanionSnapshot.Decode(bytes);
                Comprobar.Expect(d.Species, 25L);
                Comprobar.Expect(d.Seed, 123456789L);
                Comprobar.Expect(d.Mode, 2L);
                Comprobar.Expect(d.Dx, Comprobar.CloseTo(-1.5, (double)1L / 16L));
                Comprobar.Expect(d.Dz, Comprobar.CloseTo(3L, (double)1L / 16L));
                Comprobar.Expect(d.Heading, Comprobar.CloseTo(-2L, 0.03));
            });
        });
    }
}
