#nullable disable
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Data;

/// <summary>
/// El mercado, la casa del sabio, el salón y la torre de cada raza
/// (`aldeas_y_liga.md` §19). Todo sale de perfiles girados, vigas y cajas.
/// </summary>
public partial class VillageMeshBuilder
{
    static Vector3 Hex(long c, double tone = 1) => VillageMeshBuilderLib._rgb(c, tone);
    static Vector3 Mix(Vector3 a, Vector3 b, double t) => VillageMeshBuilderLib._mix(a, b, t);

    /// <summary>Un edificio suelto, parado en el origen y mirando a +X (muestras y pruebas).</summary>
    public VillageMeshes One(Domain.Building b, Culture c)
    {
        VillageMeshBuilderBuilder o = new(), glow = new();
        var fr = new Frame(Vector3.Create(0, 0, 0), Vector3.Create(1, 0, 0), Vector3.Create(0, 0, -1), Vector3.Create(0, 1, 0));
        o.Begin(fr, Surf.Stone);
        if (b.Kind == BuildingKind.Tower) CraftTower(fr, b, c, 1, o, glow); else CraftHouse(fr, b, c, 1, o, glow);
        o.Shade();
        return new VillageMeshes(o.Finish(), glow.Finish());
    }

    // ── La casa grande ──────────────────────────────────────────────────

