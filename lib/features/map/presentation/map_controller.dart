import '../../../core/save/save_fence.dart';
import 'dart:async';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../coop/domain/radar.dart';
import '../../inventory/domain/inventory.dart';
import '../../world/presentation/world_game.dart';
import '../data/map_painter.dart';
import '../data/map_store.dart';
import '../domain/map_grid.dart';
import '../domain/map_items.dart';
import '../domain/map_marks.dart';
import '../domain/map_places.dart';
import '../domain/map_projection.dart';
import '../domain/spy_ray.dart';
import 'mark_beams.dart';

/// Una imagen del mapa ya dibujada: dónde estaba su centro, su «arriba»
/// y su alcance (u del centro al borde).
class MapImage {
  MapImage(this.image, this.center, this.north, this.range);
  final ui.Image image;
  final vm.Vector3 center, north;
  final double range;
}

/// Lo que se ve por el catalejo (§6.2).
typedef SpyView = ({double zoom, double? distance, bool onMark});

/// El mapa, la cartografía, las marcas y el catalejo
/// (`mapa_y_marcas.md`).
class MapController extends ChangeNotifier {
  MapController(this.game, this.camp, {MapStore? store})
    : _store = store ?? MapStore() {
    live = this;
    game.onMapFrame = _frame;
    final prevUse = camp.onUse;
    camp.onUse = (hand) => _onUse(hand) || (prevUse?.call(hand) ?? false);
    final prevCancel = camp.onCancel;
    camp.onCancel = () => _onCancel() || (prevCancel?.call() ?? false);
  }

  /// El de la partida (para `--foto-mapa`).
  static MapController? live;

  final WorldGame game;
  final CampController camp;
  final MapStore _store;

  /// Avisos cortos (la página los muestra como los del campamento).
  void Function(String text)? say;

  final MapMarks marks = MapMarks();

  /// Los lugares importantes donde ya entraste (§5.3): los da la página y
  /// se piden al abrir el mapa.
  List<MapPlace> Function()? placesSource;
  List<MapPlace> places = const [];

  /// Cambia cuando se pone, quita o alterna una marca.
  final ValueNotifier<int> marksVersion = ValueNotifier(0);

  /// El minimapa (§2), centrado en ti con el norte arriba.
  final ValueNotifier<MapImage?> mini = ValueNotifier(null);

  /// El mapa grande (§4).
  final ValueNotifier<bool> isOpen = ValueNotifier(false);
  final ValueNotifier<MapImage?> big = ValueNotifier(null);

  /// El ícono elegido (paleta del mapa; el catalejo usa el mismo).
  final ValueNotifier<MarkIcon> icon = ValueNotifier(MarkIcon.estrella);

  /// Celdas cartografiadas (para la prueba y la foto).
  final ValueNotifier<int> explored = ValueNotifier(0);

  /// El catalejo (null: no se está mirando).
  final ValueNotifier<SpyView?> spy = ValueNotifier(null);

  // ── Estado ──────────────────────────────────────────────────────────

  MapPainterWorker? _worker;

  /// Si el isolate no arrancó, por qué (para `--foto-mapa`).
  String? lastError;
  bool get workerReady => _worker != null;
  bool _starting = false;
  int? _seed;
  MarkBeams? _beams;
  double _time = 0, _revealT = 0, _spyRevealT = 0, _miniT = 0, _saveT = 0;
  final vm.Vector3 _lastReveal = vm.Vector3.zero();
  double _lastRadius = -1;
  final vm.Vector3 _lastMini = vm.Vector3.zero();
  bool _miniBusy = false, _bigBusy = false, _painted = false, _dirty = false;
  int _bigWant = 0, _bigDone = 0;

  /// Dónde estás y hacia dónde miras (los lee el minimapa cada cuadro).
  final vm.Vector3 me = vm.Vector3(0, 1, 0);
  final vm.Vector3 heading = vm.Vector3(0, 0, 1);

  /// Centro y alcance del mapa grande.
  vm.Vector3 bigCenter = vm.Vector3(0, 1, 0);
  double bigRange = 1500;

  double get planetRadius => game.config?.radius ?? 12500;

  /// Alcance del minimapa (u del centro al borde; el del radar).
  static const miniRange = Radar.range;

  // ── Cada cuadro ─────────────────────────────────────────────────────

  /// `--sin-mapa`: sin cartografía, minimapa ni haces (medir A/B).
  static bool off = false;

