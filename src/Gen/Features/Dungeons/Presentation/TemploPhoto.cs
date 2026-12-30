// Traducido de features/dungeons/presentation/templo_photo.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Presentation;


/// <summary>
/// `--foto-templo &lt;carpeta&gt;` (`mazmorras.md`) con `--prueba`: va al templo
/// más cercano, lo recorre sala por sala caminando, pelea con la guardia,
/// prende los braseros y abre el cofre. Mide en `medidas.txt`.
/// </summary>
public partial class TemploPhoto
{
    public static string Dir;
    public static TemploPhoto _run;
    public const double _mid = 4.8999999999999995;
    public WorldGame Game;
    public TempleSite Site;
    public double _clock = 0.0;
    public System.Func<Vector3> _aim;
    public readonly DartStopwatch _real = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });
    public long _frames = 0;
    public long _worstUs = 0;
    public long _lastUs = 0;
    public readonly DartList<string> _trail = new DartList<string>();
    public long _since = 0;

    public struct CtorPrivate { }
    public TemploPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        D.Unawaited((_run = new TemploPhoto(default(TemploPhoto.CtorPrivate)))._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public async Task _go()
    {
        while ((CampController.Live is { } t3_ ? t3_.Game.LoadTimes.ContainsKey("shaders") : default(bool?)) != true)
        {
            await _wait(200L);
        }
        Game = CampController.Live.Game;
        System.Action<double> previous = Game.OnBuildFrame;
        Game.OnBuildFrame = (double dt) =>
        {
            if (previous is { } t4_) t4_(dt);
            _clock += dt * Game.DebugTimeScale;
            long now = _real.ElapsedMicroseconds;
            _frames++;
            _worstUs = System.Math.Max(_worstUs, now - _lastUs);
            _lastUs = now;
            // La foto no es la pelea: que no me canse a mitad del recorrido.
            if (Game.Health.Fraction < 0.5)
            {
                Game.Health.Value = Game.Health.Tuning.Max;
            }
            System.Func<Vector3> a = _aim;
            if (a is not null)
            {
                _aimAt(a());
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
        var o5_ = Game;
        o5_.DebugWalk = null;
        o5_.DebugJump = false;
        o5_.DebugTimeScale = 1.0;
        _write("estado.txt", "fin");
    }

    public (double H, double X, double Z) _at(double x, double cells, double h = 0.0)
    {
        return (H: h, X: x, Z: cells * TemplePlan.C);
    }

    public async Task _all()
    {
        var c = DungeonController.Live;
        await _clear();
        var from = _me.Position.Clone();
        var s = c.Nearest(from, 9000.0);
        if (s is null)
        {
            _log("Sin templo a 9 000 u.");
            return;
        }
        var at = s.Center * s.Floor;
        _log(($"Templo a {D.Round(at.DistanceTo(from))} u, {s.Steps} escalones, " + $"zócalo de {s.Skirt} niveles."));
        Site = new TempleSite(s, Game.Config.Radius);
        Game.FirstPersonView = true;
        if (DartPlatform.Environment["TEMPLO_SOLO"] == "foso")
        {
            _ground(at - (Site.Frame.North * 32.0));
            await _game(6.0);
            _put(_at(6.5 * TemplePlan.C, TempleRoom.Foso.Start + 0.4));
            await _game(1.0);
            _pit((double)TempleRoom.Foso.Start);
            return;
        }
        // Afuera: a lo lejos, de frente y de costado.
        var up = Site.Frame.Up;
        var front = -Site.Frame.North;
        _aim = () => at + (up * 5.0);
        _ground(at + (front * 330.0));
        await _game(22.0);
        await _shot("templo_01_lejos");
        _ground(at + (front * 90.0) + (Site.Frame.East * 40.0));
        await _game(5.0);
        await _shot("templo_02_medio");
        _ground(at + (front * 32.0));
        await _game(4.0);
        await _shot("templo_03_frente");
        c.WorstFrameUs = 0L;
        // Subir la escalinata a pie y entrar.
        _put(_at(_mid, (-s.Steps) - 3.0), ground: true);
        _aim = () => Site.World(_at(_mid, 6.0, 0.6));
        await _game(1.0);
        double sw = _clock;
        await _walk(_at(_mid, 2.5), 9.0);
        _log($"Escalinata: {_where()} en {D.ToStringAsFixed((_clock - sw), 1L)} s.");
        await _shot("templo_04_atrio");
        // Las galerías, por la luz; y el rincón oscuro.
        long g0 = TempleRoom.Galerias.Start;
        var maze = new TempleMaze(s.Id);
        (double H, double X, double Z) mid((long, long) c2)
        {
            return _at((2 * c2.Item1 + 1) * TemplePlan.C, g0 + 2 * c2.Item2 + 1.0);
        }
        double t1 = _clock;
        _reset();
        foreach (var it6_ in maze.Path.Indexed)
        {
            long i = it6_.Item1;
            (long, long) c2 = it6_.Item2;
            (double H, double X, double Z) next = (i + 1 < maze.Path.Length) ? mid(maze.Path[i + 1]) : _at(_mid, g0 + 16.0);
            _aim = () => Site.World(next, 0.35);
            await _walk(mid(c2), 5.0);
            if ((i == 2) || (i == (D.DivInt(maze.Path.Length, 2))))
            {
                await _shot($"templo_04b_galerias_{i}");
            }
        }
        _fps(($"Galerías ({maze.Path.Length} tramos, " + $"{D.ToStringAsFixed((_clock - t1), 0L)} s)"));
        _aim = () => Site.World(TemplePlan.Nook(s.Id), 0.2);
        (double H, double X, double Z) from1 = TemplePlan.Nook(s.Id);
        _put((H: 0.0, X: from1.X + 0.35, Z: from1.Z + 0.35));
        await _game(1.0);
        _log($"Rincón: E del cofre chico {D.S(c.WantsE)}.");
        await _shot("templo_04c_rincon");
        _aim = () => Site.World(_at(_mid, TempleRoom.Foso.Start + 3.0, 0.0));
        _put(_at(_mid, TempleRoom.Foso.Start - 0.6));
        // El foso: mirarlo, cruzarlo a saltos, y caerse y volver a subir.
        double z = (double)TempleRoom.Foso.Start;
        _aim = () => Site.World(_at(_mid, z + 9L, 0.0));
        await _walk(_at(6.5 * TemplePlan.C, z + 0.4), 6.0);
        await _shot("templo_05_foso");
        await _pit(z);
        // La guardia.
        double g = (double)TempleRoom.Guardia.Start;
        _put(_at(_mid, g - 0.5));
        _aim = () => Site.World(_at(_mid, g + 10L, 0.4));
        _reset();
        await _walk(_at(_mid, g + 2.5), 4.0);
        await _game(1.6);
        _reset();
        _log($"Pelea abierta: {D.S((CombatController.Live is { } t7_ ? ((bool?)t7_.Busy) : default(bool?)))}.");
        await _shot("templo_06_guardia");
        await _game(4.0);
        await _shot("templo_07_guardia");
        _fps("Guardia");
        var cc = CreatureController.Live;
        for (long i = 0; i < 3; i++)
        {
            var p = cc.CenterOf($"duelo:templo:{s.Id}:{i}");
            if (p is not null)
            {
                (double H, double X, double Z) l = Site.Local(p);
                _log(($"  guardia {i} en {_f(l.X)}, {_f(l.Z / TemplePlan.C)} celdas, " + $"alto {_f(l.H)}."));
            }
        }
        if (CombatController.Live is { } t8_) t8_.DebugWin();
        await _game(1.2);
        _aim = () => Site.World(_at(_mid, (double)TempleRoom.Guardia.End, 0.5));
        await _shot("templo_08_losa_baja");
        await _game(2.5);
        _log($"Guardia vencida: {D.S((c.DebugOpen(s.Id) is { } t9_ ? ((bool?)t9_.Item2.GuardsDown) : default(bool?)))}.");
        // El fuego: cada brasero con la llama de verdad.
        double f = (double)TempleRoom.Fuego.Start;
        await _walk(_at(_mid, f + 2.0), 14.0);
        _log($"Pasó la losa: {_where()}.");
        _aim = () => Site.World(_at(_mid, f + 9L, 0.6));
        await _game(0.6);
        await _shot("templo_09_fuego_apagado");
        foreach (var it10_ in TemplePlan.Braziers.Indexed)
        {
            long i = it10_.Item1;
            (double H, double X, double Z) b = it10_.Item2;
            bool lit = FireController.Live.Ignite(Site.World(b, TemplePlan.Flame));
            await _game(0.5);
            if (i == 1)
            {
                await _shot("templo_10_fuego_dos");
            }
            if (!lit)
            {
                _log($"El brasero {i} no prendió.");
            }
        }
        await _game(3.0);
        await _shot("templo_11_fuego");
        _reset();
        await _game(2.0);
        _fps("Fuego");
        // El tesoro.
        _aim = () => Site.World(TemplePlan.Chest, 0.2);
        await _walk((H: 0.0, X: TemplePlan.Chest.X, Z: TemplePlan.Chest.Z - 0.8), 12.0);
        _log($"Tesoro: {_where()}; E del cofre: {D.S(c.WantsE)}.");
        await _shot("templo_12_tesoro");
        if (c.WantsE)
        {
            c.Interact();
        }
        await _game(3.2);
        _aim = () => Site.World(_at(_mid, TempleRoom.Tesoro.End + 6.0, 0.4));
        await _game(0.6);
        await _shot("templo_13_salida");
        _log($"Cuadro más caro del templo: {c.WorstFrameUs} µs.");
    }

    /// <summary>Los saltos entre pilares y la escalera de mano.</summary>
    public async Task _pit(double z)
    {
        long ok = 0;
        foreach (var it11_ in TemplePlan.Pillars)
        {
            long i = it11_.Item1;
            long j = it11_.Item2;
            (double H, double X, double Z) to = _at((i + 0.5) * TemplePlan.C, z + j + 0.5);
            if (await _hop(to))
            {
                ok++;
            }
            else
            {
                var was = _where();
                await _game(0.8);
                _log(($"  salto {ok + 1} (a {i},{j}): cayó, {was}; suelto, {_where()}." + $"\n    {_trail.Join(" ")}"));
                _put(to);
                await _game(0.3);
            }
        }
        _log($"Foso: {ok} de {TemplePlan.Pillars.Length} saltos a la primera.");
        _put(_at(2.5 * TemplePlan.C, z + 3L, (-TemplePlan.Podium) * TemplePlan.L));
        _aim = () => Site.World(_at(2.5 * TemplePlan.C, z + 1L, 0.6));
        await _game(1.0);
        await _shot("templo_05b_escalera");
        await _walk(_at(2.5 * TemplePlan.C, z + 0.4), 12.0);
        _log($"Escalera del foso: {_where()}.");
    }

    public async Task<bool> _hop((double H, double X, double Z) to)
    {
        double t0 = _clock;
        _trail.Clear();
        double mark = 0.0;
        (double H, double X, double Z) from = Site.Local(_me.Position);
        while (_clock - t0 < 2.2)
        {
            (double H, double X, double Z) me = Site.Local(_me.Position);
            double dx = to.X - me.X;
            double dz = to.Z - me.Z;
            double d = System.Math.Sqrt(dx * dx + dz * dz);
            if (_clock >= mark)
            {
                mark = _clock + 0.12;
                _trail.Add(($"{_f(me.X / TemplePlan.C)}/{_f((me.Z / TemplePlan.C) - TempleRoom.Foso.Start)}/{_f(me.H)}" + $"{(_me.IsGrounded ? "" : "a")}"));
            }
            if (d < 0.18)
            {
                var o12_ = Game;
                o12_.DebugJump = false;
                o12_.DebugWalk = null;
                await _game(0.35);
                return Site.Local(_me.Position).H > (-0.3);
            }
            var o13_ = Game;
            o13_.DebugWalk = ((Site.Frame.East * dx) + (Site.Frame.North * dz)).Normalized();
            // Como una persona: camina y salta al llegar al borde.
            o13_.DebugJump = d > 0.75 && System.Math.Max(System.Math.Abs((me.X - from.X)), System.Math.Abs((me.Z - from.Z))) > 0.2;
            await _wait(4L);
        }
        var o14_ = Game;
        o14_.DebugWalk = null;
        o14_.DebugJump = false;
        return Site.Local(_me.Position).H > (-0.3);
    }

    public async Task _walk((double H, double X, double Z) to, double most)
    {
        double t0 = _clock;
        while (_clock - t0 < most)
        {
            (double H, double X, double Z) me = Site.Local(_me.Position);
            double dx = to.X - me.X;
            double dz = to.Z - me.Z;
            if (dx * dx + dz * dz < 0.06)
            {
                break;
            }
            Game.DebugWalk = ((Site.Frame.East * dx) + (Site.Frame.North * dz)).Normalized();
            await _wait(4L);
        }
        Game.DebugWalk = null;
        await _game(0.3);
    }

    public string _where()
    {
        (double H, double X, double Z) l = Site.Local(_me.Position);
        return $"({_f(l.X)}, celda {_f(l.Z / TemplePlan.C)}, alto {_f(l.H)})";
    }

    public static string _f(double v)
    {
        return D.ToStringAsFixed(v, 2L);
    }

    public void _reset()
    {
        _frames = 0L;
        _worstUs = 0L;
        _lastUs = _real.ElapsedMicroseconds;
        _since = _lastUs;
    }

    public void _fps(string name)
    {
        double s = (_real.ElapsedMicroseconds - _since) / 1e6;
        _log(($"{name}: {D.ToStringAsFixed((_frames / s), 1L)} FPS, " + $"peor cuadro {D.ToStringAsFixed(((double)_worstUs / 1000), 1L)} ms."));
    }

    public void _put((double H, double X, double Z) p, bool ground = false)
    {
        var w = Site.World(p, 0.3);
        if (ground)
        {
            _ground(w);
            return;
        }
        _set(w, Site.Frame.North);
    }

    public void _ground(Vector3 p)
    {
        var d = p.Normalized();
        _set(d * (Game.FlightWorld.SurfaceRadius(d) + 0.12), Site.Frame.Center - p);
    }

    public void _set(Vector3 p, Vector3 heading)
    {
        var up = p.Normalized();
        var o15_ = _me;
        o15_.Position.SetFrom(p);
        o15_.Forward = (heading - (up * heading.Dot(up))).Normalized();
        o15_.Speed = 0.0;
        o15_.Climb = 0.0;
        o15_.Mode = MotionMode.Falling;
        _me.Drift.SetZero();
    }

    public async Task _clear()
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
        if (cc is null)
        {
            return;
        }
        if (cc.Riding)
        {
            cc.DebugDismount();
            await _game(1.0);
        }
        if (cc.DebugCompanion is not null)
        {
            cc.ToggleCompanion();
            await _game(1.0);
        }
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
