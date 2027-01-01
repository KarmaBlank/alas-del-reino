#nullable disable
using System.Collections.Generic;
using System.Threading.Tasks;
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>
/// `--foto-vida &lt;carpeta&gt;` con `--prueba` (`vida_y_economia.md` §13.5): un pueblo
/// con herrero; su almacén, los puestos trabajando, el día entero, una falta de metal,
/// la entrega y lo que cambia. Anota qué pasó en `vida.txt`.
/// </summary>
public sealed class VidaPhoto
{
    public static string Dir;
    static VidaPhoto _run;
    WorldGame _g;
    double _clock;
    Vector3 _eye, _look;

    public static void Start() { if (Dir is not null && _run is null) D.Unawaited((_run = new VidaPhoto()).Go()); }
    static void Log(string t) { System.Console.WriteLine($"VIDA {t}"); System.IO.File.AppendAllText($"{Dir}/vida.txt", t + "\n"); }
    async Task Wait(double s) { double until = _clock + s; while (_clock < until) await Task.Delay(8); }

    async Task Go()
    {
        System.IO.Directory.CreateDirectory(Dir);
        while (CampController.Live?.Game.LoadTimes.ContainsKey("shaders") != true || TownController.Live is null || VillageController.Live?.World is null) await Task.Delay(200);
        _g = CampController.Live.Game;
        var before = _g.OnBuildFrame;
        _g.OnBuildFrame = dt => { before?.Invoke(dt); _clock += dt; if (_eye is not null) _g.FollowOverride(_eye, (_look - _eye).Normalized(), 1.0); };
        await Wait(4);
        try { await All(); } catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin");
        System.Environment.Exit(0);
    }

    async Task Shot(string name, double wait = 0.4)
    {
        await Wait(wait);
        Worldloom.Features.Digging.Presentation.GrutaPhoto.Save($"{Dir}/{name}.png");
        await Wait(0.25);
    }

