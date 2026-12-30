// Las cuentas de las formas de siempre, sacadas del motor de antes.
import 'dart:math' as math;
import 'dart:typed_data';
import 'package:vector_math/vector_math.dart';

typedef PrimitiveArrays = ({
  Float32List positions,
  Float32List? normals,
  Float32List? texCoords,
  Float32List? colors,
  List<int> indices,
});


/// Generates the vertex arrays for a [CuboidGeometry] sized to [extents].
///
/// Each face is emitted as its own four vertices carrying that face's flat
/// outward normal, so the box shades (and receives shadows) with crisp,
/// flat faces. When [debugColors] is true each vertex also carries its
/// corner's distinct debug color; otherwise no vertex colors are emitted.
PrimitiveArrays buildCuboidArrays(Vector3 extents, {bool debugColors = false}) {
  final e = extents * 0.5;
  final corners = <Vector3>[
    Vector3(-e.x, -e.y, -e.z),
    Vector3(e.x, -e.y, -e.z),
    Vector3(e.x, e.y, -e.z),
    Vector3(-e.x, e.y, -e.z),
    Vector3(-e.x, -e.y, e.z),
    Vector3(e.x, -e.y, e.z),
    Vector3(e.x, e.y, e.z),
    Vector3(-e.x, e.y, e.z),
  ];
  const cornerColors = <List<double>>[
    [1, 0, 0, 1],
    [0, 1, 0, 1],
    [0, 0, 1, 1],
    [0, 0, 0, 1],
    [0, 1, 1, 1],
    [1, 0, 1, 1],
    [1, 1, 0, 1],
    [1, 1, 1, 1],
  ];
  // Each face: its four corner indices wound (a, b, c, d) so the outward
  // normal follows the engine's front-face convention, plus that normal.
  const faces = <(List<int>, List<double>)>[
    ([0, 1, 2, 3], [0, 0, -1]), // -Z
    ([1, 5, 6, 2], [1, 0, 0]), //  +X
    ([5, 4, 7, 6], [0, 0, 1]), //  +Z
    ([4, 0, 3, 7], [-1, 0, 0]), // -X
    ([3, 2, 6, 7], [0, 1, 0]), //  +Y
    ([4, 5, 1, 0], [0, -1, 0]), // -Y
  ];
  // Texture coordinates follow the glTF convention (v = 0 at the top of the
  // image), matching how image rows are uploaded, so face UVs put v = 1 on
  // the bottom edge of each face.
  const faceUvs = <List<double>>[
    [0, 1],
    [1, 1],
    [1, 0],
    [0, 0],
  ];

  final positions = Float32List(24 * 3);
  final normals = Float32List(24 * 3);
  final texCoords = Float32List(24 * 2);
  final colors = debugColors ? Float32List(24 * 4) : null;
  final indices = <int>[];
  for (var f = 0; f < faces.length; f++) {
    final (cornerIndices, normal) = faces[f];
    final base = f * 4;
    for (var i = 0; i < 4; i++) {
      final v = base + i;
      final corner = corners[cornerIndices[i]];
      positions[v * 3] = corner.x;
      positions[v * 3 + 1] = corner.y;
      positions[v * 3 + 2] = corner.z;
      normals[v * 3] = normal[0].toDouble();
      normals[v * 3 + 1] = normal[1].toDouble();
      normals[v * 3 + 2] = normal[2].toDouble();
      texCoords[v * 2] = faceUvs[i][0];
      texCoords[v * 2 + 1] = faceUvs[i][1];
      if (colors != null) {
        final color = cornerColors[cornerIndices[i]];
        colors[v * 4] = color[0];
        colors[v * 4 + 1] = color[1];
        colors[v * 4 + 2] = color[2];
        colors[v * 4 + 3] = color[3];
      }
    }
    // Two CCW triangles matching the outward face normal:
    // (a, d, b) and (d, c, b).
    indices.addAll([base, base + 3, base + 1, base + 3, base + 2, base + 1]);
  }
  return (
    positions: positions,
    normals: normals,
    texCoords: texCoords,
    colors: colors,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [PlaneGeometry].
/// Builds the vertex arrays for a [WedgeGeometry] of `(width, height,
/// run)` [size]. Flat per-face normals; faces are wound to match the
/// engine's front-face convention (as [buildCuboidArrays] does).
PrimitiveArrays buildWedgeArrays(Vector3 size) {
  final hx = size.x / 2;
  final hz = size.z / 2;
  final y = size.y;
  final l0 = Vector3(-hx, 0, -hz); // low edge (y = 0), -Z
  final l1 = Vector3(hx, 0, -hz);
  final b0 = Vector3(-hx, 0, hz); // back-bottom, +Z
  final b1 = Vector3(hx, 0, hz);
  final t0 = Vector3(-hx, y, hz); // back-top, +Z
  final t1 = Vector3(hx, y, hz);
  // Slope faces up and toward the low (-Z) edge.
  final slopeN = Vector3(0, size.z, -size.y).normalized();

  final positions = <double>[];
  final normals = <double>[];
  final texCoords = <double>[];
  final indices = <int>[];

  void addVert(Vector3 p, Vector3 n, double u, double v) {
    positions.addAll([p.x, p.y, p.z]);
    normals.addAll([n.x, n.y, n.z]);
    texCoords.addAll([u, v]);
  }

  void addQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) {
    final base = positions.length ~/ 3;
    // v = 0 at the top of the image (the glTF convention; see faceUvs in
    // buildCuboidArrays).
    addVert(a, n, 0, 1);
    addVert(b, n, 1, 1);
    addVert(c, n, 1, 0);
    addVert(d, n, 0, 0);
    indices.addAll([base, base + 3, base + 1, base + 3, base + 2, base + 1]);
  }

  void addTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n) {
    final base = positions.length ~/ 3;
    addVert(a, n, 0, 0);
    addVert(b, n, 1, 0);
    addVert(c, n, 0, 1);
    indices.addAll([base, base + 1, base + 2]);
  }

  addQuad(l0, l1, t1, t0, slopeN); // sloped top
  addQuad(l0, b0, b1, l1, Vector3(0, -1, 0)); // bottom
  addQuad(b0, t0, t1, b1, Vector3(0, 0, 1)); // vertical back
  addTri(l0, b0, t0, Vector3(-1, 0, 0)); // left side
  addTri(l1, t1, b1, Vector3(1, 0, 0)); // right side

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

PrimitiveArrays buildPlaneArrays({
  required double width,
  required double depth,
  required int segmentsX,
  required int segmentsZ,
}) {
  if (segmentsX < 1 || segmentsZ < 1) {
    throw ArgumentError('A plane needs at least one segment on each axis');
  }
  final columns = segmentsX + 1;
  final rows = segmentsZ + 1;
  final vertexCount = columns * rows;
  final positions = Float32List(vertexCount * 3);
  final normals = Float32List(vertexCount * 3);
  final texCoords = Float32List(vertexCount * 2);

  for (var r = 0; r < rows; r++) {
    final z = -depth / 2 + depth * r / segmentsZ;
    for (var c = 0; c < columns; c++) {
      final x = -width / 2 + width * c / segmentsX;
      final v = r * columns + c;
      positions[v * 3] = x;
      positions[v * 3 + 1] = 0.0;
      positions[v * 3 + 2] = z;
      normals[v * 3 + 1] = 1.0;
      texCoords[v * 2] = c / segmentsX;
      texCoords[v * 2 + 1] = r / segmentsZ;
    }
  }

  final indices = <int>[];
  for (var r = 0; r < segmentsZ; r++) {
    for (var c = 0; c < segmentsX; c++) {
      final v00 = r * columns + c;
      final v10 = v00 + 1;
      final v01 = v00 + columns;
      final v11 = v01 + 1;
      // Wound Counter-Clockwise (CCW) so the lit surface faces +Y.
      indices
        ..addAll([v00, v01, v10])
        ..addAll([v10, v01, v11]);
    }
  }

  return (
    positions: positions,
    normals: normals,
    texCoords: texCoords,
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [SphereGeometry].
PrimitiveArrays buildSphereArrays({
  required double radius,
  required int segments,
  required int rings,
}) {
  if (segments < 3) {
    throw ArgumentError('A sphere needs at least three segments');
  }
  if (rings < 2) {
    throw ArgumentError('A sphere needs at least two rings');
  }
  final columns = segments + 1;
  final rowCount = rings + 1;
  final vertexCount = columns * rowCount;
  final positions = Float32List(vertexCount * 3);
  final normals = Float32List(vertexCount * 3);
  final texCoords = Float32List(vertexCount * 2);

  for (var r = 0; r < rowCount; r++) {
    final latitude = math.pi * r / rings;
    final sinLat = math.sin(latitude);
    final cosLat = math.cos(latitude);
    for (var s = 0; s < columns; s++) {
      final longitude = 2 * math.pi * s / segments;
      final sinLon = math.sin(longitude);
      final cosLon = math.cos(longitude);
      final nx = sinLat * cosLon;
      final ny = cosLat;
      final nz = sinLat * sinLon;
      final v = r * columns + s;
      positions[v * 3] = radius * nx;
      positions[v * 3 + 1] = radius * ny;
      positions[v * 3 + 2] = radius * nz;
      normals[v * 3] = nx;
      normals[v * 3 + 1] = ny;
      normals[v * 3 + 2] = nz;
      texCoords[v * 2] = s / segments;
      texCoords[v * 2 + 1] = r / rings;
    }
  }

  final indices = <int>[];
  for (var r = 0; r < rings; r++) {
    for (var s = 0; s < segments; s++) {
      final a = r * columns + s;
      final b = a + 1;
      final c = a + columns;
      final d = c + 1;
      // Wound counter-clockwise as seen from outside the sphere.
      indices
        ..addAll([a, b, c])
        ..addAll([b, d, c]);
    }
  }

  return (
    positions: positions,
    normals: normals,
    texCoords: texCoords,
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [CylinderGeometry].
///
/// The side is a grid of `radialSegments + 1` columns by
/// `heightSegments + 1` rows whose normals account for the slope when the
/// radii differ (so a cone shades correctly). End caps are triangle fans
/// about a center vertex, emitted only when requested and the matching
/// radius is nonzero. Rows run from the top (`y = +height/2`) down, so the
/// side winding matches [buildSphereArrays].
PrimitiveArrays buildCylinderArrays({
  required double bottomRadius,
  required double topRadius,
  required double height,
  required int radialSegments,
  required int heightSegments,
  required bool bottomCap,
  required bool topCap,
}) {
  if (radialSegments < 3) {
    throw ArgumentError('A cylinder needs at least three radial segments');
  }
  if (heightSegments < 1) {
    throw ArgumentError('A cylinder needs at least one height segment');
  }
  if (bottomRadius < 0 || topRadius < 0) {
    throw ArgumentError('Cylinder radii cannot be negative');
  }
  if (bottomRadius == 0 && topRadius == 0) {
    throw ArgumentError(
      'A cylinder needs a nonzero radius on at least one end',
    );
  }

  final positions = <double>[];
  final normals = <double>[];
  final texCoords = <double>[];
  final indices = <int>[];

  void addVert(Vector3 p, Vector3 n, double u, double v) {
    positions.addAll([p.x, p.y, p.z]);
    normals.addAll([n.x, n.y, n.z]);
    texCoords.addAll([u, v]);
  }

  // Side surface. The outward normal tilts by the wall slope: in the
  // (radial, y) plane the wall runs from (bottomRadius, -h/2) to
  // (topRadius, +h/2), so its outward normal is (height, bottomRadius -
  // topRadius) before normalizing.
  final slopeY = bottomRadius - topRadius;
  final columns = radialSegments + 1;
  for (var r = 0; r <= heightSegments; r++) {
    final t = r / heightSegments; // 0 at the top row, 1 at the bottom
    final y = height / 2 - height * t;
    final radius = topRadius + (bottomRadius - topRadius) * t;
    for (var s = 0; s <= radialSegments; s++) {
      final theta = 2 * math.pi * s / radialSegments;
      final cos = math.cos(theta);
      final sin = math.sin(theta);
      final normal = Vector3(height * cos, slopeY, height * sin).normalized();
      addVert(
        Vector3(radius * cos, y, radius * sin),
        normal,
        s / radialSegments,
        t,
      );
    }
  }
  for (var r = 0; r < heightSegments; r++) {
    // A zero-radius end collapses its whole row to a point, so the band
    // next to it is a triangle fan, not quads: the triangle that would use
    // two coincident apex vertices is degenerate and is skipped.
    final topApex = r == 0 && topRadius == 0;
    final bottomApex = r + 1 == heightSegments && bottomRadius == 0;
    for (var s = 0; s < radialSegments; s++) {
      final a = r * columns + s;
      final b = a + 1;
      final c = a + columns;
      final d = c + 1;
      if (!topApex) indices.addAll([a, b, c]);
      if (!bottomApex) indices.addAll([b, d, c]);
    }
  }

  // End cap as a triangle fan. [flip] selects the winding so the cap's
  // front face points away along the cap's outward normal (0, ny, 0).
  void addCap(double y, double radius, double ny, {required bool flip}) {
    if (radius <= 0) return;
    final center = positions.length ~/ 3;
    addVert(Vector3(0, y, 0), Vector3(0, ny, 0), 0.5, 0.5);
    final rimBase = positions.length ~/ 3;
    for (var s = 0; s <= radialSegments; s++) {
      final theta = 2 * math.pi * s / radialSegments;
      final cos = math.cos(theta);
      final sin = math.sin(theta);
      addVert(
        Vector3(radius * cos, y, radius * sin),
        Vector3(0, ny, 0),
        0.5 + 0.5 * cos,
        0.5 + 0.5 * sin,
      );
    }
    for (var s = 0; s < radialSegments; s++) {
      final r0 = rimBase + s;
      final r1 = rimBase + s + 1;
      indices.addAll(flip ? [center, r0, r1] : [center, r1, r0]);
    }
  }

  if (bottomCap) addCap(-height / 2, bottomRadius, -1, flip: true);
  if (topCap) addCap(height / 2, topRadius, 1, flip: false);

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [CapsuleGeometry].
///
/// Built as latitude rings from the top pole down to the bottom pole: the
/// two hemispheres share their equator rings with the cylindrical
/// mid-section, whose seam carries horizontal normals. Rows run top to
/// bottom so the winding matches [buildSphereArrays].
PrimitiveArrays buildCapsuleArrays({
  required double radius,
  required double height,
  required int radialSegments,
  required int capRings,
}) {
  if (radialSegments < 3) {
    throw ArgumentError('A capsule needs at least three radial segments');
  }
  if (capRings < 1) {
    throw ArgumentError('A capsule needs at least one cap ring');
  }
  if (radius <= 0) {
    throw ArgumentError('A capsule needs a positive radius');
  }

  final halfH = height / 2;
  final rings = <({double posY, double posR, double normY, double normR})>[];
  // Top hemisphere: phi 0 (pole) to pi/2 (equator at y = +height/2).
  for (var r = 0; r <= capRings; r++) {
    final phi = (math.pi / 2) * (r / capRings);
    rings.add((
      posY: halfH + radius * math.cos(phi),
      posR: radius * math.sin(phi),
      normY: math.cos(phi),
      normR: math.sin(phi),
    ));
  }
  // Bottom hemisphere: phi pi/2 (equator at y = -height/2) to pi (pole).
  for (var r = 0; r <= capRings; r++) {
    final phi = (math.pi / 2) + (math.pi / 2) * (r / capRings);
    rings.add((
      posY: -halfH + radius * math.cos(phi),
      posR: radius * math.sin(phi),
      normY: math.cos(phi),
      normR: math.sin(phi),
    ));
  }

  final columns = radialSegments + 1;
  final rowCount = rings.length;
  final positions = <double>[];
  final normals = <double>[];
  final texCoords = <double>[];
  for (var r = 0; r < rowCount; r++) {
    final ring = rings[r];
    for (var s = 0; s <= radialSegments; s++) {
      final theta = 2 * math.pi * s / radialSegments;
      final cos = math.cos(theta);
      final sin = math.sin(theta);
      positions.addAll([ring.posR * cos, ring.posY, ring.posR * sin]);
      normals.addAll([ring.normR * cos, ring.normY, ring.normR * sin]);
      texCoords.addAll([s / radialSegments, r / (rowCount - 1)]);
    }
  }
  final indices = <int>[];
  for (var r = 0; r < rowCount - 1; r++) {
    for (var s = 0; s < radialSegments; s++) {
      final a = r * columns + s;
      final b = a + 1;
      final c = a + columns;
      final d = c + 1;
      indices
        ..addAll([a, b, c])
        ..addAll([b, d, c]);
    }
  }

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [TorusGeometry] lying in the XZ
/// plane.
PrimitiveArrays buildTorusArrays({
  required double radius,
  required double tubeRadius,
  required int radialSegments,
  required int tubularSegments,
}) {
  if (radialSegments < 3) {
    throw ArgumentError('A torus needs at least three radial segments');
  }
  if (tubularSegments < 3) {
    throw ArgumentError('A torus needs at least three tubular segments');
  }
  if (radius <= 0 || tubeRadius <= 0) {
    throw ArgumentError('A torus needs positive radii');
  }

  final columns = tubularSegments + 1;
  final positions = <double>[];
  final normals = <double>[];
  final texCoords = <double>[];
  for (var i = 0; i <= radialSegments; i++) {
    final u = 2 * math.pi * i / radialSegments;
    final cosU = math.cos(u);
    final sinU = math.sin(u);
    for (var j = 0; j <= tubularSegments; j++) {
      final v = 2 * math.pi * j / tubularSegments;
      final cosV = math.cos(v);
      final sinV = math.sin(v);
      final ringRadius = radius + tubeRadius * cosV;
      positions.addAll([
        ringRadius * cosU,
        tubeRadius * sinV,
        ringRadius * sinU,
      ]);
      normals.addAll([cosV * cosU, sinV, cosV * sinU]);
      texCoords.addAll([j / tubularSegments, i / radialSegments]);
    }
  }
  final indices = <int>[];
  for (var i = 0; i < radialSegments; i++) {
    for (var j = 0; j < tubularSegments; j++) {
      final a = i * columns + j;
      final b = a + 1;
      final c = a + columns;
      final d = c + 1;
      indices
        ..addAll([a, b, c])
        ..addAll([b, d, c]);
    }
  }

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [DiscGeometry], a filled disc in the
/// XZ plane facing +Y.
PrimitiveArrays buildDiscArrays({
  required double radius,
  required int segments,
}) {
  if (segments < 3) {
    throw ArgumentError('A disc needs at least three segments');
  }
  if (radius <= 0) {
    throw ArgumentError('A disc needs a positive radius');
  }

  final positions = <double>[0, 0, 0];
  final normals = <double>[0, 1, 0];
  final texCoords = <double>[0.5, 0.5];
  for (var s = 0; s <= segments; s++) {
    final theta = 2 * math.pi * s / segments;
    final cos = math.cos(theta);
    final sin = math.sin(theta);
    positions.addAll([radius * cos, 0, radius * sin]);
    normals.addAll([0, 1, 0]);
    texCoords.addAll([0.5 + 0.5 * cos, 0.5 + 0.5 * sin]);
  }
  final indices = <int>[];
  for (var s = 0; s < segments; s++) {
    // Wound so the lit surface faces +Y.
    indices.addAll([0, 1 + s + 1, 1 + s]);
  }

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for a [RingGeometry], a flat annulus in the
/// XZ plane facing +Y.
PrimitiveArrays buildRingArrays({
  required double innerRadius,
  required double outerRadius,
  required int segments,
}) {
  if (segments < 3) {
    throw ArgumentError('A ring needs at least three segments');
  }
  if (innerRadius < 0 || outerRadius <= 0) {
    throw ArgumentError('A ring needs a positive outer radius');
  }
  if (innerRadius >= outerRadius) {
    throw ArgumentError('A ring needs innerRadius < outerRadius');
  }

  final positions = <double>[];
  final normals = <double>[];
  final texCoords = <double>[];
  // Outer rim first (indices 0..segments), then inner rim.
  for (var s = 0; s <= segments; s++) {
    final theta = 2 * math.pi * s / segments;
    positions.addAll([
      outerRadius * math.cos(theta),
      0,
      outerRadius * math.sin(theta),
    ]);
    normals.addAll([0, 1, 0]);
    texCoords.addAll([s / segments, 1]);
  }
  final innerBase = segments + 1;
  for (var s = 0; s <= segments; s++) {
    final theta = 2 * math.pi * s / segments;
    positions.addAll([
      innerRadius * math.cos(theta),
      0,
      innerRadius * math.sin(theta),
    ]);
    normals.addAll([0, 1, 0]);
    texCoords.addAll([s / segments, 0]);
  }
  final indices = <int>[];
  for (var s = 0; s < segments; s++) {
    final o0 = s;
    final o1 = s + 1;
    final i0 = innerBase + s;
    final i1 = innerBase + s + 1;
    // Wound so the lit surface faces +Y.
    indices
      ..addAll([o0, i1, o1])
      ..addAll([o0, i0, i1]);
  }

  return (
    positions: Float32List.fromList(positions),
    normals: Float32List.fromList(normals),
    texCoords: Float32List.fromList(texCoords),
    colors: null,
    indices: indices,
  );
}

/// Generates the vertex arrays for an [IcosphereGeometry] by subdividing
/// an icosahedron [subdivisions] times and projecting onto the sphere.
PrimitiveArrays buildIcosphereArrays({
  required double radius,
  required int subdivisions,
}) {
  if (subdivisions < 0) {
    throw ArgumentError('Icosphere subdivisions cannot be negative');
  }
  if (radius <= 0) {
    throw ArgumentError('An icosphere needs a positive radius');
  }

  final t = (1 + math.sqrt(5)) / 2;
  final verts = <Vector3>[
    Vector3(-1, t, 0),
    Vector3(1, t, 0),
    Vector3(-1, -t, 0),
    Vector3(1, -t, 0),
    Vector3(0, -1, t),
    Vector3(0, 1, t),
    Vector3(0, -1, -t),
    Vector3(0, 1, -t),
    Vector3(t, 0, -1),
    Vector3(t, 0, 1),
    Vector3(-t, 0, -1),
    Vector3(-t, 0, 1),
  ];
  // Faces wound Counter-Clockwise (CCW) so the outward normal points radially
  // outward from the sphere center.
  var faces = <List<int>>[
    [0, 11, 5],
    [0, 5, 1],
    [0, 1, 7],
    [0, 7, 10],
    [0, 10, 11],
    [1, 5, 9],
    [5, 11, 4],
    [11, 10, 2],
    [10, 7, 6],
    [7, 1, 8],
    [3, 9, 4],
    [3, 4, 2],
    [3, 2, 6],
    [3, 6, 8],
    [3, 8, 9],
    [4, 9, 5],
    [2, 4, 11],
    [6, 2, 10],
    [8, 6, 7],
    [9, 8, 1],
  ];

  // Midpoint cache: each subdivided edge contributes one shared vertex.
  // The key is the edge's endpoint pair (low, high) so an edge shared by
  // two faces yields a single welded midpoint.
  final midpointCache = <({int low, int high}), int>{};
  int midpoint(int a, int b) {
    final key = (low: math.min(a, b), high: math.max(a, b));
    final cached = midpointCache[key];
    if (cached != null) return cached;
    final index = verts.length;
    verts.add((verts[a] + verts[b]) * 0.5);
    midpointCache[key] = index;
    return index;
  }

  for (var i = 0; i < subdivisions; i++) {
    final next = <List<int>>[];
    for (final f in faces) {
      final a = f[0];
      final b = f[1];
      final c = f[2];
      final ab = midpoint(a, b);
      final bc = midpoint(b, c);
      final ca = midpoint(c, a);
      next
        ..add([a, ab, ca])
        ..add([b, bc, ab])
        ..add([c, ca, bc])
        ..add([ab, bc, ca]);
    }
    faces = next;
  }

  final positions = Float32List(verts.length * 3);
  final normals = Float32List(verts.length * 3);
  final texCoords = Float32List(verts.length * 2);
  for (var i = 0; i < verts.length; i++) {
    final n = verts[i].normalized();
    positions[i * 3] = radius * n.x;
    positions[i * 3 + 1] = radius * n.y;
    positions[i * 3 + 2] = radius * n.z;
    normals[i * 3] = n.x;
    normals[i * 3 + 1] = n.y;
    normals[i * 3 + 2] = n.z;
    // TODO(icosphere-uv): spherical mapping leaves a seam where longitude
    // wraps and distorts near the poles; emit per-face UVs to remove it.
    texCoords[i * 2] = 0.5 + math.atan2(n.z, n.x) / (2 * math.pi);
    texCoords[i * 2 + 1] = 0.5 - math.asin(n.y) / math.pi;
  }
  final indices = <int>[];
  for (final f in faces) {
    indices.addAll(f);
  }

  return (
    positions: positions,
    normals: normals,
    texCoords: texCoords,
    colors: null,
    indices: indices,
  );
}
