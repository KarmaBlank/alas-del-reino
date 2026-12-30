// Traducido de features/villages/data/village_mesh_builder.dart.
#nullable disable
namespace Worldloom.Features.Villages.Data;
using Building = global::Worldloom.Features.Villages.Domain.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Una malla en arreglos planos (cruza isolates sin copias de objetos).</summary>
public partial class VillageMesh
{
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;

    public VillageMesh(float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
    }

    public long VertexCount
    {
        get => D.DivInt(Positions.Length, 3);
    }

    public long TriangleCount
    {
        get => D.DivInt(Indices.Length, 3);
    }
}

/// <summary>
/// Las dos mallas de una aldea (`aldeas_y_liga.md` §10): todo lo sólido
/// fusionado (material del terreno, facetado) y las ventanas que brillan
/// de noche.
/// </summary>
public partial class VillageMeshes
{
    public readonly VillageMesh Solid;
    public readonly VillageMesh Windows;

    public VillageMeshes(VillageMesh solid, VillageMesh windows)
    {
        this.Solid = solid;
        this.Windows = windows;
    }
}

/// <summary>
/// Arma las casas de una aldea: zócalo, paredes, techo de su cultura,
/// puerta, ventanas, toldos, estandartes, la pieza de la plaza y el
/// estadio. Corre en un isolate.
/// </summary>
public partial class VillageMeshBuilder
{
    // ---------------------------------------------------------------------
    public static readonly DartSet<string> _windowPieces = DartSet<string>.Of(new string[] { Pieces.Ventana, Pieces.VentanaLadrillo, Pieces.VentanaSillar, Pieces.VentanaRedonda });
    public readonly double PlanetRadius;

    public VillageMeshBuilder(double planetRadius)
    {
        this.PlanetRadius = planetRadius;
    }

    public VillageMeshes Build(Village v)
    {
        return ((VillageMeshes)(object)BuildParts(v, maxVertices: D.Shl(1L, 30)).First);
    }

    /// <summary>
    /// Lo mismo en trozos de ≤ ~[maxVertices] vértices sólidos (edificios
    /// enteros, en el orden del plan): el controlador sube uno por cuadro
    /// para que llegar a una ciudad no dé un tirón (§14.6).
    /// </summary>
    public DartList<VillageMeshes> BuildParts(Village v, long maxVertices = 4000)
    {
        var culture = Culture.Of(v.Culture);
        DartList<VillageMeshes> parts = new DartList<VillageMeshes>();
        var solid = new VillageMeshBuilderBuilder();
        var glow = new VillageMeshBuilderBuilder();
        void cut()
        {
            parts.Add(new VillageMeshes(solid.Finish(), glow.Finish()));
            solid = new VillageMeshBuilderBuilder();
            glow = new VillageMeshBuilderBuilder();
        }
        var rng = new DartRandom(v.Id * 7717 + 3);
        var (e1, e2) = v.Basis;
        // Las medidas de detalle están pensadas para escala 1: cada edificio se
        // arma «chico» y su marco lo agranda × k desde su piso (§14.10).
        double k = v.Scale;
        _streets(v, culture, solid);
        // Las casas de piezas las dibuja la capa de construcción (§16.7);
        // aquí, solo el brillo de sus ventanas.
        var pieceBuilt = D.Build(new DartSet<long>(), l1_ =>
        {
            foreach (var p in v.Plans)
            {
                if (p.Building >= 0)
                {
                    l1_.Add(p.Building);
                }
            }
        });
        foreach (var it2_ in v.Buildings.Indexed)
        {
            long index = it2_.Item1;
            var world = it2_.Item2;
            if (pieceBuilt.Contains(index))
            {
                continue;
            }
            if (solid._count >= maxVertices)
            {
                cut();
            }
            var up = v.At(world.U, world.V, PlanetRadius);
            var origin = up * PlanetRadius;
            var f = (e1 * System.Math.Cos(world.Yaw)) + (e2 * System.Math.Sin(world.Yaw));
            var o3_ = (f - (up * f.Dot(up)));
            o3_.Normalize();
            f = o3_;
            var s = up.Cross(f);
            s.Normalize();
            var frame = new Frame(origin, f, s, up, k: k, h0: world.Floor);
            var b = world.ScaledDown(k);
            double tone = 0.92 + rng.NextDouble() * 0.12;
            switch (b.Kind)
            {
                case var c4_ when c4_ == BuildingKind.Wall:
                    _wall(frame, b, culture, tone, solid);
                    break;
                case var c5_ when c5_ == BuildingKind.Garden:
                    _garden(frame, b, solid, rng);
                    break;
                case var c6_ when c6_ == BuildingKind.Stadium:
                    _stadium(frame, b, culture, solid);
                    break;
                case var c7_ when c7_ == BuildingKind.Tower:
                    _tower(frame, b, culture, tone, solid, glow, broken: v.Kind == VillageKind.Ruin);
                    break;
                case var c8_ when c8_ == BuildingKind.Ruin:
                    _ruinWalls(frame, b, culture, tone, solid, rng);
                    break;
                case var c9_ when c9_ == BuildingKind.Stele:
                    _stele(frame, b, solid);
                    break;
                default:
                    _house(frame, b, culture, tone, solid, glow, rng);
                    break;
            }
        }
        foreach (var plan in v.Plans)
        {
            if (plan.House is not null)
            {
                _planWindows(v, plan, glow);
            }
        }
        if ((v.Kind != VillageKind.Camp) && (v.Kind != VillageKind.Ruin) && (!v.WellPlaza))
        {
            var up = v.Direction;
            var f = e1 - (up * e1.Dot(up));
            f.Normalize();
            var s = up.Cross(f);
            s.Normalize();
            _plaza(new Frame(up * PlanetRadius, f, s, up, k: k, h0: v.Ground), v.Ground, culture, solid);
        }
        cut();
        return parts;
    }

