// Traducido de features/creatures/presentation/doma_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-doma &lt;carpeta&gt;` (`criaturas.md` §6.1.1): con `--prueba`, va
/// al agua con patos más cercana y los fotografía junto al viajero;
/// luego, en agua honda, pone una acuática salvaje (el Guardián de la
/// bahía, #027), se le acerca nadando despacio, le da peces, mantiene H
/// hasta domarla y la saca con V. Cada vista se anuncia en `estado.txt`
/// (para la captura de afuera) y lo medido va a `medidas.txt`.
/// </summary>
public partial class DomaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>La especie que se doma (por número del Códice).</summary>
    public static long Species = 27;
    /// <summary>
    /// `--jinete 40,42,87,27`: en vez de la doma, el jinete montado en esas
    /// especies ([RiderPhoto], `criaturas.md` §7.3.7–§7.3.8).
    /// </summary>
    public static DartList<long> Riders;
    public static DomaPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _fedAt = -100.0;
    public double _logAt = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    /// <summary>Dónde flota el viajero (sobre el agua) y hacia dónde mira.</summary>
    public Vector3 _spot;
    /// <summary>Dónde flota el viajero (sobre el agua) y hacia dónde mira.</summary>
    public Vector3 _toward;
    public string _key;
    public Vector3 _duck;
    public bool _duckLogged = false;
    public bool _timed = false;
    public long _partyBefore = 0;
    public Vector3 _shore;
    public Vector3 _slideFrom;
    public Vector3 _slideDir;
    public double? _nearAt;
    public long _out = 0;
    public double _vMax = 0.0;
    public double _shiftMax = 0.0;
    public double _headSum = 0.0;
    public long _headN = 0;
    public double? _divedAt;
    public double? _surfacedAt;
    public Vector3 _anchor;
    public DartList<double> _ms;
    public string _lastShot;

    public struct CtorPrivate { }
    public DomaPhoto(CtorPrivate _)
    {
    }

    /// <summary>Arranca el recorrido (con su propio reloj: no engancha otro código).</summary>
    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new DomaPhoto(default(DomaPhoto.CtorPrivate));
        RiderPhoto rider = (Riders is null) ? (RiderPhoto)(null) : (RiderPhoto)(new RiderPhoto(Dir, Riders));
        DomaClaraPhoto clara = DomaClaraPhoto.On ? (DomaClaraPhoto)(new DomaClaraPhoto(Dir)) : (DomaClaraPhoto)(null);
        CuerposPhoto cuerpos = CuerposPhoto.On ? (CuerposPhoto)(new CuerposPhoto(Dir)) : (CuerposPhoto)(null);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            double step = D.Clamp((double)dt, 0.0, 0.1);
            bool going = (((cuerpos is { } t3_ ? t3_.Tick(step) : default(bool?)) ?? (clara is { } t2_ ? t2_.Tick(step) : default(bool?))) ?? (rider is { } t1_ ? t1_.Tick(step) : default(bool?))) ?? run._tick(step);
            if (!going)
            {
                t.Cancel();
            }
        });
    }

    public bool _tick(double dt)
    {
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return true;
        }
        var game = cc.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        // Encima de lo que haya en `onBuildFrame` (la obra pone su cámara en
        // cada paso y se engancha tarde): si alguien lo cambió, de nuevo.
        if (!_timed)
        {
            _timed = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t6_) t6_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o7_ => { o7_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var rider = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                // En 3.ª persona: en 1.ª no se dibuja el viajero.
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                var amb = WildAmbient.Live;
                var ducks = (amb is { } t8_ ? t8_.DuckWaterNear(rider.Position, 900.0) : default(Vector3));
                if (ducks is null)
                {
                    _log("Sin patos a < 900 u del inicio: salto a la doma.");
                    _phase = 3L;
                    return true;
                }
                var up = ducks.Normalized();
                var t = _tangent(up);
                _spot = _onWater(w, ducks + (t * 1.4));
                _toward = -t;
                _log(($"Patos a {D.ToStringAsFixed(ducks.DistanceTo(rider.Position), 0L)} u " + $"del inicio. Largo del pato: {D.S(Duck.Size)} u; viajero ~0,49 u."));
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                _float(game, speed: 0.0);
                if (_clock - _at < 7L)
                {
                    return true;
                }
                var spots = (WildAmbient.Live is { } t9_ ? t9_.DuckSpots : default(DartList<Vector3>)) ?? new DartList<Vector3>();
                if (spots.IsEmpty)
                {
                    if (_clock - _at > 20L)
                    {
                        _log("No aparecieron patos.");
                        _phase = 3L;
                    }
                    return true;
                }
                var me = rider.Position;
                var near = ((Vector3)(object)spots.First);
                foreach (var p in spots)
                {
                    if (p.DistanceTo(me) < near.DistanceTo(me))
                    {
                        near = p;
                    }
                }
                // Junto al pato (~3,4 u: más cerca se aleja nadando), mirándolo; la
                // cámara de costado.
                var up3 = near.Normalized();
                var away = me - near;
                away = away - (up3 * away.Dot(up3));
                if (away.Length2 < 1e-8)
                {
                    away = _tangent(up3);
                }
                away.Normalize();
                _spot = _onWater(w, near + (away * 3.4));
                _toward = -away;
                _duck = near;
                _log($"Pato a 3,4 u del viajero ({spots.Length} patos).");
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                _float(game, speed: 0.0);
                var me2 = rider.Position;
                var spots2 = (WildAmbient.Live is { } t10_ ? t10_.DuckSpots : default(DartList<Vector3>)) ?? new DartList<Vector3>();
                foreach (var p in spots2)
                {
                    if (p.DistanceTo(me2) < _duck.DistanceTo(me2))
                    {
                        _duck = p;
                    }
                }
                var up4 = me2.Normalized();
                var mid = (me2 + _duck) * 0.5;
                var side = (_duck - me2).Cross(up4);
                if (side.Length2 < 1e-8)
                {
                    side = _tangent(up4);
                }
                side.Normalize();
                double apart = _duck.DistanceTo(me2);
                _eye = mid + (side * (1.2 + 1.1 * apart)) + (up4 * (0.4 + 0.15 * apart));
                _look = mid + (up4 * 0.15);
                if (_clock - _at > 2L)
                {
                    _shot("patos_junto_al_viajero");
                    if ((_lastShot == "patos_junto_al_viajero") && (!_duckLogged))
                    {
                        _duckLogged = true;
                        _log(($"Pato a {D.ToStringAsFixed(_duck.DistanceTo(me2), 2L)} u al " + $"sacar la foto; cámara a {D.ToStringAsFixed(_eye.DistanceTo(me2), 1L)} " + $"u del viajero y a {D.Build(new DartList<string>(), l11_ =>
                        {
                            foreach (var p in spots2)
                            {
                                l11_.Add(D.ToStringAsFixed(_eye.DistanceTo(p), 1L));
                            }
                        }).Join(", ")} " + "u de los patos."));
                    }
                }
                if (_clock - _at > 3.5)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 3L;
                }
                break;
            case 3:
                // Agua honda (≥ 2,5 u) cerca: la acuática a media agua.
                var from = rider.Position;
                var deep = _deepWater(w, from, 3.5);
                _anchor = deep;
                if (deep is null)
                {
                    _log("Sin agua honda a < 1500 u.");
                    _write("estado.txt", "fin");
                    return false;
                }
                var up5 = deep.Normalized();
                var t2 = _tangent(up5);
                _toward = t2;
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == Species);
                var away2 = (deep + (t2 * 10.0)).Normalized();
                double floor = w.FloorRadius(away2);
                double surf = w.SurfaceRadius(away2);
                if ((!w.IsWater(away2)) || surf - floor < 2L)
                {
                    return _fail("El punto de la criatura no es hondo.");
                }
                _spot = _onWater(w, deep);
                _float(game, speed: 0.0);
                var at = away2 * (floor + 0.5 * (surf - floor));
                _key = cc.DebugSpawnWild(sp, at);
                _partyBefore = cc.Party.Party.Length;
                _log(($"{sp.Name} (#{sp.Number}, {(sp.Aquatic ? "acuática" : ("no " + "acuática"))}) a media agua, {D.ToStringAsFixed((surf - floor), 1L)} u " + "de hondo; el viajero a 10 u, nadando."));
                _phase = 4L;
                _at = _clock;
                break;
            case 4:
                // Se acerca nadando despacio (como el jugador) hasta ~4 u.
                (Vector3 Center, double Gap, bool Tamed, double Trust)? wild = cc.DebugWild(_key);
                if (wild is null)
                {
                    return _fail("La criatura se fue.");
                }
                double gap = wild.Value.Gap;
                _approach(game, wild.Value.Center, (gap > 4L) ? 1.2 : 0.0, dt);
                _frame(game, wild.Value.Center);
                _every("acercándose", wild.Value);
                if (gap < 5L && _clock - _at > 4L)
                {
                    _shot("pista");
                    _phase = 5L;
                    _at = _clock;
                }
                if (_clock - _at > 40L)
                {
                    return _fail("No llegó a 5 u.");
                }
                break;
            case 5:
                // Peces cada 10,5 s (la regla) y quieto a su lado.
                (Vector3 Center, double Gap, bool Tamed, double Trust)? wild2 = cc.DebugWild(_key);
                if (wild2 is null)
                {
                    return _fail("La criatura se fue.");
                }
                _approach(game, wild2.Value.Center, 0.0, dt);
                _frame(game, wild2.Value.Center);
                _every("confianza", wild2.Value);
                if (_clock - _fedAt > 10.5 && _clock - _at > 1.5)
                {
                    bool ok = cc.OfferFood(Food.Fish);
                    _fedAt = _clock;
                    _log(($"Pez: {(ok ? "lo comió" : "no lo tomó")} " + $"(confianza {D.ToStringAsFixed(cc.DebugWild(_key).Value.Trust, 0L)})."));
                }
                if (wild2.Value.Trust >= TrustRules.TameAt)
                {
                    _log($"3 corazones a los {D.ToStringAsFixed((_clock - _at), 0L)} s.");
                    _phase = 6L;
                    _at = _clock;
                }
                if (_clock - _at > 90L)
                {
                    return _fail("No llegó a 3 corazones.");
                }
                break;
            case 6:
                (Vector3 Center, double Gap, bool Tamed, double Trust)? wild3 = cc.DebugWild(_key);
                if (wild3 is null)
                {
                    return _fail("La criatura se fue.");
                }
                _approach(game, wild3.Value.Center, 0.0, dt);
                _frame(game, wild3.Value.Center);
                if (_clock - _at > 1.5)
                {
                    _shot("corazones");
                    _phase = 7L;
                    _at = _clock;
                }
                break;
            case 7:
                // Mantén H: se acerca nadando hasta su alcance.
                (Vector3 Center, double Gap, bool Tamed, double Trust)? wild4 = cc.DebugWild(_key);
                if (wild4 is not null)
                {
                    _approach(game, wild4.Value.Center, (wild4.Value.Gap > TrustRules.BondReach - 0.6) ? 1.0 : 0.0, dt);
                    _frame(game, wild4.Value.Center);
                    _every("mantén H", wild4.Value);
                }
                cc.SetBondHeld(true);
                if (cc.Party.Party.Length > _partyBefore)
                {
                    cc.SetBondHeld(false);
                    _log($"Domada a los {D.ToStringAsFixed((_clock - _at), 1L)} s de H.");
                    _phase = 8L;
                    _at = _clock;
                }
                if (_clock - _at > 30L)
                {
                    return _fail("H no la domó en 30 s.");
                }
                break;
            case 8:
                _float(game, speed: 0.0);
                if (_clock - _at > 0.35)
                {
                    _shot("domada");
                }
                if (_clock - _at > 4L)
                {
                    cc.DebugSummon(cc.Party.Party.Length - 1);
                    _log(($"V: afuera {((cc.Party.Out is { } t12_ ? t12_.Name : default(string)) ?? "nadie")} " + $"({(((((string Detail, string Line)?)(object)cc.Hud.Value) is { } t13_ ? t13_.Line : default(string)) ?? "")})."));
                    _phase = 9L;
                    _at = _clock;
                }
                break;
            case 9:
                _float(game, speed: 0.0);
                if (_clock - _at > 0.4)
                {
                    _shot("invocando");
                }
                if (_clock - _at > 4L)
                {
                    _shot("invocada");
                    _phase = 10L;
                    _at = _clock;
                }
                break;
            case 10:
                // Montada (E a su lado) y a bucear con C (§18.6).
                if (_clock - _at < 1.5)
                {
                    return true;
                }
                _eye = _look = null;
                game.FollowOverride(null, null, 0.0);
                cc.DebugMount();
                if (!cc.Riding)
                {
                    return _fail("No se pudo montar.");
                }
                _log($"Montado en {D.S((cc.Party.Out is { } t14_ ? t14_.Name : default(string)))}.");
                _phase = 11L;
                _at = _clock;
                break;
            case 11:
                // C mantenida: baja hasta el fondo de la bahía y se queda.
                var r2 = game.LocalState.Rider;
                var up6 = r2.Position.Normalized();
                double depth = game.FlightWorld.SurfaceRadius(up6) - r2.Position.Length;
                game.CrouchHeld = _clock - _at > 1L;
                _steer(game);
                if (r2.IsDiving && (_divedAt is null))
                {
                    _divedAt = _clock;
                    _log($"Bajo el agua a los {D.ToStringAsFixed((_clock - _at), 1L)} s.");
                }
                double? at3 = _divedAt;
                // Adentro de la burbuja, detrás y arriba del jinete.
                if ((at3 is not null) && _clock - at3.Value > 2L)
                {
                    var f = r2.Forward - (up6 * r2.Forward.Dot(up6));
                    if (f.Length2 > 1e-8)
                    {
                        f.Normalize();
                    }
                    double rad = cc.Bubble.Radius;
                    _eye = r2.Position - (f * (0.55 * rad)) + (up6 * (0.35 * rad));
                    _look = r2.Position + (f * 1.5);
                }
                if ((at3 is not null) && _clock - at3.Value > 3L)
                {
                    _shot("buceando_montado");
                }
                if ((at3 is not null) && _clock - at3.Value > 4L)
                {
                    var b = cc.Bubble;
                    _log(($"Burbuja: radio {D.ToStringAsFixed(b.Radius, 2L)} u, " + $"fundido {D.ToStringAsFixed(b.Fade, 2L)}, hondo " + $"{D.ToStringAsFixed(depth, 2L)} u."));
                    // De costado, fuera de la burbuja.
                    var side2 = _tangent(up6);
                    _eye = b.Center + (side2 * (b.Radius + 2.5)) + (up6 * 0.6);
                    _look = b.Center.Clone();
                    _phase = 12L;
                    _at = _clock;
                }
                if (_clock - _at > 25L)
                {
                    return _fail("No buceó.");
                }
                break;
            case 12:
                _holdDepth(game);
                if (_clock - _at > 1.5)
                {
                    _shot("burbuja_de_lado");
                }
                // Control: la misma vista con la burbuja en alfa 0.
                AirBubbleView.DebugZeroAlpha = _clock - _at > 2.2 && _clock - _at < 3L;
                if (_clock - _at > 2.7)
                {
                    _shot("control_alfa_cero");
                }
                if (_clock - _at > 3.2)
                {
                    // Raster con la burbuja (vista de montar) y sin ella.
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _ms = new DartList<double>();
                    _phase = 13L;
                    _at = _clock;
                }
                break;
            case 13:
                _holdDepth(game);
                if (_clock - _at > 5L)
                {
                    _logMs("con burbuja (cámara de montar)");
                    AirBubbleView.DebugHidden = true;
                    _ms = new DartList<double>();
                    _phase = 14L;
                    _at = _clock;
                }
                break;
            case 14:
                _holdDepth(game);
                if (_clock - _at > 5L)
                {
                    _logMs("sin burbuja (misma vista)");
                    AirBubbleView.DebugHidden = false;
                    game.CrouchHeld = false;
                    _phase = 15L;
                    _at = _clock;
                }
                break;
            case 15:
                // A la superficie: la burbuja se apaga con fundido.
                var r5 = game.LocalState.Rider;
                if ((!r5.IsDiving) && (_surfacedAt is null))
                {
                    _surfacedAt = _clock;
                }
                double? at2 = _surfacedAt;
                if ((at2 is not null) && _clock - at2.Value > 0.25)
                {
                    _shot("saliendo");
                }
                if ((at2 is not null) && _clock - at2.Value > 2L)
                {
                    _log($"Burbuja al salir: fundido {D.ToStringAsFixed(cc.Bubble.Fade, 2L)}.");
                    _phase = 16L;
                    _at = _clock;
                    _vMax = 0.0;
                }
                if (_clock - _at > 30L)
                {
                    return _fail("No salió a la superficie.");
                }
                break;
            case 16:
                // Vueltas nadando montado, a toda rapidez (§7.3.6).
                var r4 = game.LocalState.Rider;
                var up8 = r4.Position.Normalized();
                game.DebugBoost = true;
                game.DebugWalk = _circle(r4.Position, up8);
                _ride(game, cc);
                if (_clock - _at > 4L)
                {
                    _shot("nadando_montado");
                }
                if (_clock - _at > 6L)
                {
                    var side2 = up8.Cross(r4.Forward);
                    side2.Normalize();
                    _eye = r4.Position + (side2 * 6.0) + (up8 * 1.6) - (r4.Forward * 1.5);
                    _look = r4.Position + (r4.Forward * 1.5);
                }
                if (_clock - _at > 7.5)
                {
                    _shot("nadando_de_lado");
                }
                if (_clock - _at > 9L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _logRide("Vueltas (9 s, con Shift)");
                    var shore = _nearestLand(game.FlightWorld, r4.Position, 260.0);
                    if (shore is null)
                    {
                        return _fail("Sin orilla a < 260 u.");
                    }
                    _shore = shore;
                    _log(($"Orilla a {D.ToStringAsFixed(shore.DistanceTo(r4.Position), 0L)} u: " + "a toda rapidez hacia ella."));
                    _out = 0L;
                    _vMax = 0.0;
                    _phase = 17L;
                    _at = _clock;
                }
                break;
            case 17:
                // Derecho a la playa: debe frenar en la orilla sin salir.
                var r3 = game.LocalState.Rider;
                var up7 = r3.Position.Normalized();
                var to = _shore - r3.Position;
                to = to - (up7 * to.Dot(up7));
                double d = to.Length;
                game.DebugBoost = true;
                game.DebugWalk = to.Normalized();
                _ride(game, cc);
                if (!game.FlightWorld.IsWater(up7))
                {
                    _out++;
                }
                if (d < 12L && (_nearAt is null))
                {
                    _nearAt = _clock;
                }
                double? near2 = _nearAt;
                if ((near2 is not null) && _clock - near2.Value > 4L)
                {
                    _shot("contra_la_orilla");
                }
                if ((near2 is not null) && _clock - near2.Value > 5L)
                {
                    // De costado, desde el agua.
                    var along = up7.Cross(to.Normalized());
                    along.Normalize();
                    _eye = r3.Position + (along * 7.0) - (to.Normalized() * 3.0) + (up7 * 2.2);
                    _look = r3.Position + (to.Normalized() * 2.0);
                }
                if ((near2 is not null) && _clock - near2.Value > 6.5)
                {
                    _shot("orilla_de_lado");
                }
                if ((near2 is not null) && _clock - near2.Value > 7L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    var b = cc.DebugRidden;
                    double head = (b is null) ? -1.0 : game.FlightWorld.IsWater(b.HeadPosition.Normalized()) ? 1.0 : 0.0;
                    _log(($"Contra la orilla: a {D.ToStringAsFixed(d, 1L)} u del punto de " + $"tierra, rapidez {D.ToStringAsFixed(r3.Speed, 2L)} u/s, " + $"{((_out == 0) ? "nunca salió del agua" : $"SALIÓ {_out} cuadros")}, " + $"cabeza {((head == 1) ? "en el agua" : (head == 0) ? "EN TIERRA" : "?")}."));
                    _slideFrom = r3.Position.Clone();
                    _phase = 18L;
                    _at = _clock;
                }
                if (_clock - _at > 60L)
                {
                    return _fail("No llegó a la orilla.");
                }
                break;
            case 18:
                // En diagonal: se desliza a lo largo de la orilla.
                var r = game.LocalState.Rider;
                var up2 = r.Position.Normalized();
                // La dirección se fija al empezar (si no, mirando a un punto fijo
                // de la orilla, al deslizarse empuja cada vez más de frente).
                if (_slideDir is null)
                {
                    var to2 = _shore - r.Position;
                    to2 = to2 - (up2 * to2.Dot(up2));
                    to2.Normalize();
                    var along = up2.Cross(to2);
                    along.Normalize();
                    _slideDir = (to2 + along).Normalized();
                }
                var dir = _slideDir - (up2 * _slideDir.Dot(up2));
                game.DebugBoost = true;
                game.DebugWalk = dir.Normalized();
                _ride(game, cc);
                if (!game.FlightWorld.IsWater(up2))
                {
                    _out++;
                }
                if (_clock - _at > 3L)
                {
                    _shot("deslizando_por_la_orilla");
                }
                if (_clock - _at > 5L)
                {
                    game.DebugWalk = null;
                    game.DebugBoost = false;
                    _log(("En diagonal 5 s: se deslizó " + $"{D.ToStringAsFixed(r.Position.DistanceTo(_slideFrom), 1L)} u, " + $"{((_out == 0) ? "nunca salió del agua" : $"SALIÓ {_out} cuadros")}."));
                    _write("estado.txt", "fin");
                    _log("Fin.");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>Tangente a un círculo de 9 u alrededor del agua honda.</summary>
    public Vector3 _circle(Vector3 p, Vector3 up)
    {
        var to = _anchor - p;
        to = to - (up * to.Dot(up));
        double d = to.Length;
        if (d < 1e-6)
        {
            return _tangent(up);
        }
        to.Scale(1L / d);
        var side = up.Cross(to);
        return (side + (to * D.Clamp((double)((d - 9L) / 9L), -0.8, 0.8))).Normalized();
    }

    /// <summary>Rapidez, cuánto se corre lo dibujado y de la silla a la cabeza.</summary>
    public void _ride(WorldGame game, CreatureController cc)
    {
        var r = game.LocalState.Rider;
        _vMax = System.Math.Max(_vMax, System.Math.Abs(r.Speed));
        _shiftMax = System.Math.Max(_shiftMax, game.CreatureSeatShift.Length);
        var b = cc.DebugRidden;
        if (b is not null)
        {
            _headSum += b.HeadPosition.DistanceTo(r.Position);
            _headN++;
        }
    }

    public void _logRide(string what)
    {
        _log(($"{what}: rapidez máx {D.ToStringAsFixed(_vMax, 2L)} u/s, jinete corrido " + $"hasta {D.ToStringAsFixed(_shiftMax, 2L)} u de la física, cabeza a " + $"{D.ToStringAsFixed((_headSum / System.Math.Max((double)1L, (double)_headN)), 2L)} u del jinete."));
        _shiftMax = 0.0;
        _headSum = 0.0;
        _headN = 0L;
    }

    /// <summary>El punto de tierra más cerca de [from] (en anillos de 3 u).</summary>
    public Vector3 _nearestLand(FlightWorld w, Vector3 from, double most)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 3.0; r < most; r += 3L)
        {
            long n = System.Math.Max(8L, D.Ceil(((2L * System.Math.PI * r) / 3L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    return p * w.SurfaceRadius(p);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Sigue con C mantenida (sin C la flotación la sube y deja de
    /// bucear) y la dirige en círculo alrededor del agua honda: buceando
    /// nada sin parar, como el jugador que gira con el mouse.
    /// </summary>
    public void _holdDepth(WorldGame game)
    {
        game.CrouchHeld = true;
        _steer(game);
    }

    public void _steer(WorldGame game)
    {
        var r = game.LocalState.Rider;
        var up = r.Position.Normalized();
        var to = _anchor - r.Position;
        to = to - (up * to.Dot(up));
        double d = to.Length;
        if (d < 1e-6)
        {
            return;
        }
        to.Scale(1L / d);
        var side = up.Cross(to);
        Vector3 want = (d > 7L) ? to : ((side * 0.8) + (to * ((0.6 * d) / 7L)));
        if (want.Length2 < 1e-8)
        {
            return;
        }
        r.Forward = want.Normalized();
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

    public bool _fail(string why)
    {
        _log(why);
        _write("estado.txt", "fin");
        return false;
    }

    public void _every(string what, (Vector3 Center, double Gap, bool Tamed, double Trust) w)
    {
        if (_clock - _logAt < 1L)
        {
            return;
        }
        _logAt = _clock;
        _log(($"  {what}: borde a {D.ToStringAsFixed(w.Gap, 2L)} u, confianza " + $"{D.ToStringAsFixed(w.Trust, 1L)}"));
    }

    /// <summary>Quieto en [_spot] sobre el agua, mirando [_toward].</summary>
    public void _float(WorldGame game, double speed)
    {
        var rider = game.LocalState.Rider;
        var up = _spot.Normalized();
        rider.Position.SetFrom(_onWater(game.FlightWorld, _spot));
        var f = _toward - (up * _toward.Dot(up));
        if (f.Length2 > 1e-8)
        {
            rider.Forward = f.Normalized();
        }
        rider.Speed = speed;
        rider.Mode = MotionMode.Grounded;
        rider.InWater = true;
        rider.Afloat = true;
    }

    /// <summary>Nada hacia [target] a [speed] u/s (en planta), sobre el agua.</summary>
    public void _approach(WorldGame game, Vector3 target, double speed, double dt)
    {
        var up = _spot.Normalized();
        var to = target - _spot;
        to = to - (up * to.Dot(up));
        if (to.Length2 > 1e-8)
        {
            _toward = to.Normalized();
            if (speed > 0L)
            {
                _spot = _spot + (_toward * (speed * dt));
            }
        }
        _float(game, speed: speed);
    }

    /// <summary>
    /// Tercera persona: detrás y arriba del viajero, mirando entre él y la
    /// criatura.
    /// </summary>
    public void _frame(WorldGame game, Vector3 target)
    {
        var me = game.LocalState.Rider.Position;
        var up = me.Normalized();
        var mid = (me * 0.45) + (target * 0.55);
        var back = me - target;
        back = back - (up * back.Dot(up));
        if (back.Length2 < 1e-8)
        {
            back = _tangent(up);
        }
        back.Normalize();
        var side = up.Cross(back);
        side.Normalize();
        _eye = me + (back * 2.6) + (side * 1.1) + (up * 1.4);
        _look = mid + (up * 0.3);
    }

    public Vector3 _onWater(FlightWorld w, Vector3 p)
    {
        var d = p.Normalized();
        // Hundido hasta el pecho, como nadando de verdad: antes quedaba de pie
        // sobre el agua.
        var t = FlightTuning.Traveler;
        return d * (w.SurfaceRadius(d) + t.GroundOffset - t.SwimDepth);
    }

    /// <summary>El punto de agua con ≥ [depth] u de hondo más cerca de [from].</summary>
    public Vector3 _deepWater(FlightWorld w, Vector3 from, double depth)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 1500L; r += 12L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 12L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    continue;
                }
                double d = w.SurfaceRadius(p) - w.FloorRadius(p);
                if (d < depth)
                {
                    continue;
                }
                // Y que alrededor (12 u a los cuatro lados) también sea hondo: la
                // montura buceando nada sin parar y tiene que poder dar vueltas.
                bool open = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    var p2 = ((p * w.SurfaceRadius(p)) + (o * 12.0)).Normalized();
                    if ((!w.IsWater(p2)) || w.SurfaceRadius(p2) - w.FloorRadius(p2) < depth * 0.7)
                    {
                        open = false;
                        break;
                    }
                }
                if (!open)
                {
                    continue;
                }
                return p * w.SurfaceRadius(p);
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o15_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o15_.Normalize();
        return o15_;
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
