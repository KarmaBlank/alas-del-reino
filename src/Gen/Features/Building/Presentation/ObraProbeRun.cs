// Traducido de features/building/presentation/obra_probe_run.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--prueba-obra [carpeta]` (`construccion.md` §7.2): con `--prueba`, al
/// cargar arma la obra de prueba delante del viajero, corre las
/// caminatas de [ObraProbe] sobre el terreno de verdad, escribe
/// `prueba_obra.txt` y pasa por cinco vistas fijas (la escalera de
/// costado, el viajero arriba, el viajero contra la pared y, con el
/// martillo y el bloque de piedra, el fantasma sobre el piso alto y contra
/// la pared: §7.4, que anota en `fantasma.txt`). Cuando cada
/// vista está lista escribe su nombre en `estado.txt` para que un script
/// de afuera saque la captura; al final, «fin». Después de la casa, las
/// vistas de v3 (`construccion_v3.md` §11): `v3_pilares` (una casa sobre
/// pilares), `v3_balcon` (un balcón de 3 celdas), `v3_techo45` (techo
/// de 45° con cumbrera y paredes diagonales) y `v3_ventanas` (una pared
/// de cada material con huecos abiertos) y `v3_copia` (esas paredes
/// elegidas con doble clic, copiadas y pegadas al lado), con lo medido en
/// `v3.txt`.
/// </summary>
public partial class ObraProbeRun
{
    public static readonly DartList<string> _views = DartList<string>.Unmodifiable(new string[]
    {
        "escalera_costado",
        "jugador_arriba",
        "contra_pared",
        "bloque_sobre_piso",
        "bloque_contra_pared",
    });
    // ── v3: apoyo y cimientos (`construccion_v3.md` §11, etapa 1) ──────
    public static readonly DartList<string> _v3Views = DartList<string>.Unmodifiable(new string[]
    {
        "v3_pilares",
        "v3_balcon",
        "v3_techo45",
        "v3_ventanas",
        "v3_copia",
        "v3_kit_fila",
        "v3_kit_cabana",
        "v3_aldea",
        "v3_plano_hobbit",
        "v3_plano_cabana",
        "v3_plano_ladrillo",
        "v3_plano_torre",
        "v3_apiladas",
    });
    public static readonly DartList<Blueprint> _v3Plans = DartList<Blueprint>.Of(new Blueprint[]
    {
        ObraProbe.PillarHouse,
        ObraProbe.Balcony,
        ObraProbe.SteepHouse,
        ObraProbe.HoledWalls,
        ObraProbe.HoledWalls,
        ObraProbe.KitCabin,
        ObraProbe.KitCabin,
        ObraProbe.HoledWalls,
        Blueprints.Of("hobbit"),
        Blueprints.Of("cabana"),
        Blueprints.Of("casa_ladrillo"),
        Blueprints.Of("torre"),
        ObraProbe.StackedWalls,
    });
    /// <summary>
    /// Lo que baja bajo su pie un cimiento sin máscara (el de las aldeas):
    /// el dibujo de siempre (2 niveles), no el máximo del choque.
    /// </summary>
    public const double _folkSink = 1.47;
    // ── El modo obra cerca de una fogata (`construccion_v3.md` §7.1) ───
    public static readonly DartList<string> _fireViews = DartList<string>.Unmodifiable(new string[] { "fogata_fuera", "fogata_dentro" });
    // ── La casa de un plano (§16, pendiente 1) ─────────────────────────
    public static readonly DartList<string> _houseViews = DartList<string>.Unmodifiable(new string[] { "casa_frente", "casa_lado", "casa_adentro" });
    public const string _housePlan = "casa_ladrillo";
    public readonly BuildingController C;
    /// <summary>Lo que dijo el fantasma en cada vista con el martillo (§7.4).</summary>
    public readonly DartList<string> _ghostLines = new DartList<string>();
    /// <summary>Qué pieza y qué lado debe tocar el fantasma de la vista actual.</summary>
    public (PieceRecord Piece, double Sx, double Sz)? _expect;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _view = -1;
    /// <summary>`--prueba-casas`: lo suyo ([_TownProbe]).</summary>
    public readonly TownNotes _town = new TownNotes();
    public bool _shot = false;
    public long? _base;
    public Vector3 _eye;
    public Vector3 _look;
    /// <summary>
    /// Dónde y cómo se armó la obra de prueba (va al final de
    /// `prueba_obra.txt`).
    /// </summary>
    public string _yardNote = "";
    // ── El cuadro peor, por etapa (§10 «Sin tirones», corrida 17) ──────
    public readonly DartStopwatch _gapWatch = new DartStopwatch();
    /// <summary>
    /// Cuándo llegó la foto de esta vista (s de la vista) y la de la
    /// anterior (reloj de pared).
    /// </summary>
    public double? _pngAt;
    public DartDateTime _lastPng;
    public DartDateTime _gapWhen;
    /// <summary>
    /// Memoria del proceso (RSS, MB) en el cuadro anterior y, del peor, la
    /// de antes y la de después: si baja de golpe, el GC soltó páginas.
    /// </summary>
    public long _rssPrev = 0;
    public long _gapRssBefore = 0;
    public long _gapRssAfter = 0;
    public double _gapWorst = 0.0;
    public double _gapAt = 0.0;
    public DartMap<string, double> _gapObras = new DartMap<string, double>();
    public DartMap<string, double> _gapGame = new DartMap<string, double>();
    public DartMap<string, double> _gapNext;
    public bool _gapWantNext = false;
    public long _v3 = 0;
    /// <summary>Las piezas de v3_ventanas (para copiarlas en v3_copia).</summary>
    public DartList<long> _holedIds = new DartList<long>();
    public readonly DartList<string> _v3Lines = new DartList<string>();
    public Vector3 _houseAhead2;
    /// <summary>Las piezas de v3_kit_fila (la cabaña se mira en la vista que sigue).</summary>
    public DartList<long> _kitMade = new DartList<long>();
    /// <summary>El centro de la obra de la vista v3 (para validar el encuadre).</summary>
    public Vector3 _v3Center;
    /// <summary>La hora de la captura de la vista (para esperar a la nueva).</summary>
    public DartDateTime _pngBefore;
    /// <summary>Dónde debe caer el fantasma del balcón (la 4.ª celda).</summary>
    public (double H, double X, double Z)? _v3Cell;
    /// <summary>El andamio de la vista v3 en curso (para limpiarlo si falla).</summary>
    public long? _v3Scaffold;
    /// <summary>La vista de la fogata (-1: sin empezar).</summary>
    public long _fireView = -1;
    public readonly DartList<string> _fireLines = new DartList<string>();
    public Vector3 _fireSpot;
    public Vector3 _fireAhead;
    /// <summary>Hacia dónde se levanta la casa (lejos de la obra) y su base.</summary>
    public Vector3 _houseAhead;
    public long? _houseBase;
    public readonly DartSet<long> _before = new DartSet<long>();
    public readonly DartList<string> _houseLines = new DartList<string>();
    public double _fpsSum = 0.0;
    public double _worst = 0.0;
    public long _fpsN = 0;
    /// <summary>Lo que choca de la obra sola, para la prueba.</summary>
    public readonly SceneryObstacles _solids = new SceneryObstacles();

    public ObraProbeRun(BuildingController c)
    {
        this.C = c;
    }

    public string _dir
    {
        get => BuildingController.ProbeDir ?? DartDirectory.Current.Path;
    }

    /// <summary>Un punto como latitud y longitud (grados) y su alto sobre el radio.</summary>
    public string _where(Vector3 p)
    {
        var d = p.Normalized();
        double lat = (System.Math.Asin(D.Clamp((double)d.Y, -1.0, 1.0)) * 180L) / System.Math.PI;
        double lon = (System.Math.Atan2(d.Z, d.X) * 180L) / System.Math.PI;
        return ($"lat {D.ToStringAsFixed(lat, 4L)}°, lon {D.ToStringAsFixed(lon, 4L)}° " + $"({D.ToStringAsFixed(p.X, 1L)}, {D.ToStringAsFixed(p.Y, 1L)}, " + $"{D.ToStringAsFixed(p.Z, 1L)})");
    }

    public void _gapReset()
    {
        _gapWorst = 0.0;
        _gapObras = new DartMap<string, double>();
        _gapGame = new DartMap<string, double>();
        _gapNext = null;
        _gapWantNext = false;
    }

    /// <summary>
    /// Mide el hueco entre este tick y el anterior (lo llenan el resto de
    /// aquel tick, su render, lo de fuera y el principio de este) y guarda,
    /// del peor de la vista, lo de las obras desde el anterior y las partes
    /// del juego de aquel tick y del siguiente.
    /// </summary>
    public void _gapSample()
    {
        double gap = (double)_gapWatch.ElapsedMicroseconds / 1000;
        var o1_ = _gapWatch;
        o1_.Reset();
        o1_.Start();
        var obras = ObraLaps.Take();
        long rss = DartProcessInfo.CurrentRss;
        long rssBefore = _rssPrev;
        _rssPrev = rss;
        if (_gapWantNext)
        {
            _gapNext = DartMap<string, double>.Of(C.Game.LastLaps);
            _gapWantNext = false;
        }
        // Desde 1 s después de armar: el peor cuadro del juego sale de
        // ventanas de 0,5 s y la prueba lo toma entre 1,5 y 3,5 s.
        if ((_phase != 6) || _shot || _clock - _at < 1L)
        {
            return;
        }
        if (gap > _gapWorst)
        {
            _gapWorst = gap;
            _gapAt = _clock - _at;
            _gapWhen = DartDateTime.Now();
            _gapRssBefore = rssBefore;
            _gapRssAfter = rss;
            _gapObras = obras;
            _gapGame = DartMap<string, double>.Of(C.Game.LastLaps);
            _gapNext = null;
            _gapWantNext = true;
        }
    }

