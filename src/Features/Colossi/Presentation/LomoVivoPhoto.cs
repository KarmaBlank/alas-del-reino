#nullable disable
namespace Worldloom.Features.Colossi.Presentation;

/// <summary>
/// `--foto-lomo-vivo &lt;carpeta&gt;` (`colosales.md` §12.6.11): encima de un titán de tierra
/// y de uno del cielo que avanzan, mide en cada cuadro dibujado cuánto tiembla la vista
/// (también su giro, no solo el lugar) y cuánto se corren las criaturas sobre el lomo:
/// a pie, caminando, con una de tierra y una que vuela llamadas con V, y montado.
/// </summary>
public class LomoVivoPhoto
{
    public static string Dir;
    static readonly string[] _what = ["a pie, quieto", "a pie, caminando", "de tierra, recién llamada", "de tierra, a tu lado", "montado en la de tierra", "voladora, recién llamada", "voladora, a tu lado", "montado en la voladora", "montado y caminando", "caminando, ella detrás"];
    static readonly double[] _long = [14, 5, 8, 10, 8, 8, 16, 8, 6, 8];
    readonly System.Collections.Generic.List<Vector3> _eye = [], _view = [], _body = [], _drawn = [];
    // `WL_CASOS=2,3` mide solo esos; `WL_REINO=1`, solo el titán del cielo; `WL_LUGAR=x,z`, dónde del lomo.
    static readonly string _only = System.Environment.GetEnvironmentVariable("WL_CASOS"), _place = System.Environment.GetEnvironmentVariable("WL_LUGAR");
    static bool Wanted(int i) => _only is null || System.Linq.Enumerable.Contains(_only.Split(','), i.ToString());
    double _said;
    int _step = -1, _realm = int.Parse(System.Environment.GetEnvironmentVariable("WL_REINO") ?? "0"), _air, _n;
    double _clock, _t;
    bool _done, _ready;
    Live _titan;
    CreatureGenome _land, _fly;