    void CraftHouse(Frame fr, Domain.Building b, Culture c, double tone, VillageMeshBuilderBuilder o, VillageMeshBuilderBuilder glow)
    {
        double hd = b.Depth / 2, hw = b.Width / 2, fl = b.Floor, h = b.Height, top = fl + h;
        Vector3 acc = Hex(Craft.Accent, tone), sec = Hex(Craft.Second, tone), stone = Hex(0x8f8a80, tone), dark = Hex(0x3a2a1c), roof = Hex(c.Roof, tone), wall = Hex(c.Wall, tone);
        var wood = Hex(0x6b4a30, tone);
        o.Box(fr, 0, 0, hd + 0.03, hw + 0.03, b.Base, fl - 0.025, stone);
        o.Box(fr, 0, 0, hd + 0.05, hw + 0.05, fl - 0.025, fl, stone * 0.75);
        _steps(fr, b, hd + 0.05, fl, stone, o);
        double doorH = h * 0.66;
        switch (Craft.Kind)
        {
            case FolkCraftKind.Rock:
            {
                // Bloques en hiladas que se meten, contrafuertes y losas.
                o.Of = Surf.Stone; var rock = Mix(sec, wall, 0.2);
                for (var i = 0; i < 4; i++)
                    o.Box(fr, 0, 0, hd - i * 0.012, hw - i * 0.012, fl + h * i / 4, fl + h * (i + 1) / 4, rock * (i % 2 == 0 ? 0.92 : 1.06));
                foreach (var (x, y) in Corners) o.Prism(fr, x * hd, y * hw, 0.085, 0.045, fl - 0.05, top - 0.03, rock * 0.85, 4, M.PI / 4);
                for (var i = 0; i < 3; i++)
                    o.Box(fr, 0, 0, (hd + 0.1) * (1 - i * 0.27), (hw + 0.1) * (1 - i * 0.2), top + i * 0.075, top + (i + 1) * 0.075, Mix(Hex(0x565a63, tone), roof, 0.25) * (1 + i * 0.1));
                o.Prism(fr, -hd * 0.45, hw * 0.5, 0.07, 0.055, top, top + 0.42, rock * 0.8, 6);
                // La veta que brilla bajo el alero.
                foreach (var s in Sides) for (var k = -1; k <= 1; k++) glow.QuadFacing(fr, k * hd * 0.5, s * (hw + 0.004), top - 0.05, 0.035, 0.012, fr.S * s, Rune);
                Door(fr, hd + 0.012, 0.085, fl, doorH, o, dark, rock * 0.7, square: true);
                break;
            }
            case FolkCraftKind.Grove:
            {
                // Troncos vivos en las esquinas y copa de hojas en capas.
                o.Of = Surf.Plaster; o.Box(fr, 0, 0, hd - 0.03, hw - 0.03, fl, top, Mix(wall, Hex(0xd9c9a0, tone), 0.5));
                foreach (var (x, y) in Corners)
                {
                    o.Of = Surf.Bark;
                    o.Lathe(fr, x * (hd - 0.02), y * (hw - 0.02), [(0.1, fl - 0.08), (0.055, fl + 0.08), (0.045, top - 0.05), (0.09, top + 0.1)], 7, sec, turn: x + y);
                    o.Beam(fr, (x * (hd - 0.02), y * (hw - 0.02), top - 0.06), (x * hd * 0.35, y * hw * 0.35, top + 0.3), 0.022, sec);
                }
                Crown(fr, 0, 0, top - 0.02, hd + 0.17, hw + 0.17, M.Max(hd, hw) * 1.25, 4, acc, o);
                foreach (var s in Sides) o.Beam(fr, (-hd, s * hw, fl + h * 0.45), (hd, s * hw, fl + h * 0.62), 0.016, acc * 0.8);
                Door(fr, hd - 0.02, 0.08, fl, doorH, o, dark, sec, square: false);
                break;
            }
            case FolkCraftKind.Shell:
            {
                // Muro encalado en óvalo y techo de caracola con costillas.
                var lime = Mix(Hex(0xeae2d2, tone), wall, 0.25);
                o.Of = Surf.Plaster; o.Oval(fr, [(1.02, fl), (1.0, fl + h * 0.3), (0.93, top)], hd, hw, 14, lime);
                o.Oval(fr, [(1.05, fl), (1.05, fl + h * 0.16)], hd, hw, 14, acc);
                double r = M.Min(hd, hw) * 1.05;
                o.Of = Surf.Thatch; o.Oval(fr, [(1.14, top - 0.03), (1.08, top + r * 0.28), (0.84, top + r * 0.6), (0.48, top + r * 0.86), (0.1, top + r * 1.02)], hd, hw, 14, sec, ribs: acc);
                o.Of = Surf.Plaster; o.Lathe(fr, 0, 0, [(0.05, top + r), (0.075, top + r + 0.07), (0.0, top + r + 0.24)], 7, acc);
                Door(fr, hd * 1.05 + 0.012, 0.08, fl, doorH, o, Mix(dark, acc, 0.35), sec, square: false);
                break;
            }
            case FolkCraftKind.Wing:
            {
                // Paredes claras y dos alas de tejas largas como plumas.
                var pale = Mix(sec, wall, 0.2);
                o.Of = Surf.Plaster; o.Box(fr, 0, 0, hd - 0.02, hw - 0.02, fl, top, pale);
                foreach (var (x, y) in Corners) o.Prism(fr, x * (hd - 0.02), y * (hw - 0.02), 0.035, 0.028, fl, top + 0.04, acc * 0.8, 6);
                o.Box(fr, 0, 0, hd + 0.01, hw + 0.01, top - 0.05, top, acc * 0.8);
                double up = b.Depth * 0.72;
                int n = 6;
                for (var i = 0; i < n; i++)
                    foreach (var s in Sides)
                    {
                        double y0 = -hw - 0.08 + (2 * hw + 0.16) * i / n, y1 = y0 + (2 * hw + 0.16) / n, k = 1 + 0.16 * M.Sin((i + 0.5) / n * M.PI);
                        o.Feather(fr, s, y0, y1, hd + 0.16, top - 0.04, up * k, Mix(acc, roof, i % 2 * 0.35));
                    }
                o.Of = Surf.Plaster; foreach (var s in Sides) o.Tri(fr, (hd * 0.95, s * (hw - 0.02), top), (-hd * 0.95, s * (hw - 0.02), top), (0, s * (hw - 0.02), top + up * 0.98), fr.S * s, pale);
                Door(fr, hd - 0.01, 0.07, fl, h * 0.74, o, dark, acc * 0.8, square: false);
                break;
            }
            case FolkCraftKind.Mushroom:
            {
                var stem = Mix(sec, wall, 0.2);
                o.Of = Surf.Plaster; o.Oval(fr, [(1.0, fl), (0.86, fl + h * 0.4), (0.8, top)], hd, hw, 12, stem);
                Cap(fr, 0, 0, top - 0.06, M.Max(hd, hw) * 1.45, h * 0.95, acc, sec, o);
                Door(fr, hd * 1.0 + 0.012, 0.08, fl, doorH, o, dark, sec * 0.7, square: false);
                break;
            }
            case FolkCraftKind.Horn:
            {
                o.Of = Surf.Plaster; o.Box(fr, 0, 0, hd - 0.02, hw - 0.02, fl, top, Mix(wall, sec, 0.3));
                o.Box(fr, 0, 0, hd + 0.005, hw + 0.005, top - 0.1, top - 0.03, acc);
                o.Hip(fr, hd + 0.1, hw + 0.1, top, b.Depth * 0.6, Mix(roof, acc, 0.3));
                foreach (var (x, y) in Corners) Horn(fr, x * hd, y * hw, fl - 0.03, x * 0.5, y * 0.5, h + b.Depth * 0.55, 0.05, sec, o);
                Door(fr, hd - 0.01, 0.08, fl, doorH, o, dark, sec, square: true);
                break;
            }
            case FolkCraftKind.Hide:
            {
                // Gran tienda de pieles con costillas de madera.
                double rise = h * 0.95;
                o.Of = Surf.Cloth; o.Oval(fr, [(1.0, fl), (1.02, fl + h * 0.7), (0.74, top + rise * 0.25), (0.36, top + rise * 0.62), (0.13, top + rise * 0.86)], hd, hw, 12, sec, ribs: sec * 0.72);
                o.Oval(fr, [(1.03, fl + h * 0.5), (1.04, fl + h * 0.64)], hd, hw, 12, acc);
                for (var k = 0; k < 5; k++)
                {
                    double t = k * M.PI * 0.4;
                    o.Beam(fr, (M.Cos(t) * 0.05, M.Sin(t) * 0.05, top + rise * 0.7), (-M.Cos(t) * 0.12, -M.Sin(t) * 0.12, top + rise * 1.2), 0.012, wood);
                }
                Door(fr, hd * 1.04 + 0.012, 0.08, fl, doorH, o, dark, acc, square: false);
                break;
            }
            default:
            {
                // Entramado: revoque, vigas cruzadas y paja gruesa.
                var lime = Mix(Hex(0xe8dcc0, tone), wall, 0.35);
                o.Of = Surf.Plaster; o.Box(fr, 0, 0, hd - 0.012, hw - 0.012, fl, top, lime);
                Frames(fr, hd, hw, fl, top, wood, o);
                double rise = b.Depth * 0.62;
                var straw = Mix(Hex(0xc9a052, tone), roof, 0.3);
                o.Gable(fr, hd + 0.12, hw + 0.1, top - 0.04, rise, straw);
                o.Gable(fr, hd * 0.42, hw + 0.13, top - 0.02 + rise * 0.66, rise * 0.44, straw * 0.82);
                foreach (var s in Sides)
                {
                    o.Of = Surf.Plaster; o.Tri(fr, (hd, s * (hw + 0.002), top), (-hd, s * (hw + 0.002), top), (0, s * (hw + 0.002), top + rise * 0.86), fr.S * s, lime);
                    o.Beam(fr, (0, s * (hw + 0.01), top), (0, s * (hw + 0.01), top + rise * 0.8), 0.016, wood);
                    o.Beam(fr, (hd * 0.5, s * (hw + 0.01), top), (0, s * (hw + 0.01), top + rise * 0.4), 0.014, wood);
                    o.Beam(fr, (-hd * 0.5, s * (hw + 0.01), top), (0, s * (hw + 0.01), top + rise * 0.4), 0.014, wood);
                }
                o.Of = Surf.Stone; o.Prism(fr, -hd * 0.4, hw * 0.55, 0.055, 0.05, top, top + rise + 0.12, stone, 4, M.PI / 4);
                Door(fr, hd, 0.08, fl, doorH, o, dark, wood, square: true);
                break;
            }
        }
        // Ventanas con marco; las redondas de los muros en óvalo van al ras.
        o.Of = Surf.Wood; bool oval = Craft.Kind is FolkCraftKind.Shell or FolkCraftKind.Mushroom or FolkCraftKind.Hide;
        for (long k = 0; k < M.Max(2, b.Windows); k++)
        {
            double s = k % 2 == 0 ? 1 : -1, along = oval || b.Windows <= 2 ? 0 : (k / 2 == 0 ? -0.4 : 0.4) * hd;
            double y = fl + h * 0.52, at = hw * (Craft.Kind == FolkCraftKind.Mushroom ? 0.88 : 1.0) + 0.008;
            o.Box(fr, along, s * at, 0.075, 0.014, y - 0.075, y + 0.075, wood);
            glow.QuadFacing(fr, along, s * (at + 0.016), y, 0.055, 0.055, fr.S * s, Warm);
            o.Box(fr, along, s * (at + 0.018), 0.006, 0.004, y - 0.055, y + 0.055, wood);
            o.Box(fr, along, s * (at + 0.024), 0.09, 0.03, y - 0.09, y - 0.075, wood * 0.8);
        }
        Sign(fr, b, c, tone, o, glow);
    }

