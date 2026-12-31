#nullable disable
using Worldloom.Features.Villages.Data;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Test;

/// <summary>Cada raza con su cuerpo (`aldeas_y_liga.md` §18).</summary>
public static class GenteTestLib
{
    public static FolkCraft Craft(FolkCraftKind k)
    {
        for (long seed = 1; ; seed++)
        {
            var r = FolkRoster.Of(seed);
            foreach (var f in r.All) if (FolkCraft.Of(r, f.Id) is var c && c.Kind == k) return c;
        }
    }

    public static (Worldloom.Features.Villages.Domain.Building B, int Slot)[] Sample() =>
    [
        (new(kind: BuildingKind.Market, u: 0, v: 0, yaw: 0, width: 1.0, depth: 0.8, height: 0.6, @base: -0.2, floor: 0, windows: 2), 0),
        (new(kind: BuildingKind.MasterHall, u: 0, v: 0, yaw: 0, width: 1.3, depth: 1.1, height: 0.8, @base: -0.2, floor: 0, windows: 4), 1),
        (new(kind: BuildingKind.Tower, u: 0, v: 0, yaw: 0, width: 0.8, depth: 0.8, height: 3.2, @base: -0.2, floor: 0, windows: 2), 2),
    ];

    public static void MainOf()
    {
        Comprobar.Test("la misma semilla da la misma gente, y ninguna raza repite forma", () =>
        {
            for (long seed = 1; seed < 60; seed++)
            {
                var r = FolkRoster.Of(seed);
                var looks = new HashSet<string>();
                foreach (var f in r.All)
                {
                    var a = FolkForm.Of(r, f.Id);
                    Comprobar.Expect(a == FolkForm.Of(r, f.Id), Comprobar.IsTrue);
                    if (!f.Base && f.Fate == FolkFate.Rare || f.Base)
                        Comprobar.Expect(looks.Add($"{a.Ears} {a.Crown} {a.Mantle} {a.Tail} {a.Beard} {a.Muzzle}"), Comprobar.IsTrue, reason: $"semilla {seed}: {f.Name}");
                }
            }
        });
        Comprobar.Test("cuerpos dentro de presupuesto, de la altura de su raza y con los pies en el suelo", () =>
        {
            var r = FolkRoster.Of(1);
            foreach (var f in r.All)
                foreach (var dress in System.Enum.GetValues<FolkDress>())
                {
                    var m = new FolkSkin(FolkForm.Of(r, f.Id), dress).Mesh;
                    var why = $"{f.Name} {dress}: {m.TriangleCount}";
                    Comprobar.Expect(m.TriangleCount < 4800, Comprobar.IsTrue, reason: why);
                    float low = 9, high = 0;
                    for (var i = 0; i < m.VertexCount; i++)
                    {
                        low = System.Math.Min(low, m.Positions[i * 3 + 1]); high = System.Math.Max(high, m.Positions[i * 3 + 1]);
                        Comprobar.Expect(float.IsFinite(m.Normals[i * 3] + m.Positions[i * 3]) && m.Uvs[i * 2] is >= 0 and <= 7 && m.Uvs[i * 2 + 1] is >= 0 and <= 1, Comprobar.IsTrue, reason: why);
                    }
                    Comprobar.Expect(System.Math.Abs(low) < 0.006f, Comprobar.IsTrue, reason: $"{why} pies {low}");
                    Comprobar.Expect(high > 0.18 * f.Height && high < 0.21 * f.Height + 0.05, Comprobar.IsTrue, reason: $"{why} alto {high}");
                }
        });
        Comprobar.Test("cada oficio arma sus edificios sin puntos rotos, desde el suelo y con presupuesto", () =>
        {
            var seen = new HashSet<int>();
            foreach (var kind in System.Enum.GetValues<FolkCraftKind>())
                foreach (var (b, _) in Sample())
                {
                    var m = new VillageMeshBuilder(1, Craft(kind)).One(b, Culture.Of(CultureId.WestEurope));
                    int tris = (m.Solid.Indices.Length + m.Windows.Indices.Length) / 3;
                    var why = $"{kind} {b.Kind.EnumName}: {tris}";
                    Comprobar.Expect(tris is > 60 and < 2600 && m.Windows.Indices.Length > 0, Comprobar.IsTrue, reason: why);
                    double low = 9;
                    for (var i = 0; i < m.Solid.Positions.Length; i++)
                    {
                        Comprobar.Expect(float.IsFinite(m.Solid.Positions[i] + m.Solid.Normals[i]), Comprobar.IsTrue, reason: why);
                        if (i % 3 == 1) low = System.Math.Min(low, m.Solid.Positions[i]);
                    }
                    Comprobar.Expect(low < -0.1, Comprobar.IsTrue, reason: why);
                    if (b.Kind == BuildingKind.Tower) Comprobar.Expect(seen.Add(tris), Comprobar.IsTrue, reason: why);
                }
        });
    }
}
