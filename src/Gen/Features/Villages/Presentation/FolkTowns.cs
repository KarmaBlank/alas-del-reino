// Traducido de features/villages/presentation/folk_towns.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;


/// <summary>
/// Las casas de piezas de los asentamientos cercanos en el juego
/// (`aldeas_y_liga.md` §16): las dibuja, abre sus puertas, las hace
/// chocar y pisar, no deja que la cámara atraviese sus techos y pide la
/// luz de sus faroles. La lleva el controlador de aldeas.
/// </summary>
public partial class FolkTowns
{
    /// <summary>A esta distancia (u) de la cámara la casa carga la pieza entera.</summary>
    public const double NearReach = 150.0;
    /// <summary>Choques y pisos: a esta distancia del viajero.</summary>
    public const double SolidReach = 40.0;
    /// <summary>
    /// Las puertas se mueven hasta aquí del viajero (se ve a los aldeanos
    /// entrar desde lejos).
    /// </summary>
    public const double DoorReach = 70.0;
    /// <summary>Faroles que piden luz: a esta distancia de la cámara.</summary>
    public const double LightReach = 60.0;
    /// <summary>
    /// Cuánto tarda la hoja en abrirse (s, §16.3). La foto de la puerta la
    /// hace más lenta para pescarla a medio abrir.
    /// </summary>
    public static double DoorTime = 0.45;
    public const string _floorKey = "casas-aldea";
    public const string _roofKey = "techos-aldea";
    public const double RuinTone = 0.5;
    /// <summary>Para comparar (`ALAS_RAMAS=aldea-junta`): cada casa por separado.</summary>
    public static bool JoinFar = true;
    public readonly WorldGame Game;
    public FolkHouseView _view;
    public bool _creating = false;
    public bool _disposed = false;
    public readonly DartMap<long, FolkTownsTown> _towns = new DartMap<long, FolkTownsTown>();
    /// <summary>
    /// Planos por subir (de a pocos por cuadro: llegar a una ciudad no da
    /// un tirón).
    /// </summary>
    public readonly DartList<(FolkTownsTown, long)> _pending = new DartList<(FolkTownsTown, long)>();
    public double _scanAt = 0.0;
    public double _clock = 0.0;
    public bool _lit = false;
    public readonly DartSet<FolkBuilt> _solid = new DartSet<FolkBuilt>();
    public readonly DartList<FolkBuilt> _roofs = new DartList<FolkBuilt>();
    // ── Casas unidas (`construccion_v3.md` §10) ────────────────────────
    public readonly DartList<(FolkTownsTown, FolkBuilt)> _fuseQueue = new DartList<(FolkTownsTown, FolkBuilt)>();
    public readonly DartSet<FolkBuilt> _fuseAsked = new DartSet<FolkBuilt>();
    public long _fusing = 0;
    // ── Sin pasto adentro (§16.4) ─────────────────────────────────────
    private System.Func<Vector3, bool> _grassHookLate;
    private bool _grassHookLateSet;
    public System.Func<Vector3, bool> _grassHook
    {
        get
        {
            if (!_grassHookLateSet) { _grassHookLate = _grassHidden; _grassHookLateSet = true; }
            return _grassHookLate;
        }
        set { _grassHookLate = value; _grassHookLateSet = true; }
    }
    public long _grassKey = -1;

    public FolkTowns(WorldGame game)
    {
        this.Game = game;
    }

    public long TownsLoaded
    {
        get => _towns.Length;
    }

    public long HousesLoaded
    {
        get => _towns.Values.Fold(0L, (long n, FolkTownsTown t) => n + t.Loaded);
    }

    public long LiveMeshes
    {
        get => (_view is { } t1_ ? ((long?)t1_.LiveMeshes) : default(long?)) ?? 0;
    }

    /// <summary>Lo que se dibuja ya cargado de [villageId] (para las fotos).</summary>
    public IEnumerable<FolkBuilt> BuiltOf(long villageId)
    {
        return (_towns[villageId] is { } t2_ ? t2_.Built.Take(_towns[villageId].Loaded) : default(IEnumerable<FolkBuilt>)) ?? new DartList<FolkBuilt>();
    }

