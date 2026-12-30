// Traducido de features/trailer/presentation/titan_clip.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--toma &lt;nombre&gt;` y `--tomas-fotos` (`trailer.md` §6.2): las tomas
/// sueltas de los titanes y de los momentos tranquilos, para las redes.
/// Cada una busca su lugar, espera el terreno completo y corre su cámara.
/// </summary>
public partial class TitanClip
{
    /// <summary>
    /// Las tomas, con sus segundos, en el orden en que se fotografían (las
    /// montadas al final: el ave no se baja).
    /// </summary>
    public static readonly DartMap<string, double> All = new DartMap<string, double>
    {
        { "suelo", 8.0 },
        { "lomo", 8.0 },
        { "cielo", 7.0 },
        { "amanecer", 7.0 },
        { "caricia", 5.0 },
        { "pesca", 5.0 },
        { "prado", 5.0 },
        { "mirar", 7.5 },
        { "casa", 5.0 },
        { "tala", 7.0 },
        { "obra", 6.5 },
        { "aldea", 7.0 },
        { "cabeza", 10.0 },
        { "cierre", 7.0 },
        { "mar", 6.0 },
        { "vuelo", 6.0 },
    };
    /// <summary>Las pedidas (`--toma a,b`; sin nada, todas) y si solo van las fotos.</summary>
    public static DartList<string> Wanted = new DartList<string>();
    public static bool On = false;
    public static bool Stills = false;
    public static readonly DayCycle _cycle = new DayCycle();
    /// <summary>En vertical, con un segundo de más a cada lado de lo que se usa.</summary>
    public static readonly DartMap<string, double> _tallSeconds = new DartMap<string, double>
    {
        { "mirar", 8.0 },
        { "vuelo", 8.0 },
        { "casa", 7.0 },
        { "aldea", 8.5 },
        { "mar", 7.5 },
        { "cielo", 6.0 },
        { "amanecer", 8.0 },
        { "cierre", 9.0 },
    };
    public readonly WorldGame Game;
    public readonly CampController Camp;
    public readonly (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees) View;
    public readonly System.Action<string> Note;
    public long _index = 0;
    public bool _ready = false;
    public bool _rolling = false;
    public double _wait = 0.0;
    public double _t = 0.0;
    public double _after = 0.0;
    public bool _did = false;
    public bool _moved = false;
    public long _snaps = 0;
    // El lugar de la toma: de pie, hacia dónde, el suelo del titán.
    public Vector3 _spot = new Vector3(default(Vector3.CtorZero));
    // El lugar de la toma: de pie, hacia dónde, el suelo del titán.
    public Vector3 _to = new Vector3(default(Vector3.CtorZero));
    public Vector3 _sun = new Vector3(default(Vector3.CtorZero));
    public double _h0 = 7.0;
    public double _h1 = 7.0;
    public double _hourNow = 7.0;
    public ColossusWalker _titan;
    public ColossusKind _kind;
    public string _wild;
    public Vector3 _last;
    // De las tomas nuevas (`titan_clip_fp.dart`).
    public Vector3 _walk;
    // De las tomas nuevas (`titan_clip_fp.dart`).
    public Vector3 _aim;
    // De las tomas nuevas (`titan_clip_fp.dart`).
    public Vector3 _aimAtPiece;
    public ResourceNode _tree;
    public SceneryTreeSource _trees;
    public double _camSide = 1.7;
    public double _fellAt = 0.0;
    public long _built = 0;

    public TitanClip(WorldGame game, CampController camp, (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees) view, System.Action<string> note)
    {
        this.Game = game;
        this.Camp = camp;
        this.View = view;
        this.Note = note;
    }

    public static bool _tall
    {
        get => TrailerCapture.Vertical;
    }

    public DartList<string> _list
    {
        get => Wanted.IsEmpty ? All.Keys.ToList() : Wanted;
    }

    public string Name
    {
        get => _list[_index];
    }

    public double Seconds
    {
        get => (_tall ? (double?)(_tallSeconds.Get(Name)) : (double?)(null)) ?? All.Get(Name).Value;
    }

    public FlightState _r
    {
        get => Game.LocalState.Rider;
    }

    public double _sea
    {
        get => Game.FlightWorld.SeaRadius;
    }

    /// <summary>Antes de grabar una toma: true cuando ya está todo en su lugar.</summary>
    public bool Prepare(double dt)
    {
        _wait += dt;
        if (!_ready)
        {
            if (!_setup(dt))
            {
                if (_wait > 60L)
                {
                    throw new DartStateError($"{Name}: no se pudo preparar.");
                }
                return false;
            }
            _ready = true;
            _wait = 0.0;
            return false;
        }
        _apply(0.0, dt);
        if (_wait > 180L)
        {
            throw new DartStateError($"{Name}: el terreno no terminó.");
        }
        // El reloj usa el lugar del cuadro anterior: otra vez, ya parado aquí.
        if (_wait < 2L && (Name != "amanecer"))
        {
            Game.SetHour(_hourNow);
        }
        const double need = 6.0;
        if (_wait < need || (!Game.TerrainSettled))
        {
            return false;
        }
        // La caña se lanza un poco antes; la hora, otra vez exacta.
        if (_after == 0)
        {
            _beforeRoll();
            Note($"{Name}: lista a los {D.ToStringAsFixed(_wait, 0L)} s.");
        }
        _after += dt;
        // El titán quieto tarda unos segundos en volver a su paso.
        return _after > ((long)(Name switch
        {
            "pesca" => 4L,
            var c1_ when (((c1_ == "suelo" || c1_ == "amanecer") || c1_ == "mirar") || c1_ == "casa") => 7L,
            _ => 1L,
        }));
    }

