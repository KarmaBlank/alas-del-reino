// Traducido de features/camp/presentation/tala_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-tala &lt;carpeta&gt;` (`recursos.md` §5.11): con `--prueba`, busca el
/// árbol más grueso cerca del inicio, se para delante con el hacha en
/// 1.ª persona y lo tala de verdad (los mismos clics que el jugador). Las
/// vistas: golpe 2 y golpe 5 (en 1.ª y de cerca a la muesca), el árbol
/// cayendo, y el botín en el suelo. Cada vista se anuncia en `estado.txt`
/// (para la captura de afuera) y los ms de raster van a `medidas.txt`.
/// </summary>
public partial class TalaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>Solo árboles de esta especie (`--foto-tala-especie oak`), o todos.</summary>
    public static PlantKind Kind;
    /// <summary>
    /// A qué altura sobre la base pegarle (`--foto-tala-altura 0.4`,
    /// `recursos.md` §5.13): mira ahí desde los ojos. Null: la de siempre.
    /// </summary>
    public static double? HitAt;
    public static TalaPhoto _run;
    public double _clock = 0.0;
    public long _phase = 0;
    public double _at = 0.0;
    public ResourceNode _tree;
    public SceneryTreeSource _source;
    public Vector3 _toward;
    public double _chopFrom = 0.0;
    public long? _felledId;
    public double _felledAt = 0.0;
    public bool _hooked = false;
    public bool _burst = false;
    public Vector3 _eye;
    public Vector3 _look;
    public DartList<double> _ms;
    // ── El cuerpo contra los troncos (§5.15) ─────────────────────────────
    public long? _pushLogId;
    public (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)? _pushLog;
    public Vector3 _pushStart;
    public Vector3 _pushDir;
    public double _minGap = DartDouble.Infinity;
    public bool _pushShot = false;
    public bool _woodDbg = false;
    public string _lastShot;

    public struct CtorPrivate { }
    public TalaPhoto(CtorPrivate _)
    {
    }

    /// <summary>
    /// El código de especie de [ResourceNode.species] (pino 0, el resto su
    /// índice + 1, como en `scenery_tree_source.dart`).
    /// </summary>
    public static long _code(PlantKind k)
    {
        return (k == PlantKind.Pine) ? 0L : k.Index + 1;
    }

    /// <summary>Arranca el recorrido (con su propio reloj: no engancha otro código).</summary>
    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new TalaPhoto(default(TalaPhoto.CtorPrivate));
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            if (!run._tick(D.Clamp((double)dt, 0.0, 0.1)))
            {
                t.Cancel();
            }
        });
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return true;
        }
        var game = camp.Game;
        // Recién cuando terminó la carga (con los shaders listos).
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            // Cada tajo que conecta (§5.14): qué, a qué altura y de qué lado.
            CampController.HitLog = _log;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
            System.Action<double> previous = game.OnBuildFrame;
            game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        var rider = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                // Que cargue el mundo y aparezcan los árboles.
                // Se elige tras buscar lejos (hasta ~285 u): el más grueso.
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                _source ??= new SceneryTreeSource(game.FlightWorld.Sampler);
                ResourceNode best = default;
                // Cada vez más lejos (el inicio puede ser un prado sin árboles).
                double reach = System.Math.Min(45L + 30L * (_clock - 6L), 600.0);
                foreach (var n in _source.Near(rider.Position, reach))
                {
                    if ((n.Kind != NodeKind.Tree) || n.Height < 3L)
                    {
                        continue;
                    }
                    if ((Kind is not null) && (n.Species != _code(Kind)))
                    {
                        continue;
                    }
                    if (game.FlightWorld.IsWater(n.Base.Normalized()))
                    {
                        continue;
                    }
                    double r = n.TrunkRadius * n.Scale;
                    if ((best is null) || r > best.TrunkRadius * best.Scale)
                    {
                        best = n;
                    }
                }
                if (best is null)
                {
                    if (_clock > 40L)
                    {
                        _write("estado.txt", "fin");
                        _log("No encontré un árbol cerca del inicio.");
                        return false;
                    }
                    return true;
                }
                _tree = best;
                var away = rider.Position - best.Base;
                var flat = away - (best.Up * away.Dot(best.Up));
                _toward = ((flat.Length2 > 1e-6) ? -flat.Normalized() : _anyTangent(best.Up));
                _log(($"Árbol {best.Id} ({((Kind is { } t3_ ? t3_.EnumName : default(string)) ?? "cualquiera")}): " + $"{D.ToStringAsFixed(best.Height, 1L)} u de alto, " + $"tronco {D.ToStringAsFixed((best.TrunkRadius * best.Scale), 2L)} u."));
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // Parado delante, mirando el tronco, en 1.ª persona, hacha en mano.
                _stand(camp);
                camp.Select(0L);
                if (game.FirstPersonAmount < 0.5 && _clock - _at > 0.3)
                {
                    game.Zoom(-40.0);
                }
                // Tras el salto, que cargue la escenografía de cerca.
                if (_clock - _at > 6L && game.FirstPersonAmount > 0.99)
                {
                    _aim(camp);
                    _phase = 2L;
                    _at = _clock;
                }
                break;
            case 2:
                // Mira a la altura del tajo (§5.13: ahí nace la muesca).
                if (_clock - _at > 0.6)
                {
                    var t = _tree;
                    double eyeH = TravelerBody.FeetBelowCenter + TravelerBody.EyeAboveCenter();
                    double hitH = HitAt ?? t.HitHeight;
                    double d = t.TrunkRadius * t.Scale + 0.42;
                    double want = System.Math.Atan2(eyeH - hitH, d);
                    game.Look(0.0, (want - game.LookPitch) / FollowCamera.Sensitivity);
                    _phase = 3L;
                    _at = _clock;
                    _chopFrom = _clock;
                }
                break;
            case 3:
                // Golpes encadenados hasta el 2.º: foto.
                camp.Use();
                if (_clock - _chopFrom > ChopSwing.Duration * 1L + 0.6)
                {
                    _log(($"Mira a {(D.ToStringAsFixed((HitAt ?? _tree.HitHeight), 2L))} u; " + "la muesca quedó a " + $"{((camp.CutHeightOf(_tree.Id) is { } t4_ ? D.ToStringAsFixed(t4_, 2L) : default(string)) ?? "-")} u " + "sobre la base."));
                    _logSide(camp);
                    _shot("golpe_2");
                    _phase = 4L;
                    _at = _clock;
                }
                break;
            case 4:
                if (_clock - _at > 2.2)
                {
                    _closeUp();
                    _phase = 5L;
                    _at = _clock;
                }
                break;
            case 5:
                if (_clock - _at > 1.5 && _clock - _at < 2.5)
                {
                    _shot("golpe_2_muesca");
                }
                // Desde detrás del viajero, para ver de qué lado del tronco
                // quedó (el filo barre de derecha a izquierda: a la derecha).
                if (_clock - _at > 2.5)
                {
                    _overShoulder(camp);
                }
                if (_clock - _at > 3.6)
                {
                    _shot("muesca_desde_viajero");
                }
                if (_clock - _at > 4.5)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 6L;
                    _at = _clock;
                }
                break;
            case 6:
                // Del 3.º al 5.º golpe.
                if (_clock - _at < 1L)
                {
                    return true;
                }
                _stand(camp);
                if (_clock - _at < 1.4)
                {
                    return true;
                }
                camp.Use();
                if (_clock - _at > 1.4 + ChopSwing.Duration * 2L + 0.6)
                {
                    _shot("golpe_5");
                    _phase = 7L;
                    _at = _clock;
                }
                break;
            case 7:
                if (_clock - _at > 2.2)
                {
                    _closeUp();
                    _phase = 8L;
                    _at = _clock;
                }
                break;
            case 8:
                if (_clock - _at > 1.5)
                {
                    _shot("golpe_5_muesca");
                }
                if (_clock - _at > 3.5)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 9L;
                    _at = _clock;
                }
                break;
            case 9:
                // Hasta que cae.
                if (_clock - _at < 1.4)
                {
                    _stand(camp);
                    return true;
                }
                var cuts = (SceneryRenderer.Current is { } t5_ ? t5_.Cuts : default(TreeCutView));
                if ((cuts is not null) && cuts.HasTop(_tree.Id))
                {
                    _felledId = _tree.Id;
                    _felledAt = _clock;
                    _log(("Cae partido a " + $"{((camp.CutHeightOf(_felledId.Value) is { } t6_ ? D.ToStringAsFixed(t6_, 2L) : default(string)) ?? "-")} u " + "sobre la base (el tocón y el pie del tronco)."));
                    _ms = new DartList<double>();
                    _sideView();
                    _phase = 10L;
                    return true;
                }
                camp.Use();
                if (_clock - _at > 30L)
                {
                    _log("No cayó en 30 s.");
                    _write("estado.txt", "fin");
                    return false;
                }
                break;
            case 10:
                if (_clock - _felledAt > 1.1)
                {
                    _shot("cayendo");
                    _phase = 11L;
                }
                break;
            case 11:
                // El momento en que la copa toca el suelo y estalla (§5.11.1).
                if ((!_burst) && ((SceneryRenderer.Current is { } t7_ ? t7_.Cuts.Crown(_felledId.Value) : default((Vector3 Center, double Radius)?)) is null))
                {
                    _burst = true;
                    _shot("suelo");
                    _log(("La copa estalló a los " + $"{D.ToStringAsFixed((_clock - _felledAt), 2L)} s de empezar a caer."));
                }
                if (_clock - _felledAt > 3.2)
                {
                    _shot("cayendo_2");
                }
                if (_clock - _felledAt > 4.5)
                {
                    _logMs("caída");
                    _lootView(camp);
                    _phase = 12L;
                    _at = _clock;
                }
                break;
            case 12:
                if (_clock - _at > 3.5)
                {
                    _shot("botin");
                    _reportLoot(camp);
                    _phase = 13L;
                    _at = _clock;
                }
                break;
            case 13:
                if (_clock - _at > 2L)
                {
                    _stumpView();
                    _phase = 14L;
                    _at = _clock;
                }
                break;
            case 14:
                if (_clock - _at > 2L)
                {
                    _shot("tocon");
                    _phase = 15L;
                    _at = _clock;
                }
                break;
            case 15:
                if (_clock - _at > 2L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _log($"Árbol {D.S((object)_felledId ?? "-")} talado.");
                    // El cuerpo contra lo caído (§5.15): el tronco entero.
                    if (_startPush(camp, @short: false))
                    {
                        _phase = 16L;
                    }
                    else
                    {
                        _write("estado.txt", "fin");
                        return false;
                    }
                    _at = _clock;
                }
                break;
            case 16:
                if (_pushTick(camp, "contra_tronco"))
                {
                    // Partirlo a hachazos hasta que haya leña: parado una vez a su
                    // lado (no cada cuadro: el teletransporte lo dejaba en el aire)
                    // y mirando su medio.
                    _phase = 17L;
                    _at = _clock;
                    // La pose de ahora: el empujón lo corrió.
                    _pushLog = (((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)?)(object)camp.LogPoses.Where(((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l) => l.Id == _pushLogId).FirstOrNullV()) ?? _pushLog;
                    _standAtLog(camp, _pushLog.Value, 0.35);
                    double eyeH = TravelerBody.FeetBelowCenter + TravelerBody.EyeAboveCenter();
                    double want = System.Math.Atan2(eyeH - _pushLog.Value.Radius, _pushLog.Value.Radius + 0.35);
                    game.Look(0.0, (want - game.LookPitch) / FollowCamera.Sensitivity);
                }
                break;
            case 17:
                var wood = camp.LogPoses.Where(((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l) => l.Short).ToList();
                if (wood.IsNotEmpty)
                {
                    if (_startPush(camp, @short: true))
                    {
                        _phase = 18L;
                        _at = _clock;
                        return true;
                    }
                }
                if (_clock - _at > 60L)
                {
                    _log("No salió leña en 60 s.");
                    _write("estado.txt", "fin");
                    return false;
                }
                // La vista hacia el tronco (girar el cuerpo no gira la cámara).
                if (_clock - _at < 0.5)
                {
                    (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l = _pushLog.Value;
                    _aimAt(camp, l.Center - camp.Game.LocalState.Rider.Position);
                }
                else
                {
                    camp.Use();
                }
                if ((!_woodDbg) && _clock - _at > 3L)
                {
                    _woodDbg = true;
                    _log($"Partiendo: aviso «{(((string)(object)camp.Prompt.Value) ?? "-")}».");
                }
                break;
            case 18:
                if (_pushTick(camp, "contra_lena"))
                {
                    _write("estado.txt", "fin");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>
    /// Elige el tronco (o la leña) más cercano a la base del árbol y para
    /// al viajero a 0,9 u de su medio, de costado, para caminar contra él.
    /// </summary>
    public bool _startPush(CampController camp, bool @short)
    {
        var t = _tree;
        var logs = camp.LogPoses.Where(((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l2) => l2.Short == @short).ToList();
        logs.Sort(((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) a, (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) b) => D.Compare(a.Center.DistanceTo(t.Base), b.Center.DistanceTo(t.Base)));
        if (logs.IsEmpty)
        {
            _log($"No hay {(@short ? "leña" : "tronco")} para empujar.");
            return false;
        }
        (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l = (((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short))(object)logs.First);
        var up0 = l.Center.Normalized();
        _log(($"{(@short ? "Leña" : "Tronco")} {l.Id}: a " + $"{D.ToStringAsFixed(l.Center.DistanceTo(t.Base), 2L)} u del pie del " + $"árbol, a {D.ToStringAsFixed((l.Center.Length - camp.Game.FlightWorld.SurfaceRadius(up0)), 2L)} " + $"u del suelo ({logs.Length} así)."));
        _pushLog = l;
        _pushLogId = l.Id;
        _pushStart = l.Center.Clone();
        _minGap = DartDouble.Infinity;
        _pushShot = false;
        _standAtLog(camp, l, @short ? 0.45 : 0.9);
        var up = l.Center.Normalized();
        var side = up.Cross(l.Axis).Normalized();
        var me = camp.Game.LocalState.Rider.Position;
        _pushDir = (side * ((side.Dot(l.Center - me) >= 0L) ? 1.0 : -1.0));
        return true;
    }

    /// <summary>Parado de costado al tronco [l], a [away] u de su medio, mirándolo.</summary>
    public void _standAtLog(CampController camp, (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l, double away)
    {
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        var up = l.Center.Normalized();
        var side = up.Cross(l.Axis).Normalized();
        var at = l.Center + (side * (l.Radius + away));
        var u = at.Normalized();
        rider.Position.SetFrom(u * (game.FlightWorld.SurfaceRadius(u) + 0.12));
        rider.Forward = -side;
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    /// <summary>
    /// Camina 2,5 s contra el tronco (con la física de verdad, `debugWalk`)
    /// y anota cuánto se metió el cuerpo y cuánto se movió el tronco.
    /// </summary>
    public bool _pushTick(CampController camp, string shot)
    {
        var game = camp.Game;
        long id = _pushLogId.Value;
        (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)? now = (((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)?)(object)camp.LogPoses.Where(((Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short) l) => l.Id == id).FirstOrNullV());
        if (now is null)
        {
            game.DebugWalk = null;
            _log($"El tronco {id} ya no está.");
            return true;
        }
        var me = game.LocalState.Rider.Position;
        double k = D.Clamp((double)(me - now.Value.Center).Dot(now.Value.Axis), (-now.Value.Length) / 2L, now.Value.Length / 2L);
        double gap = me.DistanceTo(now.Value.Center + (now.Value.Axis * k)) - now.Value.Radius;
        if (_clock - _at > 0.6)
        {
            _minGap = System.Math.Min(_minGap, gap);
        }
        double t = _clock - _at;
        game.DebugWalk = (t < 3.0) ? (Vector3)(_pushDir) : (Vector3)(null);
        if (t > 1.0 && t < 3.0)
        {
            // De costado y un poco de arriba, para ver el cuerpo pegado.
            var up = now.Value.Center.Normalized();
            _eye = now.Value.Center + (now.Value.Axis * (now.Value.Length * 0.5 + 1.6)) + (up * 0.9) - (_pushDir * 0.6);
            _look = (me + now.Value.Center) / 2.0;
        }
        if ((!_pushShot) && t > 2.4)
        {
            _pushShot = true;
            _shot(shot);
        }
        if (t > 4.5)
        {
            game.DebugWalk = null;
            _eye = _look = null;
            game.FollowOverride(null, null, 0.0);
            _log(($"{(now.Value.Short ? "Leña" : "Tronco")} {D.ToStringAsFixed(now.Value.Length, 2L)} u " + $"× r {D.ToStringAsFixed(now.Value.Radius, 2L)}: caminando contra él 2,4 s, " + $"el cuerpo quedó a {D.ToStringAsFixed(_minGap, 3L)} u de su " + "superficie como mucho (radio del cuerpo 0,15: < 0 lo " + "atravesaría); el tronco se movió " + $"{D.ToStringAsFixed(now.Value.Center.DistanceTo(_pushStart), 2L)} u."));
            return true;
        }
        return false;
    }

    /// <summary>
    /// De qué lado del tronco quedó la muesca (§5.14) y desde dónde mira el
    /// viajero: la hoja viene de su derecha, así que la muesca queda
    /// corrida hacia ese lado.
    /// </summary>
    public void _logSide(CampController camp)
    {
        var t = _tree;
        var side = (SceneryRenderer.Current is { } t8_ ? t8_.Cuts.NotchSide(t.Id) : default(Vector3));
        if (side is null)
        {
            return;
        }
        var me = camp.Game.LocalState.Rider.Position;
        double deg(Vector3 p)
        {
            return (WorldAuthorityLib.AngleAround(t.Base, t.Up, p) * 180L) / System.Math.PI;
        }
        double notch = deg(t.Base + side);
        double from = deg(me);
        double off = notch - from;
        while (off > 180L)
        {
            off -= 360L;
        }
        while (off < (-180L))
        {
            off += 360L;
        }
        _log(($"Muesca hacia {D.ToStringAsFixed(notch, 0L)}°; el viajero está a " + $"{D.ToStringAsFixed(from, 0L)}° (corrida {D.ToStringAsFixed(off, 0L)}°)."));
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _write("estado.txt", name);
    }

    /// <summary>Delante del tronco, a tiro de hacha, mirándolo.</summary>
    public void _stand(CampController camp)
    {
        var t = _tree;
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        double r = t.TrunkRadius * t.Scale;
        var at = t.Base - (_toward * (r + 0.42));
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var f = _toward - (up * _toward.Dot(up));
        rider.Forward = f.Normalized();
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public void _aim(CampController camp)
    {
        _aimAt(camp, _toward);
    }

    /// <summary>Gira la vista (no solo el cuerpo) hacia [dir].</summary>
    public void _aimAt(CampController camp, Vector3 dir)
    {
        var game = camp.Game;
        var up = game.LocalState.Rider.Position.Normalized();
        var h = game.CameraHeading;
        var want = dir - (up * dir.Dot(up));
        if (h.Length2 < 1e-8 || want.Length2 < 1e-8)
        {
            return;
        }
        want = want.Normalized();
        double angle = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        game.Look(angle / FollowCamera.Sensitivity, 0.0);
    }

    public Vector3 _side
    {
        get => _tree.Up.Cross(_toward).Normalized();
    }

    /// <summary>La altura de la muesca o del corte de verdad (§5.13).</summary>
    public double _cutY
    {
        get => ((CampController.Live is { } t9_ ? t9_.CutHeightOf(_tree.Id) : default(double?)) ?? HitAt) ?? _tree.HitHeight;
    }

    /// <summary>La cámara cerca de la muesca, de costado y un poco arriba.</summary>
    public void _closeUp()
    {
        var t = _tree;
        double r = t.TrunkRadius * t.Scale;
        var cut = t.Base + (t.Up * _cutY);
        // De frente a la última mordida, un poco desde arriba.
        var side = (SceneryRenderer.Current is { } t10_ ? t10_.Cuts.NotchSide(t.Id) : default(Vector3)) ?? (-_toward);
        _eye = cut + (side * (r + 0.4)) + (t.Up * 0.12);
        _look = cut + (side * (r * 0.3));
    }

    /// <summary>Por encima del hombro del viajero, mirando la altura del corte.</summary>
    public void _overShoulder(CampController camp)
    {
        var t = _tree;
        var rider = camp.Game.LocalState.Rider;
        var me = rider.Position;
        var up = me.Normalized();
        var cut = t.Base + (t.Up * _cutY);
        var back = (cut - me);
        back.Sub(up * (cut - me).Dot(up));
        back.Normalize();
        _eye = me - (back * 0.9) + (up * 0.35);
        _look = cut;
    }

    /// <summary>
    /// De costado y lejos, para que quepa el árbol que cae (cae hacia el
    /// lado cortado, o sea hacia el viajero: contra [_toward]).
    /// </summary>
    public void _sideView()
    {
        var t = _tree;
        _eye = t.Base + (_side * (t.Height * 1.1 + 1L)) + (t.Up * (t.Height * 0.45)) + (_toward * (t.Height * 0.15));
        _look = t.Base - (_toward * (t.Height * 0.4)) + (t.Up * (t.Height * 0.25));
    }

    /// <summary>
    /// Lo que soltó el árbol, de cerca y un poco desde arriba (para ver
    /// que está apoyado); si no hay nada, donde cayó la copa.
    /// </summary>
    public void _lootView(CampController camp)
    {
        var t = _tree;
        var near = D.Build(new DartList<Vector3>(), l11_ =>
        {
            foreach (var d in camp.Drops.Values)
            {
                if (d.Position.DistanceTo(t.Base) < t.Height * 1.3)
                {
                    l11_.Add(d.Position);
                }
            }
        });
        if (near.IsEmpty)
        {
            _eye = t.Base + (_toward * 0.9) + (_side * 1.1) + (t.Up * 1.4);
            _look = t.Base - (_toward * (t.Height * 0.55));
            return;
        }
        var mid = near.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) => s + p)) / (double)near.Length;
        var up = mid.Normalized();
        _eye = mid + (_side * 0.7) - (_toward * 0.5) + (up * 0.45);
        _look = mid;
    }

    public void _stumpView()
    {
        var t = _tree;
        var cut = t.Base + (t.Up * _cutY);
        _eye = cut - (_toward * 0.55) + (_side * 0.35) + (t.Up * 0.5);
        _look = cut;
    }

    public void _reportLoot(CampController camp)
    {
        var t = _tree;
        var game = camp.Game;
        var near = D.Build(new DartList<DropRecord>(), l12_ =>
        {
            foreach (var d in camp.Drops.Values)
            {
                if (d.Position.DistanceTo(t.Base) < t.Height * 1.3)
                {
                    l12_.Add(d);
                }
            }
        });
        var lines = D.Build(new DartList<string>(), l13_ =>
        {
            foreach (var d in near)
            {
                l13_.Add(($"  {d.Item} ×{d.Count}: lo pone el anfitrión a " + $"{D.ToStringAsFixed((d.Position.Length - game.FlightWorld.SurfaceRadius(d.Position.Normalized())), 2L)} u " + "del suelo (lo que se ve cae hasta apoyarse)"));
            }
        });
        _log($"Botín: {near.Length} sueltos\n{lines.Join("\n")}");
    }

    public static Vector3 _anyTangent(Vector3 up)
    {
        var o14_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o14_.Normalize();
        return o14_;
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var ms = _ms;
        if (ms is null)
        {
            return;
        }
        foreach (var f in list)
        {
            ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _logMs(string name)
    {
        var ms = _ms;
        _ms = null;
        if ((ms is null) || ms.IsEmpty)
        {
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        _log(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros"));
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
