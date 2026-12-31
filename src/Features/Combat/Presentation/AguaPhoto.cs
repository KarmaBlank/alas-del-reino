#nullable disable
using System.Threading.Tasks;
namespace Worldloom.Features.Combat.Presentation;

/// <summary>
/// `--foto-agua-pelea &lt;carpeta&gt;` con `--prueba` (`combate_v3.md` §6.1, §7): en la
/// orilla, tres salvajes en el agua y un rayo a una; después, medio minuto quieto
/// en tierra contra una, contando cuánto ataca de verdad.
/// </summary>
public class AguaPhoto
{
    public static string Dir;
    static AguaPhoto _run;
    WorldGame _g;
    double _clock;
    string _foe;

    public static void Start()
    {
        if (Dir is null || _run is not null) return;
        D.Unawaited((_run = new AguaPhoto()).Go());
    }

    FlightState Me => _g.LocalState.Rider;
    CombatController Combat => CombatController.Live;

    async Task Go()
    {
        while (CampController.Live?.Game.LoadTimes.ContainsKey("shaders") != true) await Wait(200);
        _g = CampController.Live.Game;
        var previous = _g.OnBuildFrame;
        _g.OnBuildFrame = dt =>
        {
            previous?.Invoke(dt);
            _clock += dt * _g.DebugTimeScale;
            if (_g.Health.Fraction < 0.4) _g.Health.Value = _g.Health.Tuning.Max;
            if (_foe is not null && CreatureController.Live?.CenterOf(_foe) is { } at) AimAt(at);
        };
        await Wait(8000);
        try { await All(); }
        catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        SpellPhoto.Attack = null;
        Write("estado.txt", "fin");
    }