  void _frame(double dt) {
    if (off) return;
    _time += dt;
    final config = game.config;
    if (config == null) return;
    if (_seed != config.seed && !_starting) {
      unawaited(_start());
      return;
    }
    final worker = _worker;
    if (worker == null) return;
    final pos = game.localState.active.position;
    if (pos.length2 < 1) return;
    me.setFrom(pos);
    heading.setFrom(game.cameraHeading);
    final dir = pos.normalized();

    // Revelar alrededor (§3.2).
    _revealT += dt;
    if (_revealT >= 0.25) {
      _revealT = 0;
      final radius = Reveal.radius(pos.length - _ground(dir));
      if (_lastReveal.distanceTo(pos) > 15 ||
          (radius - _lastRadius).abs() > 20) {
        _lastReveal.setFrom(pos);
        _lastRadius = radius;
        worker.reveal(dir, radius);
      }
    }

    // El catalejo.
    _spyFrame(dt, worker);

    // El minimapa: al moverte o al llegar color nuevo, ≤ 5 por segundo.
    _miniT += dt;
    if (!_miniBusy &&
        _miniT >= 0.2 &&
        (_painted || _lastMini.distanceTo(pos) > 12 || mini.value == null)) {
      _miniT = 0;
      _painted = false;
      _lastMini.setFrom(pos);
      _miniBusy = true;
      final north = vm.Vector3(0, 1, 0);
      worker
          .raster((center: dir, north: north, range: miniRange, size: 128))
          .then((px) => _toImage(px, 128, dir, north, miniRange))
          .then((img) {
            _miniBusy = false;
            if (img == null) return;
            mini.value?.image.dispose();
            mini.value = img;
          });
    }

    // El mapa grande abierto: rehacer al cambiar (≤ 1 cada 80 ms).
    if (isOpen.value && !_bigBusy && _bigWant != _bigDone) _rasterBig();

    // Los haces (§5.2).
    _beams ??= MarkBeams(game.scene);
    _beams!.update(marks.all, game.cameraPosition, _time, _ground);

    // Guardar cada 15 s si cambió algo.
    _saveT += dt;
    if (_dirty && _saveT > 15) {
      _saveT = 0;
      unawaited(save());
    }
    notifyListeners();
  }

  double _ground(vm.Vector3 dir) {
    final w = game.flightWorld;
    return math.max(w.floorRadius(dir), w.surfaceRadius(dir));
  }

  Future<void> _start() async {
    final config = game.config;
    if (config == null) return;
    _starting = true;
    await save();
    _worker?.dispose();
    _worker = null;
    final MapPainterWorker w;
    try {
      w = await MapPainterWorker.start(config);
    } catch (e) {
      lastError = '$e';
      _seed = config.seed; // no reintentar cada cuadro
      _starting = false;
      return;
    }
    _seed = config.seed;
    final data = _store.load(config.seed);
    final chunks = data?['trozos'];
    if (chunks is Map) {
      w.load({
        for (final e in chunks.entries)
          if (e.key is String && e.value is String)
            e.key as String: e.value as String,
      });
    }
    marks.load(data?['marcas']);
    marksVersion.value++;
    w.onPainted = (n) {
      explored.value = n;
      _painted = true;
      _dirty = true;
      if (isOpen.value) _bigWant++;
    };
    _worker = w;
    _lastRadius = -1;
    _starting = false;
  }

  /// Guarda ahora (también al salir).
  Future<void> save() async {
    final seed = _seed, w = _worker;
    if (seed == null || w == null) return;
    final chunks = await w.save();
    if (chunks == null) return;
    _store.save(seed, {'v': 1, 'trozos': chunks, 'marcas': marks.toJson()});
    _dirty = false;
  }

  Future<MapImage?> _toImage(
    Uint8List? px,
    int size,
    vm.Vector3 center,
    vm.Vector3 north,
    double range,
  ) {
    if (px == null) return Future.value();
    final done = Completer<MapImage?>();
    ui.decodeImageFromPixels(px, size, size, ui.PixelFormat.rgba8888, (img) {
      done.complete(MapImage(img, center.clone(), north.clone(), range));
    });
    return done.future;
  }

  // ── Mapa grande (§4) ────────────────────────────────────────────────

  void toggle() => isOpen.value ? close() : open();

  /// Abre el mapa centrado en ti (también desde el menú de ESC).
  void open() {
    if (isOpen.value) return;
    stopSpy();
    bigCenter = me.normalized();
    places = placesSource?.call() ?? const [];
    isOpen.value = true;
    _bigWant++;
  }

  void close() {
    if (!isOpen.value) return;
    isOpen.value = false;
    unawaited(save());
  }

  /// Vuelve a centrar en ti.
  void recenter() {
    bigCenter = me.normalized();
    _bigWant++;
  }

  /// La proyección del mapa grande ahora (norte arriba).
  MapProjection get bigProjection => MapProjection(bigCenter, planetRadius);

  /// Arrastrar: [dx], [dy] en u del plano (x derecha, y arriba).
  void pan(double dx, double dy) {
    bigCenter = bigProjection.toSphere(-dx, -dy);
    _bigWant++;
  }

  /// Rueda: [steps] > 0 aleja.
  void zoomBig(double steps) {
    bigRange = (bigRange * math.pow(1.2, steps)).clamp(150.0, 8000.0);
    _bigWant++;
  }