    public static void Start()
    {
        var run = new LomoVivoPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 200L), (DartTimer t) =>
        {
            var g = CreatureController.Live?.Game;
            if (g is null || ColossusController.Live is null || g.OnBuildFrame is null || !g.LoadTimes.ContainsKey("shaders")) return;
            t.Cancel();
            var before = g.OnBuildFrame;
            g.OnBuildFrame = dt => { before(dt); if (!run._done) run.Frame(dt); };
        });
    }

    static void Log(string s) => System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n");

    // Lo que no es movimiento parejo: la segunda diferencia entre cuadros.
    static string Shake(System.Collections.Generic.List<Vector3> p, double scale)
    {
        var v = new System.Collections.Generic.List<double>();
        for (int i = 2; i < p.Count; i++) v.Add((p[i] - p[i - 1] * 2.0 + p[i - 2]).Length * scale);
        if (v.Count < 5) return "sin datos";
        v.Sort();
        return $"media {System.Linq.Enumerable.Average(v):F2}, p95 {v[(int)(v.Count * 0.95)]:F2}, máx {v[^1]:F2}";
    }

    // Lo que se ve de verdad: con el giro que le suman las sacudidas.
    static Vector3 View(WorldGame g) { var m = g.CameraNode.GlobalTransform; return Vector3.Create(m[8L], m[9L], m[10L]); }

    void Call(CreatureController cc, CreatureGenome g)
    {
        if (cc.DebugCompanion is not null) cc.ToggleCompanion();
        if (cc.Game.BirdOut) cc.Game.StoreBird();
        if (cc.Party.Party.Length >= CompanionParty.Size) cc.Party.Party.RemoveLast();
        cc.Party.Add(new Companion(genome: g, name: "Prueba"));
        cc.Party.Choose(cc.Party.Party.Length - 1, global::Worldloom.Features.Creatures.Domain.Terrain.ShallowWater);
        cc.Party.OutIndex = null;
        cc.Party.BirdLast = false;
        cc.ToggleCompanion();
    }

    void Frame(double dt)
    {
        var cc = CreatureController.Live; var tc = ColossusController.Live; var g = cc.Game;
        _clock += dt; _t += dt;
        if (_clock < 6) return;
        if (_step < 0)
        {
            var realm = _realm == 0 ? TitanRealm.Tierra : TitanRealm.Cielo;
            _titan = null;
            foreach (var l in tc._live) if (l.Kind.Realm == realm) { _titan = l; break; }
            if (_titan is null) { if (_t > 20) { Log($"sin titán de {realm}"); End(); } return; }
            if (!_ready) { if (!tc.StandOnDeck(_titan.Walker, _place is null ? 0 : double.Parse(_place.Split(',')[0]), _place is null ? 0 : double.Parse(_place.Split(',')[1]))) return; _ready = true; _t = 0; return; }
            if (_t < 5) return;
            foreach (var s in PlanetCodex.Active.Species)
            {
                if (s.Aquatic) continue;
                var q = CreatureGenome.Create(s, 3L);
                if (!q.Rideable) continue;
                if (MountTuning.Flies(s)) _fly ??= q; else if (s.Mount == MountKind.Land) _land ??= q;
            }
            Log($"== {_titan.Kind.Label}, anda a {_titan.Walker.Speed:F2} u/s · tierra {_land?.Species.Name}, voladora {_fly?.Species.Name}");
            Next(cc, 0); return;
        }
        // Lo primero de cada caso no cuenta: se acomoda. La recién llamada sí, desde que sale.
        var pose = _titan.Collider.Pose;
        bool fresh = _step is 2 or 5;
        if (_step is 1 or 8 or 9) g.DebugWalk = (_t % 4 < 2 ? pose.Right : pose.Right * -1.0);
        if (_t > (fresh ? 0.1 : 1.5))
        {
            _eye.Add(pose.ToLocal(g.CameraPosition));
            _view.Add(View(g));
            var b = cc.DebugCompanion;
            if (b is not null && _t >= _said)
            {
                _said = _t + 1;
                var c = cc._companion; var u = b.Center.Normalized(); var at = pose.ToLocal(b.Center); var me = pose.ToLocal(g.LocalState.Rider.Position);
                Vector3 Turn(Vector3 v) => pose.ToLocal(b.Center + v) - at;
                string V(Vector3 v) => $"{v.X:F2},{v.Z:F2}";
                Log($"   {_t:F0} s: ella {V(at)} (alto {at.Y - (_titan.Collider.DeckHeight(at.X, at.Z) ?? double.NaN):F2}), tú {V(me)}; quiere {V(Turn(b.DesiredVelocity))}, va a {V(Turn(b.Velocity))} u/s; {(c.Route.NoPath ? "sin camino" : c.Route.Detouring ? "rodea" : "derecho")}{(b.SolidNear ? ", junto a algo sólido" : "")}{(c.ArriveAt is null ? "" : ", llegando")}{(b.Airborne ? ", en el aire" : "")}");
            }
            if (b is not null)
            {
                _body.Add(pose.ToLocal(b.Center));
                _n++; if (b.Airborne) _air++;
                var f = cc._companion.Shown;
                if (f is not null && f.Length > 2) _drawn.Add(pose.ToLocal(Vector3.Create(f[0], f[1], f[2])));
            }
        }
        if (_t < _long[_step]) return;
        string s1 = $"{_what[_step]} ({_eye.Count} cuadros): vista se corre {Shake(_eye, 1000)} mm; gira {Shake(_view, 1000)} mrad";
        if (_step >= 2)
        {
            if (_body.Count < 5) s1 += "; sin criatura";
            else
            {
                Vector3 a = _body[0], z = _body[^1]; double far = 0, side = z.X - a.X, along = z.Z - a.Z;
                foreach (var p in _body) far = System.Math.Max(far, System.Math.Sqrt((p.X - a.X) * (p.X - a.X) + (p.Z - a.Z) * (p.Z - a.Z)));
                s1 += $"; criatura sobre el lomo: queda a {side:F2}, {along:F2} u de donde estaba (lo más {far:F2}), a {cc.DebugCompanion?.Center.DistanceTo(g.LocalState.Rider.Position) ?? -1:F2} u de ti, dibujo {Shake(_drawn, 1000)} mm, en el aire {100.0 * _air / System.Math.Max(1, _n):F0} %, {(cc._riding ? "montada" : cc._companion?.Brain.State.EnumName)}";
            }
        }
        Log(s1);
        Next(cc, _step + 1);
    }

    void Next(CreatureController cc, int step)
    {
        cc.Game.DebugWalk = null;
        while (step < _what.Length && !Wanted(step)) step++;
        _said = 0;
        _step = step; _t = 0; _air = _n = 0; _eye.Clear(); _view.Clear(); _body.Clear(); _drawn.Clear();
        if (step < 2 && cc.Game.BirdOut) cc.Game.StoreBird();
        if (step == 2) Call(cc, _land);
        if (step is 3 or 4 or 8 or 9 && !Wanted(2)) Call(cc, _land);
        if (step is 6 or 7 && !Wanted(5)) Call(cc, _fly);
        if (step is 4 or 7 or 8) cc.DebugMount();
        if (step == 9) cc.DebugDismount();
        if (step == 5) { cc.DebugDismount(); Call(cc, _fly); }
        if (step < _what.Length) return;
        cc.DebugDismount();
        if (cc.DebugCompanion is not null) cc.ToggleCompanion();
        _step = -1; _ready = false;
        if (++_realm > 1 || _only is not null) End();
    }

    void End()
    {
        _done = true;
        Log("fin");
#if GODOT
        ((Godot.SceneTree)Godot.Engine.GetMainLoop()).Quit();
#endif
    }
}
