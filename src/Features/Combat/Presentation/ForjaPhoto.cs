#nullable disable
using System.Threading.Tasks;
using Worldloom.Features.Building.Presentation;
using Worldloom.Features.Stations.Presentation;
namespace Worldloom.Features.Combat.Presentation;

/// <summary>
/// `--foto-yunque &lt;carpeta&gt;` con `--prueba` (`forja_y_hechizos.md` §2.5–2.7): abre
/// la mesa de forja a los 30 s (el mouse lo mueve `WL_TECLAS`), espera lo
/// encargado, lo recoge y lo prueba; después alza la Barrera con la compañera al
/// lado y con una salvaje encima.
/// </summary>
public class ForjaPhoto
{
    public static string Dir;
    static ForjaPhoto _run;
    WorldGame _g;
    double _clock;
    string _foe;

    public static void Start()
    {
        if (Dir is null || _run is not null) return;
        D.Unawaited((_run = new ForjaPhoto()).Go());
    }

    FlightState Me => _g.LocalState.Rider;
    CombatController Combat => CombatController.Live;
    static double Age => (System.DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds;

    async Task Go()
    {
        while (CampController.Live?.Game.LoadTimes.ContainsKey("shaders") != true) await Wait(200);
        _g = CampController.Live.Game;
        bool block = false;
        var previous = _g.OnBuildFrame;
        _g.OnBuildFrame = dt =>
        {
            previous?.Invoke(dt);
            _clock += dt * _g.DebugTimeScale;
            if (_g.Health.Fraction < 0.4) _g.Health.Value = _g.Health.Tuning.Max;
            if (_foe is not null && CreatureController.Live?.CenterOf(_foe) is { } at) AimAt(at);
            if (block) { Combat._blockHeld = true; Combat.Mana.Value = Mana.Max; }
        };
        await Wait(4000);
        try
        {
            if (_g.LocalState.Mounted) { _g.RestBird(); await Game(1); }
            if (_g.BirdOut) _g.StoreBird();
            _g.SetHour(10);
            await Bench();
            _g.FirstPersonView = true;
            Combat.DebugEquip(CombatItems.Baston);
            await Game(1);
            block = true;
            await Game(1);
            await Shot("5_barrera");
            var up = Me.Position.Normalized();
            var side = Me.Forward.Cross(up).Normalized();
            _g.PhotoCam = (Me.Position + Me.Forward * 3.2 + side * 5.5 + up * 1.6, Me.Position + up * 0.6);
            await Game(0.5);
            await Shot("6_barrera_fuera");
            _g.PhotoCam = null;
            var here = (Me.Position + Me.Forward * 4).Normalized();
            var small = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => MountClass.Of(s) is null || MountClass.Of(s) == MountClass.Small);
            int hurt = 0;
            void Count() => hurt++;
            Combat.Hurt.AddListener(Count);
            Duel("barrera", DartList<Vector3>.Of([here * _g.FlightWorld.SurfaceRadius(here)]), small, 1);
            await Game(4);
            await Shot("7_barrera_pelea");
            Combat.Hurt.RemoveListener(Count);
            Log($"4 s con la Barrera: {hurt} golpes me llegaron");
            _foe = null;
            Combat.DebugWin();
            await Game(1);
        }
        catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        Write("estado.txt", "fin");
    }

    async Task Bench()
    {
        var building = BuildingController.Live;
        var stations = StationController.Live;
        long? at = building.PlaceForPhoto(DartList<(string, double, double, double)>.Of([("yunque", 0.0, 1.6, System.Math.PI), ("cofre", 1.2, 1.6, System.Math.PI)]));
        if (at is null) { Log("no se pudo poner el yunque"); return; }
        long anvil = -1;
        foreach (var p in stations.Build.PiecesOf(at.Value))
        {
            if (p.Type == "yunque") anvil = p.Id;
            else foreach (var (id, n) in new[] { ("madera", 20L), ("cuero", 6L), ("cuerda", 6L), ("lingote_hierro", 10L), ("lingote_cobre", 6L) }) stations.Build.Chests.GetN(p.Id)?.Add(id, n);
        }
        while (Age < 30) await Wait(20);
        Log($"abre: {stations._open(anvil)} a los {Age:0.0} s");
        string asked = null;
        // El reloj de `WL_TECLAS` empieza unos segundos después que el del programa.
        while (Age < 50 && asked is null) { await Wait(50); if (stations.State.Queues[anvil]?.Orders is { Length: > 0 } o) asked = o.First.Recipe; }
        var q = stations.State.Queues[anvil];
        Log($"encargada: {asked}"); if (q is not null) Log(string.Join("; ", System.Linq.Enumerable.Select(q.Orders, o => $"{o.Recipe} {Items.Of(o.Recipe).Name} ×{o.Left}")));
        string made = null;
        while (Age < 68 && made is null)
        {
            await Wait(300);
            if (stations.State.Queues[anvil] is { } now) foreach (var e in now.Tray.Entries) made = (string)(object)e.Key;
            // Atendida por quien la encargó, lo hecho va a su mochila.
            if (asked is not null && CampController.Live.Inventory.Count(asked) > 0) made = asked;
        }
        Log($"hecha: {made} a los {Age:0.0} s");
        stations.Collect();
        stations.Close();
        if (made is null) return;
        await Game(0.5);
        Combat.DebugEquip(made);
        await Game(1);
        await Shot("4_hecha");
    }

    void Duel(string name, DartList<Vector3> spots, SpeciesDef s, int n)
    {
        var team = new DartList<(long Level, long Seed, long Species)>();
        for (int i = 0; i < n; i++) team.Add((BodyGrade.Of(CreatureGenome.Create(s, 5 + i)), 5 + i, s.Number));
        if (!Combat.OpenDuel(name, spots[0], team, (_, _) => { }, spots)) Log($"{name}: no abrió");
        _foe = $"duelo:{name}:{n / 2}";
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