    async Task All()
    {
        if (_g.LocalState.Mounted) { _g.RestBird(); await Game(1); }
        if (_g.BirdOut) _g.StoreBird();
        var cc = CreatureController.Live;
        if (cc.DebugCompanion is not null) cc.ToggleCompanion();
        _g.SetHour(10);
        _g.FirstPersonView = true;
        var w = _g.FlightWorld;
        var small = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => MountClass.Of(s) is null || MountClass.Of(s) == MountClass.Small);
        if (Shore() is { } shore)
        {
            Put(shore.Land, shore.Water);
            await Game(3);
            var up = shore.Water.Normalized();
            var side = up.Cross(shore.Water - shore.Land).Normalized();
            var spots = new DartList<Vector3>();
            for (int i = -1; i <= 1; i++) { var p = (shore.Water + side * (i * 1.6)).Normalized(); spots.Add(p * w.SurfaceRadius(p)); }
            Combat.DebugEquip(CombatItems.Baston);
            await Game(0.5);
            Combat.Spell = Spells.Rayo;
            Combat.Mana.Value = Mana.Max;
            Combat.SpellHand.Cooldowns.Clear();
            // Cargado antes de que lleguen: un golpe temprano lo corta.
            SpellPhoto.Attack = true;
            await Game(1.3);
            Duel("agua", spots, small, 3);
            await Game(0.35);
            Log($"en el agua: {string.Join(", ", System.Linq.Enumerable.Select(new[] { 0, 1, 2 }, i => cc.CenterOf($"duelo:agua:{i}") is { } c ? cc.WaterDepthAt(c).ToString("0.00") : "—"))}");
            await Shot("1_antes");
            Log($"carga {Combat.SpellHand.Charge:0.00} {Combat.SpellHand.Charging}");
            SpellPhoto.Attack = false;
            for (int k = 0; k < 5; k++) { await Game(0.06); await Shot($"2_rayo_{k}"); }
            _foe = null;
            Combat.DebugWin();
            await Game(2);
            Put(shore.Land, shore.Land * 2.0 - shore.Water);
        }
        else Log("sin orilla cerca");
        await Game(1.5);
        Combat.DebugEquip(CombatItems.Espada);
        var here = (Me.Position + Me.Forward * 4).Normalized();
        Duel("ritmo", DartList<Vector3>.Of([here * w.SurfaceRadius(here)]), small, 1);
        int hurt = 0;
        void Count() => hurt++;
        Combat.Hurt.AddListener(Count);
        for (int k = 0; k < 1; k++) { await Game(3); await Shot($"4_ritmo_{k}"); }
        Combat.Hurt.RemoveListener(Count);
        Log($"3 s quieto: {hurt} golpes recibidos");
        // Y ahora le pego yo, para ver los números.
        for (int k = 0; k < 1; k++)
        {
            for (int j = 0; j < 4; j++) { SpellPhoto.Attack = true; await Game(0.08); SpellPhoto.Attack = false; await Game(0.35); }
            await Shot($"5_espada_{k}");
        }
        _foe = null;
        Combat.DebugWin();
        await Game(1);
    }

    void Duel(string name, DartList<Vector3> spots, SpeciesDef s, int n)
    {
        var team = new DartList<(long Level, long Seed, long Species)>();
        for (int i = 0; i < n; i++) team.Add((BodyGrade.Of(CreatureGenome.Create(s, 5 + i)), 5 + i, s.Number));
        if (!Combat.OpenDuel(name, spots[0], team, (_, _) => { }, spots)) Log($"{name}: no abrió");
        _foe = $"duelo:{name}:{n / 2}";
    }

    /// <summary>Un bajo ancho, lo más cerca que haya.</summary>
    (Vector3 Land, Vector3 Water)? Shore()
    {
        var w = _g.FlightWorld;
        var up = Me.Position.Normalized();
        var a = up.Cross(Vector3.Create(0, 1, 0)).Normalized();
        var b = up.Cross(a).Normalized();
        Vector3 At(double r, double t) { var d = (up * 12500.0 + a * (r * System.Math.Cos(t)) + b * (r * System.Math.Sin(t))).Normalized(); return d * w.SurfaceRadius(d); }
        for (double r = 10; r < 900; r += 4)
            for (double t = 0; t < 6.28; t += System.Math.Max(0.02, 5 / r))
            {
                var p = At(r, t);
                double h = CreatureController.Live.WaterDepthAt(p);
                if (h is < 0.12 or > 0.45) continue;
                // Bajo en todo el rededor: caben los tres y tú.
                bool wide = true;
                for (double q = 0; q < 6.28 && wide; q += 0.5)
                    foreach (double far in new[] { 2.0, 4.0 })
                    {
                        var l = (p + a * (far * System.Math.Cos(q)) + b * (far * System.Math.Sin(q))).Normalized();
                        wide &= CreatureController.Live.WaterDepthAt(l * w.SurfaceRadius(l)) is > 0.1 and < 0.6;
                    }
                if (wide) return (At(r - 3, t), p);
            }
        return null;
    }

    void Put(Vector3 near, Vector3 look)
    {
        var d = near.Normalized();
        var to = look - near;
        to.Sub(d * to.Dot(d));
        Me.Position.SetFrom(d * (_g.FlightWorld.SurfaceRadius(d) + 0.12));
        Me.Forward = to.Normalized();
        Me.Speed = 0;
        Me.Climb = 0;
        Me.Mode = MotionMode.Grounded;
        _foe = null;
    }

    void AimAt(Vector3 target)
    {
        var eye = _g.CameraPosition;
        var up = eye.Normalized();
        var to = target - eye;
        var flat = to - up * to.Dot(up);
        var h = _g.CameraHeading;
        if (flat.Length2 < 1e-8 || h.Length2 < 1e-8) return;
        var want = flat.Normalized();
        double yaw = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        double pitch = -System.Math.Atan2(to.Dot(up), flat.Length);
        _g.Look(yaw / FollowCamera.Sensitivity, (pitch - _g.LookPitch) / FollowCamera.Sensitivity);
    }

    static Task Wait(long ms) => DartFuture.Delayed(new DartDuration(milliseconds: ms));
    async Task Game(double s) { double to = _clock + s; while (_clock < to) await Wait(4); }
    async Task Shot(string name)
    {
        _g.DebugTimeScale = 0;
        await Wait(60);
        Write("estado.txt", name);
        await Wait(700);
        _g.DebugTimeScale = 1;
    }
    static void Write(string file, string text) => new DartFile($"{Dir}/{file}").WriteAsStringSync(text);
    static void Log(string s) => new DartFile($"{Dir}/medidas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
}
