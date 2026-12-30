// Traducido de features/loop/presentation/loop_controller.dart.
#nullable disable
namespace Worldloom.Features.Loop.Presentation;


/// <summary>
/// Plumas de luz, nivel de vuelo y santuarios dormidos
/// (`coop_loop.md` §2, §4, §5). Se engancha al juego como las carreras.
/// </summary>
public partial class LoopController
{
    /// <summary>Hasta dónde del santuario se puede largar su carrera.</summary>
    public const double RaceReach = 120.0;
    public const double _fadeTime = 0.6;
    public static readonly PhysicallyBasedMaterial _stoneMat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(0.78, 0.76, 0.72, 1.0);
        o1_.RoughnessFactor = 0.9;
    });
    public static readonly PhysicallyBasedMaterial _lampOff = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(0.7, 0.85, 1.0, 1.0);
        o2_.EmissiveFactor = Vector4.Create(0.35, 0.55, 0.8, 1.0);
        o2_.RoughnessFactor = 0.8;
    });
    public static readonly PhysicallyBasedMaterial _lampOn = D.Also(new PhysicallyBasedMaterial(), o3_ =>
    {
        o3_.BaseColorFactor = Vector4.Create(1.0, 0.8, 0.4, 1.0);
        o3_.EmissiveFactor = Vector4.Create(1.0, 0.7, 0.25, 1.0);
        o3_.RoughnessFactor = 0.5;
    });
    public static Geometry _pillar;
    public static readonly PhysicallyBasedMaterial _ringMat = D.Also(new PhysicallyBasedMaterial(), o4_ =>
    {
        o4_.VertexColorWeight = 1.0;
        o4_.RoughnessFactor = 0.95;
    });
    public static readonly DartList<Geometry> _ringGeometry = D.Build(new DartList<Geometry>(), l5_ =>
    {
        foreach (var m in DartList<MeshArrays>.Of(new MeshArrays[]
        {
            ShrineRingMesh.Build(ShrineRings.Outer, ShrineRings.OuterBlocks, ShrineRings.OuterThick, 3L),
            ShrineRingMesh.Build(ShrineRings.Inner, ShrineRings.InnerBlocks, ShrineRings.InnerThick, 8L),
        }))
        {
            l5_.Add(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), retainCpuData: false));
        }
    });
    /// <summary>Hasta dónde se dibuja el santuario entero (más lejos, solo la luz).</summary>
    public const double DetailRange = 500.0;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly RaceController Race;
    public readonly ProgressStore _store;
    /// <summary>Contador de plumas y avisos (null: escondido).</summary>
    public readonly ValueNotifier<(string Detail, bool LevelUp, string Line)?> Hud = new ValueNotifier<(string Detail, bool LevelUp, string Line)?>(null);
    public double _hudUntil = 0.0;
    public readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o6_ => { o6_.Start(); });
    public long? _seed;
    public ShrineField _shrines;
    public PlanetProgress _progress = new PlanetProgress();
    /// <summary>
    /// Si tienes alguna criatura que vuela o planea (`fauna_por_planeta.md`
    /// §5). Sin ella, la brisa se guarda para cuando la tengas.
    /// </summary>
    public System.Func<bool> HasFlyer = () => true;
    public Vector3 _last;
    public double _shrineScanAt = -1.0;
    public readonly DartMap<Node, (bool Grow, bool Remove, double Start)> _fades = new DartMap<Node, (bool Grow, bool Remove, double Start)>();
    // ── Santuarios ─────────────────────────────────────────────────────
    public readonly DartMap<long, ShrineView> _shrineViews = new DartMap<long, ShrineView>();
    public PreprocessedMaterial _beamDormant;
    public PreprocessedMaterial _beamAwake;
    /// <summary>Los aros dorados de las pistas cercanas, por id de sitio.</summary>
    public readonly DartMap<long, (ShrineGate Gate, Node Node)> _trackGates = new DartMap<long, (ShrineGate Gate, Node Node)>();
    /// <summary>Arcos que ya largaron (se rearman al alejarte).</summary>
    public readonly DartSet<long> _trackUsed = new DartSet<long>();
    /// <summary>La salida que pidió el arco recién cruzado (la lee [_raceStart]).</summary>
    public (Vector3 At, Vector3 Forward)? _gateStart;
    public double _trackScanAt = -1.0;
    public double _shrineStepAt = 0.0;
    /// <summary>Santuarios cuyo rayo ya largó (se rearman al alejarte).</summary>
    public readonly DartSet<long> _gateUsed = new DartSet<long>();

    public LoopController(WorldGame game, CoopController coop, RaceController race = null, ProgressStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Race = race;
        this._store = store ?? new ProgressStore();
        var o7_ = Game;
        o7_.OnLoopFrame = _frame;
        o7_.LoopTags = _tags;
        // Las carreras salen de los santuarios despiertos (`coop_loop.md` §3.1).
        var o8_ = Race;
        if (o8_ != null)
        {
            o8_.StartPoint = _raceStart;
            o8_.OnNoStart = () =>
            {
                _say("Las carreras salen de los santuarios y de las pistas", detail: ("Despierta un santuario y cruza volando su " + "rayo dorado"));
            };
        }
        // Las carreras ya escuchan los eventos de la sala: se encadena.
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (previous is { } t9_) t9_(from, data);
            }
        };
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/beam.fmat").Then((PreprocessedMaterial m) => _beamDormant = m);
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/beam.fmat").Then((PreprocessedMaterial m) =>
        {
            m.Parameters.SetVec4("tint", Vector4.Create(1.0, 0.82, 0.35, 0.45));
            _beamAwake = m;
        });
    }

    public double _now
    {
        get => _clock.ElapsedMicroseconds / 1e6;
    }

    public FlightProgress Flight
    {
        get => new FlightProgress(_progress.Total);
    }

    /// <summary>Plumas juntadas y santuarios despiertos en este mundo (`guia.md`).</summary>
    public long FeatherCount
    {
        get => _progress.Feathers.Length;
    }

    public long ShrineCount
    {
        get => _progress.Shrines.Length;
    }

    /// <summary>Los pies de los santuarios que despertaste (`mapa_y_marcas.md` §5.3).</summary>
    public DartList<Vector3> AwakeShrines()
    {
        return D.Build(new DartList<Vector3>(), l10_ =>
        {
            foreach (long id in _progress.Shrines)
            {
                if ((_shrines is { } t13_ && t13_.ById(id) is { } t12_ ? t12_.Position : default(Vector3)) is { } t11_) l10_.Add(t11_);
            }
        });
    }

    /// <summary>Los hilos que ya tienes (`santuarios_y_mazmorras.md` §3).</summary>
    public ThreadPowers Powers
    {
        get => new ThreadPowers(ShrineCount);
    }

    public ShrineField _shrineField(long seed)
    {
        var world = Game.FlightWorld;
        return HomeShrineLib.ShrineFieldOf(world.Sampler);
    }

    /// <summary>
    /// El santuario más cercano a [p] en un mundo recién hecho, para el
    /// viajero que aparece (`guia.md` §2): se llama al cargar el planeta,
    /// antes de que este controlador lo conozca.
    /// </summary>
    public Vector3 FirstShrine(Vector3 p)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return null;
        }
        Vector3 best = default;
        foreach (var s in _shrineField(seed.Value).Near(p, 3000.0))
        {
            if ((best is null) || s.Position.DistanceTo(p) < best.DistanceTo(p))
            {
                best = s.Position;
            }
        }
        return best;
    }

    public void Dispose()
    {
        var o14_ = Race;
        if (o14_ != null)
        {
            o14_.StartPoint = null;
            o14_.OnNoStart = null;
        }
        var o15_ = Game;
        o15_.OnLoopFrame = null;
        o15_.LoopTags = null;
        o15_.BoostScale = 1.0;
        o15_.TopSpeedScale = 1.0;
        Hud.Dispose();
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _loadPlanet(seed.Value);
        }
        double now = _now;
        var body = Game.LocalState.Active;
        var pos = body.Position.Clone();
        if (now >= _shrineScanAt)
        {
            _shrineScanAt = now + 1.0;
            _scanShrines(pos);
        }
        // Los arcos de vuelo de las pistas, en pausa con las carreras (dueño
        // 2026-12-11).
        if (!Paused.Races)
        {
            if (now >= _trackScanAt)
            {
                _trackScanAt = now + 1.0;
                _scanTrackGates(pos, now);
            }
            _stepTrackGates(pos);
        }
        _stepShrines(pos, now);
        _stepFades(now);
        if (((((string Detail, bool LevelUp, string Line)?)(object)Hud.Value) is not null) && now > _hudUntil)
        {
            Hud.Value = null;
        }
        _last = pos;
    }

    public void _loadPlanet(long seed)
    {
        foreach (var e in _shrineViews.Entries)
        {
            Game.Scene.Remove(((ShrineView)(object)e.Value).Root);
            Game.FlightWorld.Obstacles.Remove(("santuario", D.L(e.Key)));
            Game.FlightWorld.Floors.Remove(("santuario", D.L(e.Key)));
        }
        _shrineViews.Clear();
        foreach ((ShrineGate Gate, Node Node) g in _trackGates.Values)
        {
            Game.Scene.Remove(g.Node);
        }
        _trackGates.Clear();
        _trackUsed.Clear();
        _seed = seed;
        _shrines = _shrineField(seed);
        _progress = _store.Load(seed);
        _applyLevel();
        _healthBonus();
        _last = null;
    }

    /// <summary>La vida de más de los santuarios que siguen a los hilos (§3.3).</summary>
    public void _healthBonus()
    {
        Game.Health.Bonus = Powers.BonusLife;
    }

    public void _applyLevel()
    {
        var f = Flight;
        var o16_ = Game;
        o16_.BoostScale = f.BoostScale;
        o16_.TopSpeedScale = f.TopSpeedScale;
    }

    public void _say(string line, string detail = null, bool levelUp = false)
    {
        Hud.Value = (Detail: detail, LevelUp: levelUp, Line: line);
        _hudUntil = _now + (levelUp ? 9L : 3L);
    }

    // ── Santuarios ─────────────────────────────────────────────────────
    public void _scanShrines(Vector3 pos)
    {
        var @field = _shrines;
        if (@field is null)
        {
            return;
        }
        var want = D.Build(new DartMap<long, Shrine>(), l17_ =>
        {
            foreach (var s in @field.Near(pos, 2500.0))
            {
                l17_[s.Id] = s;
            }
        });
        foreach (long id in _shrineViews.Keys.ToList())
        {
            if (!want.ContainsKey(id))
            {
                _fadeOut(_shrineViews.Remove(id).Root, remove: true);
                Game.FlightWorld.Obstacles.Remove(("santuario", id));
                Game.FlightWorld.Floors.Remove(("santuario", id));
            }
        }
        foreach (var s in want.Values)
        {
            if (_shrineViews.ContainsKey(s.Id))
            {
                continue;
            }
            var view = _buildShrine(s);
            if (view is null)
            {
                continue;
            }
            _shrineViews[s.Id] = view;
            Game.FlightWorld.Obstacles.Put(("santuario", s.Id), _solids(s));
            Game.Scene.Add(view.Root);
            _fadeIn(view.Root);
        }
    }

    public ShrineView _buildShrine(Shrine s)
    {
        var dormant = _beamDormant;
        var awake = _beamAwake;
        if ((dormant is null) || (awake is null))
        {
            return null;
        }
        var up = s.Position.Normalized();
        var root = new Node(name: "santuario");
        root.Position = s.Position;
        root.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        // Lo de cerca (pedestal, columnas, aros) va en [detail]: de lejos
        // solo se dibuja la columna de luz (cada nodo cuesta en 4 pases).
        var detail = new Node(name: "santuario-detalle");
        root.Add(detail);
        // Pedestal de piedra con un anillo de columnas bajas.
        detail.Add(D.Also(new Node(mesh: new Mesh(new CylinderGeometry(bottomRadius: 3.2, topRadius: 2.6, height: 1.2, radialSegments: 8L), _stoneMat)), o18_ => { o18_.Position = Vector3.Create(0.0, 0.3, 0.0); }));
        for (long k = 0; k < 6; k++)
        {
            double a = ((double)k / 6) * 2L * System.Math.PI;
            detail.Add(D.Also(new Node(mesh: new Mesh((_pillar ??= new CuboidGeometry(Vector3.Create(0.45, 2.4, 0.45))), _stoneMat)), o19_ =>
            {
                o19_.Position = Vector3.Create(System.Math.Cos(a) * 2.6, 1.9, System.Math.Sin(a) * 2.6);
            }));
        }
        var beamDormant = new Node(mesh: new Mesh(new CylinderGeometry(bottomRadius: 1.4, topRadius: 1.4, height: 1.0, radialSegments: 16L, bottomCap: false, topCap: false), dormant));
        beamDormant.ShadowCastingMode = ShadowCastingMode.Off;
        beamDormant.Position = Vector3.Create(0.0, 45.0, 0.0);
        beamDormant.Scale = Vector3.Create(1.0, 90.0, 1.0);
        var beamAwake = new Node(mesh: new Mesh(new CylinderGeometry(bottomRadius: 2.0, topRadius: 2.0, height: 1.0, radialSegments: 16L, bottomCap: false, topCap: false), awake));
        beamAwake.ShadowCastingMode = ShadowCastingMode.Off;
        beamAwake.Position = Vector3.Create(0.0, 70.0, 0.0);
        beamAwake.Scale = Vector3.Create(1.0, 140.0, 1.0);
        root.Add(beamDormant);
        root.Add(beamAwake);
        // Los anillos de piedra: la silueta que se ve de lejos (fuera de
        // [detail]). Dos mallas por santuario, armadas una vez.
        var hang = new Node(name: "santuario-anillos");
        hang.Position = Vector3.Create(0.0, ShrineRings.Height, 0.0);
        var rings = D.Build(new DartList<Node>(), l20_ =>
        {
            foreach (var g in _ringGeometry)
            {
                l20_.Add(new Node(mesh: new Mesh(g, _ringMat)));
            }
        });
        rings.ForEach(hang.Add);
        root.Add(hang);
        var view = new ShrineView(s, root, beamDormant, beamAwake);
        view.Rings = rings;
        view.Calm = _progress.Shrines.Contains(s.Id) ? 1.0 : 0.0;
        view.Detail = detail;
        view.SetAwake(_progress.Shrines.Contains(s.Id));
        return view;
    }

    /// <summary>
    /// Dormidos giran cruzados y despacio; al despertar se acuestan y giran
    /// juntos.
    /// </summary>
    public void _turnRings(ShrineView v, double dt)
    {
        if (v.Rings.IsEmpty)
        {
            return;
        }
        bool awake = _progress.Shrines.Contains(v.Shrine.Id);
        v.Calm += ((awake ? 1.0 : 0.0) - v.Calm) * (1L - System.Math.Exp((-1.1) * dt));
        double spin = ShrineRings.Spin + (ShrineRings.AwakeSpin - ShrineRings.Spin) * v.Calm;
        v.Angle += spin * dt;
        var (y, x, z) = (Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 1.0));
        Quaternion q(Vector3 a, double r)
        {
            return Quaternion.AxisAngle(a, r);
        }
        double lean = 1L - v.Calm * 0.94;
        // El eje inclinado da la vuelta despacio y el anillo gira sobre él.
        v.Rings[0].Rotation = q(y, v.Angle * 0.6) * q(x, ShrineRings.OuterTilt * lean) * q(y, v.Angle);
        v.Rings[1].Rotation = q(y, (-v.Angle) * 0.8) * q(z, ShrineRings.InnerTilt * lean) * q(y, (-v.Angle) * 1.7);
        if (v.Rings[0].Parent is { } t21_) t21_.Position = Vector3.Create(0.0, ShrineRings.Height + 0.5 * System.Math.Sin(v.Angle * 3L), 0.0);
    }

    /// <summary>
    /// Lo sólido del santuario (`scenery_obstacles.dart`): el costado del
    /// pedestal (elipsoide achatado **más bajo que el piso**: no empuja a
    /// quien está arriba, `coop_loop.md` §4.2) y sus 6 columnas. Arriba, el
    /// piso firme lo da [ShrinePedestal.floorAt].
    /// </summary>
    public static float[] _solids(Shrine s)
    {
        var up = s.Position.Normalized();
        DartList<double> @out = new DartList<double>();
        new Obstacle(s.Position, up, ShrinePedestal.SideRadius, squash: ShrinePedestal.SideTop / ShrinePedestal.SideRadius).WriteTo(@out);
        for (long k = 0; k < 6; k++)
        {
            double a = ((double)k / 6) * 2L * System.Math.PI;
            var local = Vector3.Create(System.Math.Cos(a) * 2.6, 1.9, System.Math.Sin(a) * 2.6);
            new Obstacle(s.Position + ShrineFrame.ToWorld(local, up), up, 0.35, halfLength: 1.0).WriteTo(@out);
        }
        return DartTyped.Float32ListFromList(@out);
    }

    public void _stepShrines(Vector3 pos, double now)
    {
        double last = _shrineStepAt;
        _shrineStepAt = now;
        _stepShrineViews(pos, now, last);
    }

    public void _stepShrineViews(Vector3 pos, double now, double last)
    {
        var camera = Game.CameraPosition;
        foreach (var m in DartList<PreprocessedMaterial>.Of(new PreprocessedMaterial[] { _beamDormant, _beamAwake }))
        {
            var o22_ = (m is { } t23_ ? t23_.Parameters : default(MaterialParameters));
            if (o22_ != null)
            {
                o22_.SetFloat("time", now);
                o22_.SetVec3("camera", camera);
            }
        }
        foreach (var v in _shrineViews.Values)
        {
            var s = v.Shrine;
            _turnRings(v, D.Clamp((double)(now - last), 0.0, 0.1));
            bool near = s.Position.DistanceToSquared(pos) < DetailRange * DetailRange;
            // Fundido de escala al cruzar el borde (nada aparece de golpe).
            double step = D.Clamp((double)(now - last), 0.0, 0.1) / _fadeTime;
            v.DetailK = D.Clamp((double)(v.DetailK + (near ? step : -step)), 0.0, 1.0);
            double k = v.DetailK * v.DetailK * (3L - 2L * v.DetailK);
            var o24_ = v.Detail;
            if (o24_ != null)
            {
                o24_.Visible = k > 0.01;
                o24_.Scale = Vector3.All(System.Math.Max(k, 0.001));
            }
            // Parado en el pedestal: su piso plano manda (no resbala).
            (string, long) floorKey = ("santuario", s.Id);
            if (near && ShrinePedestal.Above(s, pos))
            {
                Game.FlightWorld.Floors[floorKey] = (Vector3 d) => ShrinePedestal.FloorAt(s, d);
            }
            else
            {
                Game.FlightWorld.Floors.Remove(floorKey);
            }
            if (!near)
            {
                continue;
            }
            if (_progress.Shrines.Contains(s.Id))
            {
                _stepBeamGate(s, pos);
                continue;
            }
            // Llegar lo despierta (`santuarios_y_mazmorras.md` §2.1).
            if (s.Reached(_last ?? pos, pos, Game.FlightWorld.SeaRadius))
            {
                _awaken(s.Id, broadcast: true);
            }
        }
    }

    /// <summary>
    /// Cruzar volando el rayo de un santuario despierto larga su carrera (o
    /// la revancha desde el podio) (`coop_loop.md` §3.1, 2026-12-07).
    /// </summary>
    public void _stepBeamGate(Shrine s, Vector3 pos)
    {
        var r = Race;
        var from = _last;
        if ((r is null) || (from is null))
        {
            return;
        }
        if (_gateUsed.Contains(s.Id))
        {
            if (BeamGate.OffAxis(s.Position, pos) > BeamGate.Rearm)
            {
                _gateUsed.Remove(s.Id);
            }
            return;
        }
        var state = Game.LocalState;
        if ((!state.Mounted) || state.Active.IsGrounded)
        {
            return;
        }
        if (!BeamGate.Crossed(s.Position, from, pos))
        {
            return;
        }
        _gateUsed.Add(s.Id);
        r.StartFromGate();
    }

    public void _save()
    {
        long? seed = _seed;
        if (seed is not null)
        {
            _store.Save(seed.Value, _progress);
        }
    }

    public void _awaken(long id, bool broadcast)
    {
        if (_progress.Shrines.Contains(id))
        {
            return;
        }
        _progress.Shrines.Add(id);
        _progress.Bonus += 5L;
        _save();
        if (_shrineViews[id] is { } t25_) t25_.SetAwake(true);
        if (broadcast)
        {
            if (Coop.Session is { } t26_) t26_.SendGame(new DartMap<string, object> { { "k", "despierta" }, { "s", id } });
        }
        _applyLevel();
        _healthBonus();
        // Lo que te llevas (`santuarios_y_mazmorras.md` §3.3).
        var r27_ = ThreadPowers.WordsOf(ShrineCount);
        var title = r27_.Title;
        var detail = r27_.Detail;
        _say(title, detail: detail, levelUp: true);
    }

    /// <summary>
    /// La salida del santuario despierto más cercano (a menos de
    /// [raceReach]): 14 u sobre el pedestal, mirando hacia un rumbo que
    /// sale de su semilla. Todos los jugadores arman el mismo circuito.
    /// </summary>
    public (Vector3 At, Vector3 Forward)? _raceStart()
    {
        (Vector3 At, Vector3 Forward)? forced = _gateStart;
        if (forced is not null)
        {
            return forced.Value;
        }
        var pos = Game.LocalState.Active.Position;
        foreach (var v in _shrineViews.Values)
        {
            var s = v.Shrine;
            if (!_progress.Shrines.Contains(s.Id))
            {
                continue;
            }
            if (s.Position.DistanceTo(pos) > RaceReach)
            {
                continue;
            }
            var up = s.Position.Normalized();
            Vector3 @ref = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
            var a = up.Cross(@ref);
            a.Normalize();
            var b = up.Cross(a);
            b.Normalize();
            double angle = (D.Mod((s.Id * 0.6180339887), 1.0)) * 2L * System.Math.PI;
            // En uno de agua el pedestal está en el fondo: se sale del mar.
            Vector3 @base = (s.Kind == ShrineKind.Agua) ? up * System.Math.Max(s.Position.Length, Game.FlightWorld.SeaRadius) : s.Position;
            return (At: @base + (up * 14.0), Forward: (a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle)));
        }
        // Las pistas del atlas (`worldgen.md` §14): su arco de vuelo, si
        // está cerca (N desde ahí).
        foreach ((ShrineGate Gate, Node Node) g in _trackGates.Values)
        {
            if (g.Gate.Center.DistanceTo(pos) <= RaceReach)
            {
                return TrackAirGate.Start(g.Gate);
            }
        }
        return null;
    }

    // ── Marcas en pantalla ─────────────────────────────────────────────
    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var pos = Game.LocalState.Active.Position;
        DartList<(Vector3 At, double Far, string Name)> @out = new DartList<(Vector3 At, double Far, string Name)>();
        // El arco de vuelo más cercano (§3.2).
        ShrineGate gate = default;
        double gateD = DartDouble.Infinity;
        foreach ((ShrineGate Gate, Node Node) g in _trackGates.Values)
        {
            double d = g.Gate.Center.DistanceTo(pos);
            if (d < gateD)
            {
                gateD = d;
                gate = g.Gate;
            }
        }
        if ((gate is not null) && gateD < 900L)
        {
            @out.Add((At: gate.Center + (gate.Center.Normalized() * (gate.Radius + 2L)), Far: 0.0, Name: (gateD < 200L) ? "Arco de vuelo · crúzalo volando en tu ave: carrera" : $"Arco de vuelo · {D.Round(gateD)} u"));
        }
        return @out;
    }

    /// <summary>
    /// Cada 1 s: aparecen con fundido los arcos de las pistas a ≤
    /// [TrackAirGate.showRange] u y se van los que quedaron lejos.
    /// </summary>
    public void _scanTrackGates(Vector3 pos, double now)
    {
        var atlas = (Game.Config is { } t28_ ? t28_.Atlas : default(WorldAtlas));
        if (atlas is null)
        {
            return;
        }
        var sites = atlas.SitesNear(pos.Normalized(), TrackAirGate.ShowRange, kinds: DartSet<SiteKind>.Of(new SiteKind[] { SiteKind.Track }));
        var seen = new DartSet<long>();
        foreach (var site in sites)
        {
            seen.Add(site.Id);
            if (_trackGates.ContainsKey(site.Id))
            {
                continue;
            }
            var gate = TrackAirGate.Of(site, Game.FlightWorld.SurfaceRadius);
            var node = _trackGateNode(gate);
            Game.Scene.Add(node);
            node.Scale = Vector3.All(0.001);
            _fades[node] = (Grow: true, Remove: false, Start: now);
            _trackGates[site.Id] = (Gate: gate, Node: node);
        }
        foreach (long id in _trackGates.Keys.ToList())
        {
            if (seen.Contains(id))
            {
                continue;
            }
            (ShrineGate Gate, Node Node) g = _trackGates.RemoveOrNull(id).Value;
            _fades[g.Node] = (Grow: false, Remove: true, Start: now);
            _trackUsed.Remove(id);
        }
    }

    /// <summary>
    /// El aro dorado parado y un hilo de luz hasta el suelo. El nodo queda
    /// sin giro en su centro: el aro y el hilo giran cada uno lo suyo.
    /// </summary>
    public Node _trackGateNode(ShrineGate g)
    {
        var up = g.Center.Normalized();
        var root = new Node(name: "arco-de-vuelo");
        root.Position = g.Center;
        root.Add(D.Also(new Node(mesh: new Mesh(new TorusGeometry(radius: g.Radius, tubeRadius: g.Radius / 12L, radialSegments: 40L, tubularSegments: 8L), _lampOn)), o29_ =>
        {
            o29_.ShadowCastingMode = ShadowCastingMode.Off;
            o29_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), g.Axis);
        }));
        var floor = g.Ground;
        if (floor is not null)
        {
            var bottom = g.Center - (up * g.Radius);
            double drop = (bottom - floor).Dot(up);
            if (drop > 0.5)
            {
                root.Add(D.Also(new Node(mesh: new Mesh(new CuboidGeometry(Vector3.Create(0.12, 1.0, 0.12)), _lampOff)), o30_ =>
                {
                    o30_.ShadowCastingMode = ShadowCastingMode.Off;
                    o30_.Position = ((bottom + floor) * 0.5) - g.Center;
                    o30_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
                    o30_.Scale = Vector3.Create(1.0, drop, 1.0);
                }));
            }
        }
        return root;
    }

    /// <summary>
    /// Cruzar volando un arco, montado en el ave, larga la carrera aérea de
    /// esa pista (o, desde el podio, la revancha), como el rayo de un
    /// santuario. Se rearma al alejarte [TrackAirGate.rearm] u.
    /// </summary>
    public void _stepTrackGates(Vector3 pos)
    {
        var r = Race;
        var from = _last;
        if ((r is null) || (from is null) || _trackGates.IsEmpty)
        {
            return;
        }
        var state = Game.LocalState;
        bool flying = state.Mounted && (!state.Active.IsGrounded);
        foreach (var e in _trackGates.Entries)
        {
            var g = (((ShrineGate Gate, Node Node))(object)e.Value).Gate;
            if (_trackUsed.Contains(D.L(e.Key)))
            {
                if (g.Center.DistanceTo(pos) > TrackAirGate.Rearm + g.Radius)
                {
                    _trackUsed.Remove(D.L(e.Key));
                }
                continue;
            }
            if ((!flying) || (!g.Crossed(from, pos, slack: TrackAirGate.Slack)))
            {
                continue;
            }
            _trackUsed.Add(D.L(e.Key));
            _gateStart = TrackAirGate.Start(g);
            try
            {
                r.StartFromGate();
            }
            finally
            {
                _gateStart = null;
            }
            return;
        }
    }

    /// <summary>Devuelve true si el evento era de plumas o santuarios.</summary>
    public bool _onGame(long from, DartMap<string, object> d)
    {
        switch (d["k"])
        {
            case "pluma":
                // Una sala con la versión de antes: ya no hay plumas.
                return true;
            case "farol":
                // Una sala con la versión de antes: ya no hay aros.
                return true;
            case "despierta":
                long? id = ((D.NumOrNull(d["s"])) is { } t31_ ? D.ToInt(t31_) : default(long?));
                if (id is not null)
                {
                    _awaken(id.Value, broadcast: false);
                }
                return true;
        }
        return false;
    }

    // ── Fundidos ───────────────────────────────────────────────────────
    public void _fadeIn(Node n)
    {
        var o32_ = n;
        o32_.Visible = true;
        o32_.Scale = Vector3.All(0.001);
        _fades[n] = (Grow: true, Remove: false, Start: _now);
    }

    public void _fadeOut(Node n, bool remove = false)
    {
        (bool Grow, bool Remove, double Start)? f = _fades.Get(n);
        if ((f is not null) && (!f.Value.Grow))
        {
            return;
        }
        _fades[n] = (Grow: false, Remove: remove, Start: _now);
    }

    public void _stepFades(double now)
    {
        DartList<Node> done = new DartList<Node>();
        _fades.ForEach((Node n, (bool Grow, bool Remove, double Start) f) =>
        {
            double t = D.Clamp((double)((now - f.Start) / _fadeTime), 0.0, 1.0);
            double k = t * t * (3L - 2L * t);
            double s = f.Grow ? k : 1L - k;
            n.Scale = Vector3.All(System.Math.Max(s, 0.001));
            if (t >= 1L)
            {
                done.Add(n);
                if ((!f.Grow) && f.Remove)
                {
                    Game.Scene.Remove(n);
                }
            }
        });
        foreach (var n in done)
        {
            _fades.RemoveOrNull(n);
        }
    }
}

public partial class ShrineView
{
    public readonly global::Worldloom.Features.Loop.Domain.Shrine Shrine;
    public readonly Node Root;
    public readonly Node BeamDormant;
    public readonly Node BeamAwake;
    public Node Detail;
    public double DetailK = 0.0;
    /// <summary>Los anillos, cuánto han girado y cuánto se calmaron (1: despierto).</summary>
    public DartList<Node> Rings = new DartList<Node>();
    public double Angle = 0.0;
    public double Calm = 0.0;

    public ShrineView(global::Worldloom.Features.Loop.Domain.Shrine shrine, Node root, Node beamDormant, Node beamAwake)
    {
        this.Shrine = shrine;
        this.Root = root;
        this.BeamDormant = beamDormant;
        this.BeamAwake = beamAwake;
    }

    public void SetAwake(bool awake)
    {
        BeamDormant.Visible = !awake;
        BeamAwake.Visible = awake;
    }
}