    /// <summary>Si la casa de piezas [index] lleva puesto, farol o banderas (las grandes ya se distinguen).</summary>
    static bool Signed(Village v, long index, Domain.Building b) =>
        (b.Kind == BuildingKind.Market || b.Kind == BuildingKind.Sage || b.Kind == BuildingKind.MasterHall)
        && System.Linq.Enumerable.Any(v.Plans, p => p.Building == index && p.House is { Grand: null });

    /// <summary>Lo que dice de quién es: el puesto del mercado, las banderas del maestro o el farol del sabio.</summary>
    void Sign(Frame fr, Domain.Building b, Culture c, double tone, VillageMeshBuilderBuilder o, VillageMeshBuilderBuilder glow)
    {
        double hd = b.Depth / 2, hw = b.Width / 2, fl = b.Floor, h = b.Height;
        Vector3 acc = Hex(Craft.Accent, tone), wood = Hex(0x6b4a30, tone);
        if (b.Kind == BuildingKind.Market) Stall(fr, b, c, hd, hw, fl, h, o, wood);
        if (b.Kind == BuildingKind.MasterHall)
            foreach (var s in Sides) Banner(fr, hd + 0.12, s * hw * 0.8, fl, h + 0.65, Hex(b.Color == 0 ? c.Cloth[1] : b.Color), acc, wood, o);
        if (b.Kind == BuildingKind.Sage) Lamp(fr, hd + 0.14, hw * 0.55, fl - 0.03, 0.5, wood, o, glow);
    }

    // ── La torre ────────────────────────────────────────────────────────

