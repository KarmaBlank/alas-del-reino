import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'package:flutter/foundation.dart' show ValueNotifier, internal;
import 'package:flutter_scene/src/render/debug_view.dart';
import 'package:flutter_scene/src/skin.dart';
import 'package:flutter_scene/src/camera.dart';
import 'package:flutter_scene/src/components/camera_component.dart';
import 'package:flutter_scene/src/components/directional_light_component.dart';
import 'package:flutter_scene/src/components/environment_volume_component.dart';
import 'package:flutter_scene/src/components/irradiance_volume_component.dart';
import 'package:flutter_scene/src/components/point_light_component.dart';
import 'package:flutter_scene/src/components/rect_area_light_component.dart';
import 'package:flutter_scene/src/components/planar_reflector_component.dart';
import 'package:flutter_scene/src/components/reflection_probe_component.dart';
import 'package:flutter_scene/src/components/semantics_component.dart';
import 'package:flutter_scene/src/components/spot_light_component.dart';
import 'package:flutter_scene/src/geometry/geometry.dart';
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:flutter_scene/src/instanced_mesh.dart' show InstanceRange;
import 'package:flutter_scene/src/light.dart' show ShadowCastingMode;
import 'package:flutter_scene/src/material/material.dart';
import 'package:flutter_scene/src/render/bvh.dart';
import 'package:flutter_scene/src/render/custom_render_pass.dart';
import 'package:flutter_scene/src/render/draw_owner.dart';
import 'package:flutter_scene/src/render/instance_packing.dart'
    show invalidateRetainedInstanceData;
import 'package:flutter_scene/src/mesh_draw.dart';
import 'package:flutter_scene/src/render/lod.dart';
import 'package:flutter_scene/src/render/occlusion.dart';
import 'package:flutter_scene/src/render/render_layers.dart';
import 'package:flutter_scene/src/render_view.dart';

/// One drawable primitive in the flat render layer.
///
/// A [RenderItem] is created when a mesh-bearing node is mounted into a
/// scene and lives until that node is unmounted or its geometry changes. The
/// scene pre-pass refreshes [material], [visible], [frustumCulled], and
/// [worldTransform] each frame; the render passes iterate the flat
/// [RenderScene] and never walk the node tree.
class RenderItem implements DrawOwner {
  RenderItem({required this.geometry, required Material material})
    : _material = material,
      geometryIdentity = identityHashCode(geometry),
      materialIdentity = identityHashCode(material);

  /// Vertex and index data for this primitive.
  final Geometry geometry;

  /// The mesh part this item draws, for its [MeshDrawSelector].
  @internal
  MeshDrawSource? drawSource;

  /// Shader and per-material parameters.
  Material get material => _material;
  set material(Material value) {
    if (identical(_material, value)) return;
    _material = value;
    materialIdentity = identityHashCode(value);
  }

  Material _material;

  /// Identity sort keys for [geometry] and [material], cached so the batching
  /// sorts in the depth prepass and shadow encoder compare plain integers.
  /// Those comparators run O(n log n) times per pass per frame, and
  /// identityHashCode is a runtime call that installs a hash in the object
  /// header on first use. [materialIdentity] is refreshed by the setter above.
  final int geometryIdentity;
  int materialIdentity;

  /// Level-of-detail state, set by an [LodComponent] when the item is
  /// registered. When non-null the encoder picks one of its levels per view
  /// (or culls) from the item's projected screen size, instead of drawing
  /// [geometry] and [material]. Those serve as the highest-detail fallback
  /// and the source of [cullBounds].
  LodSelection? lod;

  /// The `Node` that owns this item, set once when the item is registered.
  ///
  /// Typed as `Object?` to keep the render layer free of a node import (the
  /// same reason [RenderScene.widgetComponents] is loosely typed). Consumers
  /// that need the node (the object-filtered draw's node predicate and
  /// per-node color) cast it back to `Node`.
  Object? sourceNode;

  /// Makes the next pre-pass enter [sourceNode]. Set with it.
  void Function()? onSourceDirty;

  @override
  void markSourceDirty() => onSourceDirty?.call();

  /// Whether the owning node and all of its ancestors are visible.
  /// Refreshed each frame by the scene pre-pass.
  bool visible = false;

  /// Mirrors the owning `MeshPrimitive.visible`, refreshed each frame.
  /// Ands with [visible] to gate the color passes; independent of
  /// [castsShadows], so a primitive can be excluded from color while still
  /// casting a shadow.
  bool primitiveVisible = true;

  /// Mirrors the owning node's frustum-cull opt-in, refreshed each frame.
  bool frustumCulled = true;

  /// The owning node's render layers (a 32-bit bitmask), refreshed each
  /// frame. A render pass skips this item when its view's layer mask does
  /// not intersect (`layers & layerMask == 0`).
  int layers = kRenderLayerAll;

  /// The owning node's [Node.renderOrder], the first sort key of its pass.
  double renderOrder = 0.0;

  /// The owning node's light channels (an 8-bit bitmask), refreshed each
  /// frame. A light shades this item only when its own channel mask
  /// intersects (`light.channelMask & lightChannelMask != 0`), and a
  /// directional light's caster mask is tested against it the same way.
  int lightChannelMask = 0xFF;

  /// The owning node's effective surface debug view override, refreshed each
  /// frame (null inherits the scene's view). See `Node.debugView`.
  DebugView? debugView;

  /// Whether the owning node's world transform reverses triangle winding.
  bool nodeWindingFlipped = false;

  /// Whether this item's base geometry needs reversed native winding.
  bool get windingFlipped => windingFor(geometry);

  /// Stores the owning node's transform parity.
  @internal
  void refreshWinding(bool value) => nodeWindingFlipped = value;

  /// Returns the winding parity for [drawnGeometry].
  ///
  /// A selected level of detail can use a different source convention from
  /// the item's base geometry.
  @internal
  bool windingFor(Geometry drawnGeometry) =>
      nodeWindingFlipped != drawnGeometry.sourceWindingFlipped;

  /// Mirrors the owning node's `shadowStatic` promise, refreshed each frame.
  /// Static casters render into cached shadow tiles; dynamic casters render
  /// every frame (see the shadow cache).
  bool shadowStatic = false;

  /// Mirrors the owning node's `shadowCastingMode`, refreshed each frame.
  ShadowCastingMode shadowCastingMode = ShadowCastingMode.on;

  /// Mirrors the owning `MeshPrimitive.castsShadow`, refreshed each frame.
  /// Kept apart from [shadowCastingMode] rather than folded into it: a
  /// primitive opting out must stop the casting without also pulling a
  /// shadows-only node back into the color image.
  bool primitiveCastsShadow = true;

  /// Whether this item renders into shadow maps at all.
  bool get castsShadows =>
      primitiveCastsShadow && shadowCastingMode != ShadowCastingMode.off;

  /// Whether this item casts from every face, ignoring material culling.
  bool get shadowDoubleSided =>
      shadowCastingMode == ShadowCastingMode.doubleSided;

  /// Whether this item draws into the color image this frame: visible, its
  /// primitive shown, and not a shadows-only caster. The shadow passes test
  /// [castsShadows] instead, so the two are independent.
  bool get drawsColor =>
      visible &&
      primitiveVisible &&
      shadowCastingMode != ShadowCastingMode.shadowsOnly;

