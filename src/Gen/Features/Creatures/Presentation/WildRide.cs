// Traducido de features/creatures/presentation/wild_ride.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La doma ganada (`doma_ganada.md`): la salvaje te lleva a donde quiere y
/// tú aguantas encima. La criatura pasa a ser «la montada» mientras dura:
/// la misma silla, física y cámara que cualquier montura.
/// </summary>
public partial class WildRide
{
    /// <summary>Solo fotos viejas: con 3 corazones y H ya es tuya, sin prueba.</summary>
    public static bool Off = false;
    public const string _slipped = "Se te resbalan las manos: con mejores riendas la aguantas";
    public readonly CreatureController _c;
    public WildRun _run;
    public CreatureControllerLive _pal;
    public bool _bird = false;
    public Vector3 _was;
    public BuckPhase _phase = BuckPhase.Rest;
    public object _guest;
    /// <summary>Los tirones que ya se explicaron.</summary>
    public readonly DartSet<Buck> _taught = new DartSet<Buck>();
    /// <summary>Las riendas que llevas (0–3) y las que pide la de ahora.</summary>
    public long _have = 0;
    /// <summary>Lo más alto que sube esta (u), sin contar las nubes.</summary>
    public double _top = 25.0;
    public ReinsView _reins;
    public bool _letGo = false;

    public struct CtorPrivate { }
    public WildRide(CtorPrivate _, CreatureController _c)
    {
        this._c = _c;
    }

    /// <summary>Aguantando ahora (o subiendo al ave).</summary>
    public bool On
    {
        get => (_pal is not null) || _bird;
    }

    /// <summary>La clave de la salvaje montada (null: ninguna, o el ave).</summary>
    public string Key
    {
        get => (_pal is { } t1_ ? t1_.Key : default(string));
    }

    /// <summary>Para las fotos: cómo va.</summary>
    public HoldOn Hold
    {
        get => (_run is { } t2_ ? t2_.Hold : default(HoldOn));
    }

    public WildRun Run
    {
        get => _run;
    }

    /// <summary>Cómo vuela cada linaje en su prueba (`progreso_doma.md` §7).</summary>
    public static (double Difficulty, BuckStyle Style, double Top) FlightOf(BirdLineage l)
    {
        return (((double Difficulty, BuckStyle Style, double Top))(l switch
        {
            var c3_ when c3_ == BirdLineage.Hamsa => (Difficulty: 0.2, Style: new BuckStyle(stops: 0.12), Top: 7.0),
            var c4_ when c4_ == BirdLineage.Phoenix => (Difficulty: 0.35, Style: new BuckStyle(pull: 1.4, rest: 1.3), Top: 25.0),
            var c5_ when c5_ == BirdLineage.Adarna => (Difficulty: 0.45, Style: new BuckStyle(pull: 0.65, rest: 0.6), Top: 20.0),
            var c6_ when c6_ == BirdLineage.Garuda => (Difficulty: 0.6, Style: new BuckStyle(stops: 0.5), Top: 35.0),
        }));
    }

    public long _missing(long need)
    {
        _have = Reins.Best(_c.Carried ?? (System.Func<string, long>)((string _1) => 0));
        return Reins.Missing(_have, need);
    }

    /// <summary>
    /// Se gana montándola: con 3 corazones, adulta y montable. La vencida
    /// no: ya te la ganaste (§1).
    /// </summary>
    public bool _wants(CreatureControllerLive l)
    {
        return (!Off) && l.Trust.Ready && (!_c._subdued(l)) && (!On) && (!_c._riding) && (!_c.Game.BirdBusy) && (l.Drive is null) && l.Genome.Rideable && (l.Genome.Species.Mount != MountKind.Air) && (MountTuning.ForGenome(l.Genome) is not null);
    }