    public void Dispose()
    {
        _disposed = true;
        foreach (long id in _towns.Keys.ToList())
        {
            Drop(id);
        }
        Game.FlightWorld.Floors.Remove(_floorKey);
        Game.FlightWorld.CameraSolids.Remove(_roofKey);
        Game.RainRoofs.Remove(_roofKey);
        var g = Game.GrassTiles;
        if ((g is not null) && g.Hiders.Remove(_grassHook))
        {
            g.RefreshHidden();
        }
        if (_view is { } t3_) t3_.Dispose();
    }

    /// <summary>
    /// Carga las piezas de [v] (se ven hasta [reach] u de la cámara, con
    /// fundido en los últimos 200 u).
    /// </summary>
    public void Load(Village v, double reach)
    {
        if (v.Plans.IsEmpty || _towns.ContainsKey(v.Id))
        {
            return;
        }
        double r = Game.Config.Radius;
        var t = new FolkTownsTown(v, D.Build(new DartList<FolkBuilt>(), l4_ =>
        {
            foreach (var it5_ in v.Plans.Indexed)
            {
                long i = it5_.Item1;
                var p = it5_.Item2;
                l4_.Add(new FolkBuilt(v, i, p, r));
            }
        }), reach);
        _towns[v.Id] = t;
        for (long i = 0; i < t.Built.Length; i++)
        {
            _pending.Add((t, i));
        }
    }

    public void Drop(long villageId)
    {
        var t = _towns.Remove(villageId);
        if (t is null)
        {
            return;
        }
        ObraFuseWorker.Instance.ForgetTown(villageId);
        if (_view is { } t6_) t6_.DropTown(_townKey(t));
        _pending.RemoveWhere(((FolkTownsTown, long) e) => D.Identical(e.Item1, t));
        _fuseQueue.RemoveWhere(((FolkTownsTown, FolkBuilt) e) => D.Identical(e.Item1, t));
        foreach (var b in t.Built)
        {
            _fuseAsked.Remove(b);
            if (_view is { } t7_) t7_.Remove(_key(b));
            if (_view is { } t8_) t8_.Remove(_leafKey(b));
            if (_solid.Remove(b))
            {
                Game.FlightWorld.Obstacles.Remove(_solidKey(b));
            }
        }
        _roofs.RemoveWhere((FolkBuilt b) => D.Identical(b.Village, t.Village));
    }

    /// <summary>
    /// Pone [b] con el marco que tenga ahora (una losa que baja); [solid]:
    /// si choca. False si la vista aún no está.
    /// </summary>
    public bool PutLoose(object key, FolkBuilt b, bool solid)
    {
        var view = _view;
        if (view is null)
        {
            return false;
        }
        (long Count, float[] Records) r = b.Records(fadeStart: NearReach, fadeEnd: NearReach + 40L, lit: false);
        view.Put(key, r.Records, r.Count, born: view.Clock - 10L, near: true);
        if (solid)
        {
            Game.FlightWorld.Obstacles.Put(key, b.Solids((double x, double z) => -1e3));
        }
        else
        {
            Game.FlightWorld.Obstacles.Remove(key);
        }
        return true;
    }

    public void RemoveLoose(object key)
    {
        if (_view is { } t9_) t9_.Remove(key);
        Game.FlightWorld.Obstacles.Remove(key);
    }

    public static object _townKey(FolkTownsTown t)
    {
        return ("aldea-lejos", t.Village.Id);
    }

    public static object _key(FolkBuilt b)
    {
        return ("casa-aldea", b.Village.Id, b.Index);
    }

    public static object _leafKey(FolkBuilt b)
    {
        return ("hoja-aldea", b.Village.Id, b.Index);
    }

    public static object _solidKey(FolkBuilt b)
    {
        return ("choque-aldea", b.Village.Id, b.Index);
    }