    /// <summary>Un cuadro de la toma. True: terminó.</summary>
    public bool Frame(double dt, double t)
    {
        _apply(t, dt);
        if (t < Seconds)
        {
            return false;
        }
        Game.FollowOverride(null, null, 0.0);
        return true;
    }

    /// <summary>Las fotos de todas: dos o tres cuadros de cada una.</summary>
    public bool Photos(double dt)
    {
        if (!_rolling)
        {
            if (!Prepare(dt))
            {
                return false;
            }
            _rolling = true;
            _t = 0.0;
            _snaps = 0L;
        }
        _t += dt;
        _apply(_t, dt);
        var at = DartList<double>.Unmodifiable(new double[] { 0.12, 0.5, 0.92 });
        if (_snaps < at.Length && _t >= at[_snaps] * Seconds)
        {
            _snaps++;
            TrailerCapture.Grab(name: $"{Name}_{_snaps}");
        }
        if (_t < Seconds)
        {
            return false;
        }
        _reset();
        return (++_index) >= _list.Length;
    }

    public void _reset()
    {
        var w = _wild;
        if (w is not null)
        {
            if (CreatureController.Live is { } t3_) t3_.DebugRemoveWild(w);
        }
        for (long i = 0; i < 9; i++)
        {
            if (WildController.Live is { } t4_) t4_.DebugRemove(992000 + i);
        }
        _wild = null;
        _ready = _rolling = _did = false;
        _wait = _after = 0.0;
        _last = _walk = _aim = _aimAtPiece = null;
    }

