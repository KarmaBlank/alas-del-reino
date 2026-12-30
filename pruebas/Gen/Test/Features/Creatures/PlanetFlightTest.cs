// Traducido de test/features/creatures/planet_flight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


public static class AnonOfPlanetFlightTest
{
    extension(SpeciesDef self)
    {

        public SpeciesDef WithMount(MountKind m)
        {
            return new SpeciesDef(number: self.Number, name: self.Name, family: self.Family, plan: self.Plan, elements: self.Elements, mythIdea: self.MythIdea, minSize: self.MinSize, maxSize: self.MaxSize, spineCount: self.SpineCount, spineProfile: self.SpineProfile, bodyLength: self.BodyLength, legLength: self.LegLength, legThickness: self.LegThickness, palette: self.Palette, mount: m, habitats: self.Habitats, airStyle: self.AirStyle);
        }
    }
}
public static partial class PlanetFlightTestLib
{

    /// <summary>`criaturas.md` §20.2, §20.5 y §20.6.</summary>
    public static void MainOf()
    {
        var seeds = D.Build(new DartList<long>(), l1_ =>
        {
            for (long i = 0; i < 20; i++)
            {
                l1_.Add(1000 + i * 7919);
            }
        });
        Comprobar.Group("El aire no cambia la identidad (§20.6)", () =>
        {
            foreach (long seed in seeds)
            {
                Comprobar.Test($"semilla {seed}: nombres, colores, tamaños y números iguales", () =>
                {
                    var codex = PlanetCodex.Generate(seed);
                    var (raw, legends) = PlanetCodex.Unassigned(seed);
                    var all = D.Build(new DartList<SpeciesDef>(), l2_ =>
                    {
                        l2_.AddAll(codex.Species);
                        l2_.AddAll(codex.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
                    });
                    var before = D.Build(new DartList<SpeciesDef>(), l3_ =>
                    {
                        l3_.AddAll(raw);
                        l3_.AddAll(legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
                    });
                    Comprobar.Expect(all.Length, before.Length);
                    for (long i = 0; i < all.Length; i++)
                    {
                        var a = all[i];
                        var b = before[i];
                        Comprobar.Expect(a.Number, b.Number);
                        Comprobar.Expect(a.Name, b.Name);
                        Comprobar.Expect(a.Palette.Base, b.Palette.Base);
                        Comprobar.Expect(a.Palette.Belly, b.Palette.Belly);
                        Comprobar.Expect(a.Palette.Marks, b.Palette.Marks);
                        Comprobar.Expect(a.MinSize, b.MinSize);
                        Comprobar.Expect(a.MaxSize, b.MaxSize);
                        Comprobar.Expect(a.Plan, b.Plan);
                        Comprobar.Expect(a.Mount, b.Mount);
                        Comprobar.Expect(a.Favorite, b.Favorite);
                        Comprobar.Expect(a.Habitats, b.Habitats);
                        // Solo ganan aire las monturas.
                        if (!b.Rideable)
                        {
                            Comprobar.Expect(a.AirStyle, AirStyle.None);
                        }
                    }
                });
            }
        });
        Comprobar.Group("Cuántas por planeta (§20.5)", () =>
        {
            Comprobar.Test("5 vuelan y 6–9 planean; siempre una en la pradera", () =>
            {
                DartList<long> glides = new DartList<long>();
                foreach (long seed in seeds)
                {
                    var codex = PlanetCodex.Generate(seed);
                    var ns = PlanetCodex.Niches(seed);
                    var all = D.Build(new DartList<SpeciesDef>(), l4_ =>
                    {
                        l4_.AddAll(codex.Species);
                        l4_.AddAll(codex.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
                    });
                    long fly = all.Where((SpeciesDef s) => s.AirStyle == AirStyle.Fly).Length;
                    long glide = all.Where((SpeciesDef s) => s.AirStyle == AirStyle.Glide).Length;
                    glides.Add(glide);
                    Comprobar.Expect(fly, 5L, reason: $"semilla {seed}");
                    Comprobar.Expect(glide, Comprobar.InInclusiveRange(6L, 9L), reason: $"semilla {seed}");
                    // La de la pradera, alcanzable temprano.
                    var meadow = D.Build(new DartList<SpeciesDef>(), l5_ =>
                    {
                        for (long i = 0; i < ns.Length; i++)
                        {
                            if ((ns[i].Biome == Habitat.Meadow) && (ns[i].Role == NicheRole.Mount) && (codex.Species[i].AirStyle == AirStyle.Glide))
                            {
                                l5_.Add(codex.Species[i]);
                            }
                        }
                    });
                    Comprobar.Expect(meadow, Comprobar.IsNotEmpty, reason: $"semilla {seed}");
                    // Ninguna de tundra, pantano ni bahía con aire.
                    for (long i = 0; i < ns.Length; i++)
                    {
                        if (DartList<Habitat>.Unmodifiable(new Habitat[]
                        {
                            Habitat.Frost,
                            Habitat.Wetland,
                            Habitat.Bay,
                            Habitat.ShallowSea,
                        }).Contains(ns[i].Biome))
                        {
                            Comprobar.Expect(codex.Species[i].AirStyle, AirStyle.None);
                        }
                    }
                    // Las que vuelan tienen alas; las que planean, su parte.
                    foreach (var s in all)
                    {
                        if (s.AirStyle == AirStyle.Fly)
                        {
                            Comprobar.Expect(s.Wings, Comprobar.IsTrue);
                        }
                        if (s.AirStyle == AirStyle.Glide)
                        {
                            Comprobar.Expect(s.GlidePart, Comprobar.IsNot(GlidePart.None));
                        }
                    }
                }
                D.Print($"planean por planeta: {D.S(glides)}");
            });
            Comprobar.Test("elige la más chica del bioma", () =>
            {
                long seed = D.L(seeds.First);
                var codex = PlanetCodex.Generate(seed);
                var ns = PlanetCodex.Niches(seed);
                var forest = D.Build(new DartList<SpeciesDef>(), l6_ =>
                {
                    for (long i = 0; i < ns.Length; i++)
                    {
                        if ((ns[i].Biome == Habitat.Forest) && (ns[i].Role == NicheRole.Mount) && (!codex.Species[i].Wings))
                        {
                            l6_.Add(codex.Species[i]);
                        }
                    }
                });
                var membrane = forest.Where((SpeciesDef s) => s.GlidePart == GlidePart.Membrane).Map((SpeciesDef s) => s.MaxSize);
                var rest = forest.Where((SpeciesDef s) => s.GlidePart != GlidePart.Membrane).Map((SpeciesDef s) => s.MaxSize);
                foreach (double m in membrane)
                {
                    foreach (double r in rest)
                    {
                        Comprobar.Expect(m, Comprobar.LessThanOrEqualTo(r));
                    }
                }
            });
        });
        Comprobar.Group("Por dónde se monta (§20.2)", () =>
        {
            SpeciesDef sp(MountKind m, AirStyle a = null)
            {
                a ??= AirStyle.None;
                return PlanetSpecies.Copy(((SpeciesDef)(object)PlanetCodex.Generate(D.L(seeds.First)).Species.First), airStyle: a).WithMount(m);
            }
            Comprobar.Test("cada combinación en palabras", () =>
            {
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.None)), "No se monta");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Land)), "✓ Se monta: tierra");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Water)), "✓ Se monta: agua");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Amphibious)), "✓ Se monta: agua y tierra");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Land, AirStyle.Fly)), "✓ Se monta: tierra · vuela");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Land, AirStyle.Glide)), "✓ Se monta: tierra · planea");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Amphibious, AirStyle.Fly)), "✓ Se monta: agua y tierra · vuela");
                Comprobar.Expect(Codex.RideLabel(sp(MountKind.Air)), "✓ Se monta: agua · vuela");
            });
            Comprobar.Test("la pista dice el medio y dónde vive", () =>
            {
                var s = sp(MountKind.Land, AirStyle.Glide);
                Comprobar.Expect(((string)(object)Codex.Hints(s).First), Comprobar.StartsWith("Se monta: tierra · planea"));
            });
        });
    }
}