    /// <summary>
    /// Un cuadro: [me] el viajero; [walkers], dónde están los aldeanos que
    /// se ven (abren las puertas); [night] 0 de día, 1 de noche.
    /// </summary>
    public void Update(double dt, Vector3 me, IEnumerable<Vector3> walkers, double night)
    {
        _clock += dt;
        var view = _view;
        if (view is null)
        {
            if ((!_creating) && _towns.IsNotEmpty)
            {
                _creating = true;
                D.Unawaited(FolkHouseView.Create(Game.Scene, shareLook: Game.ShareSceneryLook).Then((FolkHouseView v) =>
                {
                    if (_disposed)
                    {
                        v.Dispose();
                        return;
                    }
                    _view = v;
                }));
            }
            return;
        }
        view.Update(dt);
        var cam = Game.CameraPosition;
        ObraLaps.Time("aldea pedir", () => { _fuseNext(view); });
        ObraLaps.Time("aldea subir trozo", view.PumpFused);
        // De a 3 planos por cuadro.
        for (long k = 0; k < 3 && _pending.IsNotEmpty; k++)
        {
            var (t, i) = _pending.RemoveAt(0L);
            _put(view, t, t.Built[i], cam, born: view.Clock);
            t.Loaded++;
        }
        bool lit = night > 0.5;
        if (lit != _lit)
        {
            _lit = lit;
            foreach (var t in _towns.Values)
            {
                foreach (var b in t.Built.Take(t.Loaded))
                {
                    _put(view, t, b, cam, born: t.Born[b.Index]);
                }
            }
        }
        if (_clock >= _scanAt)
        {
            _scanAt = _clock + 0.25;
            _scan(view, cam, me);
            _hookGrass();
        }
        _farTowns(view, cam);
        _doors(view, dt, me, walkers);
        _floors(dt);
    }

    public void _put(FolkHouseView view, FolkTownsTown t, FolkBuilt b, Vector3 cam, double born)
    {
        t.Born[b.Index] = born;
        bool near = b.Base.Center.DistanceTo(cam) < NearReach;
        t.Near[b.Index] = near;
        double fadeEnd = t.Reach;
        double fadeStart = System.Math.Max(0.0, t.Reach - 200L);
        double tone = _tone(b);
        // Con la malla unida (`construccion_v3.md` §10), aquí solo lo que
        // cambia: faroles y lecho. Hasta que esté, la casa entera.
        bool fused = view.HasFused(_key(b));
        (long Count, float[] Records) r = b.Records(fadeStart: fadeStart, fadeEnd: fadeEnd, lit: _lit, tone: tone, fused: fused);
        view.Put(_key(b), r.Records, r.Count, born: born, near: near);
        if ((!fused) && _fuseAsked.Add(b))
        {
            _fuseQueue.Add((t, b));
        }
        if (b.Doors.IsNotEmpty)
        {
            view.Put(_leafKey(b), b.LeafRecords(fadeStart: fadeStart, fadeEnd: fadeEnd), b.Doors.Length, born: born, near: near);
        }
    }

    /// <summary>
    /// Un tono parejo por casa (0,94..1,06): no salen todas iguales.
    /// Las mazmorras, de piedra vieja y oscura (`mazmorras.md` §2.2).
    /// </summary>
    public static double _tone(FolkBuilt b)
    {
        return ((b.Plan.House is { } t10_ ? ((bool?)t10_.Bare) : default(bool?)) ?? false) ? RuinTone : 0.94 + 0.12 * (D.Mod((b.Index * 0.618034), 1.0));
    }

    /// <summary>Casas con malla unida y horneados en marcha (para las fotos).</summary>
    public long HousesFused
    {
        get => _fuseAsked.Length - _fuseQueue.Length - _fusing;
    }