    // ── Preparar cada toma ─────────────────────────────────────────────
    public bool _setup(double dt)
    {
        if (_wait <= dt * 1.5)
        {
            var o5_ = Game;
            o5_.FootFirstPerson = false;
            o5_.FirstPersonView = false;
            Camp.HideHands = () => true;
            TargetOutline.Hidden = true;
            HandView.ShotShift = (!_tall) ? 0.0 : (Name == "tala") ? 0.5 : 0.4;
            if (Game.Weather is { } t6_) t6_.Force(0.0, Game.WorldTime - 60L);
            // El amanecer aclara parejo: sin luciérnagas (su luz late sobre el
            // pasto pegado a la cámara) y sin nubes (con las horas corriendo en
            // 8 s, sus sombras lo barrerían).
            CampView.NoFlies = Name == "amanecer";
            WeatherRig.PhotoCoverage = (Name == "amanecer") ? (double?)(0.0) : (double?)(null);
        }
        bool flies = DartSet<string>.Of(new string[] { "cabeza", "cierre", "mar", "vuelo", "aldea" }).Contains(Name);
        WorldGame.HideBird = !flies;
        if (flies && (!_mountBird()))
        {
            return false;
        }
        switch (Name)
        {
            case "suelo":
                if (!_stillTitan())
                {
                    return false;
                }
                DartList<double> d2 = _tall ? DartList<double>.Of(new double[] { 500.0, 540.0 }) : DartList<double>.Of(new double[] { 460.0, 500.0, 540.0 });
                if (!_groundSpot(d2, DartList<double>.Unmodifiable(new double[] { 0.8, 1.0, 1.15, 1.3 }), null))
                {
                    return false;
                }
                _stand(_spot, _to);
                _hour(_goldenHour(_spot.Normalized(), _to, eye: _spot));
                break;
            case "amanecer":
                if (!_stillTitan())
                {
                    return false;
                }
                var up = _titan.Center.Normalized();
                var dawn = _flat(up, _cycle.SunDirection(_cycle.SecondsForLocalHour(up, Game.WorldTime, 6.0)));
                DartList<double> d = _tall ? DartList<double>.Of(new double[] { 600.0, 660.0, 720.0 }) : DartList<double>.Of(new double[] { 400.0, 480.0, 560.0 });
                var turn = D.Build(new DartList<double>(), l7_ =>
                {
                    for (double a = 0.0; a < 6.2; a += 0.35)
                    {
                        l7_.Add(a);
                    }
                });
                if (!_groundSpot(d, turn, dawn, clearAt: _hourAt(up, -15.0, 2.0, 9.0)))
                {
                    return false;
                }
                _stand(_spot, _to);
                var here = _spot.Normalized();
                _h0 = _hourAt(here, -15.0, 2.0, 9.0);
                _h1 = _hourAt(here, -1.5, 2.0, 9.0);
                _hour(_h0);
                break;
            case "lomo":
                _pickTitan(TitanRealm.Tierra);
                var k = _kind;
                var w = _titan;
                var at2 = Vector3.Create(6L * k.Scale, 0.0, k.ShellL * 0.74 * k.Scale);
                if (!ColossusController.Live.StandOnDeck(w, at2.X, at2.Z))
                {
                    return false;
                }
                // Sol de frente y a un costado: con él detrás, el lomo quedaba negro.
                _hour(_goldenHour(w.Center.Normalized(), _flat(w.Up, -w.Forward)));
                break;
            case "cielo":
                _pickTitan(TitanRealm.Cielo);
                var w2 = _titan;
                if (!ColossusController.Live.StandOnDeck(w2, 0.0, 0.0))
                {
                    return false;
                }
                _hour(_hourAt(w2.Center.Normalized(), 5.0, 15.0, 21.0, falling: true));
                if (Game.Weather is { } t8_) t8_.Force(0.22, Game.WorldTime - 60L);
                _sun = _flat(w2.Center.Normalized(), _cycle.SunDirection(Game.WorldTime));
                break;
            case "caricia":
                var (at, dir) = _flatPlace();
                _spot = at;
                _to = dir;
                _stand(at, dir);
                _hour(_goldenHour(at.Normalized(), _across(at, dir), high: 0.16));
                var cc = CreatureController.Live;
                var sp = _friend();
                var up2 = at.Normalized();
                var near = (at + (dir * (0.14 + sp.BodyLength * sp.MaxSize * 0.5))).Normalized();
                _wild = cc.DebugSpawnWild(sp, near * Game.FlightWorld.SurfaceRadius(near), seed: 1313L, heading: (up2.Cross(dir) * 0.6) - dir);
                cc.DebugSetTrust(_wild, 45.0);
                cc.DebugHold(_wild);
                // Con la mano vacía.
                for (long i = 0; i < Inventory.HotbarSize; i++)
                {
                    if (Camp.Inventory.Slots[i] is null)
                    {
                        Camp.Select(i);
                        break;
                    }
                }
                Note($"caricia: {sp.Name}, largo {D.S(sp.BodyLength)}.");
                break;
            case "pesca":
                _spot = View.Stand;
                _to = View.Look.Clone();
                _stand(_spot, _to);
                _hour(_goldenHour(_spot.Normalized(), _to));
                var inv = Camp.Inventory;
                if (inv.Count(Items.Cana) == 0)
                {
                    inv.Add(Items.Cana, 1L);
                }
                long? slot = inv.BringToBar(Items.Cana, swapWith: () => D.L(Camp.Selected.Value));
                if (slot is not null)
                {
                    Camp.Select(slot.Value);
                }
                if (WildController.Live is { } t9_) t9_.DebugNoBite = true;
                break;
            case "prado":
                var (at3, dir2) = _flatPlace();
                _spot = at3;
                _to = dir2;
                // El viajero, detrás de la cámara.
                _stand(at3 - (dir2 * 2.5), dir2);
                _hour(_goldenHour(at3.Normalized(), _across(at3, dir2), high: 0.16));
                var up3 = at3.Normalized();
                var side = up3.Cross(dir2);
                side.Normalize();
                var rnd = new DartRandom(5L);
                var herd = DartList<AnimalDef>.Unmodifiable(new AnimalDef[]
                {
                    Animals.Deer,
                    Animals.Deer,
                    Animals.Sheep,
                    Animals.Deer,
                    Animals.Sheep,
                    Animals.Deer,
                    Animals.Deer,
                    Animals.Sheep,
                    Animals.Sheep,
                });
                for (long i = 0; i < herd.Length; i++)
                {
                    double a = rnd.NextDouble() * 2L * System.Math.PI;
                    if (WildController.Live is { } t10_) t10_.DebugPlace(herd[i], at3 + (dir2 * (3.2 + i * 0.7)) + (side * ((rnd.NextDouble() * 2L - 1L) * (2.0 + i * 0.35))), (dir2 * System.Math.Cos(a)) + (side * System.Math.Sin(a)), id: 992000 + i, frozen: false);
                }
                break;
            case "cabeza":
                _pickTitan(TitanRealm.Tierra);
                _hour(_goldenHour(_titan.Center.Normalized(), _flat(_titan.Up, -_titan.Right), clouds: _cloudyAhead));
                break;
            case "cierre":
                _pickTitan(TitanRealm.Tierra);
                var c = _titan.Center;
                var up4 = c.Normalized();
                _h0 = _hourAt(up4, 9.0, 15.0, 21.0, falling: true);
                var sun = _flat(up4, _cycle.SunDirection(_cycle.SecondsForLocalHour(up4, Game.WorldTime, _h0)));
                // Con el sol a un costado: de frente, la bruma borraba al titán.
                var fwd = _flat(up4, _titan.Forward);
                double best = -1e9;
                for (double a = 0.0; a < 6.28; a += 0.1)
                {
                    var to = (sun * System.Math.Cos(a)) + (up4.Cross(sun) * System.Math.Sin(a));
                    double off = System.Math.Acos(D.Clamp((double)to.Dot(sun), -1.0, 1.0));
                    double score = (-System.Math.Abs((off - 1.35))) - 1.6 * System.Math.Abs(to.Dot(fwd));
                    if (score > best)
                    {
                        best = score;
                        _to = _flat(up4, to);
                    }
                }
                _spot = c + (fwd * (_tall ? 235.0 : 0.0)) - (_to * (_tall ? 760.0 : 620.0));
                _hour(_h0);
                break;
            default:
                if (!this._setupNew())
                {
                    return false;
                }
                break;
        }
        _apply(0.0, dt);
        return true;
    }

    public void _beforeRoll()
    {
        ColossusController.ShotHold = false;
        if (Name == "casa")
        {
            this._pickHouseSide();
        }
        if (Name == "pesca")
        {
            if (WildController.Live is { } t11_) t11_.DebugCast(0.7);
        }
    }