  /// The owning node's joints texture and its edge length in texels, or
  /// null/0 for an unskinned node. Refreshed each frame from the node's
  /// [Skin]. Carried per item rather than on the geometry so nodes sharing
  /// one skinned geometry (clones of a skinned model) each draw with their
  /// own skeleton; every render pass applies it via [applyJointsTexture]
  /// just before binding a draw.
  gpu.Texture? jointsTexture;
  gpu.Texture? previousJointsTexture;
  int jointsTextureWidth = 0;

  /// Applies this item's joints texture to [drawnGeometry] (which differs
  /// from [geometry] when a level of detail was selected). No-op for
  /// unskinned items. Render passes call this immediately before the
  /// geometry's bind, so a geometry shared between skinned items holds the
  /// right skeleton for each draw.
  void applyJointsTexture(Geometry drawnGeometry) {
    final texture = jointsTexture;
    if (texture == null) return;
    drawnGeometry.setJointsTexture(texture, jointsTextureWidth);
  }

  /// The owning node's live morph target weights, or null for an unmorphed
  /// node. Refreshed each frame. Carried per item (like [jointsTexture]) so
  /// nodes sharing one morphed geometry each draw with their own weights.
  Float32List? morphWeights;

  /// Applies this item's morph weights to [drawnGeometry]. No-op for
  /// unmorphed items. Render passes call this immediately before the
  /// geometry's bind, next to [applyJointsTexture].
  void applyMorphWeights(Geometry drawnGeometry) {
    final weights = morphWeights;
    if (weights == null) return;
    drawnGeometry.setMorphWeights(weights);
  }

  /// World-space transform, refreshed each frame from the owning node.
  final Matrix4 worldTransform = Matrix4.identity();

  /// The previous frame's world-space transform, for motion vector rendering.
  final Matrix4 previousWorldTransform = Matrix4.identity();

  /// Worldloom: which branch it hangs from, while `DrawCensus` is on.
  String? tag;

  /// Whether this item moved, deformed, or changed instances this frame.
  bool isMoving = false;

  /// Start index of this item's punctual-light list in the shared per-frame
  /// light-index buffer, and how many lights follow. Refreshed each frame by
  /// the light culler; the shader loops that slice so a fragment only shades
  /// the lights that reach this item. `count` 0 means no punctual lights.
  int lightListOffset = 0;
  int lightListCount = 0;

  /// Scratch accumulator the light culler appends this item's light indices to
  /// before flattening them into the shared buffer. Reused across frames to
  /// avoid per-item allocation; cleared at the start of each cull.
  final List<int> lightScratch = [];

  /// The owning node's highlight color (linear RGBA), or null when the node
  /// is not highlighted. Refreshed each frame; the selection-outline pass
  /// draws only highlighted items, using this as the mask color.
  Vector4? highlightColor;

  /// Index into [RenderScene.items] while registered, or `-1`. Maintained
  /// by [RenderScene.add] and [RenderScene.remove] so unregistering is a
  /// swap removal instead of a list scan.
  int sceneSlot = -1;

  /// Per-instance model transforms, or `null` for a non-instanced item.
  ///
  /// When set, this item draws [geometry] / [material] once per entry,
  /// each at `worldTransform * transform`. Refreshed each frame from the
  /// owning [InstancedMeshComponent].
  List<Matrix4>? instanceTransforms;

  /// Per-instance linear RGBA multipliers matching [instanceTransforms].
  List<Vector4>? instanceColors;

  /// Packed custom per-instance attribute floats, [instanceAttributeFloats]
  /// per instance in declaration order, or null when none are supplied.
  Float32List? instanceAttributeData;

  /// Custom attribute floats each instance carries, zero unless the material
  /// declares `instance_attributes`.
  int instanceAttributeFloats = 0;

  /// Per-instance local winding parity matching [instanceTransforms].
  List<bool>? instanceWindingFlipped;

  /// Whether each instance is culled after this item's aggregate BVH test.
  bool cullInstances = false;

  /// Worldloom: the owning mesh's draw distances, or null.
  InstanceRange? instanceRange;

  /// Whether translucent instances are sorted back to front within this item.
  bool sortTransparentInstances = true;

  /// Indices accepted by the current view, or null when every instance passes.
  List<int>? visibleInstanceIndices;

  final List<int> _loose = [];
  late List<int> _visibleInstanceScratch = _loose;

  // Worldloom: the last two cuts of this frame. The depth prepass and the
  // color pass look from the same camera and asked for the same one twice.
  int _dataVersion = 0;

  /// Worldloom: up to how many vertices a layer that rests may cost to be
  /// drawn whole from the copy the card keeps, instead of picking, packing and
  /// uploading its visible instances every frame. What falls outside the view
  /// the card clips, so the image is the same. 0 turns it off.
  static int deviceBudget = 60000;

  // Frames without changes before the card's copy pays for itself.
  static const _restFrames = 8;
  int _dataFrame = 0;
  bool _mixedWinding = false;
  bool _whole = false;
  int _lastSeen = 0;

  // Whether the layer is drawn whole. Not when blended: those are sorted one
  // by one. An [InstanceRange] does not matter: its material folds what is out
  // of range to a point in the vertex stage.
  bool _restsOnDevice(List<Matrix4> instances) =>
      deviceBudget > 0 &&
      CullViews.frame - _dataFrame > _restFrames &&
      !_mixedWinding &&
      instanceWorldData != null &&
      _instanceWorldBounds?.length == instances.length * 6 &&
      instances.length * geometry.deviceVertexCount <= deviceBudget &&
      material.isOpaque();

  // Whether [planes] hold any instance; the one found last goes first.
  bool _seesAny(Float64List planes, int count) {
    final boxes = _instanceWorldBounds!;
    if (_lastSeen < count &&
        !_outsideAny(boxes, _lastSeen * 6, planes, planes.length)) {
      return true;
    }
    for (var i = 0; i < count; i++) {
      if (_outsideAny(boxes, i * 6, planes, planes.length)) continue;
      _lastSeen = i;
      return true;
    }
    return false;
  }
  int _nextCut = 0;
  InstanceCut? _cutA, _cutB;

  /// The cut [visibleInstanceIndices] came from, or null when it was not
  /// computed instance by instance.
  @internal
  InstanceCut? currentCut;

  // Loads the cut of [view] if this frame already made it.
  bool _reuseCut(int view) {
    for (final c in [_cutA, _cutB]) {
      if (c == null || c.view != view || c.version != _dataVersion) continue;
      currentCut = c;
      _visibleInstanceScratch = c.indices;
      visibleInstanceIndices = c.all ? null : c.indices;
      return true;
    }
    return false;
  }

  List<int> _startCut(int view) {
    final InstanceCut c;
    if (_nextCut == 0) {
      c = _cutA ??= InstanceCut();
      _nextCut = 1;
    } else {
      c = _cutB ??= InstanceCut();
      _nextCut = 0;
    }
    currentCut = c
      ..view = view
      ..version = _dataVersion
      ..uploaded = -1;
    return _visibleInstanceScratch = c.indices;
  }

  // Closes the cut, [count] long, and publishes it. The list is written over
  // and trimmed here: clearing it first gave its storage back every time.
  bool _endCut(int count, int total) {
    final c = currentCut!;
    if (c.indices.length > count) c.indices.length = count;
    c.all = c.indices.length == total;
    visibleInstanceIndices = c.all ? null : c.indices;
    return c.indices.isNotEmpty;
  }