    /// <summary>
    /// El brillo cálido detrás de cada ventana de una casa de piezas
    /// (§16.5): un cuadro apenas adentro de la pared, mirando afuera.
    /// </summary>
    public void _planWindows(Village v, FolkPlan plan, VillageMeshBuilderBuilder glow)
    {
        var f = plan.Frame(v, PlanetRadius);
        const double inset = 0.07;
        const double hw = 0.15;
        const double hh = 0.14;
        const double mid = 0.43;
        var warm = Vector3.Create(1.0, 0.78, 0.42);
        foreach ((double H, string Type, double X, double Yaw, double Z) p in plan.Pieces)
        {
            if (!_windowPieces.Contains(p.Type))
            {
                continue;
            }
            // Corre a lo largo de x (giro 0 o π) o de z.
            bool along = System.Math.Abs(System.Math.Cos(p.Yaw)) > 0.5;
            double nx = along ? 0.0 : D.Sign(p.X);
            double nz = along ? D.Sign(p.Z) : 0.0;
            double cx = p.X - nx * inset;
            double cz = p.Z - nz * inset;
            double cy = p.H + mid;
            double tx = along ? 1.0 : 0.0;
            double tz = along ? 0.0 : 1.0;
            Vector3 at(double a, double b)
            {
                return f.ToWorld(cx + tx * a, cz + tz * a, cy + b);
            }
            glow.Face(DartList<Vector3>.Of(new Vector3[] { at(-hw, -hh), at(hw, -hh), at(hw, hh), at(-hw, hh) }), (f.East * nx) + (f.North * nz), warm);
        }
    }

    /// <summary>
    /// Escalones de piedra delante de la puerta cuando el suelo de enfrente
    /// queda más abajo que el piso (§14.11): uno cada ≤ 0,06 (en medidas
    /// de modelo; × k en el mundo, ~0,15 u), hasta 8.
    /// </summary>
    public void _steps(Frame fr, Building b, double from, double floor, Vector3 stone, VillageMeshBuilderBuilder @out)
    {
        double drop = floor - b.Door;
        if (drop < 0.05)
        {
            return;
        }
        long n = System.Math.Min(8L, D.Ceil((drop / 0.06)));
        double rise = drop / (n + 1);
        const double run = 0.05;
        const double half = 0.075;
        double bottom = b.Door - 0.06;
        for (long i = 0; i < n; i++)
        {
            double a0 = from + i * run;
            @out.Box(fr, a0 + (run / 2L), 0.0, run / 2L, half, bottom, floor - (i + 1) * rise, stone);
        }
    }