    void CraftTower(Frame fr, Domain.Building b, Culture c, double tone, VillageMeshBuilderBuilder o, VillageMeshBuilderBuilder glow)
    {
        double w = b.Width / 2, fl = b.Floor, h = b.Height, top = fl + h;
        Vector3 acc = Hex(Craft.Accent, tone), sec = Hex(Craft.Second, tone), stone = Hex(0x8f8a80, tone), roof = Hex(c.Roof, tone), wall = Hex(c.Wall, tone), wood = Hex(0x6b4a30, tone), dark = Hex(0x3a2a1c);
        o.Box(fr, 0, 0, w + 0.04, w + 0.04, b.Base, fl + 0.02, stone * 0.85);
        double tip = top;
        switch (Craft.Kind)
        {
            case FolkCraftKind.Rock:
            {
                var rock = Mix(sec, wall, 0.2);
                int n = 5;
                for (var i = 0; i < n; i++)
                {
                    double r = w * (1 - i * 0.05);
                    o.Prism(fr, 0, 0, r * 1.36, r * 1.3, fl + h * 0.86 * i / n, fl + h * 0.86 * (i + 1) / n - 0.03, rock * (i % 2 == 0 ? 0.94 : 1.06), 8, M.PI / 8);
                    o.Prism(fr, 0, 0, r * 1.38, r * 1.38, fl + h * 0.86 * (i + 1) / n - 0.03, fl + h * 0.86 * (i + 1) / n, rock * 0.72, 8, M.PI / 8);
                }
                foreach (var (x, y) in Corners) o.Prism(fr, x * w * 0.95, y * w * 0.95, 0.13, 0.05, fl - 0.05, fl + h * 0.5, rock * 0.82, 4, M.PI / 4);
                double cr = fl + h * 0.86;
                o.Lathe(fr, 0, 0, [(w * 1.1, cr), (w * 1.5, cr + 0.16), (w * 1.5, cr + 0.3)], 8, rock * 0.88, turn: M.PI / 8);
                o.Prism(fr, 0, 0, w * 1.5, w * 1.49, cr + 0.3, cr + 0.31, rock * 0.7, 8, M.PI / 8);
                for (var k = 0; k < 8; k++) o.Prism(fr, M.Cos(k * M.PI / 4) * w * 1.3, M.Sin(k * M.PI / 4) * w * 1.3, 0.07, 0.055, cr + 0.3, cr + 0.46, rock, 4, k * M.PI / 4 + M.PI / 4);
                // El fuego de la forja, que se ve de lejos.
                o.Lathe(fr, 0, 0, [(0.07, cr + 0.3), (0.16, cr + 0.42)], 6, Hex(0x3b3a3d));
                glow.Lathe(fr, 0, 0, [(0.12, cr + 0.4), (0.09, cr + 0.52), (0.0, cr + 0.72)], 5, Vector3.Create(1.0, 0.5, 0.16));
                for (var k = 0; k < 4; k++) for (var i = 0; i < 4; i++) Lit(fr, k * M.PI / 2, w * (1.2 - 0.2 * i * 0.25) + 0.012, fl + h * (0.2 + i * 0.16), 0.022, 0.1, Rune, glow);
                tip = cr + 0.3;
                break;
            }
            case FolkCraftKind.Grove:
            {
                // Un árbol hueco: raíces, dos plataformas y copa.
                var bark = sec;
                o.Of = Surf.Bark; o.Lathe(fr, 0, 0, [(w * 1.15, fl - 0.1), (w * 0.82, fl + h * 0.09), (w * 0.62, fl + h * 0.35), (w * 0.56, fl + h * 0.66), (w * 0.85, top)], 9, bark, twist: 0.16);
                for (var k = 0; k < 5; k++)
                {
                    double t = k * M.PI * 0.4 + 0.3;
                    o.Beam(fr, (M.Cos(t) * w * 0.7, M.Sin(t) * w * 0.7, fl + h * 0.1), (M.Cos(t) * w * 1.35, M.Sin(t) * w * 1.35, fl - 0.12), 0.06, bark * 0.9);
                    o.Beam(fr, (M.Cos(t) * w * 0.6, M.Sin(t) * w * 0.6, top - 0.25), (M.Cos(t) * w * 1.5, M.Sin(t) * w * 1.5, top + 0.2), 0.045, bark);
                    Crown(fr, M.Cos(t) * w * 1.3, M.Sin(t) * w * 1.3, top + 0.02, w * 0.85, w * 0.85, w * 0.95, 2, acc * (0.88 + 0.06 * k), o);
                }
                Crown(fr, 0, 0, top + 0.12, w * 1.75, w * 1.75, w * 2.3, 4, acc, o);
                foreach (var (at, r) in new[] { (0.4, 1.3), (0.7, 1.2) })
                {
                    double y = fl + h * at;
                    o.Of = Surf.Wood; o.Lathe(fr, 0, 0, [(w * 0.6, y - 0.12), (w * r, y), (w * r, y + 0.03)], 10, wood);
                    o.Prism(fr, 0, 0, w * r, w * r - 0.001, y + 0.03, y + 0.031, wood * 1.15, 10);
                    for (var k = 0; k < 10; k++)
                    {
                        double t = k * M.PI / 5, t2 = t + M.PI / 5;
                        o.Beam(fr, (M.Cos(t) * w * r * 0.97, M.Sin(t) * w * r * 0.97, y), (M.Cos(t) * w * r * 0.97, M.Sin(t) * w * r * 0.97, y + 0.17), 0.012, wood);
                        o.Beam(fr, (M.Cos(t) * w * r * 0.97, M.Sin(t) * w * r * 0.97, y + 0.16), (M.Cos(t2) * w * r * 0.97, M.Sin(t2) * w * r * 0.97, y + 0.16), 0.01, wood);
                    }
                    for (var k = 0; k < 4; k++) Lit(fr, k * M.PI / 2 + 0.4, w * 0.62, y + 0.24, 0.05, 0.08, Warm, glow);
                }
                // Los peldaños suben en caracol hasta la primera plataforma.
                for (var i = 0; i < 16; i++)
                {
                    double t = i * 0.42, k = i / 16.0;
                    o.Prism(fr, M.Cos(t) * w * (0.98 - 0.22 * k), M.Sin(t) * w * (0.98 - 0.22 * k), 0.085, 0.085, fl + h * 0.4 * k, fl + h * 0.4 * k + 0.03, wood * 1.1, 4, t + M.PI / 4);
                }
                tip = top + w * 2.1;
                break;
            }
            case FolkCraftKind.Shell:
            {
                // El faro: franjas, balcón, lámpara y caracola.
                var lime = Hex(0xeee6d8, tone);
                int n = 6;
                double R(double t) => w * (1.12 - 0.4 * t + 0.1 * t * t);
                o.Of = Surf.Plaster; for (var i = 0; i < n; i++) o.Prism(fr, 0, 0, R((double)i / n), R((i + 1.0) / n), fl + h * 0.84 * i / n, fl + h * 0.84 * (i + 1) / n, i % 2 == 0 ? lime : acc, 14);
                double g = fl + h * 0.84;
                o.Lathe(fr, 0, 0, [(w * 0.8, g - 0.06), (w * 1.2, g + 0.05), (w * 1.2, g + 0.09)], 14, sec * 0.8);
                o.Prism(fr, 0, 0, w * 1.2, w * 1.19, g + 0.09, g + 0.091, sec * 0.7, 14);
                glow.Prism(fr, 0, 0, w * 0.55, w * 0.55, g + 0.12, g + 0.42, Vector3.Create(1.0, 0.86, 0.55), 10);
                for (var k = 0; k < 5; k++) o.Prism(fr, M.Cos(k * M.PI * 0.4) * w * 0.62, M.Sin(k * M.PI * 0.4) * w * 0.62, 0.02, 0.02, g + 0.09, g + 0.44, wood, 4);
                o.Of = Surf.Thatch; o.Lathe(fr, 0, 0, [(w * 0.9, g + 0.42), (w * 0.94, g + 0.52), (w * 0.66, g + 0.68), (w * 0.62, g + 0.72), (w * 0.4, g + 0.86), (w * 0.36, g + 0.9), (w * 0.16, g + 1.02), (0, g + 1.24)], 12, sec, ribs: acc, twist: 0.2);
                for (var k = 0; k < 4; k++) Lit(fr, k * M.PI / 2 + 0.5, R(0.3 + 0.12 * k) + 0.004, fl + h * (0.25 + 0.1 * k), 0.05, 0.08, Warm, glow);
                tip = g + 0.9;
                break;
            }
            case FolkCraftKind.Wing:
            {
                // Aguja clara que se abre en un nido con alas.
                var pale = Mix(sec, wall, 0.15);
                o.Of = Surf.Plaster; o.Lathe(fr, 0, 0, [(w * 1.05, fl), (w * 0.68, fl + h * 0.18), (w * 0.5, fl + h * 0.6), (w * 0.62, fl + h * 0.78), (w * 1.12, fl + h * 0.9), (w * 1.12, fl + h * 0.94)], 10, pale);
                o.Prism(fr, 0, 0, w * 1.12, w * 1.1, fl + h * 0.94, fl + h * 0.941, pale * 0.8, 10);
                foreach (var t in new[] { 0.3, 0.55 }) o.Prism(fr, 0, 0, w * 0.68, w * 0.64, fl + h * t, fl + h * t + 0.05, acc * 0.8, 10);
                double g = fl + h * 0.94;
                for (var k = 0; k < 6; k++) { double t = k * M.PI / 3; o.Prism(fr, M.Cos(t) * w * 0.8, M.Sin(t) * w * 0.8, 0.028, 0.022, g, g + 0.42, pale, 5); }
                glow.Lathe(fr, 0, 0, [(0.0, g + 0.06), (0.09, g + 0.16), (0.0, g + 0.28)], 6, Vector3.Create(0.75, 0.9, 1.0));
                o.Of = Surf.Thatch; o.Lathe(fr, 0, 0, [(w * 1.15, g + 0.4), (w * 0.42, g + 0.74), (w * 0.12, g + 1.35), (0, g + 1.75)], 10, Mix(acc, roof, 0.2));
                // Las plumas del techo, en dos coronas.
                for (var ring = 0; ring < 2; ring++)
                    for (var k = 0; k < 8; k++)
                    {
                        double t = (k + ring * 0.5) * M.PI / 4, len = ring == 0 ? 1.15 : 0.8, y = g + 0.42 + ring * 0.2, r = w * (1.0 - ring * 0.45);
                        o.Blade(fr, t, r, y, len * w * 1.25, 0.45, 0.13, Mix(acc, sec, ring * 0.5 + k % 2 * 0.2));
                    }
                for (var k = 0; k < 4; k++) Lit(fr, k * M.PI / 2 + 0.3, w * 0.56, fl + h * (0.42 + k * 0.05), 0.035, 0.12, Warm, glow);
                tip = g + 1.4;
                break;
            }
            case FolkCraftKind.Mushroom:
            {
                o.Of = Surf.Plaster; o.Lathe(fr, 0, 0, [(w * 1.15, fl - 0.05), (w * 0.72, fl + h * 0.2), (w * 0.55, fl + h * 0.6), (w * 0.62, top)], 11, sec);
                Cap(fr, 0, 0, top - 0.05, w * 2.1, w * 1.5, acc, sec, o);
                foreach (var (t, at, r) in new[] { (0.6, 0.35, 0.95), (2.9, 0.52, 0.8), (4.7, 0.68, 0.7) })
                {
                    double x = M.Cos(t) * w * 0.85, y = M.Sin(t) * w * 0.85, z = fl + h * at;
                    o.Beam(fr, (M.Cos(t) * w * 0.4, M.Sin(t) * w * 0.4, z - 0.2), (x, y, z), 0.05, sec * 0.9);
                    Cap(fr, x, y, z, w * r, w * r * 0.6, acc * 0.9, sec, o);
                }
                for (var k = 0; k < 6; k++) Lit(fr, k * 1.7, w * 0.64, fl + h * (0.3 + k * 0.1), 0.05, 0.06, Warm, glow);
                tip = top + w * 1.4;
                break;
            }
            case FolkCraftKind.Horn:
            {
                o.Of = Surf.Stone; o.Prism(fr, 0, 0, w * 1.25, w * 0.85, fl, top, Mix(wall, sec, 0.35), 6);
                for (var i = 1; i < 4; i++) o.Prism(fr, 0, 0, w * (1.27 - 0.1 * i), w * (1.25 - 0.1 * i), fl + h * i / 4 - 0.05, fl + h * i / 4 + 0.05, acc, 6);
                o.Of = Surf.Thatch; o.Lathe(fr, 0, 0, [(w * 0.85, top), (w * 1.2, top + 0.1), (w * 0.5, top + 0.36), (0, top + 0.75)], 6, Mix(roof, acc, 0.4));
                for (var k = 0; k < 6; k++) { double t = (k + 0.5) * M.PI / 3; Horn(fr, M.Cos(t) * w * 1.0, M.Sin(t) * w * 1.0, top - 0.25, M.Cos(t), M.Sin(t), 1.0, 0.07, sec, o); }
                for (var k = 0; k < 6; k++) Lit(fr, k * M.PI / 3 + M.PI / 6, w * 0.8, top - 0.3, 0.05, 0.1, Warm, glow);
                tip = top + 0.6;
                break;
            }
            case FolkCraftKind.Hide:
            {
                // Andamio de postes con una tienda arriba.
                foreach (var (x, y) in Corners)
                {
                    o.Beam(fr, (x * w * 1.0, y * w * 1.0, fl - 0.1), (x * w * 0.75, y * w * 0.75, top), 0.045, wood);
                    for (var i = 0; i < 3; i++)
                    {
                        double y0 = fl + h * i / 3, y1 = fl + h * (i + 1) / 3, r0 = w * (1 - 0.083 * i), r1 = w * (1 - 0.083 * (i + 1));
                        var (nx, ny) = (-y, x);
                        o.Beam(fr, (x * r0, y * r0, y0), (nx * r1, ny * r1, y1), 0.02, wood * 0.85);
                    }
                }
                o.Of = Surf.Wood; o.Box(fr, 0, 0, w * 1.05, w * 1.05, top, top + 0.05, wood);
                o.Of = Surf.Cloth; o.Lathe(fr, 0, 0, [(w * 1.0, top + 0.05), (w * 1.02, top + 0.35), (w * 0.5, top + 0.75), (0.05, top + 1.05)], 10, sec, ribs: sec * 0.7);
                o.Prism(fr, 0, 0, w * 1.05, w * 1.05, top + 0.22, top + 0.31, acc, 10);
                for (var k = 0; k < 4; k++) Lit(fr, k * M.PI / 2 + M.PI / 10, w * 1.0, top + 0.16, 0.05, 0.05, Warm, glow);
                tip = top + 0.9;
                break;
            }
            default:
            {
                // Campanario: piedra, entramado que sobresale y campana.
                double s1 = fl + h * 0.42;
                for (var i = 0; i < 4; i++) o.Box(fr, 0, 0, w * (0.98 - i * 0.02), w * (0.98 - i * 0.02), fl + (s1 - fl) * i / 4, fl + (s1 - fl) * (i + 1) / 4, stone * (i % 2 == 0 ? 0.95 : 1.08));
                double s2 = fl + h * 0.82, r = w * 1.06;
                o.Of = Surf.Wood; o.Box(fr, 0, 0, r + 0.02, r + 0.02, s1, s1 + 0.06, wood);
                o.Of = Surf.Plaster; o.Box(fr, 0, 0, r - 0.012, r - 0.012, s1 + 0.06, s2, Mix(Hex(0xe8dcc0, tone), wall, 0.35));
                Frames(fr, r, r, s1 + 0.06, s2, wood, o);
                o.Of = Surf.Wood; o.Box(fr, 0, 0, r + 0.03, r + 0.03, s2, s2 + 0.05, wood);
                foreach (var (x, y) in Corners) o.Beam(fr, (x * r * 0.88, y * r * 0.88, s2), (x * r * 0.88, y * r * 0.88, top), 0.035, wood);
                o.Of = Surf.Plain; o.Lathe(fr, 0, 0, [(0.13, top - 0.34), (0.1, top - 0.28), (0.08, top - 0.14), (0.0, top - 0.08)], 8, Hex(0xc9963c));
                var straw = Mix(Hex(0xc9a052, tone), roof, 0.5);
                o.Of = Surf.Thatch;
                o.Lathe(fr, 0, 0, [(w * 1.85, top - 0.06), (w * 1.1, top + 0.22), (w * 0.5, top + 0.7), (0, top + 1.25)], 4, straw, turn: M.PI / 4);
                for (var k = 0; k < 4; k++) Lit(fr, k * M.PI / 2, r + 0.006, (s1 + s2) / 2, 0.06, 0.08, Warm, glow);
                tip = top + 1.1;
                break;
            }
        }
        if (Craft.Kind != FolkCraftKind.Rock) Banner(fr, 0, 0, tip - 0.1, 0.75, Hex(b.Color == 0 ? c.Cloth[0] : b.Color), acc, wood, o);
        // Sin puerta: es de vigía, no se entra, y una pintada decía lo contrario.
    }

