#nullable disable
namespace Worldloom.Features.Digging.Presentation;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` con `ALAS_FOTO_GRUTA=1` (`cuevas_v2.md` §15): la boca,
/// la garganta, la caverna y su lago, desde los ojos del viajero y con su
/// antorcha. `ALAS_FOTO_GRUTA=lago` busca una con lago. `ALAS_FOTO_GRUTA=paseo`
/// no saca fotos: camina de la boca al lago a paso de viajero, para medir los
/// cuadros (`WL_PARTES`) sin los saltos de lugar.
/// </summary>
public sealed class GrutaPhoto(DigController c)
{
    public static readonly string Mode = DartPlatform.Environment["ALAS_FOTO_GRUTA"];
    public static bool Wanted => Mode is not null;
    /// <summary>Guarda la pantalla en un archivo (lo pone `Juego`).</summary>
    public static System.Action<string> Save = _ => { };
    readonly List<(string Name, Vector3 Stand, Vector3 Eye, Vector3 Look, bool Lamp)> _plan = [];
    double _clock, _at, _quiet;
    int _shot = -1;
    long _builds;
    Vector3[] _walk;
    double _gone, _told;
    int _frames;
    readonly System.Collections.Generic.Dictionary<string, double> _laps = [];
    bool _hooked;
    (string Name, Vector3 Stand, Vector3 Eye, Vector3 Look, bool Lamp)? _now;

    public void Tick(double dt)
    {
        _clock += dt;
        if (_clock < 14 || c.Game.LocalState.Mounted || c._field is null) return;
        if (!_hooked)
        {
            _hooked = true;
            Hook();
            c.Game.SetHour(11.0);
            WeatherRig.PhotoCoverage = 0.0;
            c.Camp.HudVisible.Value = false;
            if (!Plan()) { End("sin cuevas cerca"); return; }
            Next();
        }
        if (Mode == "paseo") { Stroll(dt); return; }
        var s = _plan[_shot];
        double t = _clock - _at;
        // En el agua se lo suelta: ahí manda la física.
        if (t > 8 && t - dt <= 8) System.IO.File.AppendAllText($"{DigController.CavePhotoDir}/gruta.txt", $"{s.Name}: densidad en los ojos {c._density(s.Stand + Up(s.Stand) * 0.5):0.00}, secciones {c._secs.Length}\n");
        bool free = s.Name.StartsWith("nado") && t > 2;
        if (!free) c.Game.Carry(s.Stand + s.Stand.Normalized() * (TravelerBody.FeetBelowCenter + 0.05) - c.Game.LocalState.Rider.Position);
        if (c.SectionBuilds != _builds) { _builds = c.SectionBuilds; _quiet = t; }
        if (t < 9 || (t < 30 && t - _quiet < 2)) return;
        if (free)
        {
            var b = c.Game.LocalState.Rider;
            var d = b.Position.Normalized();
            var w = c.Game.FlightWorld;
            System.IO.File.AppendAllText($"{DigController.CavePhotoDir}/gruta.txt", $"{s.Name}: {b.Mode}, en agua {b.InWater}, a flote {b.Afloat}, a {b.Position.Length - w.SurfaceRadius(d):0.00} u de la superficie y {b.Position.Length - w.FloorRadius(d):0.00} del fondo\n");
        }
        if (System.Environment.GetEnvironmentVariable("ALAS_FOTO_RAYOS") == "1") Rays(s.Name);
        Save($"{DigController.CavePhotoDir}/{s.Name}.png");
        Next();
    }

    // Mapa de hasta dónde hay aire en cada dirección de la foto (u): para saber si
    // lo negro es un pasillo (`cuevas_v2.md` §15.9) o una pared que no se dibujó.
    void Rays(string name)
    {
        var (eye, look) = (c.Game.CameraPosition, c.Game.CameraLook);
        var right = look.Cross(Up(eye)).Normalized();
        var up = right.Cross(look);
        double tan = System.Math.Tan(c.Game.FovY / 2);
        var rows = new System.Text.StringBuilder($"{name} cascara {c._shellNow:0.0}\n");
        for (var y = 0; y < 45; y++)
        {
            for (var x = 0; x < 80; x++)
            {
                var d = (look + right * (((x + 0.5) / 40 - 1) * tan * 16 / 9) + up * ((1 - (y + 0.5) / 22.5) * tan)).Normalized();
                var far = 0.3;
                while (far < 60 && c._density(eye + d * far) <= 0) far += 0.1;
                rows.Append($"{far:0.0} ");
            }
            rows.Append('\n');
        }
        System.IO.File.WriteAllText($"{DigController.CavePhotoDir}/{name}_rayos.txt", rows.ToString());
    }

    // 5 s quieto en la boca (que cargue) y a 1,6 u/s hasta el lago; ahí, 6 s más.
    void Stroll(double dt)
    {
        SubLaps.Sink ??= (name, ms) => _laps[name] = _laps.GetValueOrDefault(name) + ms;
        _frames++;
        if (_clock - _told > 3)
        {
            System.Console.WriteLine($"PASEO t={_clock:0} " + string.Join("  ", _laps.OrderByDescending(e => e.Value).Take(22).Select(e => $"{e.Key} {e.Value / _frames:0.00}")));
            _laps.Clear();
            (_told, _frames) = (_clock, 0);
        }
        if (_clock - _at > 5) _gone += dt * 1.6;
        double left = _gone;
        int i = 0;
        while (i < _walk.Length - 2 && left > _walk[i].DistanceTo(_walk[i + 1])) left -= _walk[i].DistanceTo(_walk[++i]);
        double leg = _walk[i].DistanceTo(_walk[i + 1]);
        var p = _walk[i] + (_walk[i + 1] - _walk[i]) * System.Math.Min(1, left / leg);
        var to = _walk[System.Math.Min(i + 3, _walk.Length - 1)];
        if (to.DistanceTo(p) < 0.5) to = p + (_walk[^1] - _walk[^2]);
        _now = ("paseo", p, p + Up(p) * 0.5, to + Up(to) * 0.4, true);
        c.Game.Carry(p + Up(p) * (TravelerBody.FeetBelowCenter + 0.05) - c.Game.LocalState.Rider.Position);
        if (left > leg + 6 * 1.6) End("fin");
    }

    void Next()
    {
        (_shot, _at, _quiet) = (_shot + 1, _clock, 0);
        if (_shot >= _plan.Count) { End("fin"); return; }
        _now = _plan[_shot];
    }

    void Hook()
    {
        var before = c.Game.OnBuildFrame;
        c.Game.OnBuildFrame = dt =>
        {
            before?.Invoke(dt);
            if (_now is not { } s) return;
            if (c.Game.FirstPersonAmount > 0.5) c.Game.Zoom(1.0);
            c.Game.FollowOverride(s.Eye, (s.Look - s.Eye).Normalized(), 1.0);
        };
        c.Camp.LightHooks.Add(l =>
        {
            if (_now is not { Lamp: true } s) return;
            var o = l.Ask(this);
            o.Position.SetFrom(s.Stand + s.Stand.Normalized() * 0.7);
            o.Range = 8.0;
            o.Color.SetValues(1.0, 0.62, 0.3);
            o.Intensity = 4.5;
        });
    }

    static Vector3 Up(Vector3 p) => p.Normalized();

    bool Plan()
    {
        var f = c._field;
        var me = c._me.Normalized() * f.Sea;
        long i0 = D.Floor(me.X / 90), j0 = D.Floor(me.Y / 90), k0 = D.Floor(me.Z / 90);
        Grotto best = null;
        double near = double.PositiveInfinity;
        for (long i = -9; i <= 9; i++)
            for (long j = -9; j <= 9; j++)
                for (long k = -9; k <= 9; k++)
                {
                    if (f.EntranceSite(i0 + i, j0 + j, k0 + k) is not { } site) continue;
                    double d = site.DistanceToSquared(me);
                    if (d >= near || f.GrottoOf(site) is not { } g || (Mode is "lago" or "paseo" && !g.Wet)) continue;
                    (near, best) = (d, g);
                }
        if (best is null) return false;
        var path = f.PathOf(best).Select(Floor).ToArray();
        int n = path.Length;
        _walk = path[..^7];
        void See(string name, int at, int to, bool lamp)
        {
            var (a, b) = (path[at], path[System.Math.Min(to, n - 1)]);
            _plan.Add((name, a, a + Up(a) * 0.5, b + Up(b) * 0.4, lamp));
        }
        var ahead = path[System.Math.Min(3, n - 1)] - path[0];
        ahead = (ahead - Up(path[0]) * ahead.Dot(Up(path[0]))).Normalized();
        var outside = path[0] - ahead * 7;
        double over = System.Math.Max((outside + Up(outside) * 4).Length, c.SurfaceAt(Up(outside)) + 2);
        _plan.Add(("boca", Up(outside) * c.SurfaceAt(Up(outside)), Up(outside) * over, path[0] + Up(path[0]) * 0.6, false));
        See("garganta", n / 3, n / 3 + 3, true);
        See("garganta_honda", n * 2 / 3, n * 2 / 3 + 4, false);
        // La caverna, desde donde se abre y desde el medio.
        var end = path[^8];
        var cave = Floor(best.Cavern);
        var side = Up(cave).Cross(cave - end).Normalized();
        _plan.Add(("caverna_llegar", end, end + Up(end) * 0.5, cave + Up(cave) * 3, true));
        _plan.Add(("caverna_sin_antorcha", end, end + Up(end) * 0.5, cave + Up(cave) * 3, false));
        var shore = Floor(best.Cavern + (end - cave) * 0.62);
        _plan.Add(("caverna_costado", shore, shore + Up(shore) * 0.5, cave + side * 9 + Up(cave) * 2, true));
        _plan.Add(("lago", shore, shore + Up(shore) * 0.6, cave + Up(cave) * 0.2, true));
        if (best.Wet)
        {
            var level = Up(cave) * f.WaterLevel(cave.X, cave.Y, cave.Z);
            var back = (shore - cave).Normalized();
            _plan.Add(("nado", level, level + back * 2.4 + Up(cave) * 0.7, level, true));
            _plan.Add(("nado_abajo", level, level + back * 2.4 - Up(cave) * 0.7, level - Up(cave) * 0.4, true));
        }
        _plan.Add(("caverna_alto", end, end + Up(end) * 1.2, cave + (cave - end) * 0.6 + Up(cave) * 5, true));
        if (DartPlatform.Environment["ALAS_FOTO_SOLO"] is { } only) _plan.RemoveAll(s => !only.Split(',').Any(s.Name.Contains));
        System.IO.Directory.CreateDirectory(DigController.CavePhotoDir);
        System.IO.File.WriteAllText($"{DigController.CavePhotoDir}/gruta.txt", $"a {System.Math.Sqrt(near):0} u; lago: {best.Wet}; {best.Length:0} x {best.Width:0} x {best.Height:0}\n");
        return true;
    }

    // Baja (o sube) hasta el piso de ese hueco.
    // Del campo y no de los trozos: a esa distancia todavía no están.
    Vector3 Floor(Vector3 p)
    {
        double solid(Vector3 q)
        {
            var f = VoxelGrid.FaceUv(q.Normalized());
            return DigOps.DensityWith(c._b.RadiusAt(f.Face, f.U, f.V), q.X, q.Y, q.Z, new DartList<DigOp>(), caves: c._field);
        }
        var u = p.Normalized();
        double r = p.Length;
        for (int i = 0; i < 80 && solid(u * r) > 0; i++) r += 0.1;
        for (int i = 0; i < 300 && solid(u * (r - 0.1)) <= 0; i++) r -= 0.1;
        return u * r;
    }

    static void End(string how) { System.IO.File.WriteAllText($"{DigController.CavePhotoDir}/estado.txt", how); System.Environment.Exit(0); }
}