  /// Packed world-space instance AABBs, six floats per instance.
  Float32List? _instanceWorldBounds;

  /// Packed world transform and color records, twenty floats per instance plus
  /// [instanceAttributeFloats] custom attribute floats.
  @internal
  Float32List? instanceWorldData;

  /// Combined node/instance winding parity matching [instanceWorldData].
  @internal
  Uint8List? instanceWorldWindingFlipped;

  static final Matrix4 _instanceWorldScratch = Matrix4.zero();
  static final Aabb3 _instanceAabbScratch = Aabb3();

  /// Rebuilds cached world-space bounds and draw data after a node, geometry,
  /// or instance change. Static groups pay this once during setup.
  @internal
  void refreshInstanceData() {
    _depthFitInstanceBounds = null;
    _hiddenVersion = -1;
    _dataVersion++;
    _dataFrame = CullViews.frame;
    final instances = instanceTransforms;
    final bounds = geometry.localBounds;
    final colors = instanceColors;
    if (instances == null) {
      _instanceWorldBounds = null;
      instanceWorldData = null;
      instanceWorldWindingFlipped = null;
      return;
    }
    final boundsLength = instances.length * 6;
    final packedBounds = bounds == null || !cullInstances
        ? null
        : (_instanceWorldBounds?.length == boundsLength
              ? _instanceWorldBounds!
              : Float32List(boundsLength));
    final attributes = instanceAttributeData;
    final attributeFloats = attributes == null ? 0 : instanceAttributeFloats;
    final recordFloats = 20 + attributeFloats;
    final dataLength = instances.length * recordFloats;
    final packedData = colors == null || colors.length != instances.length
        ? null
        : (instanceWorldData?.length == dataLength
              ? instanceWorldData!
              : Float32List(dataLength));
    final packedWinding =
        instanceWorldWindingFlipped?.length == instances.length
        ? instanceWorldWindingFlipped!
        : Uint8List(instances.length);
    final retainedWinding = instanceWindingFlipped;
    // Worldloom: most layers hang from a node that never moved, and the boxes
    // and records are written in plain numbers.
    final placed = !worldTransform.isIdentity();
    var mixed = false;
    var cx = 0.0, cy = 0.0, cz = 0.0, hx = 0.0, hy = 0.0, hz = 0.0;
    if (packedBounds != null) {
      final lo = bounds!.min, hi = bounds.max;
      cx = (lo.x + hi.x) * 0.5;
      cy = (lo.y + hi.y) * 0.5;
      cz = (lo.z + hi.z) * 0.5;
      hx = hi.x - cx;
      hy = hi.y - cy;
      hz = hi.z - cz;
    }
    for (var i = 0; i < instances.length; i++) {
      if (placed) {
        _instanceWorldScratch
          ..setFrom(worldTransform)
          ..multiply(instances[i]);
      }
      final m = placed ? _instanceWorldScratch.storage : instances[i].storage;
      if (packedBounds != null) {
        final x = m[0] * cx + m[4] * cy + m[8] * cz + m[12];
        final y = m[1] * cx + m[5] * cy + m[9] * cz + m[13];
        final z = m[2] * cx + m[6] * cy + m[10] * cz + m[14];
        final ex = m[0].abs() * hx + m[4].abs() * hy + m[8].abs() * hz;
        final ey = m[1].abs() * hx + m[5].abs() * hy + m[9].abs() * hz;
        final ez = m[2].abs() * hx + m[6].abs() * hy + m[10].abs() * hz;
        final offset = i * 6;
        packedBounds[offset] = x - ex;
        packedBounds[offset + 1] = y - ey;
        packedBounds[offset + 2] = z - ez;
        packedBounds[offset + 3] = x + ex;
        packedBounds[offset + 4] = y + ey;
        packedBounds[offset + 5] = z + ez;
      }
      if (packedData != null) {
        final offset = i * recordFloats;
        for (var k = 0; k < 16; k++) {
          packedData[offset + k] = m[k];
        }
        final color = colors![i].storage;
        packedData[offset + 16] = color[0];
        packedData[offset + 17] = color[1];
        packedData[offset + 18] = color[2];
        packedData[offset + 19] = color[3];
        if (attributeFloats > 0) {
          packedData.setRange(
            offset + 20,
            offset + recordFloats,
            attributes!,
            i * attributeFloats,
          );
        }
      }
      final instanceFlipped =
          retainedWinding?[i] ?? (instances[i].determinant() < 0);
      packedWinding[i] = windingFlipped != instanceFlipped ? 1 : 0;
      mixed = mixed || packedWinding[i] != packedWinding[0];
    }
    _mixedWinding = mixed;
    _instanceWorldBounds = packedBounds;
    if (packedData != null) invalidateRetainedInstanceData(packedData);
    instanceWorldData = packedData;
    instanceWorldWindingFlipped = packedWinding;
  }

  /// Refreshes [visibleInstanceIndices] and returns whether anything remains.
  @internal
  bool cullVisibleInstances(Frustum frustum, List<Plane> additionalPlanes) {
    final instances = instanceTransforms;
    final bounds = geometry.localBounds;
    final range = InstanceRange.enabled ? instanceRange : null;
    _whole = false;
    if ((!cullInstances && range == null) ||
        instances == null ||
        bounds == null) {
      visibleInstanceIndices = null;
      currentCut = null;
      return true;
    }
    if (cullInstances && _restsOnDevice(instances)) {
      _whole = true;
      visibleInstanceIndices = null;
      currentCut = null;
      final view = CullViews.of(frustum, additionalPlanes);
      return _seesAny(view.planes, instances.length);
    }
    if (range != null) {
      return _cullWithRange(range, instances, frustum, additionalPlanes);
    }

    final aggregate = worldBounds;
    if (aggregate != null &&
        _insidePlane(aggregate, frustum.plane0) &&
        _insidePlane(aggregate, frustum.plane1) &&
        _insidePlane(aggregate, frustum.plane2) &&
        _insidePlane(aggregate, frustum.plane3) &&
        _insidePlane(aggregate, frustum.plane4) &&
        _insidePlane(aggregate, frustum.plane5)) {
      var insideAdditionalPlanes = true;
      for (final plane in additionalPlanes) {
        if (!_insidePlane(aggregate, plane)) {
          insideAdditionalPlanes = false;
          break;
        }
      }
      if (insideAdditionalPlanes) {
        visibleInstanceIndices = null;
        currentCut = null;
        return true;
      }
    }

    if (_instanceWorldBounds?.length != instances.length * 6) {
      refreshInstanceData();
    }
    final instanceWorldBounds = _instanceWorldBounds!;

    final view = CullViews.of(frustum, additionalPlanes);
    if (_reuseCut(view.id)) return currentCut!.indices.isNotEmpty;
    final planes = view.planes;
    final planeFloats = planes.length;
    final visible = _startCut(view.id);
    var kept = 0;
    final room = visible.length;
    for (var i = 0; i < instances.length; i++) {
      if (_outsideAny(instanceWorldBounds, i * 6, planes, planeFloats)) {
        continue;
      }
      if (kept < room) {
        visible[kept] = i;
      } else {
        visible.add(i);
      }
      kept++;
    }
    return _endCut(kept, instances.length);
  }