    // ── Partes ──────────────────────────────────────────────────────────

    static readonly (double X, double Y)[] Corners = [(1, 1), (-1, 1), (-1, -1), (1, -1)];
    static readonly double[] Sides = [1, -1];
    static readonly DartList<double> Warm = DartList<double>.Unmodifiable(new double[] { 1.0, 0.78, 0.42 });
    static readonly DartList<double> Rune = DartList<double>.Unmodifiable(new double[] { 0.35, 0.85, 0.9 });

    /// <summary>Puerta con jambas y dintel (o arco) que sobresalen del muro.</summary>
    static void Door(Frame fr, double at, double w, double fl, double h, VillageMeshBuilderBuilder o, Vector3 leaf, Vector3 frame, bool square)
    {
        o.Of = Surf.Wood;
        o.Box(fr, at, 0, 0.012, w, fl, fl + h * (square ? 1 : 0.8), leaf);
        foreach (var s in Sides) o.Box(fr, at + 0.008, s * (w + 0.014), 0.022, 0.016, fl, fl + h * (square ? 1 : 0.8), frame);
        if (square) { o.Box(fr, at + 0.012, 0, 0.028, w + 0.045, fl + h, fl + h + 0.035, frame); return; }
        const int n = 5;
        for (var i = 0; i < n; i++)
        {
            double a0 = M.PI * i / n, a1 = M.PI * (i + 1) / n, y = fl + h * 0.8, r = w + 0.014, k = h * 0.24;
            o.Beam(fr, (at + 0.008, M.Cos(a0) * r, y + M.Sin(a0) * k), (at + 0.008, M.Cos(a1) * r, y + M.Sin(a1) * k), 0.018, frame);
            o.Tri(fr, (at + 0.012, 0, y), (at + 0.012, M.Cos(a0) * w, y + M.Sin(a0) * k), (at + 0.012, M.Cos(a1) * w, y + M.Sin(a1) * k), fr.F, leaf);
        }
        o.Box(fr, at + 0.026, w * 0.6, 0.006, 0.01, fl + h * 0.4, fl + h * 0.44, Vector3.Create(0.7, 0.5, 0.2));
    }