    /// <summary>Hornea de a 2 casas a la vez en un isolate.</summary>
    public void _fuseNext(FolkHouseView view)
    {
        while (_fusing < 2 && _fuseQueue.IsNotEmpty)
        {
            var (t, b) = _fuseQueue.RemoveAt(0L);
            if (!D.Identical(_towns[t.Village.Id], t))
            {
                _fuseAsked.Remove(b);
                continue;
            }
            _fusing++;
            ObraFuseWorker.Instance.Fuse(b.FuseParts(tone: _tone(b)), house: (t.Village.Id, b.Index)).Then((PackedObra m) =>
            {
                _fusing--;
                ObraLaps.Add("#aldea horneado llega", 1.0);
                var v = _view;
                if (_disposed || (v is null) || (!D.Identical(_towns[t.Village.Id], t)))
                {
                    _fuseAsked.Remove(b);
                    return;
                }
                double fadeEnd = t.Reach;
                double fadeStart = System.Math.Max(0.0, t.Reach - 200L);
                v.PutFused(_key(b), b.FrameMatrix, m, born: t.Born[b.Index], fadeStart: fadeStart, fadeEnd: fadeEnd, near: t.Near[b.Index], ready: () =>
                {
                    // Ya se dibuja (subida de a un trozo por cuadro): ahora la capa
                    // instanciada se queda solo con faroles y lecho.
                    if (_disposed || (!D.Identical(_towns[t.Village.Id], t)))
                    {
                        return;
                    }
                    ObraLaps.Time("aldea cambio a unida", () => { _put(v, t, b, Game.CameraPosition, born: t.Born[b.Index]); });
                });
            }, onError: (object e) =>
            {
                _fusing--;
                PrintLib.DebugPrint($"casa unida: {D.S(e)}", default);
            });
        }
    }

    /// <summary>
    /// Si toda la aldea está más allá de la banda de detalle y antes del
    /// fundido de salida, cada casa se ve entera con su malla simple: se
    /// dibuja la aldea junta. Una distancia por aldea y cuadro.
    /// </summary>
    public void _farTowns(FolkHouseView view, Vector3 cam)
    {
        foreach (var t in _towns.Values)
        {
            if (t.Built.Length < 2)
            {
                continue;
            }
            if (!t.JoinAsked)
            {
                if (t.Loaded < t.Built.Length || (!t.Built.Every((FolkBuilt b) => view.HasFused(_key(b)))))
                {
                    continue;
                }
                t.JoinAsked = true;
                _joinTown(view, t);
                continue;
            }
            if (!view.HasTown(_townKey(t)))
            {
                continue;
            }
            double d = t.Center.DistanceTo(cam);
            double fade = System.Math.Max(0.0, t.Reach - 200L) * System.Math.Min((double)1L, DrawDistance.Scale);
            bool on = JoinFar && d - t.Radius > FolkHouseView.NearFadeEnd + 1L && d + t.Radius < fade - 1L && view.Clock - t.Born.Reduce(System.Math.Max) > 0.6;
            view.ShowTown(_townKey(t), on, t.Built.Map(_key));
        }
    }

    public void _joinTown(FolkHouseView view, FolkTownsTown t)
    {
        var frame = ((FolkBuilt)(object)t.Built.First).FrameMatrix;
        ObraFuseWorker.Instance.FuseTown(t.Village.Id, D.Build(new DartMap<long, float[]>(), l11_ =>
        {
            foreach (var b in t.Built)
            {
                l11_[b.Index] = FolkRecordsLib.HouseToTown(frame, b.FrameMatrix);
            }
        })).Then((PackedObra m) =>
        {
            if (_disposed || (!D.Identical(_towns[t.Village.Id], t)))
            {
                return;
            }
            double fadeEnd = t.Reach;
            view.PutTown(_townKey(t), frame, m, fadeStart: System.Math.Max(0.0, fadeEnd - 200L), fadeEnd: fadeEnd);
        }, onError: (object e) => { PrintLib.DebugPrint($"aldea unida: {D.S(e)}", default); });
    }