    public void _house(Frame fr, Building b, Culture c, double tone, VillageMeshBuilderBuilder @out, VillageMeshBuilderBuilder glow, DartRandom rng)
    {
        var wall = VillageMeshBuilderLib._rgb(c.Wall, tone);
        var roof = VillageMeshBuilderLib._rgb(c.Roof, tone);
        var trim = VillageMeshBuilderLib._rgb(c.Trim, tone);
        // Zócalo de piedra (§14.11): gris piedra, apenas del tono de la pared,
        // con una hilada de remate más oscura bajo el piso.
        var plinth = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(0x8f8a80L, tone), wall, 0.12);
        var course = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(0x6c675fL, tone), plinth, 0.3);
        bool big = b.Kind == BuildingKind.MasterHall;
        double hd = b.Depth / 2L;
        double hw = b.Width / 2L;
        double floor = b.Floor;
        if (c.RoofStyle == RoofStyle.Stilts)
        {
            // Palafito: pilotes y el piso más arriba.
            floor += 0.22;
            foreach (var it10_ in DartList<(long, long)>.Of(new (long, long)[] { (-1L, -1L), (1L, -1L), (1L, 1L), (-1L, 1L) }))
            {
                long a = it10_.Item1;
                long w = it10_.Item2;
                @out.Box(fr, a * (hd - 0.04), w * (hw - 0.04), 0.03, 0.03, b.Base, floor, trim);
            }
            @out.Box(fr, 0.0, 0.0, hd + 0.04, hw + 0.04, floor - 0.04, floor, trim);
        }
        else
        {
            @out.Box(fr, 0.0, 0.0, hd + 0.03, hw + 0.03, b.Base, floor - 0.025, plinth);
            @out.Box(fr, 0.0, 0.0, hd + 0.045, hw + 0.045, floor - 0.025, floor, course);
            _steps(fr, b, hd + 0.045, floor, plinth, @out);
        }
        double top = floor + b.Height;
        @out.Box(fr, 0.0, 0.0, hd, hw, floor, top, wall);
        // Puerta (al frente, +f) y ventanas a los lados.
        @out.Box(fr, hd + 0.005, 0.0, 0.012, 0.07, floor, floor + b.Height * 0.62, VillageMeshBuilderLib._rgb(0x3a2a1cL, 1.0));
        for (long k = 0; k < b.Windows; k++)
        {
            double side = D.IsEven(k) ? 1.0 : -1.0;
            double along = (b.Windows == 1) ? 0.0 : (((D.DivInt(k, 2)) == 0) ? -0.3 : 0.3) * hd;
            double wy = floor + b.Height * 0.55;
            glow.QuadFacing(fr, along, side * (hw + 0.006), wy, 0.06, 0.05, (side > 0L) ? fr.S : -fr.S, DartList<double>.Unmodifiable(new double[] { 1.0, 0.78, 0.42 }));
        }
        // Techo.
        double over = 0.07;
        switch (c.RoofStyle)
        {
            case var c11_ when c11_ == RoofStyle.Gable:
            case var c12_ when c12_ == RoofStyle.Stilts:
                @out.Gable(fr, hd + over, hw + over, top, b.Depth * 0.5, roof);
                break;
            case var c13_ when c13_ == RoofStyle.Hip:
                @out.Hip(fr, hd + over, hw + over, top, b.Depth * 0.45, roof);
                break;
            case var c14_ when c14_ == RoofStyle.Pagoda:
                @out.Hip(fr, hd + over * 2L, hw + over * 2L, top, b.Depth * 0.25, roof);
                @out.Box(fr, 0.0, 0.0, hd * 0.6, hw * 0.6, top + b.Depth * 0.18, top + b.Depth * 0.34, wall);
                @out.Hip(fr, hd * 0.75, hw * 0.75, top + b.Depth * 0.34, b.Depth * 0.3, roof);
                break;
            case var c15_ when c15_ == RoofStyle.Flat:
                @out.Box(fr, 0.0, 0.0, hd + 0.03, hw + 0.03, top, top + 0.04, roof);
                @out.Box(fr, 0.0, 0.0, hd * 0.95, hw * 0.95, top + 0.04, top + 0.07, trim);
                break;
            case var c16_ when c16_ == RoofStyle.Dome:
                @out.Box(fr, 0.0, 0.0, hd + 0.02, hw + 0.02, top, top + 0.04, trim);
                @out.Dome(fr, top + 0.04, System.Math.Min(hd, hw) * 0.9, roof);
                break;
            case var c17_ when c17_ == RoofStyle.Cone:
                @out.Cone(fr, top, System.Math.Max(hd, hw) * 1.25, b.Height * 0.95, roof);
                break;
            default: throw new DartStateError("switch");
        }
        // Toldo del puesto de trueque y estandarte del maestro.
        if (b.Kind == BuildingKind.Market)
        {
            var awning = VillageMeshBuilderLib._rgb((b.Color == 0) ? c.Cloth[0] : b.Color, 1.0);
            @out.Slope(fr, hd, hd + 0.32, hw * 0.9, floor + b.Height * 0.8, floor + b.Height * 0.55, awning);
            @out.Box(fr, hd + 0.22, 0.0, 0.06, hw * 0.6, floor, floor + 0.12, trim);
        }
        if (big)
        {
            var flag = VillageMeshBuilderLib._rgb((b.Color == 0) ? c.Cloth[1] : b.Color, 1.0);
            @out.Box(fr, hd + 0.12, hw * 0.7, 0.015, 0.015, floor, top + 0.55, trim);
            @out.Box(fr, hd + 0.12, hw * 0.7 - 0.13, 0.008, 0.12, top + 0.3, top + 0.52, flag);
        }
    }

    /// <summary>
    /// Torre o campanario (2,5–4 u): se ve de lejos (§14.5). En las ruinas,
    /// rota, sin techo y del gris de la piedra vieja.
    /// </summary>
    public void _tower(Frame fr, Building b, Culture c, double tone, VillageMeshBuilderBuilder @out, VillageMeshBuilderBuilder glow, bool broken)
    {
        double hw = b.Width / 2L;
        double top = b.Floor + b.Height;
        if (broken)
        {
            var stone = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(c.Wall, tone), VillageMeshBuilderLib._rgb(0x8c9086L, 1.0), 0.65);
            var moss = VillageMeshBuilderLib._mix(stone, VillageMeshBuilderLib._rgb(0x6f8a52L, 1.0), 0.35);
            @out.Box(fr, 0.0, 0.0, hw + 0.06, hw + 0.06, b.Base, b.Floor + 0.3, moss);
            @out.Box(fr, 0.0, 0.0, hw, hw, b.Floor + 0.3, top * 0.6 + b.Floor * 0.4, stone);
            // Dos pedazos de muro más altos: la torre se partió.
            @out.Box(fr, hw * 0.45, (-hw) * 0.5, hw * 0.55, hw * 0.5, top * 0.6 + b.Floor * 0.4, top, stone);
            @out.Box(fr, (-hw) * 0.6, hw * 0.55, hw * 0.4, hw * 0.45, top * 0.6 + b.Floor * 0.4, top * 0.85 + b.Floor * 0.15, moss);
            // Piedras caídas al pie.
            @out.Box(fr, hw + 0.35, hw * 0.3, 0.12, 0.1, b.Floor - 0.05, b.Floor + 0.12, stone);
            @out.Box(fr, (-hw) - 0.25, (-hw) * 0.6, 0.09, 0.14, b.Floor - 0.05, b.Floor + 0.09, moss);
            return;
        }
        var wall = VillageMeshBuilderLib._rgb(c.Wall, tone);
        var roof = VillageMeshBuilderLib._rgb(c.Roof, tone);
        var trim = VillageMeshBuilderLib._rgb(c.Trim, tone);
        @out.Box(fr, 0.0, 0.0, hw + 0.04, hw + 0.04, b.Base, b.Floor + 0.1, VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(0x8a8478L, tone), wall, 0.3));
        @out.Box(fr, 0.0, 0.0, hw, hw, b.Floor + 0.1, top, wall);
        // Cornisa y campanario con ventanas que brillan de noche.
        @out.Box(fr, 0.0, 0.0, hw + 0.05, hw + 0.05, top - 0.35, top - 0.28, trim);
        @out.Box(fr, 0.0, 0.0, hw + 0.05, hw + 0.05, top, top + 0.05, trim);
        foreach (var it18_ in DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (fr.F, 1.0), (-fr.F, -1.0) }))
        {
            var n = it18_.Item1;
            double side = it18_.Item2;
            glow.QuadFacing(fr, side * (hw + 0.006), 0.0, top - 0.15, 0.08, 0.1, n, DartList<double>.Unmodifiable(new double[] { 1.0, 0.78, 0.42 }));
        }
        foreach (var it19_ in DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (fr.S, 1.0), (-fr.S, -1.0) }))
        {
            var n = it19_.Item1;
            double side = it19_.Item2;
            glow.QuadFacing(fr, 0.0, side * (hw + 0.006), top - 0.15, 0.08, 0.1, n, DartList<double>.Unmodifiable(new double[] { 1.0, 0.78, 0.42 }));
        }
        double cap = top + 0.05;
        switch (c.RoofStyle)
        {
            case var c20_ when c20_ == RoofStyle.Flat:
                foreach (var it21_ in DartList<(long, long)>.Of(new (long, long)[] { (-1L, -1L), (1L, -1L), (1L, 1L), (-1L, 1L) }))
                {
                    long a = it21_.Item1;
                    long w = it21_.Item2;
                    @out.Box(fr, a * hw * 0.75, w * hw * 0.75, hw * 0.22, hw * 0.22, cap, cap + 0.16, trim);
                }
                break;
            case var c22_ when c22_ == RoofStyle.Dome:
                @out.Dome(fr, cap, hw * 1.05, roof);
                break;
            case var c23_ when c23_ == RoofStyle.Cone:
                @out.Cone(fr, cap, hw * 1.4, b.Width * 1.3, roof);
                break;
            case var c24_ when c24_ == RoofStyle.Pagoda:
                @out.Hip(fr, hw * 1.5, hw * 1.5, cap, hw * 0.5, roof);
                @out.Box(fr, 0.0, 0.0, hw * 0.7, hw * 0.7, cap + hw * 0.4, cap + hw * 0.8, wall);
                @out.Hip(fr, hw * 1.2, hw * 1.2, cap + hw * 0.8, hw * 0.9, roof);
                break;
            case var c25_ when c25_ == RoofStyle.Gable:
            case var c26_ when c26_ == RoofStyle.Hip:
            case var c27_ when c27_ == RoofStyle.Stilts:
                @out.Hip(fr, hw + 0.08, hw + 0.08, cap, b.Width * 1.2, roof);
                break;
            default: throw new DartStateError("switch");
        }
        // Banderín arriba.
        var flag = VillageMeshBuilderLib._rgb((b.Color == 0) ? c.Cloth[0] : b.Color, 1.0);
        double peak = cap + b.Width * 1.25;
        @out.Box(fr, 0.0, 0.0, 0.012, 0.012, cap, peak + 0.35, trim);
        @out.Box(fr, 0.0, -0.1, 0.006, 0.09, peak + 0.2, peak + 0.34, flag);
    }

    /// <summary>
    /// Casa en ruinas (§14.3): muros rotos a distintas alturas, sin techo,
    /// y piedras caídas.
    /// </summary>
    public void _ruinWalls(Frame fr, Building b, Culture c, double tone, VillageMeshBuilderBuilder @out, DartRandom rng)
    {
        var stone = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(c.Wall, tone), VillageMeshBuilderLib._rgb(0x8c9086L, 1.0), 0.65);
        var moss = VillageMeshBuilderLib._mix(stone, VillageMeshBuilderLib._rgb(0x6f8a52L, 1.0), 0.4);
        double hd = b.Depth / 2L;
        double hw = b.Width / 2L;
        const double t = 0.035;
        @out.Box(fr, 0.0, 0.0, hd + 0.03, hw + 0.03, b.Base, b.Floor, moss);
        // Cuatro muros; cada uno, entero, partido o caído.
        var walls = DartList<(double, double, double, double)>.Of(new (double, double, double, double)[]
        {
            (hd, 0.0, t, hw),
            (-hd, 0.0, t, hw),
            (0.0, hw, hd, t),
            (0.0, -hw, hd, t),
        });
        foreach (var it28_ in walls)
        {
            double a = it28_.Item1;
            double w = it28_.Item2;
            double ha = it28_.Item3;
            double hb = it28_.Item4;
            double r = rng.NextDouble();
            if (r < 0.2)
            {
                continue;
            }
            double ht = b.Height * (0.3 + rng.NextDouble() * 0.7);
            Vector3 col = rng.NextBool() ? stone : moss;
            if (r < 0.55)
            {
                // Partido: dos tramos de alturas distintas.
                bool along = ha > hb;
                double half = (along ? ha : hb) / 2L;
                foreach (var it29_ in DartList<(double, double)>.Of(new (double, double)[] { (-1.0, 1.0), (1.0, 0.45) }))
                {
                    double k = it29_.Item1;
                    double f = it29_.Item2;
                    @out.Box(fr, along ? a + k * half : a, along ? w : w + k * half, along ? half * 0.9 : ha, along ? hb : half * 0.9, b.Floor, b.Floor + ht * f, col);
                }
            }
            else
            {
                @out.Box(fr, a, w, ha, hb, b.Floor, b.Floor + ht, col);
            }
        }
        // Piedras caídas.
        for (long k = 0; k < 2; k++)
        {
            double a = (rng.NextDouble() - 0.5) * b.Depth;
            double w = (rng.NextDouble() - 0.5) * b.Width;
            @out.Box(fr, a, w, 0.07, 0.06, b.Floor - 0.03, b.Floor + 0.07, stone);
        }
    }

    /// <summary>Tramo de muralla (§14.10): muro grueso con almenas.</summary>
    public void _wall(Frame fr, Building b, Culture c, double tone, VillageMeshBuilderBuilder @out)
    {
        var stone = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(c.Wall, tone), VillageMeshBuilderLib._rgb(0x9a948aL, 1.0), 0.5);
        var trim = VillageMeshBuilderLib._rgb(c.Trim, tone);
        double hd = b.Depth / 2L;
        double hw = b.Width / 2L;
        double top = b.Floor + b.Height;
        @out.Box(fr, 0.0, 0.0, hd + 0.02, hw, b.Base, b.Floor + 0.04, trim);
        @out.Box(fr, 0.0, 0.0, hd, hw, b.Floor, top, stone);
        // Almenas.
        const long n = 4;
        for (long i = 0; i < n; i++)
        {
            double cb = (-hw) + (i + 0.5) * ((2L * hw) / n);
            @out.Box(fr, 0.0, cb, hd, (hw / n) * 0.55, top, top + 0.07, stone);
        }
    }

    /// <summary>Huerta de un caserío (§14.10): tierra arada con surcos de matas.</summary>
    public void _garden(Frame fr, Building b, VillageMeshBuilderBuilder @out, DartRandom rng)
    {
        var soil = VillageMeshBuilderLib._rgb(0x6e5038L, 1.0);
        var dark = VillageMeshBuilderLib._rgb(0x553c2aL, 1.0);
        double hd = b.Depth / 2L;
        double hw = b.Width / 2L;
        @out.Box(fr, 0.0, 0.0, hd, hw, b.Base, b.Floor + 0.015, soil);
        const long rows = 4;
        for (long r = 0; r < rows; r++)
        {
            double a = (-hd) + (r + 0.5) * ((2L * hd) / rows);
            @out.Box(fr, a, 0.0, (hd / rows) * 0.35, hw * 0.92, b.Floor + 0.015, b.Floor + 0.03, dark);
            // Matas a lo largo del surco.
            for (long m = 0; m < 6; m++)
            {
                double cb = (-hw) * 0.85 + m * ((hw * 1.7) / 5L);
                var green = VillageMeshBuilderLib._rgb(rng.NextBool() ? 0x5f9440L : 0x77a84aL, 1.0);
                @out.Box(fr, a, cb, 0.025, 0.025, b.Floor + 0.03, b.Floor + 0.06 + rng.NextDouble() * 0.03, green);
            }
        }
        // Cerco bajo en las cuatro esquinas.
        var wood = VillageMeshBuilderLib._rgb(0x7a5a3aL, 1.0);
        foreach (var it30_ in DartList<(long, long)>.Of(new (long, long)[] { (-1L, -1L), (1L, -1L), (1L, 1L), (-1L, 1L) }))
        {
            long x = it30_.Item1;
            long y = it30_.Item2;
            @out.Box(fr, x * hd, y * hw, 0.01, 0.01, b.Floor, b.Floor + 0.1, wood);
        }
    }

    /// <summary>
    /// Las calles (§14.10): una cinta del color del camino que sigue el suelo
    /// (con un faldón hacia abajo para que el borde no flote).
    /// </summary>
    public void _streets(Village v, Culture c, VillageMeshBuilderBuilder @out)
    {
        if (v.Streets.IsEmpty || v.StreetWidth <= 0L)
        {
            return;
        }
        var top = VillageMeshBuilderLib._mix(VillageMeshBuilderLib._rgb(0xb49c78L, 1.0), VillageMeshBuilderLib._rgb(c.Trim, 1.0), 0.15);
        var side = VillageMeshBuilderLib._mix(top, VillageMeshBuilderLib._rgb(0x6e5a44L, 1.0), 0.5);
        double half = v.StreetWidth / 2L;
        double lift = 0.04 * v.Scale;
        double skirt = 0.5 * v.Scale;
        Vector3 world(double u, double w, double h)
        {
            return v.At(u, w, PlanetRadius) * (PlanetRadius + h);
        }
        foreach (var line in v.Streets)
        {
            long n = D.DivInt(line.Length, 3);
            for (long i = 0; i < n - 1; i++)
            {
                double au = (double)line[i * 3];
                double av = (double)line[i * 3 + 1];
                double ah = (double)line[i * 3 + 2];
                double bu = (double)line[i * 3 + 3];
                double bv = (double)line[i * 3 + 4];
                double bh = (double)line[i * 3 + 5];
                double du = bu - au;
                double dv = bv - av;
                double len = System.Math.Sqrt(du * du + dv * dv);
                if (len < 1e-6)
                {
                    continue;
                }
                double su = ((-dv) / len) * half;
                double sv = (du / len) * half;
                var a0 = world(au - su, av - sv, ah + lift);
                var a1 = world(au + su, av + sv, ah + lift);
                var b0 = world(bu - su, bv - sv, bh + lift);
                var b1 = world(bu + su, bv + sv, bh + lift);
                var up = v.At((au + bu) / 2L, (av + bv) / 2L, PlanetRadius);
                @out.Face(DartList<Vector3>.Of(new Vector3[] { a0, a1, b1, b0 }), up, top);
                // Faldones a los dos lados.
                var sideOut = (world(au + su, av + sv, ah) - world(au, av, ah));
                sideOut.Normalize();
                foreach (var it31_ in DartList<(Vector3, Vector3, Vector3)>.Of(new (Vector3, Vector3, Vector3)[]
                {
                    (a1, b1, sideOut),
                    (a0, b0, -sideOut),
                }))
                {
                    var p = it31_.Item1;
                    var q = it31_.Item2;
                    var o = it31_.Item3;
                    var pd = p - (up * skirt);
                    var qd = q - (up * skirt);
                    @out.Face(DartList<Vector3>.Of(new Vector3[] { p, q, qd, pd }), o, side);
                }
            }
        }
    }

    /// <summary>Estela con su historia grabada (§14.3): una losa sobre un zócalo.</summary>
    public void _stele(Frame fr, Building b, VillageMeshBuilderBuilder @out)
    {
        var stone = VillageMeshBuilderLib._rgb(0xb8b2a2L, 1.0);
        var dark = VillageMeshBuilderLib._rgb(0x5c5a52L, 1.0);
        @out.Box(fr, 0.0, 0.0, 0.09, 0.2, b.Base, b.Floor + 0.06, dark);
        @out.Box(fr, 0.0, 0.0, 0.04, 0.15, b.Floor + 0.06, b.Floor + b.Height, stone);
        @out.Gable(fr, 0.05, 0.16, b.Floor + b.Height, 0.06, stone);
        // Las líneas grabadas al frente.
        for (long k = 0; k < 4; k++)
        {
            double y = b.Floor + b.Height * (0.35 + k * 0.13);
            @out.Box(fr, 0.041, 0.0, 0.002, 0.1, y, y + 0.015, dark);
        }
    }

    public void _stadium(Frame fr, Building b, Culture c, VillageMeshBuilderBuilder @out)
    {
        var stone = VillageMeshBuilderLib._rgb(c.Wall, 0.95);
        var trim = VillageMeshBuilderLib._rgb(c.Trim, 1.0);
        var sand = VillageMeshBuilderLib._rgb(0xd8c8a0L, 1.0);
        const long segs = 20;
        const double rIn = 2.5;
        const double rOut = 3.1;
        for (long k = 0; k < segs; k++)
        {
            double a0 = ((double)k / segs) * System.Math.PI * 2L;
            double a1 = ((double)(k + 1) / segs) * System.Math.PI * 2L;
            // Una entrada al frente.
            if (k == 0)
            {
                continue;
            }
            @out.RingSegment(fr, a0, a1, rIn, rOut, b.Base, b.Floor + 0.35, b.Floor + 0.6, D.IsEven(k) ? stone : VillageMeshBuilderLib._mix(stone, trim, 0.25));
        }
        @out.Disc(fr, rIn, b.Floor + 0.01, sand, b.Base);
    }

    public void _plaza(Frame fr, double ground, Culture c, VillageMeshBuilderBuilder @out)
    {
        var stone = VillageMeshBuilderLib._rgb(0x9a948aL, 1.0);
        var trim = VillageMeshBuilderLib._rgb(c.Trim, 1.0);
        double g = ground;
        switch (c.Plaza)
        {
            case var c32_ when c32_ == PlazaPiece.Well:
                @out.RingSegments(fr, 0.16, 0.22, g - 0.1, g + 0.14, stone, 8L);
                @out.Box(fr, 0.0, 0.2, 0.015, 0.015, g, g + 0.4, trim);
                @out.Box(fr, 0.0, -0.2, 0.015, 0.015, g, g + 0.4, trim);
                @out.Gable(fr, 0.12, 0.26, g + 0.4, 0.12, VillageMeshBuilderLib._rgb(c.Roof, 1.0));
                break;
            case var c33_ when c33_ == PlazaPiece.Fountain:
                @out.RingSegments(fr, 0.3, 0.36, g - 0.1, g + 0.1, stone, 10L);
                @out.Box(fr, 0.0, 0.0, 0.05, 0.05, g - 0.1, g + 0.35, stone);
                @out.Disc(fr, 0.3, g + 0.06, VillageMeshBuilderLib._rgb(0x6aa8c8L, 1.0), g - 0.1);
                break;
            case var c34_ when c34_ == PlazaPiece.Totem:
                for (long k = 0; k < 4; k++)
                {
                    var col = VillageMeshBuilderLib._rgb(c.Cloth[D.Mod(k, c.Cloth.Length)], 1.0);
                    @out.Box(fr, 0.0, 0.0, 0.06 - k * 0.006, 0.06 - k * 0.006, g - 0.1 + k * 0.16, g + 0.06 + k * 0.16, col);
                }
                break;
            case var c35_ when c35_ == PlazaPiece.Obelisk:
                @out.Box(fr, 0.0, 0.0, 0.12, 0.12, g - 0.1, g + 0.06, stone);
                @out.Taper(fr, 0.07, 0.03, g + 0.06, g + 0.9, VillageMeshBuilderLib._rgb(c.Wall, 1.0));
                break;
            case var c36_ when c36_ == PlazaPiece.Menhir:
                @out.Taper(fr, 0.09, 0.05, g - 0.1, g + 0.55, stone);
                break;
            default: throw new DartStateError("switch");
        }
    }
}