    /// <summary>Entramado de vigas en las cuatro caras.</summary>
    static void Frames(Frame fr, double hd, double hw, double h0, double h1, Vector3 wood, VillageMeshBuilderBuilder o)
    {
        o.Of = Surf.Wood;
        const double t = 0.018;
        foreach (var (x, y) in Corners) o.Box(fr, x * (hd - 0.01), y * (hw - 0.01), t * 1.4, t * 1.4, h0, h1, wood);
        double mid = h0 + (h1 - h0) * 0.24;
        foreach (var s in Sides)
        {
            o.Box(fr, 0, s * (hw - 0.004), hd, t * 0.7, mid - t, mid + t, wood);
            o.Box(fr, 0, s * (hw - 0.004), hd, t * 0.8, h1 - 0.03, h1, wood);
            o.Box(fr, s * (hd - 0.004), 0, t * 0.8, hw, h1 - 0.03, h1, wood);
            foreach (var k in Sides)
            {
                o.Beam(fr, (k * hd * 0.96, s * (hw - 0.002), mid), (k * hd * 0.45, s * (hw - 0.002), h1), t * 0.7, wood);
                o.Beam(fr, (s * (hd - 0.002), k * hw * 0.96, h0), (s * (hd - 0.002), k * hw * 0.5, h1), t * 0.7, wood);
            }
        }
    }

    /// <summary>Copa en capas: cada una más chica y girada, con borde dentado.</summary>
    static void Crown(Frame fr, double a, double b, double y, double ra, double rb, double rise, int layers, Vector3 col, VillageMeshBuilderBuilder o)
    {
        for (var i = 0; i < layers; i++)
        {
            double k = 1 - i * 0.8 / layers, h0 = y + rise * i / layers * 0.72, h1 = h0 + rise * (0.9 / layers + 0.1);
            o.Leaves(fr, a, b, ra * k, rb * k, h0, h1, 9, i * 0.35, col * (0.78 + 0.34 * i / layers));
        }
    }

    /// <summary>Sombrero de hongo con láminas por debajo y lunares.</summary>
    static void Cap(Frame fr, double a, double b, double y, double r, double rise, Vector3 col, Vector3 spots, VillageMeshBuilderBuilder o)
    {
        o.Of = Surf.Plaster;
        o.Lathe(fr, a, b, [(r * 0.3, y + 0.03), (r, y - 0.02), (r * 0.97, y + rise * 0.24), (r * 0.76, y + rise * 0.62), (r * 0.4, y + rise * 0.9), (0, y + rise)], 13, col, under: spots * 0.75);
        for (var k = 0; k < 7; k++)
        {
            double t = k * 2.4, q = 0.45 + k % 3 * 0.17, h = rise * M.Sqrt(M.Max(0, 1 - q * q)) * 0.98;
            o.Prism(fr, a + M.Cos(t) * r * q, b + M.Sin(t) * r * q, r * 0.09, r * 0.05, y + h - r * 0.06, y + h + r * 0.03, spots, 6);
        }
    }

    /// <summary>Cuerno: tramos que se curvan hacia afuera y vuelven.</summary>
    static void Horn(Frame fr, double a, double b, double y, double da, double db, double len, double r, Vector3 col, VillageMeshBuilderBuilder o)
    {
        const int n = 6;
        (double, double, double) P(double t) { var q = 0.2 * len * M.Sin(t * 2.5); return (a + da * q, b + db * q, y + len * t); }
        for (var i = 0; i < n; i++) o.Beam(fr, P((double)i / n), P((i + 1.0) / n), r * (1 - i * 0.9 / n), col * (0.85 + 0.05 * i), r * (1 - (i + 1) * 0.9 / n));
    }

    static void Banner(Frame fr, double a, double b, double y, double tall, Vector3 cloth, Vector3 edge, Vector3 wood, VillageMeshBuilderBuilder o)
    {
        o.Of = Surf.Cloth;
        o.Beam(fr, (a, b, y), (a, b, y + tall), 0.014, wood);
        o.Beam(fr, (a, b - 0.13, y + tall - 0.05), (a, b + 0.13, y + tall - 0.05), 0.009, wood);
        double w = 0.11, t = y + tall - 0.055;
        o.Box(fr, a + 0.016, b, 0.004, w, t - 0.26, t, cloth);
        o.Box(fr, a + 0.016, b, 0.006, w, t - 0.05, t - 0.025, edge);
        foreach (var s in Sides) foreach (var f in Sides) o.Tri(fr, (a + 0.016, b + s * w, t - 0.26), (a + 0.016, b, t - 0.26), (a + 0.016, b + s * w * 0.75, t - 0.36), fr.F * f, cloth);
    }

    static void Lamp(Frame fr, double a, double b, double y, double tall, Vector3 wood, VillageMeshBuilderBuilder o, VillageMeshBuilderBuilder glow)
    {
        o.Of = Surf.Wood;
        o.Beam(fr, (a, b, y - 0.15), (a, b, y + tall), 0.016, wood);
        o.Beam(fr, (a, b, y + tall - 0.03), (a + 0.09, b, y + tall - 0.03), 0.01, wood);
        glow.Prism(fr, a + 0.08, b, 0.025, 0.025, y + tall - 0.13, y + tall - 0.06, Vector3.Create(1.0, 0.78, 0.42), 6);
        o.Prism(fr, a + 0.08, b, 0.045, 0.01, y + tall - 0.06, y + tall - 0.03, wood, 6);
    }