  // Worldloom: [cullVisibleInstances] for a mesh with an [InstanceRange]:
  // one distance per instance first, then the planes for those left.
  bool _cullWithRange(
    InstanceRange range,
    List<Matrix4> instances,
    Frustum frustum,
    List<Plane> additionalPlanes,
  ) {
    if (instanceWorldData == null ||
        (cullInstances && _instanceWorldBounds?.length != instances.length * 6)) {
      refreshInstanceData();
    }
    final view = CullViews.of(frustum, additionalPlanes);
    if (_reuseCut(view.id)) return currentCut!.indices.isNotEmpty;
    final data = instanceWorldData;
    final boxes = cullInstances ? _instanceWorldBounds : null;
    final stride = data == null ? 0 : data.length ~/ instances.length;
    final ex = range.eye.x, ey = range.eye.y, ez = range.eye.z;
    final min2 = range.min * range.min, max2 = range.max * range.max;
    final planes = view.planes;
    final planeFloats = planes.length;
    final visible = _startCut(view.id);
    var kept = 0;
    final room = visible.length;
    for (var i = 0; i < instances.length; i++) {
      if (data != null) {
        final o = i * stride;
        final x = data[o + 12] - ex, y = data[o + 13] - ey;
        final z = data[o + 14] - ez;
        final d2 = x * x + y * y + z * z;
        if (d2 < min2 || d2 > max2) continue;
      }
      if (boxes != null && _outsideAny(boxes, i * 6, planes, planeFloats)) {
        continue;
      }
      if (kept < room) {
        visible[kept] = i;
      } else {
        visible.add(i);
      }
      kept++;
    }
    return _endCut(kept, instances.length);
  }

  // Worldloom: what [Occlusion] last answered, and for which version. One
  // answer for the item, or one byte per instance when they cull alone.
  int _hiddenVersion = -1;
  bool _hidden = false;
  Uint8List? _hiddenInstances;
  double _hiddenAtX = 0, _hiddenAtY = 0, _hiddenAtZ = 0;
  double _hiddenToX = 0, _hiddenToY = 0, _hiddenToZ = 0;

  /// Worldloom: drops what [occlusion] hides, after [cullVisibleInstances].
  /// Returns whether anything remains to draw.
  @internal
  bool dropHidden(Occlusion occlusion) {
    final box = worldBounds;
    if (box == null || !frustumCulled) return true;
    final lo = box.min.storage, hi = box.max.storage;
    final loX = lo[0], loY = lo[1], loZ = lo[2];
    final hiX = hi[0], hiY = hi[1], hiZ = hi[2];
    final boxes = cullInstances ? _instanceWorldBounds : null;
    final perInstance = boxes != null && instanceTransforms!.length > 1;
    final moved =
        loX != _hiddenAtX || loY != _hiddenAtY || loZ != _hiddenAtZ ||
        hiX != _hiddenToX || hiY != _hiddenToY || hiZ != _hiddenToZ;
    final count = perInstance ? boxes.length ~/ 6 : 1;
    if ((_hiddenVersion != occlusion.version || moved) &&
        // Out of budget: the last answer if it still holds, else draw.
        (occlusion.spend(count) ||
            moved ||
            !occlusion.stillHolds(_hiddenVersion))) {
      if (!occlusion.granted) return true;
      _hiddenVersion = occlusion.version;
      _hiddenAtX = loX;
      _hiddenAtY = loY;
      _hiddenAtZ = loZ;
      _hiddenToX = hiX;
      _hiddenToY = hiY;
      _hiddenToZ = hiZ;
      if (perInstance) {
        final bits = _hiddenInstances?.length == count
            ? _hiddenInstances!
            : _hiddenInstances = Uint8List(count);
        var all = true;
        for (var i = 0, o = 0; i < count; i++, o += 6) {
          final hidden = occlusion.hides(boxes[o], boxes[o + 1], boxes[o + 2],
              boxes[o + 3], boxes[o + 4], boxes[o + 5]);
          bits[i] = hidden ? 1 : 0;
          all = all && hidden;
        }
        _hidden = all;
      } else {
        _hiddenInstances = null;
        _hidden = occlusion.hides(loX, loY, loZ, hiX, hiY, hiZ);
      }
    }
    if (_hidden) return false;
    final bits = _hiddenInstances;
    if (bits == null || _whole) return true;
    final from = visibleInstanceIndices;
    // Without a cut of its own, never over one another pass may reuse.
    if (currentCut == null) _visibleInstanceScratch = _loose;
    final kept = _visibleInstanceScratch;
    if (from == null) {
      var n = 0;
      final room = kept.length;
      for (var i = 0; i < bits.length; i++) {
        if (bits[i] != 0) continue;
        if (n < room) {
          kept[n] = i;
        } else {
          kept.add(i);
        }
        n++;
      }
      if (kept.length > n) kept.length = n;
      if (kept.length != bits.length) visibleInstanceIndices = kept;
    } else {
      // The list the cull just filled, narrowed in place.
      var n = 0;
      for (var i = 0; i < from.length; i++) {
        if (bits[from[i]] == 0) kept[n++] = from[i];
      }
      kept.length = n;
    }
    return kept.isNotEmpty;
  }

  // World-space instance AABBs for the near-plane fit when instance culling
  // keeps none, built on demand and dropped by [refreshInstanceData].
  Float32List? _depthFitInstanceBounds;

  // Instanced items with more instances than this fall back to their
  // aggregate bounds in the near-plane fit, bounding its per-frame cost.
  // Dense sets (grass, debris) hug the ground, where the aggregate bound is
  // already close to the per-instance one.
  static const int _maxDepthFitInstances = 2048;

  /// A lower bound on the planar view depth of any of this item's visible
  /// points (see [aabbDepthLowerBound]). An instanced item whose aggregate
  /// bounds could set a new [best] is refined per instance, since a spread
  /// set (a skyline ring around the camera) has aggregate bounds far nearer
  /// than any instance. Infinity when the item draws nothing in [frustum];
  /// the search stops early once a bound reaches [floor].
  @internal
  double depthLowerBound(
    Frustum frustum,
    Vector3 eye,
    Vector3 forward,
    double cosHalfAngle,
    double best, {
    double floor = 0.0,
  }) {
    final aggregate = worldBounds;
    if (aggregate == null) return 0.0;
    final whole = aggregate.depthLowerBound(eye, forward, cosHalfAngle);
    final instances = instanceTransforms;
    final localBounds = geometry.localBounds;
    if (whole >= best ||
        instances == null ||
        localBounds == null ||
        instances.length > _maxDepthFitInstances) {
      return whole;
    }
    final packed = _packedInstanceBounds(instances, localBounds);
    final planeFloats = _loadPlanes(frustum, const []);
    final planes = _cullPlanes;
    var nearest = double.infinity;
    for (var i = 0; i < instances.length; i++) {
      final offset = i * 6;
      if (_outsideAny(packed, offset, planes, planeFloats)) continue;
      final bound = aabbDepthLowerBound(
        packed[offset],
        packed[offset + 1],
        packed[offset + 2],
        packed[offset + 3],
        packed[offset + 4],
        packed[offset + 5],
        eye.x,
        eye.y,
        eye.z,
        forward.x,
        forward.y,
        forward.z,
        cosHalfAngle,
      );
      if (bound < nearest) {
        nearest = bound;
        if (nearest <= floor) break;
      }
    }
    return nearest;
  }