  void _rasterBig() {
    final w = _worker;
    if (w == null) return;
    _bigBusy = true;
    final want = _bigWant;
    final center = bigCenter.clone();
    final range = bigRange;
    final north = vm.Vector3(0, 1, 0);
    final t0 = _time;
    w
        .raster((center: center, north: north, range: range, size: 512))
        .then((px) => _toImage(px, 512, center, north, range))
        .then((img) {
          // Al menos 80 ms entre una y otra.
          final wait = math.max(0.0, 0.08 - (_time - t0));
          Future.delayed(Duration(milliseconds: (wait * 1000).round()), () {
            _bigBusy = false;
          });
          _bigDone = want;
          if (img == null) return;
          big.value?.image.dispose();
          big.value = img;
        });
  }

  /// Clic en el mapa en la dirección [dir]: quita la marca que está ahí
  /// (a [pickAngle] radianes) o pone una con el ícono elegido.
  void clickAt(vm.Vector3 dir, double pickAngle) {
    final hit = marks.nearest(dir, pickAngle);
    if (hit != null) {
      marks.remove(hit.id);
    } else if (marks.add(dir, icon.value) == null) {
      say?.call('Tienes ${MapMarks.limit} marcas: quita alguna en el mapa (M)');
      return;
    }
    _marksChanged();
  }

  /// Clic derecho: prende o apaga el haz de la marca que está ahí.
  void toggleBeamAt(vm.Vector3 dir, double pickAngle) {
    final hit = marks.nearest(dir, pickAngle);
    if (hit == null) return;
    marks.toggleBeam(hit.id);
    _marksChanged();
  }

  void _marksChanged() {
    marksVersion.value++;
    _dirty = true;
  }

  // ── Catalejo (§6) ───────────────────────────────────────────────────

  double _zoom = 4;
  bool get spying => spy.value != null;

  /// Sensibilidad de la cámara mirando por el catalejo.
  double get lookScale => spying ? 0.3 : 1;

  bool _onUse(ItemStack? hand) {
    if (hand?.id != MapItems.catalejo) return false;
    if (!spying) {
      _zoom = 4;
      spy.value = (zoom: _zoom, distance: null, onMark: false);
      return true;
    }
    _spyMark();
    return true;
  }

  bool _onCancel() {
    if (!spying) return false;
    stopSpy();
    return true;
  }

  void stopSpy() {
    if (!spying) return;
    spy.value = null;
    game.scopeZoom = 1;
  }

  /// La rueda mirando: ×2 a ×8.
  void spyWheel(double steps) {
    _zoom = (_zoom * math.pow(1.25, -steps)).clamp(2.0, 8.0);
  }

  vm.Vector3? _aim;

  void _spyFrame(double dt, MapPainterWorker worker) {
    if (!spying) return;
    if (camp.inHand?.id != MapItems.catalejo || isOpen.value) {
      stopSpy();
      return;
    }
    game.scopeZoom = _zoom;
    final eye = game.cameraPosition;
    final view = game.cameraLook;
    _aim = spyRay(eye, view, _ground);
    final aimed = marks.aimed(eye, view, _pickAngle, _ground);
    final aim = _aim;
    final dist = aim?.distanceTo(eye);
    final s = spy.value!;
    if (s.zoom != _zoom || s.distance != dist || s.onMark != (aimed != null)) {
      spy.value = (zoom: _zoom, distance: dist, onMark: aimed != null);
    }
    // Cartografiar a lo lejos (§3.2).
    _spyRevealT += dt;
    if (aim != null && _spyRevealT >= 0.5) {
      _spyRevealT = 0;
      worker.reveal(aim.normalized(), Reveal.spyglass);
    }
  }

  /// 2 % del ancho de la vista desde la cruz.
  double get _pickAngle => 0.02 * game.fovY * 1.6;

  void _spyMark() {
    final eye = game.cameraPosition;
    final view = game.cameraLook;
    final aimed = marks.aimed(eye, view, _pickAngle, _ground);
    if (aimed != null) {
      marks.remove(aimed.id);
      say?.call('Marca quitada');
      _marksChanged();
      return;
    }
    final aim = _aim;
    if (aim == null) {
      say?.call('Muy lejos');
      return;
    }
    if (marks.add(aim, icon.value, beam: true) == null) {
      say?.call('Tienes ${MapMarks.limit} marcas: quita alguna en el mapa (M)');
      return;
    }
    _marksChanged();
  }

  @override
  void dispose() {
    // Escribe después de esperar a su hilo: el cambio de mundo espera a
    // que termine antes de cambiar de carpeta (`mundos.md` §8.3).
    unawaited(SaveFence.track(save().whenComplete(() => _worker?.dispose())));
    _beams?.dispose();
    if (game.onMapFrame == _frame) game.onMapFrame = null;
    if (identical(live, this)) live = null;
    super.dispose();
  }
}