    public void _scan(FolkHouseView view, Vector3 cam, Vector3 me)
    {
        _roofs.Clear();
        foreach (var t in _towns.Values)
        {
            foreach (var b in t.Built.Take(t.Loaded))
            {
                double d = b.Base.Center.DistanceTo(cam);
                bool was = t.Near[b.Index];
                bool near = was ? d < NearReach + 10L : d < NearReach - 10L;
                if (near != was)
                {
                    t.Near[b.Index] = near;
                    view.SetNear(_key(b), near);
                    if (b.Doors.IsNotEmpty)
                    {
                        view.SetNear(_leafKey(b), near);
                    }
                }
                // Choques (§16.4): las piezas cercanas al viajero.
                double dm = b.Base.Center.DistanceTo(me) - b.Reach;
                bool solid = dm < SolidReach;
                if (solid && (!_solid.Contains(b)))
                {
                    _solid.Add(b);
                    _putSolid(b);
                }
                else if ((!solid) && dm > SolidReach + 5L && _solid.Remove(b))
                {
                    Game.FlightWorld.Obstacles.Remove(_solidKey(b));
                }
                if ((b.House is not null) && dm < 20L)
                {
                    _roofs.Add(b);
                }
            }
        }
        var w = Game.FlightWorld;
        if (_roofs.IsEmpty)
        {
            w.CameraSolids.Remove(_roofKey);
            Game.RainRoofs.Remove(_roofKey);
        }
        else
        {
            // Bajo el techo no llueve (`clima.md` §10.11).
            Game.RainRoofs[_roofKey] = (Vector3 d) =>
            {
                double? top = default;
                foreach (var b in _roofs)
                {
                    double? t = b.RoofTop(d);
                    if ((t is not null) && ((top is null) || t.Value > top.Value))
                    {
                        top = t.Value;
                    }
                }
                return top;
            };
            w.CameraSolids[_roofKey] = (Vector3 p) =>
            {
                foreach (var b in _roofs)
                {
                    if (b.InRoof(p))
                    {
                        return true;
                    }
                }
                return false;
            };
        }
    }

    public void _putSolid(FolkBuilt b)
    {
        var f = b.Base.Frame;
        Game.FlightWorld.Obstacles.Put(_solidKey(b), b.Solids((double x, double z) => _terrainH(f, x, z)));
    }

    /// <summary>El alto del terreno (sin las piezas) en (x, z) del marco [f].</summary>
    public double _terrainH(BaseFrame f, double x, double z)
    {
        var d = f.ToWorld(x, z).Normalized();
        return f.ToLocal(d * Game.FlightWorld.FloorRadius(d)).H;
    }

    /// <summary>Las puertas (§16.3): se abren con alguien cerca del umbral.</summary>
    public void _doors(FolkHouseView view, double dt, Vector3 me, IEnumerable<Vector3> walkers)
    {
        const double reach2 = 1.2100000000000002;
        foreach (var t in _towns.Values)
        {
            foreach (var b in t.Built.Take(t.Loaded))
            {
                if (b.Doors.IsEmpty)
                {
                    continue;
                }
                if (((FolkDoor)(object)b.Doors.First).At.DistanceToSquared(me) > DoorReach * DoorReach && b.Doors.Every((FolkDoor d) => d.Open == 0))
                {
                    continue;
                }
                bool moved = false;
                bool hit = false;
                foreach (var d in b.Doors)
                {
                    bool want = d.At.DistanceToSquared(me) < reach2;
                    if (!want)
                    {
                        foreach (var p in walkers)
                        {
                            if (p.DistanceToSquared(d.At) < reach2)
                            {
                                want = true;
                                break;
                            }
                        }
                    }
                    if (d.Open == (want ? 1.0 : 0.0))
                    {
                        continue;
                    }
                    moved = true;
                    double step = dt / DoorTime;
                    d.Open = want ? System.Math.Min(1.0, d.Open + step) : System.Math.Max(0.0, d.Open - step);
                    // Choca la hoja mientras no esté casi abierta.
                    bool open = d.Open > 0.6;
                    if (open != d.SolidOpen)
                    {
                        d.SolidOpen = open;
                        hit = true;
                    }
                }
                if (!moved)
                {
                    continue;
                }
                double fadeEnd = t.Reach;
                double fadeStart = System.Math.Max(0.0, t.Reach - 200L);
                view.Put(_leafKey(b), b.LeafRecords(fadeStart: fadeStart, fadeEnd: fadeEnd), b.Doors.Length, born: t.Born[b.Index], near: t.Near[b.Index]);
                if (hit && _solid.Contains(b))
                {
                    _putSolid(b);
                }
            }
        }
    }

