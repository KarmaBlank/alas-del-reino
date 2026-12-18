import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/cloud_wake.dart';
import 'cel_style.dart';
import 'cloud_pass.dart';
import 'sun_shaft_pass.dart';

import '../domain/cloud_field.dart';

/// Dibuja la capa de nubes con [CloudPass] (`clouds.md` §3 y §14): el
/// rayo corre a media resolución en un pase de pantalla y se pega sobre la
/// escena respetando la profundidad. Es el único render de nubes: la
/// esfera con `clouds.fmat` (respaldo y F9) se quitó el 2026-12-13
/// (pedido del dueño: «así debería quedar»). Si el pase no carga o falla,
/// no hay nubes y el error queda en `nubes_error.txt` (nunca tumban el
/// juego).
class CloudRenderer {
  CloudRenderer._(this._field, this._pass, this._shafts);

  static Future<CloudRenderer> create(CloudField field) async {
    final pass = await CloudPass.load();
    final shafts = await SunShaftPass.load();
    final renderer = CloudRenderer._(field, pass, shafts);
    if (pass != null) {
      renderer
        .._putInfo(0, renderer._shell)
        .._putInfo(1, vm.Vector4(field.coverageScale, field.shapeScale, 0, 0))
        .._putInfo3(2, CloudField.wind)
        .._putInfo3(3, field.seedOffset)
        // misc: x tiempo, y far_fade (alcance del fundido lejano).
        .._putInfo(9, vm.Vector4(0, 1200, 0, 0))
        .._putHigh();
    }
    return renderer;
  }

  vm.Vector4 get _shell => vm.Vector4(
        field.innerRadius,
        field.outerRadius,
        field.seaRadius,
        field.coverage,
      );

  /// `--sin-capa-alta`: sin la capa alta de nubes (§12; para comparar).
  static bool highLayer = true;

  /// `--nubes-corte-duro`: la nube se corta contra las montañas como antes,
  /// sin borde suave ni manto en la ladera (§13; para comparar).
  static bool softContact = true;

  /// `--sin-sol`: sin el disco del sol (`lighting.md`, «Sol de verdad y
  /// estrellas»; para comparar).
  static bool sunDisc = true;

  /// `--sin-estrellas`: sin estrellas de noche. En calidad Baja (pasos
  /// de nube ×2) se apagan solas.
  static bool stars = true;

  /// Tamaño del disco del sol (×; 1 = 0,6° al mediodía, 1° al ponerse).
  static double sunDiscScale = 1;

  /// El sol y las estrellas (slot 43 de `CloudInfo`): el disco se apaga
  /// con el cielo gris (como los rayos entre nubes).
  void _putSky() {
    _putInfo(
      43,
      vm.Vector4(
        sunDisc ? shaftScale.clamp(0.0, 1.0) : 0,
        stars && _stepScale < 1.9 ? 1 : 0,
        sunDiscScale,
        0,
      ),
    );
  }

  /// La capa alta y el contacto con el suelo (slots 41 y 42 de `CloudInfo`).
  void _putHigh() {
    final high = _field.high;
    _putInfo(
      41,
      vm.Vector4(
        high.seaRadius + HighClouds.bottom,
        high.seaRadius + HighClouds.top,
        HighClouds.baseLow,
        highLayer ? high.coverage : 0,
      ),
    );
    _putInfo(
      42,
      vm.Vector4(
        HighClouds.coverageScale,
        HighClouds.shapeScale,
        HighClouds.windScale,
        softContact ? 1 : 0,
      ),
    );
  }

  void _putInfo(int slot, vm.Vector4 v) {
    final info = _pass!.info;
    info[slot * 4] = v.x;
    info[slot * 4 + 1] = v.y;
    info[slot * 4 + 2] = v.z;
    info[slot * 4 + 3] = v.w;
  }

  void _putInfo3(int slot, vm.Vector3 v, [double w = 0]) =>
      _putInfo(slot, vm.Vector4(v.x, v.y, v.z, w));

  /// Las pone en la escena (el pase, si cargó, y los rayos de sol).
  void addTo(Scene scene) {
    final pass = _pass;
    if (pass != null) scene.addRenderPass(pass);
    // Los rayos de sol, después de las nubes (pasan por sus huecos).
    final shafts = _shafts;
    if (shafts != null) scene.addRenderPass(shafts);
  }

  /// Las saca de la escena.
  void removeFrom(Scene scene) {
    final pass = _pass;
    if (pass != null) scene.removeRenderPass(pass);
    final shafts = _shafts;
    if (shafts != null) scene.removeRenderPass(shafts);
  }

  bool _visible = true;

  /// Si se dibujan (para medir con `WL_SIN=nubes`, bajo el agua no).
  set visible(bool v) {
    _visible = v;
    _pass?.enabled = v;
  }

  /// La capa de nubes. El clima (`clima.md` §10.2) la cambia: más
  /// cobertura y la base más baja al cargarse; aquí solo se mueven sus
  /// parámetros, nunca el shader.
  CloudField get field => _field;
  CloudField _field;
  set field(CloudField f) {
    _field = f;
    if (_pass != null) {
      _putInfo(0, _shell);
      _putHigh();
    }
  }

  final CloudPass? _pass;
  final SunShaftPass? _shafts;

  /// Fuerza de los rayos de sol entre nubes (§8.2.8); 0 los apaga.
  static const shaftStrength = 0.6;