  // World-space AABBs of [instances], six floats each: the culling cache
  // when instance culling keeps one, else built on demand and kept until
  // [refreshInstanceData].
  Float32List _packedInstanceBounds(
    List<Matrix4> instances,
    Aabb3 localBounds,
  ) {
    final culled = _instanceWorldBounds;
    if (culled != null && culled.length == instances.length * 6) {
      return culled;
    }
    final cached = _depthFitInstanceBounds;
    if (cached != null && cached.length == instances.length * 6) {
      return cached;
    }
    final packed = Float32List(instances.length * 6);
    for (var i = 0; i < instances.length; i++) {
      _instanceWorldScratch
        ..setFrom(worldTransform)
        ..multiply(instances[i]);
      _instanceAabbScratch
        ..copyFrom(localBounds)
        ..transform(_instanceWorldScratch);
      final offset = i * 6;
      packed[offset] = _instanceAabbScratch.min.x;
      packed[offset + 1] = _instanceAabbScratch.min.y;
      packed[offset + 2] = _instanceAabbScratch.min.z;
      packed[offset + 3] = _instanceAabbScratch.max.x;
      packed[offset + 4] = _instanceAabbScratch.max.y;
      packed[offset + 5] = _instanceAabbScratch.max.z;
    }
    return _depthFitInstanceBounds = packed;
  }

  /// How far along the ray from [origin] in unit [direction] this item's
  /// bounds start (each instance's for an instanced item), zero from inside,
  /// or null when the ray misses them. For diagnostics that name where on
  /// screen something happens.
  @internal
  double? rayBoundsDistance(Vector3 origin, Vector3 direction) {
    final aggregate = worldBounds;
    if (aggregate == null) return null;
    final instances = instanceTransforms;
    final localBounds = geometry.localBounds;
    final packed = instances == null || localBounds == null
        ? Float32List.fromList([
            aggregate.min.x,
            aggregate.min.y,
            aggregate.min.z,
            aggregate.max.x,
            aggregate.max.y,
            aggregate.max.z,
          ])
        : _packedInstanceBounds(instances, localBounds);
    var nearest = double.infinity;
    for (var offset = 0; offset < packed.length; offset += 6) {
      var near = 0.0;
      var far = double.infinity;
      for (var axis = 0; axis < 3 && near <= far; axis++) {
        final o = origin[axis];
        final d = direction[axis];
        final lo = packed[offset + axis];
        final hi = packed[offset + axis + 3];
        if (d.abs() < 1e-12) {
          if (o < lo || o > hi) far = -1.0;
          continue;
        }
        final t0 = (lo - o) / d;
        final t1 = (hi - o) / d;
        near = math.max(near, math.min(t0, t1));
        far = math.min(far, math.max(t0, t1));
      }
      if (near <= far && near < nearest) nearest = near;
    }
    return nearest.isFinite ? nearest : null;
  }

  // Worldloom: the planes of one cull as plain numbers (normal, constant), so
  // the loop over thousands of instances touches no vector object.
  static Float64List _cullPlanes = Float64List(64);

  // Fills [_cullPlanes] and returns how many numbers it holds.
  static int _loadPlanes(Frustum frustum, List<Plane> additionalPlanes) {
    final n = 24 + additionalPlanes.length * 4;
    if (_cullPlanes.length < n) _cullPlanes = Float64List(n);
    final out = _cullPlanes;
    void put(int at, Plane plane) {
      final normal = plane.normal;
      out[at] = normal.x;
      out[at + 1] = normal.y;
      out[at + 2] = normal.z;
      out[at + 3] = plane.constant;
    }

    put(0, frustum.plane0);
    put(4, frustum.plane1);
    put(8, frustum.plane2);
    put(12, frustum.plane3);
    put(16, frustum.plane4);
    put(20, frustum.plane5);
    for (var i = 0; i < additionalPlanes.length; i++) {
      put(24 + i * 4, additionalPlanes[i]);
    }
    return n;
  }

  // Whether the box at [o] is wholly behind one of the planes.
  static bool _outsideAny(Float32List b, int o, Float64List planes, int n) {
    // Worldloom: neighbors usually fall outside the same plane, so the one
    // that dropped the last box goes first.
    final first = _dropped;
    if (first < n && _outside(b, o, planes, first)) return true;
    for (var k = 0; k < n; k += 4) {
      if (k == first) continue;
      if (_outside(b, o, planes, k)) {
        _dropped = k;
        return true;
      }
    }
    return false;
  }

  static int _dropped = 0;

  @pragma('vm:prefer-inline')
  static bool _outside(Float32List b, int o, Float64List planes, int k) {
    final x = planes[k], y = planes[k + 1], z = planes[k + 2];
    return x * b[x < 0 ? o : o + 3] +
            y * b[y < 0 ? o + 1 : o + 4] +
            z * b[z < 0 ? o + 2 : o + 5] +
            planes[k + 3] <
        0;
  }

  static bool _insidePlane(Aabb3 bounds, Plane plane) {
    final normal = plane.normal;
    final x = normal.x < 0 ? bounds.max.x : bounds.min.x;
    final y = normal.y < 0 ? bounds.max.y : bounds.min.y;
    final z = normal.z < 0 ? bounds.max.z : bounds.min.z;
    return normal.x * x + normal.y * y + normal.z * z + plane.constant >= 0;
  }

  /// Node-local aggregate AABB covering every instance, used to
  /// frustum-cull an instanced item as a single unit.
  ///
  /// `null` means the instanced item is unbounded and always drawn.
  /// Ignored for non-instanced items.
  Aabb3? instanceBounds;

  /// The local-space AABB this item is frustum-culled against, or `null`
  /// when it should be treated as always visible.
  ///
  /// An instanced item uses its [instanceBounds]; a regular item uses its
  /// geometry's local bounds.
  Aabb3? get cullBounds =>
      instanceTransforms != null ? instanceBounds : geometry.localBounds;

  /// World-space AABB ([cullBounds] transformed by [worldTransform]), or
  /// `null` when the item is unbounded.
  ///
  /// Refreshed each frame by [refreshWorldBounds] and consumed by the
  /// scene's spatial structure.
  Aabb3? worldBounds;

  /// Worldloom: this item's leaf in the [Bvh] it was last built into.
  int bvhNode = -1;

  // Reused across [refreshWorldBounds] calls so a steady-state refresh
  // allocates nothing.
  static final Aabb3 _worldBoundsScratch = Aabb3();

  /// Recomputes [worldBounds] from [cullBounds] and [worldTransform], and
  /// returns whether the value changed since the previous call.
  ///
  /// Call after refreshing [worldTransform]. The owning component uses
  /// the return value to know when the spatial structure is stale.
  bool refreshWorldBounds() {
    final local = cullBounds;
    if (local == null) {
      if (worldBounds == null) return false;
      worldBounds = null;
      return true;
    }
    _worldBoundsScratch
      ..copyFrom(local)
      ..transform(worldTransform);
    final current = worldBounds;
    if (current == null) {
      worldBounds = Aabb3.copy(_worldBoundsScratch);
      return true;
    }
    if (current.min == _worldBoundsScratch.min &&
        current.max == _worldBoundsScratch.max) {
      return false;
    }
    current.copyFrom(_worldBoundsScratch);
    return true;
  }
}