    /// <summary>El piso de la casa donde está el viajero (§16.4), como las obras.</summary>
    public void _floors(double dt)
    {
        var floors = Game.FlightWorld.Floors;
        var state = Game.LocalState;
        bool mounted = state.Mounted;
        FlightState body = mounted ? state.Bird.Body : state.Rider;
        var at = body.Position;
        // Las salas de un templo se tocan: en el borde se pisan las dos.
        var insides = D.Build(new DartList<FolkBuilt>(), l12_ =>
        {
            foreach (var b in _solid)
            {
                if (b.Over(at, margin: 0.3))
                {
                    l12_.Add(b);
                }
            }
        });
        // Donde se pisan dos, manda la que tiene la escalera de mano al alcance.
        var inside = ((FolkBuilt)(object)insides.FirstOrNull);
        if ((!mounted) && insides.Length > 1)
        {
            foreach (var b in insides)
            {
                (double H, double X, double Z) l = b.Base.Frame.ToLocal(at);
                if (b.Walk.LadderAt(l.X, l.Z, l.H - TravelerBody.FeetBelowCenter) is null)
                {
                    continue;
                }
                inside = b;
                insides.Remove(b);
                insides.Insert(0L, b);
                break;
            }
        }
        if (inside is null)
        {
            floors.Remove(_floorKey);
            return;
        }
        var w = inside.Walk;
        var f = inside.Base.Frame;
        (double H, double X, double Z) me = f.ToLocal(at);
        double feet = me.H - (mounted ? state.Bird.Genome.GroundOffset : TravelerBody.FeetBelowCenter);
        double r = at.Length;
        // La escalera de mano de la torre (§17.4): como en las obras (§7.2 de
        // `construccion.md`), adelante sube y atrás baja.
        (double Bottom, double Fx, double Fz, long Id, double Top)? ladder = mounted ? ((double Bottom, double Fx, double Fz, long Id, double Top)?)(null) : ((double Bottom, double Fx, double Fz, long Id, double Top)?)(w.LadderAt(me.X, me.Z, feet));
        double? climbed = default;
        if (ladder is not null)
        {
            var input = Game.LastInput;
            var walk = Game.DebugWalk ?? input.Walk;
            var toward = (f.East * ladder.Value.Fx) + (f.North * ladder.Value.Fz);
            climbed = WalkSurfaces.Climb(ladder.Value, feet, ((walk is not null) && walk.Length2 > 0.01) ? D.Clamp((double)walk.Dot(toward), -1.0, 1.0) : input.Pitch, dt);
        }
        // Saltando bajo el techo, la cabeza da contra él y se vuelve a caer.
        var rider = state.Rider;
        if ((!mounted) && (rider.Mode != MotionMode.Grounded) && (climbed is null))
        {
            double? most = w.Headroom(me.X, me.Z, feet);
            if ((most is not null) && feet > most.Value)
            {
                Game.Carry((-at.Normalized()) * (feet - most.Value));
                rider.Climb = System.Math.Min(rider.Climb, 0.0);
            }
        }
        // En un templo cuentan todas sus salas: la guardia de la de al lado
        // no se cae al terreno.
        DartList<FolkBuilt> next = ((inside.House is { } t14_ ? ((bool?)t14_.Bare) : default(bool?)) ?? false) ? D.Build(new DartList<FolkBuilt>(), l13_ =>
        {
            foreach (var b in _solid)
            {
                if ((!D.Identical(b, inside)) && D.Identical(b.Village, inside.Village))
                {
                    l13_.Add(b);
                }
            }
        }) : (insides.Length > 1) ? insides.Sublist(1L) : new DartList<FolkBuilt>();
        var nextFeet = D.Build(new DartList<double>(), l15_ =>
        {
            foreach (var b in next)
            {
                l15_.Add(System.Math.Max(b.Base.Frame.ToLocal(at).H - (me.H - feet), 0.1));
            }
        });
        floors[_floorKey] = (Vector3 d) =>
        {
            (double H, double X, double Z) l = f.ToLocal(d * r);
            double? top = w.FloorAt(l.X, l.Z, feet);
            if ((climbed is not null) && ((top is null) || climbed.Value > top.Value))
            {
                top = climbed.Value;
            }
            double? @out = (top is null) ? (double?)(null) : (double?)(f.ToWorld(l.X, l.Z, top.Value).Length);
            for (long i = 0; i < next.Length; i++)
            {
                var g = next[i].Base.Frame;
                (double H, double X, double Z) q = g.ToLocal(d * r);
                double? t = next[i].Walk.FloorAt(q.X, q.Z, nextFeet[i]);
                if (t is null)
                {
                    continue;
                }
                double h = g.ToWorld(q.X, q.Z, t.Value).Length;
                if ((@out is null) || h > @out.Value)
                {
                    @out = h;
                }
            }
            return @out;
        };
    }

