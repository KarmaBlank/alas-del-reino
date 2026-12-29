import 'dart:math' as math;

import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:vector_math/vector_math.dart';

import 'package:flutter_scene/src/light.dart';

/// One cascade's cached static-caster shadow tile: the persistent texture the
/// static geometry was rendered into, the light-space matrix it was rendered
/// with, and the coverage it was fit to.
class ShadowCascadeCacheEntry {
  /// The persistent tile texture, allocated lazily by the shadow pass on the
  /// entry's first refresh (kept out of [DirectionalShadowCache.plan] so the
  /// planning logic stays GPU-free).
  gpu.Texture? tile;

  /// World -> light-clip matrix the tile's content was rendered with. Every
  /// consumer (dynamic casters, the lit shader, custom passes) samples through
  /// this matrix, not the frame's ideal one, so the cached content stays
  /// correct while it is reused.
  final Matrix4 matrix = Matrix4.zero();

  /// The ideal bounding-sphere the slack box was built around.
  final Vector3 center = Vector3.zero();
  double radius = 0.0;

  /// Side length of the slack-enlarged orthographic box in world units.
  double boxSize = 0.0;

  /// The static-content signature the tile was rendered with; a mismatch
  /// marks the tile stale (refreshed amortized).
  int renderedSignature = 0;

  /// The normalized light direction the tile was rendered with; a mismatch
  /// marks the tile stale (refreshed amortized).
  final Vector3 direction = Vector3.zero();

  /// Whether the tile has ever been rendered with the current parameters.
  bool hasContent = false;

  /// The static content plus the dynamic casters of the last frame that drew
  /// them (Worldloom, far cascades only; see [DirectionalShadowCache.schedule]).
  gpu.Texture? full;

  /// Whether [full] holds a complete tile rendered with [matrix].
  bool fullReady = false;

  /// The camera [full] was rendered for (its casters are receiver-culled).
  final Vector3 fullEye = Vector3.zero();
  final Vector3 fullForward = Vector3.zero();
}

/// A static tile the shadow pass must (re)render this frame.
class ShadowTileRefresh {
  ShadowTileRefresh(this.cascadeIndex, this.entry);

  final int cascadeIndex;
  final ShadowCascadeCacheEntry entry;
}

/// One frame's cached-shadow decisions: the cascades every consumer samples
/// with (cached matrices, this frame's split distances) and the tiles to
/// re-render.
class ShadowCachePlan {
  ShadowCachePlan(this.cascades, this.refreshes, this.entries, this.cache);

  /// Effective cascades. Matrices and box sizes describe the cached tiles;
  /// split distances are the frame's ideal ones (they only select which
  /// cascade a fragment samples).
  final List<ShadowCascade> cascades;

  /// Tiles to render static casters into this frame, in cascade order.
  final List<ShadowTileRefresh> refreshes;

  /// All cache entries, indexed by cascade.
  final List<ShadowCascadeCacheEntry> entries;

  /// The cache that made this plan (owns the shared tile depth).
  final DirectionalShadowCache cache;

  /// Per cascade: true to redraw its dynamic casters into
  /// [ShadowCascadeCacheEntry.full], false to reuse that tile, null for a
  /// cascade whose dynamic casters draw into the atlas every frame.
  List<bool?> fullDue = const [];
}

/// Cross-frame cache for the directional light's cascaded shadow tiles.
///
/// Static casters ([RenderItem.shadowStatic]) render into persistent per
/// cascade tiles that are reused while they still cover the view; the shadow
/// pass composites them into each frame's atlas and draws only the dynamic
/// casters on top. Tiles are fit with [slackFactor] extra radius so the
/// camera can move and turn inside the slack before a cascade must
/// re-render. Stale tiles (a static caster appeared or vanished, or the light
/// turned by up to [maxDirectionLagDegrees]) refresh at most
/// [maxAmortizedRefreshes] per frame, nearest cascade first, so streaming
/// worlds and a stepped sun never pay for every cascade at once. A stale tile
/// keeps sampling through the matrix it was rendered with until it refreshes.
class DirectionalShadowCache {
  /// How much larger than the ideal bounding sphere each tile is rendered.
  /// Costs ~13% effective resolution; buys re-render-free camera movement
  /// within the slack.
  static const double slackFactor = 1.15;

  /// Upper bound on stale-but-usable tile refreshes per frame.
  static const int maxAmortizedRefreshes = 1;

  /// How far the light may turn from a tile's direction before that tile
  /// re-renders immediately instead of amortized.
  static const double maxDirectionLagDegrees = 5.0;

  static final double _minDirectionLagCos = math.cos(
    maxDirectionLagDegrees * math.pi / 180.0,
  );

  final List<ShadowCascadeCacheEntry> _entries = [];
  int _resolution = 0;
  ShadowCasterFaces _casterFaces = ShadowCasterFaces.front;
  int _casterChannelMask = 0xFF;

  /// The depth attachment every tile refresh renders with, allocated lazily by
  /// the shadow pass and dropped with the tiles on a resolution change.
  ///
  /// Backends cache a framebuffer per color texture (flutter/flutter#192538),
  /// so a tile must keep the depth it was first rendered with for as long as
  /// it lives. A pooled depth rotates and is freed on resize or memory
  /// pressure, leaving the cached framebuffer attached to a released texture.
  gpu.Texture? tileDepth;