    // ── Cada cuadro ────────────────────────────────────────────────────
    public void _apply(double t, double dt)
    {
        switch (Name)
        {
            case "suelo":
                _behindTraveler(t, _tall ? 3.6 : 3.0, 0.42);
                break;
            case "amanecer":
                double k2 = _smooth(t / Seconds);
                Game.SetHour(_h0 + (_h1 - _h0) * k2);
                _behindTraveler(t, _tall ? 4.6 : 4.0, 0.36);
                break;
            case "lomo":
                var pose = ColossusPose.Of(_titan);
                var p = _r.Position;
                var up = _titan.Up;
                // Empieza a la espalda del viajero y se aleja subiendo, hasta que
                // se ven el lomo, el cuello y la cabeza (de cerca, el cuello solo
                // parecía una roca).
                var k = _kind;
                var d = k.Dims;
                double u = _smooth(t / Seconds);
                double far = 3.0 * D.Pow(_tall ? 60L : 45L, u);
                double high = 1.1 * D.Pow(_tall ? 85L : 62L, u);
                var fwd = pose.Forward;
                var side = pose.Right;
                var l = pose.ToLocal(p - (fwd * far) + (side * (0.35 * far * u + 0.5)) + (up * high));
                // Nunca bajo el lomo (se cortaba por dentro).
                double deck = k.ShellTop(l.X / k.Scale, l.Z / k.Scale) ?? 0.0;
                l.Y = System.Math.Max(l.Y, deck * k.Scale + 0.8);
                var eye = pose.ToWorld(l);
                var head = pose.ToWorld(Vector3.Create(0.0, (d.NeckBaseY + d.Neck * System.Math.Sin(d.NeckPitch)) * k.Scale, (d.NeckBaseZ + d.Neck * System.Math.Cos(d.NeckPitch)) * k.Scale));
                var near = (p + (fwd * 3.0) + (up * 0.3) - eye).Normalized();
                var wide = ((p * 0.55) + (head * 0.45) - eye).Normalized();
                Game.FollowOverride(eye, D.Also(((near * (1L - u)) + (wide * u)), o12_ => { o12_.Normalize(); }), 1.0);
                break;
            case "cielo":
                var w = _titan;
                var k3 = _kind;
                var up2 = w.Center.Normalized();
                double span = System.Math.Max(k3.ShellL * 2L + k3.Dims.Neck + k3.Dims.Tail, k3.ShellW * 2L * 1.6) * k3.Scale;
                double a = 0.7 + 0.035 * t;
                var back = (_sun * System.Math.Cos(a)) + (up2.Cross(_sun) * System.Math.Sin(a));
                var eye2 = w.Center - (back * (span * (_tall ? 2.0 : 1.05))) + (up2 * 45.0);
                Game.FollowOverride(eye2, D.Also((w.Center + (up2 * 15.0) - eye2), o13_ => { o13_.Normalize(); }), 1.0);
                break;
            case "caricia":
                _hold(_spot, _to);
                if (t > 0.7 && (!_did))
                {
                    _did = true;
                    var offers = CreatureController.Live.InteractOffers().Where((InteractOffer o) => DartString.StartsWith($"{D.S(o.Key)}", "acariciar:"));
                    Note($"caricia: {(offers.IsEmpty ? "no salió" : "sí")}.");
                    if (offers.IsNotEmpty)
                    {
                        _ = ((InteractOffer)(object)offers.First).Act();
                    }
                }
                var up3 = _spot.Normalized();
                var side3 = _across(_spot, _to);
                var mid = _spot + (_to * (_tall ? 0.07 : 0.42)) + (up3 * 0.3);
                var eye3 = _dry(mid - (side3 * ((_tall ? 3.0 : 1.75) - 0.05 * t)) - (_to * ((_tall ? 0.15 : 0.5) - 0.06 * t)) + (up3 * 0.22));
                Game.FollowOverride(eye3, D.Also((mid - eye3), o14_ => { o14_.Normalize(); }), 1.0);
                break;
            case "pesca":
                var up6 = _spot.Normalized();
                var side4 = up6.Cross(_to);
                side4.Normalize();
                var eye5 = _dry(_r.Position - (_to * ((_tall ? 3.0 : 2.6) - 0.06 * t)) - (side4 * (_tall ? 0.45 : 1.0)) + (up6 * 0.55));
                Game.FollowOverride(eye5, D.Also((_r.Position + (_to * 1.5) + (up6 * 0.42) - eye5), o15_ => { o15_.Normalize(); }), 1.0);
                break;
            case "prado":
                var up4 = _spot.Normalized();
                var side5 = up4.Cross(_to);
                side5.Normalize();
                var eye6 = _dry(_spot + (side5 * (0.12 * t - 0.3)) + (up4 * 0.75));
                Game.FollowOverride(eye6, D.Also((_to - (up4 * 0.07)), o16_ => { o16_.Normalize(); }), 1.0);
                break;
            case "cabeza":
                _besideHead(t, dt);
                break;
            case "cierre":
                var up0 = _spot.Normalized();
                var p2 = _spot + (_flat(up0, _to) * (15L * t));
                var up5 = p2.Normalized();
                var titan = _titan.Center;
                double high2 = System.Math.Max(_ground(up5) + (_tall ? 55L : 32L), titan.Length + _kind.Height * (_tall ? 0.2 : 0.08));
                // En horizontal, más bajo (desde arriba, la explanada del lomo se
                // veía como un corte) y con el ave cruzando en una curva.
                double sweep = _tall ? 0.0 : 0.22 * System.Math.Sin(t * 0.55 + 0.5);
                var at = (up5 * (high2 + 1.2 * System.Math.Sin(t * 0.7))) + (up5.Cross(_flat(up5, _to)) * (_tall ? 0.0 : 5L * System.Math.Sin(t * 0.55)));
                var to = _flat(up5, _to + (up5.Cross(_flat(up5, _to)) * sweep));
                _fly(at, to, dt, t);
                var ahead = _flat(up5, _to);
                var side2 = up5.Cross(ahead);
                side2.Normalize();
                var eye4 = at - (ahead * (_tall ? 13.0 : 9.0)) + (up5 * (_tall ? 3.4 : 2.2)) + (side2 * 1.2);
                Game.FollowOverride(eye4, D.Also((ahead + (up5 * (_tall ? 0.03 : 0.06))), o17_ => { o17_.Normalize(); }), 1.0);
                break;
            default:
                this._applyNew(t, dt);
                break;
        }
    }