    /// <summary>
    /// Suma las casas a los escondites de teselas de hierba (sin
    /// encadenarse con la granja ni el pico, que reponen el suyo); se mira
    /// de nuevo solo cuando cambian las casas cargadas.
    /// </summary>
    public void _hookGrass()
    {
        var g = Game.GrassTiles;
        if (g is null)
        {
            return;
        }
        bool dirty = false;
        if (!g.Hiders.Contains(_grassHook))
        {
            g.Hiders.Add(_grassHook);
            dirty = true;
        }
        long key = DartObject.HashAll(D.Build(new DartList<object>(), l16_ =>
        {
            foreach (var t in _towns.Values)
            {
                l16_.Add(DartObject.Hash(t.Village.Id, t.Loaded));
            }
        }));
        if (key != _grassKey)
        {
            _grassKey = key;
            dirty = true;
        }
        if (dirty)
        {
            g.RefreshHidden();
        }
    }

    public bool _grassHidden(Vector3 center)
    {
        foreach (var t in _towns.Values)
        {
            var v = t.Village;
            if (v.Direction.Dot(center) * center.Length <= 0L)
            {
                continue;
            }
            foreach (var b in t.Built.Take(t.Loaded))
            {
                if (b.House is null)
                {
                    continue;
                }
                if (b.Base.Center.DistanceToSquared(center) > 64L)
                {
                    continue;
                }
                if (b.FloorCovers(center))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Luz de verdad de los faroles cercanos (§16.5).</summary>
    public void Lights(LocalLightPicker lights, double night)
    {
        if (night < 0.02 || (_view is null))
        {
            return;
        }
        var cam = Game.CameraPosition;
        foreach (var t in _towns.Values)
        {
            foreach (var b in t.Built.Take(t.Loaded))
            {
                if (b.Base.Center.DistanceTo(cam) > LightReach + b.Reach)
                {
                    continue;
                }
                bool house = b.House is not null;
                var lamps = b.LampsWorld;
                for (long k = 0; k < lamps.Length; k++)
                {
                    var p = lamps[k];
                    if (p.DistanceToSquared(cam) > LightReach * LightReach)
                    {
                        continue;
                    }
                    double flicker = 0.92 + 0.08 * System.Math.Sin(_clock * 5.3 + p.X * 1.7) * System.Math.Sin(_clock * 3.1 + p.Z);
                    var o17_ = lights.Ask(("farol-aldea", b.Village.Id, b.Index, k));
                    o17_.Position.SetFrom(p);
                    o17_.Range = house ? 3.5 : 5.0;
                    o17_.Color.SetValues(1.0, 0.66, 0.34);
                    o17_.Intensity = (house ? 2.2 : 2.6) * night * flicker;
                    o17_.Weight = (house ? 2.2 : 2.6) * night;
                }
            }
        }
    }
}

public partial class FolkTownsTown
{
    /// <summary>
    /// El medio de las casas y lo que se aparta el centro de la más lejana
    /// (el fundido de cada una se mide desde su centro).
    /// </summary>
    public Vector3 Center;
    public double Radius = 0.0;
    public bool JoinAsked = false;
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    public readonly DartList<FolkBuilt> Built;
    public readonly double Reach;
    public readonly DartList<bool> Near;
    public readonly DartList<double> Born;
    public long Loaded = 0;

    public FolkTownsTown(global::Worldloom.Features.Villages.Domain.Village village, DartList<FolkBuilt> built, double reach)
    {
        this.Village = village;
        this.Built = built;
        this.Reach = reach;
        this.Near = DartList<bool>.Filled(built.Length, false);
        this.Born = DartList<double>.Filled(built.Length, 0.0);
        Center = new Vector3(default(Vector3.CtorZero));
        foreach (var b in Built)
        {
            Center.Add(b.Base.Center);
        }
        if (Built.IsNotEmpty)
        {
            Center.Scale((double)1 / Built.Length);
        }
        foreach (var b in Built)
        {
            Radius = System.Math.Max(Radius, b.Base.Center.DistanceTo(Center));
        }
    }
}
