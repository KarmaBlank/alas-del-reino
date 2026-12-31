// Traducido de features/building/presentation/postes_photo.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--foto-postes &lt;carpeta&gt;` (`construccion_v3.md` §13) con `--prueba`: en
/// el borde de una ladera brava, con el martillo en la mano, arrastra un
/// piso sobre el vacío, arrastra un poste desde su borde hasta el fondo,
/// quita un tramo del medio, y copia y pega la obra en un llano. Lo que
/// pasó va a `medidas.txt`.
/// </summary>
public partial class PostesPhoto
{
    public static string Dir;
    /// <summary>`--foto-piso`: solo un piso a ras y otro levantado en el prado (`grass_v2.md`).</summary>
    public static bool OnlyFloor;
    public static PostesPhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _hold;

    public struct CtorPrivate { }
    public PostesPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new PostesPhoto(default(PostesPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public BuildingController _build
    {
        get => BuildingController.Live;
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

    public double _floor(Vector3 p)
    {
        return Game.FlightWorld.SurfaceRadius(p.Normalized());
    }

    public Vector3 _onFloor(Vector3 p)
    {
        return p.Normalized() * _floor(p);
    }

    /// <summary>El borde más bravo cerca: (el borde, hacia abajo, cuánto cae a 3 u).</summary>
    public (Vector3, Vector3, double)? _cliff(Vector3 from)
    {
        var up = from.Normalized();
        var e1 = up.Cross(Vector3.Create(0.3, 0.9, 0.2));
        e1.Normalize();
        var e2 = up.Cross(e1);
        (Vector3, Vector3, double)? best = default;
        for (double r = 20.0; r < 900L; r += 6L)
        {
            long n = D.Round((r / 5L));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = _onFloor(from + (e1 * (System.Math.Cos(a) * r)) + (e2 * (System.Math.Sin(a) * r)));
                double h = p.Length;
                if (Game.FlightWorld.IsWater(p.Normalized()) || h > 12560L)
                {
                    continue;
                }
                for (long q = 0; q < 8; q++)
                {
                    double b = (q * System.Math.PI) / 4L;
                    var @out = (e1 * System.Math.Cos(b)) + (e2 * System.Math.Sin(b));
                    var far = p + (@out * 2.6);
                    double drop = h - _floor(far);
                    if (drop < 2.5 || drop > 9L || h - _floor(p + (@out * 0.9)) < 1.3)
                    {
                        continue;
                    }
                    // Parejo donde se para el viajero: que no resbale.
                    var side = (e1 * (-System.Math.Sin(b))) + (e2 * System.Math.Cos(b));
                    double rough = D.Build(new DartList<double>(), l7_ =>
                    {
                        foreach (var it8_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
                        {
                            (0.8, 0.0),
                            (1.6, 0.0),
                            (2.4, 0.0),
                            (3.4, 0.0),
                            (1.6, 0.9),
                            (1.6, -0.9),
                        }))
                        {
                            double x = it8_.Item1;
                            double z = it8_.Item2;
                            l7_.Add(System.Math.Abs((h - _floor(p - (@out * x) + (side * z)))));
                        }
                    }).Reduce(System.Math.Max);
                    if (rough > 0.55)
                    {
                        continue;
                    }
                    if (Game.FlightWorld.IsWater(far.Normalized()))
                    {
                        continue;
                    }
                    if ((best is null) || drop > best.Value.Item3)
                    {
                        best = (p, @out, drop);
                    }
                }
            }
            if ((best is not null) && best.Value.Item3 > 4L)
            {
                break;
            }
        }
        return best;
    }

    public async Task _all()
    {
        var camp = CampController.Live;
        var o9_ = Game;
        o9_.SetHour(10.0);
        o9_.FirstPersonView = true;
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        if ((CreatureController.Live is { } t10_ ? t10_.DebugCompanion : default(CreatureBody)) is not null)
        {
            CreatureController.Live.ToggleCompanion();
        }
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
        camp.Receive(new DartMap<string, long> { { BuildMaterials.Martillo, 1L }, { "madera", 200L }, { "piedra", 90L } });
        camp.Selected.Value = inv.Slots.IndexWhere((ItemStack s) => (s is { } t14_ ? t14_.Id : default(string)) == BuildMaterials.Martillo);
        if (OnlyFloor)
        {
            await _piso();
            return;
        }
        (Vector3, Vector3, double)? found = _cliff(_me.Position.Clone());
        if (found is null)
        {
            _log("Sin ladera.");
            return;
        }
        var (edge, @out, drop) = found.Value;
        _log(($"Ladera a {D.Round(edge.DistanceTo(_me.Position))} u: cae " + $"{D.ToStringAsFixed(drop, 1L)} u en 2,6 u."));
        var up = edge.Normalized();
        _stand(edge - (@out * 1.6), @out);
        await _game(6.0);
        // El piso, arrastrado hacia el vacío.
        _build.DebugPick(Pieces.Suelo);
        _log(($"Parado a {D.ToStringAsFixed(_me.Position.DistanceTo(edge), 1L)} u del " + "borde."));
        _hold = _onFloor(edge - (@out * 0.6)) + (up * 0.05);
        await _game(0.7);
        _log($"Piso: {(_build.DebugAim ?? "bien")} · {D.S(((string)(object)_build.Hint.Value))}");
        var had = _ids();
        _build.Primary();
        await _game(0.4);
        var from = _hold.Clone();
        for (long k = 1; k <= 30; k++)
        {
            _hold = from + (@out * ((2.4 * k) / 30L));
            await _game(0.05);
        }
        await _game(0.6);
        var hint = ((string)(object)_build.Hint.Value);
        await _shot("1_piso_arrastrado");
        _build.Release();
        _log($"Piso arrastrado: {_ids().Length - had.Length} piezas · {D.S(hint)}");
        long @base = ((PieceRecord)(object)_build.State.Pieces.Values.Last).Base;
        var f = _build.State.Bases[@base].Frame;
        // El poste, debajo del borde de afuera (R), y hasta el fondo.
        // El piso con más vacío debajo.
        double gap(PieceRecord p)
        {
            var at = f.ToWorld(p.X, p.Z, p.H);
            return at.Length - _floor(at);
        }
        var floors = _build.State.PiecesOf(@base).ToList();
        floors.Sort((PieceRecord a, PieceRecord b) => D.Compare(gap(a), gap(b)));
        _log(("Vacío bajo cada piso: " + $"{D.Build(new DartList<string>(), l15_ =>
        {
            foreach (var p in floors)
            {
                l15_.Add(D.ToStringAsFixed(gap(p), 1L));
            }
        }).Join(" · ")}"));
        var last = ((PieceRecord)(object)floors.Last);
        var rim = f.ToWorld(last.X, last.Z, last.H) + (@out * 0.2);
        _build.DebugPick(Pieces.PiloteTronco);
        _build.HammerKey(LogicalKeyboardKey.KeyR, shift: false, ctrl: false);
        _stand(edge - (@out * 1.0), @out);
        await _game(1.0);
        _hold = rim + (f.Up * 0.04);
        await _game(0.7);
        _log($"Poste: {(_build.DebugAim ?? "bien")} · {D.S(((string)(object)_build.Hint.Value))}");
        await _shot("2_poste_debajo");
        had = _ids();
        _build.Primary();
        await _game(0.4);
        for (long k = 1; k <= 60; k++)
        {
            _hold = rim - (f.Up * ((9.0 * k) / 60L));
            await _game(0.05);
        }
        await _game(1.0);
        var hint2 = ((string)(object)_build.Hint.Value);
        _build.Release();
        _hold = null;
        var posts = D.Build(new DartList<PieceRecord>(), l16_ =>
        {
            foreach (var p in _build.State.PiecesOf(@base))
            {
                if (p.Type == Pieces.PiloteTronco)
                {
                    l16_.Add(p);
                }
            }
        });
        posts.Sort((PieceRecord a, PieceRecord b) => D.Compare(b.H, a.H));
        _log($"Poste arrastrado: {posts.Length} tramos · {D.S(hint2)}");
        foreach (var p in posts)
        {
            var foot = f.ToWorld(p.X, p.Z, p.H);
            _log(($"  pie a {D.ToStringAsFixed((foot.Length - _floor(foot)), 2L)} u del " + $"suelo, baja {D.ToStringAsFixed(PillarDepth.DepthOf(p.Mask), 2L)}"));
        }
        var side = up.Cross(@out);
        side.Normalize();
        var far = rim + (@out * 4.5) + (side * 3.5);
        _cam(far.Normalized() * System.Math.Max(_floor(far) + 0.5, rim.Length - 1.2), rim - (up * 1.4));
        await _game(1.5);
        await _shot("3_poste_hasta_abajo");
        if (posts.Length > 3)
        {
            var mid = posts[D.DivInt(posts.Length, 2)];
            var why = _build.State.RemovalProblem(mid.Id);
            _log($"Quitar un tramo del medio: {(why ?? "se puede")}");
        }
        // Copiar y pegar la obra en un llano, con una fogata cerca (§7.1).
        camp.PlaceForProbe(Items.Fogata, _onFloor(edge - (@out * 4.0)));
        await _game(1.0);
        _build.DebugCopy(@base);
        var level = _flat(edge);
        _eye = _look = null;
        _stand(level, @out);
        await _game(6.0);
        had = _ids();
        _log($"Copia: {(_build.DebugAim ?? "bien")} · {D.S(((string)(object)_build.Hint.Value))}");
        _build.DebugClick();
        await _game(0.6);
        _log($"Andamios: {D.S(D.Build(new DartList<string>(), l17_ =>
        {
            foreach (var s in _build.State.Scaffolds.Values)
            {
                l17_.Add(($"{s.Pending.Length} piezas a " + $"{D.S((_build.State.Bases[s.Base] is { } t18_ ? D.ToStringAsFixed(t18_.Center.DistanceTo(_me.Position), 1L) : default(string)))} u"));
            }
        }))}; {D.S(((string)(object)_build.Hint.Value))}");
        await _shot("4_copia_andamio");
        _log($"Construir todo: {D.S(_build.DebugBuildAll())}");
        await _game(1.0);
        var now = D.Build(new DartList<PieceRecord>(), l19_ =>
        {
            foreach (var p in _build.State.Pieces.Values)
            {
                if (!had.Contains(p.Id))
                {
                    l19_.Add(p);
                }
            }
        });
        var kinds = new DartMap<string, long>();
        foreach (var p in now)
        {
            kinds[p.Type] = (kinds.Get(p.Type) ?? 0) + 1;
        }
        _log($"Pegadas {now.Length} de {had.Length}: {D.S(kinds)}");
        if (now.IsNotEmpty)
        {
            var g = _build.State.Bases[((PieceRecord)(object)now.First).Base].Frame;
            var c = g.ToWorld(((PieceRecord)(object)now.First).X, ((PieceRecord)(object)now.First).Z, ((PieceRecord)(object)now.First).H);
            _cam(c + (side * 5.0) - (@out * 4.0) + (up * 2.2), c);
            await _game(1.5);
            await _shot("5_copia_pegada");
        }
    }

    async Task _piso()
    {
        var at = _flat(_me.Position.Clone());
        var up = at.Normalized();
        var ahead = _me.Forward.Clone();
        _stand(at, ahead);
        await _game(6.0);
        _build.DebugPick(Pieces.Suelo);
        _hold = _onFloor(at + (ahead * 0.9));
        await _game(0.7);
        _build.Primary();
        await _game(0.4);
        var side = up.Cross(ahead).Normalized();
        for (long k = 1; k <= 20; k++)
        {
            _hold = _onFloor(at + (ahead * (0.9 + 1.4 * k / 20.0)) + (side * (1.4 * k / 20.0)));
            await _game(0.05);
        }
        await _game(0.4);
        _build.Release();
        _hold = null;
        await _game(1.0);
        var floors = _build.State.Pieces.Values.ToList();
        if (floors.Length == 0)
        {
            _log("Sin piso.");
            return;
        }
        var f = _build.State.Bases[floors.Last.Base].Frame;
        var c = new Vector3(default(Vector3.CtorZero));
        foreach (var p in floors) c.Add(f.ToWorld(p.X, p.Z, p.H) * (1.0 / floors.Length));
        _log($"Piezas: {floors.Length}");
        foreach (var p in floors) _log($"  a {D.ToStringAsFixed(p.H - _build._hammer._groundH(f, p.X, p.Z), 2L)} u del suelo");
        _cam(c - (ahead * 1.6) + (up * 1.3), c);
        await _game(1.5);
        await _shot("1_con");
        Game.GrassTiles.SetFloors(null, null);
        await _game(0.5);
        await _shot("2_sin");
    }

    public DartSet<long> _ids()
    {
        return _build.State.Pieces.Keys.ToSet();
    }

    public Vector3 _flat(Vector3 from)
    {
        var up = from.Normalized();
        var e1 = up.Cross(Vector3.Create(0.3, 0.9, 0.2));
        e1.Normalize();
        var e2 = up.Cross(e1);
        var best = from;
        double bad = DartDouble.Infinity;
        for (double r = 12.0; r < 34L; r += 4L)
        {
            for (long k = 0; k < 16; k++)
            {
                double a = (k * System.Math.PI) / 8L;
                var p = _onFloor(from + (e1 * (System.Math.Cos(a) * r)) + (e2 * (System.Math.Sin(a) * r)));
                if (Game.FlightWorld.IsWater(p.Normalized()))
                {
                    continue;
                }
                double lo = p.Length;
                double hi = p.Length;
                for (long q = 0; q < 8; q++)
                {
                    double b = (q * System.Math.PI) / 4L;
                    double h = _floor(p + (((e1 * System.Math.Cos(b)) + (e2 * System.Math.Sin(b))) * 4.0));
                    lo = System.Math.Min(lo, h);
                    hi = System.Math.Max(hi, h);
                }
                if (hi - lo < bad)
                {
                    bad = hi - lo;
                    best = p;
                }
            }
        }
        return best;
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
        var o20_ = _me;
        o20_.Position.SetFrom(d * (Game.FlightWorld.SurfaceRadius(d) + 0.12));
        o20_.Forward = flat.Normalized();
        o20_.Speed = 0.0;
        o20_.Climb = 0.0;
        o20_.Mode = MotionMode.Grounded;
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