    /// <summary>
    /// La cámara baja detrás del viajero, con el titán alzándose enfrente:
    /// se corre muy despacio de costado. [rise]: a qué fracción de la altura
    /// a la que se ve su cima apunta.
    /// </summary>
    public void _behindTraveler(double t, double back, double rise)
    {
        _hold(_spot, _to);
        var up = _spot.Normalized();
        // En vertical no cabe entero: del hombro a la cabeza.
        double ahead = (!_tall) ? 0.0 : (Name == "suelo") ? 165.0 : 30.0;
        var c = _titan.Center + (_titan.Forward * ahead);
        var to = _flat(up, c - _spot);
        var side = to.Cross(up);
        side.Normalize();
        var eye = _spot - (to * back) + (side * ((_tall ? 0.35 : 0.95) - 0.05 * t));
        var e = eye.Normalized();
        eye = e * (System.Math.Max(_ground(e), _spot.Length - 0.4) + 0.5);
        double top = System.Math.Atan2(_kind.Height * 0.9 - (_spot.Length - _foot(c)), (c - _spot).Length);
        Game.FollowOverride(eye, D.Also((to + (up * System.Math.Tan(top * rise))), o18_ => { o18_.Normalize(); }), 1.0);
    }

    /// <summary>El ave a la par del titán, del hombro a pasarle la cabeza.</summary>
    public void _besideHead(double t, double dt)
    {
        var w = _titan;
        var k = _kind;
        var d = k.Dims;
        double s = k.Scale;
        var pose = ColossusPose.Of(w);
        double headZ = (d.NeckBaseZ + d.Neck * System.Math.Cos(d.NeckPitch) + d.Head * 0.5) * s;
        double headY = (d.NeckBaseY + d.Neck * System.Math.Sin(d.NeckPitch)) * s;
        Vector3 at(double t2)
        {
            double u = t2 / Seconds;
            double x = k.ShellW * s * 0.95 + 26L + (62L * s - k.ShellW * s * 0.95) * _smooth(u * 1.15);
            var p2 = pose.ToWorld(Vector3.Create(x, headY + 26L - 10L * _smooth(u) + 1.5 * System.Math.Sin(t2 * 0.8), headZ - 105L + 16L * t2));
            var up2 = p2.Normalized();
            return up2 * System.Math.Max(p2.Length, _ground(up2) + 14L);
        }
        var p = at(t);
        var up = p.Normalized();
        var to = _flat(up, at(t + 0.2) - p);
        _fly(p, to, dt, t);
        var @out = _flat(up, pose.Right);
        var head = pose.ToWorld(Vector3.Create(0.0, headY, headZ));
        var eye = p + (@out * (_tall ? 9.0 : 7.0)) - (to * (_tall ? 11.0 : 8.0)) + (up * 2.0);
        // Entre los dos; al dejar atrás la cabeza, sigue al ave.
        double k2 = 0.4 * (1L - _smooth(((t / Seconds) - 0.45) / 0.5));
        var look = ((p + (to * 5.0) - eye).Normalized() * (1L - k2)) + ((head - eye).Normalized() * k2);
        Game.FollowOverride(eye, D.Also(look, o19_ => { o19_.Normalize(); }), 1.0);
    }

    /// <summary>Lleva el ave montada a [at], hacia [to].</summary>
    public void _fly(Vector3 at, Vector3 to, double dt, double t)
    {
        var b = Game.LocalState.Bird.Body;
        var last = _last;
        b.Position.SetFrom(at);
        b.Forward = to.Clone();
        b.Mode = MotionMode.Airborne;
        b.Climb = 0.0;
        b.Speed = ((last is null) || dt <= 0L) ? 14.0 : D.Clamp((double)((at - last).Length / dt), 8.0, 24.0);
        _last = at.Clone();
    }

    /// <summary>Los controles del ave: aletea a ratos y planea.</summary>
    public FlightInput Input()
    {
        return new FlightInput(walk: (_walk is { } t20_ ? t20_.Clone() : default(Vector3)), action: _ready && Game.LocalState.Mounted && (D.Mod((_wait + _t + _after), 2.6)) < 0.7);
    }

    // ── Ayudas ─────────────────────────────────────────────────────────
    public bool _mountBird()
    {
        var ride = Game.LocalState;
        if (ride.Mounted)
        {
            return true;
        }
        if (!_did)
        {
            _did = true;
            var (at, dir) = _flatPlace();
            _spot = at;
            _to = dir;
            _stand(at, dir);
            if (ride.Status == BirdStatus.Wild)
            {
                ride.Status = BirdStatus.Tame;
            }
            var side = (at + (_across(at, dir) * 1.5)).Normalized();
            if (!Game.SummonBird(side * Game.FlightWorld.SurfaceRadius(side), dir.Clone()))
            {
                Note($"{Name}: no se pudo invocar el ave.");
            }
            _t = _wait;
        }
        if (_wait - _t > 1.5 && (!ride.Mounting))
        {
            Game.Interact(aimed: true);
        }
        return false;
    }

    /// <summary>
    /// El titán de tierra, ya quieto (para elegir el lugar con él a la
    /// vista). Primero el viajero va a su lomo: de lejos avanza sin pasos.
    /// </summary>
    public bool _stillTitan()
    {
        if (!_did)
        {
            _pickTitan(TitanRealm.Tierra);
            if (!ColossusController.Live.StandOnDeck(_titan, 0.0, 0.0))
            {
                return false;
            }
            ColossusController.ShotHold = true;
            _did = true;
        }
        return _titan.Stopped;
    }