  /// Cuánto de [shaftStrength] queda con el clima (1 cielo limpio, casi 0
  /// con nubes de tormenta: no hay sol que se cuele).
  double shaftScale = 1;

  /// Cuánto tapa el sol la sombra de un titán donde está la cámara (0 a
  /// 1, `colosales.md` §12.3): los rayos bajan con ella (hasta 90 %). El
  /// disco del sol no: lo tapa la profundidad del cuerpo.
  double titanShade = 0;
  double _stepScale = 1;

  /// El titán del cielo más cercano, para su sombra en las nubes
  /// (`colosales.md` §12.4): xyz centro, w medio ancho; null sin titán.
  /// [titanAxis]: xyz adelante, w largo/ancho. Los pone el controlador
  /// de colosos.
  static vm.Vector4? titanShadow;
  static vm.Vector4 titanAxis = vm.Vector4(0, 0, 1, 1);

  /// Calidad (`render_quality.md`): pasos del rayo más largos (1 = los
  /// de siempre). Va en `scales.z`.
  set stepScale(double v) {
    _stepScale = v;
    final scales = vm.Vector4(field.coverageScale, field.shapeScale, v, 0);
    if (_pass != null) _putInfo(1, scales);
  }

  /// Pone la esfera en la cámara y pasa al shader el tiempo, el sol, los
  /// colores del cielo y el rastro del viajero.
  void update({
    required vm.Vector3 camera,
    required double time,
    required vm.Vector3 sunDirection,
    required vm.Vector3 sunColor,
    required vm.Vector3 skyTop,
    required vm.Vector3 skyBottom,
    required List<WakeSegment> wakes,
    vm.Vector3? moonDirection,
    double moonGlow = 0,
  }) {
    // Estelas (`clouds.md` §4.1): los tubos vacíos con grosor 0.
    final zero = vm.Vector4.zero();
    final sizes = List<double>.filled(CloudWakes.maxSegments, 0);
    for (var i = 0; i < CloudWakes.maxSegments; i++) {
      final s = i < wakes.length ? wakes[i] : null;
      sizes[i] = s?.size ?? 0;
    }
    // Sombra del titán del cielo (`colosales.md` §12.4).
    final shadow = titanShadow ?? vm.Vector4.zero();
    final axis = titanShadow == null
        ? vm.Vector4(0, 0, 1, 0)
        : titanAxis;
    if (_pass != null) {
      _putInfo(39, shadow);
      _putInfo(40, axis);
    }
    _updateShafts(camera, time, sunDirection, sunColor);
    if (_pass != null) {
      _putSky();
      _putInfo3(4, sunDirection);
      _putInfo3(5, sunColor);
      _putInfo3(6, skyTop);
      _putInfo3(7, skyBottom);
      _putInfo3(8, moonDirection ?? _lastMoon, moonGlow);
      if (moonDirection != null) _lastMoon = moonDirection.clone();
      _pass.info[9 * 4] = time;
      _putInfo(10, CelStyle.cloudParams);
      _putInfo(11, CloudWakes.bounds(wakes));
      for (var k = 0; k < 3; k++) {
        _putInfo(12 + k, vm.Vector4(sizes[4 * k], sizes[4 * k + 1],
            sizes[4 * k + 2], sizes[4 * k + 3]));
      }
      for (var i = 0; i < CloudWakes.maxSegments; i++) {
        final s = i < wakes.length ? wakes[i] : null;
        _putInfo(15 + 2 * i, s?.a ?? zero);
        _putInfo(15 + 2 * i + 1, s?.b ?? zero);
      }
    }
  }

  vm.Vector3 _lastMoon = vm.Vector3(0, -1, 0);

  /// Rayos de sol entre las nubes (§8.2.8): de día, si no es calidad
  /// Baja (pasos de nube ×2) y con las nubes a la vista.
  void _updateShafts(vm.Vector3 camera, double time, vm.Vector3 sunDirection,
      vm.Vector3 sunColor) {
    final shafts = _shafts;
    if (shafts == null) return;
    final sun = sunDirection.normalized();
    final sunUp = sun.dot(camera.normalized());
    final day = ((sunUp + 0.02) / 0.22).clamp(0.0, 1.0);
    final on = _visible && _stepScale < 1.9 && day > 0 && shaftScale > 0.02;
    shafts.enabled = on;
    shafts.composite
      ..[0] = sunColor.x * 1.0
      ..[1] = sunColor.y * 0.88
      ..[2] = sunColor.z * 0.62
      ..[3] = on
          ? shaftStrength * shaftScale * day * (1 - 0.9 * titanShade)
          : 0;
    if (!on) return;
    final info = shafts.info;
    void put(int slot, double x, double y, double z, double w) {
      info[slot * 4] = x;
      info[slot * 4 + 1] = y;
      info[slot * 4 + 2] = z;
      info[slot * 4 + 3] = w;
    }

    put(0, field.innerRadius, field.outerRadius, field.seaRadius,
        field.coverage);
    put(1, field.coverageScale, field.shapeScale, 0, 0);
    final wind = CloudField.wind;
    put(2, wind.x, wind.y, wind.z, time);
    final seed = field.seedOffset;
    put(3, seed.x, seed.y, seed.z, 0);
    put(4, sun.x, sun.y, sun.z, 0);
    shafts.blurInfo
      ..[0] = sun.x
      ..[1] = sun.y
      ..[2] = sun.z;
  }
}
