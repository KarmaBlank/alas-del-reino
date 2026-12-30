// Traducido de test/huella_test.dart.
#nullable disable
namespace Worldloom.Test;
using Building = global::Worldloom.Features.Villages.Domain.Building;


/// <summary>
/// La huella del mundo: un número por cada cosa que sale de la semilla.
/// Corre igual en Dart y en C#; si un renglón no coincide, esa parte del
/// mundo no es la misma (`tools/huella.sh`).
/// </summary>
public partial class Huella
{
    public readonly string Name;
    public long Hash = 0x811C9DC5L;
    public long Count = 0;
    public double Sum = 0.0;

    public Huella(string name)
    {
        this.Name = name;
    }

    public void N(double x)
    {
        Count++;
        Sum += x;
        I(D.Round((x * 1000L)));
    }

    public void I(long x)
    {
        Hash = ((Hash ^ (x & 0xFFFF)) * 0x01000193) & 0xFFFFFFFFL;
        Hash = ((Hash ^ ((D.Shr(x, 16)) & 0xFFFF)) * 0x01000193) & 0xFFFFFFFFL;
    }

    public void S(string x)
    {
        Count++;
        foreach (long c in DartString.CodeUnits(x))
        {
            I(c);
        }
    }

    public void All(DartList<double> xs)
    {
        foreach (double x in xs)
        {
            N(x);
        }
    }

    public void Show()
    {
        D.Print($"HUELLA {Name}: {Hash} de {Count}, suma {D.ToStringAsFixed(Sum, 2L)}");
    }
}
public static partial class HuellaTestLib
{