    public IEnumerable<InteractOffer> _offers()
    {
        if (On || _c._riding || _c.Game.LocalState.Mounted)
        {
            yield break;
        }
        var me = _c.Game.LocalState.Rider.Position;
        foreach (var l in _c._live.Values)
        {
            if (l.Leaving || l.Fade < 0.5 || (!_wants(l)))
            {
                continue;
            }
            var sp = l.Body.Spine;
            var (i, gap) = MountPickup.NearestLink(sp.Pos, sp.Radii, me);
            if (gap > TrustRules.BondReach)
            {
                continue;
            }
            yield return new InteractOffer(key: $"súbete:{l.Key}", point: Vector3.Create(sp.Pos[i * 3], sp.Pos[i * 3 + 1], sp.Pos[i * 3 + 2]), radius: sp.Radii[i], reach: TrustRules.BondReach, label: "E  Súbete", name: l.Genome.Species.Name, act: () =>
            {
                _start(l);
                return true;
            });
        }
    }

    public void _start(CreatureControllerLive l)
    {
        if (!_wants(l))
        {
            return;
        }
        // Una sola afuera: la que tenías se guarda.
        _c._retireCompanion();
        _c.Party.OutIndex = null;
        _c._live.Remove(l.Key);
        _pal = l;
        _guest = l.Net;
        var o7_ = l;
        o7_.Net = null;
        o7_.PetUntil = 0.0;
        o7_.BackOffUntil = 0.0;
        o7_.Body.SurfaceSwim = true;
        _c._companion = l;
        _c._mount(l);
        _begin(new HoldOn(seed: l.Genome.Seed, difficulty: HoldOn.DifficultyOf(size: l.Genome.Size, picky: TameDiet.IsRare(l.Genome.Species), flies: MountTuning.Flies(l.Genome.Species)), missing: _missing(Reins.Needed(l.Genome.Species))), swims: l.Genome.Species.Mount == MountKind.Water, takeOffAt: MountTuning.Flies(l.Genome.Species) ? (double?)(0.4) : (double?)(null), seed: l.Genome.Seed);
    }

    /// <summary>El ave del inicio, ya con sus bayas (§5).</summary>
    public void StartBird()
    {
        if (On || _c._riding || (!_c.Game.TryWildBird()))
        {
            return;
        }
        if (_c._companion is not null)
        {
            _c._retireCompanion();
            _c.Party.OutIndex = null;
        }
        _bird = true;
        var genome = _c.Game.LocalState.Bird.Genome;
        long seed = genome.Seed;
        (double Difficulty, BuckStyle Style, double Top) f = FlightOf(genome.Lineage);
        _begin(new HoldOn(seed: seed, difficulty: f.Difficulty, style: f.Style, missing: _missing(Reins.ForBird)), top: f.Top, takeOffAt: 0.0, seed: seed);
    }

    public void _begin(HoldOn hold, long seed, bool swims = false, double? takeOffAt = default, double top = 25.0)
    {
        var r = _c.Game.LocalState.Rider;
        var up = r.Position.Normalized();
        var f = r.Forward - (up * r.Forward.Dot(up));
        _run = new WildRun(hold: hold, position: r.Position, forward: (f.Length2 < 1e-8) ? r.Forward : (D.Also(f, o8_ => { o8_.Normalize(); })), swims: swims, takeOffAt: takeOffAt, top: top, seed: seed);
        _top = top;
        _was = null;
        _phase = BuckPhase.Rest;
        var o9_ = _c.Game;
        o9_.WildHelm = _helm;
        o9_.WildGrip = 1.0;
        _c._say("¡Aguanta!", detail: "Mira hacia dónde tira e inclínate con ella · E te suelta");
    }

