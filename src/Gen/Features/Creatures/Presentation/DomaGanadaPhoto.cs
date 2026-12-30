// Traducido de features/creatures/presentation/doma_ganada_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-doma-ganada &lt;carpeta&gt;` (`doma_ganada.md`) con `--prueba` y
/// `--codice planeta`: sube a
/// una gigante sin riendas y con las de hierro (`progreso_doma.md`), a
/// una de tierra y aguanta, a otra y se deja tirar, a una de agua, a una
/// que vuela y al ave del inicio en su cima. Se inclina 0,3 s después de
/// cada aviso, como alguien atento. Lo medido va a `medidas.txt`.
/// </summary>
public partial class DomaGanadaPhoto
{
    public static string Dir;
    public static bool _started = false;
    public WorldGame Game;
    public CreatureController Cc;
    public double _clock = 0.0;
    public long _frames = 0;
    public bool _play = false;
    public Buck _seen;
    public double _since = 0.0;
    // Lo medido en cada prueba.
    public double _far = 0.0;
    // Lo medido en cada prueba.
    public double _high = 0.0;
    // Lo medido en cada prueba.
    public double _worstJump = 0.0;
    // Lo medido en cada prueba.
    public double _under = 0.0;
    public Vector3 _home;
    public Vector3 _last;

