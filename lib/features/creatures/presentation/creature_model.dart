import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/creature_mesh.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../../../core/workers/worker_pool.dart';

/// Lo que sale del isolate: vértices intercalados, índices y marcos de
/// reposo (`criaturas.md` §10.2: armar una malla no frena el cuadro).
class CreatureMeshData {
  CreatureMeshData(this.main, this.mainIdx, this.glow, this.glowIdx,
      this.rest, this.jointCount);
  final Float32List main, glow;
  final TypedData mainIdx, glowIdx;
  final Float64List rest;
  final int jointCount;

  static CreatureMeshData build(
    int species,
    int seed,
    bool reduced, [
    double growth = 1,
    double rareOdds = rareChance,
  ]) {
    final g = CreatureGenome(
      speciesByNumber(species)!,
      seed,
      growth: growth,
      rareOdds: rareOdds,
    );
    return of(g, reduced);
  }

  /// La malla de un genoma ya armado (la fauna, `fauna_por_planeta.md`
  /// §6: especies fuera del Códice).
  static CreatureMeshData of(CreatureGenome g, bool reduced) {
    final m = CreatureMesh(g, reduced: reduced);
    return CreatureMeshData(
      m.main.interleaved(),
      m.main.indices(),
      m.glow.interleaved(),
      m.glow.indices(),
      Float64List.fromList(m.restFrames),
      m.body.joints.length,
    );
  }

  /// Arma la malla en un isolate.
  static Future<CreatureMeshData> buildAsync(
    int species,
    int seed,
    bool reduced, [
    double growth = 1,
    double rareOdds = rareChance,
  ]) => WorkerPool.heavy.run(
        (Object? _) => build(species, seed, reduced, growth, rareOdds), null);

  /// [of] en un isolate.
  static Future<CreatureMeshData> ofAsync(CreatureGenome g, bool reduced) =>
      WorkerPool.heavy.run((Object? _) => of(g, reduced), null);
}

/// Una criatura dibujada (`criaturas.md` §4.6): una malla con skinning
/// (1 llamada de dibujo, 2 si brilla) y un nodo por articulación. Cada
/// cuadro se le pasan los marcos que calcula su cuerpo procedural.
class CreatureModel {
  /// Modo de prueba (`--silueta`): todo en negro plano, para juzgar el
  /// contorno (`fauna_por_planeta.md` §6).
  static bool silhouette = false;

  CreatureModel(this.data, {required vm.Vector3 glowColor}) {
    final skin = Skin();
    for (var j = 0; j < data.jointCount; j++) {
      final node = Node(name: 'criatura-j$j');
      final rest = _matrix(data.rest, j, 1, null);
      node.localTransform = rest.clone();
      skin.joints.add(node);
      skin.inverseBindMatrices.add(vm.Matrix4.inverted(rest));
      _joints.add(node);
      root.add(node);
    }
    final body = _body = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..emissiveFactor = vm.Vector4(0.03, 0.028, 0.025, 1)
      ..roughnessFactor = 0.85;
    final glow = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..emissiveFactor =
          vm.Vector4(glowColor.x * 0.9, glowColor.y * 0.9, glowColor.z * 0.9, 1)
      ..roughnessFactor = 0.5;
    if (silhouette) {
      for (final m in [body, glow]) {
        m
          ..baseColorFactor = vm.Vector4(0, 0, 0, 1)
          ..vertexColorWeight = 0
          ..emissiveFactor = vm.Vector4(0, 0, 0, 1)
          ..roughnessFactor = 1;
      }
    }
    for (final (verts, idx, material) in [
      (data.main, data.mainIdx, body),
      (data.glow, data.glowIdx, glow),
    ]) {
      final count = verts.length ~/ 26;
      if (count == 0) continue;
      final geometry = SkinnedGeometry()
        ..uploadVertexData(
          verts,
          count,
          idx,
          indexType: idx is Uint16List ? gpu.IndexType.int16 : gpu.IndexType.int32,
        );
      final node = Node(mesh: Mesh(geometry, material))
        ..skin = skin
        // Presupuesto (§10): sin sombra salvo las cercanas ([castShadow])
        // y fuera del reflejo del agua (esa capa no entra en el espejo).
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      _meshes.add(node);
      root.add(node);
    }
  }

