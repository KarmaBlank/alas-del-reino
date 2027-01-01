#nullable disable
using System.Linq;
using System.Threading.Tasks;
namespace Worldloom.Features.Dungeons.Presentation;

/// <summary>
/// `--foto-guarida &lt;carpeta&gt;` con `--prueba` (`mazmorras_v2.md` §12): va a la
/// guarida más cercana (`ALAS_GUARIDA=herida` o `brava`), la recorre, despierta
/// a la bestia, pelea, la vence (o la cura) y toma el botín. Anota qué pasó.
/// </summary>
public sealed class GuaridaPhoto
{
    public static string Dir;
    static GuaridaPhoto _run;
    WorldGame _g;
    double _clock, _said;
    Vector3 _stand, _look;
    bool _lamp = true, _hold;

    public static void Start() { if (Dir is not null && _run is null) D.Unawaited((_run = new GuaridaPhoto()).Go()); }

    static void Log(string t) { System.Console.WriteLine($"GUARIDA {t}"); System.IO.File.AppendAllText($"{Dir}/guarida.txt", t + "\n"); }
    async Task Wait(double s) { double until = _clock + s; while (_clock < until) await Task.Delay(15); }

    async Task Go()
    {
        System.IO.Directory.CreateDirectory(Dir);
        while (CampController.Live?.Game.LoadTimes.ContainsKey("shaders") != true || LairController.Live is null) await Task.Delay(200);
        _g = CampController.Live.Game;
        var before = _g.OnBuildFrame;
        _g.OnBuildFrame = dt =>
        {
            before?.Invoke(dt);
            _clock += dt;
            _frames++;
            if (_g.Health.Fraction < 0.4) _g.Health.Value = _g.Health.Tuning.Max;
            if (System.Environment.GetEnvironmentVariable("ALAS_SUELO") is not null && LairController.Live is { } c && c.All.Find(x => x.Look is not null) is { } q && CreatureController.Live.LiveOf(q.Key) is { } w && _clock >= _said)
            {
                _said = _clock + 0.3;
                double o = q.Site.Floor.Length;
                var k = w.Body.Center;
                string H(double? v) => v is null ? "-" : $"{v - o:0.00}";
var g = w.Body.Ground;
                var u = k.Normalized();
                var t = u.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
                var t2 = u.Cross(t);
                string Around(double r) => string.Join(" ", new[] { t, t * -1.0, t2, t2 * -1.0 }.Select(v => H(CreatureController.Live.FloorUnder(u * (o + 0.0) + v * r).Length)));
                Log($"  t {_clock:0.0} centro {H(k.Length)} suelo {H(g.Point.Length)} normal {g.Normal.Dot(u):0.00} curva {g.Cuu:0.00} {g.Cvv:0.00} alcance {w.Body.GroundReach:0.00}/{g.Reach:0.0} vecinos0.6 {Around(0.6)} vecinosR {Around(w.Body.GroundReach)} eslabones {string.Join(" ", Enumerable.Range(0, (int)w.Body.Spine.Count).Select(n => H(w.Body.Spine.Point(n).Length)))} golpes {w.Body.SolidHits} vel {w.Body.Velocity.Dot(u):0.00}");
            }
            if (!_hold) return;
            _g.Carry(_stand + _stand.Normalized() * (TravelerBody.FeetBelowCenter + 0.05) - _g.LocalState.Rider.Position);
            var eye = _stand + _stand.Normalized() * 0.5;
            _g.FollowOverride(eye, (_look - eye).Normalized(), 1.0);
        };
        CampController.Live.LightHooks.Add(l =>
        {
            if (!_lamp || !_hold) return;
            var o = l.Ask(this);
            o.Position.SetFrom(_stand + _stand.Normalized() * 0.7);
            o.Range = 8.0; o.Color.SetValues(1.0, 0.62, 0.3); o.Intensity = 4.5;
        });
        await Wait(5);
        try { await All(); } catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin");
        System.Environment.Exit(0);
    }

    async Task Shot(string name, Vector3 stand, Vector3 look, double wait, bool lamp)
    {
        (_stand, _look, _lamp, _hold) = (stand, look, lamp, true);
        await Wait(wait);
        Worldloom.Features.Digging.Presentation.GrutaPhoto.Save($"{Dir}/{name}.png");
        await Wait(0.3);
    }