    public FlightInput _helm(FlightInput input, double dt)
    {
        var run = _run;
        var game = _c.Game;
        if (run is null)
        {
            return input;
        }
        var s = game.LocalState;
        // Subiendo al lomo todavía.
        if (_bird && (!s.Mounted))
        {
            return new FlightInput(walk: new Vector3(default(Vector3.CtorZero)));
        }
        var a = s.Active;
        var w = game.FlightWorld;
        var up = a.Position.Normalized();
        var now = a.Forward - (up * a.Forward.Dot(up));
        if (now.Length2 > 1e-8)
        {
            now.Normalize();
            // La vista gira con ella (§3): la izquierda siempre es la izquierda.
            var was = _was;
            if (was is not null)
            {
                game.TurnView(System.Math.Atan2(up.Cross(was).Dot(now), was.Dot(now)));
            }
            _was = now;
        }
        var kind = (_pal is { } t10_ ? t10_.Genome.Species.Mount : default(MountKind));
        double r0 = w.SurfaceRadius(up);
        bool free(Vector3 h)
        {
            var d = (a.Position + (h * WildRun.Ahead)).Normalized();
            bool wet = w.IsWater(d);
            if (kind == MountKind.Water)
            {
                return wet;
            }
            if ((kind == MountKind.Amphibious) && wet)
            {
                return true;
            }
            return (!wet) && System.Math.Abs((w.SurfaceRadius(d) - r0)) < WildRun.Ahead;
        }
        // Bajo las nubes siempre que el suelo lo deje.
        var clouds = game.CloudField;
        if (clouds is not null)
        {
            run.Top = System.Math.Min(_top, System.Math.Max(5.0, clouds.InnerRadius - 8L - r0));
        }
        var @out = run.Step(dt, input, position: a.Position, forward: a.Forward, free: free, altitude: a.Position.Length - r0, airborne: a.Mode == MotionMode.Airborne, aloft: a.IsFalling);
        game.WildGrip = run.Hold.Grip;
        game.WildSlipping = run.Hold.Slipping;
        return @out;
    }

    /// <summary>Cada cuadro: avisa los tirones y termina la prueba.</summary>
    public void _frame()
    {
        var run = _run;
        if ((!On) || (run is null))
        {
            return;
        }
        var s = _c.Game.LocalState;
        // Algo te bajó (te quedaste sin vida, cambió el mundo).
        if (_bird ? !(s.Mounted || s.Mounting) : !_c._riding)
        {
            _finish(tamed: false, quiet: true);
            return;
        }
        var h = run.Hold;
        if (_pal is { } t11_) t11_.Trust.Value = TrustRules.TameAt + (100L - TrustRules.TameAt) * h.Calm;
        var pal = _pal;
        if ((pal is not null) && pal.Pulse.Update(pal.Trust.Hearts, _c._clock))
        {
            GameSounds.Play(new SfxEvent(SfxKind.HeartUp));
        }
        if (h.Phase != _phase)
        {
            _phase = h.Phase;
            var b = h.Buck;
            if ((_phase == BuckPhase.Tell) && (b is not null) && (_taught.Add(b) || _c.Game.CloudInside > 0.05))
            {
                _c._say(((string)(b switch
                {
                    var c12_ when c12_ == Buck.Left => "Dobla a la izquierda: inclínate con A",
                    var c13_ when c13_ == Buck.Right => "Dobla a la derecha: inclínate con D",
                    var c14_ when c14_ == Buck.Stop && run.Swims => "Se hunde: échate atrás con S",
                    var c15_ when c15_ == Buck.Stop && (s.Active.Mode == MotionMode.Airborne) => "Pica: échate atrás con S",
                    var c16_ when c16_ == Buck.Stop => "Frena y corcovea: échate atrás con S",
                })));
            }
            if (_phase == BuckPhase.Pull)
            {
                GameSounds.Combat(SfxKind.Whoosh, gain: 1.0);
            }
        }
        if (h.Result == HoldResult.Tamed)
        {
            _finish(tamed: true);
        }
        else if (run.Thrown)
        {
            _finish(tamed: false, thrown: !_letGo);
        }
    }

