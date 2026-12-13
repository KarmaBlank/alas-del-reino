import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/rain_shelter.dart';

/// El mapa de techos de la lluvia en la GPU (`clima.md` §10.11): una
/// textura de un byte por columna y el marco donde vale. Lo leen
/// `rain.fmat` (las gotas y los copos) y `terrain.fmat` (las
/// salpicaduras). Se arma de a filas cada cuadro y se sube solo cuando
/// hay un mapa nuevo.
class ShelterUniforms {
  final RainShelter shelter = RainShelter();


  /// Se crea con el primer mapa (las pruebas sin GPU nunca llegan).
  Texture2D? _texture;
  int _uploaded = -1;
  bool _empty = true;

  /// x, y, z: el eje 1 del mapa; w: su lado (u).
  final vm.Vector4 axis1 = vm.Vector4(1, 0, 0, 12);

  /// x, y, z: el eje 2; w: el alto máximo que guarda un byte (u).
  final vm.Vector4 axis2 = vm.Vector4(0, 0, 1, RainShelter.range);

  /// El origen del mapa (la cámara al armarlo) y su arriba.
  final vm.Vector3 origin = vm.Vector3.zero();
  final vm.Vector3 up = vm.Vector3(0, 1, 0);

  /// Lejos de esto del origen, el mapa se rearma entero de una vez (un
  /// salto de cámara); si no, de a filas.
  static const _jump = 3.0;

  /// Cuánto techo hay sobre la cámara (0 al aire, 1 bajo techo), del mapa
  /// listo: para lo que no tiene el mapa (más allá de su borde).
  double cameraCover = 0;

  /// Avanza el mapa con la cámara en [camera]; [roofAt] null: no hay nada
  /// que tape (se vacía una vez).
  void update(vm.Vector3 camera, double? Function(vm.Vector3 dir)? roofAt) {
    final watch = Stopwatch()..start();
    _update(camera, roofAt);
    final us = watch.elapsedMicroseconds;
    _sumUs += us;
    _count++;
    if (us > _worstUs) _worstUs = us;
  }

  static int _sumUs = 0, _count = 0, _worstUs = 0;

  /// Lo que costó armar el mapa por cuadro desde la última vez (para las
  /// fotos): «media µs (peor µs)». Lo vuelve a cero.
  static String takeCost() {
    final avg = _count == 0 ? 0 : _sumUs / _count;
    final line = '${avg.toStringAsFixed(0)} µs (peor $_worstUs µs)';
    _sumUs = _count = _worstUs = 0;
    return line;
  }

  void _update(vm.Vector3 camera, double? Function(vm.Vector3 dir)? roofAt) {
    if (roofAt == null) {
      if (!_empty) {
        shelter.clear();
        _empty = true;
        _upload(camera);
      }
      cameraCover = 0;
      return;
    }
    _empty = false;
    if (shelter.origin.distanceTo(camera) > _jump) {
      shelter.build(camera, roofAt);
      _upload(camera);
    } else if (shelter.step(camera, roofAt)) {
      _upload(camera);
    }
    cameraCover = 1 - shelter.openAt(camera);
  }

  void _upload(vm.Vector3 camera) {
    if (_uploaded == shelter.version) return;
    _uploaded = shelter.version;
    final map = shelter.map;
    for (var k = 0; k < quads.length; k++) {
      quads[k].setValues(
          RainShelter.decode(map[k * 4]),
          RainShelter.decode(map[k * 4 + 1]),
          RainShelter.decode(map[k * 4 + 2]),
          RainShelter.decode(map[k * 4 + 3]));
    }
    final t = _texture;
    if (t == null) {
      _texture = Texture2D.fromData(shelter.map, shelter.cells, shelter.cells,
          format: DataTextureFormat.r8);
    } else {
      t.gpuTexture.overwrite(ByteData.sublistView(shelter.map));
    }
    final e1 = shelter.e1, e2 = shelter.e2;
    axis1.setValues(e1.x, e1.y, e1.z, shelter.span);
    axis2.setValues(e2.x, e2.y, e2.z, RainShelter.range);
    origin.setFrom(_empty ? camera : shelter.origin);
    up.setFrom(shelter.up);
    version++;
  }

  /// El mapa en alturas (u) para `rain.fmat`: 4 columnas por vec4, fila
  /// por fila (`shelter_q0..63`). Ahí no va en textura: con un sampler el
  /// material de la lluvia dejaba de dibujarse.
  late final List<vm.Vector4> quads = List.generate(
      shelter.cells * shelter.cells ~/ 4,
      (_) => vm.Vector4.all(-RainShelter.range));

  /// Sube con cada mapa nuevo.
  int version = 0;
  final Expando<int> _applied = Expando();

  /// Pone el mapa en [m] si lo declara (`shelter_map`) y cambió.
  void applyTo(PreprocessedMaterial m) {
    final t = _texture;
    if (t == null || _applied[m] == version) return;
    _applied[m] = version;
    final p = m.parameters;
    if (p.hasParameter('shelter_q0')) {
      for (var k = 0; k < quads.length; k++) {
        p.setVec4('shelter_q$k', quads[k]);
      }
    } else if (p.hasParameter('shelter_map')) {
      p.setTexture('shelter_map', t.gpuTexture, sampler: t.sampledSampler);
    } else {
      return;
    }
    if (p.hasParameter('shelter_cover')) {
      p.setFloat('shelter_cover', cameraCover);
    }
    p
      ..setVec4('shelter_axis1', axis1)
      ..setVec4('shelter_axis2', axis2)
      ..setVec3('shelter_origin', origin)
      ..setVec3('shelter_up', up);
  }
}