/// The retained render layer for a `Scene`: every [RenderItem], plus a
/// spatial structure the render passes cull against.
///
/// The node graph registers and unregisters items as mesh-bearing nodes
/// are mounted into and out of the scene. Bounded items are placed in a
/// [Bvh]; unbounded items (no [RenderItem.worldBounds], or
/// [RenderItem.frustumCulled] off) are always visited.
class RenderScene {
  /// Every registered render item, in no particular order.
  final List<RenderItem> items = [];

  /// Skins whose joint matrices this frame's pre-pass computed but has not
  /// uploaded yet (see [flushJointUploads]).
  final Set<Skin> pendingJointUploads = {};

  /// Uploads the pending joint matrices. The scene calls this only once it
  /// knows the frame draws, so a frame that re-presents its previous image
  /// never waits on the uploads (each is a synchronous submit on Vulkan).
  void flushJointUploads() {
    for (final skin in pendingJointUploads) {
      skin.flushJointsUpload();
    }
    pendingJointUploads.clear();
  }

  /// The directional lights contributed by mounted
  /// [DirectionalLightComponent]s, in registration order.
  final List<DirectionalLightComponent> directionalLights = [];

  /// Selects the directional light used by features that currently accept one
  /// light, including cascaded shadows and sun scattering.
  ///
  /// Higher explicit priority wins. Equal priorities use emitted luminance,
  /// matching the usual dominant-light fallback. Registration order is only
  /// the final tie breaker for otherwise equivalent lights.
  // TODO(directional-shadows): allocate cascade atlas slots per light so more
  // than one directional light can cast shadows in the same view.
  DirectionalLightComponent? get primaryDirectionalLight {
    DirectionalLightComponent? best;
    var bestPriority = 0;
    var bestStrength = 0.0;
    for (final component in directionalLights) {
      // A hidden node's light does not contribute.
      if (!component.node.internalEffectiveVisible) continue;
      final light = component.light;
      final strength =
          light.intensity *
          (light.color.x * 0.2126 +
              light.color.y * 0.7152 +
              light.color.z * 0.0722);
      if (best == null ||
          light.priority > bestPriority ||
          (light.priority == bestPriority && strength > bestStrength)) {
        best = component;
        bestPriority = light.priority;
        bestStrength = strength;
      }
    }
    return best;
  }

  /// Registers [light] as an active directional light. Called by a
  /// [DirectionalLightComponent] when its owning node mounts.
  void addDirectionalLight(DirectionalLightComponent light) {
    directionalLights.add(light);
  }

  /// The mounted widget components, in registration order. `SceneView`
  /// listens to [widgetComponentsChanged] and hosts each component's widget
  /// subtree invisibly.
  final List<Object> widgetComponents = [];

  /// Bumped whenever [widgetComponents] changes.
  final ValueNotifier<int> widgetComponentsChanged = ValueNotifier<int>(0);

  /// Registers a mounted widget component (typed as Object to keep this
  /// render-layer file free of a widgets dependency).
  void addWidgetComponent(Object component) {
    widgetComponents.add(component);
    widgetComponentsChanged.value++;
  }

  /// Unregisters an unmounted widget component.
  void removeWidgetComponent(Object component) {
    widgetComponents.remove(component);
    widgetComponentsChanged.value++;
  }

  /// The mounted [SemanticsComponent]s, in registration order. `SceneView`
  /// projects each one's node bounds into its semantics tree while
  /// assistive technology is active.
  final List<SemanticsComponent> semanticsComponents = [];

  /// Bumped whenever [semanticsComponents] changes.
  final ValueNotifier<int> semanticsComponentsChanged = ValueNotifier<int>(0);

  /// Registers a mounted semantics component. Called by a
  /// [SemanticsComponent] when its owning node mounts.
  void addSemanticsComponent(SemanticsComponent component) {
    semanticsComponents.add(component);
    semanticsComponentsChanged.value++;
  }

  /// Unregisters an unmounted semantics component.
  void removeSemanticsComponent(SemanticsComponent component) {
    semanticsComponents.remove(component);
    semanticsComponentsChanged.value++;
  }

  /// Unregisters [light]. Called when its owning node unmounts.
  void removeDirectionalLight(DirectionalLightComponent light) {
    directionalLights.remove(light);
  }

  /// The point lights contributed by mounted [PointLightComponent]s, in
  /// registration order. Collected into the per-frame punctual light buffer.
  final List<PointLightComponent> pointLights = [];

  /// Registers [light] as an active point light. Called by a
  /// [PointLightComponent] when its owning node mounts.
  void addPointLight(PointLightComponent light) {
    pointLights.add(light);
  }

  /// Unregisters [light]. Called when its owning node unmounts.
  void removePointLight(PointLightComponent light) {
    pointLights.remove(light);
  }

  /// The rect area lights contributed by mounted [RectAreaLightComponent]s,
  /// in registration order. Collected into the per-frame punctual light
  /// buffer.
  final List<RectAreaLightComponent> rectAreaLights = [];

  /// Registers [light] as an active rect area light. Called by a
  /// [RectAreaLightComponent] when its owning node mounts.
  void addRectAreaLight(RectAreaLightComponent light) {
    rectAreaLights.add(light);
  }

  /// Unregisters [light]. Called when its owning node unmounts.
  void removeRectAreaLight(RectAreaLightComponent light) {
    rectAreaLights.remove(light);
  }

  /// The spot lights contributed by mounted [SpotLightComponent]s, in
  /// registration order. Collected into the per-frame punctual light buffer.
  final List<SpotLightComponent> spotLights = [];

  /// Registers [light] as an active spot light. Called by a
  /// [SpotLightComponent] when its owning node mounts.
  void addSpotLight(SpotLightComponent light) {
    spotLights.add(light);
  }

  /// Unregisters [light]. Called when its owning node unmounts.
  void removeSpotLight(SpotLightComponent light) {
    spotLights.remove(light);
  }

  /// The environment volumes contributed by mounted
  /// [EnvironmentVolumeComponent]s, in registration order. Folded into the
  /// scene's environment blend by camera position each frame.
  final List<EnvironmentVolumeComponent> environmentVolumeComponents = [];

  /// Registers [volume] as an active environment volume. Called by an
  /// [EnvironmentVolumeComponent] when its owning node mounts.
  void addEnvironmentVolumeComponent(EnvironmentVolumeComponent volume) {
    environmentVolumeComponents.add(volume);
  }

  /// Unregisters [volume]. Called when its owning node unmounts.
  void removeEnvironmentVolumeComponent(EnvironmentVolumeComponent volume) {
    environmentVolumeComponents.remove(volume);
  }

  /// The irradiance volumes contributed by mounted
  /// [IrradianceVolumeComponent]s, in registration order. At most one is
  /// active per frame, chosen by priority among those containing the camera.
  final List<IrradianceVolumeComponent> irradianceVolumeComponents = [];

  /// Registers [volume] as an active irradiance volume. Called by an
  /// [IrradianceVolumeComponent] when its owning node mounts.
  void addIrradianceVolumeComponent(IrradianceVolumeComponent volume) {
    irradianceVolumeComponents.add(volume);
  }

  /// Unregisters [volume]. Called when its owning node unmounts.
  void removeIrradianceVolumeComponent(IrradianceVolumeComponent volume) {
    irradianceVolumeComponents.remove(volume);
  }