    public static string _laps(DartMap<string, double> m, double min = 0.5)
    {
        var e = m.Entries.Where((DartMapEntry<string, double> e2) => DartString.StartsWith(((string)(object)e2.Key), "#") ? D.R(e2.Value) > 0L : D.R(e2.Value) >= min).ToList();
        e.Sort((DartMapEntry<string, double> a, DartMapEntry<string, double> b) => D.Compare(D.R(b.Value), D.R(a.Value)));
        return e.IsEmpty ? "—" : e.Map((System.Func<DartMapEntry<string, double>, string>)((DartMapEntry<string, double> e2) => $"{((string)(object)e2.Key)} {(D.ToStringAsFixed(D.R(e2.Value), DartString.StartsWith(((string)(object)e2.Key), "#") ? 0L : 1L))}")).Join(", ");
    }

    public static string _mb(long bytes)
    {
        return D.ToStringAsFixed(((double)bytes / (D.Shl(1L, 20))), 1L);
    }

    public string _gapLine()
    {
        var g = _gapGame;
        double tick = g.Get("tick") ?? 0.0;
        double render = g.Get("render") ?? 0.0;
        double obras = _gapObras.Entries.Where((DartMapEntry<string, double> e) => !DartString.StartsWith(((string)(object)e.Key), "#")).Fold(0.0, (double n, DartMapEntry<string, double> e) => n + D.R(e.Value));
        return ($"  cuadro peor medido aquí {D.ToStringAsFixed(_gapWorst, 1L)} ms a " + $"los {D.ToStringAsFixed(_gapAt, 2L)} s · obras y aldeas " + $"{D.ToStringAsFixed(obras, 1L)} ms [{(_laps(_gapObras, min: 0.2))}] · " + $"tick anterior {D.ToStringAsFixed(tick, 1L)} ms, render " + $"{D.ToStringAsFixed(render, 1L)} ms, fuera de tick y render (GC, " + $"eventos, isolate) ~{D.ToStringAsFixed(System.Math.Max((double)0L, _gapWorst - tick - render), 1L)} ms" + $"{(((_lastPng is not null) && (_gapWhen is not null)) ? $" · {D.ToStringAsFixed(((double)_gapWhen.Difference(_lastPng).InMilliseconds / 1000), 1L)} s después de llegar la foto anterior" : "")}" + $"\n    memoria del proceso (RSS): {_mb(_gapRssBefore)} MB antes del " + $"hueco, {_mb(_gapRssAfter)} MB después ({((_gapRssAfter >= _gapRssBefore) ? "+" : "")}{_mb(_gapRssAfter - _gapRssBefore)} MB)" + $"\n    juego en ese tick: [{(_laps(g, min: 2.0))}]" + $"\n    juego en el siguiente: [{(_laps(_gapNext ?? new DartMap<string, double>(), min: 2.0))}]");
    }

    public void Tick(double dt)
    {
        _clock += dt;
        if (BuildingController.TownProbe)
        {
            this._townTick();
            return;
        }
        _gapSample();
        switch (_phase)
        {
            case 0:
                // Espera a que el mundo cargue y el viajero esté parado.
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded))
                {
                    return;
                }
                // Donde está el viajero; si no cabe en ningún rumbo, en lugares
                // de alrededor (a 8 y 16 u): el terreno de verdad (voxels, cuevas)
                // puede tener un barranco justo ahí.
                DartList<string> log = new DartList<string>();
                var here = C._pos.Clone();
                string why = default;
                Vector3 used = default;
                var spots = DartList<Vector3>.Of(new Vector3[] { null });
                var hf = new BaseFrame(here, here.Normalized());
                foreach (double r in DartList<double>.Of(new double[] { 8.0, 16.0 }))
                {
                    for (long k = 0; k < 8; k++)
                    {
                        double a = (k * System.Math.PI) / 4L;
                        var d = hf.ToWorld(System.Math.Cos(a) * r, System.Math.Sin(a) * r).Normalized();
                        spots.Add(d * C.Game.FlightWorld.FloorRadius(d));
                    }
                }
                foreach (var spot in spots)
                {
                    why = C._hammer.BuildPlanAhead(ObraProbe.Blueprint, search: true, from: spot);
                    log.Add(($"{((spot is null) ? "donde está el viajero" : _where(spot))}: " + $"{(why ?? $"BIEN (rumbo +{C._hammer.LastHeading * 45}°)")}"));
                    if (why is not null)
                    {
                        log.AddAll(C._hammer.SearchLog.Map((System.Func<string, string>)((string l) => $"  {l}")));
                    }
                    else
                    {
                        used = spot;
                        break;
                    }
                }
                var head = $"semilla {D.S(C.Game.PlanetSeed)}, viajero en {_where(here)}";
                if (why is not null)
                {
                    _write("prueba_obra.txt", ($"Prueba de obra: no se pudo armar · {why}\n{head}\n" + $"{log.Join("\n")}\n"));
                    _write("estado.txt", "fin");
                    _phase = 9L;
                    return;
                }
                if (used is not null)
                {
                    _put(used);
                }
                _yardNote = $"{head}\n{log.Join("\n")}";
                _base = C._hammer.TestBase;
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // Que las piezas y sus choques entren al mundo.
                if (_clock - _at < 2L)
                {
                    return;
                }
                var b = C._state.Bases.GetN(_base);
                DartList<PieceRecord> pieces = (b is null) ? new DartList<PieceRecord>() : C._state.PiecesOf(b.Id).ToList();
                var w = C.Game.FlightWorld;
                // Solo lo que choca de la obra (sobre el terreno de verdad): un
                // árbol o una piedra que quedó adentro no es falla de la obra.
                if (b is not null)
                {
                    _door(b, pieces, false);
                }
                string text = (b is null) ? "Prueba de obra: no encontré la obra" : ObraProbe.Report(b, pieces, ground: w.FloorRadius, push: _solids.Push, setDoor: (bool open) => { _door(b, pieces, open); });
                _write("prueba_obra.txt", $"{text}\n{_yardNote}\n");
                C.Camp.Say(((string)(object)DartString.Split(text, "\n").First));
                _phase = 2L;
                _next();
                break;
            case 2:
                double t = _clock - _at;
                if ((!_shot) && t > 3L)
                {
                    _shot = true;
                    _noteGhost();
                    _write("estado.txt", _views[_view]);
                }
                else if (t > 5L)
                {
                    _next();
                }
                break;
            case 3:
                // La casa: la cámara ya mira hacia afuera; se proyecta y se
                // construye entera (§16, pendiente 1).
                if (_clock - _at < 1.5)
                {
                    return;
                }
                _houseBuild();
                break;
            case 4:
                double t2 = _clock - _at;
                // Mide los FPS mientras se mira la casa (los 2 s antes de la foto).
                if (t2 > 1.5 && t2 <= 3.5)
                {
                    _fpsSum += D.R(C.Game.Fps.Value);
                    _fpsN++;
                    _worst = System.Math.Max(_worst, D.R(C.Game.WorstFrameMs.Value));
                }
                if ((!_shot) && t2 > 3.5)
                {
                    _shot = true;
                    _noteHouse();
                    _write("estado.txt", _houseViews[_view]);
                }
                else if (t2 > 5.5)
                {
                    _houseNext();
                }
                break;
            case 5:
                // v3: la cámara ya mira hacia afuera; se proyecta y se construye.
                if (_clock - _at < 1.5)
                {
                    return;
                }
                // Una sola vez: si algo falla adentro se anota y se sigue (antes
                // una excepción dejaba la fase en 5 y se volvía a armar encima,
                // cuadro a cuadro, hasta chocar con su propio andamio).
                try
                {
                    _v3Build();
                }
                catch (System.Exception e)
                {
                    _v3Lines.Add($"FALLA {_v3Views[_v3]}: la prueba se cortó · {D.S(e)}");
                    _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
                    _v3Clear();
                    if (_v3 + 1 < _v3Views.Length)
                    {
                        _v3Start(_v3 + 1);
                    }
                    else
                    {
                        _finish();
                    }
                }
                break;
            case 6:
                double t3 = _clock - _at;
                if (t3 > 1.5 && t3 <= 3.5)
                {
                    _fpsSum += D.R(C.Game.Fps.Value);
                    _fpsN++;
                    _worst = System.Math.Max(_worst, D.R(C.Game.WorstFrameMs.Value));
                }
                if ((!_shot) && t3 > 3.5)
                {
                    _shot = true;
                    double avg = (_fpsN == 0) ? 0.0 : _fpsSum / _fpsN;
                    if (_v3 == 3)
                    {
                        _v3Lines.Add(("  variantes de pared con huecos en la vista: " + $"{((C._view is { } t2_ ? ((long?)t2_.VariantCount) : default(long?)) ?? 0)} (tope " + $"{BuildingView.MaxVariants})"));
                    }
                    _v3Lines.Add(($"{_v3Views[_v3]}: {D.ToStringAsFixed(avg, 1L)} FPS de " + $"media, peor cuadro {D.ToStringAsFixed(_worst, 1L)} ms; al " + $"anunciar la foto: {D.ToStringAsFixed(D.R(C.Game.Fps.Value), 0L)} FPS, " + $"peor {D.ToStringAsFixed(D.R(C.Game.WorstFrameMs.Value), 0L)} ms"));
                    // Dibujos (§10): cada malla en la escena es un dibujo por pase.
                    var v = C._view;
                    _v3Lines.Add(($"  mallas: obras {((v is { } t3_ ? ((long?)t3_.LiveMeshes) : default(long?)) ?? 0)} (unidas " + $"{((v is { } t4_ ? ((long?)t4_.FusedMeshes) : default(long?)) ?? 0)} de {((v is { } t5_ ? ((long?)t5_.FusedBases.Length) : default(long?)) ?? 0)} " + $"obras, variantes {((v is { } t6_ ? ((long?)t6_.VariantCount) : default(long?)) ?? 0)}), aldeas " + $"{((C.FolkMeshes is { } t7_ ? t7_() : default(long?)) ?? 0)}; {C._state.Bases.Length} obras, " + $"{C._state.Pieces.Length} piezas; último horneado " + $"{C.LastBakePieces} piezas en " + $"{D.ToStringAsFixed(C.LastBakeMs, 0L)} ms"));
                    _v3Lines.Add(_gapLine());
                    if (_v3 == 1)
                    {
                        _v3NoteGhost();
                    }
                    _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
                    var png = new DartFile(($"{_dir}{DartPlatform.PathSeparator}" + $"{_v3Views[_v3]}.png"));
                    _pngBefore = png.ExistsSync() ? (DartDateTime)(png.LastModifiedSync()) : (DartDateTime)(null);
                    _write("estado.txt", _v3Views[_v3]);
                }
                else if (_shot && (_pngAt is null) && ((t3 > 5.5 && _pngReady(_v3Views[_v3])) || t3 > 25L))
                {
                    // Espera la captura de afuera (hasta 20 s) antes de mover la
                    // cámara: la de v3_pilares salió tarde, con la cámara suelta.
                    _pngAt = t3;
                    _lastPng = DartDateTime.Now();
                }
                else if (_pngAt is var s8_ && s8_ is { } t9_ && t9_ is var at && (t3 > at + 1.5))
                {
                    // Y 1,5 s más (corrida 18): lo que la captura hace en la ventana
                    // del juego no cae en la medida de la vista siguiente.
                    _pngAt = null;
                    if (_v3 + 1 < _v3Views.Length)
                    {
                        _v3Start(_v3 + 1);
                    }
                    else
                    {
                        _finish();
                    }
                }
                break;
            case 7:
                _fireTick();
                break;
        }
    }

