#nullable disable
using System.Threading.Tasks;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>
/// `--foto-gente &lt;carpeta&gt;` (`aldeas_y_liga.md` §18): va a un pueblo de cada
/// raza a mediodía y retrata a su gente, quieta y andando.
/// `ALAS_FOTO_RAZAS=0,3` elige cuáles.
/// </summary>
public class GentePhoto
{
    public static string Dir;
    static GentePhoto _run;
    WorldGame _g;
    VillageController _v;
    double _clock;
    Vector3 _eye, _look;

    public static void Start(WorldGame game, VillageController villages)
    {
        if (Dir is null || _run is not null) return;
        D.Unawaited((_run = new GentePhoto { _g = game, _v = villages }).Go());
    }

    async Task Go()
    {
        var previous = _g.OnBuildFrame;
        _g.OnBuildFrame = dt =>
        {
            previous?.Invoke(dt);
            _clock += dt * _g.DebugTimeScale;
            if (_eye is not null) _g.FollowOverride(_eye, (_look - _eye).Normalized(), 1.0);
        };
        while (_v.World is null || _g.LocalState.Mounted || _g.LocalState.Rider.Mode != MotionMode.Grounded) await Wait(200);
        await Wait(3000);
        try { await All(); }
        catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        Write("estado.txt", "fin");
    }

    async Task All()
    {
        if (_g.BirdOut) _g.StoreBird();
        var cc = CreatureController.Live;
        if (cc?.DebugCompanion is not null) cc.ToggleCompanion();
        var only = System.Environment.GetEnvironmentVariable("ALAS_FOTO_RAZAS")?.Split(',');
        if (only is null) await Row();
        foreach (var f in _v.World.Roster.All)
        {
            if (!f.Alive || only is null || System.Array.IndexOf(only, f.Id.ToString()) < 0) continue;
            Village at = null;
            foreach (var v in _v.World.Villages)
                if (v.Folk == f.Id && v.People.Length >= 3 && (at is null || Worth(v) > Worth(at))) at = v;
            if (at is null) { Log($"{f.Name}: sin pueblo"); continue; }
            Log($"{f.Name}: {at.Name}, {at.People.Length} personas");
            var (e1, e2) = at.Basis;
            _eye = null;
            Put(at.Direction * _g.Config.Radius + e1 * 5.0);
            await Game(0.3);
            _g.SetHour(14);
            await Game(6);
            {
                // El pueblo desde arriba, con el sol a la espalda, y la plaza a la altura de los ojos.
                var up = at.Direction;
                var sun = Flat(Sun, up);
                var mid = up * (at.Ground + _g.Config.Radius * (at.Ground < _g.Config.Radius * 0.5 ? 1 : 0));
                foreach (var (name, away, high) in new[] { ("lejos", 15.0, 7.0), ("plaza", 5.0, 1.3) })
                {
                    var e = mid + sun * away;
                    var d = e.Normalized();
                    _eye = d * System.Math.Max(mid.Length + high, _g.FlightWorld.FloorRadius(d) + 0.6);
                    _look = mid + up * 1.0;
                    await Game(0.6);
                    await Shot($"{f.Id}_{name}");
                    // Para medir (`WL_PARTES`): la vista quieta tantos segundos.
                    if (double.TryParse(System.Environment.GetEnvironmentVariable("ALAS_FOTO_QUIETO"), out var still)) await Wait((int)(still * 1000));
                }
            }
            if (System.Environment.GetEnvironmentVariable("ALAS_FOTO_CASAS") == "1") continue;
            for (var k = 0; k < 2; k++)
            {
                // A las seis de la tarde van todos camino a la plaza.
                if (k == 1) { _g.SetHour(18.1); await Game(0.6); }
                Person who = null;
                double best = 0;
                foreach (var p in _v._people)
                    if (p.Village == at && p.Visible && p.Fade > 0.9 && (k == 1) == p.Walks && Clear(p) is var c && c > best) (who, best) = (p, c);
                if (who is null) { Log($"  sin nadie {(k == 1 ? "andando" : "quieto")}"); continue; }
                var up = who.At.Normalized();
                var sun = Flat(Sun, up);
                if (k == 0) { Put(who.At + sun * 2.2); await Game(1.5); }
                var to = k == 0 ? sun : Flat(who.Face, up);
                var side = up.Cross(to);
                View(who, to * 1.15 + side * 0.4, 0.36, 0.26);
                await Game(0.05);
                await Shot($"{f.Id}_{(k == 0 ? "retrato" : "andando")}");
                if (k != 0) continue;
                View(who, to * 3.6 + side * 2.6, 1.0, 0.3);
                await Game(0.3);
                await Shot($"{f.Id}_pueblo");
            }
        }
    }