    /// <summary>La charla y el comercio (`ui.md` §12.6), y que siga su camino sin saltos.</summary>
    async Task Talk(VillageController vc, TownController tc, Village at, Vector3 e1, System.Action<Vector3> put)
    {
        _eye = null; _g.SetHour(9.5); await Wait(1);
        void Key(LogicalKeyboardKey k) => vc.TalkKey(k);
        async Task Near(Person p) { put(p.At + p.At.Normalized().Cross(p.Face) * 0.9); await Wait(0.8); }
        Person Who(System.Func<Person, bool> ok) { foreach (var p in vc._people) if (p.Village == at && p.Visible && ok(p)) return p; return null; }
        vc._progress.Friendship.Clear();
        var trader = Who(p => p.PersonValue.Role == VillagerRole.Trader);
        await Near(trader);
        if (System.Environment.GetEnvironmentVariable("WL_TECLAS") is not null)
        {
            // Con teclas y mouse de verdad: anota cada cambio.
            string was0 = null;
            var stall = System.Linq.Enumerable.First(at.Buildings, b => b.Kind == BuildingKind.Market);
            var front0 = trader.At - (at.Direction + (trader.E1 * stall.U + trader.E2 * stall.V) / _g.Config.Radius) * _g.Config.Radius;
            put(trader.At + front0.Normalized() * 0.7); await Wait(1);
            for (int i = 0; i < 2000; i++)
            {
                var to = trader.At * (1 + 0.3 / trader.At.Length) - _g.CameraPosition;
                var flat = trader.At.Normalized(); var l = _g.CameraLook.Clone(); to.AddScaled(flat, -to.Dot(flat)); l.AddScaled(flat, -l.Dot(flat)); if (to.Normalized().Dot(l.Normalized()) > 0.985) break;
                _g.Look(8, 0); await Task.Delay(8);
            }
            for (double end = _clock + 32; _clock < end;)
            {
                await Task.Delay(8);
                var v = vc.Panel.Value;
                string now = v is null ? "jugando" : $"{(v.Deals ? "comercio" : v.Root ? "charla" : "página")} · {vc.Menu.Selected} {vc.Menu.Choices[vc.Menu.Selected].Label} · {v.Message} · entera {vc.LineWhole}";
                if (now != was0) Log($"{_clock:0.0} {now}");
                was0 = now;
            }
            return;
        }
        vc._open(trader, talk: true); await Shot("30_entra", 0.2); await Shot("31_charla", 3); Log($"borde del objetivo: {CampController.Live._outline?._a.Key ?? "nada"} {CampController.Live._outline?._a.Alpha:0.0}");
        foreach (var o in vc.Menu.Choices) Log($"opción: {o.Label} / {o.Detail} / {o.Ready}");
        long at2 = vc.Panel.Value.Options.Length;
        for (int i = 0; i < at2; i++) if (vc.Panel.Value.Options[i] == "Comerciar") { vc.Choose(i); break; }
        await Shot("32_comercio", 1);
        var d = vc.Menu.Choices[0].Deal; vc.Inventory().Add(d.Give, d.GiveCount * 2);
        vc.Choose(0); await Shot("33_cambiado", 0.6);
        Key(LogicalKeyboardKey.ArrowDown); await Shot("34_otra", 0.5);
        Key(LogicalKeyboardKey.Escape); await Shot("35_vuelve", 1);
        Key(LogicalKeyboardKey.Escape); Log($"cerrada: {vc.Panel.Value is null}");
        var was = trader.At.Clone(); double most = 0, c0 = _clock;
        while (_clock < c0 + 1) { await Task.Delay(8); double m = trader.At.DistanceTo(was); if (m > most && trader.Fade > 0.1) most = m; was = trader.At.Clone(); }
        Log($"mayor paso entre cuadros {most:0.000} u");
        await Shot("36_vuelve_el_juego", 0.2);
        _g.SetHour(10); await Wait(1);
        // Alguien que va andando: se para, y al terminar sigue sin saltos.
        for (int i = 0; i < 80; i++)
        {
            if (Who(p => p.Walks && p.Fade > 0.9) is not { } w) { await Wait(0.1); continue; }
            put(w.At + w.At.Normalized().Cross(w.Face) * 0.9); await Wait(0.3); vc._open(w, talk: true); await Shot("41_caminante", 1.5); await Wait(2);
            vc.Close(); var b = w.At.Clone(); double step = 0, gone = 0, c1 = _clock, c2 = _clock;
            while (_clock < c1 + 4) { await Task.Delay(4); double m = w.At.DistanceTo(b); if (_clock > c2) { if (m > 0.02) Log($"  paso {m:0.000} en {_clock - c2:0.000} s, a {_clock - c1:0.00} s, fundido {w.Fade:0.0}"); step = M.Max(step, m); gone += m; } c2 = _clock; b = w.At.Clone(); }
            Log($"caminante: a lo más {step:0.000} u, anduvo {gone:0.0} u, fundido {w.Fade:0.0}"); break;
        }
        tc.DebugNote(at, Good.Metal, -tc.Of(at).Life.Has(Good.Metal, vc.Day)); await Wait(0.5);
        var asks = Who(p => tc.Need(at, p.PersonValue) is not null);
        if (asks is not null) { await Near(asks); vc._open(asks, talk: true); await Shot("37_pide", 2.5); vc.Close(); await Wait(1); }
        var other = Who(p => p != trader && p != asks && p.PersonValue.Role == VillagerRole.Sage);
        _g.FirstPersonView = false; await Near(other);
        vc._open(other, talk: true); await Shot("38_tercera", 2.5);
        vc._openRecruit(other); await Shot("39_mudarse", 2);
        vc.Close(); await Wait(1);
        _g.SetHour(22); await Wait(1);
        if (Who(p => p.Fade > 0.9) is { } late) { await Near(late); vc._open(late, talk: true); await Shot("40_noche", 2.5); vc.Close(); }
    }