    async Task All()
    {
        if (_g.LocalState.Mounted) { _g.RestBird(); await Wait(1); }
        if (_g.BirdOut) _g.StoreBird();
        var cc = CreatureController.Live;
        if (cc.DebugCompanion is not null) cc.ToggleCompanion();
        WeatherRig.PhotoCoverage = 0.0;
        _g.SetHour(10);
        CampController.Live.HudVisible.Value = false;
        var me = LairController.Live;
        var want = System.Environment.GetEnvironmentVariable("ALAS_GUARIDA");
        LairController.Lair l = null;
        if (want == "pueblo") { await Towns(me); return; }
        for (int n = 0; n < 40 && l is null; n++)
        {
            await Wait(0.5);
            l = me.All.OrderBy(x => x.Site.Mouth.DistanceTo(_g.LocalState.Rider.Position)).FirstOrDefault();
        }
        if (l is null) { Log($"ninguna cerca ({me.All.Count})"); return; }
        // La historia que se pide, aunque a esta le tocara la otra.
        if (want is not null) l.Hurt = want == "herida";
        var s = l.Site;
        var up = s.Mouth.Normalized();
        Log($"{me.All.Count} a mano; esta a {s.Mouth.DistanceTo(_g.LocalState.Rider.Position):0} u: {l.Species.Name}, {l.Genome.Size:0.00} u, herida {l.Hurt}, hondura {_g.FlightWorld.Sampler.SurfaceRadius(s.Up.X, s.Up.Y, s.Up.Z) - s.Floor.Length:0.0}");
        Folk(me, l);
        // Primero cerca, para que cargue.
        (_stand, _look, _hold, _lamp) = (s.Mouth + up * 3, s.Mouth, true, false);
        for (int n = 0; n < 60 && l.Look is null; n++) await Wait(0.25);
        if (l.Look is null) { Log("sin malla"); return; }
        var p = l.Look.Path;
        Vector3 High(Vector3 q, double h) => q + q.Normalized() * h;
        int At(double f) => (int)((p.Length - 1) * f);
        Log($"senda de {(p.Length - 1) * 2} u; triángulos {l.Look.Tracks.TriangleCount} + {l.Look.Trail.TriangleCount} + {l.Look.Inside.TriangleCount} + {l.Look.Glow.TriangleCount} + {l.Look.Hoard.TriangleCount}");
        await Shot("1_senda", High(p[At(0.66)], 0.4), High(p[At(0.48)], 0.2), 7, false);
        await Shot("2_huellas", p[At(0.35)], p[At(0.35) - 2], 3, false);
        await Shot("3_boca", High(p[System.Math.Min(5, p.Length - 1)], 0.3), High(s.Mouth, 0.5), 5, false);
        int w = s.Way.Length;
        var door = Floor(s.Way[w - 6]);
        await Shot("4_pasillo", Floor(s.Way[w - 7]), High(s.Floor, 0.8), 8, true);
        Log($"bestia presente: {cc.Present(l.Key)}, pose {cc.LiveOf(l.Key)?.Body.Gesture}");
        var edge = Floor(s.Door + (s.Floor - s.Door) * 0.55);
        await Shot("5_camara", edge, High(s.Nest, 0.5), 3, true);
        await Shot("6_sin_antorcha", edge, High(s.Nest, 0.5), 1, false);
        Log($"quieto a {edge.DistanceTo(s.Nest):0.0} u: sigue {cc.LiveOf(l.Key)?.Body.Gesture}");
        await Shot("7_botin", Floor(s.Store + (s.Floor - s.Store) * 0.45), High(s.Store, 0.2), 2, true);
        if (l.Hurt)
        {
            var side = (s.Floor - s.Nest).Normalized();
            await Shot("8_lanza", Floor(s.Nest + side * 1.8), High(s.Nest, 0.5), 1, true);
            var offer = me.InteractOffers().FirstOrDefault(o => $"{o.Key}".StartsWith("lanza"));
            Log($"oferta: {offer?.Label} / {offer?.Name}; {offer?.Act()}");
            await Shot("9_curada", Floor(s.Nest + side * 2.4), High(s.Nest, 0.7), 3, true);
            Log($"resuelta {l.Solved}, confía {cc.LiveOf(l.Key)?.Trust.Ready}");
        }
        else
        {
            // Lejos no oye; corriendo cerca, sí.
            _hold = false;
            l.Stir = 2;
            (_stand, _look, _hold, _lamp) = (edge, High(s.Nest, 0.6), true, true);
            await Shot("8_despierta", edge, High(s.Nest, 0.6), 0.8, true);
            await Wait(0.8);
            Log($"pelea: {l.Fighting || CombatController.Live.InFight(l.Key)}, drive {cc.LiveOf(l.Key)?.Drive is not null}");
            double worst = 0;
            for (int n = 0; n < 4; n++)
            {
                var b = cc.CenterOf(l.Key);
                _look = b ?? s.Nest;
                await Shot($"9_pelea{n}", edge, _look, 1.6, true);
                b = cc.CenterOf(l.Key);
                if (b is not null) worst = System.Math.Max(worst, (b - s.Floor).Length);
                Log($"  a {b?.DistanceTo(_stand):0.0} u de mí, a {b?.DistanceTo(s.Floor):0.0} del centro (radio {s.Radius:0.0}), alto sobre el piso {(b is null ? 0 : b.Length - s.Floor.Length):0.0}; vida {_g.Health.Fraction:0.00}; {Fps()} FPS; meta a {cc.LiveOf(l.Key)?.Drive?.Goal.DistanceTo(b ?? s.Floor):0.0} u a {cc.LiveOf(l.Key)?.Drive?.Speed:0.0} u/s, gesto {cc.LiveOf(l.Key)?.Drive?.Gesture}, quiere {cc.LiveOf(l.Key)?.Body.DesiredVelocity.Length:0.0}, va a {cc.LiveOf(l.Key)?.Body.Speed:0.0}, choques {cc.LiveOf(l.Key)?.Body.SolidHits}, sostenida {cc.LiveOf(l.Key)?.Hold}; {Mind()}");
            }
            CombatController.Live.DebugWin();
            await Wait(1.5);
            await Shot("a_vencida", edge, cc.CenterOf(l.Key) ?? s.Nest, 2, true);
            Log($"resuelta {l.Solved}, pose {cc.LiveOf(l.Key)?.Body.Gesture}, ofertas: {string.Join(", ", cc.InteractOffers().Select(o => o.Label))}");
        }
        var take = me.InteractOffers().FirstOrDefault(o => $"{o.Key}".StartsWith("botin"));
        Log($"botín: {take?.Label} {take?.Act()}; cuero {CampController.Live.Inventory.Count("cuero")}");
        CampController.Live.HudVisible.Value = true;
        await Shot("b_tomado", Floor(s.Store + (s.Floor - s.Store) * 0.45), High(s.Store, 0.2), 0.9, true);
        CampController.Live.HudVisible.Value = false;
        Folk(me, l);
        await Shot("c_senda_despues", High(p[At(0.66)], 0.4), High(p[At(0.48)], 0.2), 30, false);
        Log($"guardado: {System.IO.File.Exists(SavePaths.WorldFile("guaridas.json")?.Path)}; bestia presente {cc.Present(l.Key)}");
    }

