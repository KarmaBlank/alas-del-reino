// Traducido de features/combat/presentation/golpe_photo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>
/// `--foto-golpe &lt;carpeta&gt;` (`golpes_reales.md` §4) con `--prueba`: pelea
/// con una criatura con cada arma, para el juego en el contacto y anota
/// cuánto le faltaba a la hoja que se ve para tocarla.
/// </summary>
public partial class GolpePhoto
{
    public static string Dir;
    public static GolpePhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public string _foe;

    public struct CtorPrivate { }
    public GolpePhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        D.Unawaited((_run = new GolpePhoto(default(GolpePhoto.CtorPrivate)))._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public CombatController _combat
    {
        get => CombatController.Live;
    }

    public async Task _go()
    {
        while ((CampController.Live is { } t2_ ? t2_.Game.LoadTimes.ContainsKey("shaders") : default(bool?)) != true)
        {
            await _wait(200L);
        }
        Game = CampController.Live.Game;
        System.Action<double> previous = Game.OnBuildFrame;
        Game.OnBuildFrame = (double dt) =>
        {
            if (previous is { } t3_) t3_(dt);
            _clock += dt * Game.DebugTimeScale;
            if (Game.Health.Fraction < 0.5)
            {
                Game.Health.Value = Game.Health.Tuning.Max;
            }
            Vector3 at = (_foe is null) ? (Vector3)(null) : (Vector3)((CreatureController.Live is { } t4_ ? t4_.CenterOf(_foe) : default(Vector3)));
            if (at is not null)
            {
                _aimAt(at);
            }
        };
        await _wait(12000L);
        try
        {
            await _all();
        }
        catch (System.Exception e)
        {
            var s = new DartStackTrace();
            _log($"FALLÓ: {D.S(e)}\n{D.S(s)}");
        }
        SpellPhoto.Attack = null;
        var o5_ = Game;
        o5_.DebugWalk = null;
        o5_.DebugTimeScale = 1.0;
        _write("estado.txt", "fin");
    }

    public async Task _all()
    {
        if (Game.LocalState.Mounted)
        {
            Game.RestBird();
            await _game(1.0);
        }
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        var cc = CreatureController.Live;
        if (cc.DebugCompanion is not null)
        {
            cc.ToggleCompanion();
        }
        await _game(1.0);
        CombatController.HitLog = new DartList<string>();
        // Corrida corta: la maza contra una alta y la espada contra la raya.
        if (DartPlatform.Environment["GOLPE_SOLO"] == "maza")
        {
            await _duel(CombatItems.Maza, false, 3L);
            await _duel(CombatItems.Maza, true, 17L);
            _duel(CombatItems.Espada, false, 24L);
            return;
        }
        foreach (var it6_ in DartList<string>.Unmodifiable(new string[]
        {
            CombatItems.Espada,
            CombatItems.Lanza,
            CombatItems.Mandoble,
            CombatItems.Maza,
        }).Indexed)
        {
            long i = it6_.Item1;
            var id = it6_.Item2;
            foreach (bool third in DartList<bool>.Unmodifiable(new bool[] { false, true }))
            {
                await _duel(id, third, 3 + i * 7);
            }
        }
    }

    public async Task _duel(string weapon, bool third, long species)
    {
        Game.FirstPersonView = !third;
        if (third)
        {
            Game.Zoom(1.0);
        }
        _combat.DebugEquip(weapon);
        var up = _me.Position.Normalized();
        var front = _me.Forward.Normalized();
        var spot = (_me.Position + (front * 4.0)).Normalized();
        var at = spot * Game.FlightWorld.SurfaceRadius(spot);
        var name = $"{weapon}_{(third ? "3p" : "1p")}";
        var id = $"golpe:{name}";
        bool ok = _combat.OpenDuel(id: id, center: at, team: DartList<(long Level, long Seed, long Species)>.Of(new (long Level, long Seed, long Species)[]
        {
            (Level: 12L, Seed: 5L, Species: species),
        }), spots: DartList<Vector3>.Of(new Vector3[] { at + (up * 0.1) }), onEnd: (bool _1, DartSet<string> _2) =>
        {
        });
        if (!ok)
        {
            _log($"{name}: no abrió.");
            return;
        }
        _foe = $"duelo:{id}:0";
        await _game(1.2);
        _combat.DebugContact = null;
        var log = CombatController.HitLog;
        log.Clear();
        long shots = 0;
        CombatController.OnHit = () => { Game.DebugTimeScale = 0.0; };
        double t0 = _clock;
        while (_clock - t0 < 7L)
        {
            var foe = CreatureController.Live.CenterOf(_foe);
            if (foe is null)
            {
                break;
            }
            var to = foe - _me.Position;
            double d = to.Length;
            Game.DebugWalk = (d > 1.5) ? (Vector3)((to - (up * to.Dot(up))).Normalized()) : (Vector3)(null);
            // Toques cortos: mantenerlo carga el golpe fuerte.
            SpellPhoto.Attack = d < 2.4 && (D.Mod(_clock, 0.35)) < 0.08;
            if (_combat.DebugContact is not null)
            {
                _combat.DebugContact = null;
                shots++;
                if (Game.DebugTimeScale == 0)
                {
                    await _shot($"golpe_{name}");
                    CombatController.OnHit = null;
                }
            }
            await _wait(4L);
        }
        SpellPhoto.Attack = null;
        CombatController.OnHit = null;
        Game.DebugWalk = null;
        _log($"{name}: {shots} contactos\n  {log.Join("\n  ")}");
        _foe = null;
        _combat.DebugWin();
        await _game(1.8);
    }

    public void _aimAt(Vector3 target)
    {
        var eye = Game.CameraPosition;
        var up = eye.Normalized();
        var to = target - eye;
        var flat = to - (up * to.Dot(up));
        var h = Game.CameraHeading;
        if (flat.Length2 < 1e-8 || h.Length2 < 1e-8)
        {
            return;
        }
        var want = flat.Normalized();
        double yaw = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        double pitch = -System.Math.Atan2(to.Dot(up), flat.Length);
        Game.Look(yaw / FollowCamera.Sensitivity, (pitch - Game.LookPitch) / FollowCamera.Sensitivity);
    }

    public Task _wait(long ms)
    {
        return DartFuture.Delayed(new DartDuration(milliseconds: ms));
    }

    public async Task _game(double s)
    {
        double to = _clock + s;
        while (_clock < to)
        {
            await _wait(4L);
        }
    }

    public async Task _shot(string name)
    {
        Game.DebugTimeScale = 0.0;
        await _wait(60L);
        _write("estado.txt", name);
        await _wait(1000L);
        Game.DebugTimeScale = 1.0;
    }

    public void _write(string file, string text)
    {
        new DartFile($"{D.S(Dir)}/{file}").WriteAsStringSync(text);
    }

    public void _log(string s)
    {
        new DartFile($"{D.S(Dir)}/medidas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
    }
}
