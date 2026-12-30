// Traducido de features/map/presentation/map_controller.dart.
#nullable disable
namespace Worldloom.Features.Map.Presentation;


/// <summary>
/// Una imagen del mapa ya dibujada: dónde estaba su centro, su «arriba»
/// y su alcance (u del centro al borde).
/// </summary>
public partial class MapImage
{
    public readonly global::Worldloom.Interfaz.Image Image;
    public readonly Vector3 Center;
    public readonly Vector3 North;
    public readonly double Range;

    public MapImage(global::Worldloom.Interfaz.Image image, Vector3 center, Vector3 north, double range)
    {
        this.Image = image;
        this.Center = center;
        this.North = north;
        this.Range = range;
    }
}

/// <summary>
/// El mapa, la cartografía, las marcas y el catalejo
/// (`mapa_y_marcas.md`).
/// </summary>
public partial class MapController : ChangeNotifier
{
    /// <summary>El de la partida (para `--foto-mapa`).</summary>
    public static MapController Live;
    /// <summary>Alcance del minimapa (u del centro al borde; el del radar).</summary>
    public const double MiniRange = 600.0;
    /// <summary>`--sin-mapa`: sin cartografía, minimapa ni haces (medir A/B).</summary>
    public static bool Off = false;
    public readonly WorldGame Game;
    public readonly CampController Camp;
    public readonly MapStore _store;
    /// <summary>Avisos cortos (la página los muestra como los del campamento).</summary>
    public System.Action<string> Say;
    public readonly MapMarks Marks = new MapMarks();
    /// <summary>
    /// Los lugares importantes donde ya entraste (§5.3): los da la página y
    /// se piden al abrir el mapa.
    /// </summary>
    public System.Func<DartList<MapPlace>> PlacesSource;
    public DartList<MapPlace> Places = new DartList<MapPlace>();
    /// <summary>Cambia cuando se pone, quita o alterna una marca.</summary>
    public readonly ValueNotifier<long> MarksVersion = new ValueNotifier<long>(0L);
    /// <summary>El minimapa (§2), centrado en ti con el norte arriba.</summary>
    public readonly ValueNotifier<MapImage> Mini = new ValueNotifier<MapImage>(null);
    /// <summary>El mapa grande (§4).</summary>
    public readonly ValueNotifier<bool> IsOpen = new ValueNotifier<bool>(false);
    public readonly ValueNotifier<MapImage> Big = new ValueNotifier<MapImage>(null);
    /// <summary>El ícono elegido (paleta del mapa; el catalejo usa el mismo).</summary>
    public readonly ValueNotifier<MarkIcon> Icon = new ValueNotifier<MarkIcon>(MarkIcon.Estrella);
    /// <summary>Celdas cartografiadas (para la prueba y la foto).</summary>
    public readonly ValueNotifier<long> Explored = new ValueNotifier<long>(0L);
    /// <summary>El catalejo (null: no se está mirando).</summary>
    public readonly ValueNotifier<(double? Distance, bool OnMark, double Zoom)?> Spy = new ValueNotifier<(double? Distance, bool OnMark, double Zoom)?>(null);
    // ── Estado ──────────────────────────────────────────────────────────
    public MapPainterWorker _worker;
    /// <summary>Si el isolate no arrancó, por qué (para `--foto-mapa`).</summary>
    public string LastError;
    public bool _starting = false;
    public long? _seed;
    public MarkBeams _beams;
    public double _time = 0.0;
    public double _revealT = 0.0;
    public double _spyRevealT = 0.0;
    public double _miniT = 0.0;
    public double _saveT = 0.0;
    public readonly Vector3 _lastReveal = new Vector3(default(Vector3.CtorZero));
    public double _lastRadius = -1.0;
    public readonly Vector3 _lastMini = new Vector3(default(Vector3.CtorZero));
    public bool _miniBusy = false;
    public bool _bigBusy = false;
    public bool _painted = false;
    public bool _dirty = false;
    public long _bigWant = 0;
    public long _bigDone = 0;
    /// <summary>Dónde estás y hacia dónde miras (los lee el minimapa cada cuadro).</summary>
    public readonly Vector3 Me = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 Heading = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>Centro y alcance del mapa grande.</summary>
    public Vector3 BigCenter = Vector3.Create(0.0, 1.0, 0.0);
    public double BigRange = 1500.0;
    // ── Catalejo (§6) ───────────────────────────────────────────────────
    public double _zoom = 4.0;
    public Vector3 _aim;

