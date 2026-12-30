// Traducido de features/fishing/presentation/tension_photo.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-tension &lt;carpeta&gt;` (`pesca_y_cocina.md` §4.2.10): con
/// `--prueba`, se para en una orilla mirando al agua, saca la caña, lanza
/// y clava; en la pelea fija lo que jalas y la tensión y pasa por
/// izquierda, centro y derecha con tensión baja y alta (3.ª persona), el
/// cruce de derecha a izquierda (el rebote) y los dos lados en 1.ª
/// persona. Después pesca montado en el Guardián de la bahía (#027,
/// §4.2.11): pelea en 3.ª persona, espera meciéndose, avanza (guarda la
/// caña) y bucea (también). Cada vista se anuncia en `estado.txt` (el
/// script de afuera saca la foto) y lo medido va a `medidas.txt`.
/// </summary>
public partial class TensionPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static TensionPhoto _run;
    /// <summary>Las vistas de la pelea: (nombre, jalar, tensión, 1.ª persona).</summary>
    public static readonly DartList<(string, double, double, bool)> _views = DartList<(string, double, double, bool)>.Unmodifiable(new (string, double, double, bool)[]
    {
        ("0_sedal_flojo", 0.0, 0.1, false),
        ("1_izquierda_baja", -1.0, 0.25, false),
        ("2_centro_baja", 0.0, 0.25, false),
        ("3_derecha_baja", 1.0, 0.25, false),
        ("4_izquierda_alta", -1.0, 0.92, false),
        ("5_centro_alta", 0.0, 0.92, false),
        ("6_derecha_alta", 1.0, 0.92, false),
        ("7_cruce_a_la_izquierda", -1.0, 0.92, false),
        ("p3_tenso_de_lado", 1.0, 0.4, false),
        ("p3_flojo_con_viento", 0.0, 0.1, false),
        ("p3_pez_cerca_orilla", 0.0, 0.5, false),
        ("8_1a_izquierda_alta", -1.0, 0.92, true),
        ("9_1a_derecha_alta", 1.0, 0.92, true),
    });
    public const double _hold = 1.6;
    /// <summary>
    /// Lo que espera tras la foto antes de cambiar de vista: la captura
    /// llega unos cuadros tarde y si no salía la vista siguiente.
    /// </summary>
    public const double _settle = 0.6;
    /// <summary>
    /// Las vistas del sedal flojo duran más: se mide cuánto se mece el
    /// medio del sedal desde [_swayFrom] s (§4.2.15).
    /// </summary>
    public const double _swayHold = 3.4;
    /// <summary>
    /// Las vistas del sedal flojo duran más: se mide cuánto se mece el
    /// medio del sedal desde [_swayFrom] s (§4.2.15).
    /// </summary>
    public const double _swayFrom = 0.4;
    public Vector3 _swayRef;
    public double _swayMax = 0.0;
    public bool _brought = false;
    public double _lastP3Log = 0.0;
    public bool _swayLogged = false;
    public bool _calmLogged = false;
    public bool _placed = false;
    public double _shotT = 0.0;
    public double _swayLo = 1e9;
    public double _swayHi = -1e9;
    public long _onLand = 0;
    public long _fightTicks = 0;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _view = 0;
    public bool _leftFirst = false;
    public double _minLean = 0.0;
    // ── Pescar montado (§4.2.11) ──
    public double _bobMin = 1e9;
    // ── Pescar montado (§4.2.11) ──
    public double _bobMax = -1e9;
    // ── Pescar montado (§4.2.11) ──
    public double _summonAt = 0.0;
    public string _lastShot;

    public struct CtorPrivate { }
    public TensionPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new TensionPhoto(default(TensionPhoto.CtorPrivate));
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

    public static bool _loose(string name)
    {
        return DartString.StartsWith(name, "0_") || DartString.Contains(name, "flojo");
    }

    /// <summary>
    /// Cuánta agua le queda al pez hasta la orilla: de lado o hacia el
    /// jugador (u, hasta 2).
    /// </summary>
    public double _nearShore(FishingMinigame g)
    {
        System.Func<double, double, bool> can = g.CanSwim;
        if (can is null)
        {
            return 2.0;
        }
        double back = 2.0;
        for (long k = 1; k <= 8; k++)
        {
            if (!can(g.Distance - 0.25 * k, g.Lateral))
            {
                back = 0.25 * (k - 1);
                break;
            }
        }
        return System.Math.Min(back, System.Math.Min(g.Room(-1L), g.Room(1L)));
    }

    /// <summary>Cuánto cuelga y cuánto hilo sobra esperando (para el registro).</summary>
    public void _logLoose(string name, WildController wild, WorldGame game)
    {
        _log(($"{name}: a {D.ToStringAsFixed(wild.DebugLineLength, 1L)} u, cuelga " + $"{D.ToStringAsFixed(wild.DebugLineSag, 3L)} u, sobra " + $"{D.ToStringAsFixed(wild.DebugLineSlack, 3L)} u de hilo (viento " + $"{D.S((game.Weather is { } t1_ ? D.ToStringAsFixed(t1_.Wind.Strength, 2L) : default(string)))})."));
    }

    /// <summary>
    /// El medio del sedal respecto de la recta de la punta al corcho: lo
    /// que se mece el sedal, sin lo que se mueve el corcho con el pez.
    /// </summary>
    public void _sway(WildController wild, double t)
    {
        var m = wild.DebugLineOffset;
        if (m is null)
        {
            return;
        }
        if (t < _swayFrom)
        {
            _swayRef = null;
            _swayMax = 0.0;
            return;
        }
        var r = (_swayRef ??= m.Clone());
        _swayMax = System.Math.Max(_swayMax, m.DistanceTo(r));
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        var wild = WildController.Live;
        if ((camp is null) || (wild is null))
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        var w = game.FlightWorld;
        var rider = game.LocalState.Rider;
        var fishing = wild.Fishing;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                // A 3.ª persona con el acercamiento de siempre (no el tope: así
                // la ve quien pesca; `zoom(40)` repetido la alejaba al máximo).
                if (game.FirstPersonAmount > 0.01)
                {
                    if (!_leftFirst)
                    {
                        _leftFirst = true;
                        game.Zoom(1.0);
                    }
                    return true;
                }
                if (((bool)(object)camp.HudVisible.Value))
                {
                    camp.HudVisible.Value = false;
                }
                // Pies en seco (§4.2.15): antes salía una lengua de arena a ras
                // del mar, con agua detrás; las olas la tapaban y se veía parado
                // sobre el agua. De más exigente a menos.
                (Vector3, Vector3)? shore = default;
                foreach (var it2_ in DartList<(double, double, double)>.Unmodifiable(new (double, double, double)[]
                {
                    (0.25, 1.2, 1.5),
                    (0.2, 0.6, 2.0),
                    (0.15, 0.5, 2.5),
                }))
                {
                    double dry = it2_.Item1;
                    double deep = it2_.Item2;
                    double from = it2_.Item3;
                    shore = _shore(w, rider.Position, dry: dry, deep: deep, deepFrom: from);
                    if (shore is not null)
                    {
                        _log(($"Orilla: pies {D.S(dry)} u sobre el agua, honda {D.S(deep)} u desde " + $"{D.S(from)} u."));
                        break;
                    }
                }
                if (shore is null)
                {
                    return _fail("Sin orilla con agua honda a < 1500 u.");
                }
                var (at, toWater) = shore.Value;
                var d = at.Normalized();
                rider.Position.SetFrom(d * (w.SurfaceRadius(d) + 0.12));
                _log(("Orilla: los pies a " + $"{D.ToStringAsFixed((w.SurfaceRadius(d) - w.SurfaceRadius((at + (toWater * 2.5)).Normalized())), 2L)} " + $"u sobre el agua a 2,5 u; en el agua: {D.S(w.IsWater(d))}."));
                rider.Forward = toWater;
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                rider.Mode = MotionMode.Grounded;
                var inv = camp.Inventory;
                if (inv.Count(Items.Cana) == 0)
                {
                    inv.Add(Items.Cana, 1L);
                }
                long? slot = inv.BringToBar(Items.Cana, swapWith: () => D.L(camp.Selected.Value));
                if (slot is not null)
                {
                    camp.Select(slot.Value);
                }
                _next(1L);
                break;
            case 1:
                // Quieto mirando al agua; la cámara se pone detrás.
                game.DebugWalk = rider.Forward * 0.01;
                if (_clock - _at < 2.5)
                {
                    return true;
                }
                game.DebugWalk = null;
                wild.DebugCast(0.45);
                _next(2L);
                break;
            case 2:
                // Espera la picada (la adelanta con un pez de la población, §4.2.15)
                // y clava.
                if ((fishing.Phase == FishPhase.Waiting) && fishing.PhaseTime > 0.3)
                {
                    wild.DebugForceBite();
                }
                if ((fishing.Phase == FishPhase.Lost) || (fishing.Phase == FishPhase.Idle))
                {
                    return _fail($"Se perdió el lance: {D.S(fishing.LostReason)}.");
                }
                if (wild.DebugHook())
                {
                    _log($"Clavado a {D.ToStringAsFixed(fishing.Distance, 1L)} u.");
                    wild.DebugPull = 1.0;
                    wild.DebugTension = 0.92;
                    _next(3L);
                }
                else if (_clock - _at > 15L)
                {
                    return _fail("No picó en 15 s.");
                }
                break;
            case 3:
                if (!fishing.Fighting)
                {
                    return _fail("Se acabó la pelea antes de tiempo.");
                }
                var (name, pull, tension, first) = _views[_view];
                // El cruce empieza a la derecha (lo dejó la vista anterior).
                wild.DebugPull = pull;
                wild.DebugTension = tension;
                wild.DebugMood = _loose(name) ? FishMood.Tired : ((name == "p3_tenso_de_lado") ? (FishMood)(FishMood.Run) : (FishMood)(null));
                double t2 = _clock - _at;
                if (game.Weather is { } t3_) t3_.WindBaseOverride = DartString.Contains(name, "viento") ? (double?)(0.7) : (double?)(null);
                _sway(wild, t2);
                if (first && game.FirstPersonAmount < 0.5)
                {
                    game.Zoom(-40.0);
                    _at = _clock;
                    return true;
                }
                // Toda la pelea: ¿el pez pisó tierra alguna vez? (§4.2.15)
                _fightTicks++;
                if (wild.DebugFishOnLand)
                {
                    _onLand++;
                }
                if (name == "p3_pez_cerca_orilla")
                {
                    // Sin jalar: el pez elige su rumbo. La foto, con él cerca de la
                    // orilla (le queda poca agua hacia un lado).
                    wild.DebugPull = 0.0;
                    if (!_placed)
                    {
                        // Que empiece cerca de la orilla: la primera distancia con
                        // agua donde le queda poca hacia un lado.
                        _placed = true;
                        System.Func<double, double, bool> can = fishing.CanSwim;
                        (double, double) keep = (fishing.Distance, fishing.Lateral);
                        bool found = false;
                        for (double d2 = 2.0; d2 <= 8L && (!found); d2 += 0.25)
                        {
                            double lim = 0.5 + 0.35 * d2;
                            for (long k = 0; k <= ((2L * lim) / 0.25) && (!found); k++)
                            {
                                // De a 0,25 u hacia los dos lados: 0, +0,25, −0,25, …
                                double l = (D.IsOdd(k) ? 1L : -1L) * 0.25 * (D.DivInt((k + 1), 2));
                                if (System.Math.Abs(l) > lim)
                                {
                                    continue;
                                }
                                fishing.Distance = d2;
                                fishing.Lateral = l;
                                if ((can is not null) && can(d2, l) && _nearShore(fishing) < 0.75)
                                {
                                    found = true;
                                }
                            }
                        }
                        if (!found)
                        {
                            fishing.Distance = keep.Item1;
                            fishing.Lateral = keep.Item2;
                        }
                        _log(($"{name}: empieza a {D.ToStringAsFixed(fishing.Distance, 2L)} u, " + $"de lado {D.ToStringAsFixed(fishing.Lateral, 2L)} u " + $"(cerca de la orilla: {D.S(found)})."));
                    }
                    double room = _nearShore(fishing);
                    if (_lastShot == name)
                    {
                        if (t2 > _shotT + _settle)
                        {
                            _advance();
                        }
                    }
                    else if ((t2 > 0.6 && room < 1.2) || t2 > 8L)
                    {
                        _shotT = t2;
                        _shot(name);
                        _measure(name, wild);
                        _log(($"{name}: le queda {D.ToStringAsFixed(room, 2L)} u de agua hasta " + $"la orilla (de lado o hacia atrás; sin salida: {D.S(fishing.Cornered)}), a " + $"{D.ToStringAsFixed(fishing.Distance, 1L)} u, de lado " + $"{D.ToStringAsFixed(fishing.Lateral, 2L)} u."));
                    }
                    return true;
                }
                var aim = wild.DebugRodAim;
                bool crossing = DartString.StartsWith(name, "7_");
                if (crossing)
                {
                    _minLean = System.Math.Min(_minLean, aim.Lean);
                    // La foto, en lo más pasado de largo.
                    if (t2 > 0.05 && aim.Lean > _minLean + 0.01 && _minLean < (-1L))
                    {
                        _shot(name);
                        _measure(name, wild);
                        _advance();
                    }
                    if (t2 > _hold)
                    {
                        _shot(name);
                        _measure(name, wild);
                        _advance();
                    }
                    return true;
                }
                double done = _loose(name) ? _swayHold : _hold;
                if (t2 > done + _settle)
                {
                    _advance();
                }
                else if (t2 > done && (_lastShot != name))
                {
                    _shot(name);
                    _measure(name, wild);
                    if (_loose(name))
                    {
                        _log(($"{name}: el medio del sedal (respecto de la recta) se mece " + $"{D.ToStringAsFixed((_swayMax * 100L), 1L)} cm en " + $"{D.ToStringAsFixed((_swayHold - _swayFrom), 1L)} s (viento " + $"{D.S((game.Weather is { } t4_ ? D.ToStringAsFixed(t4_.Wind.Strength, 2L) : default(string)))})."));
                    }
                }
                break;
            case 4:
                if (_clock - _at > 1L)
                {
                    if (_fightTicks > 0)
                    {
                        _log(($"Pelea: el pez pisó tierra en {_onLand} de {_fightTicks} " + "cuadros."));
                        _fightTicks = 0L;
                    }
                    wild.DebugPull = null;
                    wild.DebugTension = null;
                    fishing.ReelIn();
                    if (game.FirstPersonAmount > 0.01)
                    {
                        game.Zoom(1.0);
                    }
                    if (game.Weather is { } t5_) t5_.WindBaseOverride = null;
                    _next(5L);
                }
                break;
            case 5:
                // Pesca v3 (§4.2.15): el sedal flojo esperando, con un lance corto
                // y uno largo; el largo, en calma y con viento fuerte. Sin picada.
                if (_clock - _at > 1L)
                {
                    wild.DebugNoBite = true;
                    if (game.Weather is { } t6_) t6_.WindBaseOverride = 0.0;
                    wild.DebugCast(0.1);
                    _next(6L);
                }
                break;
            case 6:
                double t3 = _clock - _at;
                if (fishing.Phase != FishPhase.Waiting)
                {
                    if (t3 > 3L)
                    {
                        return _fail("p3: el corcho no quedó esperando (corto).");
                    }
                    return true;
                }
                if (t3 > 5L)
                {
                    _shot("p3_flojo_corto");
                }
                if (t3 > 6.5)
                {
                    _logLoose("p3_flojo_corto", wild, game);
                    fishing.ReelIn();
                    _next(8L);
                }
                break;
            case 8:
                if (_clock - _at > 1.5)
                {
                    wild.DebugCast(1.0);
                    _swayLo = 1e9;
                    _swayHi = -1e9;
                    _brought = false;
                    _lastP3Log = 0.0;
                    _next(9L);
                }
                break;
            case 9:
                double t = _clock - _at;
                if (fishing.Phase != FishPhase.Waiting)
                {
                    if (t > 3L)
                    {
                        return _fail("p3: el corcho no quedó esperando (largo).");
                    }
                    return true;
                }
                // Calma hasta los 6 s; viento fuerte (1,0) de 6 a 13 s.
                if (game.Weather is { } t7_) t7_.WindBaseOverride = (t < 6L) ? (double?)(0.0) : (double?)(((t < 13L) ? (double?)(1.0) : (double?)(null)));
                if (t > 5.5 && t < 6L)
                {
                    _shot("p3_flojo_largo_calma");
                    if (!_calmLogged)
                    {
                        _calmLogged = true;
                        _logLoose("p3_flojo_largo_calma", wild, game);
                    }
                }
                double? side = wild.DebugLineSide;
                if ((side is not null) && t > 9L && t < 13L)
                {
                    _swayLo = System.Math.Min(_swayLo, side.Value);
                    _swayHi = System.Math.Max(_swayHi, side.Value);
                }
                if (t > 12.5 && t < 13L)
                {
                    _shot("p3_flojo_largo_viento");
                    if (!_swayLogged)
                    {
                        _swayLogged = true;
                        _logLoose("p3_flojo_largo_viento", wild, game);
                        _log(("p3_flojo_largo_viento: el medio del sedal, de lado, entre " + $"{D.ToStringAsFixed((_swayLo * 100L), 1L)} y " + $"{D.ToStringAsFixed((_swayHi * 100L), 1L)} cm en 4 s."));
                    }
                }
                if (t < 13.5)
                {
                    return true;
                }
                (long, double)? ap = wild.DebugApproaching;
                if (t - _lastP3Log >= 3L)
                {
                    _lastP3Log = t;
                    _log($"p3 {D.ToStringAsFixed(t, 0L)} s: {wild.DebugBaitState}.");
                }
                if ((ap is null) && t > 20L && (!_brought))
                {
                    _brought = true;
                    _log(("p3: ningún pez fue solo en 20 s (a ≤ 4 u: " + $"{wild.DebugFishNear(4.0)}); acerco uno a 2,5 u."));
                    long? id = wild.DebugBringFish(2.5);
                    _log($"p3: acercado {D.S(id)}; a ≤ 4 u ahora: {wild.DebugFishNear(4.0)}.");
                }
                if ((ap is not null) && ap.Value.Item2 < 1.6 && ap.Value.Item2 > 0.5)
                {
                    _shot("p3_pez_al_cebo");
                    _log(($"p3_pez_al_cebo: el pez {ap.Value.Item1} va al corcho a " + $"{D.ToStringAsFixed(ap.Value.Item2, 2L)} u, a los {D.ToStringAsFixed(t, 1L)} s; " + $"peces a ≤ 4 u: {wild.DebugFishNear(4.0)}, a ≤ 20 u: " + $"{wild.DebugFishNear(20.0)}."));
                    wild.DebugNoBite = false;
                    _next(7L);
                }
                else if (t > 50L)
                {
                    _log("p3: ningún pez llegó cerca del corcho.");
                    wild.DebugNoBite = false;
                    _next(7L);
                }
                break;
            case 7:
                // Que pique solo (sin forzar): cuánto tarda y quién.
                double t4 = _clock - _at;
                if (fishing.Phase == FishPhase.Bite)
                {
                    _log(($"p3: picó solo a los {D.ToStringAsFixed(t4, 1L)} s más, el pez " + $"{D.S(wild.DebugHookedId)} ({D.S((fishing.Fish is { } t8_ ? t8_.Def.Name : default(string)))}, " + $"{D.S((fishing.Fish is { } t9_ ? ((long?)t9_.SizeCm) : default(long?)))} cm)."));
                    fishing.ReelIn();
                    _next(10L);
                }
                else if ((fishing.Phase != FishPhase.Waiting) || t4 > 30L)
                {
                    _log(($"p3: no picó en {D.ToStringAsFixed(t4, 1L)} s (fase " + $"{fishing.Phase.EnumName})."));
                    fishing.ReelIn();
                    _next(10L);
                }
                break;
            default:
                return _mounted(game, wild, w, rider);
        }
        return true;
    }

    public bool _mounted(WorldGame game, WildController wild, FlightWorld w, FlightState rider)
    {
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return _fail("Sin criaturas.");
        }
        var fishing = wild.Fishing;
        double t = _clock - _at;
        switch (_phase)
        {
            case 10:
                if (game.FirstPersonAmount > 0.01)
                {
                    return true;
                }
                var deep = _deepWater(w, rider.Position, 3.0);
                if (deep is null)
                {
                    return _fail("Sin agua honda para montar.");
                }
                var up = deep.Normalized();
                var o10_ = rider;
                o10_.Position = up * (w.SurfaceRadius(up) + 0.12);
                o10_.Forward = _tangent(up);
                o10_.Speed = 0.0;
                o10_.Mode = MotionMode.Grounded;
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == 27);
                cc.Party.Add(new Companion(genome: CreatureGenome.Create(sp, 1L), name: sp.Name));
                cc.DebugSummon(cc.Party.Party.Length - 1);
                _next(11L);
                break;
            case 11:
                // La acuática sale nadando: se espera a que exista. Si el ave
                // estaba afuera, la primera vez solo la guarda: se vuelve a llamar.
                if (cc.DebugCompanion is null)
                {
                    if (t > 12L)
                    {
                        return _fail(($"No salió el Guardián (ave afuera {D.S(game.BirdOut)}, " + $"ocupada {D.S(game.BirdBusy)})."));
                    }
                    if (t - _summonAt > 2L)
                    {
                        _summonAt = t;
                        cc.DebugSummon(cc.Party.Party.Length - 1);
                    }
                    return true;
                }
                if (t < 3L)
                {
                    return true;
                }
                cc.DebugMount();
                if (!cc.Riding)
                {
                    return _fail("No se pudo montar al Guardián.");
                }
                _next(12L);
                break;
            case 12:
                if (t < 3L)
                {
                    return true;
                }
                _log(($"Montado: en una de agua {D.S(game.OnSwimMount)}, en el agua " + $"{D.S(rider.InWater)}, rapidez {D.ToStringAsFixed(System.Math.Abs(rider.Speed), 2L)} u/s."));
                wild.DebugCast(0.45);
                _next(13L);
                break;
            case 13:
                if ((fishing.Phase == FishPhase.Waiting) && fishing.PhaseTime > 0.3)
                {
                    wild.DebugForceBite();
                }
                if ((fishing.Phase == FishPhase.Lost) || (fishing.Phase == FishPhase.Idle))
                {
                    return _fail($"Montado: se perdió el lance: {D.S(fishing.LostReason)}.");
                }
                if (wild.DebugHook())
                {
                    var o11_ = wild;
                    o11_.DebugPull = 1.0;
                    o11_.DebugTension = 0.6;
                    _next(14L);
                }
                else if (t > 15L)
                {
                    return _fail("Montado: no picó en 15 s.");
                }
                break;
            case 14:
                if (t > _hold && t < _hold + 1L)
                {
                    _shot("10_montado_pelea");
                }
                if (t > _hold + 1L)
                {
                    _measure("10_montado_pelea", wild);
                    _log($"10_montado_pelea: {wild.DebugRodPose}.");
                    var o12_ = wild;
                    o12_.DebugPull = null;
                    o12_.DebugTension = null;
                    fishing.ReelIn();
                    _next(15L);
                }
                break;
            case 15:
                // Lanza de nuevo y espera sin tocar nada: la montura se mece.
                if (t < 1L)
                {
                    return true;
                }
                if (!fishing.Active)
                {
                    wild.DebugCast(0.45);
                }
                // Que no pique mientras se mide.
                wild.DebugNoBite = true;
                if (t > 3L)
                {
                    // Respecto del agua de aquí (no del radio: el agua no es plana).
                    var d = rider.Position.Normalized();
                    double r = rider.Position.Length - w.SurfaceRadius(d);
                    _bobMin = System.Math.Min(_bobMin, r);
                    _bobMax = System.Math.Max(_bobMax, r);
                }
                if (t > 7L)
                {
                    _shot("11_montado_esperando");
                    wild.DebugNoBite = false;
                    _log(($"11_montado_esperando: línea afuera {D.S(fishing.Active)}, " + $"caña visible {D.S(wild.DebugRodVisible)}, vaivén " + $"{D.ToStringAsFixed((_bobMax - _bobMin), 3L)} u, rapidez " + $"{D.ToStringAsFixed(System.Math.Abs(rider.Speed), 2L)} u/s; altura sobre el " + $"agua {D.ToStringAsFixed(_bobMin, 2L)}…{D.ToStringAsFixed(_bobMax, 2L)} " + $"u; {wild.DebugRodPose}."));
                    _next(16L);
                }
                break;
            case 16:
                // Avanza: la caña se guarda.
                game.DebugWalk = rider.Forward.Clone();
                if (t > 2.5)
                {
                    _shot("12_montado_avanza");
                    _log(("12_montado_avanza: rapidez " + $"{D.ToStringAsFixed(System.Math.Abs(rider.Speed), 2L)} u/s, línea afuera " + $"{D.S(fishing.Active)}, caña visible {D.S(wild.DebugRodVisible)}."));
                    game.DebugWalk = null;
                    _next(17L);
                }
                break;
            case 17:
                // Quieta otra vez, lanza y bucea con C: la caña se guarda.
                if (t < 2.5)
                {
                    return true;
                }
                if (t < 4L)
                {
                    if (!fishing.Active)
                    {
                        wild.DebugCast(0.45);
                    }
                    return true;
                }
                _log($"Antes de bucear: línea afuera {D.S(fishing.Active)}.");
                game.CrouchHeld = true;
                _next(18L);
                break;
            case 18:
                if (t > 2.5)
                {
                    _shot("13_montado_buceando");
                    _log(($"13_montado_buceando: buceando {D.S(rider.IsDiving)}, línea " + $"afuera {D.S(fishing.Active)}, caña visible {D.S(wild.DebugRodVisible)}."));
                    game.CrouchHeld = false;
                    _next(19L);
                }
                break;
            case 19:
                if (t > 3L)
                {
                    if (cc.Riding)
                    {
                        cc.TryMount();
                    }
                    return _end(game, wild);
                }
                break;
        }
        return true;
    }

    /// <summary>Agua de ≥ [depth] u de hondo con lo mismo a 10 u a los lados.</summary>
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
                if ((!w.IsWater(p)) || w.SurfaceRadius(p) - w.FloorRadius(p) < depth)
                {
                    continue;
                }
                bool open = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    var p2 = ((p * w.SurfaceRadius(p)) + (o * 10.0)).Normalized();
                    if ((!w.IsWater(p2)) || w.SurfaceRadius(p2) - w.FloorRadius(p2) < depth * 0.7)
                    {
                        open = false;
                        break;
                    }
                }
                if (open)
                {
                    return p * w.SurfaceRadius(p);
                }
            }
        }
        return null;
    }

    public void _advance()
    {
        _view++;
        _minLean = 0.0;
        _at = _clock;
        if (_view >= _views.Length)
        {
            _next(4L);
        }
    }

    public void _measure(string name, WildController wild)
    {
        var a = wild.DebugRodAim;
        string f(double v)
        {
            return D.ToStringAsFixed(v, 3L);
        }
        _log($"{name}: sedal cuelga {f(wild.DebugLineSag)} u.");
        _log(($"{name}: lado {f(a.Lean)}, tensión {f(a.Strain)}, sedal tenso " + $"{f(a.Taut)}, doblez {f(a.Bend(_clock))}, tronco giro " + $"{f(a.TorsoYaw)} incl {f(a.TorsoRoll)}, cámara giro " + $"{f(a.CamYaw)} incl {f(a.CamRoll)} rad."));
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public bool _end(WorldGame game, WildController wild)
    {
        var o13_ = wild;
        o13_.DebugPull = null;
        o13_.DebugTension = null;
        wild.Fishing.ReelIn();
        _write("estado.txt", "fin");
        _log("Fin.");
        return false;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o14_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o14_.Normalize();
        return o14_;
    }

    /// <summary>
    /// Un punto de tierra con agua de ≥ 1,2 u de hondo de 1,5 a 7 u hacia
    /// un lado (para lanzar ahí), y ese rumbo.
    /// </summary>
    public (Vector3, Vector3)? _shore(FlightWorld w, Vector3 from, double dry = -1000000000.0, double deep = 1.2, double deepFrom = 1.5)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 1500L; r += 6L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 6L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(p))
                {
                    continue;
                }
                var pt = p * w.SurfaceRadius(p);
                if (w.ObstaclePush(pt + (p * 0.12), 0.3) is not null)
                {
                    continue;
                }
                for (long j = 0; j < 8; j++)
                {
                    double ang = (j * System.Math.PI) / 4L;
                    var o = (t * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                    bool ok = true;
                    for (double s = deepFrom; s <= 7L && ok; s += 0.5)
                    {
                        var q = (pt + (o * s)).Normalized();
                        if ((!w.IsWater(q)) || w.SurfaceRadius(q) - w.FloorRadius(q) < deep)
                        {
                            ok = false;
                        }
                    }
                    // Orilla suave: detrás y a los lados (donde va la cámara de 3.ª
                    // y lo que se ve en 1.ª) nada más de 0,5 u sobre los pies. Al pie
                    // de un barranco la cámara subía a la cima y en 1.ª la pared
                    // tapaba la izquierda (fotos de 7b04e9e).
                    var side = up.Cross(o);
                    side.Normalize();
                    double @base = pt.Length;
                    // En seco: sobre el agua de adelante y con tierra detrás y a
                    // los lados (no una lengua de arena con agua del otro lado).
                    if (ok && dry > (-1e8))
                    {
                        if (@base - w.SurfaceRadius((pt + (o * deepFrom)).Normalized()) < dry)
                        {
                            ok = false;
                        }
                        foreach (var off in DartList<Vector3>.Of(new Vector3[] { (-o) * 1.0, (-o) * 2.5, side * 1.5, (-side) * 1.5 }))
                        {
                            if (ok && w.IsWater((pt + off).Normalized()))
                            {
                                ok = false;
                            }
                        }
                    }
                    foreach (var off in DartList<Vector3>.Of(new Vector3[]
                    {
                        (-o) * 1.0,
                        (-o) * 2.0,
                        (-o) * 3.0,
                        side * 1.5,
                        (-side) * 1.5,
                        (side - o) * 1.5,
                        ((-side) - o) * 1.5,
                    }))
                    {
                        if (!ok)
                        {
                            break;
                        }
                        var q = (pt + off).Normalized();
                        if (w.SurfaceRadius(q) - @base > 0.5)
                        {
                            ok = false;
                        }
                    }
                    if (ok)
                    {
                        return (pt, o);
                    }
                }
            }
        }
        return null;
    }

    public bool _fail(string why)
    {
        _log(why);
        _write("estado.txt", "fin");
        return false;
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