    public void _pickTitan(TitanRealm realm)
    {
        var me = _r.Position;
        var all = ColossusController.Live.Titans.Where(((ColossusKind Kind, ColossusWalker Walker) t2) => t2.Kind.Realm == realm).ToList();
        all.Sort(((ColossusKind Kind, ColossusWalker Walker) a, (ColossusKind Kind, ColossusWalker Walker) b) => D.Compare(a.Walker.Center.DistanceTo(me), b.Walker.Center.DistanceTo(me)));
        if (all.IsEmpty)
        {
            throw new DartStateError($"{Name}: sin titán de {realm.EnumName}.");
        }
        // Uno solo para todas las de tierra (la tortuga del inicio si está).
        // Del mar, la caracola: del cangrejo solo asomaban las patas.
        (ColossusKind Kind, ColossusWalker Walker) t = all.FirstWhere(((ColossusKind Kind, ColossusWalker Walker) t2) => (t2.Kind == ColossusKind.Tortuga) || (t2.Kind == ColossusKind.Caracola), orElse: () => (((ColossusKind Kind, ColossusWalker Walker))(object)all.First));
        _titan = t.Walker;
        _kind = t.Kind;
        if (realm == TitanRealm.Tierra)
        {
            _toMeadow();
        }
        Note(($"{Name}: {t.Kind.Label}, alto {D.ToStringAsFixed(t.Kind.Height, 0L)} u, " + $"a {D.ToStringAsFixed(t.Walker.Center.DistanceTo(me), 0L)} u."));
    }

    /// <summary>
    /// Adelanta al titán por su propia ruta hasta el tramo más abierto (un
    /// prado sin picos alrededor): camina por todo el continente.
    /// </summary>
    public void _toMeadow()
    {
        if (_moved)
        {
            return;
        }
        _moved = true;
        var w = _titan;
        var world = Game.FlightWorld;
        var route = w.Route;
        double best = DartDouble.Infinity;
        double at = w.Distance;
        for (double d = w.Distance; d < route.Length - 700L; d += 60L)
        {
            var dir = route.At(d);
            double h0 = _ground(dir);
            var head = _flat(dir, route.At(d + 30L) - dir);
            var side = dir.Cross(head);
            side.Normalize();
            double rough = 0.0;
            double cover = 0.0;
            long wet = 0;
            foreach (double ring in DartList<double>.Unmodifiable(new double[] { 120.0, 260.0, 420.0 }))
            {
                for (long i = 0; i < 12; i++)
                {
                    double a = (i * System.Math.PI) / 6L;
                    var q = ((dir * h0) + (((head * System.Math.Cos(a)) + (side * System.Math.Sin(a))) * ring)).Normalized();
                    double g = _ground(q);
                    rough += System.Math.Abs((g - h0)) / ring;
                    if (world.IsWater(q))
                    {
                        wet++;
                    }
                    else
                    {
                        cover += SceneryPlacementLib.CanopyCover(q * g, world.Sampler.Sample(q.X, q.Y, q.Z).Biome, g - _sea).Cover;
                    }
                }
            }
            double score = (rough / 36L) * 6L + (cover / 36L) * 1.2 + ((wet > 14) ? 1L : 0L);
            if (score < best)
            {
                best = score;
                at = d;
            }
        }
        if (at - w.Distance < 60L)
        {
            return;
        }
        Note(($"Titán: {D.ToStringAsFixed((at - w.Distance), 0L)} u más adelante en su " + $"ruta de {D.ToStringAsFixed(route.Length, 0L)} (abierto {D.ToStringAsFixed(best, 2L)})."));
        w.Place(new ColossusRoute(D.Build(new DartList<Vector3>(), l21_ =>
        {
            for (double d = at; d <= route.Length; d += 20L)
            {
                l21_.Add(route.At(d));
            }
        }), route.PlanetRadius));
        // Que su centro ya sea el nuevo (`cierre` apuntaba al lugar viejo).
        w.Update(0.0);
    }

