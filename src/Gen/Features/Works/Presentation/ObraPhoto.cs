// Traducido de features/works/presentation/obra_photo.dart.
#nullable disable
namespace Worldloom.Features.Works.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--foto-obra-grande &lt;carpeta&gt;` (`obras_grandes.md` §8) con `--prueba`: va a la
/// ruina más cercana, despierta su torre con la E, la alimenta desde un
/// cofre y la ve subir hasta el hilo del cielo. Lo medido, a `medidas.txt`.
/// </summary>
public partial class ObraPhoto
{
    public static string Dir;
    public static ObraPhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public long _frames = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _hold;

    public struct CtorPrivate { }
    public ObraPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new ObraPhoto(default(ObraPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public WorksController _works
    {
        get => WorksController.Live;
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
            _clock += dt;
            _frames++;
            if (_hold is var s4_ && s4_ is { } t5_ && t5_ is var h)
            {
                _aim(h);
            }
            var e = _eye;
            var l = _look;
            if ((e is not null) && (l is not null))
            {
                Game.FollowOverride(e, D.Also((l - e), o6_ => { o6_.Normalize(); }), 1.0);
            }
        };
        await _wait(9000L);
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
        var camp = CampController.Live;
        var building = BuildingController.Live;
        var o7_ = Game;
        o7_.SetHour(10.0);
        o7_.FirstPersonView = true;
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        if ((CreatureController.Live is { } t8_ ? t8_.DebugCompanion : default(CreatureBody)) is not null)
        {
            CreatureController.Live.ToggleCompanion();
        }
        var from = _me.Position.Clone();
        var world = _works.Villages.World;
        long ruins = world.Villages.Where((Village v) => v.Kind.EnumName == "ruin").Length;
        for (long i = 0; i < 200 && _works.State.Towers.Length < ruins; i++)
        {
            await _wait(100L);
        }
        Vector3 heart(Tower t2)
        {
            return StationState.PositionOf(building.State, t2.Heart);
        }
        var all = _works.State.Towers.Values.ToList();
        all.Sort((Tower a, Tower b) => D.Compare(heart(a).DistanceTo(from), heart(b).DistanceTo(from)));
        _log(($"Ruinas: {ruins}, torres: {all.Length}, a " + $"{D.S(D.Build(new DartList<long>(), l9_ =>
        {
            foreach (var t2 in all)
            {
                l9_.Add(D.Round(heart(t2).DistanceTo(from)));
            }
        }))} u."));
        if (all.IsEmpty)
        {
            return;
        }
        var t = ((Tower)(object)all.First);
        var h = heart(t);
        var up = h.Normalized();
        var @out = from - h;
        var o10_ = (@out - (up * @out.Dot(up)));
        o10_.Normalize();
        @out = o10_;
        var side = up.Cross(@out);
        _stand(h + (@out * 60.0), -@out);
        await _game(9.0);
        _cam(h + (@out * 26.0) + (up * 3.0), h + (up * 2.0));
        await _game(1.0);
        await _shot("0_ruina");
        _cam(h + (@out * 2.6) + (side * 0.8) + (up * 1.4), h + (up * 0.8));
        await _game(0.5);
        await _shot("1_corazon");
        // Despertarla con la E de verdad.
        _eye = null;
        var inv = camp.Inventory;
        foreach (var id in D.Build(new DartList<string>(), l11_ =>
        {
            foreach (var s in inv.Slots)
            {
                if ((s is { } t13_ ? t13_.Id : default(string)) is { } t12_) l11_.Add(t12_);
            }
        }))
        {
            inv.Remove(id, inv.Count(id));
        }
        await _press(h, up, @out, "Despertar");
        await _game(1.5);
        _cam(h + (@out * 13.0) + (up * 3.5), h + (up * 2.0));
        await _game(1.0);
        await _shot("2_andamio");
        // Entregar de la mochila.
        camp.Receive(new DartMap<string, long> { { "madera", 30L }, { "piedra", 40L } });
        await _game(0.5);
        await _press(h, up, @out, "Entregar");
        _log(($"Mochila después: madera {inv.Count("madera")}, piedra " + $"{inv.Count("piedra")}."));
        await _game(10.0);
        _log(($"Sin hilo, 10 s: {_count(building, t)} piezas. " + $"{_works.StatusOf(t.Heart)}"));
        await _shot("3_empieza");
        // Con un hilo: un molino al lado, atado como lo ata la mano.
        var build = building.State;
        _stand(h + (side * 5.0), -side);
        await _game(1.2);
        long mb = building.PlaceForPhoto(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
        {
            (Pieces.Molino, 0.0, 0.0, 0.0),
        })).Value;
        var mill = build.PiecesOf(mb).LastWhere((PieceRecord p) => p.Type == Pieces.Molino);
        var energy = _works.Energy;
        await _game(0.6);
        camp.Receive(new DartMap<string, long> { { "hilo_urdimbre", 8L } });
        energy.TieAt(mill.Id);
        energy.TieAt(t.Heart);
        await _game(0.6);
        _log(($"Molino: {energy.StatusOf(mill.Id)}. Fuerza en la torre: " + $"{D.ToStringAsFixed(energy.State.ForceOf(t.Heart), 2L)}, pide " + $"{D.S((energy.State.NetOf(t.Heart) is { } t14_ ? ((double?)t14_.Demand) : default(double?)))}."));
        await _shot("3b_hilo");
        // Lo demás, desde un cofre al lado (la obra lo toma sola).
        _stand(h + (@out * 7.0), -@out);
        await _game(1.5);
        long @base = building.PlaceForPhoto(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
        {
            (Pieces.Cofre, 0.0, 0.0, 0.0),
        })).Value;
        long chest = ((PieceRecord)(object)building.State.PiecesOf(@base).First).Id;
        long last = 1;
        long spins = 0;
        var o15_ = _works;
        o15_.Laps.Clear();
        o15_.WorstUs = 0L;
        o15_.TotalUs = 0L;
        o15_.Frames = 0L;
        // A mano se le sube la velocidad: es la prueba del camino, no la espera.
        WorksController.PhotoHurry = 70.0;
        while ((!t.Done) && spins++ < 900)
        {
            _fill(building, t, chest);
            await _game(0.1);
            if (t.Stage != last)
            {
                last = t.Stage;
                double high = 3.0 + 3.6 * last;
                _cam(h + (@out * (8L + last * 1.6)) + (side * 3.0) + (up * high * 0.5), h + (up * high * 0.55));
                _log(($"Tramo {last} a los {D.DivInt(spins, 10)} s; " + $"{_works.StatusOf(t.Heart)}"));
                await _game(0.3);
                await _shot($"4_tramo{last}");
            }
        }
        WorksController.PhotoHurry = 1.0;
        _log(($"Terminada: {D.S(t.Done)}; {_count(building, t)} piezas; " + $"{_works.StatusOf(t.Heart)}. Obra: media " + $"{D.ToInt((double)_works.TotalUs / System.Math.Max((double)1L, (double)_works.Frames))} µs, peor " + $"{_works.WorstUs} µs; {D.S(_works.Laps)}."));
        await _game(7.0);
        _cam(h + (@out * 15.0) + (side * 4.0) + (up * 1.5), h + (up * 6.5));
        await _game(1.0);
        await _shot("5_torre");
        await _fps("Torre de cerca");
        Game.SetHour(22.5);
        await _game(1.5);
        await _shot("6_noche");
        await _fps("Torre de noche");
        // De lejos: el hilo se ve desde donde se empezó.
        _eye = null;
        foreach (var it16_ in DartList<(double, string)>.Unmodifiable(new (double, string)[] { (300.0, "7_a300"), (1500.0, "8_a1500") }))
        {
            double far = it16_.Item1;
            var name = it16_.Item2;
            _stand(h + (@out * far), -@out);
            await _game(6.0);
            var e = _me.Position + (_me.Position.Normalized() * 2.5);
            _cam(e, e - (@out * 100.0) + (_me.Position.Normalized() * 28.0));
            await _game(1.0);
            await _shot(name);
        }
        // Todas en pie: los arcos.
        foreach (var o in all.Skip(1L))
        {
            o.Stage = 5L;
        }
        await _game(8.0);
        await _shot("9_tejido");
        Game.SetHour(10.0);
        _stand(h + (@out * 9.0), -@out);
        await _game(5.0);
        // El interior: la escala.
        _cam(h + (up * 0.9) + (@out * 1.0), h + (up * 3.5) - (@out * 0.4));
        await _game(1.0);
        await _shot("a_adentro");
        var top = h + (up * (12L * 0.735 + 0.9));
        _cam(top + (@out * 1.9), top + (@out * 40.0) - (up * 4.0));
        await _game(1.0);
        await _shot("b_mirador");
    }

    public long _count(BuildingController b, Tower t)
    {
        return b.State.PiecesOf(t.Base).Length - 1;
    }

    public void _fill(BuildingController b, Tower t, long id)
    {
        var c = b.State.Chests[id];
        if ((c is null) || (!t.Rising))
        {
            return;
        }
        var n = _works.Authority.NeedsOf(t);
        foreach (var e in n.Items.Entries)
        {
            if (c.Count(((string)(object)e.Key)) < 30)
            {
                c.Add(((string)(object)e.Key), 30L);
            }
        }
        foreach (var it17_ in n.Gifts)
        {
            var g = it17_.Item1;
            long left = it17_.Item2;
            var item = Items.All.FirstWhere((ItemDef d) => g.Accepts(d.Id)).Id;
            if (c.Count(item) == 0)
            {
                c.Add(item, left);
            }
        }
    }

    /// <summary>Se para delante del corazón, lo mira y aprieta la E.</summary>
    public async Task _press(Vector3 h, Vector3 up, Vector3 @out, string want)
    {
        var camp = CampController.Live;
        foreach (double a in DartList<double>.Unmodifiable(new double[] { 0.0, 0.8, -0.8, 1.6, -1.6, 3.1 }))
        {
            var d = (@out * System.Math.Cos(a)) + (up.Cross(@out) * System.Math.Sin(a));
            _stand(h + (d * 1.4), -d);
            _hold = h + (up * 0.8);
            await _game(1.0);
            var label = camp.DebugFocusLabel ?? "";
            if (!DartString.Contains(label, want))
            {
                continue;
            }
            camp.InteractDown();
            camp.InteractUp();
            _log($"E: «{label}».");
            await _game(0.4);
            _hold = null;
            return;
        }
        _log($"E: no salió «{want}» ({D.S(camp.DebugFocusLabel)}).");
        _hold = null;
    }

    public void _cam(Vector3 eye, Vector3 look)
    {
        var d = eye.Normalized();
        double low = Game.FlightWorld.SurfaceRadius(d) + 0.6;
        _eye = (eye.Length < low) ? d * low : eye;
        _look = look;
    }

    public void _stand(Vector3 near, Vector3 heading)
    {
        Game.FollowOverride(null, null, 0.0);
        _eye = _look = null;
        var d = near.Normalized();
        var flat = heading - (d * heading.Dot(d));
        var o18_ = _me;
        o18_.Position.SetFrom(d * (Game.FlightWorld.SurfaceRadius(d) + 0.12));
        o18_.Forward = flat.Normalized();
        o18_.Speed = 0.0;
        o18_.Climb = 0.0;
        o18_.Mode = MotionMode.Grounded;
    }

    public void _aim(Vector3 target)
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

    public async Task _fps(string what)
    {
        var sw = new DartStopwatch();
        sw.Start();
        long f0 = _frames;
        await _wait(4000L);
        _log($"{what}: {D.ToStringAsFixed((((double)(_frames - f0) / sw.ElapsedMilliseconds) * 1000L), 1L)} FPS.");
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
        if (Game.Weather is { } t19_) t19_.Force(0.0, Game.WorldTime - 60L);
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
