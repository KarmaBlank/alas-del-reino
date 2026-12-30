// Traducido de features/threads/presentation/hilos_photo.dart.
#nullable disable
namespace Worldloom.Features.Threads.Presentation;


/// <summary>
/// `--foto-hilos &lt;carpeta&gt;` (`santuarios_y_mazmorras.md` §3) con
/// `--prueba`: planea y tira el gancho a un árbol y a la criatura, desde el
/// suelo y el aire, en 1.ª y 3.ª persona. En cada foto el tiempo del juego
/// se detiene para que salga el instante; lo medido va a `medidas.txt`.
/// </summary>
public partial class HilosPhoto
{
    public static string Dir;
    public static HilosPhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public System.Action<double> _hook;
    public System.Func<Vector3> _aim;
    public readonly DartMap<string, DartList<double>> _speeds = new DartMap<string, DartList<double>>();

    public struct CtorPrivate { }
    public HilosPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new HilosPhoto(default(HilosPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public FlightWorld _w
    {
        get => Game.FlightWorld;
    }

    public async Task _go()
    {
        while ((CampController.Live is { } t2_ ? t2_.Game.LoadTimes.ContainsKey("shaders") : default(bool?)) != true)
        {
            await _wait(200L);
        }
        Game = CampController.Live.Game;
        // Sin interfaz se esconden también las manos, y aquí son lo que se mira.
        CampController.Live.HideHands = () => false;
        System.Action<double> previous = Game.OnBuildFrame;
        _hook = (double dt) =>
        {
            if (previous is { } t3_) t3_(dt);
            _clock += dt * Game.DebugTimeScale;
            System.Func<Vector3> a = _aim;
            if (a is not null)
            {
                _aimAt(a());
            }
        };
        Game.OnBuildFrame = _hook;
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
        ThreadController.DebugHeld = false;
        var o4_ = Game;
        o4_.DebugWalk = null;
        o4_.DebugJump = false;
        o4_.DebugTimeScale = 1.0;
        _write("estado.txt", "fin");
    }

    public async Task _all()
    {
        var start = _me.Position.Clone();
        bool hookOnly = DartPlatform.Environment["WORLDLOOM_HILOS"] == "gancho";
        if (!hookOnly)
        {
            await _shrine();
        }
        _place(start, 0.0, _me.Forward);
        await _game(4.0);
        var tree = _solidNear(start);
        if (tree is null)
        {
            _log("Sin árbol ni roca cerca.");
            return;
        }
        var up = tree.Normalized();
        var away = _clearSide(tree, 20.0) ?? _tangentTo(up, start - tree);
        foreach (bool first in DartList<bool>.Of(new bool[] { true, false }))
        {
            string v = first ? "1p" : "3p";
            Game.FirstPersonView = first;
            if (hookOnly)
            {
                await _hookTree(tree, away, v);
                if (first)
                {
                    continue;
                }
            }
            else
            {
                // Planeo: desde 26 u de alto hacia el árbol.
                _aim = () => _me.Position + (_me.Forward * 10.0) - (_me.Up * 1.5);
                _place(tree + (away * 40.0), 26.0, -away);
                await _clear();
                _place(tree + (away * 40.0), 26.0, -away);
                await _game(0.35);
                var o5_ = Game;
                o5_.DebugWalk = _me.Forward.Clone();
                o5_.DebugJump = true;
                await _game(0.17);
                await _shot($"planeo_{v}_1_tejiendo");
                await _game(1.2);
                await _shot($"planeo_{v}_2");
                var from = _me.Position.Clone();
                double at = _clock;
                await _game(1.5);
                double s = _clock - at;
                _log(($"Planeo {v}: baja {D.ToStringAsFixed(((from.Length - _me.Position.Length) / s), 2L)} u/s, " + $"avanza {D.ToStringAsFixed(_me.Speed, 2L)} u/s, planeando {D.S(_me.Gliding)}."));
                var right = _me.Forward.Cross(_me.Up);
                Game.DebugWalk = _tangentTo(_me.Up, right);
                await _game(0.5);
                await _shot($"planeo_{v}_3_girando");
                var o6_ = Game;
                o6_.DebugWalk = null;
                o6_.DebugJump = false;
                await _game(3.0);
                await _hookTree(tree, away, v);
                // Soltarlo a medio camino, salir volando y abrir la tela.
                _place(tree + (away * 26.0), 3.0, -away);
                _aim = () => tree + (up * 1.0);
                ThreadController.DebugHeld = true;
                await _game(0.9);
                ThreadController.DebugHeld = false;
                _log($"Suelto {v}: {D.ToStringAsFixed(_me.Velocity.Length, 1L)} u/s, impulso {D.S(_me.Fling)}.");
                await _game(0.15);
                var o7_ = Game;
                o7_.DebugWalk = _me.Forward.Clone();
                o7_.DebugJump = true;
                await _game(0.5);
                await _shot($"gancho_{v}_4_y_planea");
                var o8_ = Game;
                o8_.DebugWalk = null;
                o8_.DebugJump = false;
                await _game(2.0);
            }
            // A la criatura, desde el suelo y desde el aire.
            var cc = CreatureController.Live;
            if (cc is null)
            {
                continue;
            }
            if (cc.Party.Party.IsEmpty || first || hookOnly)
            {
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => (s.Mount == MountKind.Land) && (s.Plan == BodyPlan.Quadruped) && s.MaxSize > 0.8);
                cc.Party.Add(new Companion(genome: CreatureGenome.Create(sp, 1L), name: sp.Name));
            }
            foreach (double high in DartList<double>.Of(new double[] { 0.0, 14.0 }))
            {
                string tag = (high == 0) ? "suelo" : "aire";
                for (long k = 0; k < 6 && (cc.DebugCompanion is null); k++)
                {
                    cc.DebugSummon(cc.Party.Party.Length - 1);
                    await _game(2.5);
                }
                var c = cc.DebugCompanion;
                if (c is null)
                {
                    _log("No salió la criatura.");
                    break;
                }
                await _game(1.5);
                var cu = c.Center.Normalized();
                var side = _tangentTo(cu, away);
                _aim = () => (cc.DebugCompanion is { } t9_ ? t9_.Center : default(Vector3)) ?? (_me.Position + _me.Forward);
                _place(c.Center + (side * 16.0), high, -side);
                await _game((high == 0) ? 0.7 : 0.3);
                ThreadController.DebugHeld = true;
                await _game(0.3);
                await _shot($"criatura_{v}_{tag}_1");
                double t0 = _clock;
                while ((!cc.Riding) && _clock - t0 < 5L)
                {
                    await _wait(8L);
                }
                _log($"Criatura {v} desde el {tag}: {(cc.Riding ? $"montado a los {D.ToStringAsFixed((_clock - t0 + 0.3), 2L)} s" : $"NO MONTÓ (a {D.ToStringAsFixed(c.Center.DistanceTo(_me.Position), 1L)} u)")}.");
                if (!cc.Riding)
                {
                    _log(ThreadController.Live.DebugLast);
                }
                ThreadController.DebugHeld = false;
                await _game(0.6);
                await _shot($"criatura_{v}_{tag}_2");
                if (cc.Riding)
                {
                    cc.DebugDismount();
                }
                await _game(2.0);
            }
        }
        _aim = null;
    }

    /// <summary>El gancho a algo sólido, desde el suelo, a 20 u.</summary>
    public async Task _hookTree(Vector3 tree, Vector3 away, string v)
    {
        _aim = () => tree;
        await _clear();
        _place(tree + (away * 20.0), 0.0, -away);
        await _game(1.2);
        ThreadController.DebugHeld = true;
        await _game(0.1);
        await _shot($"gancho_{v}_1_vuela");
        await _hooked($"Árbol {v}", shot: $"gancho_{v}_2_jala");
        await _game(0.15);
        await _shot($"gancho_{v}_3_llega");
        ThreadController.DebugHeld = false;
        await _game(1.5);
        await _shot($"gancho_{v}_5_arriba");
    }

    /// <summary>
    /// Desde qué lado de [target] se le ve a [far] u, sin lomas ni otros
    /// obstáculos entre medio.
    /// </summary>
    public Vector3 _clearSide(Vector3 target, double far)
    {
        var up = target.Normalized();
        var t = _tangentTo(up, Vector3.Create(0.3, 0.8, 0.5));
        var b = up.Cross(t);
        for (long k = 0; k < 24; k++)
        {
            double a = (2L * System.Math.PI * k) / 24L;
            var side = (t * System.Math.Cos(a)) + (b * System.Math.Sin(a));
            var d = (target + (side * far)).Normalized();
            if (_w.IsWater(d))
            {
                continue;
            }
            var eye = d * (_w.SurfaceRadius(d) + 0.34);
            bool ok = true;
            for (double s = 0.02; s < 0.8 && ok; s += 0.02)
            {
                var q = eye + ((target - eye) * s);
                ok = q.Length > _w.SurfaceRadius(q.Normalized()) + 0.12 && (_w.ObstaclePush(q, 0.15) is null);
            }
            if (ok)
            {
                return side;
            }
        }
        return null;
    }

    /// <summary>
    /// El santuario del inicio (§1.1): desde donde apareces, a 800 u, de
    /// cerca, y al despertarlo.
    /// </summary>
    public async Task _shrine()
    {
        var s = Game.FlightWorld.Sampler;
        var at = HomeShrine.Of(s);
        if (at is null)
        {
            _log("Sin santuario del inicio.");
            return;
        }
        var up = at.Normalized();
        var start = PracticeSite.StartOf(s);
        var to = _tangentTo(up, start - at);
        await _clear();
        Game.FirstPersonView = true;
        _aim = () => at + (up * 26.0);
        foreach (var it10_ in DartList<(string, Vector3, double)>.Of(new (string, Vector3, double)[]
        {
            ("santuario_1_inicio", start, 4.0),
            ("santuario_2_800u", at + (to * 800.0), 7.0),
            ("santuario_3_cerca", at + (to * 55.0), 4.0),
        }))
        {
            var name = it10_.Item1;
            var from = it10_.Item2;
            double wait = it10_.Item3;
            _place(from, 0.0, -to);
            await _game(wait);
            await _shot(name);
        }
        long c = ShrineField.HomeCell;
        var @field = HomeShrineLib.ShrineFieldOf(s);
        // Llegar lo despierta: camina los últimos 9 u.
        for (double k = 9.0; k > 4L; k -= 0.5)
        {
            _place(@field.At(c, c, c).Position + (to * k), 0.0, -to);
            await _wait(60L);
        }
        await _shot("santuario_4_despierta");
        _place(at + (to * 55.0), 0.0, -to);
        await _game(4.0);
        await _shot("santuario_5_despierto");
        // Uno de cada clase de lugar, los más cercanos (§2.1).
        var near = @field.Near(start, 9000.0);
        near.Sort((Shrine a, Shrine b) => D.Compare(a.Position.DistanceToSquared(start), b.Position.DistanceToSquared(start)));
        foreach (var kind in DartList<ShrineKind>.Of(new ShrineKind[] { ShrineKind.Cima, ShrineKind.Orilla, ShrineKind.Borde }))
        {
            var one = ((Shrine)(object)near.Where((Shrine x) => x.Kind == kind).FirstOrNull);
            if (one is null)
            {
                _log($"Sin santuario de {kind.EnumName} a 9 000 u.");
                continue;
            }
            var u = one.Position.Normalized();
            var away = _tangentTo(u, start - one.Position);
            _aim = () => one.Position + (u * 16.0);
            foreach (double far in DartList<double>.Of(new double[] { 260.0, 60.0 }))
            {
                _place(one.Position + (away * far), 0.0, -away);
                await _game((far > 100L) ? 8.0 : 4.0);
                await _shot($"lugar_{kind.EnumName}_{D.Round(far)}");
            }
        }
        _aim = null;
    }

    /// <summary>A pie y sin criatura afuera: que no se cruce en el tiro.</summary>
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

    /// <summary>Espera a que prenda y llegue; anota rapidez y tiempo.</summary>
    public async Task _hooked(string name, string shot)
    {
        double t0 = _clock;
        double top = 0.0;
        bool done = false;
        bool was = false;
        while (_clock - t0 < 6L)
        {
            await _wait(8L);
            var r = _me;
            was = was || r.Hooked;
            top = System.Math.Max(top, r.Velocity.Length);
            if (was && (!done) && _clock - t0 > 0.55)
            {
                done = true;
                await _shot(shot);
            }
            if (was && (!r.Hooked))
            {
                break;
            }
        }
        _log(($"{name}: {(was ? "prendió" : "NO PRENDIÓ")}, " + $"{D.ToStringAsFixed((_clock - t0), 2L)} s, tope {D.ToStringAsFixed(top, 1L)} u/s" + $", apuntar {D.S((ThreadController.Live is { } t11_ ? ((long?)t11_.AimMicros) : default(long?)))} µs."));
        _speeds[name] = DartList<double>.Of(new double[] { top });
    }

    public void _place(Vector3 near, double high, Vector3 heading)
    {
        var d = near.Normalized();
        var o12_ = _me;
        o12_.Position.SetFrom(d * (_w.SurfaceRadius(d) + 0.12 + high));
        o12_.Forward = _tangentTo(d, heading);
        o12_.Speed = 0.0;
        o12_.Climb = 0.0;
        o12_.Mode = (high > 0L) ? MotionMode.Falling : MotionMode.Grounded;
        _me.Drift.SetZero();
    }

    /// <summary>
    /// Un árbol o una roca de más de 1,6 u de alto, con el terreno libre
    /// alrededor.
    /// </summary>
    public Vector3 _solidNear(Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangentTo(up, Vector3.Create(0.3, 0.8, 0.5));
        var b = up.Cross(t);
        for (double r = 6.0; r < 90L; r += 0.7)
        {
            long n = D.Ceil(((2L * System.Math.PI * r) / 0.7));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var d = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (_w.IsWater(d))
                {
                    continue;
                }
                var p = d * (_w.SurfaceRadius(d) + 1.6);
                if (_w.ObstaclePush(p, 0.05) is not null)
                {
                    return p;
                }
            }
        }
        return null;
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
        // En 3.ª la vista se inclina para encuadrar al viajero: se corrige con
        // lo que mira la cámara de verdad, de a poco.
        var m = Game.CameraNode.GlobalTransform;
        double seen = -System.Math.Asin(D.Clamp((double)(D.Also(Vector3.Create(m[8L], m[9L], m[10L]), o13_ => { o13_.Normalize(); })).Dot(up), -1.0, 1.0));
        double turn = (Game.FirstPersonAmount > 0.5) ? pitch - Game.LookPitch : (pitch - seen) * 0.2;
        Game.Look(yaw / FollowCamera.Sensitivity, turn / FollowCamera.Sensitivity);
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 v)
    {
        var o14_ = (v - (up * v.Dot(up)));
        o14_.Normalize();
        return o14_;
    }

    public Task _wait(long ms)
    {
        return DartFuture.Delayed(new DartDuration(milliseconds: ms));
    }

    /// <summary>Segundos del juego.</summary>
    public async Task _game(double s)
    {
        double to = _clock + s;
        while (_clock < to)
        {
            await _wait(4L);
        }
    }

    /// <summary>Detiene el tiempo del juego mientras se saca la foto.</summary>
    public async Task _shot(string name)
    {
        Game.DebugTimeScale = 0.0;
        await _wait(60L);
        _write("estado.txt", name);
        await _wait(1100L);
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