/// <summary>
/// Marco de un edificio: origen al nivel del mar, frente [f], costado
/// [s] y arriba [up] (unitarios).
/// </summary>
public partial class Frame
{
    public readonly Vector3 Origin;
    public readonly Vector3 F;
    public readonly Vector3 S;
    public readonly Vector3 Up;
    /// <summary>Escala del edificio alrededor de su piso [h0] (§14.10).</summary>
    public readonly double K;
    /// <summary>Escala del edificio alrededor de su piso [h0] (§14.10).</summary>
    public readonly double H0;

    public Frame(Vector3 origin, Vector3 f, Vector3 s, Vector3 up, double k = 1.0, double h0 = 0.0)
    {
        this.Origin = origin;
        this.F = f;
        this.S = s;
        this.Up = up;
        this.K = k;
        this.H0 = h0;
    }

    public Vector3 P(double a, double b, double h)
    {
        return Origin + (F * (a * K)) + (S * (b * K)) + (Up * (H0 + (h - H0) * K));
    }
}

public partial class VillageMeshBuilderBuilder
{
    public readonly DartList<double> _pos = new DartList<double>();
    public readonly DartList<double> _nor = new DartList<double>();
    public readonly DartList<double> _col = new DartList<double>();
    public readonly DartList<double> _uv = new DartList<double>();
    public readonly DartList<long> _idx = new DartList<long>();