  /// The reflection probes contributed by mounted
  /// [ReflectionProbeComponent]s, in registration order. Each contributes
  /// its captured environment to the image-based-lighting cross-fade by
  /// camera position, and pending captures render before the frame's views.
  final List<ReflectionProbeComponent> reflectionProbeComponents = [];

  /// Registers [probe] as an active reflection probe. Called by a
  /// [ReflectionProbeComponent] when its owning node mounts.
  void addReflectionProbeComponent(ReflectionProbeComponent probe) {
    reflectionProbeComponents.add(probe);
  }

  /// Unregisters [probe]. Called when its owning node unmounts.
  void removeReflectionProbeComponent(ReflectionProbeComponent probe) {
    reflectionProbeComponents.remove(probe);
  }

  /// The planar reflectors contributed by mounted
  /// [PlanarReflectorComponent]s, in registration order. Each visible one
  /// renders a per-frame mirrored scene capture before the primary view's
  /// scene pass.
  final List<PlanarReflectorComponent> planarReflectorComponents = [];

  /// Whether any of them captures this frame. A disabled one samples no
  /// shadow, so it must not turn off shadow receiver culling (Worldloom).
  bool get hasActivePlanarReflector {
    for (final reflector in planarReflectorComponents) {
      if (reflector.enabled && reflector.node.internalEffectiveVisible) {
        return true;
      }
    }
    return false;
  }

  /// Registers [reflector] as an active planar reflector. Called by a
  /// [PlanarReflectorComponent] when its owning node mounts.
  void addPlanarReflectorComponent(PlanarReflectorComponent reflector) {
    planarReflectorComponents.add(reflector);
  }

  /// Unregisters [reflector]. Called when its owning node unmounts.
  void removePlanarReflectorComponent(PlanarReflectorComponent reflector) {
    planarReflectorComponents.remove(reflector);
  }

  /// The mounted [CameraComponent]s, in mount order. The first is the
  /// auto-promoted primary when no [cameraOverride] is set.
  final List<CameraComponent> cameras = [];

  /// An explicit primary-camera override, set through `Scene.camera`. When
  /// non-null it wins over auto-promotion; when null the primary resolves to
  /// the first mounted [CameraComponent], or null when there are none.
  Camera? cameraOverride;

  /// Registers [camera] as a mounted camera. Called by a [CameraComponent]
  /// when its owning node mounts.
  void addCamera(CameraComponent camera) {
    cameras.add(camera);
  }

  /// Unregisters [camera]. Called when its owning node unmounts.
  void removeCamera(CameraComponent camera) {
    cameras.remove(camera);
  }

  /// The scene's primary camera: the explicit [cameraOverride] if set, else
  /// the first mounted [CameraComponent]'s camera, else null.
  Camera? get primaryCamera =>
      cameraOverride ?? (cameras.isEmpty ? null : cameras.first.toCamera());

  Camera? _lastViewCamera;

  /// The camera of the first on-screen view the last frame rendered (or of
  /// its first view when all render offscreen), or null before a frame.
  Camera? get lastViewCamera => _lastViewCamera;

  /// Records the views a frame renders, so [listenerCamera] can follow the
  /// first on-screen one (or the first view when all render offscreen).
  void recordRenderedViews(List<RenderView> views) {
    if (views.isEmpty) return;
    _lastViewCamera = views
        .firstWhere((view) => view.target == null, orElse: () => views.first)
        .camera;
  }

  /// The camera the audio listener follows when no `AudioListener` is
  /// mounted: [primaryCamera], else the camera of the last recorded on-screen
  /// view (a `SceneView`'s camera or camera builder). A tick that runs before
  /// render sees the previous frame's view, so the ears trail a moving view
  /// camera by one frame.
  Camera? get listenerCamera => primaryCamera ?? _lastViewCamera;

  Bvh _bvh = Bvh.build([]);

  // Worldloom: changes with the tree, so a list of an older one is not used.
  int _bvhVersion = 0;
  int _structureRevision = 0;
  int _staticShadowRevision = 0;

  /// Changes when render items are added or removed.
  int get structureRevision => _structureRevision;

  /// Changes when a retained static shadow caster changes.
  int get staticShadowRevision => _staticShadowRevision;

  /// Invalidates the cached static-caster fingerprint.
  void markStaticShadowDirty() {
    _staticShadowRevision++;
  }

  /// The spatial structure over the bounded items, current after
  /// [rebuildIfDirty]. Used by the light culler to scatter each light onto the
  /// items it reaches.
  Bvh get bvh => _bvh;

  final List<RenderItem> _alwaysVisible = [];

  // The BVH needs a full rebuild: an item was added or removed, or an
  // item's BVH membership changed.
  bool _structureDirty = true;

  // A bounded item moved; the BVH can refit instead of rebuilding.
  bool _boundsDirty = false;

  // Worldloom: which items moved since the last refit, so only they and
  // their ancestors are refreshed.
  final List<RenderItem> _moved = [];

  void add(RenderItem item) {
    item.sceneSlot = items.length;
    items.add(item);
    _structureRevision++;
    _structureDirty = true;
  }

  void remove(RenderItem item) {
    final slot = item.sceneSlot;
    if (slot < 0) return;
    final last = items.removeLast();
    if (!identical(last, item)) {
      items[slot] = last;
      last.sceneSlot = slot;
    }
    item.sceneSlot = -1;
    _structureRevision++;
    _structureDirty = true;
  }

  /// Flags the BVH for a full rebuild. Called when an item's BVH
  /// membership changed (its `frustumCulled` flag toggled, or it became
  /// bounded or unbounded).
  void markBvhStructureDirty() {
    _structureDirty = true;
  }

  /// Flags the BVH for a refit. Called when a bounded item moved but the
  /// item set and membership are unchanged.
  void markBvhBoundsDirty(RenderItem item) {
    _boundsDirty = true;
    _moved.add(item);
  }

  /// Brings the spatial structure up to date with the current items.
  /// Call once per frame, after the pre-pass and before the render
  /// passes. Rebuilds on a structural change, otherwise refits when an
  /// item moved, otherwise does nothing.
  void rebuildIfDirty() {
    if (_structureDirty) {
      _structureDirty = false;
      _boundsDirty = false;
      _alwaysVisible.clear();
      final bounded = <RenderItem>[];
      for (final item in items) {
        if (item.frustumCulled && item.worldBounds != null) {
          bounded.add(item);
        } else {
          _alwaysVisible.add(item);
        }
      }
      _bvh = Bvh.build(bounded);
      _bvhVersion++;
    } else if (_boundsDirty) {
      _bvhVersion++;
      _boundsDirty = false;
      _bvh.refit(_moved);
    }
    _moved.clear();
  }