    /// <summary>
    /// Lleva al viajero a 13 u de la obra de prueba (la casa de pilares del
    /// lado opuesto a la de ladrillo, el balcón de costado), mirando hacia
    /// afuera: ahí se levanta el plano [k].
    /// </summary>
    public void _v3Start(long k)
    {
        _v3 = k;
        _gapReset();
        if (k == 6)
        {
            _v3KitCabin();
            return;
        }
        if (k == 7)
        {
            _v3Folk();
            return;
        }
        var b = C._state.Bases.GetN(_base);
        var ahead = _houseAhead;
        if ((b is null) || (ahead is null))
        {
            _finish();
            return;
        }
        var up = b.Center.Normalized();
        var left = up.Cross(ahead);
        left.Normalize();
        // Cada vista en su lugar (antes techo45, ventanas y copia salían del
        // mismo y quedaban pegadas: el doble clic las tomaba como una).
        // Los planos del juego (k ≥ 8), en rumbos de 45° entre los de antes,
        // más lejos (son más grandes).
        double turn = (((k - 8) * System.Math.PI) / 4L) + (System.Math.PI / 8L);
        Vector3 away = ((Vector3)(k switch
        {
            0 => -ahead,
            1 => left,
            2 => -left,
            3 => D.Also(((-left) - ahead), o10_ => { o10_.Normalize(); }),
            4 => D.Also((left - ahead), o11_ => { o11_.Normalize(); }),
            var c12_ when c12_ >= 8L => D.Also(((ahead * System.Math.Cos(turn)) + (left * System.Math.Sin(turn))), o13_ => { o13_.Normalize(); }),
            _ => D.Also((left + ahead), o15_ => { o15_.Normalize(); }),
        }));
        var spot = b.Center + (away * ((k >= 8) ? 24.0 : (k >= 3) ? 16.0 : 13.0));
        var d = spot.Normalized();
        var foot = d * C.Game.FlightWorld.FloorRadius(d);
        _put(foot);
        _houseAhead2 = away;
        _eye = foot + (d * 1.4);
        _look = foot + (away * 6.0) + (d * 0.2);
        C.Game.Zoom(0.0);
        // Sin el martillo: su fantasma tapaba la foto de v3_ventanas (el
        // balcón lo vuelve a tomar para su fantasma).
        _emptyHand();
        var o16_ = _before;
        o16_.Clear();
        o16_.AddAll(D.Build(new DartList<long>(), l17_ =>
        {
            foreach (var p in C._state.Pieces.Values)
            {
                l17_.Add(p.Id);
            }
        }));
        _phase = 5L;
        _at = _clock;
    }