    public MapController(WorldGame game, CampController camp, MapStore store = null)
    {
        this.Game = game;
        this.Camp = camp;
        this._store = store ?? new MapStore();
        Live = this;
        Game.OnMapFrame = _frame;
        System.Func<ItemStack, bool> prevUse = Camp.OnUse;
        Camp.OnUse = (ItemStack hand) => _onUse(hand) || ((prevUse is { } t1_ ? t1_(hand) : default(bool?)) ?? false);
        System.Func<bool> prevCancel = Camp.OnCancel;
        Camp.OnCancel = () => _onCancel() || ((prevCancel is { } t2_ ? t2_() : default(bool?)) ?? false);
    }

    public bool WorkerReady
    {
        get => _worker is not null;
    }

    public double PlanetRadius
    {
        get => (Game.Config is { } t3_ ? ((double?)t3_.Radius) : default(double?)) ?? 12500.0;
    }

    public void _frame(double dt)
    {
        if (Off)
        {
            return;
        }
        _time += dt;
        var config = Game.Config;
        if (config is null)
        {
            return;
        }
        if ((_seed != config.Seed) && (!_starting))
        {
            D.Unawaited(_start());
            return;
        }
        var worker = _worker;
        if (worker is null)
        {
            return;
        }
        var pos = Game.LocalState.Active.Position;
        if (pos.Length2 < 1L)
        {
            return;
        }
        Me.SetFrom(pos);
        Heading.SetFrom(Game.CameraHeading);
        var dir = pos.Normalized();
        // Revelar alrededor (§3.2).
        _revealT += dt;
        if (_revealT >= 0.25)
        {
            _revealT = 0.0;
            double radius = Reveal.Radius(pos.Length - _ground(dir));
            if (_lastReveal.DistanceTo(pos) > 15L || System.Math.Abs((radius - _lastRadius)) > 20L)
            {
                _lastReveal.SetFrom(pos);
                _lastRadius = radius;
                worker.Reveal(dir, radius);
            }
        }
        // El catalejo.
        _spyFrame(dt, worker);
        // El minimapa: al moverte o al llegar color nuevo, ≤ 5 por segundo.
        _miniT += dt;
        if ((!_miniBusy) && _miniT >= 0.2 && (_painted || _lastMini.DistanceTo(pos) > 12L || (((MapImage)(object)Mini.Value) is null)))
        {
            _miniT = 0.0;
            _painted = false;
            _lastMini.SetFrom(pos);
            _miniBusy = true;
            var north = Vector3.Create(0.0, 1.0, 0.0);
            worker.Raster((Center: dir, North: north, Range: MiniRange, Size: 128L)).Then((byte[] px) => _toImage(px, 128L, dir, north, MiniRange)).Then((MapImage img) =>
            {
                _miniBusy = false;
                if (img is null)
                {
                    return;
                }
                if (((MapImage)(object)Mini.Value) is { } t4_) t4_.Image.Dispose();
                Mini.Value = img;
            });
        }
        // El mapa grande abierto: rehacer al cambiar (≤ 1 cada 80 ms).
        if (((bool)(object)IsOpen.Value) && (!_bigBusy) && (_bigWant != _bigDone))
        {
            _rasterBig();
        }
        // Los haces (§5.2).
        _beams ??= new MarkBeams(Game.Scene);
        _beams.Update(Marks.All, Game.CameraPosition, _time, _ground);
        // Guardar cada 15 s si cambió algo.
        _saveT += dt;
        if (_dirty && _saveT > 15L)
        {
            _saveT = 0.0;
            D.Unawaited(Save());
        }
        NotifyListeners();
    }

    public double _ground(Vector3 dir)
    {
        var w = Game.FlightWorld;
        return System.Math.Max(w.FloorRadius(dir), w.SurfaceRadius(dir));
    }

    public async Task _start()
    {
        var config = Game.Config;
        if (config is null)
        {
            return;
        }
        _starting = true;
        await Save();
        if (_worker is { } t5_) t5_.Dispose();
        _worker = null;
        MapPainterWorker w = default;
        try
        {
            w = await MapPainterWorker.Start(config);
        }
        catch (System.Exception e)
        {
            LastError = $"{D.S(e)}";
            _seed = config.Seed;
            // no reintentar cada cuadro
            _starting = false;
            return;
        }
        _seed = config.Seed;
        var data = _store.Load(config.Seed);
        var chunks = (data is { } t6_ ? t6_["trozos"] : default(object));
        if (D.IsMap(chunks))
        {
            w.Load(D.Build(new DartMap<string, string>(), l7_ =>
            {
                foreach (var e in D.AsMap<object, object>(chunks).Entries)
                {
                    if ((e.Key is string) && (e.Value is string))
                    {
                        l7_[(string)e.Key] = (string)e.Value;
                    }
                }
            }));
        }
        Marks.Load((data is { } t8_ ? t8_["marcas"] : default(object)));
        MarksVersion.Value++;
        w.OnPainted = (long n) =>
        {
            Explored.Value = n;
            _painted = true;
            _dirty = true;
            if (((bool)(object)IsOpen.Value))
            {
                _bigWant++;
            }
        };
        _worker = w;
        _lastRadius = -1.0;
        _starting = false;
    }