  /// Decides which tiles to re-render for this frame's [idealCascades] and
  /// returns the effective cascades to sample with.
  ///
  /// [staticSignature] fingerprints the static caster set; any change marks
  /// every tile stale, as does a small turn of [lightDirection]. A larger turn
  /// or a change to the shadow parameters re-renders every tile this frame,
  /// keeping the tile textures unless the resolution changed.
  ShadowCachePlan plan({
    required DirectionalLight light,
    required Vector3 lightDirection,
    required List<ShadowCascade> idealCascades,
    required int staticSignature,
  }) {
    final resolution = light.shadowMapResolution;
    final dir = lightDirection.normalized();
    final paramsChanged =
        resolution != _resolution ||
        light.shadowCasterFaces != _casterFaces ||
        light.shadowCasterChannelMask != _casterChannelMask ||
        _entries.length != idealCascades.length;
    if (paramsChanged) {
      if (resolution != _resolution) {
        for (final entry in _entries) {
          entry
            ..tile = null
            ..full = null
            ..fullReady = false;
        }
        tileDepth = null;
      }
      // Kept entries keep their tile textures, which still pair with
      // [tileDepth].
      if (_entries.length > idealCascades.length) {
        _entries.length = idealCascades.length;
      }
      for (final entry in _entries) {
        entry.hasContent = false;
      }
      while (_entries.length < idealCascades.length) {
        _entries.add(ShadowCascadeCacheEntry());
      }
      _resolution = resolution;
      _casterFaces = light.shadowCasterFaces;
      _casterChannelMask = light.shadowCasterChannelMask;
    }

    final refreshes = <ShadowTileRefresh>[];
    final effective = <ShadowCascade>[];
    var amortized = 0;
    for (var i = 0; i < idealCascades.length; i++) {
      final ideal = idealCascades[i];
      final entry = _entries[i];
      final center = ideal.center ?? Vector3.zero();
      // A tile is reusable while the ideal sphere still fits inside its
      // slack box; the radius only changes with camera/shadow parameters.
      final directionCos = entry.direction.dot(dir);
      final fits =
          entry.hasContent &&
          directionCos >= _minDirectionLagCos &&
          (ideal.radius - entry.radius).abs() <= entry.radius * 1e-3 &&
          (center - entry.center).length <= entry.radius * (slackFactor - 1.0);
      final stale =
          entry.renderedSignature != staticSignature ||
          entry.direction.distanceToSquared(dir) > 1e-10;
      var refresh = false;
      if (!fits) {
        // Unusable (first render, coverage drift, a large turn, or a
        // parameter change): must render this frame or the cascade has no
        // shadows.
        refresh = true;
      } else if (stale && amortized < maxAmortizedRefreshes) {
        // Usable but stale: refresh a bounded number per frame,
        // nearest cascade first (this loop runs near-to-far).
        refresh = true;
        amortized++;
      }
      if (refresh) {
        entry.center.setFrom(center);
        entry.radius = ideal.radius;
        entry.boxSize = ideal.radius * slackFactor * 2.0;
        entry.matrix.setFrom(
          light.cascadeLightSpaceMatrix(
            dir,
            center,
            ideal.radius * slackFactor,
          ),
        );
        entry.renderedSignature = staticSignature;
        entry.direction.setFrom(dir);
        entry.hasContent = true;
        entry.fullReady = false;
        refreshes.add(ShadowTileRefresh(i, entry));
      }
      effective.add(
        ShadowCascade(
          lightSpaceMatrix: entry.matrix,
          splitDistance: ideal.splitDistance,
          boxSize: entry.boxSize,
          center: entry.center,
          radius: entry.radius,
        ),
      );
    }
    return ShadowCachePlan(effective, refreshes, _entries, this);
  }

  /// The first cascade whose dynamic casters may wait a frame.
  static const int firstFarCascade = 2;

  /// How far the view may turn or move before a far tile stops being
  /// reusable: its casters were culled for the older view.
  static final double _reuseTurnCos = math.cos(2 * math.pi / 180.0);
  static const double _reuseMove = 1.0;

  /// Whether content made for one view still serves another a frame later.
  static bool viewStillServes(
    Vector3 oldEye,
    Vector3 oldForward,
    Vector3 eye,
    Vector3 forward,
  ) =>
      oldForward.dot(forward) >= _reuseTurnCos &&
      oldEye.distanceToSquared(eye) <= _reuseMove * _reuseMove;

  /// Spreads the dynamic casters of the far cascades over two frames
  /// (Worldloom): each far cascade redraws every other frame and is replayed
  /// in between. [slot] counts frames. With [reflecting], both far cascades
  /// take the odd frames because the planar capture takes the even ones.
  void schedule(
    ShadowCachePlan plan, {
    required int slot,
    required bool reflecting,
    required Vector3 eye,
    required Vector3 forward,
  }) {
    plan.fullDue = [
      for (var c = 0; c < _entries.length; c++)
        c < firstFarCascade
            ? null
            : !_entries[c].fullReady ||
                  slot.isOdd == (reflecting || c.isOdd) ||
                  !viewStillServes(
                    _entries[c].fullEye,
                    _entries[c].fullForward,
                    eye,
                    forward,
                  ),
    ];
    for (var c = 0; c < _entries.length; c++) {
      if (plan.fullDue[c] != true) continue;
      _entries[c].fullEye.setFrom(eye);
      _entries[c].fullForward.setFrom(forward);
    }
  }
}