  /// Visits every item potentially visible to [frustum]: the bounded
  /// items whose world AABB intersects it, plus every always-visible
  /// item.
  ///
  /// Returns how many bounded items the BVH rejected without ever visiting
  /// them. Every pass culls against its own frustum, so the count is
  /// returned rather than recorded here; only the color pass charges it to
  /// the render stats.
  int cull(
    Frustum frustum,
    void Function(RenderItem) visit, {
    List<Plane> additionalPlanes = const [],
  }) {
    // Worldloom: the prepass, the color pass and the ones that only look for
    // a kind of material share a camera, so the first one's search serves all.
    int visited;
    if (CullViews.share) {
      final view = CullViews.of(frustum, additionalPlanes);
      if (!identical(view.scene, this) || view.version != _bvhVersion) {
        view.seen.clear();
        _bvh.query(frustum, view.seen.add, additionalPlanes: additionalPlanes);
        view
          ..scene = this
          ..version = _bvhVersion;
      }
      final seen = view.seen;
      visited = seen.length;
      for (var i = 0; i < visited; i++) {
        visit(seen[i]);
      }
    } else {
      visited = _bvh.query(
        frustum,
        visit,
        additionalPlanes: additionalPlanes,
      );
    }
    for (final item in _alwaysVisible) {
      visit(item);
    }
    return _bvh.itemCount - visited;
  }

  /// The smallest lower bound on planar view depth, along [forward] from
  /// [eye], over the items drawn into a perspective view (layers in
  /// [layerMask]) through [frustum], whose corner ray makes an angle with
  /// forward of cosine [cosHalfAngle]. A view can raise its near plane to
  /// this without clipping anything it draws.
  ///
  /// [nearest] is the item that set the bound, so a caller can name what
  /// pins the plane (an unbounded item, or one whose bounds hold the eye).
  ///
  /// The search stops as soon as the bound reaches [floor] (a depth below
  /// which the caller cannot use it), which keeps it cheap when something is
  /// close to the camera.
  ({double depth, RenderItem? nearest}) nearestVisibleDepth({
    required Frustum frustum,
    required Vector3 eye,
    required Vector3 forward,
    required double cosHalfAngle,
    int layerMask = kRenderLayerAll,
    List<Plane> additionalPlanes = const [],
    double floor = 0.0,
  }) {
    RenderItem? nearest;
    var best = double.infinity;
    for (final item in _alwaysVisible) {
      if (!item.drawsColor || (item.layers & layerMask) == 0) continue;
      final bound = item.depthLowerBound(
        frustum,
        eye,
        forward,
        cosHalfAngle,
        best,
        floor: floor,
      );
      if (bound < best) {
        best = bound;
        nearest = item;
        if (best <= floor) return (depth: best, nearest: nearest);
      }
    }
    best = _bvh.nearestBound(
      frustum,
      eye,
      forward,
      cosHalfAngle,
      (item, currentBest) {
        if (!item.drawsColor || (item.layers & layerMask) == 0) {
          return double.infinity;
        }
        final bound = item.depthLowerBound(
          frustum,
          eye,
          forward,
          cosHalfAngle,
          currentBest,
          floor: floor,
        );
        if (bound < currentBest) nearest = item;
        return bound;
      },
      additionalPlanes: additionalPlanes,
      best: best,
      floor: floor,
    );
    return (depth: best, nearest: nearest);
  }

  /// Collects material inputs requested by this view's frustum candidates.
  Set<RenderInput> collectMaterialInputs(
    Frustum frustum, {
    int layerMask = kRenderLayerAll,
    List<Plane> additionalPlanes = const [],
    bool includeOffscreen = false,
  }) {
    final inputs = <RenderInput>{};
    void collect(RenderItem item) {
      if (!item.drawsColor || (item.layers & layerMask) == 0) {
        return;
      }
      inputs.addAll(item.material.sceneInputs);
      final lod = item.lod;
      if (lod != null) {
        for (final level in lod.levels) {
          inputs.addAll(level.material.sceneInputs);
        }
      }
    }

    if (includeOffscreen) {
      for (final item in items) {
        collect(item);
      }
    } else {
      cull(frustum, collect, additionalPlanes: additionalPlanes);
    }
    return inputs;
  }

  /// Whether any registered item's material (or LOD level's) satisfies [test],
  /// visible or not.
  bool anyMaterial(bool Function(Material material) test) {
    for (final item in items) {
      if (test(item.material)) return true;
      final lod = item.lod;
      if (lod == null) continue;
      for (final level in lod.levels) {
        if (test(level.material)) return true;
      }
    }
    return false;
  }

  /// Collects material inputs without view-dependent culling.
  Set<RenderInput> collectAllMaterialInputs() {
    final inputs = <RenderInput>{};
    for (final item in items) {
      inputs.addAll(item.material.sceneInputs);
      final lod = item.lod;
      if (lod != null) {
        for (final level in lod.levels) {
          inputs.addAll(level.material.sceneInputs);
        }
      }
    }
    return inputs;
  }
}

extension on Aabb3 {
  double depthLowerBound(Vector3 eye, Vector3 forward, double cosHalfAngle) =>
      aabbDepthLowerBound(
        min.x,
        min.y,
        min.z,
        max.x,
        max.y,
        max.z,
        eye.x,
        eye.y,
        eye.z,
        forward.x,
        forward.y,
        forward.z,
        cosHalfAngle,
      );
}

/// Worldloom: the views culled this frame, numbered. Two passes that look
/// from the same place get the same number, so what one cut the other reuses.
@internal
class CullViews {
  CullViews._(this.id, this.planes);

  /// Never repeated, so a cut of an older frame matches no view.
  final int id;

  /// Normal and constant of each plane, in a row.
  final Float64List planes;

  /// What the tree of [scene] at [version] holds inside [planes].
  final List<RenderItem> seen = [];
  RenderScene? scene;
  int version = -1;

  /// The frame uploads belong to; none is valid in the next.
  static int frame = 0;
  static int _lastId = 0;
  static final List<CullViews> _views = [];
  static Frustum? _frustum;
  static List<Plane>? _extra;
  static CullViews? _current;

  /// Forgets the views: the camera, the draw distances and what is hidden
  /// may change from here on.
  static void beginFrame() {
    frame++;
    _views.clear();
    _frustum = null;
    _extra = null;
    _current = null;
  }

  /// For comparing: every pass cuts for itself.
  static bool share = true;

  static CullViews of(Frustum frustum, List<Plane> extra) {
    if (identical(frustum, _frustum) && identical(extra, _extra)) {
      return _current!;
    }
    final n = RenderItem._loadPlanes(frustum, extra);
    final loaded = RenderItem._cullPlanes;
    _frustum = frustum;
    _extra = extra;
    if (share) {
      for (final v in _views) {
        if (v.planes.length != n) continue;
        var same = true;
        for (var i = 0; same && i < n; i++) {
          same = v.planes[i] == loaded[i];
        }
        if (same) return _current = v;
      }
    }
    final v = CullViews._(++_lastId, Float64List(n)..setRange(0, n, loaded));
    _views.add(v);
    return _current = v;
  }
}

/// Worldloom: which instances of an item one view sees, and the device copy
/// of their records if a pass of this frame already uploaded it.
@internal
class InstanceCut {
  int view = -1;
  int version = -1;
  bool all = false;
  final List<int> indices = [];

  /// How many instances [ccw] and [cw] hold together, or -1 with no upload.
  int uploaded = -1;
  int uploadedFrame = -1;
  int recordFloats = 0;
  int ccwCount = 0, cwCount = 0;
  gpu.BufferView? ccw, cw;

  /// Whether the upload serves a draw of [count] records of [floats].
  bool serves(int count, int floats) =>
      uploaded == count &&
      recordFloats == floats &&
      uploadedFrame == CullViews.frame &&
      CullViews.share;
}