    /// <summary>
    /// La mano [i] (0 izquierda, 1 derecha). En primera persona no se ven
    /// montado: las riendas entran por abajo de la vista, por encima del
    /// cuello, como si las sostuvieras.
    /// </summary>
    public Vector3 _reinHand(long i)
    {
        var game = _c.Game;
        if (game.FirstPersonAmount > 0.5)
        {
            var m = game.CameraNode.GlobalTransform;
            Vector3 axis(long c)
            {
                var o17_ = Vector3.Create(m[c], m[c + 1], m[c + 2]);
                o17_.Normalize();
                return o17_;
            }
            var up = game.LocalState.Rider.Position.Normalized();
            var look = axis(8L);
            var right = up.Cross(look);
            right.Normalize();
            return game.CameraPosition + (look * 0.42) - (axis(4L) * 0.27) + (right * ((i == 0) ? -0.13 : 0.13));
        }
        return (_c.HandAt is { } t18_ ? t18_(1 - i) : default(Vector3)) ?? game.LocalState.Rider.Position;
    }

    /// <summary>Las riendas en tus manos, ya dibujado el cuadro.</summary>
    public void DrawReins(double dt)
    {
        var h = (_run is { } t19_ ? t19_.Hold : default(HoldOn));
        if ((!On) || (h is null) || (_have == 0))
        {
            if (_reins is { } t20_) t20_.Hide();
            return;
        }
        var game = _c.Game;
        var l = _pal;
        var up = game.LocalState.Rider.Position.Normalized();
        Vector3 head = default;
        Vector3 fwd = default;
        double wide = default;
        if (l is not null)
        {
            double[] f = l.Shown;
            head = Vector3.Create(f[0], f[1], f[2]);
            fwd = l.Body.Forward;
            wide = l.Body.HeadRadius * 0.9;
        }
        else
        {
            var b = game.LocalState.Bird.Body;
            fwd = b.Forward;
            head = game.BirdHeadTop(up) - (up * 0.12);
            wide = 0.07;
        }
        var side = up.Cross(fwd);
        if (side.Length2 < 1e-9)
        {
            return;
        }
        side.Normalize();
        side.Scale(wide);
        (_reins ??= new ReinsView(game.Scene)).Show(level: _have, hand: _reinHand, eye: game.CameraPosition, head: head, side: side, up: up, taut: (h.Phase == BuckPhase.Pull) ? 1.0 : 0.35);
    }

    /// <summary>
    /// E: soltarte a propósito. En el aire baja primero (§2). False si no
    /// aguantas a ninguna.
    /// </summary>
    public bool LetGo()
    {
        var h = (_run is { } t21_ ? t21_.Hold : default(HoldOn));
        if ((!On) || (h is null))
        {
            return false;
        }
        _letGo = true;
        h.Grip = 0.0;
        return true;
    }

    public void _cancel()
    {
        if (On)
        {
            _finish(tamed: false, quiet: true);
        }
    }

    public void _finish(bool tamed, bool thrown = false, bool quiet = false)
    {
        var game = _c.Game;
        var l = _pal;
        bool bird = _bird;
        // Se te resbalaron por falta de riendas: no fue culpa tuya (§3).
        bool slipped = thrown && ((_run is { } t22_ ? ((long?)t22_.Hold.Missing) : default(long?)) ?? 0) > 0;
        _run = null;
        _pal = null;
        _bird = false;
        _letGo = false;
        game.WildHelm = null;
        game.WildGrip = null;
        game.WildSlipping = false;
        if (bird)
        {
            if (!quiet)
            {
                game.EndWildBird(tamed: tamed, thrown: thrown);
            }
            if (tamed)
            {
                _c._say("¡El ave es tuya!", detail: "Ya vuelas tú · X la llama");
                if (_c.OnBirdTamed is { } t23_) t23_();
            }
            else if (!quiet)
            {
                _c._say(thrown ? "Te tiró" : "Te soltaste", detail: slipped ? _slipped : $"Vuelve a su nido: llévale otras {Ride.TameBerries} bayas");
                if (slipped)
                {
                    if (_c.OnBirdSlip is { } t24_) t24_();
                }
            }
            return;
        }
        if (l is null)
        {
            return;
        }
        if (tamed)
        {
            _keep(l);
            return;
        }
        if (_c._riding)
        {
            _c._dismount();
        }
        if (D.Identical(_c._companion, l))
        {
            _c._companion = null;
        }
        l.Net = (NetTarget)_guest;
        l.Trust.Value = TrustRules.TameAt - (slipped ? (double)(0L) : (double)(Hearts.Each));
        l.Trust.Follow = 0.0;
        l.Brain.State = BrainStateOfCreatureBrain.Flee;
        if (_c._live.ContainsKey(l.Key))
        {
            l.Leaving = true;
            _c._live[$"{l.Key}-se-va"] = l;
        }
        else
        {
            _c._live[l.Key] = l;
        }
        if (quiet)
        {
            return;
        }
        if (thrown)
        {
            game.Tumble();
            GameSounds.Combat(SfxKind.Thump, gain: 1.0);
        }
        _c._say(thrown ? $"{l.Genome.Species.Name} te tiró" : "Te soltaste", detail: slipped ? _slipped : "Dale de comer y prueba otra vez");
    }