  final CreatureMeshData data;
  final Node root = Node(name: 'criatura');
  late final PhysicallyBasedMaterial _body;
  double _flashShown = 0;

  /// El destello de un golpe (`combate.md` §4.6.1): [k] 0–1 suma un
  /// brillo del color ([r], [g], [b]) a toda la malla. 0 lo apaga.
  void flash(double k, double r, double g, double b) {
    if (silhouette || k == _flashShown && k == 0) return;
    _flashShown = k;
    _setEmissive(r * k, g * k, b * k);
  }

  /// Relleno ambiental en el agua (`fauna_por_planeta.md` §6.2): el agua
  /// devuelve luz fría desde abajo, así el lado en sombra de una manta no
  /// queda negro. [w] 0–1 (fuera del agua, 0). Un uniforme, sin costo.
  void wetFill(double w) {
    if (silhouette) return;
    final q = (w * 20).roundToDouble() / 20;
    if (q == _wet) return;
    _wet = q;
    // Con un destello encendido, lo pone el destello al apagarse.
    if (_flashShown == 0) _setEmissive(0, 0, 0);
  }

  double _wet = 0;

  void _setEmissive(double r, double g, double b) {
    _body.emissiveFactor = vm.Vector4(
      0.03 + 0.07 * _wet + r,
      0.028 + 0.1 * _wet + g,
      0.025 + 0.12 * _wet + b,
      1,
    );
  }
  final List<Node> _joints = [];
  final List<Node> _meshes = [];
  bool _shadow = false;

  /// Llamadas de dibujo por pase (1, o 2 si tiene partes que brillan).
  int get drawCost => _meshes.length;

  /// Sombra solo para las cercanas (`CreatureLod`).
  set castShadow(bool on) {
    if (on == _shadow) return;
    _shadow = on;
    for (final m in _meshes) {
      m.shadowCastingMode = on ? ShadowCastingMode.on : ShadowCastingMode.off;
    }
  }

  /// Pone cada articulación en su marco. [fade] (0–1) achica todo hacia
  /// [center]: así aparece y se va sin saltos (como los avatares del coop).
  void pose(Float64List frames, double fade, vm.Vector3 center) {
    // Sin cierres ni matrices nuevas por cuadro: se escribe en la matriz
    // del nodo y se reasigna (eso la marca sucia).
    for (var j = 0; j < _joints.length; j++) {
      final node = _joints[j];
      final m = node.localTransform;
      _matrix(frames, j, fade, center, m);
      node.localTransform = m;
    }
  }

  static vm.Matrix4 _matrix(
    Float64List f,
    int j,
    double scale,
    vm.Vector3? center, [
    vm.Matrix4? out,
  ]) {
    final o = j * 12;
    final m = out ?? vm.Matrix4.zero();
    final s = m.storage;
    var px = f[o], py = f[o + 1], pz = f[o + 2];
    if (center != null && scale != 1) {
      px = center.x + (px - center.x) * scale;
      py = center.y + (py - center.y) * scale;
      pz = center.z + (pz - center.z) * scale;
    }
    s[0] = f[o + 3] * scale;
    s[1] = f[o + 4] * scale;
    s[2] = f[o + 5] * scale;
    s[3] = 0;
    s[4] = f[o + 6] * scale;
    s[5] = f[o + 7] * scale;
    s[6] = f[o + 8] * scale;
    s[7] = 0;
    s[8] = f[o + 9] * scale;
    s[9] = f[o + 10] * scale;
    s[10] = f[o + 11] * scale;
    s[11] = 0;
    s[12] = px;
    s[13] = py;
    s[14] = pz;
    s[15] = 1;
    return m;
  }

  void dispose() => root.parent?.remove(root);
}