    /// <summary>Todas las razas vivas en fila sobre el prado: quietas, andando y trabajando.</summary>
    async Task Row()
    {
        _g.SetHour(10);
        var roster = _v.World.Roster;
        var root = new Node(name: "fila");
        _g.Scene.Add(root);
        var crowd = new FolkCrowd(root, roster);
        var up = _g.LocalState.Rider.Position.Normalized();
        var sun = Flat(Sun, up);
        var side = up.Cross(sun);
        var mid = _g.LocalState.Rider.Position + sun * 4.0;
        List<(int Slot, Vector3 At)> all = [];
        long[] cloth = [0x3f6f9a, 0xa8483a, 0x6a5a8a];
        var folks = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(roster.All, f => f.Alive));
        for (var i = 0; i < folks.Length; i++)
            for (var k = 0; k < 3; k++)
            {
                // Un id que dé ese vestuario.
                var id = k == 2 ? "sabio" : null;
                for (var n = 0; id is null; n++) if ((int)FolkForm.DressOf($"fila{i}:{n}", false) == k) id = $"fila{i}:{n}";
                var d = (mid + side * ((folks.Length / 2.0 - 0.5 - i) * 1.15 + (1 - k) * 0.34) - sun * (k == 1 ? 0.25 : 0)).Normalized();
                all.Add((crowd.Add(folks[i].Id, id, k == 2, cloth[(k + i) % 3]), d * _g.FlightWorld.FloorRadius(d)));
            }
        double phase = 0;
        int act = 0;
        var before = _g.OnBuildFrame;
        var m = new Matrix4(default(Matrix4.CtorZero));
        _g.OnBuildFrame = dt =>
        {
            before?.Invoke(dt);
            phase += dt * _g.DebugTimeScale * (act == 1 ? 8 : act == 2 ? 3.2 : 0.8);
            foreach (var (slot, at) in all)
            {
                if (!crowd.Ready(slot)) continue;
                double k = VillageScale.K;
                m.SetColumn(0, Vector4.Create(side.X * k, side.Y * k, side.Z * k, 0));
                m.SetColumn(1, Vector4.Create(up.X * k, up.Y * k, up.Z * k, 0));
                m.SetColumn(2, Vector4.Create(sun.X * k, sun.Y * k, sun.Z * k, 0));
                m.SetColumn(3, Vector4.Create(at.X, at.Y, at.Z, 1));
                crowd.Set(slot, m, phase + slot, act == 1, act == 2, dt);
            }
        };
        _g.LocalState.Rider.Position.Sub(sun * 6.0);
        _look = mid + up * 0.1;
        _eye = mid + sun * 5.6 + up * 1.5;
        await Game(3);
        await Shot("a_fila");
        for (var i = 0; i < folks.Length; i++)
        {
            var c = all[i * 3 + 1].At;
            act = i % 3;
            _look = c + up * 0.27 - side * 0.0;
            _eye = c + sun * 0.95 + side * 0.2 + up * 0.42;
            await Game(0.9);
            await Shot($"b_{folks[i].Id}_{act}");
        }
        _g.OnBuildFrame = before;
        _g.Scene.Remove(root);
    }

    // El más vistoso: con torre, y no tan grande que no quepa en la foto.
    static double Worth(Village v)
    {
        double w = System.Math.Min(v.People.Length, 20) * 0.1;
        foreach (var b in v.Buildings) if (b.Kind == BuildingKind.Tower) w += 5;
        return v.Kind == VillageKind.Ruin ? -1 : System.Math.Min(w, 6);
    }

    // Hacia dónde está el sol.
    Vector3 Sun => _g.SunDirection;

    static Vector3 Flat(Vector3 v, Vector3 up)
    {
        var f = v - up * v.Dot(up);
        if (f.Length2 < 1e-6) f = up.Cross(Vector3.Create(0, 1, 0));
        f.Normalize();
        return f;
    }

    // Lo despejado: lejos de los demás y de las casas.
    double Clear(Person p)
    {
        double c = 4;
        var (e1, e2) = p.Village.Basis;
        var q = p.At - p.Village.Direction * p.At.Length;
        foreach (var b in p.Village.Buildings)
        {
            double du = q.Dot(e1) - b.U, dv = q.Dot(e2) - b.V;
            c = System.Math.Min(c, System.Math.Sqrt(du * du + dv * dv) - b.Width * 0.5);
        }
        return c;
    }

    void View(Person who, Vector3 off, double high, double look)
    {
        var up = who.At.Normalized();
        var e = who.At + off;
        var d = e.Normalized();
        _eye = d * System.Math.Max(who.At.Length + high, _g.FlightWorld.FloorRadius(d) + 0.3);
        _look = who.At + up * look;
    }

    void Put(Vector3 near)
    {
        var me = _g.LocalState.Rider;
        var d = near.Normalized();
        me.Position.SetFrom(d * (_g.FlightWorld.FloorRadius(d) + 0.12));
        me.Speed = 0;
        me.Climb = 0;
        me.Mode = MotionMode.Grounded;
    }

    static Task Wait(long ms) => DartFuture.Delayed(new DartDuration(milliseconds: ms));
    async Task Game(double s) { double to = _clock + s; while (_clock < to) await Wait(4); }
    async Task Shot(string name)
    {
        _g.DebugTimeScale = 0;
        await Wait(60);
        Write("estado.txt", name);
        await Wait(600);
        _g.DebugTimeScale = 1;
    }
    static void Write(string file, string text) => new DartFile($"{Dir}/{file}").WriteAsStringSync(text);
    static void Log(string s) => new DartFile($"{Dir}/medidas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
}