    /// <summary>
    /// v3_aldea (§11): se para junto a la casa de aldea cercana cuyo
    /// cimiento de celda asoma más sobre el terreno y la mira de ese lado.
    /// Las casas de aldea no guardan lo que baja cada cimiento: se dibuja
    /// [_folkSink] bajo su pie, y nada debe quedar en el aire.
    /// </summary>
    public void _v3Folk()
    {
        var houses = (C.FolkHousesNear is { } t18_ ? t18_(C._pos) : default(DartList<(BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)>)) ?? new DartList<(BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)>();
        (BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)? best = default;
        double bestOut = -DartDouble.Infinity;
        (double H, string Type, double X, double Yaw, double Z)? bestFoot = default;
        foreach ((BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces) hs2 in houses)
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in hs2.Pieces)
            {
                // Cimiento de celda o, en loma alta, pilar (§8 de v3).
                if (!PillarDepth.Applies(p.Type))
                {
                    continue;
                }
                double @out = p.H + BuildGrid.Level - C._terrainH(hs2.Frame, p.X, p.Z);
                if (@out > bestOut)
                {
                    bestOut = @out;
                    best = hs2;
                    bestFoot = p;
                }
            }
        }
        (BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)? hs = best;
        (double H, string Type, double X, double Yaw, double Z)? foot = bestFoot;
        if ((hs is null) || (foot is null))
        {
            _v3Lines.Add(("FALLA v3_aldea: no hay casas de aldea con cimiento ni " + $"pilares cerca ({houses.Length} casas miradas)"));
            _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
            if (_v3 + 1 < _v3Views.Length)
            {
                _v3Start(_v3 + 1);
            }
            else
            {
                _finish();
            }
            return;
        }
        var f = hs.Value.Frame;
        double cx = 0.0;
        double cz = 0.0;
        long n = 0;
        long feet = 0;
        long posts = 0;
        long steps = 0;
        double worst = -DartDouble.Infinity;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in hs.Value.Pieces)
        {
            var d2 = Pieces.Of(p.Type);
            if ((d2 is null) || d2.IsPath)
            {
                continue;
            }
            cx += p.X;
            cz += p.Z;
            n++;
            if (p.Type == PlanSeat.StoneStep)
            {
                steps++;
            }
            if (!PillarDepth.Applies(p.Type))
            {
                continue;
            }
            bool post = PlanSeat.StiltTypes.Contains(p.Type);
            if (post)
            {
                posts++;
            }
            else
            {
                feet++;
            }
            // Lo que queda entre el fondo dibujado y el terreno (> 0: flota).
            double sink = post ? PillarDepth.Max : _folkSink;
            worst = System.Math.Max(worst, p.H - sink - C._terrainH(f, p.X, p.Z));
        }
        cx /= n;
        cz /= n;
        bool ok = worst <= 0.02;
        _v3Lines.Add(($"{(ok ? "BIEN" : "FALLA")} v3_aldea: {hs.Value.Name}, casa con " + $"{feet} cimientos, {posts} pilares y {steps} tramos de escalinata; " + $"el más alto asoma {D.ToStringAsFixed(bestOut, 2L)} u " + $"sobre el terreno; {(ok ? "ninguno flota" : $"uno flota {D.ToStringAsFixed(worst, 2L)} u")}" + $" (se dibujan {D.ToStringAsFixed(_folkSink, 2L)} u bajo su pie)"));
        // Del lado del cimiento que más asoma, a 5 u.
        double prefer = System.Math.Atan2(foot.Value.Z - cz, foot.Value.X - cx);
        var a = f.ToWorld(cx + System.Math.Cos(prefer) * 3.2, cz + System.Math.Sin(prefer) * 3.2);
        var d = a.Normalized();
        _put(d * C.Game.FlightWorld.FloorRadius(d));
        C.Game.Zoom(0.0);
        _emptyHand();
        _v3Aim(f, cx, cz, foot.Value.H + 0.2, 5.0, 1.0, prefer);
        _v3Center = f.ToWorld(cx, cz, 0.3);
        _v3NoteFrame();
        _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
        C.Game.Zoom(1.0);
        _phase = 6L;
        // La aldea se carga de a poco cerca de la cámara: 4 s más.
        _at = _clock + 4L;
        _shot = false;
        _fpsSum = 0.0;
        _fpsN = 0L;
        _worst = 0.0;
    }

    /// <summary>
    /// v3_kit_cabana (2b): la cabaña de troncos de v3_kit_fila de 3/4, desde
    /// atrás a la izquierda y un poco arriba: la fachada de atrás (puerta y
    /// ventana), la del costado (otra ventana) y las cuatro esquinas del
    /// techo a cuatro aguas.
    /// </summary>
    public void _v3KitCabin()
    {
        var pieces = D.Build(new DartList<PieceRecord>(), l19_ =>
        {
            foreach (long id in _kitMade)
            {
                if (C._state.Pieces[id] is { } t20_) l19_.Add(t20_);
            }
        });
        var corners = D.Build(new DartList<PieceRecord>(), l21_ =>
        {
            foreach (var p in pieces)
            {
                if (Pieces.RoofCorners.ContainsKey(p.Type))
                {
                    l21_.Add(p);
                }
            }
        });
        BuildBase b = pieces.IsEmpty ? (BuildBase)(null) : (BuildBase)(C._state.Bases[((PieceRecord)(object)pieces.First).Base]);
        if ((b is null) || (corners.Length != 4))
        {
            _v3Lines.Add(("FALLA v3_kit_cabana: no está la cabaña de v3_kit_fila " + $"({corners.Length} esquinas)"));
            _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
            if (_v3 + 1 < _v3Views.Length)
            {
                _v3Start(_v3 + 1);
            }
            else
            {
                _finish();
            }
            return;
        }
        var f = b.Frame;
        double cx = corners.Map((PieceRecord p) => p.X).Reduce((double a, double b2) => a + b2) / 4L;
        double cz = corners.Map((PieceRecord p) => p.Z).Reduce((double a, double b2) => a + b2) / 4L;
        double floor = ((PieceRecord)(object)corners.First).H;
        // Atrás (+z del plano) a la izquierda (−x), en el marco de la obra:
        // el plano se proyecta girado, así que se busca la dirección con la
        // puerta: del centro a la puerta, y de ahí hacia el costado con
        // ventana.
        var door = pieces.FirstWhere((PieceRecord p) => (Pieces.Frames.Get(p.Type) is { } t22_ ? t22_.Door : default(bool?)) ?? false, orElse: () => ((PieceRecord)(object)corners.First));
        var side = pieces.FirstWhere((PieceRecord p) => (Pieces.Frames.Get(p.Type) is not null) && (!(Pieces.Frames.Get(p.Type).Value.Door)) && System.Math.Abs((p.Yaw - door.Yaw)) > 0.5 && System.Math.Abs((System.Math.Abs((p.Yaw - door.Yaw)) - System.Math.PI)) > 0.5, orElse: () => door);
        double toDoor = System.Math.Atan2(door.Z - cz, door.X - cx);
        double toSide = System.Math.Atan2(side.Z - cz, side.X - cx);
        // El rumbo entre los dos (la bisectriz de las dos fachadas).
        double prefer = System.Math.Atan2(System.Math.Sin(toDoor) + System.Math.Sin(toSide), System.Math.Cos(toDoor) + System.Math.Cos(toSide));
        var spot = f.ToWorld(cx + System.Math.Cos(prefer) * 4.5, cz + System.Math.Sin(prefer) * 4.5);
        var d = spot.Normalized();
        _put(d * C.Game.FlightWorld.FloorRadius(d));
        C.Game.Zoom(0.0);
        _emptyHand();
        _v3Aim(f, cx, cz, floor + 0.5, 5.2, 2.4, prefer);
        _v3Center = f.ToWorld(cx, cz, floor + 0.5);
        _v3NoteFrame();
        _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
        C.Game.Zoom(1.0);
        _phase = 6L;
        _at = _clock;
        _shot = false;
        _fpsSum = 0.0;
        _fpsN = 0L;
        _worst = 0.0;
    }

    /// <summary>
    /// Pone la cámara a [dist] u de (x, z) del marco, a [rise] u sobre el
    /// terreno de donde queda, mirando (x, z, [lookH]). Prueba vueltas de
    /// a 45° desde [prefer] y se queda con la primera que ve la obra sin
    /// terreno ni rocas en medio (`construccion_v3.md` §11: la foto de
    /// v3_pilares salió tapada).
    ///
    /// Con [also], tampoco nada entre el ojo y esos puntos (las esquinas de
    /// un plano grande: en la corrida 15 una roca tapaba media casa de
    /// ladrillo y el centro se veía).
    /// </summary>
    public void _v3Aim(BaseFrame f, double x, double z, double lookH, double dist, double rise, double prefer, DartList<Vector3> also = null, DartList<double> turns = null, DartList<double> reach = null)
    {
        also ??= new DartList<Vector3>();
        reach ??= DartList<double>.Unmodifiable(new double[] { 1.0 });
        var target = f.ToWorld(x, z, lookH);
        Vector3 first = default;
        var tries = D.Build(new DartList<(double, double)>(), l23_ =>
        {
            foreach (double k in reach)
            {
                foreach (double t in turns ?? D.Build(new DartList<double>(), l24_ =>
                {
                    foreach (long k2 in DartList<long>.Of(new long[] { 0L, 1L, -1L, 2L, -2L, 3L, -3L, 4L }))
                    {
                        l24_.Add((k2 * System.Math.PI) / 4L);
                    }
                }))
                {
                    l23_.Add((t, k));
                }
            }
        });
        foreach (var it26_ in tries)
        {
            double turn = it26_.Item1;
            double k = it26_.Item2;
            double a = prefer + turn;
            double ex = x + System.Math.Cos(a) * dist * k;
            double ez = z + System.Math.Sin(a) * dist * k;
            double eh = System.Math.Max(C._terrainH(f, ex, ez) + rise, lookH + 0.3);
            var eye = f.ToWorld(ex, ez, eh);
            first ??= eye;
            // Las esquinas del lado del ojo (a las de atrás las tapa la casa).
            double mid = eye.DistanceTo(target);
            if (_clear(eye, target) && also.Every((Vector3 p) => eye.DistanceTo(p) > mid || _clear(eye, p, skip: 0.6, radius: 0.35)))
            {
                _eye = eye;
                _look = target;
                return;
            }
        }
        _eye = first;
        _look = target;
    }

    /// <summary>
    /// Si de [eye] se ve [target]: ni el terreno ni algo sólido (una roca,
    /// un árbol) en medio. Los últimos 2,6 u (la obra misma) no cuentan.
    /// </summary>
    public bool _clear(Vector3 eye, Vector3 target, double skip = 2.6, double radius = 0.15)
    {
        var w = C.Game.FlightWorld;
        var span = target - eye;
        double len = span.Length;
        const double step = 0.25;
        for (double t = step; t < len - skip; t += step)
        {
            var p = eye + (span * (t / len));
            var d = p.Normalized();
            if (p.Length < w.FloorRadius(d) + 0.05)
            {
                return false;
            }
            if (w.ObstaclePush(p, radius) is not null)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Anota si el centro de la obra queda en el encuadre: a menos de 15 u
    /// y a menos de 25° del centro de la vista, sin nada en medio.
    /// </summary>
    public void _v3NoteFrame()
    {
        var eye = _eye;
        var look = _look;
        var center = _v3Center;
        if ((eye is null) || (look is null) || (center is null))
        {
            return;
        }
        var to = center - eye;
        double dist = to.Length;
        var view = (look - eye);
        view.Normalize();
        double ang = (System.Math.Acos(D.Clamp((double)(to.Normalized().Dot(view)), -1.0, 1.0)) * 180L) / System.Math.PI;
        bool clear = _clear(eye, center);
        bool ok = dist < 15L && ang < 25L && clear;
        _v3Lines.Add(($"  {(ok ? "BIEN" : "FALLA")} encuadre: el centro de la obra " + $"a {D.ToStringAsFixed(dist, 1L)} u y {D.ToStringAsFixed(ang, 0L)}° del " + $"centro de la vista{(clear ? "" : ", tapado (terreno o roca)")}"));
    }

    /// <summary>
    /// La captura de [view] (la escribe el guion de afuera) ya está, más
    /// nueva que cuando se anunció la vista.
    /// </summary>
    public bool _pngReady(string view)
    {
        var f = new DartFile($"{_dir}{DartPlatform.PathSeparator}{view}.png");
        if (!f.ExistsSync())
        {
            return false;
        }
        var t = f.LastModifiedSync();
        var before = _pngBefore;
        return (before is null) || t.IsAfter(before);
    }

    /// <summary>
    /// Qué dice el martillo mirando más allá del balcón: rojo «Sin apoyo»
    /// en la 4.ª celda es lo esperado.
    /// </summary>
    public void _v3NoteGhost()
    {
        var a = C._hammer.Aim;
        (double H, double X, double Z)? want = _v3Cell;
        if ((a is null) || (want is null))
        {
            _v3Lines.Add("FALLA fantasma: el martillo no mira nada");
            return;
        }
        (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = a.Place;
        bool there = System.Math.Abs((p.X - want.Value.X)) < 0.1 && System.Math.Abs((p.Z - want.Value.Z)) < 0.1 && System.Math.Abs((p.H - want.Value.H)) < 0.01;
        bool red = a.Why == BuildState.NoSupport;
        _v3Lines.Add(($"{((there && red) ? "BIEN" : "FALLA")} fantasma: " + $"{(there ? "en la 4.ª celda" : ($"en x {D.ToStringAsFixed(p.X, 2L)}, z " + $"{D.ToStringAsFixed(p.Z, 2L)}, alto {D.ToStringAsFixed(p.H, 2L)}"))}, " + $"{((a.Why is null) ? "verde" : $"rojo: {D.S(a.Why)}")}"));
    }

    public void _v3Build()
    {
        var bp = _v3Plans[_v3];
        string copyNote = default;
        if (_v3 == 4)
        {
            // Etapa 4 (§7): doble clic en una pared de v3_ventanas (la obra
            // entera por apoyo), Ctrl+C y pegar delante con Enter.
            long? first = ((long?)(object)_holedIds.Where((a0) => C._state.Pieces.ContainsKey(a0)).FirstOrNullV());
            PieceRecord p = (first is null) ? (PieceRecord)(null) : (PieceRecord)(C._state.Pieces[first.Value]);
            BuildSupport sup2 = (p is null) ? (BuildSupport)(null) : (BuildSupport)(C._state.SupportOf(p.Base));
            DartSet<long> clicked = (p is null) ? new DartSet<long>() : ((sup2 is { } t27_ ? t27_.Connected(p.Id) : default(DartSet<long>)) ?? DartSet<long>.Of(new long[] { p.Id }));
            // El doble clic elige la obra de v3_ventanas y nada más (antes se
            // traía la casa del techo de 45° por los cimientos).
            var mine = D.Build(new DartSet<long>(), l28_ =>
            {
                foreach (long id in _holedIds)
                {
                    if (C._state.Pieces.ContainsKey(id))
                    {
                        l28_.Add(id);
                    }
                }
            });
            bool only = (clicked.Length == mine.Length) && clicked.ContainsAll(mine);
            _v3Lines.Add(($"  {(only ? "BIEN" : "FALLA")} doble clic: " + $"{clicked.Length} piezas (la obra tiene {mine.Length})"));
            // Se copia la obra de la prueba aunque el doble clic falle.
            var whole = mine;
            // La caja arrastrada desde arriba sobre la misma huella elige lo
            // mismo.
            if ((p is not null) && whole.IsNotEmpty)
            {
                double x0 = DartDouble.Infinity;
                double z0 = DartDouble.Infinity;
                double x1 = -DartDouble.Infinity;
                double z1 = -DartDouble.Infinity;
                foreach (long id in whole)
                {
                    var q = C._state.Pieces[id];
                    x0 = System.Math.Min(x0, q.X);
                    z0 = System.Math.Min(z0, q.Z);
                    x1 = System.Math.Max(x1, q.X);
                    z1 = System.Math.Max(z1, q.Z);
                }
                var box = C._state.PiecesInBox(p.Base, x0, z0, x1, z1);
                bool same = (box.Length == whole.Length) && box.ContainsAll(whole);
                _v3Lines.Add(($"  {(same ? "BIEN" : "FALLA")} caja arrastrada sobre la " + $"huella: {box.Length} piezas (doble clic: {whole.Length})"));
            }
            C._hammer._setSelection(whole);
            bool ok = C._hammer.CopySelection();
            var copied = C._hammer.Clipboard;
            copyNote = ($"  {((ok && (copied is not null)) ? "BIEN" : "FALLA")} copiar: " + $"{whole.Length} piezas elegidas (de {_holedIds.Length}), " + $"{((copied is { } t29_ ? ((long?)t29_.Pieces.Length) : default(long?)) ?? 0)} en el plano, " + $"{((copied is { } t30_ ? ((long?)t30_.Masks.Length) : default(long?)) ?? 0)} con huecos");
            C._hammer.ClearSelection();
            C._hammer.Plan = null;
            if (copied is not null)
            {
                bp = copied;
            }
        }
        _v3Stock(bp);
        _v3Scaffold = null;
        var why = C._hammer.BuildPlanAhead(bp, search: true);
        if (why is null)
        {
            _v3Scaffold = C._hammer.TestScaffold;
        }
        if (copyNote is not null)
        {
            _v3Lines.Add(copyNote);
        }
        long? @base = C._hammer.TestBase;
        BuildBase b = (@base is null) ? (BuildBase)(null) : (BuildBase)(C._state.Bases[@base.Value]);
        var made = D.Build(new DartList<PieceRecord>(), l31_ =>
        {
            foreach (var p in C._state.Pieces.Values)
            {
                if ((!_before.Contains(p.Id)) && (p.Base == @base))
                {
                    l31_.Add(p);
                }
            }
        });
        var name = _v3Views[_v3];
        if ((why is not null) || (b is null) || made.IsEmpty)
        {
            _v3Lines.Add(($"FALLA {name}: no se pudo poner «{bp.Name}» · " + $"{(why ?? "sin piezas")} (semilla {D.S(C.Game.PlanetSeed)}, viajero en " + $"{_where(C._pos)})"));
            _v3Lines.AddAll(C._hammer.SearchLog.Map((System.Func<string, string>)((string l) => $"  {l}")));
            _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
            _v3Clear();
            if (_v3 + 1 < _v3Views.Length)
            {
                _v3Start(_v3 + 1);
            }
            else
            {
                _finish();
            }
            return;
        }
        var f = b.Frame;
        var sup = C._state.SupportOf(b.Id);
        long loose = made.Where((PieceRecord p) => !((sup is { } t32_ ? t32_.Supported(p.Id) : default(bool?)) ?? true)).Length;
        long left = (C._state.Scaffolds.GetN(_v3Scaffold) is { } t33_ ? ((long?)t33_.Pending.Length) : default(long?)) ?? 0;
        _v3Lines.Add(($"{(((loose == 0) && (left == 0)) ? "BIEN" : "FALLA")} {name}: " + $"{made.Length} piezas, {loose} sin apoyo, {left} sin construir " + $"(rumbo +{C._hammer.LastHeading * 45}°)"));
        double gapOf(PieceRecord p)
        {
            return p.H - C._terrainH(f, p.X, p.Z);
        }
        if (_v3 == 4)
        {
            // La copia trae los huecos de cada pared.
            long same = 0;
            foreach (var p in made)
            {
                long? m = ObraProbe.HoleMasks.Get(p.Type);
                if ((m is not null) && (p.Mask == m.Value))
                {
                    same++;
                }
            }
            long want = ObraProbe.HoleMasks.Length;
            _v3Lines.Add(($"  {((same == want) ? "BIEN" : "FALLA")} pegar: {same} de " + $"{want} paredes con los mismos huecos que el original"));
        }
        if (_v3 == 3)
        {
            // Etapa 3 (§5): abre los huecos de cada pared por el pedido `hueco`.
            long done = 0;
            DartList<string> asked = new DartList<string>();
            foreach (var p in made)
            {
                long? m = ObraProbe.HoleMasks.Get(p.Type);
                if (m is null)
                {
                    continue;
                }
                C._request(new DartMap<string, object>
                {
                    { "k", "hueco" },
                    { "p", p.Id },
                    { "m", m.Value },
                    { "inv", new DartMap<string, long>() },
                    { "cofres", new DartMap<string, object>() },
                });
                long now = (C._state.Pieces[p.Id] is { } t34_ ? ((long?)t34_.Mask) : default(long?)) ?? 0;
                if (now == m.Value)
                {
                    done++;
                }
                asked.Add(($"{DartString.ToLowerCase(Pieces.Of(p.Type).Name)} " + $"{DartString.PadLeft(D.ToRadixString(WallHoles.Holes(m.Value), 2L), 16L, "0")}" + $"{((WallHoles.Glass(m.Value) != 0) ? " con vidrio" : "")}"));
            }
            _holedIds = D.Build(new DartList<long>(), l35_ =>
            {
                foreach (var p in made)
                {
                    l35_.Add(p.Id);
                }
            });
            long want = ObraProbe.HoleMasks.Length;
            _v3Lines.Add(($"  {((done == want) ? "BIEN" : "FALLA")} huecos: {done} de " + $"{want} paredes abiertas ({asked.Join("; ")})"));
            // Una fila entera: el anfitrión lo rechaza.
            var stone = made.FirstWhere((PieceRecord p) => p.Type == Pieces.ParedPiedra);
            long before = C._state.Pieces[stone.Id].Mask;
            C._request(new DartMap<string, object>
            {
                { "k", "hueco" },
                { "p", stone.Id },
                { "m", before | 0xF0 },
                { "inv", new DartMap<string, long>() },
                { "cofres", new DartMap<string, object>() },
            });
            bool kept = C._state.Pieces[stone.Id].Mask == before;
            _v3Lines.Add(($"  {(kept ? "BIEN" : "FALLA")} una fila entera abierta: " + $"{D.S(WallHoles.Why(stone.Type, before | 0xF0))}" + $"{(kept ? ", el anfitrión no la abre" : ", ¡se abrió!")}"));
        }
        if (_v3 == 5)
        {
            // El kit de 2b: lo que se armó de cada pieza nueva.
            long count(System.Func<string, bool> f2)
            {
                return made.Where((PieceRecord p) => f2(p.Type)).Length;
            }
            long corners = count(((a0) => Pieces.RoofCorners.ContainsKey(a0)));
            long doors = count((string t) => (Pieces.Frames.Get(t) is { } t36_ ? t36_.Door : default(bool?)) ?? false);
            long windows = count((string t) => !((Pieces.Frames.Get(t) is { } t37_ ? t37_.Door : default(bool?)) ?? true));
            var kinds = DartSet<string>.Of(new string[] { Pieces.Pared, Pieces.ParedTroncos, Pieces.ParedPiedra, Pieces.ParedSillar, Pieces.ParedLadrillo, Pieces.ParedAdobe });
            long walls = D.Build(new DartSet<string>(), l38_ =>
            {
                foreach (var p in made)
                {
                    if (kinds.Contains(p.Type))
                    {
                        l38_.Add(p.Type);
                    }
                }
            }).Length;
            bool ok = (corners == 4) && (doors == 1) && (windows == 2) && (walls == 6);
            _v3Lines.Add(($"  {(ok ? "BIEN" : "FALLA")} kit 2b: {corners} esquinas de " + $"techo, {doors} marco de puerta, {windows} de ventana; {walls} " + "materiales en la fila"));
        }
        if (_v3 == 0)
        {
            // Cuánto baja cada pilar hasta el terreno (en la ladera, distinto).
            var gaps = D.Build(new DartList<double>(), l39_ =>
            {
                foreach (var p in made)
                {
                    if (p.Type == Pieces.PilarPiedra)
                    {
                        l39_.Add(gapOf(p));
                    }
                }
            });
            gaps.Sort();
            if (gaps.IsNotEmpty)
            {
                _v3Lines.Add(($"  pilares: {gaps.Length}, del pie al terreno de " + $"{D.ToStringAsFixed(D.R(gaps.First), 2L)} a {D.ToStringAsFixed(D.R(gaps.Last), 2L)} " + $"u (se hunden hasta {D.ToStringAsFixed((2L * BuildGrid.Level + 0.2), 2L)})"));
                // Cada pilar es una pieza que baja justo hasta el terreno (§2.1):
                // lo que baja contra el hueco de verdad.
                double worst = 0.0;
                foreach (var p in made)
                {
                    if (p.Type != Pieces.PilarPiedra)
                    {
                        continue;
                    }
                    double off = System.Math.Abs((PillarDepth.DepthOf(p.Mask) - gapOf(p)));
                    worst = System.Math.Max(worst, (p.Mask == 0) ? DartDouble.Infinity : off);
                }
                _v3Lines.Add(($"  {((worst < 0.05) ? "BIEN" : "FALLA")} pilares de una " + "pieza hasta el suelo: el que más erra, por " + $"{(double.IsFinite(worst) ? D.ToStringAsFixed(worst, 3L) : "sin medir")} u"));
            }
        }
        else if (_v3 == 1)
        {
            // La 4.ª celda del balcón: un piso más allá del último, hacia
            // afuera de la pared (§4: la madera sale 3).
            var wall = made.FirstWhere((PieceRecord p) => p.Type == Pieces.ZocaloPiedra);
            double nx = -System.Math.Sin(wall.Yaw);
            double nz = System.Math.Cos(wall.Yaw);
            var floors = made.Where((PieceRecord p) => p.Type == Pieces.Suelo).ToList();
            double @out(PieceRecord p)
            {
                return (p.X - wall.X) * nx + (p.Z - wall.Z) * nz;
            }
            if (floors.Map(@out).Reduce(System.Math.Max) < (-floors.Map(@out).Reduce(System.Math.Min)))
            {
                nx = -nx;
                nz = -nz;
            }
            var last = floors.Reduce((PieceRecord a, PieceRecord b2) => (@out(a) >= @out(b2)) ? a : b2);
            const double cell = 0.7;
            double x4 = last.X + nx * cell;
            double z4 = last.Z + nz * cell;
            var w4 = C._state.SupportProblem(b.Id, Pieces.Suelo, x4, z4, 0.0, last.H);
            double s3 = (sup is { } t40_ ? t40_.Of(last.Id) : default(double?)) ?? 1.0;
            _v3Lines.Add(($"  3.ª celda: apoyo {D.ToStringAsFixed(s3, 2L)}; " + $"4.ª celda: {(w4 ?? "con apoyo (FALLA)")}"));
            // El martillo con el suelo, mirando la cara de afuera de la 3.ª
            // celda: el fantasma cae en la 4.ª y va rojo.
            _holdPiece(Pieces.Suelo);
            const double half = 0.35;
            double fx = last.X + nx * half;
            double fz = last.Z + nz * half;
            double sx = nz;
            double sz = -nx;
            _eye = f.ToWorld(fx + nx * 2.4 + sx * 1.2, fz + nz * 2.4 + sz * 1.2, last.H + 0.3);
            _look = f.ToWorld(fx, fz, last.H + 0.035);
            _v3Cell = (H: last.H, X: x4, Z: z4);
        }
        _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
        _write("v3.txt", $"{_v3Lines.Join("\n")}\n");
        // El centro de la obra y su piso.
        double cx = 0.0;
        double cz = 0.0;
        double top = -DartDouble.Infinity;
        double floor = DartDouble.Infinity;
        foreach (var p in made)
        {
            cx += p.X;
            cz += p.Z;
            top = System.Math.Max(top, p.H);
            floor = System.Math.Min(floor, p.H);
        }
        cx /= made.Length;
        cz /= made.Length;
        var away = _houseAhead2;
        double ox = away.Dot(f.East);
        double oz = away.Dot(f.North);
        // Del lado del viajero y de costado (como antes), o la vuelta que
        // primero vea la obra sin terreno ni rocas en medio.
        double prefer = System.Math.Atan2((-oz) + ox, (-ox) - oz);
        if (_v3 == 0)
        {
            // Bajo: se ven los pilares bajo el piso.
            double g = C._terrainH(f, cx, cz);
            _v3Aim(f, cx, cz, g + 0.6, 5.0, 0.9, prefer);
        }
        else if (_v3 == 2)
        {
            // Arriba: el techo de 45°, la cumbrera, un hastial y las diagonales.
            _v3Aim(f, cx, cz, floor + 1.0, 5.4, 2.4, prefer);
        }
        else if (_v3 == 5)
        {
            // De frente a la fila de materiales (la cabaña, en la vista que
            // sigue): el centro de la fila, no el de todo el plano.
            var row = DartSet<string>.Of(new string[] { Pieces.Pared, Pieces.ParedPiedra, Pieces.ParedSillar, Pieces.ParedLadrillo, Pieces.ParedAdobe });
            var walls = made.Where((PieceRecord p) => row.Contains(p.Type)).ToList();
            if (walls.IsNotEmpty)
            {
                cx = walls.Map((PieceRecord p) => p.X).Reduce((double a, double b2) => a + b2) / walls.Length;
                cz = walls.Map((PieceRecord p) => p.Z).Reduce((double a, double b2) => a + b2) / walls.Length;
                // Las 6 en fila: de la madera (x 0,5c) a la de adobe (5,5c).
                cx -= 0.3 * BuildGrid.Cell;
            }
            _kitMade = D.Build(new DartList<long>(), l41_ =>
            {
                foreach (var p in made)
                {
                    l41_.Add(p.Id);
                }
            });
            _v3Aim(f, cx, cz, floor + 0.4, 4.4, 0.9, (-System.Math.PI) / 2L);
        }
        else if (_v3 >= 8)
        {
            _v3PlanView(f, made, cx, cz, floor, top);
        }
        else if (_v3 >= 3)
        {
            // De frente a las paredes (del lado de los pisos), un poco arriba.
            _v3Aim(f, cx, cz, floor + 0.45, 4.2, 0.8, (-System.Math.PI) / 2L);
        }
        _v3Center = f.ToWorld(cx, cz, floor + 0.5);
        _v3NoteFrame();
        C.Game.Zoom(1.0);
        _phase = 6L;
        _at = _clock;
        _shot = false;
        _fpsSum = 0.0;
        _fpsN = 0L;
        _worst = 0.0;
    }

    /// <summary>
    /// Un plano del juego (etapa 5b, §8): lo que tiene del kit y del
    /// cimiento en `v3.txt`, y la foto de 3/4 desde el frente de la puerta
    /// (la bisectriz entre el frente y un costado) y un poco arriba.
    /// </summary>
    public void _v3PlanView(BaseFrame f, DartList<PieceRecord> made, double cx, double cz, double floor, double top)
    {
        long count(System.Func<string, bool> ok)
        {
            return made.Where((PieceRecord p) => ok(p.Type)).Length;
        }
        long blocks = count((string t) => (Pieces.Of(t) is { } t42_ ? t42_.Category : default(PieceCategory)) == PieceCategory.Blocks);
        long frames = count(((a0) => Pieces.Frames.ContainsKey(a0)));
        long logs = count((string t) => DartString.Contains(t, "troncos"));
        long sod = count((string t) => t == Pieces.TechoPasto);
        long feet = count((string t) => t == Pieces.CimientoPiedra);
        long posts = count(((a0) => PlanSeat.StiltTypes.Contains(a0)));
        long steps = count((string t) => t == PlanSeat.StoneStep);
        _v3Lines.Add(($"  {((blocks == 0) ? "BIEN" : "FALLA")} kit: {frames} marcos, " + $"{logs} de troncos, {sod} de techo de pasto, {blocks} bloques; " + $"{feet} cimientos, {posts} pilares, {steps} tramos de escalinata"));
        var door = made.Where((PieceRecord p) => (Pieces.Of(p.Type) is { } t43_ ? t43_.Use : default(PieceUse)) == PieceUse.Door);
        double prefer = (-System.Math.PI) / 2L;
        if (door.IsNotEmpty)
        {
            var d = ((PieceRecord)(object)door.First);
            double toDoor = System.Math.Atan2(d.Z - cz, d.X - cx);
            // 3/4 suave: 20° del frente hacia un costado (corrida 16: con 40° y
            // vueltas de 45° la de ladrillo salió de costado, del hastial).
            prefer = toDoor + 0.35;
        }
        double span = 0.0;
        foreach (var p in made)
        {
            span = System.Math.Max(span, System.Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Z - cz) * (p.Z - cz)));
        }
        double tall = top - floor;
        // Las cuatro esquinas de la huella, a media altura: que ninguna quede
        // tapada (corrida 15).
        double x0 = DartDouble.Infinity;
        double z0 = DartDouble.Infinity;
        double x1 = -DartDouble.Infinity;
        double z1 = -DartDouble.Infinity;
        foreach (var p in made)
        {
            x0 = System.Math.Min(x0, p.X);
            z0 = System.Math.Min(z0, p.Z);
            x1 = System.Math.Max(x1, p.X);
            z1 = System.Math.Max(z1, p.Z);
        }
        double midH = floor + System.Math.Min(0.8, tall / 2L);
        _v3Aim(f, cx, cz, floor + System.Math.Min(1.0, (tall / 2L) + 0.3), 3.2 + span * 1.3, 1.6 + tall * 0.25, prefer, turns: DartList<double>.Unmodifiable(new double[] { 0.0, 0.3, -0.3, -0.6, 0.6 }), reach: DartList<double>.Unmodifiable(new double[] { 1.0, 0.75, 1.3 }), also: DartList<Vector3>.Of(new Vector3[]
        {
            f.ToWorld(x0, z0, midH),
            f.ToWorld(x1, z0, midH),
            f.ToWorld(x0, z1, midH),
            f.ToWorld(x1, z1, midH),
        }));
    }

    /// <summary>
    /// Le da al viajero lo que pide el plano [bp] (y su cimiento) de sobra:
    /// la prueba mide la obra, no el inventario (con lo justo, el balcón no
    /// tenía piedra y el techo armaba 2 piezas).
    /// </summary>
    public void _v3Stock(Blueprint bp)
    {
        var inv = C.Inventory;
        var need = Blueprint.CostOf(bp.Pieces);
        foreach (var e in Pieces.Of(PlanSeat.StoneFooting).Cost.Entries)
        {
            need[((string)(object)e.Key)] = (need.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value) * 24;
        }
        DartList<string> @short = new DartList<string>();
        foreach (var e in need.Entries)
        {
            long want = D.L(e.Value) * 2 + 10;
            long have = inv.Count(((string)(object)e.Key));
            if (have >= want)
            {
                continue;
            }
            long lost = inv.Add(((string)(object)e.Key), want - have);
            if (lost > 0)
            {
                @short.Add($"{lost} {((string)(object)e.Key)}");
            }
        }
        if (@short.IsNotEmpty)
        {
            _v3Lines.Add($"  (la mochila no tuvo lugar para {@short.Join(", ")})");
        }
    }

    /// <summary>
    /// Lo que dejó una vista v3 que falló: su andamio y sus piezas (de
    /// arriba abajo), para que no estorben a la siguiente («Choca con otro
    /// andamio»).
    /// </summary>
    public void _v3Clear()
    {
        long? sc = _v3Scaffold;
        if ((sc is not null) && C._state.Scaffolds.ContainsKey(sc.Value))
        {
            C._request(new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", sc.Value } });
        }
        for (long pass = 0; pass < 6; pass++)
        {
            var left = D.Build(new DartList<PieceRecord>(), l44_ =>
            {
                foreach (var p in C._state.Pieces.Values)
                {
                    if (!_before.Contains(p.Id))
                    {
                        l44_.Add(p);
                    }
                }
            });
            left.Sort((PieceRecord a, PieceRecord b) => D.Compare(b.H, a.H));
            if (left.IsEmpty)
            {
                break;
            }
            foreach (var p in left)
            {
                C._request(new DartMap<string, object> { { "k", "desarmar" }, { "i", p.Id } });
            }
        }
    }

    public void _finish()
    {
        // Antes de cerrar, el modo obra cerca de una fogata (§7.1).
        if (_fireView < 0)
        {
            _fireStart(0L);
            return;
        }
        _eye = _look = null;
        C.Game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
        _phase = 9L;
    }

    /// <summary>
    /// fogata_fuera: el viajero lejos (a más de 40 u) de toda fogata.
    /// fogata_dentro: ahí mismo, con una fogata a 3 u.
    /// </summary>
    public void _fireStart(long k)
    {
        _fireView = k;
        _at = _clock;
        _shot = false;
        _pngAt = null;
        _eye = _look = null;
        if (((bool)(object)C.Active.Value))
        {
            C.ToggleBuild();
        }
        _holdBlock();
        var up = C._pos.Normalized();
        var hf = new BaseFrame(C._pos.Clone(), up);
        if (k == 0)
        {
            // Un lugar sin fogatas a 40 u: donde está o más lejos, en 8 rumbos.
            Vector3 spot = default;
            var fires = C._fires.ToList();
            foreach (double r in DartList<double>.Of(new double[] { 0.0, 60.0, 120.0, 240.0, 480.0 }))
            {
                for (long i = 0; i < ((r == 0) ? 1L : 8L); i++)
                {
                    double a = (i * System.Math.PI) / 4L;
                    var d = hf.ToWorld(System.Math.Cos(a) * r, System.Math.Sin(a) * r).Normalized();
                    var at = d * C.Game.FlightWorld.FloorRadius(d);
                    if (BuildFire.Nearest(fires, at) is null)
                    {
                        spot = at;
                        break;
                    }
                }
                if (spot is not null)
                {
                    break;
                }
            }
            if (spot is null)
            {
                _fireLines.Add("FALLA fogata_fuera: no hay lugar sin fogata a 40 u");
                _write("fogata.txt", $"{_fireLines.Join("\n")}\n");
                _finish();
                return;
            }
            _put(spot);
            _fireSpot = spot;
            var f = new BaseFrame(spot, spot.Normalized());
            var o45_ = (f.ToWorld(1.0, 0.0) - spot);
            o45_.Normalize();
            _fireAhead = o45_;
        }
        else
        {
            // La fogata a 3 u, delante.
            var spot = _fireSpot;
            var ahead = _fireAhead;
            var d = (spot + (ahead * 3.0)).Normalized();
            C.Camp.PlaceForProbe(Items.Fogata, d * C.Game.FlightWorld.FloorRadius(d));
        }
        _phase = 7L;
    }

    public void _fireTick()
    {
        double t = _clock - _at;
        var name = _fireViews[_fireView];
        if ((!_shot) && t > 2L)
        {
            _shot = true;
            _fireCheck(name);
            var spot = _fireSpot;
            var ahead = _fireAhead;
            var up = spot.Normalized();
            var side = up.Cross(ahead);
            side.Normalize();
            _eye = spot - (ahead * 3.0) + (side * 2.0) + (up * 2.2);
            _look = spot + (ahead * 1.5) + (up * 0.3);
            var png = new DartFile($"{_dir}{DartPlatform.PathSeparator}{name}.png");
            _pngBefore = png.ExistsSync() ? (DartDateTime)(png.LastModifiedSync()) : (DartDateTime)(null);
            _write("estado.txt", name);
        }
        else if (_shot && (_pngAt is null) && ((t > 4.5 && _pngReady(name)) || t > 25L))
        {
            _pngAt = t;
            _lastPng = DartDateTime.Now();
        }
        else if (_pngAt is var s46_ && s46_ is { } t47_ && t47_ is var at && (t > at + 1.5))
        {
            _pngAt = null;
            if (_fireView + 1 < _fireViews.Length)
            {
                _fireStart(_fireView + 1);
            }
            else
            {
                _finish();
            }
        }
    }

    /// <summary>Aprieta B y V como el jugador y anota si el modo obra se abrió.</summary>
    public void _fireCheck(string name)
    {
        var near = C.FireNear;
        double? dist = (near is { } t48_ ? t48_.DistanceTo(C._pos) : default(double?));
        bool live = C._hammer.Live;
        C.ToggleBuild();
        bool inB = ((bool)(object)C.Active.Value);
        var cam = "";
        if (inB)
        {
            // La cámara llevada a 80 u de la fogata vuelve a su esfera.
            var fire = C._fireAt;
            var away = (C._camEye - fire);
            away.Normalize();
            C._camEye.SetFrom(fire + (((away.Length2 > 0L) ? away : fire.Normalized()) * 80.0));
            C._clampCam();
            double r = C._camEye.DistanceTo(fire);
            cam = $", cámara llevada a 80 u queda a {D.ToStringAsFixed(r, 1L)} u";
            if (r > BuildFire.Reach + 0.05)
            {
                cam += " (FALLA: sale de la esfera)";
            }
            C.ToggleBuild();
        }
        C.HammerKey(LogicalKeyboardKey.KeyV, shift: false, ctrl: false);
        bool sel = C._hammer.Selecting;
        if (sel)
        {
            C.HammerKey(LogicalKeyboardKey.KeyV, shift: false, ctrl: false);
        }
        bool want = _fireView == 1;
        bool ok = live && (inB == want) && (sel == want) && (!DartString.Contains(cam, "FALLA"));
        _fireLines.Add(($"{(ok ? "BIEN" : "FALLA")} {name}: fogata más cercana " + $"{((dist is null) ? "a más de 40 u" : $"a {D.ToStringAsFixed(dist.Value, 1L)} u")}" + $"; martillo {(live ? "en la mano" : "NO en la mano")}; B " + $"{(inB ? "abre la cámara libre" : "no abre (aviso)")}; V " + $"{(sel ? "selecciona" : "no selecciona (aviso)")}{cam}"));
        _write("fogata.txt", $"{_fireLines.Join("\n")}\n");
    }

    /// <summary>
    /// El viajero a 9 u de la obra, del lado opuesto a la cerca, mirando
    /// hacia afuera: ahí va la casa.
    /// </summary>
    public void _houseStart(BuildBase b, PieceRecord wall)
    {
        var f = b.Frame;
        var w = f.ToWorld(wall.X, wall.Z, wall.H);
        var away = w - b.Center;
        away.Sub(f.Up * away.Dot(f.Up));
        if (away.Length2 < 1e-6)
        {
            away = f.East.Clone();
        }
        away.Normalize();
        var spot = b.Center + (away * 9.0);
        var d = spot.Normalized();
        var foot = d * C.Game.FlightWorld.FloorRadius(d);
        _put(foot);
        _houseAhead = away;
        _eye = foot + (d * 1.4);
        _look = foot + (away * 6.0) + (d * 0.2);
        var o49_ = _before;
        o49_.Clear();
        o49_.AddAll(D.Build(new DartList<long>(), l50_ =>
        {
            foreach (var p in C._state.Pieces.Values)
            {
                l50_.Add(p.Id);
            }
        }));
        _phase = 3L;
        _at = _clock;
    }

    public void _houseBuild()
    {
        var bp = Blueprints.Of(_housePlan);
        string why = (bp is null) ? "no está el plano" : C._hammer.BuildPlanAhead(bp);
        long? @base = C._hammer.TestBase;
        var made = D.Build(new DartList<PieceRecord>(), l51_ =>
        {
            foreach (var p in C._state.Pieces.Values)
            {
                if (!_before.Contains(p.Id))
                {
                    l51_.Add(p);
                }
            }
        });
        var sc = C._state.Scaffolds.GetN(C._hammer.TestScaffold);
        long left = (sc is null) ? 0L : sc.Pending.Length;
        _houseLines.Add((why is not null) ? $"FALLA casa: no se pudo poner el plano «{_housePlan}» · {why}" : ($"{((left == 0) ? "BIEN" : "FALLA")} casa: {made.Length} piezas " + $"construidas{((left == 0) ? "" : $", {left} sin construir")}"));
        _write("casa.txt", $"{_houseLines.Join("\n")}\n");
        if ((why is not null) || made.IsEmpty || (@base is null))
        {
            _finish();
            return;
        }
        _houseBase = @base.Value;
        C.Game.Zoom(1.0);
        // 3.ª persona: el viajero se ve junto a la casa.
        // Sin el martillo: su fantasma taparía la vista de adentro.
        C.Camp.Select(0L);
        _phase = 4L;
        _view = -1L;
        _houseNext();
    }

    public void _houseNext()
    {
        _view++;
        _at = _clock;
        _shot = false;
        _fpsSum = 0.0;
        _fpsN = 0L;
        _worst = 0.0;
        var b = C._state.Bases.GetN(_houseBase);
        var ahead = _houseAhead;
        var made = D.Build(new DartList<PieceRecord>(), l52_ =>
        {
            foreach (var p in C._state.Pieces.Values)
            {
                if ((!_before.Contains(p.Id)) && (p.Base == _houseBase))
                {
                    l52_.Add(p);
                }
            }
        });
        if (_view >= _houseViews.Length && (ahead is not null))
        {
            _v3Start(0L);
            return;
        }
        if (_view >= _houseViews.Length || (b is null) || (ahead is null) || made.IsEmpty)
        {
            _finish();
            return;
        }
        // El centro y el alto de la casa, en el marco de su base; la puerta
        // dice dónde está el frente y a qué alto está el piso.
        double x = 0.0;
        double z = 0.0;
        double top = 0.0;
        foreach (var p in made)
        {
            x += p.X;
            z += p.Z;
            top = System.Math.Max(top, p.H);
        }
        x /= made.Length;
        z /= made.Length;
        var door = ((PieceRecord)(object)made.Where((PieceRecord p) => p.Def.Use == PieceUse.Door).FirstOrNull);
        var f = b.Frame;
        double ox = ahead.Dot(f.East);
        double oz = ahead.Dot(f.North);
        double floor = made.Map((PieceRecord p) => p.H).Reduce(System.Math.Min);
        double dx = x;
        double dz = z;
        if (door is not null)
        {
            floor = door.H;
            dx = door.X;
            dz = door.Z;
            // Hacia afuera: la normal de la puerta, del lado contrario al centro.
            double nx = -System.Math.Sin(door.Yaw);
            double nz = System.Math.Cos(door.Yaw);
            if ((door.X - x) * nx + (door.Z - z) * nz < 0L)
            {
                nx = -nx;
                nz = -nz;
            }
            ox = nx;
            oz = nz;
        }
        double sx = -oz;
        double sz = ox;
        double mid = floor + (top - floor) * 0.5;
        Vector3 at(double px, double pz, double h)
        {
            return f.ToWorld(px, pz, h);
        }
        switch (_houseViews[_view])
        {
            case "casa_frente":
                // Delante de la puerta, un poco en diagonal y arriba.
                _put(at(dx + ox * 2.2 + sx * 1.2, dz + oz * 2.2 + sz * 1.2, floor + 0.05));
                _eye = at(x + ox * 7.5 + sx * 3.0, z + oz * 7.5 + sz * 3.0, top + 1.8);
                _look = at(x, z, mid);
                break;
            case "casa_lado":
                // Desde la esquina de atrás, para ver el costado y el techo.
                _eye = at(x - ox * 5.5 + sx * 6.5, z - oz * 5.5 + sz * 6.5, top + 1.2);
                _look = at(x, z, mid);
                break;
            case "casa_adentro":
                // Recién entrando por la puerta, mirando hacia adentro.
                _put(at(dx - ox * 0.5, dz - oz * 0.5, floor + 0.05));
                _eye = at(dx - ox * 0.25 + sx * 0.25, dz - oz * 0.25 + sz * 0.25, floor + 0.95);
                _look = at(x - ox * 0.9 - sx * 0.4, z - oz * 0.9 - sz * 0.4, floor + 0.55);
                break;
        }
    }

    /// <summary>Anota los FPS de la vista de la casa (60 firmes, §16).</summary>
    public void _noteHouse()
    {
        double avg = (_fpsN == 0) ? 0.0 : _fpsSum / _fpsN;
        bool ok = avg >= 58L && _worst < 25L;
        _houseLines.Add(($"{(ok ? "BIEN" : "FALLA")} {_houseViews[_view]}: " + $"{D.ToStringAsFixed(avg, 1L)} FPS de media, peor cuadro " + $"{D.ToStringAsFixed(_worst, 1L)} ms"));
        _write("casa.txt", $"{_houseLines.Join("\n")}\n");
    }

    /// <summary>
    /// La cámara de la vista (después de la de construcción, que la suelta
    /// cada cuadro).
    /// </summary>
    public void Camera()
    {
        var eye = _eye;
        var look = _look;
        if ((eye is null) || (look is null))
        {
            return;
        }
        C.Game.FollowOverride(eye, D.Also((look - eye), o53_ => { o53_.Normalize(); }), 1.0);
    }

    public void _next()
    {
        _view++;
        _at = _clock;
        _shot = false;
        var b = C._state.Bases.GetN(_base);
        (PieceRecord Door, PieceRecord Fence, PieceRecord Stair, PieceRecord Upper, PieceRecord Wall)? found = (b is null) ? ((PieceRecord Door, PieceRecord Fence, PieceRecord Stair, PieceRecord Upper, PieceRecord Wall)?)(null) : ((PieceRecord Door, PieceRecord Fence, PieceRecord Stair, PieceRecord Upper, PieceRecord Wall)?)(ObraProbe.Find(C._state.PiecesOf(b.Id).ToList()));
        if (_view >= _views.Length && (b is not null) && (found is not null))
        {
            _houseStart(b, found.Value.Wall);
            return;
        }
        if (_view >= _views.Length || (b is null) || (found is null))
        {
            _finish();
            return;
        }
        var f = b.Frame;
        var r54_ = found.Value;
        var stair = r54_.Stair;
        var upper = r54_.Upper;
        var wall = r54_.Wall;
        var door = r54_.Door;
        var fence = r54_.Fence;
        double ux = -System.Math.Sin(stair.Yaw);
        double uz = System.Math.Cos(stair.Yaw);
        double px = uz;
        double pz = -ux;
        double nx = -System.Math.Sin(wall.Yaw);
        double nz = System.Math.Cos(wall.Yaw);
        double ax = System.Math.Cos(wall.Yaw);
        double az = System.Math.Sin(wall.Yaw);
        Vector3 at(double x, double z, double h)
        {
            return f.ToWorld(x, z, h);
        }
        // Del lado de la cerca (sin piso encima).
        double side = D.Sign(((fence.X - wall.X) * nx + (fence.Z - wall.Z) * nz));
        double sx = nx * side;
        double sz = nz * side;
        _expect = null;
        switch (_views[_view])
        {
            case "escalera_costado":
                // El viajero a un lado; la cámara de costado a la escalera.
                _put(at(stair.X - ux * 2.2 * ObraProbe.C, stair.Z - uz * 2.2 * ObraProbe.C, stair.H + 0.1));
                _eye = at(stair.X - px * 2.6 + ux * 0.2, stair.Z - pz * 2.6 + uz * 0.2, stair.H + 1.1);
                _look = at(stair.X, stair.Z, stair.H + 0.4);
                break;
            case "jugador_arriba":
                double top = upper.H + WalkSurfaces.SlabTop;
                _put(at(upper.X, upper.Z, top + 0.05));
                _eye = at(upper.X - px * 2.4 - ux * 2.4, upper.Z - pz * 2.4 - uz * 2.4, top + 1.6);
                _look = at(upper.X, upper.Z, top + 0.3);
                break;
            case "contra_pared":
                // Del lado de la cerca, pegado a la pared.
                _put(at(wall.X + sx * 0.26, wall.Z + sz * 0.26, wall.H + 0.05));
                _eye = at(wall.X + sx * 2.4 + ax * 1.6, wall.Z + sz * 2.4 + az * 1.6, wall.H + 1.2);
                _look = at(wall.X + sx * 0.2, wall.Z + sz * 0.2, wall.H + 0.35);
                break;
            case "bloque_sobre_piso":
                // Con el martillo y el bloque, mirando desde arriba la tapa del
                // piso alto: el fantasma va apoyado en él (§7.4). El viajero, abajo
                // al lado de la escalera (fuera del lugar).
                _holdBlock();
                _put(at(stair.X - ux * 2.2 * ObraProbe.C, stair.Z - uz * 2.2 * ObraProbe.C, stair.H + 0.1));
                double top2 = upper.H + WalkSurfaces.SlabTop;
                _eye = at(upper.X - px * 1.3 - ux * 1.3, upper.Z - pz * 1.3 - uz * 1.3, top2 + 1.5);
                _look = at(upper.X, upper.Z, top2);
                _expect = (Piece: upper, Sx: 0.0, Sz: 0.0);
                break;
            case "bloque_contra_pared":
                // Mirando la cara de la pared del lado de la cerca, a media altura:
                // el bloque en la celda de este lado.
                _holdBlock();
                _put(at(wall.X + sx * 2.0 + ax * 1.2, wall.Z + sz * 2.0 + az * 1.2, wall.H + 0.05));
                _eye = at(wall.X + sx * 1.6 + ax * 0.5, wall.Z + sz * 1.6 + az * 0.5, wall.H + 0.9);
                _look = at(wall.X + sx * 0.03, wall.Z + sz * 0.03, wall.H + 0.3);
                _expect = (Piece: wall, Sx: sx, Sz: sz);
                break;
        }
    }

    /// <summary>
    /// La mano vacía: un lugar libre de la barra (si no hay, se pasa a la
    /// mochila lo de uno que no sea el martillo).
    /// </summary>
    public void _emptyHand()
    {
        var inv = C.Inventory;
        for (long i = 0; i < Inventory.HotbarSize; i++)
        {
            if (inv.Slots[i] is null)
            {
                C.Camp.Select(i);
                return;
            }
        }
        long? free = default;
        for (long i = Inventory.HotbarSize; i < inv.Slots.Length; i++)
        {
            if (inv.Slots[i] is null)
            {
                free = i;
                break;
            }
        }
        if (free is null)
        {
            return;
        }
        for (long i = Inventory.HotbarSize - 1; i >= 0; i--)
        {
            if ((inv.Slots[i] is { } t55_ ? t55_.Id : default(string)) == BuildMaterials.Martillo)
            {
                continue;
            }
            C.Camp.MoveSlot(i, free.Value);
            C.Camp.Select(i);
            return;
        }
    }

    /// <summary>El martillo en la mano y el bloque de piedra elegido.</summary>
    public void _holdBlock()
    {
        _holdPiece(Pieces.BloquePiedra);
    }

    /// <summary>El martillo en la mano y la pieza [type] elegida.</summary>
    public void _holdPiece(string type)
    {
        var inv = C.Inventory;
        var id = BuildMaterials.Martillo;
        if (inv.Count(id) == 0)
        {
            inv.Add(id, 1L);
        }
        long? slot = inv.BringToBar(id, swapWith: () => 7);
        if (slot is not null)
        {
            C.Camp.Select(slot.Value);
        }
        long k = Pieces.All.IndexWhere((PieceDef d) => d.Id == type);
        if (k >= 0 && (C.SelectedPiece.Id != type))
        {
            C.Select(k);
        }
    }

    /// <summary>
    /// Anota en `fantasma.txt` qué mira el martillo en esta vista y dónde
    /// cae el bloque (BIEN si toca la pieza esperada y va de su lado).
    /// </summary>
    public void _noteGhost()
    {
        (PieceRecord Piece, double Sx, double Sz)? want = _expect;
        if (want is null)
        {
            return;
        }
        var a = C._hammer.Aim;
        var name = _views[_view];
        string line = default;
        if (a is null)
        {
            line = $"FALLA {name}: sin fantasma (el martillo no mira nada)";
        }
        else
        {
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = a.Place;
            var w = want.Value.Piece;
            bool hit = (a.Piece is { } t56_ ? ((long?)t56_.Id) : default(long?)) == w.Id;
            bool ok = default;
            if ((want.Value.Sx == 0) && (want.Value.Sz == 0))
            {
                // Sobre el piso: su celda y su nivel, apoyado.
                ok = hit && System.Math.Abs((p.X - w.X)) < 0.36 && System.Math.Abs((p.Z - w.Z)) < 0.36 && System.Math.Abs((p.H - w.H)) < 0.01;
            }
            else
            {
                // Contra la pared: su nivel, del lado que se mira.
                ok = hit && System.Math.Abs((p.H - w.H)) < 0.01 && (p.X - w.X) * want.Value.Sx + (p.Z - w.Z) * want.Value.Sz > 0.2;
            }
            line = ($"{(ok ? "BIEN" : "FALLA")} {name}: mira " + $"{((a.Piece is { } t57_ ? DartString.ToLowerCase(t57_.Def.Name) : default(string)) ?? "el terreno")}; el bloque va en " + $"x {D.ToStringAsFixed(p.X, 2L)}, z {D.ToStringAsFixed(p.Z, 2L)}, " + $"alto {D.ToStringAsFixed(p.H, 3L)} (nivel {p.Level}; la pieza " + $"mirada: x {D.ToStringAsFixed(w.X, 2L)}, z {D.ToStringAsFixed(w.Z, 2L)}, " + $"alto {D.ToStringAsFixed(w.H, 3L)})" + $"{((a.Why is null) ? ", verde" : $", rojo: {D.S(a.Why)}")}");
        }
        _ghostLines.Add(line);
        _write("fantasma.txt", $"{_ghostLines.Join("\n")}\n");
    }

    /// <summary>Lleva al viajero a [to] (a sus pies, más el alto del cuerpo).</summary>
    public void _put(Vector3 to)
    {
        var want = to + (to.Normalized() * TravelerBody.FeetBelowCenter);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    /// <summary>
    /// Abre o cierra la puerta de la obra ya mismo (la prueba no espera al
    /// pedido): el estado, lo que choca y la hoja.
    /// </summary>
    public void _door(BuildBase b, DartList<PieceRecord> pieces, bool open)
    {
        foreach (var p in pieces)
        {
            if (p.Def.Use != PieceUse.Door)
            {
                continue;
            }
            if (open)
            {
                C._state.OpenDoors.Add(p.Id);
            }
            else
            {
                C._state.OpenDoors.Remove(p.Id);
            }
        }
        C._state.Revision++;
        float[] solids = PieceRecords.Solids(b, C._state.PiecesOf(b.Id), open: C._state.OpenDoors, groundAt: (double x, double z) => C._terrainH(b.Frame, x, z));
        C.Game.FlightWorld.Obstacles.Put(("base", b.Id), solids);
        _solids.Put("obra", solids);
    }

    public void _write(string name, string text)
    {
        try
        {
            new DartFile($"{_dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