    async Task All()
    {
        if (_g.LocalState.Mounted) { _g.RestBird(); await Wait(1); }
        if (_g.BirdOut) _g.StoreBird();
        if (CreatureController.Live is { DebugCompanion: not null } cc) cc.ToggleCompanion();
        var vc = VillageController.Live;
        var tc = TownController.Live;
        var me = _g.LocalState.Rider.Position.Normalized();
        bool big = System.Environment.GetEnvironmentVariable("ALAS_VIDA") == "ciudad";
        Village at = null; double near = 1e9;
        foreach (var v in vc.World.Villages)
        {
            if (!v.Inhabited || (big ? v.People.Length < 20 : v.People.Length is < 8 or > 16)) continue;
            double d = v.Direction.DistanceTo(me);
            if (System.Array.IndexOf(new TownLife(TownBrief.Of(v, vc.World.Roster, _g.Config.Seed)).Dawn(0).Crafts, Craft.Smith) >= 0 && d < near) (at, near) = (v, d);
        }
        var up = at.Direction;
        void Put(Vector3 p)
        {
            var d = p.Normalized(); var r = _g.LocalState.Rider;
            r.Position.SetFrom(d * (_g.FlightWorld.FloorRadius(d) + 0.12)); r.Speed = 0; r.Climb = 0; r.Mode = MotionMode.Grounded;
        }
        void View(Vector3 eye, Vector3 look) { var d = eye.Normalized(); _eye = d * M.Max(eye.Length, _g.FlightWorld.FloorRadius(d) + 0.35); _look = look; }
        var (e1, e2) = at.Basis;
        Put(up * _g.Config.Radius + e1 * (at.Radius + 3));
        _g.SetHour(8.5);
        while (tc.Of(at)?.Legs is null || tc.Of(at).Shown < 1) await Wait(0.3);
        await Wait(6);
        var t = tc.Of(at);
        long day = vc.Day; // cada vez que se cambia la hora puede pasar el día
        Log($"{at.Name} ({at.KindLabel}), {at.People.Length} personas, oficios {string.Join(" ", t.Life.Dawn(day).Crafts)}");
        Log($"niveles {string.Join(" ", System.Array.ConvertAll(System.Enum.GetValues<Good>(), g => $"{g} {t.Life.Level(g, day):0.00}"))}");
        foreach (var n in TownNeeds.Of(t.Life, day)) Log($"falta {n}");
        foreach (var p in at.People) Log($"{p.Name}, {tc.Trade(at, p)}: {string.Join(" | ", tc.Talk(at, p))}");
        if (System.Environment.GetEnvironmentVariable("ALAS_VIDA") == "hablar") { await Talk(vc, tc, at, e1, Put); return; }
        var s = t.Yard.Store;
        // Desde el lado del sol, un poco al costado.
        void AtSpot(TownSpot q, double side, double high, double away)
        {
            var c = tc.PointOf(at, q, 0, 0, 0);
            var u = c.Normalized();
            var sun = _g.SunDirection - u * _g.SunDirection.Dot(u);
            sun = sun.Length2 < 1e-4 ? e1 : sun.Normalized();
            var w = u.Cross(sun);
            // Sin una casa en medio: prueba alrededor.
            for (int n = 0; n < 8; n++)
            {
                double a = (n + 1) / 2 * 0.6 * (n % 2 == 0 ? 1 : -1) + 0.35;
                var e = c + (sun * M.Cos(a) + w * M.Sin(a)) * away + u * high;
                var d = e - c;
                bool free = true;
                for (double k = 0.35; k <= 1.05 && free; k += 0.1) free = _g.FlightWorld.ObstaclePush(c + d * k, 0.2) is null;
                if (!free && n < 7) continue;
                View(e, c + u * 0.35);
                return;
            }
        }
        _g.SetHour(8.5); await Wait(0.5);
        void Front(TownSpot q, double x, double y, double z) => View(tc.PointOf(at, q, x, y, z), tc.PointOf(at, q, 0, 0.17, 0));
        Front(s, 0.22, 0.42, 0.95); await Shot("01_almacen");
        if (System.Environment.GetEnvironmentVariable("ALAS_VIDA") == "cerca")
        {
            foreach (var g in System.Enum.GetValues<Good>()) tc.DebugNote(at, g, t.Life.Full(g) * 2);
            Front(s, 0.1, 0.34, 0.85); await Shot("20_lleno", 1.5);
            foreach (var c in System.Enum.GetValues<Craft>()) if (t.Yard.Spots[(int)c] is { } q && System.Array.IndexOf(t.Life.Dawn(day).Crafts, c) >= 0) { Front(q, -0.5, 0.34, 0.42); await Shot($"21_{c}", 0.8); }
            return;
        }
        foreach (var c in System.Enum.GetValues<Craft>())
        {
            if (System.Array.IndexOf(t.Life.Dawn(day).Crafts, c) < 0 || t.Yard.Spots[(int)c] is not { } q) continue;
            if (c == Craft.Farmer && System.Linq.Enumerable.Any(at.Buildings, b => b.Kind == BuildingKind.Garden))
            {
                foreach (var w in vc._people) if (w.Village == at && tc.Trade(at, w.PersonValue) == "Siembra") { var u = w.At.Normalized(); View(w.At + e1 * 2.0 + u * 1.2, w.At + u * 0.2); await Shot("02_Farmer"); break; }
                continue;
            }
            // De lado, para que se vea a quien trabaja.
            AtSpot(q, 0, 0.8, 2.3); await Shot($"02_{c}");
        }
        AtSpot(s, 0, 3.0, 8.5); await Shot("03_desde_la_plaza");
        // El día: cuántos hacen qué a cada hora.
        for (double h = 5; h < 24; h += 1)
        {
            int work = 0, walk = 0, still = 0;
            var o = new VillagerPose();
            _g.SetHour(h); await Wait(0.05);
            foreach (var p in at.People) { if (!tc.Pose(at, p, o)) continue; if (o.Moving) walk++; else if (o.Working) work++; else still++; }
            Log($"  {h:00} h: trabajan {work}, andan {walk}, quietos {still}");
        }
        foreach (var (h, name) in new[] { (10.6, "04_llevan_lo_hecho"), (13.3, "05_comen"), (17.0, "06_tarde"), (19.5, "07_plaza") })
        {
            _g.SetHour(h); await Wait(0.3);
            View(up * (_g.Config.Radius + at.Ground) + (tc.PointOf(at, s, 0, 0, 0) - up * (_g.Config.Radius + at.Ground)).Normalized() * -5.5 + up * 2.6, up * (_g.Config.Radius + at.Ground) + up * 0.3);
            await Shot(name, 1.2);
        }
        // Uno cargado, de cerca.
        _g.SetHour(10.2);
        for (int n = 0; n < 60; n++)
        {
            await Wait(0.15);
            Person w = null;
            foreach (var p in vc._people) if (p.Village == at && p.Walks && tc.Trade(at, p.PersonValue) is not null && vc.Hour is > 9.6 and < 12) { w = p; break; }
            if (w is null) continue;
            var u = w.At.Normalized();
            View(w.At - w.Face * 1.1 + u.Cross(w.Face) * 0.6 + u * 0.7, w.At + u * 0.25);
            await Shot("08_carga", 0.05); break;
        }
        // Sin metal: la fragua se apaga y el herrero lo pide.
        _g.SetHour(9); await Wait(0.3); day = vc.Day; await Wait(1.5);
        var forge = t.Yard.Spots[(int)Craft.Smith];
        tc.DebugNote(at, Good.Metal, -t.Life.Has(Good.Metal, day));
        await Wait(3);
        AtSpot(forge, 0, 0.8, 2.3); await Shot("09_fragua_apagada");
        var need = TownNeeds.Of(t.Life, day).Find(n => n.What == Good.Metal);
        Log($"pide {need}");
        Person smith = null;
        foreach (var p in vc._people) if (p.Village == at && tc.Need(at, p.PersonValue)?.What == Good.Metal) smith = p;
        Put(smith.At + smith.At.Normalized().Cross(e1) * 0.9); _eye = null; await Wait(0.8);
        vc._open(smith, talk: true); await Shot("10_lo_pide", 0.6);
        vc.Choose(0); await Shot("11_sin_mena", 0.3);
        vc.Inventory().Add(need.Item, need.Count);
        vc.Choose(0); await Shot("12_entrega", 0.6);
        vc.Close(); await Wait(3);
        AtSpot(forge, 0, 0.8, 2.3); await Shot("13_fragua_encendida", 1);
        Front(s, 0.22, 0.42, 0.95); await Shot("14_almacen_despues");
        Log($"después: metal {t.Life.Level(Good.Metal, day):0.00}; {string.Join(" | ", tc.Talk(at, smith.PersonValue))}");
        // El comerciante, con los precios de aquí.
        tc.DebugNote(at, Good.Wood, -t.Life.Has(Good.Wood, day));
        foreach (var p in vc._people) if (p.Village == at && p.PersonValue.Role == VillagerRole.Trader) { vc._open(p, talk: true); await Shot("15_trueque", 0.5); vc.Close(); break; }
        // Dejarlo en el almacén, a pie.
        var front = tc.PointOf(at, s, 0, 0, 0.75);
        _eye = null; Put(front); await Wait(1);
        foreach (var o in tc.InteractOffers()) Log($"almacén: {o.Label} / {o.Name}");
        var w2 = TownNeeds.Of(t.Life, day).Find(n => n.What == Good.Wood);
        if (w2 is not null) { vc.Inventory().Add(w2.Item, w2.Count); foreach (var o in tc.InteractOffers()) { Log($"almacén: {o.Label}"); o.Act(); break; } }
        Front(s, 0.22, 0.42, 0.95); await Shot("16_deja_madera", 1);
        _g.SetHour(22.5); await Wait(0.5); AtSpot(s, 0, 2.0, 5.0); await Shot("17_noche", 1);
    }
}