    /// <summary>La aguantaste: es tuya y sigues montado.</summary>
    public void _keep(CreatureControllerLive l)
    {
        var c = _c;
        var s = l.Genome.Species;
        long? milestone = c.Codex.MarkBonded(s.Number);
        var mine = new Companion(genome: l.Genome, name: s.Name, bond: BondRules.Start);
        c.Party.Add(mine);
        c._tamed.Add(l.Key);
        l.Trust.Follow = 0.0;
        long i = c.Party.Party.IndexOf(mine);
        if (i >= 0)
        {
            if (!c.Party.Choose(i, c._terrainAt(l.Body.Center)))
            {
                c.Party.OutIndex = i;
            }
        }
        else
        {
            // Sin lugar en el grupo: se va al establo.
            c._dismount();
            c._magicOf(l, absorb: true);
            c._retireCompanion();
        }
        c._saveNow();
        c._say($"¡{s.Name} es tuya!", detail: (milestone is not null) ? $"¡{milestone.Value} especies vinculadas en el Códice!" : (i >= 0) ? "Ahora la llevas tú · E baja · V la guarda" : "Tu grupo está lleno: te espera en el establo");
        c.ResearchTask(s.Number, CodexTask.Bond);
    }

    /// <summary>Hacia dónde gira la cabeza al avisar y al tirar (§2).</summary>
    public Vector3 _gaze(Vector3 fwd, Vector3 up)
    {
        return ((Vector3)((_run is { } t28_ ? t28_.Hold.Buck : default(Buck)) switch
        {
            var c25_ when c25_ == Buck.Left => up.Cross(fwd) * (-6.0),
            var c26_ when c26_ == Buck.Right => up.Cross(fwd) * 6.0,
            var c27_ when c27_ == Buck.Stop => up * (-4.0),
            null => new Vector3(default(Vector3.CtorZero)),
        }));
    }

    /// <summary>Cuánto se inclina el viajero con tus teclas (rad).</summary>
    public double _lean
    {
        get => 0.4 * ((_run is { } t29_ ? ((double?)t29_.Lean) : default(double?)) ?? 0L);
    }

    /// <summary>Los corazones del ave del inicio mientras se calma.</summary>
    public (Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which)? _birdHearts()
    {
        var h = (_run is { } t30_ ? t30_.Hold : default(HoldOn));
        if ((!_bird) || (h is null))
        {
            return null;
        }
        var b = _c.Game.LocalState.Bird.Body;
        double v = TrustRules.TameAt + (100L - TrustRules.TameAt) * h.Calm;
        return (At: b.Position + (b.Up * 1.1) + (b.Forward * 0.8), Far: 0.0, Hearts: Hearts.Of(v), Hint: (string)(null), Loved: 0.0, Progress: Hearts.Progress(v), Pulse: 0.0, Ride: (string)(null), Which: -1L);
    }
}
