#nullable disable
using Worldloom.Features.Colossi.Domain;
using Worldloom.Features.Scenery.Data;
using Worldloom.Features.Villages.Data;
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Colossi.Data;

/// <summary>Una malla repetida: cada copia lleva lugar (x, y, z), giro, tamaño y tono (r, g, b).</summary>
public sealed record YardKind(VillageMesh Mesh, float[] Copies, bool Shadow, bool Near)
{
    public const int Stride = 8;
}

/// <summary>
/// Lo que crece y se armó en el claro del lomo (`colosales.md` §10.5): el piso
/// de placas y musgo, los cuernos que asoman, el monte y, si hay pueblo, sus
/// carpas y su huerta. En el marco del cuerpo, ya escalado, con el piso en y = 0.
/// </summary>
public sealed class ColossusYard
{
    /// <summary>Hasta dónde del campamento no crece nada (u).</summary>
    const double Camp = 7.5;

    /// <summary>Las huertas del pueblo: dónde va cada una y hacia dónde, y sus celdas.</summary>
    public static readonly (double X, double Z, double Turn)[] Beds = [(8.5, 9.0, 0.3), (8.0, 12.2, 0.25), (12.0, 10.2, 0.35)];
    public const long BedWide = 4, BedDeep = 2;
    /// <summary>Lo más que sube el verde del claro sobre su piso: la tierra arada va por encima.</summary>
    public const double Turf = 0.05;

    /// <summary>El centro de una celda de [bed] sobre el piso del claro, y sus dos lados.</summary>
    public static (Vector3 At, Vector3 X, Vector3 Z) BedCell((double X, double Z, double Turn) bed, long key)
    {
        Vector3 x = Vector3.Create(M.Cos(bed.Turn), 0, M.Sin(bed.Turn)), z = Vector3.Create(-M.Sin(bed.Turn), 0, M.Cos(bed.Turn));
        var (i, j) = PlotRules.Unkey(key);
        var (a, b) = PlotRules.Center(i, j);
        return (Vector3.Create(bed.X, 0, bed.Z) + x * (a - BedWide * BaseRules.Cell / 2) + z * (b - BedDeep * BaseRules.Cell / 2), x, z);
    }

    public readonly VillageMesh Ground;
    public readonly VillageMesh Built;
    public readonly List<YardKind> Kinds = [];
    /// <summary>Lo que choca, como `ColossusCollider.Props` (sin escalar).</summary>
    public readonly float[] Props;

    readonly ColossusKind _kind;
    readonly ColossusMesh _look;
    readonly DartRandom _rng;
    readonly double _hx, _hz;
    readonly Vector3 _stone, _base, _green;
    readonly List<double> _props = [];
    readonly List<(double X, double Z)> _path = [];
    readonly List<(double X, double Z, double R)> _taken = [];
    readonly List<(double X, double Z)> _plates = [];

    public ColossusYard(ColossusKind kind, long seed)
    {
        _kind = kind;
        _look = new ColossusMesh(reduced: true, kind: kind);
        _rng = new DartRandom(seed * 6271 + kind.Index * 977 + 11);
        _hx = kind.ShellW * kind.Plaza * kind.Scale;
        _hz = kind.ShellL * kind.Plaza * kind.Scale;
        // El verde del lomo es el de los prados de abajo; la nieve y la arena, las suyas.
        var g = Mix(_look._moss, _look._grass, 0.6);
        _green = kind.Realm == TitanRealm.Cielo ? Vector3.Create(0.07, 0.27, 0.25) : g.Y > g.X * 1.15 && g.Y > g.Z * 1.15 ? Mix(g, Vector3.Create(0.13, 0.34, 0.03), 0.72) : g * 0.75;
        _stone = kind.Stone;
        _base = kind.BaseCenter;
        _taken.Add((_stone.X, _stone.Z, 4));
        _taken.Add((_base.X, _base.Z, 11));
        if (kind.HasTown)
        {
            _taken.Add((0, 0, Camp));
            // De la escalera del campamento, por el costado, a la piedra del lomo.
            _path.AddRange([(-2.6, -3.2), (-6.5, -7), (-12, -5), (-13, 4), (-8, 13), (-3, 24), (2, _stone.Z * 0.7), (_stone.X, _stone.Z - 2)]);
            _path.AddRange([(double.NaN, 0), (-6.5, -7), (-3, -14), (4, -20), (_base.X, _base.Z + 9)]);
        }
        // Las placas del caparazón: un punto por placa, corrido por la semilla.
        for (var z = -_hz; z <= _hz; z += 11)
            for (var x = -_hx; x <= _hx; x += 12.5)
                _plates.Add((x + Roll(-3.4, 3.4), z + Roll(-3.2, 3.2)));

        var built = new VillageMeshBuilderBuilder();
        if (kind.HasTown) Hamlet(built, seed);
        Horns(built);
        Built = built.Finish();
        Ground = Floor();
        Wood();
        Small();
        Props = _props.ConvertAll(v => (float)v).ToArray();
    }

