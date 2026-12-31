#nullable disable
using V3 = System.Numerics.Vector3;
using Worldloom.Features.Creatures.Data;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Creatures.Domain.Body;
using Worldloom.Features.Wildlife.Domain;
using Worldloom.Features.Colossi.Data;
using Worldloom.Features.Colossi.Domain;
namespace Worldloom.Test;

/// <summary>
/// `WL_CUERPOS=carpeta`: deja los triángulos de cada animal, quieto y
/// andando, para dibujarlos sin abrir el juego (`tools/cuerpos.py`).
/// `WL_CUALES=ciervo,65` elige: animales por nombre y criaturas por número.
/// </summary>
public static class CuerposMuestraTestLib
{
    public static void MainOf()
    {
        var dir = System.Environment.GetEnvironmentVariable("WL_CUERPOS");
        if (string.IsNullOrEmpty(dir)) return;
        var pick = (System.Environment.GetEnvironmentVariable("WL_CUALES") ?? "deer,aurochs,boar,sheep,fox,rabbit,hen,65,112,46,102,13").Split(',');
        if (pick[0] == "viajero")
        {
            Comprobar.Test("viajero", () =>
            {
                System.Numerics.Vector3[] tone = [new(0.96f, 0.78f, 0.62f), new(0.42f, 0.22f, 0.12f), new(0.16f, 0.3f, 0.58f), new(0.26f, 0.24f, 0.32f), new(0.36f, 0.22f, 0.12f), new(0.86f, 0.3f, 0.22f)];
                foreach (var part in System.Enum.GetValues<Worldloom.Features.Player.Data.TravelerSkin.Part>())
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    var v = Worldloom.Features.Player.Data.TravelerSkin.Build(tone, part);
                    System.Console.WriteLine($"viajero {part}: {v.Length / 78} triángulos en {clock.ElapsedMilliseconds} ms");
                    using var f = System.IO.File.CreateText(System.IO.Path.Combine(dir, part + ".txt"));
                    f.WriteLine("n " + part);
                    // De frente, de costado y de espaldas.
                    for (var pose = 0; pose < 3; pose++)
                        for (var i = 0; i < v.Length; i += 26)
                        {
                            float a = pose * 1.75f - 0.75f, x = System.MathF.Cos(a), z = System.MathF.Sin(a);
                            f.WriteLine(System.FormattableString.Invariant($"{pose} {v[i] * x + v[i + 2] * z} {v[i + 1]} {v[i + 2] * x - v[i] * z} {v[i + 3] * x + v[i + 5] * z} {v[i + 4]} {v[i + 5] * x - v[i + 3] * z} {v[i + 10]} {v[i + 11]} {v[i + 12]}"));
                        }
                }
            });
            return;
        }
        // `gente1`: las razas de la semilla 1, los tres vestuarios de cada una.
        if (pick[0].StartsWith("gente"))
        {
            Comprobar.Test(pick[0], () =>
            {
                var roster = Worldloom.Features.Villages.Domain.FolkRoster.Of(long.Parse(pick[0][5..]));
                foreach (var folk in roster.All)
                {
                    using var f = System.IO.File.CreateText(System.IO.Path.Combine(dir, folk.Id + ".txt"));
                    f.WriteLine("n " + folk.Name);
                    foreach (var dress in System.Enum.GetValues<Worldloom.Features.Villages.Domain.FolkDress>())
                    {
                        var clock = System.Diagnostics.Stopwatch.StartNew();
                        var m = new Worldloom.Features.Villages.Data.FolkSkin(Worldloom.Features.Villages.Domain.FolkForm.Of(roster, folk.Id), dress).Mesh;
                        System.Console.WriteLine($"{folk.Name} {dress}: {m.TriangleCount} triángulos en {clock.ElapsedMilliseconds} ms");
                        for (var i = 0; i < m.VertexCount; i++)
                        {
                            V3 p = new(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]), n = new(m.Normals[i * 3], m.Normals[i * 3 + 1], m.Normals[i * 3 + 2]), c = new(m.Colors[i * 4], m.Colors[i * 4 + 1], m.Colors[i * 4 + 2]);
                            if (m.Colors[i * 4 + 3] > 0.9f) c *= dress switch { Worldloom.Features.Villages.Domain.FolkDress.Tunic => new V3(0.12f, 0.28f, 0.4f), Worldloom.Features.Villages.Domain.FolkDress.Gown => new V3(0.5f, 0.16f, 0.12f), _ => new V3(0.3f, 0.26f, 0.42f) };
                            f.WriteLine(System.FormattableString.Invariant($"{(int)dress} {p.X} {p.Y} {p.Z} {n.X} {n.Y} {n.Z} {c.X} {c.Y} {c.Z}"));
                        }
                    }
                }
            });
            return;
        }
        // `pueblo`: mercado, salón y torre de cada oficio (`aldeas_y_liga.md` §19).
        if (pick[0] == "pueblo")
        {
            Comprobar.Test("pueblo", () =>
            {
                foreach (var kind in System.Enum.GetValues<Worldloom.Features.Villages.Domain.FolkCraftKind>())
                {
                    using var f = System.IO.File.CreateText(System.IO.Path.Combine(dir, $"{(int)kind}.txt"));
                    f.WriteLine("n " + kind);
                    foreach (var (b, k) in GenteTestLib.Sample())
                    {
                        var m = new Worldloom.Features.Villages.Data.VillageMeshBuilder(1, GenteTestLib.Craft(kind)).One(b, Worldloom.Features.Villages.Domain.Culture.Of(Worldloom.Features.Villages.Domain.CultureId.Values[(int)kind]));
                        System.Console.WriteLine($"{kind} {b.Kind.EnumName}: {(m.Solid.Indices.Length + m.Windows.Indices.Length) / 3} triángulos");
                        foreach (var (part, lit) in new[] { (m.Solid, 1f), (m.Windows, 2.5f) })
                            foreach (var i in part.Indices)
                                f.WriteLine(System.FormattableString.Invariant($"{k} {-part.Positions[i * 3 + 2]} {part.Positions[i * 3 + 1]} {part.Positions[i * 3]} {-part.Normals[i * 3 + 2]} {part.Normals[i * 3 + 1]} {part.Normals[i * 3]} {part.Colors[i * 4] * lit} {part.Colors[i * 4 + 1] * lit} {part.Colors[i * 4 + 2] * lit}"));
                    }
                }
            });
            return;
        }
        // `titan1`: los de la semilla 1, desde tres lados y en reposo.
        if (pick[0].StartsWith("titan"))
        {
            Comprobar.Test(pick[0], () =>
            {
                TitanForms.Active = TitanForms.Generate(long.Parse(pick[0][5..]));
                foreach (var k in ColossusKind.Values)
                {
                    if (!TitanForms.Active.ContainsKey(k)) continue;
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    var m = new ColossusMesh(reduced: pick.Length > 1, kind: k);
                    System.Console.WriteLine($"{k.EnumName} {k.Form.Archetype}: {m.Arrays.TriangleCount} triángulos en {clock.ElapsedMilliseconds} ms");
                    var v = m.Arrays.Interleaved();
                    using var f = System.IO.File.CreateText(System.IO.Path.Combine(dir, k.EnumName + ".txt"));
                    f.WriteLine("n " + k.EnumName);
                    for (var pose = 0; pose < 3; pose++)
                        for (var i = 0; i < v.Length; i += 26)
                        {
                            float a = pose * 0.75f - 0.75f, x = System.MathF.Cos(a), z = System.MathF.Sin(a);
                            f.WriteLine(System.FormattableString.Invariant($"{pose} {v[i] * x + v[i + 2] * z} {v[i + 1]} {v[i + 2] * x - v[i] * z} {v[i + 3] * x + v[i + 5] * z} {v[i + 4]} {v[i + 5] * x - v[i + 3] * z} {v[i + 10]} {v[i + 11]} {v[i + 12]}"));
                        }
                }
            });
            return;
        }
        foreach (var one in pick)
            Comprobar.Test("cuerpo " + one, () =>
            {
                SpeciesDef s;
                long seed = 1;
                if (long.TryParse(one, out var num)) { s = CreatureFamilyLib.SpeciesByNumber(num); seed = 900; }
                else s = FaunaSpecies.Of(System.Linq.Enumerable.First(AnimalKind.Values, k => k.EnumName == one));
                var g = CreatureGenome.Create(s, seed);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var mesh = new CreatureMesh(g);
                System.Console.WriteLine($"{one}: {mesh.Main.TriangleCount} triángulos en {clock.ElapsedMilliseconds} ms");
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                using var f = System.IO.File.CreateText(System.IO.Path.Combine(dir, one + ".txt"));
                f.WriteLine($"n {s.Name}");
                var pose = 0;
                for (var i = 0; i < 260; i++)
                {
                    var run = i > 200 ? 9 : i > 60 ? 1.6 : 0;
                    b.DesiredVelocity.SetValues(0, 0, run * g.LegLength);
                    b.Step(1.0 / 60);
                    if (i is 59 or 150 or 259) Dump(f, pose++, mesh, b.Frames);
                }
            });
    }

    static void Dump(System.IO.StreamWriter f, int pose, CreatureMesh m, double[] at)
    {
        var rest = m.RestFrames;
        foreach (var a in new[] { m.Main, m.Glow })
        {
            var v = a.Interleaved();
            for (var i = 0; i < v.Length; i += 26)
            {
                System.Span<double> p = stackalloc double[3], n = stackalloc double[3];
                for (var k = 0; k < 4; k++)
                {
                    double w = v[i + 22 + k];
                    if (w <= 0) continue;
                    var o = (int)v[i + 18 + k] * 12;
                    for (var axis = 0; axis < 3; axis++)
                    {
                        double q = 0, qn = 0, len = 0;
                        for (var c = 0; c < 3; c++)
                        {
                            q += (v[i + c] - rest[o + c]) * rest[o + 3 + axis * 3 + c];
                            qn += v[i + 3 + c] * rest[o + 3 + axis * 3 + c];
                            len += rest[o + 3 + axis * 3 + c] * rest[o + 3 + axis * 3 + c];
                        }
                        for (var c = 0; c < 3; c++) { p[c] += w * q / len * at[o + 3 + axis * 3 + c]; n[c] += w * qn / len * at[o + 3 + axis * 3 + c]; }
                    }
                    for (var c = 0; c < 3; c++) p[c] += w * at[o + c];
                }
                f.WriteLine(System.FormattableString.Invariant($"{pose} {p[0]:0.#####} {p[1]:0.#####} {p[2]:0.#####} {n[0]:0.###} {n[1]:0.###} {n[2]:0.###} {v[i + 10]:0.###} {v[i + 11]:0.###} {v[i + 12]:0.###}"));
            }
        }
    }
}
