#nullable disable
namespace Worldloom.Features.Planet.Presentation;

/// <summary>
/// `--foto-macizo &lt;carpeta&gt;` (`worldgen.md` §22): la montaña grande desde lejos,
/// desde el aire, a pie y desde la cumbre, y sus columnas. Con `--terreno 1`, las mismas
/// vistas de la montaña más alta que ya hay cerca, para comparar. `medidas.txt` lleva lo
/// que tarda cada vista.
/// </summary>
public class MacizoPhoto
{
    public static string Dir;
    readonly List<(string Name, Vector3 Eye, Vector3 Look)> _shots = [];
    double _t; int _i = -1;

    public static void Start()
    {
        var run = new MacizoPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    static void Log(string s) => System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n");

    bool Tick(double dt)
    {
        var c = Worldloom.Features.Creatures.Presentation.CreatureController.Live;
        if (c is null || !c.Game.LoadTimes.ContainsKey("shaders")) return true;
        var g = c.Game; _t += dt;
        if (_i < 0)
        {
            if (_t < 4) return true;
            Plan(g); _i = 0; _t = 0;
        }
        var (name, eye, look) = _shots[_i];
        var up = eye.Normalized(); var r = g.LocalState.Rider;
        r.Position = up * (g.FlightWorld.SurfaceRadius(up) + 0.12); r.Speed = 0; r.Mode = MotionMode.Grounded;
        var to = look - eye; r.Forward = (to - up * to.Dot(up)).Normalized();
        g.PhotoCam = (eye, look); g.FollowOverride(eye, to.Normalized(), 1.0);
        if (CampController.Live is { } camp) camp.HideHands = () => true;
        if (_t < (_i == 0 ? 7 : 5)) return true;
        System.IO.File.WriteAllText($"{Dir}/estado.txt", name);
        if (_t < (_i == 0 ? 7.6 : 5.6)) return true;
        _t = 0;
        if (++_i < _shots.Count) return true;
        System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin");
        return false;
    }

    /// <summary>Una cordillera (§24): desde el inicio, desde el valle, desde el pie, desde el aire y desde la cumbre.</summary>
    void Chain(WorldGame g, Massif m, System.Func<Vector3, double> H, System.Func<Vector3, double, Vector3> On)
    {
        double rad = g.Config.Radius;
        Vector3 V((double X, double Y, double Z) p) => Vector3.Create(p.X, p.Y, p.Z).Normalized();
        var from = g.Config.Start is { } s0 ? s0.At : TerrainSampler.StartDirection;
        var top = V(m.Summit(from.X, from.Y, from.Z)); double high = H(top);
        // De la cumbre hacia el inicio, y a lo largo.
        var back = (from - top * from.Dot(top)).Normalized(); var side = top.Cross(back).Normalized();
        Vector3 By(double o, double w) => (top * rad + back * o + side * w).Normalized();
        Vector3 Peak(double f) => top * (rad + high * f);
        // Desde la cumbre, a lo largo de las demás.
        Vector3 Away1() { var (a1, b1, c1) = m.Direction(0, 0); var mid = V((a1, b1, c1)); return mid.DistanceTo(top) * rad > 600 ? On(mid, 0) : On(V(m.Direction(m.Half * 0.7, 0)), 0); }
        double low = double.MaxValue, mean = 0, tall = 0; int n = 0;
        for (double u = -m.Half; u <= m.Half; u += 60)
        {
            double best = 0;
            for (double v = -1300; v <= 1300; v += 50) best = System.Math.Max(best, H(V(m.Direction(u, v))));
            low = System.Math.Min(low, best); tall = System.Math.Max(tall, best); mean += best; n++;
        }
        Log($"cordillera de {2 * m.Half:0} u de largo: la línea de cumbres va de {low:0} a {tall:0} u, media {mean / n:0}; la espina, a {m.Away(from.X, from.Y, from.Z):0} u del inicio; la cumbre de enfrente, {high:0} u a {System.Math.Acos(System.Math.Clamp(top.Dot(from), -1, 1)) * rad:0} u; cargar {(g.LoadTimes.ContainsKey("montañas") ? g.LoadTimes["montañas"] : 0)} ms");
        _shots.Add(("1_inicio", On(from, 3), Peak(0.45)));
        _shots.Add(("2_valle", On(By(1750, 250), 25), Peak(0.45)));
        _shots.Add(("3_pie", On(By(1250, -200), 4), Peak(0.6)));
        _shots.Add(("4_aire", By(2100, 900) * (rad + 420), Peak(0.45)));
        _shots.Add(("5_largo", By(700, 1900) * (rad + high * 0.85), Peak(0.6)));
        _shots.Add(("6_cumbre", top * (rad + high + 3), Away1()));
        // Otras tres del mundo, desde su valle y desde arriba: no solo la del inicio (§24).
        var world = g.Config.Massifs; int shown = 0;
        for (int i = world.Length / 4; i < world.Length && shown < 3; i += System.Math.Max(1, world.Length / 4), shown++)
        {
            var o = world[i]; var side0 = V(o.Direction(0, 1900 * o.Scale)); if (H(side0) < 1) side0 = V(o.Direction(0, -1900 * o.Scale));
            var t0 = V(o.Summit(side0.X, side0.Y, side0.Z)); double h0 = H(t0);
            _shots.Add(($"{7 + shown}_otra", On(side0, 30 + 60 * shown), t0 * (rad + h0 * 0.45)));
            Log($"otra: {h0:0} u, tamaño {o.Scale:0.00}, {2 * o.Half:0} u de largo, a {System.Math.Acos(System.Math.Clamp(t0.Dot(from), -1, 1)) * rad:0} u del inicio");
        }
        if (System.Environment.GetEnvironmentVariable("MACIZO_SOLO") is { Length: > 0 } only) _shots.RemoveAll(q => !only.Contains(q.Name[0]));
        double cost = double.MaxValue; var sm = g.FlightWorld.Sampler;
        for (int k = 0; k < 4; k++)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 4000; i++) { var d = By(i % 63 * 6, i / 63 * 6); sm.Sample(d.X, d.Y, d.Z); }
            cost = System.Math.Min(cost, w.Elapsed.TotalMilliseconds / 4);
        }
        Log($"muestra en la cordillera: {cost:0.00} µs");
    }

    void Plan(WorldGame g)
    {
        var cfg = g.Config; var s = g.FlightWorld.Sampler; double rad = cfg.Radius;
        double H(Vector3 d) => System.Math.Max(0, s.Elevation(d.X, d.Y, d.Z) * cfg.MaxElevation);
        Vector3 On(Vector3 d, double lift) => d.Normalized() * (rad + H(d.Normalized()) + lift);
        Vector3 top; double high = 0;
        var m = cfg.Massifs is { Length: > 0 } all ? all[0] : null;
        if (m is { Half: > 0 }) { Chain(g, m, H, On); return; }
        var at = m is null ? TerrainSampler.StartDirection : Vector3.Create(m.X, m.Y, m.Z);
        Vector3 a = at.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized(), b = at.Cross(a);
        Vector3 Move(Vector3 c, double u, double v) => (c * rad + a * u + b * v).Normalized();
        top = at;
        // La cumbre: una rejilla y después más fino alrededor.
        double span = m is null ? 5000 : 700, step = span / 50;
        for (int pass = 0; pass < 3; pass++)
        {
            var c = top;
            for (double u = -span; u <= span; u += step) for (double v = -span; v <= span; v += step)
            {
                var d = Move(c, u, v); double h = H(d);
                if (h > high) (high, top) = (h, d);
            }
            span = step; step /= 8;
        }
        // Desde el lado del sol, a la mañana: la ladera se ve con luz y sombra.
        Vector3 Away(Vector3 c, double d, double way) => Move(c, System.Math.Cos(way) * d, System.Math.Sin(way) * d);
        double W = 0; double low = double.MaxValue;
        for (int i = 0; i < 24; i++)
        {
            // El lado más bajo y despejado de los que miran a la cumbre.
            double sum = 0; for (double d = 500; d <= 1500; d += 100) sum += H(Away(top, d, i * 0.2618)) * (d > 900 ? 2 : 1);
            // Con el sol de costado la ladera tiene luz y sombra.
            var from = (Away(top, 900, i * 0.2618) - top).Normalized(); var sun = g.SunDirection; sun = (sun - top * sun.Dot(top)).Normalized();
            double facing = from.Dot(sun); sum += System.Math.Abs(facing - 0.35) * 900;
            if (sum < low) (low, W) = (sum, i * 0.2618);
        }
        var mid = top * (rad + high * 0.5);
        _shots.Add(("1_lejos", On(Away(top, 760, W), 40), top * (rad + high * 0.62)));
        _shots.Add(("2_aire", Away(top, 620, W + 0.5) * (rad + high * 0.72), top * (rad + high * 0.6)));
        _shots.Add(("3_ladera", On(Away(top, 330, W), 1.5), top * (rad + high * 0.85)));
        _shots.Add(("4_cumbre", top * (rad + high + 2.5), On(Away(top, 900, W + 0.3), 0)));
        _shots.Add(("5_surcos", Away(top, 420, W + 1.2) * (rad + high * 1.05), On(Away(top, 190, W + 0.6), 0)));
        if (m is not null)
        {
            var (cu, cv) = m.Columns; var d0 = m.Direction(cu, cv); var t = Vector3.Create(d0.X, d0.Y, d0.Z);
            var outward = (t - at * t.Dot(at)).Normalized(); var side = t.Cross(outward).Normalized();
            Vector3 By(double o, double w) => (t * rad + outward * o + side * w).Normalized();
            _shots.Add(("6_columnas", On(By(300, 110), 9), t * (rad + 80)));
            _shots.Add(("7_columnas_pie", On(By(150, 60), 1.2), t * (rad + 95)));
            _shots.Add(("8_columnas_monte", By(330, 230) * (rad + 105), t * (rad + 70)));
        }
        // La hoya más cercana (§22.4): desde el aire, desde el borde y desde el fondo.
        Landmark hoya = null;
        foreach (var l in cfg.Atlas.Landmarks) if (l.Kind == LandmarkKind.Sinkhole) { hoya ??= l; if (l.Direction.Dot(TerrainSampler.StartDirection) > hoya.Direction.Dot(TerrainSampler.StartDirection)) hoya = l; }
        if (hoya is not null)
        {
            var (e1, e2) = AtlasBuilder._basis(hoya.Direction);
            Vector3 In(double way, double d) => (hoya.Direction * rad + (e1 * System.Math.Cos(hoya.D_ + way) + e2 * System.Math.Sin(hoya.D_ + way)) * d).Normalized();
            double rim = H(In(System.Math.PI, hoya.A * 1.3));
            _shots.Insert(0, ("01_hoya_aire", In(2.5, hoya.A * 2.6) * (rad + rim + hoya.A * 1.5), hoya.Direction * (rad + hoya.B + 12)));
            _shots.Insert(1, ("02_hoya_borde", On(In(2.7, hoya.A * 1.16), 2.2), In(0, hoya.A * 0.7) * (rad + hoya.B + (rim - hoya.B) * 0.45)));
            _shots.Insert(2, ("03_hoya_fondo", On(In(2.9, hoya.A * 0.52), 1.0), In(0, hoya.A * 0.8) * (rad + hoya.B + (rim - hoya.B) * 0.6)));
            Log($"hoya de {hoya.A:0} u de radio y {rim - hoya.B:0} u de hondo, a {System.Math.Acos(hoya.Direction.Dot(TerrainSampler.StartDirection)) * rad:0} u");
        }
        // `MACIZO_SOLO=0`: solo las que empiezan así.
        if (System.Environment.GetEnvironmentVariable("MACIZO_SOLO") is { Length: > 0 } only) _shots.RemoveAll(q => !only.Contains(q.Name[0]));
        Log($"cumbre {high:0} u, a {System.Math.Acos(System.Math.Clamp(top.Dot(TerrainSampler.StartDirection), -1, 1)) * rad:0} u del inicio; cargar la montaña {(g.LoadTimes.ContainsKey("montañas") ? g.LoadTimes["montañas"] : 0)} ms");
        // Lo que cuesta una muestra del suelo, en la montaña y en lo de siempre.
        foreach (var (name, c) in new[] { ("montaña", top), ("inicio", TerrainSampler.StartDirection) })
        {
            double best = double.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                var w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 4000; i++) { var d = Move(c, i % 63 * 6 - 190, i / 63 * 6 - 190); s.Sample(d.X, d.Y, d.Z); }
                best = System.Math.Min(best, w.Elapsed.TotalMilliseconds / 4);
            }
            Log($"muestra en {name}: {best:0.00} µs");
        }
    }
}