    /// <summary>El puesto: toldo a rayas, mesa y cestas con lo que se trueca.</summary>
    static void Stall(Frame fr, Domain.Building b, Culture c, double hd, double hw, double fl, double h, VillageMeshBuilderBuilder o, Vector3 wood)
    {
        Vector3 cloth = Hex(b.Color == 0 ? c.Cloth[0] : b.Color), light = Hex(0xf0e6d0);
        double a0 = hd + 0.02, a1 = hd + 0.42, y0 = fl + h * 0.92, y1 = fl + h * 0.66;
        const int n = 8;
        for (var side = 0; side < 2; side++)
        {
            // A los lados de la puerta, que queda libre.
            double s = side == 0 ? 1 : -1, w0 = 0.16, w1 = hw + 0.04;
            for (var i = 0; i < n / 2; i++)
            {
                double b0 = s * (w0 + (w1 - w0) * i / (n / 2)), b1 = s * (w0 + (w1 - w0) * (i + 1) / (n / 2));
                var col = i % 2 == 0 ? cloth : light;
                o.Of = Surf.Cloth;
                o.Quad4(fr, (a0, b0, y0), (a0, b1, y0), (a1, b1, y1), (a1, b0, y1), fr.Up, col);
                o.Quad4(fr, (a0, b0, y0 - 0.005), (a0, b1, y0 - 0.005), (a1, b1, y1 - 0.005), (a1, b0, y1 - 0.005), -fr.Up, col * 0.7);
                foreach (var f in Sides) o.Tri(fr, (a1, b0, y1), (a1, b1, y1), (a1, (b0 + b1) / 2, y1 - 0.06), fr.F * f, col);
            }
            foreach (var y in new[] { w0, w1 - 0.01 }) o.Beam(fr, (a1 - 0.02, s * y, fl - 0.2), (a1 - 0.02, s * y, y1 + 0.01), 0.012, wood);
            o.Of = Surf.Wood;
            double m = s * (w0 + w1) / 2, half = (w1 - w0) / 2 - 0.02;
            o.Box(fr, hd + 0.24, m, 0.09, half, fl + 0.12, fl + 0.145, wood * 1.2);
            foreach (var y in Sides) o.Box(fr, hd + 0.24, m + y * (half - 0.02), 0.07, 0.012, fl - 0.2, fl + 0.12, wood);
            long[] goods = [0xc8452f, 0xe0a73a, 0x6f9a3c, 0x8a5fa0];
            for (var i = 0; i < 3; i++)
            {
                o.Of = Surf.Plain;
                double y = m + (i - 1) * half * 0.62;
                o.Lathe(fr, hd + 0.24, y, [(0.035, fl + 0.145), (0.05, fl + 0.185)], 7, Hex(0xb08a50));
                o.Lathe(fr, hd + 0.24, y, [(0.044, fl + 0.18), (0.03, fl + 0.205), (0, fl + 0.215)], 6, Hex(goods[(i + side * 2) % 4]));
            }
        }
    }

    static void Lit(Frame fr, double t, double r, double y, double w, double h, DartList<double> rgb, VillageMeshBuilderBuilder glow)
    {
        var n = fr.F * M.Cos(t) + fr.S * M.Sin(t);
        (double, double, double) P(double s, double k) => (M.Cos(t) * r - M.Sin(t) * s * w, M.Sin(t) * r + M.Cos(t) * s * w, y + k * h);
        glow.Quad4(fr, P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), n, Vector3.Create(rgb[0], rgb[1], rgb[2]));
    }
}

public partial class VillageMeshBuilderBuilder
{
    static Vector3 At(Frame fr, (double A, double B, double H) p) => fr.P(p.A, p.B, p.H);

    public void Tri(Frame fr, (double, double, double) a, (double, double, double) b, (double, double, double) c, Vector3 n, Vector3 col) =>
        Face(DartList<Vector3>.Of(new[] { At(fr, a), At(fr, b), At(fr, c) }), n, col);

    public void Quad4(Frame fr, (double, double, double) a, (double, double, double) b, (double, double, double) c, (double, double, double) d, Vector3 n, Vector3 col) =>
        Face(DartList<Vector3>.Of(new[] { At(fr, a), At(fr, b), At(fr, c), At(fr, d) }), n, col);

    /// <summary>Tronco de [sides] lados con tapa.</summary>
    public void Prism(Frame fr, double a, double b, double r0, double r1, double h0, double h1, Vector3 col, int sides, double turn = 0)
    {
        Lathe(fr, a, b, [(r0, h0), (r1, h1)], sides, col, turn: turn);
        var top = new Vector3[sides];
        for (var k = 0; k < sides; k++) { double t = turn + k * M.PI * 2 / sides; top[k] = fr.P(a + M.Cos(t) * r1, b + M.Sin(t) * r1, h1); }
        Face(DartList<Vector3>.Of(top), fr.Up, col);
    }

    /// <summary>
    /// Un perfil (radio, altura) girado. Cada paño varía un poco de tono, como
    /// la piedra y las tejas; con [ribs], uno de cada dos lleva otro color.
    /// </summary>
    public void Lathe(Frame fr, double a, double b, (double R, double H)[] prof, int sides, Vector3 col, double turn = 0, double twist = 0, Vector3 ribs = null, Vector3 under = null) =>
        Spin(fr, a, b, 1, 1, prof, sides, col, turn, twist, ribs, under);

    /// <summary>Lo mismo, estirado en óvalo: los radios son parte de [ra] y [rb].</summary>
    public void Oval(Frame fr, (double R, double H)[] prof, double ra, double rb, int sides, Vector3 col, Vector3 ribs = null) =>
        Spin(fr, 0, 0, ra, rb, prof, sides, col, 0, 0, ribs, null);

    void Spin(Frame fr, double a, double b, double ra, double rb, (double R, double H)[] prof, int sides, Vector3 col, double turn, double twist, Vector3 ribs, Vector3 under)
    {
        double size = M.Max(ra, rb);
        for (var i = 0; i + 1 < prof.Length; i++)
            for (var k = 0; k < sides; k++)
            {
                double s = M.PI * 2 / sides, t0 = turn + twist * i + k * s, t1 = t0 + s, u0 = t0 + twist, u1 = t1 + twist, mid = t0 + s / 2 + twist / 2;
                var (r0, h0) = prof[i]; var (r1, h1) = prof[i + 1];
                (double, double, double) P(double t, double r, double h) => (a + M.Cos(t) * r * ra, b + M.Sin(t) * r * rb, h);
                var n = (fr.F * (M.Cos(mid) / ra) + fr.S * (M.Sin(mid) / rb)) * ((h1 - h0) * size) + fr.Up * ((r0 - r1) * size);
                var c = ribs is not null && k % 2 == 1 ? ribs : col;
                if (under is not null && i == 0) c = under;
                c = c * (0.95 + 0.1 * ((i * 7 + k * 5) % 6) / 5.0);
                if (r1 * size < 1e-4) Tri(fr, P(t0, r0, h0), P(t1, r0, h0), P(u0, 0, h1), n, c);
                else if (r0 * size < 1e-4) Tri(fr, P(t0, 0, h0), P(u1, r1, h1), P(u0, r1, h1), n, c);
                else if (twist == 0) Quad4(fr, P(t0, r0, h0), P(t1, r0, h0), P(u1, r1, h1), P(u0, r1, h1), n, c);
                else { Tri(fr, P(t0, r0, h0), P(t1, r0, h0), P(u1, r1, h1), n, c); Tri(fr, P(t0, r0, h0), P(u1, r1, h1), P(u0, r1, h1), n, c); }
            }
    }