    /// <summary>Va de pueblo en pueblo hasta uno con guarida cerca: lo que cuentan antes y después, y el regalo una sola vez.</summary>
    async Task Towns(LairController me)
    {
        foreach (var v in me.Villages.World.Villages.OrderBy(v => v.Direction.DistanceTo(_g.LocalState.Rider.Position.Normalized())).Take(8))
        {
            var at = v.Direction * _g.FlightWorld.Sampler.SurfaceRadius(v.Direction.X, v.Direction.Y, v.Direction.Z);
            (_stand, _look, _hold, _lamp) = (at + v.Direction * 3, at, true, false);
            await Wait(4);
            var l = me.All.Find(x => ReferenceEquals(me.Village_(x), v));
            if (l is null) { Log($"{v.Name}: sin guarida ({me.All.Count} a mano)"); continue; }
            Log($"{v.Name}: guarida a {at.DistanceTo(l.Site.Mouth):0} u, herida {l.Hurt}");
            Folk(me, l);
            l.Solved = true;
            Log("ya resuelta:");
            Folk(me, l);
            Log($"otra vez el regalo: {me.Options(v, null).Count} opciones");
            return;
        }
    }

    /// <summary>Lo que se dice en el pueblo, y lo que se le puede preguntar a alguien.</summary>
    static void Folk(LairController me, LairController.Lair l)
    {
        if (me.Village_(l) is not { } v) { Log("sin pueblo a mano"); return; }
        Log($"{v.Name}: {string.Join(" / ", me.Said(v))}");
        foreach (var (label, run) in me.Options(v, null)) Log($"  «{label}» → «{run()}»");
    }

    static string Mind()
    {
        if (CombatController.Live._mine is not { } f) return "sin pelea";
        var w = f.FightValue.Wild.First();
        return $"cerebro {w.State} {w.Timer:0.0} s, blanco {w.Target}, le faltan {w.Pos.DistanceTo(f.FightValue.Players.Values.First().Pos):0.0} u, ataques {w.Attacks}, jugadores {string.Join("/", f.FightValue.Players.Values.Select(p => $"{p.Key} {f.FightValue._validTarget(p.Key)} {p.Pos.DistanceTo(f.Zone.Center):0.0}"))} de {f.Zone.Radius:0.0}";
    }

    int _frames; double _from;
    /// <summary>Los cuadros por segundo desde la última vez que se preguntó.</summary>
    string Fps() { var f = _clock > _from ? _frames / (_clock - _from) : 0; (_frames, _from) = (0, _clock); return $"{f:0}"; }

    Vector3 Floor(Vector3 q)
    {
        var dig = LairController.Live.Dig;
        var u = q.Normalized();
        double h = q.Length + 0.8;
        for (int n = 0; n < 60 && dig._density(u * h) > 0; n++) h += 0.05;
        for (int n = 0; n < 120 && dig._density(u * (h - 0.05)) <= 0; n++) h -= 0.05;
        return u * h;
    }
}
