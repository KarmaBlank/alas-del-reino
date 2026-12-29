import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/creature_mesh.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../../../core/workers/worker_pool.dart';
import 'creature_crowd.dart';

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

  /// Con [crowd], el cuerpo se dibuja junto con las demás
  /// (`rendimiento.md` §10.17); sin ella, por su cuenta.
  CreatureModel(this.data, {required this.glowColor, this.crowd}) {
    for (var j = 0; j < data.jointCount; j++) {
      final rest = _matrix(data.rest, j, 1, null);
      _world.setRange(j * 16, j * 16 + 16, rest.storage);
      _inverse.setRange(j * 16, j * 16 + 16, vm.Matrix4.inverted(rest).storage);
    }
    if (_alone || data.glow.isNotEmpty) _buildRig();
  }

  final CreatureCrowd? crowd;
  final vm.Vector3 glowColor;

  /// Lo del cuerpo opaco, igual en todas.
  static PhysicallyBasedMaterial bodyMaterial() => PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.03, 0.028, 0.025, 1)
    ..roughnessFactor = 0.85;

  /// Los marcos de sus huesos en el mundo y el inverso del reposo, 16
  /// números por hueso.
  late final Float32List _world = Float32List(data.jointCount * 16);
  late final Float32List _inverse = Float32List(data.jointCount * 16);

  // ── Lo que lee la manada ───────────────────────────────────────────

  bool inCrowd = false;
  CrowdSlot? slot;
  bool _moved = true, _posed = false;

  /// Si su cuerpo va en la malla común en este cuadro.
  bool get joinsCrowd => !_alone && _posed;

  /// Si se movió desde la última vez que se preguntó.
  bool takeMoved() {
    final m = _moved;
    _moved = false;
    return m;
  }

  /// Sus matrices de hueso (mundo × inverso del reposo) en [out].
  void writeJoints(Float32List out, int at) {
    final a = _world, b = _inverse;
    for (var o = 0; o < a.length; o += 16) {
      final a0 = a[o], a1 = a[o + 1], a2 = a[o + 2], a3 = a[o + 3];
      final a4 = a[o + 4], a5 = a[o + 5], a6 = a[o + 6], a7 = a[o + 7];
      final a8 = a[o + 8], a9 = a[o + 9], a10 = a[o + 10], a11 = a[o + 11];
      final a12 = a[o + 12], a13 = a[o + 13];
      final a14 = a[o + 14], a15 = a[o + 15];
      for (var c = o; c < o + 16; c += 4) {
        final x = b[c], y = b[c + 1], z = b[c + 2], w = b[c + 3];
        out[at + c] = a0 * x + a4 * y + a8 * z + a12 * w;
        out[at + c + 1] = a1 * x + a5 * y + a9 * z + a13 * w;
        out[at + c + 2] = a2 * x + a6 * y + a10 * z + a14 * w;
        out[at + c + 3] = a3 * x + a7 * y + a11 * z + a15 * w;
      }
    }
  }

  // ── Lo propio ──────────────────────────────────────────────────────

  /// Con un tinte del momento (o sin manada) se dibuja sola: el material de
  /// la manada es de todas.
  bool get _alone =>
      crowd == null || silhouette || _flashShown != 0 || _wet != 0;

  /// Sus nodos y mallas propias; solo si hacen falta.
  void _buildRig() {
    if (_joints.isNotEmpty) return;
    final skin = Skin();
    for (var j = 0; j < data.jointCount; j++) {
      final node = Node(name: 'criatura-j$j');
      node.localTransform =
          vm.Matrix4.fromFloat32List(_world.sublist(j * 16, j * 16 + 16));
      skin.joints.add(node);
      skin.inverseBindMatrices.add(
          vm.Matrix4.fromFloat32List(_inverse.sublist(j * 16, j * 16 + 16)));
      _joints.add(node);
      root.add(node);
    }
    final body = _body;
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
    for (final (verts, idx, material, isBody) in [
      (data.main, data.mainIdx, body, true),
      (data.glow, data.glowIdx, glow, false),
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
        ..shadowCastingMode =
            _shadow ? ShadowCastingMode.on : ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      if (isBody) {
        node.visible = _alone;
        _ownBody = node;
      }
      _meshes.add(node);
      root.add(node);
    }
  }

  Node? _ownBody;

  /// Pasa el cuerpo de la manada a lo propio o al revés, en el mismo cuadro.
  void _chooseBody() {
    final alone = _alone;
    if (alone) _buildRig();
    if (_ownBody case final n? when n.visible != alone) n.visible = alone;
  }

  final CreatureMeshData data;
  final Node root = Node(name: 'criatura');
  final PhysicallyBasedMaterial _body = bodyMaterial();
  double _flashShown = 0;

  /// El destello de un golpe (`combate.md` §4.6.1): [k] 0–1 suma un
  /// brillo del color ([r], [g], [b]) a toda la malla. 0 lo apaga.
  void flash(double k, double r, double g, double b) {
    if (silhouette || k == _flashShown && k == 0) return;
    _flashShown = k;
    _setEmissive(r * k, g * k, b * k);
    _chooseBody();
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
    _chooseBody();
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
  int get drawCost =>
      (data.main.isEmpty ? 0 : 1) + (data.glow.isEmpty ? 0 : 1);

  bool get castShadow => _shadow;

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
    for (var j = 0; j < data.jointCount; j++) {
      _frame(frames, j, fade, center, _world, j * 16);
    }
    _moved = _posed = true;
    crowd?.add(this);
    // Sin cierres ni matrices nuevas por cuadro: se escribe en la matriz
    // del nodo y se reasigna (eso la marca sucia).
    for (var j = 0; j < _joints.length; j++) {
      final node = _joints[j];
      final m = node.localTransform;
      m.storage.setRange(0, 16, _world, j * 16);
      node.localTransform = m;
    }
  }

  static vm.Matrix4 _matrix(
    Float64List f,
    int j,
    double scale,
    vm.Vector3? center,
  ) {
    final m = vm.Matrix4.zero();
    _frame(f, j, scale, center, m.storage, 0);
    return m;
  }

  static void _frame(Float64List f, int j, double scale, vm.Vector3? center,
      Float32List s, int at) {
    final o = j * 12;
    var px = f[o], py = f[o + 1], pz = f[o + 2];
    if (center != null && scale != 1) {
      px = center.x + (px - center.x) * scale;
      py = center.y + (py - center.y) * scale;
      pz = center.z + (pz - center.z) * scale;
    }
    s[at] = f[o + 3] * scale;
    s[at + 1] = f[o + 4] * scale;
    s[at + 2] = f[o + 5] * scale;
    s[at + 3] = 0;
    s[at + 4] = f[o + 6] * scale;
    s[at + 5] = f[o + 7] * scale;
    s[at + 6] = f[o + 8] * scale;
    s[at + 7] = 0;
    s[at + 8] = f[o + 9] * scale;
    s[at + 9] = f[o + 10] * scale;
    s[at + 10] = f[o + 11] * scale;
    s[at + 11] = 0;
    s[at + 12] = px;
    s[at + 13] = py;
    s[at + 14] = pz;
    s[at + 15] = 1;
  }

  void dispose() => root.parent?.remove(root);
}
