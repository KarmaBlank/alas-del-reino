// Traducido de features/raft/presentation/balsa_photo.dart.
#nullable disable
namespace Worldloom.Features.Raft.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--foto-balsa &lt;carpeta&gt;` (`balsa_y_viento.md` §9) con `--prueba`: arma
/// una balsa desde la orilla con el martillo, se sube, toma la espadilla,
/// rema, iza la vela, sopla y la pasa por una tormenta. Lo medido (cuánto
/// te mueves sobre la cubierta, rapidez, costo, FPS) va a `medidas.txt`.
/// </summary>
public partial class BalsaPhoto
{
    public static string Dir;
    public static BalsaPhoto _run;
    public WorldGame Game;
    public BuildingController Build;
    public double _clock = 0.0;
    public long _frames = 0;
    public System.Func<Vector3> _aim;
    public FlightInput _input = new FlightInput();
    public System.Action _probe;

    public struct CtorPrivate { }
    public BalsaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new BalsaPhoto(default(BalsaPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public PlanetFlightWorld _w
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
        Build = BuildingController.Live;
        CampController.Live.HideHands = () => false;
        System.Action<double> previous = Game.OnBuildFrame;
        Game.OnBuildFrame = (double dt) =>
        {
            if (previous is { } t3_) t3_(dt);
            _clock += dt;
            _frames++;
            System.Func<Vector3> a = _aim;
            if (a is not null)
            {
                _aimAt(a());
            }
            if (_probe is { } t4_) t4_();
        };
        await _wait(9000L);
        Game.ScriptInput = (double _1) => _input;
        try
        {
            await _all();
        }
        catch (System.Exception e)
        {
            var s = new DartStackTrace();
            _log($"FALLÓ: {D.S(e)}\n{D.S(s)}");
        }
        _write("estado.txt", "fin");
    }

    public async Task _all()
    {
        (Vector3, Vector3)? shore = _shore(_me.Position);
        if (shore is null)
        {
            _log("Sin orilla cerca.");
            return;
        }
        var (stand, @out) = shore.Value;
        var o5_ = Game;
        o5_.SetHour(10.0);
        o5_.FirstPersonView = true;
        if (Game.Weather is { } t6_) t6_.WindBaseOverride = 0.3;
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        _place(stand, @out);
        await _game(6.0);
        _place(stand, @out);
        var camp = CampController.Live;
        camp.Receive(new DartMap<string, long>
        {
            { BuildMaterials.Martillo, 1L },
            { "madera", 90L },
            { "fibra", 90L },
            { "cuerda", 20L },
            { "palo", 20L },
        });
        await _game(0.5);
        long slot = camp.Inventory.Slots.IndexWhere((ItemStack s) => (s is { } t7_ ? t7_.Id : default(string)) == BuildMaterials.Martillo);
        _log($"Martillo en la casilla {slot}.");
        if (slot >= 0)
        {
            camp.Selected.Value = slot;
        }
        // El primer tronco, desde la orilla: lo más cerca que haya hondura.
        Vector3 found = default;
        Build.DebugPick(Pieces.BalsaTroncos);
        for (double far = 1.0; far < 3.6 && (Build.RaftBase is null); far += 0.2)
        {
            var at = stand + (@out * far);
            _aim = () => _onWater(at);
            await _game(0.25);
            var why = Build.DebugAim;
            Build.DebugClick();
            await _game(0.1);
            if (Build.RaftBase is not null)
            {
                found = at;
                _log($"Primer tronco a {D.ToStringAsFixed(far, 1L)} u de los pies.");
            }
            else if (far > 3.3)
            {
                _log($"No se pudo: {D.S(why)}");
            }
        }
        if (found is null)
        {
            return;
        }
        await _game(1.0);
        await _shot("1_primer_tronco");
        // Diez más mirando el agua al lado, como lo haría alguien.
        var f = Build.RaftBase.Frame;
        (double H, double X, double Z) l = f.ToLocal(stand);
        bool alongX = System.Math.Abs(l.X) > System.Math.Abs(l.Z);
        double sign = alongX ? -D.Sign(l.X) : -D.Sign(l.Z);
        // Dos vueltas: lo que quedó lejos se pone desde los troncos.
        for (long n = 0; n < 24; n++)
        {
            long i = D.DivInt((D.Mod(n, 12)), 3);
            long j = (D.Mod(n, 3)) - 1;
            {
                double a = (i * sign + 0.5) * 0.7;
                double b = (j + 0.5) * 0.7;
                var (x, z) = alongX ? (a, b) : (b, a);
                if (RaftRules.LogsOf(Build.State.PiecesOf(Build.RaftBase.Id)).Contains(RaftRules.CellOf(x, z)))
                {
                    continue;
                }
                (double H, double X, double Z) near2 = f.ToLocal(_me.Position);
                double d = System.Math.Sqrt(D.Pow(near2.X - x, 2L) + D.Pow(near2.Z - z, 2L));
                if (d > 2.6 || n >= 12)
                {
                    // Más cerca: sobre los troncos ya puestos.
                    var (sx, sz) = alongX ? (System.Math.Max(0L, i - 1) * sign * 0.7 + 0.35, 0.35) : (0.35, System.Math.Max(0L, i - 1) * sign * 0.7 + 0.35);
                    _stand(f.ToWorld(sx, sz, 0.2));
                    await _game(0.6);
                }
                _aim = () => f.ToWorld(x, z, -0.1);
                await _game(0.25);
                var why = ($"{D.S(Build.DebugAim)} ({_me.Mode.EnumName}, nada {D.S(_me.Afloat)}, " + $"a {D.ToStringAsFixed(d, 1L)} u)");
                long before = Build.RaftPieces;
                Build.DebugClick();
                await _game(0.12);
                if (Build.RaftPieces == before)
                {
                    _log($"Tronco ({i}, {j}): {why}");
                }
            }
        }
        _log($"Piezas: {Build.RaftPieces}.");
        const double near = 0.35;
        double mid = (1.5 * sign + 0.5) * 0.7;
        Vector3 on(double a, double b, double h = 0.05)
        {
            return alongX ? f.ToWorld(a, b, h) : f.ToWorld(b, a, h);
        }
        _stand(on(mid + 0.6 * sign, near, 0.2));
        await _game(0.6);
        Build.DebugPick(Pieces.MastilVela);
        _aim = () => on(mid - 0.35 * sign, near);
        await _game(0.3);
        _log($"Mástil: {(Build.DebugAim ?? "bien")}");
        Build.DebugClick();
        await _game(0.3);
        Build.DebugPick(Pieces.Espadilla);
        _stand(on(near + 0.6 * sign, near, 0.2));
        _aim = () => on(near - 0.2 * sign, near);
        await _game(0.5);
        _log($"Espadilla: {(Build.DebugAim ?? "bien")}");
        Build.DebugClick();
        await _game(0.5);
        _log($"Piezas: {Build.RaftPieces}.");
        await _shot("2_armada");
        Build.ToggleCatalog();
        await _game(0.5);
        await _shot("2_menu");
        Build.ToggleCatalog();
        await _game(0.3);
        // Quieto sobre la cubierta: cuánto te mueves respecto a ella.
        camp.Selected.Value = D.Mod((D.L(camp.Selected.Value) + 1), 8);
        _aim = null;
        await _game(1.0);
        await _steady("Quieto", 4.0);
        // Del agua a la cubierta: nadando contra el borde.
        var r = RaftController.Live;
        var edge = on(near + 0.7 * sign, near + 2.2);
        var deck = on(near, near, 0.4);
        var o8_ = _me;
        o8_.Position.SetFrom(edge);
        o8_.Mode = MotionMode.Grounded;
        _aim = () => deck;
        await _game(0.8);
        _log($"En el agua: arriba {D.S(r.Aboard)}, nada {D.S(_me.Afloat)}.");
        _input = new FlightInput(pitch: 1.0);
        for (double t = 0.0; t < 6L && (!(r.Aboard && (!_me.Afloat))); t += 0.1)
        {
            await _game(0.1);
            if ((D.Mod(D.Round((t * 10L)), 5)) == 0)
            {
                (double H, double X, double Z) l2 = f.ToLocal(_me.Position);
                _log(($"  {D.ToStringAsFixed(t, 1L)} s: {D.ToStringAsFixed(l2.X, 2L)}, " + $"{D.ToStringAsFixed(l2.Z, 2L)}, alto {D.ToStringAsFixed(l2.H, 2L)}, " + $"nada {D.S(_me.Afloat)}"));
            }
        }
        _input = new FlightInput();
        await _game(0.6);
        _log($"Trepó: arriba {D.S(r.Aboard)}, nada {D.S(_me.Afloat)}.");
        _aim = null;
        double ahead()
        {
            return Game.CameraHeading.Dot(Vector3.Create(((RaftBody)(object)r.Bodies.First).Bow.X, ((RaftBody)(object)r.Bodies.First).Bow.Y, ((RaftBody)(object)r.Bodies.First).Bow.Z));
        }
        var oar = Build.RaftOar;
        if (oar is null)
        {
            _log("Sin espadilla.");
            return;
        }
        if (!r.Take(oar))
        {
            _log("No se tomó la espadilla.");
            return;
        }
        await _game(1.0);
        _log($"Miro a la proa: {D.ToStringAsFixed(ahead(), 2L)}.");
        await _shot("3_espadilla_1p");
        _depths();
        _input = new FlightInput(pitch: 1.0);
        await _game(4.0);
        _log($"Remando: {_v()}");
        await _shot("4_remando_1p");
        await _game(8.0);
        _input = new FlightInput(pitch: 1.0, turn: 1.0);
        await _game(2.0);
        Game.FirstPersonView = false;
        await _game(1.0);
        _log($"Doblando miro a la proa: {D.ToStringAsFixed(ahead(), 2L)}.");
        await _shot("5_doblando_3p");
        _input = new FlightInput(action: true);
        await _game(0.2);
        _input = new FlightInput();
        var open = _openSea(_me.Position);
        if (open is null)
        {
            _log("Sin mar abierto cerca.");
            return;
        }
        _log($"A mar abierto, a {D.Round((open - _me.Position).Length)} u.");
        r.DebugMoveTo(open);
        await _game(3.0);
        _log($"Sigo a bordo: {D.S(r.Aboard)}, con la espadilla: {D.S(r.Steering)}.");
        // La vela, con el viento a favor: dobla hasta tenerlo de popa.
        for (double t = 0.0; t < 14L; t += 0.1)
        {
            var b = ((RaftBody)(object)r.Bodies.First);
            var w = Game.Weather.Wind.Direction;
            double side = b.Side.X * w.X + b.Side.Y * w.Y + b.Side.Z * w.Z;
            double ahead2 = b.Bow.X * w.X + b.Bow.Y * w.Y + b.Bow.Z * w.Z;
            if (ahead2 > 0.9)
            {
                break;
            }
            _input = new FlightInput(turn: (side >= 0L) ? 1.0 : -1.0, pitch: 0.4);
            await _game(0.1);
        }
        _input = new FlightInput();
        await _game(6.0);
        _log($"A vela con brisa: {_v()}");
        await _shot("6_vela_3p");
        Game.FirstPersonView = true;
        await _game(1.0);
        await _shot("7_vela_1p");
        await _steady("Navegando", 5.0);
        var eye = Game.CameraPosition;
        r.Blow(eye, Game.CameraHeading);
        await _game(1.0);
        _log($"Con el Soplo: {_v()}");
        r.Blow(Game.CameraPosition, Game.CameraHeading);
        await _game(0.1);
        await _shot("8_soplo");
        if (Game.Weather is { } t9_) t9_.WindBaseOverride = 1.0;
        await _game(8.0);
        _log($"En tormenta: {_v()}");
        await _steady("Tormenta", 5.0);
        await _shot("9_tormenta_1p");
        Game.FirstPersonView = false;
        await _game(1.0);
        await _shot("10_tormenta_3p");
    }

    public string _v()
    {
        (double Fill, double Open, double Speed) m = RaftController.Live.DebugMine.Value;
        var b = ((RaftBody)(object)RaftController.Live.Bodies.First);
        double deep(double a)
        {
            var p = (b.Radial * b.Radius) + (b.Bow * a);
            var d = Vector3.Create(p.X, p.Y, p.Z).Normalized();
            return _w.WaterRadius(d, _w.Time) - _w.FloorRadius(d);
        }
        return ($"encallada {D.S(b.Aground)}, hondo popa {D.ToStringAsFixed(deep(-1.4), 2L)} " + $"medio {D.ToStringAsFixed(deep(0.0), 2L)} proa {D.ToStringAsFixed(deep(1.4), 2L)}, " + $"{D.ToStringAsFixed(m.Speed, 2L)} u/s, vela {D.ToStringAsFixed(m.Open, 2L)}, " + $"llena {D.ToStringAsFixed(m.Fill, 2L)}, balsas " + $"{D.ToStringAsFixed(RaftController.Live.LastMs, 2L)} ms");
    }

    /// <summary>
    /// Mira [s] segundos cuánto cambia tu lugar en el marco de la balsa de un
    /// cuadro a otro, y los FPS.
    /// </summary>
    public async Task _steady(string name, double s)
    {
        Vector3 last = default;
        double worst = 0.0;
        double sum = 0.0;
        long n = 0;
        double ms = 0.0;
        long f0 = _frames;
        var sw = new DartStopwatch();
        sw.Start();
        _probe = () =>
        {
            var f = Build.RaftBase.Frame;
            (double H, double X, double Z) l = f.ToLocal(Game.ViewState.Rider.Position);
            var p = Vector3.Create(l.X, l.H, l.Z);
            if (last is var s10_ && s10_ is { } t11_ && t11_ is var q)
            {
                double d = p.DistanceTo(q);
                worst = System.Math.Max(worst, d);
                sum += d;
                n++;
            }
            ms = System.Math.Max(ms, RaftController.Live.LastMs);
            last = p;
        };
        await _game(s);
        _probe = null;
        double secs = sw.ElapsedMicroseconds / 1e6;
        _log(($"{name}: tiembla {D.ToStringAsFixed(((sum / System.Math.Max((double)1L, (double)n)) * 1000L), 2L)} mm " + $"por cuadro (peor {D.ToStringAsFixed((worst * 1000L), 1L)} mm); " + $"{D.ToStringAsFixed(((_frames - f0) / secs), 1L)} FPS; balsas hasta " + $"{D.ToStringAsFixed(ms, 2L)} ms."));
    }

    /// <summary>
    /// Un lugar donde pararse con agua honda a menos de 3,2 u y mar abierto
    /// más allá: (pies, hacia el agua).
    /// Un punto con más de 2 u de hondura en 150 u a la redonda.
    /// </summary>
    public Vector3 _openSea(Vector3 from)
    {
        double depth(Vector3 d)
        {
            return _w.SeaRadius - _w.FloorRadius(d);
        }
        var up = from.Normalized();
        var t = _tangentTo(up, Vector3.Create(0.3, 0.8, 0.5));
        var b = up.Cross(t);
        for (double r = 0.0; r < 4000L; r += 50L)
        {
            for (long k = 0; k < 24; k++)
            {
                double a = (2L * System.Math.PI * k) / 24L;
                var at = from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)));
                bool ok = depth(at.Normalized()) > 2L;
                for (double q = 10.0; ok && q <= 150L; q += 10L)
                {
                    for (long j = 0; ok && j < 16; j++)
                    {
                        double c = (2L * System.Math.PI * j) / 16L;
                        ok = depth((at + (t * (q * System.Math.Cos(c))) + (b * (q * System.Math.Sin(c)))).Normalized()) > 2L;
                    }
                }
                if (ok)
                {
                    return at.Normalized() * _w.SeaRadius;
                }
            }
        }
        return null;
    }

    public (Vector3, Vector3)? _shore(Vector3 from)
    {
        return _shoreWith(from, 0.3) ?? _shoreWith(from, -2.0);
    }

    public (Vector3, Vector3)? _shoreWith(Vector3 from, double leeward)
    {
        double depth(Vector3 d)
        {
            return _w.SeaRadius - _w.FloorRadius(d);
        }
        var up = from.Normalized();
        var t = _tangentTo(up, Vector3.Create(0.3, 0.8, 0.5));
        var b = up.Cross(t);
        for (double r = 20.0; r < 3000L; r += 12L)
        {
            for (long k = 0; k < 24; k++)
            {
                double a = (2L * System.Math.PI * k) / 24L;
                var way = (t * System.Math.Cos(a)) + (b * System.Math.Sin(a));
                // Que el viento lleve mar adentro.
                if (way.Dot(Game.Weather.Wind.Direction) < leeward)
                {
                    continue;
                }
                if (depth((from + (way * r)).Normalized()) < 1L)
                {
                    continue;
                }
                // Hacia atrás hasta tocar tierra.
                for (double q = r; q > r - 40L; q -= 0.2)
                {
                    var d = (from + (way * q)).Normalized();
                    if (depth(d) > (-0.12))
                    {
                        continue;
                    }
                    bool ok = depth((from + (way * (q + 2.8))).Normalized()) > 0.7;
                    // Limpio de bancos: 24 u seguidas, con el ancho de la balsa.
                    var across = up.Cross(way);
                    for (double m = 3.0; ok && m < 24L; m += 0.5)
                    {
                        foreach (double s in DartList<double>.Unmodifiable(new double[] { -3.0, -1.5, 0.0, 1.5, 3.0 }))
                        {
                            ok &= depth((from + (way * (q + m)) + (across * s)).Normalized()) > 0.7;
                        }
                    }
                    for (double m = 24.0; ok && m < 120L; m += 6L)
                    {
                        ok = depth((from + (way * (q + m))).Normalized()) > 0.8;
                    }
                    if (ok)
                    {
                        var d0 = d * _w.SurfaceRadius(d);
                        return (d0, _tangentTo(d, way));
                    }
                    break;
                }
            }
        }
        return null;
    }

    public Vector3 _onWater(Vector3 near)
    {
        var d = near.Normalized();
        return d * _w.WaterRadius(d, _w.Time);
    }

    /// <summary>
    /// El fondo alrededor de la balsa (sobre el mar), dos veces: el que usa
    /// la física y el natural.
    /// </summary>
    public void _depths()
    {
        var b = ((RaftBody)(object)RaftController.Live.Bodies.First);
        Vector3 v(Vector3OfVector3 p)
        {
            return Vector3.Create(p.X, p.Y, p.Z);
        }
        var c = v(b.Radial * b.Radius);
        var bow = v(b.Bow);
        var side = v(b.Side);
        var me = _me.Position - c;
        _log(($"Yo: proa {D.ToStringAsFixed(me.Dot(bow), 2L)}, " + $"lado {D.ToStringAsFixed(me.Dot(side), 2L)}, " + $"alto {D.ToStringAsFixed((_me.Position.Length - _w.SeaRadius), 2L)}"));
        for (double a = 2.8; a > (-3L); a -= 0.7)
        {
            var row = new DartStringBuffer(DartString.PadLeft(D.ToStringAsFixed(a, 1L), 5L));
            for (double s = -2.1; s < 2.2; s += 0.7)
            {
                var d = (c + (bow * a) + (side * s)).Normalized();
                double? x = (_w.VoxelGround is { } t12_ ? t12_(d) : default(double?));
                double n = _w.Sampler.Elevation(d.X, d.Y, d.Z) * _w.Sampler.Config.MaxElevation;
                row.Write(($"  {D.ToStringAsFixed(n, 2L)}" + $"/{((x is null) ? "-" : D.ToStringAsFixed((x.Value - _w.SeaRadius), 2L))}"));
            }
            _log($"{D.S(row)}");
        }
    }

    public void _stand(Vector3 at)
    {
        var o13_ = _me;
        o13_.Position.SetFrom(at);
        o13_.Speed = 0.0;
        o13_.Climb = 0.0;
        o13_.InWater = false;
        o13_.Afloat = false;
        o13_.Mode = MotionMode.Grounded;
    }

    public void _place(Vector3 near, Vector3 heading)
    {
        var d = near.Normalized();
        var o14_ = _me;
        o14_.Position.SetFrom(d * (_w.SurfaceRadius(d) + 0.12));
        o14_.Forward = _tangentTo(d, heading);
        o14_.Speed = 0.0;
        o14_.Climb = 0.0;
        o14_.Mode = MotionMode.Grounded;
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

    public static Vector3 _tangentTo(Vector3 up, Vector3 v)
    {
        var o15_ = (v - (up * v.Dot(up)));
        o15_.Normalize();
        return o15_;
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
        _write("estado.txt", name);
        await _wait(1100L);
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