    /// <summary>
    /// Un lugar despejado cerca del titán, lejos de ruinas y santuarios:
    /// a alguna de [dists] y girado [angles] de su rumbo. Con [toward], que
    /// el titán quede en esa dirección.
    /// </summary>
    public bool _groundSpot(DartList<double> dists, DartList<double> angles, Vector3 toward, double? clearAt = default)
    {
        var w = _titan;
        var world = Game.FlightWorld;
        var dir = w.Center.Normalized();
        var @base = dir * _ground(dir);
        var head = _flat(dir, w.Forward);
        var marks = (world.Sampler.Atlas is { } t22_ ? t22_.Landmarks : default(DartList<Landmark>)) ?? new DartList<Landmark>();
        var side = dir.Cross(head);
        side.Normalize();
        double best = DartDouble.Infinity;
        var info = "";
        foreach (double d in dists)
        {
            foreach (double a in angles)
            {
                var @out = (head * System.Math.Cos(a)) + (side * System.Math.Sin(a));
                foreach (double shift in DartList<double>.Unmodifiable(new double[] { -60.0, -30.0, 0.0, 30.0, 60.0 }))
                {
                    var p = @base + (@out * d) + (dir.Cross(@out) * shift);
                    var up = p.Normalized();
                    if (world.IsWater(up))
                    {
                        continue;
                    }
                    var s = up * _ground(up);
                    var to = _flat(up, @base - s);
                    double cover = 0.0;
                    double block = 0.0;
                    foreach (var it23_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
                    {
                        (-4.0, 3.0),
                        (0.0, 3.0),
                        (8.0, 3.0),
                        (20.0, 2.0),
                        (45.0, 1.5),
                        (80.0, 1.0),
                        (130.0, 0.6),
                    }))
                    {
                        double u = it23_.Item1;
                        double k = it23_.Item2;
                        var q = (s + (to * u)).Normalized();
                        double h = _ground(q) - _sea;
                        if (h < 1L)
                        {
                            // Caminando hacia él, que haya pasto delante y no un lago.
                            if ((Name == "mirar") && u > 0L && u < 50L)
                            {
                                cover += 4L;
                            }
                            continue;
                        }
                        cover += k * SceneryPlacementLib.CanopyCover(q * _ground(q), world.Sampler.Sample(q.X, q.Y, q.Z).Biome, h).Cover;
                    }
                    // Lo que tapa del titán: el cerro más alto en el camino.
                    // (Bajo el cuerpo el suelo del mundo es su lomo: no cuenta.)
                    for (double f = 8L / d; f * d < d - 260L; f += 0.03)
                    {
                        var q = s + ((@base - s) * f);
                        double g = _ground(q.Normalized()) - s.Length;
                        block = System.Math.Max(block, g / (d * f));
                    }
                    double rough = System.Math.Abs((_ground((s + (to * 3.0)).Normalized()) - s.Length)) + System.Math.Abs((_ground((s - (to * 3.0)).Normalized()) - s.Length));
                    // Una ladera de lado o suelo pelado llenaban el cuadro de oscuro.
                    var across = up.Cross(to);
                    double tilt = D.Build(new DartList<double>(), l24_ =>
                    {
                        foreach (var q in DartList<Vector3>.Of(new Vector3[] { across * 9.0, across * (-9.0), to * 14.0, to * (-6.0) }))
                        {
                            l24_.Add(System.Math.Abs((_ground((s + q).Normalized()) - s.Length)));
                        }
                    }).Reduce((double a2, double b) => a2 + b);
                    long grass = ((long)(world.Sampler.Sample(up.X, up.Y, up.Z).Biome switch
                    {
                        var c25_ when ((c25_ == Biome.Meadow || c25_ == Biome.DryGrass) || c25_ == Biome.Forest) => 0L,
                        _ => _tall ? 15L : 3L,
                    }));
                    bool near = marks.Any((Landmark l) => (Vector3.Create(l.X, l.Y, l.Z).Normalized() * s.Length).DistanceTo(s) < l.Radius + 90L);
                    double score = cover + (near ? 8L : 0L) + 30L * System.Math.Max((double)0L, block - 0.02) + 1.5 * rough + ((Name == "casa") ? 2.5 : 0.35) * tilt + grass + ((clearAt is null) ? (double)(0L) : (double)(5L * _cloudy(s, clearAt.Value) + 2L * _cloudy(s, clearAt.Value + 1L))) + ((toward is null) ? (double)(0L) : (double)(_tall ? 12L * System.Math.Max((double)0L, -to.Dot(toward)) : 6L * (1L - to.Dot(toward)))) + ((!_tall) ? (double)(0L) : (double)(2L * cover + ((Name == "amanecer") ? (double)(2.5 * (1L - System.Math.Cos(a))) : (double)(0L))));
                    if (score < best)
                    {
                        best = score;
                        _spot = s;
                        _to = to;
                        info = ($"a {D.S(d)} u, giro {D.ToStringAsFixed(a, 2L)}, copas " + $"{D.ToStringAsFixed(cover, 2L)}, cerro {D.ToStringAsFixed(block, 2L)}");
                    }
                }
            }
        }
        Note($"{Name}: lugar {info}.");
        return best < DartDouble.Infinity;
    }

    public (Vector3, Vector3) _flatPlace()
    {
        var from = Game.StartPoint ?? _r.Position;
        (Vector3, Vector3)? f = FaunaPhoto.FlatSpot(Game.FlightWorld, from);
        if (f is null)
        {
            throw new DartStateError($"{Name}: sin llano cerca.");
        }
        return f.Value;
    }

    /// <summary>Una criatura de tierra, chica y curiosa.</summary>
    public SpeciesDef _friend()
    {
        var s = D.Build(new DartList<SpeciesDef>(), l27_ =>
        {
            foreach (var s2 in PlanetCodex.Active.Species)
            {
                if (s2.Implemented && (s2.Plan == BodyPlan.Quadruped) && (!s2.Shell))
                {
                    l27_.Add(s2);
                }
            }
        });
        double score(SpeciesDef s2)
        {
            return ((s2.Temperament == Temperament.Curious) ? 0L : 1L) + ((s2.Coat == CoatStyle.Short) ? (double)(0.4) : (double)(0L)) + 2L * System.Math.Abs((s2.BodyLength * s2.MaxSize - 0.5));
        }
        s.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(score(a), score(b)));
        Note($"caricia: opciones {s.Take(6L).Map((System.Func<SpeciesDef, string>)((SpeciesDef s2) => s2.Name)).Join(", ")}.");
        return ((SpeciesDef)(object)s.First);
    }

    public void _stand(Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var o28_ = _r;
        o28_.Position = up * (Game.FlightWorld.SurfaceRadius(up) + 0.3);
        o28_.Forward = _flat(up, dir);
        o28_.Mode = MotionMode.Grounded;
        o28_.InWater = false;
        o28_.Climb = 0.0;
        o28_.Speed = 0.0;
    }

    /// <summary>Quieto en su lugar (la caída del aparecer la hace la física).</summary>
    public void _hold(Vector3 at, Vector3 dir)
    {
        if (_r.Position.DistanceTo(at) > 1.5)
        {
            _stand(at, dir);
        }
        _r.Forward = _flat(at.Normalized(), dir);
    }

    public void _hour(double h)
    {
        Game.SetHour(_hourNow = h);
    }

    public double _elevation(Vector3 up, double h)
    {
        return System.Math.Asin(D.Clamp((double)_cycle.SunDirection(_cycle.SecondsForLocalHour(up, Game.WorldTime, h)).Dot(up), -1.0, 1.0));
    }

    /// <summary>La hora entre [from] y [to] en que el sol está a [deg]°.</summary>
    public double _hourAt(Vector3 up, double deg, double from, double to, bool falling = false)
    {
        double want = (deg * System.Math.PI) / 180L;
        double best = DartDouble.Infinity;
        double at = from;
        for (double h = from; h <= to; h += 0.05)
        {
            double e = _elevation(up, h);
            bool rising = _elevation(up, h + 0.05) > e;
            double gap = System.Math.Abs((e - want)) + ((rising == falling) ? 1L : 0L);
            if (gap < best)
            {
                best = gap;
                at = h;
            }
        }
        return at;
    }

    /// <summary>Sol bajo y detrás o de costado de quien mira hacia [look].</summary>
    public double _goldenHour(Vector3 up, Vector3 look, double high = 0.3, Vector3 eye = null, System.Func<double, double> clouds = null, double cloudWeight = 9.0)
    {
        double best = -1e9;
        double at = 8.0;
        for (double h = 6.0; h <= 19L; h += 0.25)
        {
            var sun = _cycle.SunDirection(_cycle.SecondsForLocalHour(up, Game.WorldTime, h));
            double e = System.Math.Asin(D.Clamp((double)sun.Dot(up), -1.0, 1.0));
            if (e < 0.1)
            {
                continue;
            }
            double behind = -_flat(up, sun).Dot(look);
            double s = ((-System.Math.Abs((e - high))) / 0.25) + 0.9 * System.Math.Min(behind, 0.7);
            if (eye is not null)
            {
                s -= cloudWeight * _cloudy(eye, h);
            }
            if (clouds is not null)
            {
                s -= 4L * clouds(h);
            }
            if (s > best)
            {
                best = s;
                at = h;
            }
        }
        return at;
    }

    /// <summary>[eye], como mínimo 0,45 u sobre el suelo.</summary>
    public Vector3 _dry(Vector3 eye)
    {
        var up = eye.Normalized();
        return up * System.Math.Max(eye.Length, _ground(up) + 0.45);
    }

    /// <summary>
    /// Cuánta nube baja hay a las [h] entre [eye] y el titán (0–1): las
    /// nubes van a la altura de su lomo y lo tapaban.
    /// </summary>
    public double _cloudy(Vector3 eye, double h)
    {
        var f = Game.CloudField;
        if (f is null)
        {
            return 0.0;
        }
        double time = _cycle.SecondsForLocalHour(eye.Normalized(), Game.WorldTime, h);
        var w = _titan;
        var k = _kind;
        double tall = k.Height;
        long hit = 0;
        long n = 0;
        foreach (double z in DartList<double>.Of(new double[] { -0.8, 0.0, 0.8, 1.6 }))
        {
            foreach (double y in DartList<double>.Of(new double[] { 0.0, 0.3, 0.6, 0.9 }))
            {
                var to = w.Center + (w.Forward * (z * k.ShellL * k.Scale)) + (w.Up * (y * tall));
                n++;
                for (double u = 0.1; u < 0.95; u += 0.04)
                {
                    if (f.Density(eye + ((to - eye) * u), time) > 0.08)
                    {
                        hit++;
                        break;
                    }
                }
            }
        }
        // La cabeza, tapada, arruina la toma: cuenta aparte.
        var d = k.Dims;
        var head = ColossusPose.Of(w).ToWorld(Vector3.Create(0.0, d.NeckBaseY + d.Neck * System.Math.Sin(d.NeckPitch), d.NeckBaseZ + d.Neck * System.Math.Cos(d.NeckPitch) + d.Head * 0.5) * k.Scale);
        double hidden = 0.0;
        foreach (double side in DartList<double>.Unmodifiable(new double[] { -30.0, 0.0, 30.0 }))
        {
            var to = head + (w.Up * (side * 0.6)) + (w.Forward * side);
            for (double u = 0.1; u < 1.02; u += 0.03)
            {
                if (f.Density(eye + ((to - eye) * u), time) > 0.05)
                {
                    hidden += 0.34;
                    break;
                }
            }
        }
        return ((double)hit / n) + hidden;
    }

    /// <summary>
    /// Cuánta nube hay a las [h] por donde pasa el ave junto a la cabeza y en
    /// los 260 u que la cámara ve delante (0–1).
    /// </summary>
    public double _cloudyAhead(double h)
    {
        var f = Game.CloudField;
        if (f is null)
        {
            return 0.0;
        }
        var w = _titan;
        var k = _kind;
        var d = k.Dims;
        double s = k.Scale;
        double time = _cycle.SecondsForLocalHour(w.Center.Normalized(), Game.WorldTime, h);
        var pose = ColossusPose.Of(w);
        double headZ = (d.NeckBaseZ + d.Neck * System.Math.Cos(d.NeckPitch) + d.Head * 0.5) * s;
        double headY = (d.NeckBaseY + d.Neck * System.Math.Sin(d.NeckPitch)) * s;
        long hit = 0;
        long n = 0;
        for (double z = -100.0; z <= 320L; z += 30L)
        {
            for (double x = 0.0; x <= 160L; x += 32L)
            {
                foreach (double y in DartList<double>.Unmodifiable(new double[] { -50.0, -25.0, 0.0, 25.0 }))
                {
                    n++;
                    var p = pose.ToWorld(Vector3.Create(x, headY + y, headZ + z));
                    if (f.Density(p, time) > 0.08)
                    {
                        hit++;
                    }
                }
            }
        }
        return (double)hit / n;
    }

    public double _foot(Vector3 c)
    {
        return _ground(c.Normalized());
    }

    /// <summary>El suelo o el agua, lo que esté más alto.</summary>
    public double _ground(Vector3 up)
    {
        return System.Math.Max(Game.FlightWorld.SurfaceRadius(up), _sea);
    }

    public static Vector3 _across(Vector3 at, Vector3 dir)
    {
        var o29_ = at.Normalized().Cross(dir);
        o29_.Normalize();
        return o29_;
    }

    public static double _smooth(double k)
    {
        double x = D.Clamp((double)k, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }

    public static Vector3 _flat(Vector3 up, Vector3 v)
    {
        var o30_ = (v - (up * v.Dot(up)));
        o30_.Normalize();
        return o30_;
    }
}
