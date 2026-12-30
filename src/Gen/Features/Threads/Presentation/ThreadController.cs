// Traducido de features/threads/presentation/thread_controller.dart.
#nullable disable
namespace Worldloom.Features.Threads.Presentation;


public sealed partial class Hook : DartEnum
{
    public static readonly Hook Idle = new("idle", 0);
    public static readonly Hook Flying = new("flying", 1);
    public static readonly Hook Held = new("held", 2);
    public static readonly Hook Back = new("back", 3);

    public static readonly DartList<Hook> Values = DartList<Hook>.Unmodifiable(new Hook[] { Idle, Flying, Held, Back });

    private Hook(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El gancho y la tela de luz del viajero (`santuarios_y_mazmorras.md`
/// §3.1–3.2): a dónde se tira, cuándo prende y cómo se ve el hilo. Las
/// reglas del movimiento viven en la física.
/// </summary>
public partial class ThreadController
{
    /// <summary>La de ahora y su tecla, para los guiones de fotos.</summary>
    public static ThreadController Live;
    public static bool DebugHeld = false;
    /// <summary>Lo que tarda el hilo en volver a la mano (s).</summary>
    public const double BackTime = 0.22;
    public const long _gold = 16762977;
    public const long _pale = 16769696;
    public const long _sky = 9425663;
    public readonly WorldGame Game;
    public readonly System.Func<ThreadPowers> Powers;
    /// <summary>
    /// La distancia al suelo o la roca por el rayo (el picado y las cuevas
    /// también), o null.
    /// </summary>
    public readonly System.Func<Vector3, Vector3, double, double, double?> GroundHit;
    /// <summary>Tu criatura, si el gancho la puede montar.</summary>
    public readonly System.Func<HookPrey> Prey;
    public readonly System.Func<HandView> Hands;
    /// <summary>
    /// Los amigos de la sala: su tela se ve igual que la tuya. De su gancho
    /// no viaja a dónde va prendido, así que su hilo no se dibuja.
    /// </summary>
    public readonly System.Func<IEnumerable<(long, RemoteAvatar)>> Friends;
    public readonly DartMap<long, double> _friendCloth = new DartMap<long, double>();
    public PartBatch _batch;
    /// <summary>
    /// Otra cosa que la mano agarra (la espadilla de una balsa): su
    /// dirección, o null.
    /// </summary>
    public System.Func<Vector3> Holding;
    /// <summary>La tecla del gancho, mantenida (la pone la página cada cuadro).</summary>
    public bool Held = false;
    public bool _was = false;
    public Hook _state = Hook.Idle;
    public double _t = 0.0;
    public double _clock = 0.0;
    public readonly Vector3 _tip = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _dir = new Vector3(default(Vector3.CtorZero));
    public double _reach = 0.0;
    /// <summary>El blanco: un punto fijo o una criatura.</summary>
    public System.Func<Vector3> _at;
    public double _arrive = GrappleTuning.Arrive;
    public System.Action _mount;
    public System.Func<bool> _valid;
    /// <summary>Cuánto está tejida la tela (0–1).</summary>
    public double _cloth = 0.0;
    public bool _wasGliding = false;
    public double _windAt = 0.0;
    /// <summary>Para las pruebas: cuánto tardó en buscar el blanco (µs) y si prendió.</summary>
    public long AimMicros = 0;
    public string DebugLast = "";
    public readonly DartList<Vector3> _pts = D.Build(new DartList<Vector3>(), l1_ =>
    {
        for (long i = 0; i <= 22; i++)
        {
            l1_.Add(new Vector3(default(Vector3.CtorZero)));
        }
    });
    public readonly WindCloth _weave = new WindCloth();

    public ThreadController(WorldGame game, System.Func<ThreadPowers> powers, System.Func<Vector3, Vector3, double, double, double?> groundHit, System.Func<HookPrey> prey, System.Func<HandView> hands, System.Func<IEnumerable<(long, RemoteAvatar)>> friends = null)
    {
        this.Game = game;
        this.Powers = powers;
        this.GroundHit = groundHit;
        this.Prey = prey;
        this.Hands = hands;
        this.Friends = friends;
        var m = PartMesh.Tube();
        _batch = new PartBatch(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false), D.Also(new UnlitMaterial(), o2_ => { o2_.VertexColorWeight = 1.0; }), shadow: false);
        Game.Scene.Add(_batch.Node);
        Live = this;
    }

    public bool Hooked
    {
        get => _state == Hook.Held;
    }

    public bool Flying
    {
        get => _state != Hook.Idle;
    }

    public void Frame(double real)
    {
        if (Game.Config is null)
        {
            return;
        }
        double dt = real * Game.DebugTimeScale;
        bool held = this.Held || DebugHeld;
        _clock += dt;
        var p = Powers();
        Game.FootGlide = p.GlideLevel;
        var rider = Game.ViewState.Rider;
        bool free = Game.OnOwnFeet && (!Game.LocalState.Rider.IsDiving);
        bool press = held && (!_was);
        _was = held;
        if (press && free && ((_state == Hook.Idle) || (_state == Hook.Back)))
        {
            var level = p.HookLevel;
            if (level is not null)
            {
                _throw(level);
            }
        }
        _t += dt;
        switch (_state)
        {
            case var c3_ when c3_ == Hook.Idle:
                break;
            case var c4_ when c4_ == Hook.Flying:
                _fly(dt, held && free, p.HookLevel);
                break;
            case var c5_ when c5_ == Hook.Held:
                _pull(held && free);
                break;
            case var c6_ when c6_ == Hook.Back:
                if (_t >= BackTime)
                {
                    _state = Hook.Idle;
                }
                break;
            default: throw new DartStateError("switch");
        }
        _draw(dt, rider);
    }

    public Vector3 _look
    {
        get
        {
            var m = Game.CameraNode.GlobalTransform;
            var o7_ = Vector3.Create(m[8L], m[9L], m[10L]);
            o7_.Normalize();
            return o7_;
        }
    }

    public void _throw(HookLevel level)
    {
        var watch = new DartStopwatch();
        watch.Start();
        var eye = Game.CameraPosition.Clone();
        var dir = _look;
        var me = Game.LocalState.Rider.Position;
        // En 3.ª la cámara va detrás: lo que hay entre ella y tú no cuenta.
        double start = System.Math.Max(0.4, (me - eye).Dot(dir) + 0.3);
        double reach = start + level.Range;
        double d = GroundHit(eye, dir, start, reach) ?? DartDouble.Infinity;
        // Al agua no se prende.
        double? sea = _seaHit(eye, dir, reach);
        bool water = (sea is not null) && sea.Value < d;
        if (water)
        {
            d = sea.Value;
        }
        double? solid = _solidHit(eye, dir, start, System.Math.Min(d, reach));
        if (solid is not null)
        {
            d = solid.Value;
        }
        _at = null;
        _mount = null;
        _valid = null;
        _arrive = GrappleTuning.Arrive;
        var mine = Prey();
        double? toMine = _toPrey(mine, eye, dir, start, reach);
        var bird = _birdPrey();
        double? toBird = _toPrey(bird, eye, dir, start, reach);
        HookPrey pick = ((toMine is not null) && ((toBird is null) || toMine.Value <= toBird.Value)) ? mine : ((toBird is not null) ? (HookPrey)(bird) : (HookPrey)(null));
        if (pick is not null)
        {
            _at = pick.At;
            _arrive = pick.Arrive;
            _mount = pick.Mount;
            _valid = pick.Valid;
        }
        else if (d <= reach && ((!water) || (solid is not null)))
        {
            var point = eye + (dir * d);
            if (point.DistanceTo(me) > 1.6)
            {
                _at = () => point;
            }
        }
        _reach = double.IsFinite(d) ? System.Math.Min(d, reach) - start : level.Range;
        _dir.SetFrom((_at is not null) ? (_at() - me).Normalized() : ((eye + (dir * reach)) - me).Normalized());
        _tip.SetFrom(HandAt());
        _state = Hook.Flying;
        _t = 0.0;
        AimMicros = watch.ElapsedMicroseconds;
        DebugLast = $"Último tiro: suelo o roca a {D.S(d)}, tu criatura a {D.S(toMine)}, alcance {D.S(reach)}.";
        GameSounds.Play(new SfxEvent(SfxKind.LineCast, gain: 0.7, pitch: 1.25));
    }

    /// <summary>
    /// La distancia a la criatura [p] si está en la mira y se le ve alguna
    /// parte. Se mira la línea hasta ella y no el rayo: apuntando un poco
    /// bajo, el rayo toca el pasto justo antes y el gancho se iba al suelo.
    /// </summary>
    public double? _toPrey(HookPrey p, Vector3 eye, Vector3 dir, double start, double reach)
    {
        return (p is { } t8_ ? t8_.Along(eye, dir, reach, seen: (Vector3 c, double r) =>
        {
            var to = c - eye;
            double far = to.Length;
            double end = far - r - 0.1;
            if (end <= start)
            {
                return true;
            }
            var line = to / far;
            return (GroundHit(eye, line, start, end) is null) && (_solidHit(eye, line, start, end) is null);
        }) : default(double?));
    }

    /// <summary>El ave domada es una montura más.</summary>
    public HookPrey _birdPrey()
    {
        var s = Game.LocalState;
        if ((s.Status != BirdStatus.Tame) || s.Mounted || s.Mounting)
        {
            return null;
        }
        double k = s.Bird.Genome.Size;
        return new HookPrey(spheres: DartList<(Vector3, double)>.Of(new (Vector3, double)[]
        {
            (s.Bird.Body.Position, 0.5 * k),
            (s.Bird.Saddle, 0.4 * k),
        }), at: () => Game.LocalState.Bird.Saddle, arrive: 0.9 + 0.4 * k, valid: () => Game.OnOwnFeet, mount: Game.HookMountBird);
    }

    public double? _seaHit(Vector3 eye, Vector3 dir, double reach)
    {
        double sea = Game.FlightWorld.SeaRadius;
        double b = eye.Dot(dir);
        double c = eye.Length2 - sea * sea;
        if (c <= 0L)
        {
            return null;
        }
        double disc = b * b - c;
        if (disc < 0L || b >= 0L)
        {
            return null;
        }
        double t = (-b) - System.Math.Sqrt(disc);
        return (t > 0L && t < reach) ? (double?)(t) : (double?)(null);
    }

    /// <summary>
    /// Árboles, piedras y obras: una esfera que crece un poco con la
    /// distancia (ayuda a acertarle a un tronco lejano).
    /// </summary>
    public double? _solidHit(Vector3 eye, Vector3 dir, double from, double to)
    {
        var p = new Vector3(default(Vector3.CtorZero));
        double t = from;
        while (t < to)
        {
            double r = 0.06 + 0.005 * t;
            p.SetFrom(eye);
            p.AddScaled(dir, t);
            if (Game.FlightWorld.ObstaclePush(p, r) is not null)
            {
                return t;
            }
            t += r * 1.3;
        }
        return null;
    }

    public void _fly(double dt, bool on, HookLevel level)
    {
        var from = HandAt();
        double gone = _t * GrappleTuning.ThrowSpeed;
        System.Func<Vector3> at = _at;
        if ((at is not null) && ((_valid is { } t9_ ? t9_() : default(bool?)) ?? true))
        {
            var to = at();
            double d = to.DistanceTo(from);
            if (gone >= d)
            {
                _tip.SetFrom(to);
                if ((!on) || (level is null))
                {
                    _comeBack();
                    return;
                }
                var me = Game.LocalState.Rider.Position;
                Game.HookOn(new GrappleLine(at, to.DistanceTo(me), reel: level.Reel, arrive: _arrive));
                _state = Hook.Held;
                _t = 0.0;
                GameSounds.Combat(SfxKind.BowString, gain: 0.7, pitch: 1.2);
            }
            else
            {
                var o10_ = _tip;
                o10_.SetFrom(from);
                o10_.AddScaled((to - from).Normalized(), gone);
            }
            return;
        }
        var o11_ = _tip;
        o11_.SetFrom(from);
        o11_.AddScaled(_dir, System.Math.Min(gone, _reach));
        if (gone >= _reach)
        {
            _comeBack();
        }
    }

    public void _pull(bool on)
    {
        System.Func<Vector3> at = _at;
        if (Game.TakeHookArrival())
        {
            System.Action mount = _mount;
            bool ok = (_valid is { } t12_ ? t12_() : default(bool?)) ?? true;
            _comeBack();
            if ((mount is not null) && ok)
            {
                mount();
                GameSounds.Combat(SfxKind.Cloth, gain: 0.8);
            }
            return;
        }
        if (Game.HookLine is null)
        {
            _comeBack();
            return;
        }
        // Espacio lo soltó
        if ((!on) || (at is null) || (!((_valid is { } t13_ ? t13_() : default(bool?)) ?? true)))
        {
            Game.HookOff();
            GameSounds.Combat(SfxKind.Swish, gain: 0.5, pitch: 1.3);
            _comeBack();
            return;
        }
        _tip.SetFrom(at());
    }

    public void _comeBack()
    {
        _state = Hook.Back;
        _t = 0.0;
    }

    /// <summary>La mano [i] (0 derecha, 1 izquierda) de la vista que se está usando.</summary>
    public Vector3 HandAt(long i = 1)
    {
        var h = Hands();
        if ((h is not null) && h.Showing)
        {
            return h.FistAt(i);
        }
        // En el cuerpo, 0 es la izquierda de la pantalla.
        return _bodyHand(Game.Traveler, i);
    }

    public void _draw(double dt, FlightState rider)
    {
        var eye = Game.CameraPosition;
        bool pulling = (_state == Hook.Flying) || (_state == Hook.Held);
        Game.Traveler.ThreadPull = pulling ? (D.Also((_tip - rider.Position), o14_ => { o14_.Normalize(); })) : (Holding is { } t15_ ? t15_() : default(Vector3));
        bool gliding = rider.Gliding && Game.OnOwnFeet;
        if (gliding != _wasGliding)
        {
            _wasGliding = gliding;
            GameSounds.Combat(SfxKind.Cloth, gain: gliding ? 1.0 : 0.6, pitch: gliding ? 0.8 : 1.2);
            _windAt = _clock + 0.3;
        }
        if (gliding && _clock >= _windAt)
        {
            _windAt = _clock + 1.7;
            GameSounds.Play(new SfxEvent(SfxKind.Glide, length: 2.0, gain: 0.6));
        }
        double want = gliding ? 1.0 : 0.0;
        // Se teje en ~0,35 s y se deshace un poco más rápido.
        double rate = gliding ? 2.9 : 4.5;
        _cloth += D.Clamp((double)(want - _cloth), (-rate) * dt, rate * dt);
        _batch.Begin();
        if (_state != Hook.Idle)
        {
            _drawLine(eye);
        }
        if (_cloth > 0.001)
        {
            _drawCloth(eye, rider, _cloth, HandAt);
        }
        foreach (var it17_ in (Friends is { } t16_ ? t16_() : default(IEnumerable<(long, RemoteAvatar)>)) ?? new DartList<(long, RemoteAvatar)>())
        {
            long id = it17_.Item1;
            var who = it17_.Item2;
            (FlightState, TravelerModel)? figure = who.Figure;
            bool on = (figure is not null) && figure.Value.Item1.Gliding;
            double was = _friendCloth.Get(id) ?? 0.0;
            double open = D.Clamp((double)(was + (on ? 2.9 : -4.5) * dt), 0.0, 1.0);
            if (open <= 0L || (figure is null))
            {
                _friendCloth.RemoveOrNull(id);
                continue;
            }
            _friendCloth[id] = open;
            var (state, body) = figure.Value;
            _drawCloth(eye, state, open, (long i) => _bodyHand(body, i));
        }
        _batch.End();
    }

    public static Vector3 _bodyHand(TravelerModel body, long i)
    {
        return body.Elbows[1 - i].GlobalTransform.Transformed3(Vector3.Create(0.0, -0.044, 0.0));
    }

    /// <summary>El hilo: onda que viaja mientras vuela y se tensa al prender.</summary>
    public void _drawLine(Vector3 eye)
    {
        var from = HandAt();
        var to = _tip.Clone();
        if (_state == Hook.Back)
        {
            double k = D.Clamp((double)(_t / BackTime), 0.0, 1.0);
            to.SetFrom(to + ((from - to) * (k * k * (3L - 2L * k))));
        }
        var line = to - from;
        double d = line.Length;
        if (d < 0.02)
        {
            return;
        }
        var dir = line / d;
        var up = from.Normalized();
        var side = dir.Cross(up);
        if (side.Length2 < 1e-6)
        {
            side.SetValues(1.0, 0.0, 0.0);
        }
        side.Normalize();
        var lift = side.Cross(dir);
        double wave = ((double)(_state switch
        {
            var c18_ when c18_ == Hook.Flying => 0.035 * System.Math.Min(d, (double)14L),
            var c19_ when c19_ == Hook.Held => 0.3 * System.Math.Exp((-9L) * _t),
            _ => 0.12 * (1L - (_t / BackTime)),
        }));
        long n = _pts.Length - 1;
        for (long i = 0; i <= n; i++)
        {
            double u = (double)i / n;
            double a = wave * System.Math.Sin(System.Math.PI * u) * D.Clamp((double)u, 0.15, 1.0);
            double phase = u * 13L - _clock * 34L;
            var o21_ = _pts[i];
            o21_.SetFrom(from);
            o21_.AddScaled(dir, d * u);
            o21_.AddScaled(side, a * System.Math.Sin(phase));
            o21_.AddScaled(lift, a * 0.6 * System.Math.Cos(phase));
        }
        _strand(_pts, n, eye, 0.0042, 0.0012, _gold);
        // La punta, un nudo de luz.
        double knot = System.Math.Max(0.022, 0.0035 * _pts[n].DistanceTo(eye));
        foreach (var axis in DartList<Vector3>.Of(new Vector3[] { dir, side, lift }))
        {
            var arm = axis * knot;
            _batch.Stretch(_pts[n] - arm, _pts[n] + arm, knot * 0.45, _pale);
        }
    }

    /// <summary>
    /// Une [n] tramos; cada uno se monta un poco sobre el siguiente para que
    /// no se vean cuentas.
    /// </summary>
    public void _strand(DartList<Vector3> p, long n, Vector3 eye, double thin, double perDistance, long rgb)
    {
        for (long i = 0; i < n; i++)
        {
            var a = p[i];
            var b = p[i + 1];
            var over = (b - a) * 0.02;
            double w = System.Math.Max(thin, perDistance * a.DistanceTo(eye));
            _batch.Stretch(a - over, b + over, w, rgb);
        }
    }

    public void _drawCloth(Vector3 eye, FlightState rider, double open, System.Func<long, Vector3> handOf)
    {
        var up = rider.Up;
        var fwd = rider.Forward - (up * rider.Forward.Dot(up));
        if (fwd.Length2 < 1e-8)
        {
            return;
        }
        fwd.Normalize();
        double c = System.Math.Cos(rider.Bank);
        double s = System.Math.Sin(rider.Bank);
        var flat = up.Cross(fwd);
        var right = (flat * c) - (up * s);
        var top = (up * c) + (flat * s);
        _weave.Update(at: rider.Position, right: right, up: top, forward: fwd, open: open, time: _clock, speed: rider.Speed, climb: rider.Climb);
        const double thin = 0.0008;
        const double per = 0.0014;
        foreach (var w in _weave.Warp)
        {
            _strand(w, _weave.WarpDrawn, eye, thin, per, _sky);
        }
        foreach (var w in _weave.Weft)
        {
            _strand(w, w.Length - 1, eye, thin, per, _pale);
        }
        // De cada mano a su orilla.
        for (long i = 0; i < 2; i++)
        {
            var hand = handOf(i);
            foreach (var edge in _weave.Ties((i == 0) ? 1.0 : -1.0))
            {
                _batch.Stretch(hand, hand + ((edge - hand) * open), thin, _gold);
            }
        }
    }

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        Game.Scene.Remove(_batch.Node);
        Game.Traveler.ThreadPull = null;
        Game.FootGlide = null;
    }
}
