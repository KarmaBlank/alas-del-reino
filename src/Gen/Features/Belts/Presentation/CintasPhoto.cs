// Traducido de features/belts/presentation/cintas_photo.dart.
#nullable disable
namespace Worldloom.Features.Belts.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--foto-cintas &lt;carpeta&gt;` (`cintas.md` §10) con `--prueba`: tiende con la
/// E una línea de taladro a cofres con un rodillo que junta y reparte, le
/// pone un filtro, choca con ella y mide 40 cintas llenas. A `medidas.txt`.
/// </summary>
public partial class CintasPhoto
{
    public static string Dir;
    public static CintasPhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public long _frames = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _hold;

    public struct CtorPrivate { }
    public CintasPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new CintasPhoto(default(CintasPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public BeltsController _belts
    {
        get => BeltsController.Live;
    }

    public BuildingController _build
    {
        get => BuildingController.Live;
    }

    public EnergyController _energy
    {
        get => _belts.Energy;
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
        var o7_ = Game;
        o7_.SetHour(9.5);
        o7_.FirstPersonView = true;
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        if ((CreatureController.Live is { } t8_ ? t8_.DebugCompanion : default(CreatureBody)) is not null)
        {
            CreatureController.Live.ToggleCompanion();
        }
        while (_energy.Veins is null)
        {
            await _wait(100L);
        }
        var @field = _energy.Veins;
        var from = _me.Position.Clone();
        LivingVein v = default;
        foreach (var it9_ in @field.CellsNear(from, 2400.0))
        {
            long x = it9_.Item1;
            long y = it9_.Item2;
            long z = it9_.Item3;
            var c2 = @field.At(x, y, z);
            await _wait(1L);
            if ((c2 is null) || (c2.Kind != VeinKind.Cobre))
            {
                continue;
            }
            if ((v is null) || c2.Position.DistanceTo(from) < v.Position.DistanceTo(from))
            {
                v = c2;
            }
        }
        if (v is null)
        {
            _log("Sin veta de cobre.");
            return;
        }
        var up = v.Position.Normalized();
        var @out = from - v.Position;
        var o10_ = (@out - (up * @out.Dot(up)));
        o10_.Normalize();
        @out = o10_;
        _stand(v.Position + (@out * (v.Radius + 5L)), -@out);
        await _game(9.0);
        var frame = new BaseFrame(_me.Position.Clone(), _me.Position.Normalized());
        (double H, double X, double Z) o = frame.ToLocal(v.Position);
        double len = System.Math.Sqrt(o.X * o.X + o.Z * o.Z);
        double ux = o.X / len;
        double uz = o.Z / len;
        (double, double) at(double ahead, double side2)
        {
            return (ux * ahead - uz * side2, uz * ahead + ux * side2);
        }
        double edge = len - v.Radius;
        long @base = _build.PlaceForPhoto(D.Build(new DartList<(string, double, double, double)>(), l11_ =>
        {
            foreach (var it12_ in DartList<(string, double, double)>.Of(new (string, double, double)[]
            {
                (Pieces.Molino, -3.0, -8.0),
                (Pieces.Taladro, edge - 0.7, 0.0),
                (Pieces.Rodillo, -2.0, 0.0),
                (Pieces.Cofre, -1.0, 5.0),
                (Pieces.Cofre, -8.0, 3.0),
                (Pieces.Cofre, -8.0, -3.0),
                (Pieces.Horno, -9.6, -4.2),
            }))
            {
                var type = it12_.Item1;
                double a2 = it12_.Item2;
                double s2 = it12_.Item3;
                l11_.Add(((System.Func<(string, double, double, double)>)(() =>
                {
                    var (x, z) = at(a2, s2);
                    return (type, x, z, System.Math.Atan2(-uz, -ux));
                }))());
            }
        })).Value;
        var build = _build.State;
        var r13_ = D.Build(new DartList<long>(), l14_ =>
        {
            foreach (var p2 in build.PiecesOf(@base))
            {
                l14_.Add(p2.Id);
            }
        });
        long mill = r13_[0];
        long drill = r13_[1];
        long roller = r13_[2];
        long src = r13_[3];
        long a = r13_[4];
        long b = r13_[5];
        long kiln = r13_[6];
        var inv = camp.Inventory;
        foreach (var id in D.Build(new DartList<string>(), l15_ =>
        {
            foreach (var s2 in inv.Slots)
            {
                if ((s2 is { } t17_ ? t17_.Id : default(string)) is { } t16_) l15_.Add(t16_);
            }
        }))
        {
            inv.Remove(id, inv.Count(id));
        }
        camp.Receive(new DartMap<string, long> { { EnergyItems.Hilo, 12L }, { BeltItems.Cinta, 40L }, { "piedra", 5L } });
        long slot(string id)
        {
            return inv.Slots.IndexWhere((ItemStack s2) => (s2 is { } t18_ ? t18_.Id : default(string)) == id);
        }
        var o19_ = build.Chests[src];
        o19_.Add("piedra", 60L);
        o19_.Add("madera", 60L);
        o19_.Add("lingote_cobre", 30L);
        camp.Selected.Value = slot(EnergyItems.Hilo);
        await _game(1.0);
        var o20_ = _energy;
        o20_.TieAt(mill);
        o20_.TieAt(drill);
        await _game(1.0);
        _log($"Taladro sin cinta: {_energy.StatusOf(drill)}.");
        // Con la E de verdad.
        camp.Selected.Value = slot(BeltItems.Cinta);
        await _game(0.5);
        await _tie(kiln, frame);
        await _tie(drill, frame, away: @out);
        var p = _foot(drill);
        var q = _foot(roller);
        _stand(p + ((q - p) * 0.7) + (frame.Up.Cross(@out) * 0.3), p - q);
        await _game(0.8);
        _aim(p + ((q - p) * 0.35) + (frame.Up * 0.3));
        await _game(0.3);
        await _shot("1_en_mano");
        await _tie(roller, frame);
        await _tie(a, frame);
        await _tie(roller, frame);
        await _tie(b, frame);
        await _tie(src, frame);
        await _tie(roller, frame);
        _log(($"Cintas: {_belts.State.Belts.Length}; quedan " + $"{inv.Count(BeltItems.Cinta)} de 40. Punta: {D.S(_belts.Carrying)}."));
        camp.Selected.Value = 7L;
        var m = _foot(roller);
        var side = frame.Up.Cross(@out);
        _cam(m + (side * 8.0) + (@out * 4.0) + (up * 3.5), m + (up * 0.2));
        await _game(26.0);
        await _shot("2_linea");
        await _fps("La línea");
        _cam(m + (side * 0.9) + (@out * 0.8) + (up * 1.0), m + (up * 0.2));
        await _game(1.0);
        await _shot("3_rodillo");
        var d = _foot(drill);
        _cam(d + (@out * 3.2) + (side * 1.5) + (up * 0.9), d + (@out * 1.2) + (up * 0.3));
        await _game(1.0);
        await _shot("4_taladro");
        var c = _foot(a);
        _cam(c + ((m - c).Normalized() * 1.7) + (side * 0.9) + (up * 1.1), c + (up * 0.3));
        await _game(1.0);
        await _shot("5_llega");
        _report("Al minuto", DartList<long>.Of(new long[] { src, a, b }), drill);
        // El filtro, con lo que se tiene en la mano.
        camp.Selected.Value = slot("piedra");
        await _press(m, _foot(b), frame, "solo");
        // Choca, y con un salto se pasa.
        await _cross(m, _foot(src), frame, jump: false);
        await _cross(m, _foot(src), frame, jump: true);
        await _game(8.0);
        _report("Con el filtro", DartList<long>.Of(new long[] { src, a, b }), drill);
        _eye = null;
        camp.Selected.Value = slot(BeltItems.Cinta);
        await _game(0.3);
        long had = inv.Count(BeltItems.Cinta);
        await _press(m, _foot(a), frame, "Recoger");
        _log(($"Recogida: volvieron {inv.Count(BeltItems.Cinta) - had} cintas; " + $"mochila: {D.S(D.Build(new DartList<string>(), l21_ =>
        {
            foreach (var s2 in inv.Slots)
            {
                if (s2 is not null)
                {
                    l21_.Add($"{s2.Id} {s2.Count}");
                }
            }
        }))}."));
        // 40 cintas llenas.
        _stand(m + (@out * 30.0), -@out);
        await _game(4.0);
        await _fps("Antes de las 40");
        long many = _build.PlaceForPhoto(D.Build(new DartList<(string, double, double, double)>(), l22_ =>
        {
            for (long i = 0; i < 40; i++)
            {
                l22_.AddAll(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
                {
                    (Pieces.Cofre, (-5.0) + (D.DivInt(i, 20)) * 12, (-10.0) + (D.Mod(i, 20)) * 1.1, 0.0),
                    (Pieces.Cofre, 5.0 + (D.DivInt(i, 20)) * 12, (-10.0) + (D.Mod(i, 20)) * 1.1, 0.0),
                }));
            }
        })).Value;
        var ids = D.Build(new DartList<long>(), l23_ =>
        {
            foreach (var p2 in build.PiecesOf(many))
            {
                l23_.Add(p2.Id);
            }
        });
        var things = DartList<string>.Unmodifiable(new string[] { "piedra", "madera", "mena_cobre", "lingote_cobre", "fibra" });
        for (long i = 0; i < ids.Length; i += 2L)
        {
            build.Chests[ids[i]].Add(things[D.Mod((D.DivInt(i, 2)), 5)], 200L);
            _belts.Authority.Handle(new DartMap<string, object>
            {
                { "k", "cin_tender" },
                { "a", ids[i] },
                { "b", ids[i + 1] },
                { "n", 99L },
                { "j", "x" },
            }).ForEach((DartMap<string, object> c2) => { _belts.State.Apply(c2, build, me: _belts.Me); });
        }
        var s = _me.Position.Clone();
        _cam(s + (side * 3.0) + (@out * 15.0) + (up * 7.0), s);
        await _game(12.0);
        var o24_ = _belts;
        o24_.WorstUs = 0L;
        o24_.Slow = 0L;
        o24_.TotalUs = 0L;
        o24_.Frames = 0L;
        await _shot("6_cuarenta");
        await _fps("40 cintas llenas");
        // Con dos guardados adentro.
        await _game(40.0);
        _log(($"{_belts.State.Belts.Length} cintas, {_belts.View.Things} cosas y " + $"{_belts.View.Boxes} cajas: medio " + $"{D.ToInt((double)_belts.TotalUs / System.Math.Max((double)1L, (double)_belts.Frames))} µs, peor " + $"{_belts.WorstUs} µs {D.S(_belts.WorstOf)}; {_belts.Slow} de " + $"{_belts.Frames} cuadros pasan de 2 ms."));
        _cam(s + (side * 2.0) + (up * 1.2) + (@out * 2.0), s + (up * 0.3) - (side * 3.0));
        await _game(1.0);
        await _shot("7_cerca");
        Game.SetHour(22.5);
        await _game(2.0);
        await _shot("8_noche");
    }

    public void _report(string when, DartList<long> chests, long drill)
    {
        var build = _build.State;
        _log($"{when}: {D.S(D.Build(new DartList<DartMap<string, long>>(), l25_ =>
        {
            foreach (long id in chests)
            {
                l25_.Add(D.Build(new DartMap<string, long>(), l26_ =>
                {
                    foreach (var i in DartList<string>.Unmodifiable(new string[] { "piedra", "madera", "lingote_cobre", "mena_cobre" }))
                    {
                        l26_[i] = build.Chests[id].Count(i);
                    }
                }));
            }
        }))}; taladro: {_energy.StatusOf(drill)}.");
        foreach (var b in _belts.State.Belts.Values)
        {
            _log($"  {_name(b.From)}→{_name(b.To)}: {_belts.StatusOf(b)}");
        }
    }

    /// <summary>Mira la cinta entre [a] y [b] y aprieta la E.</summary>
    public async Task _press(Vector3 a, Vector3 b, BaseFrame f, string want)
    {
        var mid = (a + b) * 0.5;
        var along = (b - a).Normalized();
        var side = f.Up.Cross(along);
        _stand(mid + (side * 1.2), -side);
        _hold = mid + (f.Up * BeltRules.Height);
        await _game(1.0);
        var camp = CampController.Live;
        var label = camp.DebugFocusLabel;
        if ((label is not null) && DartString.Contains(label, want))
        {
            camp.InteractDown();
            camp.InteractUp();
        }
        await _game(0.4);
        _hold = null;
        _log($"E en la cinta: «{D.S(label)}» (quería «{want}»).");
    }

    /// <summary>Camina contra la cinta de [a] a [b]: ¿la cruza?</summary>
    public async Task _cross(Vector3 a, Vector3 b, BaseFrame f, bool jump)
    {
        var mid = (a + b) * 0.5;
        var along = (b - a).Normalized();
        var side = f.Up.Cross(along);
        _stand(mid + (side * 1.5), -side);
        await _game(0.8);
        double top = 0.0;
        double to = _clock + 2.5;
        Game.DebugWalk = -side;
        while (_clock < to)
        {
            double off = (_me.Position - mid).Dot(side);
            Game.DebugJump = jump && off < 0.75 && off > 0.4;
            top = System.Math.Max(top, (_me.Position - mid).Dot(f.Up));
            await _wait(4L);
        }
        var o27_ = Game;
        o27_.DebugWalk = null;
        o27_.DebugJump = false;
        _log(($"{(jump ? "Saltando" : "Caminando")} contra la cinta: de 1.5 a " + $"{D.ToStringAsFixed((_me.Position - mid).Dot(side), 2L)} u; subió " + $"{D.ToStringAsFixed(top, 2L)}."));
    }

    public async Task _tie(long id, BaseFrame f, Vector3 away = null)
    {
        var p = _foot(id);
        var off = away ?? f.Direction(1.1 + id * 0.7);
        _stand(p + (off * 1.5), -off);
        await _game(0.7);
        _hold = p + (f.Up * 0.3);
        await _game(0.4);
        var camp = CampController.Live;
        var label = camp.DebugFocusLabel;
        camp.InteractDown();
        camp.InteractUp();
        await _game(0.3);
        _hold = null;
        long? c = _belts.Carrying;
        _log(($"E en {_name(id)}: «{D.S(label)}» → {_belts.State.Belts.Length} cintas, " + $"punta en {((c is null) ? "nada" : _name(c.Value))}."));
    }

    public string _name(long id)
    {
        return (_build.State.Pieces[id] is { } t28_ ? t28_.Def.Name : default(string)) ?? $"{id}";
    }

    public Vector3 _foot(long id)
    {
        var s = _build.State;
        var p = s.Pieces[id];
        return s.Bases[p.Base].Frame.ToWorld(p.X, p.Z, p.H);
    }

    public void _cam(Vector3 eye, Vector3 look)
    {
        var d = eye.Normalized();
        double low = Game.FlightWorld.SurfaceRadius(d) + 0.4;
        _eye = (eye.Length < low) ? d * low : eye;
        _look = look;
    }

    public void _stand(Vector3 near, Vector3 heading)
    {
        Game.FollowOverride(null, null, 0.0);
        _eye = _look = null;
        var d = near.Normalized();
        var flat = heading - (d * heading.Dot(d));
        var o29_ = _me;
        o29_.Position.SetFrom(d * (Game.FlightWorld.SurfaceRadius(d) + 0.12));
        o29_.Forward = flat.Normalized();
        o29_.Speed = 0.0;
        o29_.Climb = 0.0;
        o29_.Mode = MotionMode.Grounded;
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
        if (Game.Weather is { } t30_) t30_.Force(0.0, Game.WorldTime - 60L);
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