    double Roll(double a, double b) => a + (b - a) * _rng.NextDouble();

    static Vector3 Mix(Vector3 a, Vector3 b, double t) => a + (b - a) * t;

    double Radial(double x, double z) => _kind.Radial(x / _kind.Scale, z / _kind.Scale) / _kind.Plaza;

    static double Noise(double x, double z)
    {
        static double H(int i, int j) { var n = (uint)(i * 73856093 ^ j * 19349663); n = (n ^ n >> 13) * 1274126177u; return ((n ^ n >> 16) & 4095) / 4095.0; }
        int i = (int)M.Floor(x), j = (int)M.Floor(z);
        double u = x - i, v = z - j;
        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
    }

    double Trail(double x, double z)
    {
        double best = 99;
        for (var i = 0; i + 1 < _path.Count; i++)
        {
            var (a, b) = (_path[i], _path[i + 1]);
            if (double.IsNaN(a.X) || double.IsNaN(b.X)) continue;
            double dx = b.X - a.X, dz = b.Z - a.Z, t = M.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1);
            best = M.Min(best, M.Sqrt(M.Pow(x - a.X - dx * t, 2) + M.Pow(z - a.Z - dz * t, 2)));
        }
        return best + 0.7 * (Noise(x * 0.6, z * 0.6) - 0.5);
    }

    /// <summary>Si ahí cabe algo de [r] u: dentro del claro, fuera del sendero y de lo ya puesto.</summary>
    bool Free(double x, double z, double r)
    {
        if (Radial(x, z) > 0.97 || Trail(x, z) < 0.8 + r) return false;
        foreach (var t in _taken)
            if (M.Pow(x - t.X, 2) + M.Pow(z - t.Z, 2) < M.Pow(t.R + r, 2)) return false;
        return true;
    }

    /// <summary>Qué hay en (x, z): 0 placa pelada … 1 musgo cerrado, y qué tan en la junta está.</summary>
    (double Moss, double Seam, int Plate) Soil(double x, double z)
    {
        double d1 = 1e9, d2 = 1e9;
        var plate = 0;
        for (var i = 0; i < _plates.Count; i++)
        {
            double d = M.Pow(x - _plates[i].X, 2) + M.Pow(z - _plates[i].Z, 2);
            if (d < d1) { d2 = d1; d1 = d; plate = i; } else if (d < d2) d2 = d;
        }
        var seam = 1 - M.Clamp((M.Sqrt(d2) - M.Sqrt(d1)) / 1.6, 0, 1);
        var n = 0.65 * Noise(x * 0.11 + 40, z * 0.11) + 0.35 * Noise(x * 0.4, z * 0.4 + 9);
        var moss = M.Clamp((n - 0.36) / 0.16, 0, 1);
        return (M.Max(moss, seam * 0.75), seam, plate);
    }

    VillageMesh Floor()
    {
        var o = new VillageMeshBuilderBuilder();
        const int rings = 60, segs = 120;
        var worn = Mix(_look._groove, Vector3.Create(0.5, 0.4, 0.28), 0.5);
        for (var r = 0; r <= rings; r++)
            for (var k = 0; k < segs; k++)
            {
                double u = (double)r / rings * 0.985, a = k * 2 * M.PI / segs, z = _hz * u * M.Cos(a), x = _hx * _kind.Form.WidthAt(z / _kind.Scale) * u * M.Sin(a);
                var (moss, seam, plate) = Soil(x, z);
                var tone = 0.85 + 0.3 * Noise(plate * 7.3, 3);
                var c = Mix(_look._plate * tone, _look._groove * 0.8, seam * 0.8);
                c = Mix(c, _green * (0.75 + 0.35 * Noise(x * 0.3, z * 0.3)), moss);
                c = Mix(worn, c, M.Clamp((Trail(x, z) - 0.7) / 0.7, 0, 1));
                o.Raw(Vector3.Create(x, 0.02 + 0.03 * moss * (1 - u * u), z), Vector3.Create(0, 1, 0), c, Surf.Dirt, x, z);
            }
        for (var r = 0; r < rings; r++)
            for (var k = 0; k < segs; k++)
            {
                long a = r * segs + k, b = r * segs + (k + 1) % segs, c = a + segs, d = b + segs;
                o._idx.AddAll(DartList<long>.Of(new[] { a, c, d, a, d, b }));
            }
        return o.Finish();
    }

    /// <summary>Un choque parado, de [r] u y [tall] de alto.</summary>
    void Solid(double x, double z, double r, double tall, Vector3 axis = null, double y = 0)
    {
        double s = _kind.Scale, half = M.Max(0, tall / 2 - r);
        axis ??= Vector3.Create(0, 1, 0);
        _props.AddRange([0, x / s, (y + tall / 2) / s + _kind.PlazaY, z / s, axis.X, axis.Y, axis.Z, r / s, half / s]);
    }

    /// <summary>
    /// Cuernos del propio titán que asoman del lomo, de a pares, y se arquean
    /// hacia adentro. Junto al pueblo cuelgan faroles y banderines de ellos.
    /// </summary>
    void Horns(VillageMeshBuilderBuilder o)
    {
        Vector3 bone = _look._bone, root = Mix(_look._plate, _look._groove, 0.4), moss = _look._moss;
        var pairs = _kind.HasTown ? new[] { (-13.0, 11.0), (-1.0, 14.5), (12.0, 13.0), (27.0, 17.0) } : new[] { (-0.42 * _hz, 0.42 * _hx), (-0.1 * _hz, 0.5 * _hx), (0.25 * _hz, 0.45 * _hx) };
        foreach (var (z0, x0) in pairs)
        {
            var tips = new List<Vector3>();
            foreach (var side in new[] { -1.0, 1.0 })
            {
                double x = side * x0 * Roll(0.93, 1.07), z = z0 + Roll(-1, 1), tall = Roll(9.5, 13), fat = Roll(0.75, 1.0);
                if (Radial(x, z) > 0.93) continue;
                var fr = new Frame(Vector3.Create(x, 0, z), Vector3.Create(-side, 0, 0), Vector3.Create(0, 0, 1), Vector3.Create(0, 1, 0));
                o.Begin(fr, Surf.Stone);
                // El borde por donde sale: una corona de placas levantadas.
                for (var k = 0; k < 9; k++)
                {
                    double a = k * 2 * M.PI / 9 + Roll(-0.15, 0.15), q = fat * Roll(1.35, 1.7);
                    o.Of = Surf.Stone;
                    o.Prism(fr, M.Cos(a) * q, M.Sin(a) * q, fat * Roll(0.35, 0.55), 0.12, -0.1, Roll(0.25, 0.75), root * Roll(0.8, 1.15), 5, a);
                }
                (double, double, double) P(double t) => (x0 * 0.62 * t * t, 1.4 * M.Sin(t * 2.2) * (z0 > 0 ? 1 : -1) * 0.5, tall * (1 - M.Pow(1 - t, 1.6)));
                const int n = 12;
                for (var i = 0; i < n; i++)
                {
                    double t0 = (double)i / n, t1 = (double)(i + 1) / n;
                    double R(double t) => fat * (1 - 0.93 * M.Pow(t, 1.25)) + 0.02;
                    var c = Mix(Mix(root, moss, 0.4), bone, M.Clamp(t0 * 3.2 - 0.15, 0, 1)) * (i % 2 == 0 ? 1 : 0.9);
                    o.Tube(fr, P(t0), P(t1), R(t0) * 1.04, R(t1), c, Surf.Bark, 9);
                    if (i < 7)
                    {
                        var (a, b, h) = P((t0 + t1) / 2);
                        var dir = fr.P(P(t1).Item1, P(t1).Item2, P(t1).Item3) - fr.P(P(t0).Item1, P(t0).Item2, P(t0).Item3);
                        var len = dir.Length;
                        var at = fr.P(a, b, h);
                        Solid(at.X, at.Z, R(t0), len + R(t0) * 2, dir / len, at.Y - len / 2 - R(t0));
                    }
                }
                o.Shade();
                _taken.Add((x, z, fat + 1.2));
                var (ta, tb, th) = P(0.72);
                tips.Add(fr.P(ta, tb, th));
            }
            if (_kind.HasTown && tips.Count == 2) Strings(o, tips[0], tips[1]);
        }
    }

    /// <summary>Una soga entre dos cuernos, que cuelga, con faroles y banderines.</summary>
    void Strings(VillageMeshBuilderBuilder o, Vector3 a, Vector3 b)
    {
        var fr = new Frame(Vector3.Create(0, 0, 0), Vector3.Create(1, 0, 0), Vector3.Create(0, 0, 1), Vector3.Create(0, 1, 0));
        var c = Culture.Of(CultureId.Values[0]);
        (double, double, double) P(double t) { var p = a + (b - a) * t; return (p.X, p.Z, p.Y - 4 * t * (1 - t) * 1.5); }
        for (var i = 0; i < 14; i++)
        {
            double t0 = i / 14.0, t1 = (i + 1) / 14.0;
            o.Tube(fr, P(t0), P(t1), 0.03, 0.03, Vector3.Create(0.3, 0.22, 0.14), Surf.Plain, 4);
            if (i == 0) continue;
            var (x, z, y) = P(t0);
            var col = c.Cloth[D.Mod(i, c.Cloth.Length)];
            if (i % 3 == 0)
            {
                o.Of = Surf.Plain;
                o.Lathe(fr, x, z, [(0.02, y - 0.12), (0.13, y - 0.2), (0.16, y - 0.36), (0.1, y - 0.5), (0, y - 0.52)], 7, Vector3.Create(1.0, 0.78, 0.42));
                continue;
            }
            foreach (var s in new[] { 1.0, -1.0 })
            {
                o.Of = Surf.Cloth;
                o.Tri(fr, (x - 0.16, z, y), (x + 0.16, z, y), (x, z + 0.06, y - 0.42), Vector3.Create(0, 0.5, s), Hexed(col) * 1.7);
            }
        }
    }

    static Vector3 Hexed(long c) => ColossusTownColors.Linear(c);
    static Vector3 Hexed(Vector3 c) => c;

    /// <summary>
    /// Donde viven los vecinos: carpas de cuero sobre costillas, huerta en
    /// bancales, secadero, leña y el fuego del medio.
    /// </summary>
    void Hamlet(VillageMeshBuilderBuilder o, long seed)
    {
        var c = Culture.Of(CultureId.Values[(int)D.Mod(seed, CultureId.Values.Length)]);
        Vector3 bone = _look._bone, hide = Vector3.Create(0.62, 0.45, 0.28), wood = Vector3.Create(0.3, 0.2, 0.12), soil = Vector3.Create(0.16, 0.1, 0.06);
        Frame At(double x, double z, double turn) => new(Vector3.Create(x, 0, z), Vector3.Create(M.Cos(turn), 0, M.Sin(turn)), Vector3.Create(-M.Sin(turn), 0, M.Cos(turn)), Vector3.Create(0, 1, 0));
        // Carpas: la puerta mira al sendero.
        (double X, double Z, double R)[] tents = [(-17.5, -2, 1.5), (-16, 9, 1.75), (-3.5, 15.5, 1.45), (3.5, -11, 1.6), (12.5, -7, 1.35)];
        for (var i = 0; i < tents.Length; i++)
        {
            var (x, z, r) = tents[i];
            var turn = M.Atan2(-z * 0.6 - 1, -x * 0.6);
            var fr = At(x, z, turn);
            var cloth = Mix(hide, Hexed(c.Cloth[D.Mod(i, c.Cloth.Length)]), 0.55);
            double tall = r * 1.35;
            o.Begin(fr, Surf.Cloth);
            o.Lathe(fr, 0, 0, [(r, 0), (r * 1.02, tall * 0.28), (r * 0.86, tall * 0.55), (r * 0.52, tall * 0.8), (r * 0.16, tall * 0.98), (0, tall)], 12, cloth, turn: M.PI / 12, ribs: cloth * 0.86);
            o.Of = Surf.Cloth;
            o.Lathe(fr, 0, 0, [(r * 1.035, tall * 0.24), (r * 1.05, tall * 0.34)], 12, Mix(cloth, bone, 0.75), turn: M.PI / 12);
            // Costillas por fuera, que se cruzan arriba.
            for (var k = 0; k < 6; k++)
            {
                double a = (k + 0.5) * M.PI / 3, ca = M.Cos(a), sa = M.Sin(a);
                (double, double, double) Q(double q, double h) => (ca * r * q, sa * r * q, tall * h);
                o.Tube(fr, Q(1.1, 0), Q(1.08, 0.3), 0.06, 0.055, bone, Surf.Bark, 5);
                o.Tube(fr, Q(1.08, 0.3), Q(0.72, 0.72), 0.055, 0.045, bone, Surf.Bark, 5);
                o.Tube(fr, Q(0.72, 0.72), Q(-0.12, 1.16), 0.045, 0.015, bone, Surf.Bark, 5);
            }
            // La puerta: un arco hundido con su cortina y la luz de adentro.
            o.Of = Surf.Cloth;
            o.Box(fr, r * 0.98, 0, 0.1, 0.36, 0, 0.8, cloth * 0.55);
            o.Of = Surf.Plain;
            o.Box(fr, r * 1.05, 0.06, 0.05, 0.2, 0.02, 0.68, Vector3.Create(0.5, 0.26, 0.09));
            o.Of = Surf.Wood;
            foreach (var s in new[] { -1, 1 }) o.Box(fr, r * 1.07, s * 0.38, 0.05, 0.05, 0, 0.9, wood);
            o.Box(fr, r * 1.07, 0, 0.06, 0.46, 0.86, 0.95, wood);
            o.Shade();
            Solid(x, z, r, tall);
            _taken.Add((x, z, r + 0.5));
        }
        // La huerta la dibuja y la cuida la granja (`granja.md` §4.8); aquí, su lugar y su borde.
        foreach (var bed in Beds)
        {
            var cells = new List<long>();
            for (long i = 0; i < BedWide; i++) for (long j = 0; j < BedDeep; j++) cells.Add(PlotRules.Key(i, j));
            foreach (var e in BedBorder.Of(cells).Fence)
            {
                var (p, along, across) = BedCell(bed, PlotRules.Key(e.I, e.J));
                var side = p + along * (e.Dx * 0.35) + across * (e.Dz * 0.35);
                double tall = BaseRules.Cell + 2 * BedBorder.Radius;
                Solid(side.X, side.Z, BedBorder.Radius, tall, e.Dx != 0 ? across : along, BedBorder.AxisY - tall / 2);
            }
            _taken.Add((bed.X, bed.Z, 1.9));
        }
        // Secadero de pieles y pescado.
        foreach (var (x, z, turn) in new[] { (-9.5, 1.5, 1.4), (5.5, -7.6, 0.2) })
        {
            var fr = At(x, z, turn);
            o.Begin(fr, Surf.Wood);
            foreach (var s in new[] { -1.0, 1.0 })
            {
                o.Beam(fr, (-0.35, s * 1.1, 0), (0.05, s * 1.1, 1.35), 0.045, wood); o.Beam(fr, (0.35, s * 1.1, 0), (-0.05, s * 1.1, 1.35), 0.045, wood);
            }
            o.Beam(fr, (0, -1.25, 1.25), (0, 1.25, 1.25), 0.04, wood);
            for (var i = 0; i < 4; i++)
            {
                double b = -0.8 + i * 0.52, h = Roll(0.5, 0.75);
                var col = Mix(hide, Hexed(c.Cloth[D.Mod(i, c.Cloth.Length)]), i % 2 * 0.7);
                foreach (var s in new[] { 1.0, -1.0 }) { o.Of = Surf.Cloth; o.Quad4(fr, (0.045 * s, b - 0.2, 1.24), (0.045 * s, b + 0.2, 1.24), (0.045 * s, b + 0.16, 1.24 - h), (0.045 * s, b - 0.17, 1.24 - h * 0.92), fr.F * s, col); }
            }
            o.Shade();
            _taken.Add((x, z, 1.5));
        }
        // El fuego del medio y sus troncos para sentarse.
        {
            var fr = At(-11, -9.5, 0.4);
            o.Begin(fr, Surf.Stone);
            for (var k = 0; k < 9; k++) { double a = k * M.PI * 2 / 9; o.Of = Surf.Stone; o.Prism(fr, M.Cos(a) * 0.55, M.Sin(a) * 0.55, 0.17, 0.11, 0, Roll(0.14, 0.24), _look._rock * Roll(0.6, 0.9), 5, a); }
            for (var k = 0; k < 5; k++) { double a = k * M.PI * 2 / 5; o.Beam(fr, (M.Cos(a) * 0.36, M.Sin(a) * 0.36, 0.04), (0, 0, 0.42), 0.05, wood * 0.6); }
            for (var k = 0; k < 4; k++) { double a = k * M.PI / 2 + 0.5; o.Tube(fr, (M.Cos(a) * 1.5 - M.Sin(a) * 0.6, M.Sin(a) * 1.5 + M.Cos(a) * 0.6, 0.16), (M.Cos(a) * 1.5 + M.Sin(a) * 0.6, M.Sin(a) * 1.5 - M.Cos(a) * 0.6, 0.16), 0.17, 0.16, wood * 1.5, Surf.Bark, 8); }
            o.Shade();
            _taken.Add((-11, -9.5, 2.2));
        }
        // Bultos amarrados: el pueblo viaja.
        foreach (var (x, z) in new[] { (-5.5, 4.5), (6.0, 4.8), (-14.0, -6.2) })
        {
            var fr = At(x, z, Roll(0, 6));
            o.Begin(fr, Surf.Cloth);
            for (var i = 0; i < 4; i++)
            {
                double a = (i % 2 - 0.5) * 0.62, b = (i / 2 - 0.5) * 0.62, g = Roll(0.26, 0.34), h = Roll(0.4, 0.62);
                o.Of = Surf.Cloth;
                o.Lathe(fr, a, b, [(g * 0.85, 0), (g * 1.1, h * 0.35), (g, h * 0.72), (g * 0.35, h * 0.92), (g * 0.5, h * 1.08)], 8, Mix(hide, Hexed(c.Cloth[D.Mod(i, c.Cloth.Length)]), 0.35) * Roll(0.8, 1.1));
            }
            o.Shade();
            Solid(x, z, 0.55, 0.6);
            _taken.Add((x, z, 1));
        }
    }

    /// <summary>El monte del lomo: los mismos árboles del mundo, los que le van a cada especie.</summary>
    void Wood()
    {
        Vector3 plain = Vector3.Create(1, 1, 1), snow = Vector3.Create(1.7, 1.75, 1.9), dry = Vector3.Create(2.2, 1.0, 0.7), sky = Vector3.Create(1.2, 1.15, 2.2);
        var l = _look._look;
        (PlantKind Kind, Vector3 Tint, int Count)[] trees =
            l == ColossusKind.Escarcha ? [(PlantKind.Pine, snow, 26), (PlantKind.Pine, plain, 8)] :
            l == ColossusKind.Arboleda ? [(PlantKind.Pine, plain, 26), (PlantKind.TallForest, plain, 14)] :
            l == ColossusKind.Cresta ? [(PlantKind.Pine, plain, 22), (PlantKind.Birch, plain, 8)] :
            l == ColossusKind.Duna ? [(PlantKind.Oak, dry, 9), (PlantKind.Birch, dry, 7)] :
            l == ColossusKind.Isla ? [(PlantKind.Willow, plain, 14), (PlantKind.Oak, plain, 12)] :
            l == ColossusKind.Caracola ? [(PlantKind.Willow, Vector3.Create(1.0, 1.0, 1.4), 10)] :
            _kind.Realm == TitanRealm.Cielo ? [(PlantKind.Birch, sky, 16), (PlantKind.Willow, sky, 6)] :
            [(PlantKind.Oak, plain, 20), (PlantKind.Birch, plain, 12), (PlantKind.Pine, plain, 8)];
        foreach (var t in trees)
        {
            var plant = PlantGeneratorLib.BuildPlant(t.Kind, 5, 0);
            var copies = new List<float>();
            for (int i = 0, tries = 0; i < t.Count && tries < 900; tries++)
            {
                double a = Roll(0, 2 * M.PI), u = M.Sqrt(Roll(0.02, 0.92)), x = _hx * u * M.Sin(a), z = _hz * u * M.Cos(a), size = Roll(0.55, 0.95), dist = M.Sqrt(x * x + z * z);
                // En grupos: donde el musgo es hondo.
                if (Noise(x * 0.07 + 5, z * 0.07 + 31) < 0.45 || _kind.HasTown && dist < 17 || !Free(x, z, 2.2 * size) || M.Pow(x - _base.X, 2) + M.Pow(z - _base.Z, 2) < 400) continue;
                Put(copies, x, z, a * 7, size, t.Tint * Roll(0.88, 1.1));
                Solid(x, z, plant.TrunkRadius * size, plant.Height * size * 0.4);
                _taken.Add((x, z, 1.4 * size));
                i++;
            }
            Kinds.Add(new(Bake(plant.Lod0), [.. copies], true, false));
        }
    }

    static void Put(List<float> to, double x, double z, double turn, double size, Vector3 tint, double y = 0) =>
        to.AddRange([(float)x, (float)y, (float)z, (float)turn, (float)size, (float)tint.X, (float)tint.Y, (float)tint.Z]);

    /// <summary>La malla de un árbol del mundo con las marcas del material de los pueblos.</summary>
    static VillageMesh Bake(MeshArraysOfMeshArrays m)
    {
        var o = new VillageMeshBuilderBuilder();
        for (var i = 0; i < m.Positions.Length / 3; i++)
        {
            var bark = m.Colors[i * 4 + 3] < 0.5;
            var p = Vector3.Create(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]);
            o.Raw(p, Vector3.Create(m.Normals[i * 3], m.Normals[i * 3 + 1], m.Normals[i * 3 + 2]), Vector3.Create(m.Colors[i * 4], m.Colors[i * 4 + 1], m.Colors[i * 4 + 2]), bark ? Surf.Bark : Surf.Leaf, p.X + p.Z, p.Y);
        }
        foreach (var i in m.Indices) o._idx.Add((long)i);
        return o.Finish();
    }

    /// <summary>Pasto, matas, flores y piedras.</summary>
    void Small()
    {
        Vector3 up = Vector3.Create(0, 1, 0), grass = _green * 1.15, one = Vector3.Create(1, 1, 1);
        bool cold = _look._look == ColossusKind.Escarcha, dry = _look._look == ColossusKind.Duna;
        var clump = new VillageMeshBuilderBuilder();
        for (var i = 0; i < 8; i++)
        {
            double a = i * 2.4, q = 0.55 * M.Sqrt((i + 0.5) / 8), h = Roll(0.26, 0.52), lean = Roll(0.1, 0.26), t = a + Roll(-0.6, 0.6);
            Stem(clump, M.Cos(a) * q, M.Sin(a) * q, t, h, lean, 0.03, grass * 0.55, grass * Roll(0.95, 1.2));
        }
        var meadow = new List<float>();
        double area = M.PI * _hx * _hz;
        var tufts = (int)M.Min(area * (dry ? 0.12 : 0.7), 15000);
        for (var i = 0; i < tufts; i++)
        {
            double a = Roll(0, 2 * M.PI), u = M.Sqrt(_rng.NextDouble()) * 0.97, x = _hx * u * M.Sin(a), z = _hz * u * M.Cos(a);
            if (Soil(x, z).Moss < Roll(0.2, 0.7) || !Free(x, z, 0.1) && !(_kind.HasTown && x * x + z * z < Camp * Camp && Trail(x, z) > 0.9 && (M.Abs(x) > ColossusTown.HalfX + 0.4 || M.Abs(z) > ColossusTown.HalfZ + 0.4))) continue;
            Put(meadow, x, z, Roll(0, 6.28), Roll(0.75, 1.35), one * (0.78 + 0.4 * Noise(x * 0.16, z * 0.16)));
        }
        Kinds.Add(new(clump.Finish(), [.. meadow], false, true));

        // Matas redondas de hojas y, en las flores, un punto de color.
        Vector3 petal = cold ? Vector3.Create(0.5, 0.75, 1.0) : _kind.Realm == TitanRealm.Cielo ? Vector3.Create(0.75, 0.6, 1.0) : dry ? Vector3.Create(0.95, 0.45, 0.15) : Vector3.Create(0.95, 0.75, 0.25);
        VillageMeshBuilderBuilder bush = new(), bloom = new();
        for (var i = 0; i < 60; i++)
        {
            double y = 1 - (i + 0.5) / 60 * 0.95, r = M.Sqrt(1 - y * y), a = i * 2.39996;
            var n = Vector3.Create(M.Cos(a) * r, y, M.Sin(a) * r);
            Petal(bush, n * Roll(0.5, 0.6), n, 0.25, Mix(grass * 0.42, grass * 1.05, y));
        }
        for (var i = 0; i < 4; i++)
        {
            double a = i * 1.7, q = 0.14 + 0.05 * i, h = Roll(0.28, 0.44);
            Stem(bloom, M.Cos(a) * q, M.Sin(a) * q, a, h, 0.03, 0.012, grass * 0.5, grass);
            for (var k = 0; k < 5; k++)
            {
                double b = k * M.PI * 2 / 5;
                var d = Vector3.Create(M.Cos(b), 0.35, M.Sin(b));
                Petal(bloom, Vector3.Create(M.Cos(a) * (q + 0.03), h, M.Sin(a) * (q + 0.03)) + d * 0.035, up, 0.05, petal);
            }
        }
        void Spread(VillageMeshBuilderBuilder mesh, int count, double r, double s0, double s1, bool shadow, bool near, bool solid = false, Vector3 tint = null)
        {
            var copies = new List<float>();
            for (int i = 0, tries = 0; i < count && tries < count * 12; tries++)
            {
                double a = Roll(0, 2 * M.PI), u = M.Sqrt(_rng.NextDouble()) * 0.96, x = _hx * u * M.Sin(a), z = _hz * u * M.Cos(a), size = Roll(s0, s1);
                if (!Free(x, z, r * size)) continue;
                Put(copies, x, z, Roll(0, 6.28), size, (tint ?? one) * Roll(0.8, 1.15));
                if (solid) Solid(x, z, r * size * 0.8, r * size * 1.5);
                if (r > 0.3) _taken.Add((x, z, r * size * 0.8));
                i++;
            }
            Kinds.Add(new(mesh.Finish(), [.. copies], shadow, near));
        }
        Spread(bush, dry ? 40 : 130, 0.6, 0.6, 1.7, true, false);
        Spread(bloom, dry ? 60 : 420, 0.2, 0.8, 1.4, false, true);
        // Piedras de placa quebrada; en el de hielo, cristales; en el mar, coral.
        var rock = new VillageMeshBuilderBuilder();
        var f = new Frame(Vector3.Create(0, 0, 0), Vector3.Create(1, 0, 0), Vector3.Create(0, 0, 1), up);
        rock.Begin(f, Surf.Stone);
        if (cold)
            for (var i = 0; i < 6; i++) { double a = i * 1.1, h = Roll(0.8, 2.6); rock.Tube(f, (M.Cos(a) * 0.3, M.Sin(a) * 0.3, -0.1), (M.Cos(a) * (0.3 + h * 0.3), M.Sin(a) * (0.3 + h * 0.3), h), 0.24, 0.02, _look._rock * Roll(0.8, 1.1), Surf.Plain, 6); }
        else if (_kind.Realm == TitanRealm.Mar)
            for (var i = 0; i < 9; i++) { double a = i * 0.7, h = Roll(0.6, 1.5), q = 0.35 * h; rock.Tube(f, (0, 0, 0), (M.Cos(a) * q, M.Sin(a) * q, h * 0.6), 0.13, 0.09, Vector3.Create(0.75, 0.3, 0.28), Surf.Plain, 6); rock.Tube(f, (M.Cos(a) * q, M.Sin(a) * q, h * 0.6), (M.Cos(a + 0.5) * q * 1.4, M.Sin(a + 0.5) * q * 1.4, h), 0.09, 0.05, Vector3.Create(0.95, 0.5, 0.42), Surf.Plain, 6); }
        else
            for (var i = 0; i < 4; i++) { double a = i * 1.9; rock.Of = Surf.Stone; rock.Prism(f, M.Cos(a) * 0.42, M.Sin(a) * 0.42, Roll(0.4, 0.62), Roll(0.18, 0.3), -0.1, Roll(0.4, 1.15), Mix(_look._rock, _look._plate, Roll(0, 0.6)) * 0.8, 6, a); }
        rock.Shade();
        Spread(rock, 46, 0.8, 0.5, 1.6, true, false, solid: true);
    }

    static void Stem(VillageMeshBuilderBuilder o, double x, double z, double turn, double h, double lean, double w, Vector3 root, Vector3 tip)
    {
        Vector3 d = Vector3.Create(M.Cos(turn), 0, M.Sin(turn)), s = Vector3.Create(-d.Z, 0, d.X), at = Vector3.Create(x, 0, z), n = Vector3.Create(0, 1, 0) + d * 0.25;
        n.Normalize();
        long V(double t, double side) => o.Raw(at + d * (lean * t * t) + Vector3.Create(0, h * t, 0) + s * (w * side * (1 - t * 0.55)), n, Mix(root, tip, t), Surf.Grass, side, t * t * h);
        long a0 = V(0, -1), b0 = V(0, 1), a1 = V(0.55, -1), b1 = V(0.55, 1), top = V(1, 0);
        foreach (var q in new[] { (a0, b0, b1), (a0, b1, a1), (a1, b1, top) }) o._idx.AddAll(DartList<long>.Of(new[] { q.Item1, q.Item2, q.Item3, q.Item3, q.Item2, q.Item1 }));
    }

    static void Petal(VillageMeshBuilderBuilder o, Vector3 at, Vector3 n, double size, Vector3 col)
    {
        var s = Vector3.Create(-n.Z, 0.12, n.X + 1e-3);
        s.Normalize();
        var d = n.Cross(s);
        long V(Vector3 p, double k) => o.Raw(p, n, col * k, Surf.Leaf, p.X, p.Y);
        long a = V(at - d * size, 0.85), b = V(at + s * (size * 0.55) + n * (size * 0.1), 1), c = V(at + d * size + n * (size * 0.45), 1.12), e = V(at - s * (size * 0.55) + n * (size * 0.1), 0.95);
        foreach (var q in new[] { (a, b, c), (a, c, e) }) o._idx.AddAll(DartList<long>.Of(new[] { q.Item1, q.Item2, q.Item3, q.Item3, q.Item2, q.Item1 }));
    }
}

static class ColossusTownColors
{
    public static Vector3 Linear(long hex)
    {
        static double L(long c) => M.Pow(c / 255.0, 2.2);
        return Vector3.Create(L(hex >> 16 & 255), L(hex >> 8 & 255), L(hex & 255));
    }
}