    public struct CtorPrivate { }
    public DomaGanadaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || _started)
        {
            return;
        }
        _started = true;
        D.Unawaited(new DomaGanadaPhoto(default(DomaGanadaPhoto.CtorPrivate))._go());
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
        while ((CreatureController.Live is { } t2_ ? t2_.Game.LoadTimes.ContainsKey("shaders") : default(bool?)) != true)
        {
            await _wait(200L);
        }
        Cc = CreatureController.Live;
        Game = Cc.Game;
        System.Action<double> previous = Game.OnBuildFrame;
        Game.OnBuildFrame = (double dt) =>
        {
            if (previous is { } t3_) t3_(dt);
            _clock += dt;
            _frames++;
            _probe(dt);
        };
        await _wait(8000L);
        Game.ScriptInput = (double _1) => _keys();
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

    public FlightInput _keys()
    {
        var b = (Cc.WildRide.Hold is { } t4_ ? t4_.Buck : default(Buck));
        if (b != _seen)
        {
            _seen = b;
            _since = _clock;
        }
        if ((!_play) || (b is null) || _clock - _since < 0.3)
        {
            return new FlightInput();
        }
        return new FlightInput(turn: b.X, pitch: b.Y);
    }

    public void _probe(double dt)
    {
        if (!Cc.WildRide.On)
        {
            return;
        }
        var p = Game.LocalState.Active.Position;
        var home = (_home ??= p.Clone());
        _far = System.Math.Max(_far, p.DistanceTo(home));
        double alt = p.Length - _w.SurfaceRadius(p.Normalized());
        _high = System.Math.Max(_high, alt);
        _under = System.Math.Min(_under, alt);
        var last = _last;
        if ((last is not null) && dt > 0L)
        {
            _worstJump = System.Math.Max(_worstJump, p.DistanceTo(last) / dt);
        }
        _last = p.Clone();
    }

    public async Task _all()
    {
        Game.SetHour(10.0);
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        Cc.Codex.TameIntroSeen = true;
        var land = _spot((Vector3 p) => _flat(p, 14.0));
        if (land is null)
        {
            _log("Sin llano cerca.");
            return;
        }
        SpeciesDef pick(System.Func<SpeciesDef, bool> ok)
        {
            return PlanetCodex.Active.Species.FirstWhere((SpeciesDef s) => (MountClass.Of(s) is not null) && ok(s));
        }
        bool walks(SpeciesDef s)
        {
            return (s.Mount == MountKind.Land) && (!MountTuning.Flies(s)) && (!TameDiet.IsRare(s));
        }
        var giant = pick((SpeciesDef s) => walks(s) && (MountClass.Of(s) == MountClass.Giant));
        var small = pick((SpeciesDef s) => walks(s) && (MountClass.Of(s) == MountClass.Small));
        var winged = pick(MountTuning.Flies);
        var swimmer = pick((SpeciesDef s) => s.Mount == MountKind.Water);
        // Con `ALAS_FOTO_DOMA=corta`: solo la que te tira y la de agua.
        if (DartPlatform.Environment["ALAS_FOTO_DOMA"] == "corta")
        {
            CampController.Live.Inventory.Add(Reins.Hierro, 1L);
            await _ride("tirado", small.Number, land, play: false);
            var sea2 = _spot((Vector3 p) => _deep(p, 40.0), step: 40.0, most: 6000.0);
            if (sea2 is not null)
            {
                await _ride("agua", swimmer.Number, sea2, shots: true);
            }
            return;
        }
        await _food(giant, land);
        await _ride("gigante_sin", giant.Number, land, shots: true);
        CampController.Live.Inventory.Add(Reins.Hierro, 1L);
        await _ride("gigante_con", giant.Number, land, shots: true, eyes: true);
        await _ride("tierra", small.Number, land, shots: true, eyes: true);
        await _ride("tirado", small.Number, land, play: false);
        await _ride("alada", winged.Number, land, shots: true);
        var sea = _spot((Vector3 p) => _deep(p, 40.0), step: 40.0, most: 6000.0);
        if (sea is null)
        {
            _log("Sin mar cerca.");
        }
        else
        {
            await _ride("agua", swimmer.Number, sea, shots: true);
        }
        await _birdRide();
    }

    /// <summary>Cruda, plato y plato en su punto (§4).</summary>
    public async Task _food(SpeciesDef s, Vector3 at)
    {
        _put(at);
        await _game(2.0);
        var up = _me.Position.Normalized();
        var side = up.Cross(_me.Forward);
        side.Normalize();
        var d = (_me.Position + (side * 2.0)).Normalized();
        var key = Cc.DebugSpawnWild(s, d * _w.SurfaceRadius(d), seed: 5L);
        await _game(1.5);
        foreach (var it5_ in DartList<(Food, string)>.Of(new (Food, string)[]
        {
            (s.Favorite, "baya"),
            (s.Favorite, "brocheta"),
            (s.Favorite, "brocheta_fino"),
        }))
        {
            var food = it5_.Item1;
            var item = it5_.Item2;
            Cc.DebugSetTrust(key, 40.0);
            bool took = Cc.OfferFood(food, item);
            _log(($"comida {s.Name} {item}: {(took ? "la come" : "no la quiere")}, " + $"confianza 40 → {D.S((Cc.DebugWild(key) is { } t6_ ? D.ToStringAsFixed(t6_.Trust, 0L) : default(string)))}."));
            await _game(11.0);
        }
        Cc.DebugRemoveWild(key);
    }

    public async Task _ride(string name, long number, Vector3 at, bool play = true, bool shots = false, bool eyes = false)
    {
        if (Cc.Riding)
        {
            Cc.DebugDismount();
        }
        if (Cc.Party.OutIndex is not null)
        {
            Cc.ToggleCompanion();
        }
        _put(at);
        await _game(2.5);
        var sp = CreatureFamilyLib.SpeciesByNumber(number);
        var up = _me.Position.Normalized();
        var side = up.Cross(_me.Forward);
        side.Normalize();
        var d = (_me.Position + (side * (0.7 + sp.MaxSize * 0.35))).Normalized();
        double deep = _w.IsWater(d) ? 0.5 : 0.0;
        var key = Cc.DebugSpawnWild(sp, d * (_w.SurfaceRadius(d) - deep), seed: 77 + number);
        Cc.DebugSetTrust(key, TrustRules.TameAt + 1L);
        await _game(1.2);
        long before = Cc.Party.Party.Length + Cc.Party.Stable.Length;
        var offers = Cc.InteractOffers().Where((InteractOffer o) => DartString.StartsWith($"{D.S(o.Key)}", "súb"));
        if (offers.IsEmpty)
        {
            _log(($"{name} ({sp.Name}): no ofrece «Súbete» a " + $"{D.S((Cc.DebugWild(key) is { } t7_ ? D.ToStringAsFixed(t7_.Gap, 1L) : default(string)))} u: " + $"{Cc.DebugOffer(key)}."));
            Cc.DebugRemoveWild(key);
            return;
        }
        _ = ((InteractOffer)(object)offers.First).Act();
        await _hold(name, play: play, shots: shots, eyes: eyes);
        bool won = Cc.Party.Party.Length + Cc.Party.Stable.Length > before;
        (Vector3 Center, double Gap, bool Tamed, double Trust)? w = Cc.DebugWild(key);
        _log(($"{name} ({sp.Name}): {(won ? "ES TUYA" : "te tiró")}; montado " + $"{D.S(Cc.Riding)}, volteretas {D.ToStringAsFixed(_me.Tumble, 2L)}, confianza " + $"{((w is { } t8_ ? D.ToStringAsFixed(t8_.Trust, 0L) : default(string)) ?? "-")}, vida " + $"{D.Round((Game.Health.Fraction * 100L))} %."));
        await _game(1.2);
        _log($"{name}: vida al caer {D.Round((Game.Health.Fraction * 100L))} %.");
        await _shot($"{name}_fin");
        if (won)
        {
            return;
        }
        // Tras tirarte se queda cerca, con sus corazones, y se calma (§2).
        foreach (double s in DartList<double>.Of(new double[] { 4.0, 9.0 }))
        {
            await _game(s);
            (Vector3 Center, double Gap, bool Tamed, double Trust)? w2 = Cc.DebugWild(key);
            _log(($"{name}: {D.Round(s)} s después " + $"{((w2 is null) ? "NO ESTÁ" : $"a {D.ToStringAsFixed(w2.Value.Gap, 1L)} u, confianza {D.ToStringAsFixed(w2.Value.Trust, 0L)}")}; " + "ofrece «Súbete»: " + $"{D.S(Cc.InteractOffers().Any((InteractOffer o) => DartString.StartsWith($"{D.S(o.Key)}", "súb")))}."));
            // De frente a ella, para ver sus corazones y lo que dice encima.
            if (w2 is not null)
            {
                var up2 = _me.Position.Normalized();
                var to = w2.Value.Center - _me.Position;
                var flat = (to - (up2 * to.Dot(up2)));
                flat.Normalize();
                Game.PhotoCam = (_me.Position - (flat * 1.5) + (up2 * 1.9), w2.Value.Center);
                await _game(0.4);
            }
            await _shot($"{name}_luego_{D.Round(s)}");
            Game.PhotoCam = null;
        }
        Cc.DebugRemoveWild(key);
    }

    public async Task _hold(string name, bool play, bool shots, bool eyes = false)
    {
        _play = play;
        _far = _high = _worstJump = _under = 0.0;
        _home = _last = null;
        double from = _clock;
        long n0 = _frames;
        long next = 0;
        bool warned = false;
        while (Cc.WildRide.On && _clock - from < 45L)
        {
            var h = Cc.WildRide.Hold;
            // El aviso, con el aro a medio cerrar y ya inclinado (§4).
            if (shots && (!warned) && ((h is { } t9_ ? t9_.Phase : default(BuckPhase)) == BuckPhase.Tell) && h.Lead < 0.6)
            {
                warned = true;
                await _shot($"{name}_aviso_{D.S((h.Buck is { } t10_ ? t10_.EnumName : default(string)))}");
            }
            if (shots && next < 3 && ((h is { } t11_ ? t11_.Phase : default(BuckPhase)) == BuckPhase.Pull))
            {
                next++;
                if ((next == 3) && (!eyes))
                {
                    Game.Zoom(-60.0);
                }
                if ((next == 3) && eyes)
                {
                    Game.FirstPersonView = true;
                }
                await _game((next == 3) ? 0.55 : 0.4);
                var b = (h is { } t12_ ? t12_.Buck : default(Buck));
                await _shot($"{name}_{next}{((b is null) ? "" : $"_{b.EnumName}")}");
            }
            await _wait(4L);
        }
        if (shots && (!eyes))
        {
            Game.Zoom(40.0);
        }
        if (eyes)
        {
            Game.FirstPersonView = false;
        }
        double t = _clock - from;
        _log(($"{name}: {D.ToStringAsFixed(t, 1L)} s, se alejó {D.ToStringAsFixed(_far, 0L)} " + $"u, alto {D.ToStringAsFixed(_high, 1L)} u, bajo {D.ToStringAsFixed(_under, 2L)}" + $", rapidez máx. {D.ToStringAsFixed(_worstJump, 1L)} u/s, " + $"{D.ToStringAsFixed(((_frames - n0) / t), 0L)} FPS."));
    }

    public async Task _birdRide()
    {
        if (Cc.Riding)
        {
            Cc.DebugDismount();
        }
        if (Cc.Party.OutIndex is not null)
        {
            Cc.ToggleCompanion();
        }
        var sw = new DartStopwatch();
        sw.Start();
        var nest = Game.DebugWildBird();
        var start = Game.StartPoint;
        double rs = _w.SurfaceRadius(start.Normalized());
        _log(($"Nido: a {D.ToStringAsFixed(nest.DistanceTo(start), 0L)} u del inicio, " + $"{D.ToStringAsFixed((nest.Length - rs), 0L)} u más alto; elegirlo tardó " + $"{sw.ElapsedMilliseconds} ms; en agua: " + $"{D.S(_w.IsWater(nest.Normalized()))}."));
        var up = nest.Normalized();
        _put(nest + (_tangent(up) * 2.2));
        await _game(3.0);
        await _shot("ave_nido");
        foreach (var it14_ in D.Build(new DartList<(bool, BirdLineage)>(), l13_ =>
        {
            l13_.Add((false, (BirdLineage)(null)));
            foreach (var l in BirdLineage.Values)
            {
                l13_.Add((true, l));
            }
        }))
        {
            bool play = it14_.Item1;
            var lineage = it14_.Item2;
            if (lineage is not null)
            {
                var o15_ = Game;
                o15_.SetBird(BirdGenomeLib.FirstSeedOf(lineage));
                o15_.DebugWildBird();
            }
            var tag = (lineage is { } t16_ ? t16_.EnumName : default(string)) ?? "tirado";
            // Espera a que vuelva y se pose (y a que el nido busque su claro).
            double from = _clock;
            while (_clock - from < 40L)
            {
                var n = Game.LocalState.Nest ?? nest;
                _put(n + (_tangent(up) * 2.2));
                await _game(0.5);
                var b = Game.LocalState.Bird.Body;
                if (b.IsGrounded && b.Position.DistanceTo(n) < 1.5)
                {
                    break;
                }
            }
            _log($"ave: en su nido a los {D.ToStringAsFixed((_clock - from), 1L)} s.");
            Cc.WildRide.StartBird();
            if (!Cc.WildRide.On)
            {
                _log("ave: no se pudo montar.");
                return;
            }
            await _hold($"ave_{tag}", play: play, shots: play);
            _log(($"ave {tag}: {Game.BirdStatus.EnumName}, montado {D.S(Game.LocalState.Mounted)}, " + $"vida {D.Round((Game.Health.Fraction * 100L))} %."));
            await _game(1.0);
            await _shot($"ave_{tag}_fin");
            if (Game.LocalState.Mounted)
            {
                Game.Interact();
            }
            await _game(4.0);
        }
    }

    public bool _flat(Vector3 p, double r)
    {
        var up = p.Normalized();
        if (_w.IsWater(up))
        {
            return false;
        }
        double h = _w.SurfaceRadius(up);
        var a = _tangent(up);
        var b = up.Cross(a);
        for (long k = 0; k < 8; k++)
        {
            double c = (k * System.Math.PI) / 4L;
            var q = ((up * h) + (((a * System.Math.Cos(c)) + (b * System.Math.Sin(c))) * r)).Normalized();
            if (_w.IsWater(q) || System.Math.Abs((_w.SurfaceRadius(q) - h)) > 3L)
            {
                return false;
            }
        }
        return true;
    }

    public bool _deep(Vector3 p, double r)
    {
        var up = p.Normalized();
        double h = _w.SurfaceRadius(up);
        var a = _tangent(up);
        var b = up.Cross(a);
        if ((!_w.IsWater(up)) || h - _w.FloorRadius(up) < 5L)
        {
            return false;
        }
        for (long k = 0; k < 8; k++)
        {
            double c = (k * System.Math.PI) / 4L;
            var q = ((up * h) + (((a * System.Math.Cos(c)) + (b * System.Math.Sin(c))) * r)).Normalized();
            if (!_w.IsWater(q))
            {
                return false;
            }
        }
        return true;
    }

    public Vector3 _spot(System.Func<Vector3, bool> ok, double step = 10.0, double most = 600.0)
    {
        var from = _me.Position.Clone();
        var up = from.Normalized();
        var a = _tangent(up);
        var b = up.Cross(a);
        for (double r = 0.0; r < most; r += step)
        {
            for (long k = 0; k < 16; k++)
            {
                double c = (k * System.Math.PI) / 8L;
                var p = from + (((a * System.Math.Cos(c)) + (b * System.Math.Sin(c))) * r);
                if (ok(p))
                {
                    return p;
                }
            }
        }
        return null;
    }

    public void _put(Vector3 near)
    {
        var d = near.Normalized();
        var o17_ = _me;
        o17_.Position.SetFrom(d * (_w.SurfaceRadius(d) + 0.12));
        o17_.Forward = _tangent(d);
        o17_.Speed = 0.0;
        o17_.Climb = 0.0;
        o17_.Mode = MotionMode.Grounded;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        return t;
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
        await _wait(900L);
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