    /// <summary>Viga de cuatro caras entre dos puntos.</summary>
    public void Beam(Frame fr, (double A, double B, double H) p, (double A, double B, double H) q, double r, Vector3 col, double r1 = -1)
    {
        if (r1 < 0) r1 = r;
        Vector3 a = At(fr, p), b = At(fr, q), d = b - a;
        if (d.Length2 < 1e-12) return;
        var was = Of;
        if (Of != Surf.Plain) Of = Surf.Wood;
        d.Normalize();
        var x = M.Abs(d.Dot(fr.Up)) > 0.9 ? d.Cross(fr.F) : d.Cross(fr.Up);
        x.Normalize();
        var y = d.Cross(x);
        double k0 = r * fr.K, k1 = r1 * fr.K;
        Vector3[] o = [x, y, -x, -y];
        for (var i = 0; i < 4; i++)
        {
            Vector3 u = o[i], v = o[(i + 1) % 4];
            Face(DartList<Vector3>.Of(new[] { a + (u + v) * (k0 * 0.8), a + (u - v) * (k0 * 0.8), b + (u - v) * (k1 * 0.8), b + (u + v) * (k1 * 0.8) }), u, col);
        }
        Face(DartList<Vector3>.Of(new[] { b + (x + y) * (k1 * 0.8), b + (y - x) * (k1 * 0.8), b - (x + y) * (k1 * 0.8), b + (x - y) * (k1 * 0.8) }), d, col);
        Face(DartList<Vector3>.Of(new[] { a + (x + y) * (k0 * 0.8), a + (y - x) * (k0 * 0.8), a - (x + y) * (k0 * 0.8), a + (x - y) * (k0 * 0.8) }), -d, col);
        Of = was;
    }

    /// <summary>Una capa de hojas: gajos que caen y terminan en punta.</summary>
    public void Leaves(Frame fr, double a, double b, double ra, double rb, double h0, double h1, int n, double turn, Vector3 col)
    {
        if (Of != Surf.Plain) Of = Surf.Leaf;
        for (var k = 0; k < n; k++)
        {
            double s = M.PI * 2 / n, t = turn + k * s, drop = (h1 - h0) * 0.22, wob = 0.93 + 0.14 * (k * 5 % 7) / 6.0;
            (double, double, double) P(double u, double r, double h) => (a + M.Cos(u) * r * ra, b + M.Sin(u) * r * rb, h);
            var outw = fr.F * M.Cos(t) + fr.S * M.Sin(t);
            var c = col * (0.9 + 0.2 * (k * 3 % 5) / 4.0);
            (double, double, double) top = (a, b, h1), l = P(t - s / 2, 0.62, h0 + (h1 - h0) * 0.52), r = P(t + s / 2, 0.62, h0 + (h1 - h0) * 0.52), le = P(t - s / 2, 0.9, h0 + drop), re = P(t + s / 2, 0.9, h0 + drop), tip = P(t, 1.06 * wob, h0 - drop), rib = P(t, 0.7, h0 + (h1 - h0) * 0.6);
            Tri(fr, top, l, rib, outw + fr.Up, c * 1.06); Tri(fr, top, rib, r, outw + fr.Up, c);
            Quad4(fr, l, le, tip, rib, outw + fr.Up * 0.5, c); Quad4(fr, rib, tip, re, r, outw + fr.Up * 0.5, c * 0.92);
            Tri(fr, le, re, tip, -fr.Up, col * 0.5); Tri(fr, le, re, (a, b, h0 + drop * 1.6), -fr.Up, col * 0.45);
        }
    }

    /// <summary>Una teja larga de la cumbrera al alero, curva y en punta.</summary>
    public void Feather(Frame fr, double s, double y0, double y1, double reach, double eave, double rise, Vector3 col)
    {
        if (Of != Surf.Plain) Of = Surf.Feather;
        double m = (y0 + y1) / 2;
        (double A, double H) C(double t) => (s * reach * t, eave + rise * M.Pow(1 - t, 1.5));
        for (var i = 0; i < 3; i++)
        {
            var (a0, h0) = C(i / 3.0); var (a1, h1) = C((i + 1) / 3.0);
            var n = fr.F * s + fr.Up * 0.6;
            foreach (var (n2, k) in new[] { (n, 1.0), (-n, 0.6) })
            {
                Quad4(fr, (a0, y0, h0), (a0, m, h0 + 0.02), (a1, m, h1 + 0.02), (a1, y0, h1), n2, col * (k * (0.9 + 0.08 * i)));
                Quad4(fr, (a0, y1, h0), (a0, m, h0 + 0.02), (a1, m, h1 + 0.02), (a1, y1, h1), n2, col * (k * (0.97 + 0.08 * i)));
                if (i == 2) Tri(fr, (a1, y0, h1), (a1, y1, h1), (a1 + s * 0.09, m, h1 - 0.03), n2, col * k);
            }
        }
    }

    /// <summary>Una pluma suelta que sale hacia [t] y sube.</summary>
    public void Blade(Frame fr, double t, double r, double y, double len, double lift, double w, Vector3 col)
    {
        if (Of != Surf.Plain) Of = Surf.Feather;
        (double, double, double) P(double q, double s) => (M.Cos(t) * (r + len * q * 0.8) - M.Sin(t) * s, M.Sin(t) * (r + len * q * 0.8) + M.Cos(t) * s, y + lift * q * q);
        foreach (var f in new[] { 1.0, -1.0 })
        {
            var n = (fr.Up * 1.2 - (fr.F * M.Cos(t) + fr.S * M.Sin(t)) * 0.4) * f;
            var c = col * (f > 0 ? 1 : 0.65);
            Tri(fr, P(0, 0), P(0.45, w), P(0.45, -w), n, c);
            Quad4(fr, P(0.45, -w), P(0.45, w), P(0.8, w * 0.7), P(0.8, -w * 0.7), n, c);
            Tri(fr, P(0.8, w * 0.7), P(0.8, -w * 0.7), P(1.05, 0), n, c);
        }
    }
}