    public static void MainOf()
    {
        var h = new Huella("hash");
        foreach ((long, long, long) r in DartList<(long, long, long)>.Of(new (long, long, long)[] { (0L, 20L, 24L), (1L, 5L, 40L), (-1L, 2L, 3L) }))
        {
            h.I(D.Hash(r));
        }
        foreach (long x in DartList<long>.Of(new long[] { 0L, 1L, -1L, 65536L, D.Shl(1L, 40), 123456789012345L }))
        {
            h.I(D.Hash(x));
        }
        foreach (double x in DartList<double>.Of(new double[] { 0.0, 1.0, 2.5, -3.75 }))
        {
            h.I(D.Hash(x));
        }
        foreach (var x in DartList<string>.Of(new string[] { "", "a", "piñón", "suelo_piedra" }))
        {
            h.I(D.Hash(x));
        }
        h.I(D.Hash(true));
        h.Show();
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L }))
        {
            var bare = new PlanetConfig(seed: seed);
            var rnd = new DartRandom(5L);
            (double, double, double) dir()
            {
                double z = rnd.NextDouble() * 2L - 1L;
                double a = rnd.NextDouble() * 2L * System.Math.PI;
                double r = System.Math.Sqrt(1L - z * z);
                return (r * System.Math.Cos(a), r * System.Math.Sin(a), z);
            }
            var config = bare.WithAtlas(AtlasBuilder.Build(bare));
            var sampler = new TerrainSampler(config);
            var land = new Huella($"{seed} terreno");
            for (long k = 0; k < 4000; k++)
            {
                (double, double, double) d = dir();
                var t = sampler.Sample(d.Item1, d.Item2, d.Item3);
                land.N(t.Elevation * 1000L);
                land.N(t.Moisture);
                land.I(t.Biome.Index);
            }
            land.Show();
            var geo = new CaveGeology(seed, config.Radius);
            var rock = new Huella($"{seed} estratos y grietas");
            for (long k = 0; k < 2000; k++)
            {
                (double, double, double) d = dir();
                double r = config.Radius - 30L * rnd.NextDouble();
                rock.N(geo.StrataHeight(d.Item1 * r, d.Item2 * r, d.Item3 * r));
                rock.N(geo.FractureAt(d.Item1 * r, d.Item2 * r, d.Item3 * r).Distance);
            }
            rock.Show();
            var caves = new Huella($"{seed} galerías");
            for (long k = 0; k < 12; k++)
            {
                (double, double, double) d = dir();
                double r = config.Radius - 25L;
                var g = new PhreaticGallery(geo, d.Item1 * r, d.Item2 * r, d.Item3 * r);
                foreach (var it1_ in g.Axis)
                {
                    double a = it1_.Item1;
                    double b = it1_.Item2;
                    caves.N(a);
                    caves.N(b);
                }
                for (long j = 0; j < 60; j++)
                {
                    (double, double, double) p = g.PointAt(rnd.NextDouble() * 40L - 20L, rnd.NextDouble() * 6L - 3L, (-2L) * rnd.NextDouble());
                    caves.N(g.Distance(p.Item1, p.Item2, p.Item3));
                }
            }
            caves.Show();
            var nets = new Huella($"{seed} redes de cuevas");
            double ground(double x, double y, double z)
            {
                return config.Radius + 40L;
            }
            foreach ((long, long, long) region in DartList<(long, long, long)>.Of(new (long, long, long)[]
            {
                (0L, 20L, 24L),
                (2L, 10L, 30L),
                (1L, 5L, 40L),
                (3L, 33L, 12L),
                (5L, 24L, 24L),
            }))
            {
                var net = new CaveNetwork(geo, region, ground);
                nets.I(net.Pieces.Length);
                foreach (var p in net.Pieces)
                {
                    nets.I(p.Kind.Index);
                    foreach (var it2_ in p.Axis)
                    {
                        double x = it2_.Item1;
                        double y = it2_.Item2;
                        double z = it2_.Item3;
                        nets.N(x);
                        nets.N(y);
                        nets.N(z);
                    }
                }
                foreach (var it3_ in net.Mouths)
                {
                    double x = it3_.Item1;
                    double y = it3_.Item2;
                    double z = it3_.Item3;
                    nets.N(x + y + z);
                }
            }
            nets.Show();
            var towns = new Huella($"{seed} aldeas");
            foreach (var v in VillagePlanner.Build(config).Villages)
            {
                towns.S(v.Name);
                towns.I(v.Buildings.Length);
                foreach (var p in v.People)
                {
                    towns.S(p.Name);
                }
            }
            towns.Show();
            var codex = new Huella($"{seed} criaturas");
            foreach (var c in PlanetCodex.Generate(seed).Species)
            {
                codex.S(c.Name);
                codex.N(c.MinSize);
                codex.N(c.MaxSize);
                codex.N(c.LegLength);
                codex.N(c.TailLength);
                codex.N(c.NeckLength);
                codex.I(c.Palette.Base);
                codex.I(c.Mount.Index);
                codex.I(c.Plan.Index);
            }
            codex.Show();
            var titans = new Huella($"{seed} titanes");
            var forms = TitanForms.Generate(seed);
            foreach (var f in forms.Values)
            {
                titans.N(f.Scale);
                titans.N(f.ShellL);
                titans.N(f.Dims.SpineL);
                titans.N(f.Dims.LegScale);
            }
            titans.Show();
            var trees = new Huella($"{seed} árboles y piedras");
            var measures = SceneryPlacementLib.MeasureAllPlants(seed);
            for (long k = 0; k < 24; k++)
            {
                var p = SceneryPlacementLib.PlaceScenery(sampler, new PatchKey(D.Mod(k, 6), 7L, 20 + k * 3, 90 - k), near: D.IsEven(k), measures: measures);
                trees.All(D.Wide(p.Plants));
                trees.All(D.Wide(p.Rocks));
                trees.All(D.Wide(p.Understory));
                trees.All(D.Wide(p.Obstacles));
            }
            trees.Show();
        }
        foreach (var k in AnimalKind.Values)
        {
            var sp = FaunaSpecies.Of(k);
            if (sp is null)
            {
                continue;
            }
            var g = CreatureGenome.Create(sp, FaunaSpecies.MeshSeed);
            var skin = new Huella($"malla de {k.EnumName}");
            var mesh = new CreatureMesh(g);
            skin.All(D.Wide(mesh.Main.Interleaved()));
            skin.All(mesh.RestFrames);
            skin.Show();
            var move = new Huella($"cuerpo de {k.EnumName}");
            var body = new CreatureBody(g);
            for (long j = 0; j < 180; j++)
            {
                body.DesiredVelocity.SetValues(0.0, 0.0, (j < 90) ? 0.0 : 1.2);
                body.Step((double)1L / 60L);
                if ((D.Mod(j, 30)) == 29)
                {
                    move.All(body.Frames);
                }
            }
            move.Show();
            // Quieto en una ladera suave, como en las fotos: el puente lo sostiene.
            foreach (long rate in DartList<long>.Of(new long[] { 1L, 3L }))
            {
                var still = new Huella($"{k.EnumName} quieto x{rate}");
                // En el sitio de las fotos, a 12 500 u del centro: ahí los números
                // tienen saltos de un milímetro.
                var spot = Vector3.Create(11685.0390625, -4431.99072265625, -268.55889892578125);
                var n = Vector3.Create(0.9656838, -0.2491064, -0.0735);
                n.Normalize();
                Vector3 at(Vector3 p)
                {
                    var d = p.Normalized();
                    return d * (spot.Dot(n) / d.Dot(n));
                }
                LocalGround patch(Vector3 p, double reach)
                {
                    return LocalGround.Fit(p, at, up: p.Normalized(), reach: reach);
                }
                var way = Vector3.Create(-0.02297167293727398, 0.000014238680705602746, -0.9997361302375793);
                var b = new CreatureBody(g, position: spot, heading: way, ground: patch(spot, 0.6));
                b.FootQuery = at;
                b.GroundSource = patch;
                var a = new FaunaInput(1L, k);
                a.Position.SetFrom(spot);
                a.Heading.SetFrom(way);
                for (long j = 0; j < 150 * rate; j++)
                {
                    FaunaBridge.Drive(a, b, dt: ((double)1L / 60L) / rate);
                    if ((D.Mod(j, rate)) == 0)
                    {
                        b.Step((double)1L / 60L);
                    }
                }
                still.All(b.Frames);
                still.N(b.Center.X);
                still.N(b.Center.Z);
                double turned = System.Math.Acos(D.Clamp((double)(b.Forward.Dot(way)), -1.0, 1.0)) * 57.3;
                still.N(turned);
                still.Show();
                D.Print($"HUELLA {k.EnumName} x{rate} se giró {D.ToStringAsFixed(turned, 1L)}°");
            }
        }
        var grass = new Huella("brizna");
        var m = GrassTileMeshLib.BuildGrassTileMesh(quadSize: 1.2, maxRank: 1.0);
        grass.All(D.Wide(m.Positions));
        grass.All(D.Wide(m.Normals));
        grass.All(D.Wide(m.Uvs1));
        grass.All(D.Wide(m.Tangents));
        grass.Show();
    }
}