    public long _count
    {
        get => D.DivInt(_pos.Length, 3);
    }

    public long _vertex(Vector3 p, Vector3 n, DartList<double> c)
    {
        _pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
        _nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
        _col.AddAll(DartList<double>.Of(new double[] { c[0], c[1], c[2], 1.0 }));
        _uv.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0 }));
        return _count - 1;
    }

    /// <summary>
    /// Un polígono plano (3 o 4 puntos) con su normal hacia [outward]: si
    /// el orden queda al revés, se da vuelta.
    /// </summary>
    public void Face(DartList<Vector3> pts, Vector3 outward, Vector3 color)
    {
        var n = (pts[1] - pts[0]).Cross(pts[2] - pts[0]);
        if (n.Length2 < 1e-14)
        {
            return;
        }
        n.Normalize();
        var order = pts;
        if (n.Dot(outward) < 0L)
        {
            order = pts.Reversed.ToList();
            n.Negate();
        }
        var c = DartList<double>.Of(new double[] { color.X, color.Y, color.Z });
        long first = _count;
        foreach (var p in order)
        {
            _vertex(p, n, c);
        }
        for (long k = 1; k < order.Length - 1; k++)
        {
            _idx.AddAll(DartList<long>.Of(new long[] { first, first + k, first + k + 1 }));
        }
    }

    /// <summary>
    /// Caja alineada al marco: centro (a, b), medias medidas (ha, hb),
    /// de la altura [h0] a [h1] (sin cara de abajo).
    /// </summary>
    public void Box(Frame fr, double a, double b, double ha, double hb, double h0, double h1, Vector3 color)
    {
        Vector3 p(double x, double y, double h)
        {
            return fr.P(a + x, b + y, h);
        }
        double x0 = -ha;
        double x1 = ha;
        double y0 = -hb;
        double y1 = hb;
        Face(DartList<Vector3>.Of(new Vector3[] { p(x0, y0, h1), p(x1, y0, h1), p(x1, y1, h1), p(x0, y1, h1) }), fr.Up, color);
        Face(DartList<Vector3>.Of(new Vector3[] { p(x1, y0, h0), p(x1, y1, h0), p(x1, y1, h1), p(x1, y0, h1) }), fr.F, color);
        Face(DartList<Vector3>.Of(new Vector3[] { p(x0, y0, h0), p(x0, y1, h0), p(x0, y1, h1), p(x0, y0, h1) }), -fr.F, color);
        Face(DartList<Vector3>.Of(new Vector3[] { p(x0, y1, h0), p(x1, y1, h0), p(x1, y1, h1), p(x0, y1, h1) }), fr.S, color);
        Face(DartList<Vector3>.Of(new Vector3[] { p(x0, y0, h0), p(x1, y0, h0), p(x1, y0, h1), p(x0, y0, h1) }), -fr.S, color);
    }

    /// <summary>Techo a dos aguas: la cumbrera corre a lo ancho (eje s).</summary>
    public void Gable(Frame fr, double hd, double hw, double @base, double rise, Vector3 color)
    {
        var front = DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(hd, -hw, @base),
            fr.P(hd, hw, @base),
            fr.P(0.0, hw, @base + rise),
            fr.P(0.0, -hw, @base + rise),
        });
        var back = DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(-hd, -hw, @base),
            fr.P(-hd, hw, @base),
            fr.P(0.0, hw, @base + rise),
            fr.P(0.0, -hw, @base + rise),
        });
        Face(front, fr.F + fr.Up, color);
        Face(back, (-fr.F) + fr.Up, color);
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(hd * 0.95, hw * 0.98, @base),
            fr.P((-hd) * 0.95, hw * 0.98, @base),
            fr.P(0.0, hw * 0.98, @base + rise),
        }), fr.S, color);
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(hd * 0.95, (-hw) * 0.98, @base),
            fr.P((-hd) * 0.95, (-hw) * 0.98, @base),
            fr.P(0.0, (-hw) * 0.98, @base + rise),
        }), -fr.S, color);
    }

    /// <summary>Techo a cuatro aguas (cumbrera corta).</summary>
    public void Hip(Frame fr, double hd, double hw, double @base, double rise, Vector3 color)
    {
        double rw = hw * 0.45;
        double top = @base + rise;
        var a = fr.P(hd, -hw, @base);
        var b = fr.P(hd, hw, @base);
        var c = fr.P(-hd, hw, @base);
        var d = fr.P(-hd, -hw, @base);
        var r0 = fr.P(0.0, -rw, top);
        var r1 = fr.P(0.0, rw, top);
        Face(DartList<Vector3>.Of(new Vector3[] { a, b, r1, r0 }), fr.F + fr.Up, color);
        Face(DartList<Vector3>.Of(new Vector3[] { c, d, r0, r1 }), (-fr.F) + fr.Up, color);
        Face(DartList<Vector3>.Of(new Vector3[] { b, c, r1 }), fr.S + fr.Up, color);
        Face(DartList<Vector3>.Of(new Vector3[] { d, a, r0 }), (-fr.S) + fr.Up, color);
    }

    /// <summary>Cúpula facetada.</summary>
    public void Dome(Frame fr, double @base, double r, Vector3 color)
    {
        const long segs = 8;
        const long rings = 3;
        for (long i = 0; i < rings; i++)
        {
            double t0 = (((double)i / rings) * System.Math.PI) / 2L;
            double t1 = (((double)(i + 1) / rings) * System.Math.PI) / 2L;
            for (long k = 0; k < segs; k++)
            {
                double a0 = ((double)k / segs) * System.Math.PI * 2L;
                double a1 = ((double)(k + 1) / segs) * System.Math.PI * 2L;
                Vector3 p(double t, double a)
                {
                    return fr.P(System.Math.Cos(a) * System.Math.Cos(t) * r, System.Math.Sin(a) * System.Math.Cos(t) * r, @base + System.Math.Sin(t) * r);
                }
                double mid = (a0 + a1) / 2L;
                double tm = (t0 + t1) / 2L;
                var @out = (fr.F * (System.Math.Cos(mid) * System.Math.Cos(tm))) + (fr.S * (System.Math.Sin(mid) * System.Math.Cos(tm))) + (fr.Up * System.Math.Sin(tm));
                if (i == (rings - 1))
                {
                    Face(DartList<Vector3>.Of(new Vector3[] { p(t0, a0), p(t0, a1), p(t1, 0.0) }), @out, color);
                }
                else
                {
                    Face(DartList<Vector3>.Of(new Vector3[] { p(t0, a0), p(t0, a1), p(t1, a1), p(t1, a0) }), @out, color);
                }
            }
        }
    }

    /// <summary>Techo cónico de paja (8 lados).</summary>
    public void Cone(Frame fr, double @base, double r, double rise, Vector3 color)
    {
        const long segs = 8;
        var apex = fr.P(0.0, 0.0, @base + rise);
        for (long k = 0; k < segs; k++)
        {
            double a0 = ((double)k / segs) * System.Math.PI * 2L;
            double a1 = ((double)(k + 1) / segs) * System.Math.PI * 2L;
            double mid = (a0 + a1) / 2L;
            Face(DartList<Vector3>.Of(new Vector3[]
            {
                fr.P(System.Math.Cos(a0) * r, System.Math.Sin(a0) * r, @base),
                fr.P(System.Math.Cos(a1) * r, System.Math.Sin(a1) * r, @base),
                apex,
            }), (fr.F * System.Math.Cos(mid)) + (fr.S * System.Math.Sin(mid)) + fr.Up, color);
            // Por debajo (se ve desde cerca).
            Face(DartList<Vector3>.Of(new Vector3[]
            {
                fr.P(System.Math.Cos(a0) * r, System.Math.Sin(a0) * r, @base),
                fr.P(System.Math.Cos(a1) * r, System.Math.Sin(a1) * r, @base),
                fr.P(0.0, 0.0, @base + 0.01),
            }), -fr.Up, color * 0.6);
        }
    }

    /// <summary>Plano inclinado (toldo) que sale del frente.</summary>
    public void Slope(Frame fr, double from, double to, double hw, double h0, double h1, Vector3 color)
    {
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(from, -hw, h0),
            fr.P(from, hw, h0),
            fr.P(to, hw, h1),
            fr.P(to, -hw, h1),
        }), fr.Up + (fr.F * 0.3), color);
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(from, -hw, h0 - 0.01),
            fr.P(from, hw, h0 - 0.01),
            fr.P(to, hw, h1 - 0.01),
            fr.P(to, -hw, h1 - 0.01),
        }), -fr.Up, color * 0.7);
    }

    /// <summary>Tronco de pirámide (obelisco, menhir).</summary>
    public void Taper(Frame fr, double r0, double r1, double h0, double h1, Vector3 color)
    {
        var lo = DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(r0, -r0, h0),
            fr.P(r0, r0, h0),
            fr.P(-r0, r0, h0),
            fr.P(-r0, -r0, h0),
        });
        var hi = DartList<Vector3>.Of(new Vector3[]
        {
            fr.P(r1, -r1, h1),
            fr.P(r1, r1, h1),
            fr.P(-r1, r1, h1),
            fr.P(-r1, -r1, h1),
        });
        var outs = DartList<Vector3>.Of(new Vector3[] { fr.F, fr.S, -fr.F, -fr.S });
        for (long k = 0; k < 4; k++)
        {
            Face(DartList<Vector3>.Of(new Vector3[] { lo[k], lo[D.Mod((k + 1), 4)], hi[D.Mod((k + 1), 4)], hi[k] }), outs[k] + (fr.Up * 0.1), color);
        }
        Face(DartList<Vector3>.Of(new Vector3[] { hi[0], hi[1], hi[2], hi[3] }), fr.Up, color);
    }

    /// <summary>Un tramo de anillo (gradas): techo inclinado hacia adentro.</summary>
    public void RingSegment(Frame fr, double a0, double a1, double rIn, double rOut, double h0, double hIn, double hOut, Vector3 color)
    {
        Vector3 p(double r, double a, double h)
        {
            return fr.P(System.Math.Cos(a) * r, System.Math.Sin(a) * r, h);
        }
        double mid = (a0 + a1) / 2L;
        var radial = (fr.F * System.Math.Cos(mid)) + (fr.S * System.Math.Sin(mid));
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            p(rIn, a0, hIn),
            p(rIn, a1, hIn),
            p(rOut, a1, hOut),
            p(rOut, a0, hOut),
        }), fr.Up - (radial * 0.3), color);
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            p(rOut, a0, h0),
            p(rOut, a1, h0),
            p(rOut, a1, hOut),
            p(rOut, a0, hOut),
        }), radial, color);
        Face(DartList<Vector3>.Of(new Vector3[] { p(rIn, a0, h0), p(rIn, a1, h0), p(rIn, a1, hIn), p(rIn, a0, hIn) }), -radial, color * 0.85);
    }

    /// <summary>Anillo cerrado (pozo, fuente).</summary>
    public void RingSegments(Frame fr, double rIn, double rOut, double h0, double h1, Vector3 color, long segs)
    {
        for (long k = 0; k < segs; k++)
        {
            RingSegment(fr, ((double)k / segs) * System.Math.PI * 2L, ((double)(k + 1) / segs) * System.Math.PI * 2L, rIn, rOut, h0, h1, h1, color);
        }
    }

    /// <summary>Disco plano con faldón hasta [skirt] (ruedo, agua de la fuente).</summary>
    public void Disc(Frame fr, double r, double h, Vector3 color, double skirt)
    {
        const long segs = 16;
        var c = fr.P(0.0, 0.0, h);
        for (long k = 0; k < segs; k++)
        {
            double a0 = ((double)k / segs) * System.Math.PI * 2L;
            double a1 = ((double)(k + 1) / segs) * System.Math.PI * 2L;
            var p0 = fr.P(System.Math.Cos(a0) * r, System.Math.Sin(a0) * r, h);
            var p1 = fr.P(System.Math.Cos(a1) * r, System.Math.Sin(a1) * r, h);
            Face(DartList<Vector3>.Of(new Vector3[] { c, p0, p1 }), fr.Up, color);
            double mid = (a0 + a1) / 2L;
            Face(DartList<Vector3>.Of(new Vector3[]
            {
                p0,
                p1,
                fr.P(System.Math.Cos(a1) * r, System.Math.Sin(a1) * r, skirt),
                fr.P(System.Math.Cos(a0) * r, System.Math.Sin(a0) * r, skirt),
            }), (fr.F * System.Math.Cos(mid)) + (fr.S * System.Math.Sin(mid)), color * 0.8);
        }
    }

    /// <summary>
    /// Un rectángulo vertical que mira a [normal] (ventana), centrado en
    /// (a, b) a la altura [h].
    /// </summary>
    public void QuadFacing(Frame fr, double a, double b, double h, double hw, double hh, Vector3 normal, DartList<double> rgb)
    {
        var along = fr.F;
        var o = fr.P(a, b, h);
        Face(DartList<Vector3>.Of(new Vector3[]
        {
            o - (along * hw) - (fr.Up * hh),
            o + (along * hw) - (fr.Up * hh),
            o + (along * hw) + (fr.Up * hh),
            o - (along * hw) + (fr.Up * hh),
        }), normal, Vector3.Create(rgb[0], rgb[1], rgb[2]));
    }

    public VillageMesh Finish()
    {
        return new VillageMesh(positions: DartTyped.Float32ListFromList(_pos), normals: DartTyped.Float32ListFromList(_nor), colors: DartTyped.Float32ListFromList(_col), uvs: DartTyped.Float32ListFromList(_uv), indices: DartTyped.Uint32ListFromList(_idx));
    }
}
public static partial class VillageMeshBuilderLib
{

    public static Vector3 _rgb(long hex, double tone)
    {
        double lin(long c)
        {
            return D.Pow((double)c / 255, 2.2) * tone;
        }
        return Vector3.Create(lin((D.Shr(hex, 16)) & 255), lin((D.Shr(hex, 8)) & 255), lin(hex & 255));
    }

    public static Vector3 _mix(Vector3 a, Vector3 b, double t)
    {
        return a + ((b - a) * t);
    }
}
