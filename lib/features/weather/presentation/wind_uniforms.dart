import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/wind_field.dart';
import '../domain/wind_waves.dart';

/// Las ráfagas cercanas para los shaders (`clima.md` §11.3): hasta
/// [maxFronts] frentes de [WindField] alrededor de la cámara, ya pasados a
/// números chicos (relativos a [origin]) para que la GPU no pierda
/// precisión a 12 500 u del centro. Los usan el pasto
/// (`grass_tiles.fmat`) y los árboles y arbustos (`scenery.fmat`), con la
/// misma cuenta que [WindField.gustAt]:
///
/// `fase = a − (p − origen)·eje × eje.w × l`; ráfaga = `pico · sen²(π·fase)
/// · franja`, con la franja de costado como en [GustFront.lateral].
class WindUniforms {
  static const maxFronts = 4;

  /// xyz: el rumbo del viento; w: 1 / velocidad del frente.
  final vm.Vector4 axis = vm.Vector4.zero();

  /// xyz: el eje de costado; w: el viento de fondo (0..1).
  final vm.Vector4 side = vm.Vector4.zero();

  /// xyz: el origen (la cámara); w: el período de las franjas (u).
  final vm.Vector4 origin = vm.Vector4.zero();

  /// Por frente: la fase en el origen, 1 / largo (s), la cumbre (0 = no
  /// hay) y el corrimiento de su franja (0..1) y su medio ancho (u).
  final vm.Vector4 phase = vm.Vector4.zero();
  final vm.Vector4 invLength = vm.Vector4.zero();
  final vm.Vector4 peak = vm.Vector4.zero();
  final vm.Vector4 offset = vm.Vector4.zero();
  final vm.Vector4 halfWidth = vm.Vector4.all(1);

  /// Las olas de la brisa (§11.7): xyz el rumbo en el suelo de la cámara,
  /// w la amplitud con el fondo de ahí; y las fases en la cámara
  /// (principal, marejada, costado) con el costado en `wave_side`.
  final WindWaves waves = WindWaves();
  final vm.Vector4 waveAxis = vm.Vector4(1, 0, 0, 0.45);
  final vm.Vector4 waveSide = vm.Vector4(0, 0, 1, 0);
  final vm.Vector4 wavePhase = vm.Vector4.zero();

  /// Sube cada vez que cambian (para no reescribir los materiales).
  int version = 0;
  final Expando<int> _applied = Expando();

  /// Arma los frentes que tocan algo a menos de [radius] u de [camera] al
  /// tiempo [time] con el fondo [base].
  void pack(vm.Vector3 camera, double time, double base,
      {int seed = 0, double radius = 90}) {
    final dir = WindField.direction, ax = WindField.sideAxis;
    axis.setValues(dir.x, dir.y, dir.z, 1 / WindField.frontSpeed);
    side.setValues(ax.x, ax.y, ax.z, base);
    origin.setValues(camera.x, camera.y, camera.z, WindField.sidePeriod);
    waves.advance(camera, time, dir);
    final wa = waves.axis, ws = waves.side;
    waveAxis.setValues(wa.x, wa.y, wa.z, WindWaves.amplitude(base));
    waveSide.setValues(ws.x, ws.y, ws.z, 0);
    wavePhase.setValues(waves.phase1, waves.phase2, waves.phase3, 0);
    final tau = WindField.frontTime(camera, time);
    final sideHere = camera.dot(ax);
    final fronts = WindField.frontsNear(camera, time, base,
        radius: radius, seed: seed);
    for (var i = 0; i < maxFronts; i++) {
      final f = i < fronts.length ? fronts[i] : null;
      final x = sideHere / WindField.sidePeriod + (f?.sideOffset ?? 0);
      phase[i] = f == null ? -1 : (tau - f.start) / f.length;
      invLength[i] = f == null ? 0 : 1 / f.length;
      peak[i] = f?.peak ?? 0;
      offset[i] = x - x.floorToDouble();
      halfWidth[i] = f?.halfWidth ?? 1;
    }
    version++;
  }

  /// Los pone en [m] si es un material con viento (los que no declaran
  /// `gust_axis` se saltan: escribirles lanza y congela el cuadro).
  void applyTo(PreprocessedMaterial m) {
    if (_applied[m] == version) return;
    _applied[m] = version;
    if (!m.parameters.hasParameter('gust_axis')) return;
    m.parameters
      ..setVec4('gust_axis', axis)
      ..setVec4('gust_side', side)
      ..setVec4('gust_origin', origin)
      ..setVec4('gust_phase', phase)
      ..setVec4('gust_inv_length', invLength)
      ..setVec4('gust_peak', peak)
      ..setVec4('gust_offset', offset)
      ..setVec4('gust_half_width', halfWidth)
      ..setVec4('wave_axis', waveAxis)
      ..setVec4('wave_side', waveSide)
      ..setVec4('wave_phase', wavePhase);
  }
}