    /// <summary>Guarda ahora (también al salir).</summary>
    public async Task Save()
    {
        long? seed = _seed;
        var w = _worker;
        if ((seed is null) || (w is null))
        {
            return;
        }
        var chunks = await w.Save();
        if (chunks is null)
        {
            return;
        }
        _store.Save(seed.Value, new DartMap<string, object> { { "v", 1L }, { "trozos", chunks }, { "marcas", Marks.ToJson() } });
        _dirty = false;
    }

    public Task<MapImage> _toImage(byte[] px, long size, Vector3 center, Vector3 north, double range)
    {
        if (px is null)
        {
            return DartFuture.Value<MapImage>();
        }
        var done = new DartCompleter<MapImage>();
        UiLib.DecodeImageFromPixels(px, size, size, PixelFormat.Rgba8888, (Image img) => { done.Complete(new MapImage(img, center.Clone(), north.Clone(), range)); });
        return done.Future;
    }

    // ── Mapa grande (§4) ────────────────────────────────────────────────
    public void Toggle()
    {
        if (((bool)(object)IsOpen.Value))
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>Abre el mapa centrado en ti (también desde el menú de ESC).</summary>
    public void Open()
    {
        if (((bool)(object)IsOpen.Value))
        {
            return;
        }
        StopSpy();
        BigCenter = Me.Normalized();
        Places = (PlacesSource is { } t9_ ? t9_() : default(DartList<MapPlace>)) ?? new DartList<MapPlace>();
        IsOpen.Value = true;
        _bigWant++;
    }

    public void Close()
    {
        if (!((bool)(object)IsOpen.Value))
        {
            return;
        }
        IsOpen.Value = false;
        D.Unawaited(Save());
    }

    /// <summary>Vuelve a centrar en ti.</summary>
    public void Recenter()
    {
        BigCenter = Me.Normalized();
        _bigWant++;
    }

    /// <summary>La proyección del mapa grande ahora (norte arriba).</summary>
    public MapProjection BigProjection
    {
        get => new MapProjection(BigCenter, PlanetRadius);
    }

    /// <summary>Arrastrar: [dx], [dy] en u del plano (x derecha, y arriba).</summary>
    public void Pan(double dx, double dy)
    {
        BigCenter = BigProjection.ToSphere(-dx, -dy);
        _bigWant++;
    }

    /// <summary>Rueda: [steps] &gt; 0 aleja.</summary>
    public void ZoomBig(double steps)
    {
        BigRange = D.Clamp((double)(BigRange * D.Pow(1.2, steps)), 150.0, 8000.0);
        _bigWant++;
    }

    public void _rasterBig()
    {
        var w = _worker;
        if (w is null)
        {
            return;
        }
        _bigBusy = true;
        long want = _bigWant;
        var center = BigCenter.Clone();
        double range = BigRange;
        var north = Vector3.Create(0.0, 1.0, 0.0);
        double t0 = _time;
        w.Raster((Center: center, North: north, Range: range, Size: 512L)).Then((byte[] px) => _toImage(px, 512L, center, north, range)).Then((MapImage img) =>
        {
            // Al menos 80 ms entre una y otra.
            double wait = System.Math.Max(0.0, 0.08 - (_time - t0));
            DartFuture.Delayed(new DartDuration(milliseconds: D.Round((wait * 1000L))), () => { _bigBusy = false; });
            _bigDone = want;
            if (img is null)
            {
                return;
            }
            if (((MapImage)(object)Big.Value) is { } t10_) t10_.Image.Dispose();
            Big.Value = img;
        });
    }

    /// <summary>
    /// Clic en el mapa en la dirección [dir]: quita la marca que está ahí
    /// (a [pickAngle] radianes) o pone una con el ícono elegido.
    /// </summary>
    public void ClickAt(Vector3 dir, double pickAngle)
    {
        var hit = Marks.Nearest(dir, pickAngle);
        if (hit is not null)
        {
            Marks.Remove(hit.Id);
        }
        else if (Marks.Add(dir, ((MarkIcon)(object)Icon.Value)) is null)
        {
            if (Say is { } t11_) t11_($"Tienes {MapMarks.Limit} marcas: quita alguna en el mapa (M)");
            return;
        }
        _marksChanged();
    }

    /// <summary>Clic derecho: prende o apaga el haz de la marca que está ahí.</summary>
    public void ToggleBeamAt(Vector3 dir, double pickAngle)
    {
        var hit = Marks.Nearest(dir, pickAngle);
        if (hit is null)
        {
            return;
        }
        Marks.ToggleBeam(hit.Id);
        _marksChanged();
    }

    public void _marksChanged()
    {
        MarksVersion.Value++;
        _dirty = true;
    }

    public bool Spying
    {
        get => (((double? Distance, bool OnMark, double Zoom)?)(object)Spy.Value) is not null;
    }

    /// <summary>Sensibilidad de la cámara mirando por el catalejo.</summary>
    public double LookScale
    {
        get => Spying ? 0.3 : 1.0;
    }

    public bool _onUse(ItemStack hand)
    {
        if ((hand is { } t13_ ? t13_.Id : default(string)) != MapItems.Catalejo)
        {
            return false;
        }
        if (!Spying)
        {
            _zoom = 4.0;
            Spy.Value = (Distance: (double?)(null), OnMark: false, Zoom: _zoom);
            return true;
        }
        _spyMark();
        return true;
    }

    public bool _onCancel()
    {
        if (!Spying)
        {
            return false;
        }
        StopSpy();
        return true;
    }

    public void StopSpy()
    {
        if (!Spying)
        {
            return;
        }
        Spy.Value = null;
        Game.ScopeZoom = 1.0;
    }

    /// <summary>La rueda mirando: ×2 a ×8.</summary>
    public void SpyWheel(double steps)
    {
        _zoom = D.Clamp((double)(_zoom * D.Pow(1.25, -steps)), 2.0, 8.0);
    }

    public void _spyFrame(double dt, MapPainterWorker worker)
    {
        if (!Spying)
        {
            return;
        }
        if (((Camp.InHand is { } t15_ ? t15_.Id : default(string)) != MapItems.Catalejo) || ((bool)(object)IsOpen.Value))
        {
            StopSpy();
            return;
        }
        Game.ScopeZoom = _zoom;
        var eye = Game.CameraPosition;
        var view = Game.CameraLook;
        _aim = SpyRayLib.SpyRay(eye, view, _ground);
        var aimed = Marks.Aimed(eye, view, _pickAngle, _ground);
        var aim = _aim;
        double? dist = (aim is { } t16_ ? t16_.DistanceTo(eye) : default(double?));
        (double? Distance, bool OnMark, double Zoom) s = (((double? Distance, bool OnMark, double Zoom)?)(object)Spy.Value).Value;
        if ((s.Zoom != _zoom) || (s.Distance != dist) || (s.OnMark != (aimed is not null)))
        {
            Spy.Value = (Distance: dist, OnMark: aimed is not null, Zoom: _zoom);
        }
        // Cartografiar a lo lejos (§3.2).
        _spyRevealT += dt;
        if ((aim is not null) && _spyRevealT >= 0.5)
        {
            _spyRevealT = 0.0;
            worker.Reveal(aim.Normalized(), Reveal.Spyglass);
        }
    }

    /// <summary>2 % del ancho de la vista desde la cruz.</summary>
    public double _pickAngle
    {
        get => 0.02 * Game.FovY * 1.6;
    }

    public void _spyMark()
    {
        var eye = Game.CameraPosition;
        var view = Game.CameraLook;
        var aimed = Marks.Aimed(eye, view, _pickAngle, _ground);
        if (aimed is not null)
        {
            Marks.Remove(aimed.Id);
            if (Say is { } t17_) t17_("Marca quitada");
            _marksChanged();
            return;
        }
        var aim = _aim;
        if (aim is null)
        {
            if (Say is { } t18_) t18_("Muy lejos");
            return;
        }
        if (Marks.Add(aim, ((MarkIcon)(object)Icon.Value), beam: true) is null)
        {
            if (Say is { } t19_) t19_($"Tienes {MapMarks.Limit} marcas: quita alguna en el mapa (M)");
            return;
        }
        _marksChanged();
    }

    public override void Dispose()
    {
        // Escribe después de esperar a su hilo: el cambio de mundo espera a
        // que termine antes de cambiar de carpeta (`mundos.md` §8.3).
        D.Unawaited(SaveFence.Track(Save().WhenComplete(() => { if (_worker is { } t20_) t20_.Dispose(); })));
        if (_beams is { } t21_) t21_.Dispose();
        if (D.Eq(Game.OnMapFrame, _frame))
        {
            Game.OnMapFrame = null;
        }
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        base.Dispose();
    }
}
