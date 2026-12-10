import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../domain/biome.dart';
import '../domain/terrain_sampler.dart';
import '../domain/world_atlas.dart';

/// Una malla de un punto de interés, en arreglos planos (cruza isolates
/// sin copias). [obstacles]: cápsulas para los choques (`Obstacle.stride`
/// números por forma), solo en los arcos.
class LandmarkMesh {
  const LandmarkMesh({
    required this.kind,
    required this.positions,
    required this.normals,
    required this.colors,
    required this.uvs,
    required this.indices,
    required this.obstacles,
  });

  /// 0 arco (material del terreno), 1 cascada, 2 lago.
  final int kind;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
  final Float32List obstacles;

  static const arch = 0, waterfall = 1, lake = 2;

  /// Junta varias mallas del mismo material en una sola (un solo draw por
  /// pase, `presupuesto_fps`: «lo fijo, fusionado»). Sin cápsulas.
  static LandmarkMesh merge(int kind, List<LandmarkMesh> parts) {
    var verts = 0, idx = 0;
    for (final m in parts) {
      verts += m.positions.length ~/ 3;
      idx += m.indices.length;
    }
    final pos = Float32List(verts * 3), nor = Float32List(verts * 3);
    final col = Float32List(verts * 4), uv = Float32List(verts * 2);
    final ind = Uint32List(idx);
    var v = 0, i = 0;
    for (final m in parts) {
      final n = m.positions.length ~/ 3;
      pos.setRange(v * 3, (v + n) * 3, m.positions);
      nor.setRange(v * 3, (v + n) * 3, m.normals);
      col.setRange(v * 4, (v + n) * 4, m.colors);
      uv.setRange(v * 2, (v + n) * 2, m.uvs);
      for (var k = 0; k < m.indices.length; k++) {
        ind[i + k] = m.indices[k] + v;
      }
      v += n;
      i += m.indices.length;
    }
    return LandmarkMesh(
      kind: kind,
      positions: pos,
      normals: nor,
      colors: col,
      uvs: uv,
      indices: ind,
      obstacles: Float32List(0),
    );
  }
}

/// Arma las mallas de los puntos de interés que no son terreno
/// (`worldgen.md` §13.2–§13.3): arcos, cascadas y discos de agua de los
/// lagos de montaña. Corre en un isolate.
class LandmarkMeshBuilder {
  LandmarkMeshBuilder(this.sampler) : radius = sampler.config.radius;

  final TerrainSampler sampler;
  final double radius;

  /// Las mallas de un punto de interés (vacío si no tiene).
  List<LandmarkMesh> build(Landmark l) => switch (l.kind) {
    LandmarkKind.arch => [_arch(l)],
    LandmarkKind.waterfall => [_waterfall(l)],
    LandmarkKind.mountainLake => [_lake(l)],
    _ => const [],
  };

  double _ground(Vector3 d) =>
      sampler.elevation(d.x, d.y, d.z) * sampler.config.maxElevation;

  // ---------------------------------------------------------------------
  // Arco de roca: sección irregular barrida por una curva, facetada.

  LandmarkMesh _arch(Landmark l) {
    final rng = math.Random(l.id * 977 + sampler.config.seed);
    final p = l.path;
    final legA = Vector3(p[0], p[1], p[2]), legB = Vector3(p[4], p[5], p[6]);
    final mid = l.direction;
    final up = mid.normalized();
    final ha = _ground(legA), hb = _ground(legB);
    // Las patas se hunden 12 u: el terreno tapa la unión.
    final a3 = legA * (radius + ha) - up * 12;
    final b3 = legB * (radius + hb) - up * 12;
    final ground = math.max(math.max(ha, hb), 0.0);
    final thick = l.b;
    final topCenter = mid * (radius + ground + l.a + thick * 0.5);
    const rings = 26, sides = 7;
    final b = _Mesh();
    final centers = <Vector3>[];
    final radii = <double>[];
    for (var i = 0; i <= rings; i++) {
      final s = i / rings;
      final base = a3 + (b3 - a3) * s;
      // Altura sobre la línea de las patas: subida empinada, techo curvo.
      final lift =
          (topCenter - (a3 + b3) * 0.5).dot(up) *
          math.pow(math.sin(math.pi * s), 0.55).toDouble();
      centers.add(base + up * lift);
      // Más gruesas las patas que el techo.
      radii.add(thick * 0.5 * (1 + 0.55 * (1 - math.sin(math.pi * s))));
    }
    final ringStart = <int>[];
    final rock = l.continentId; // para variar el tono por continente
    for (var i = 0; i <= rings; i++) {
      final c = centers[i];
      final t = (i == rings ? c - centers[i - 1] : centers[i + 1] - c)
        ..normalize();
      var side = t.cross(up);
      if (side.length2 < 1e-6) side = t.cross(Vector3(1, 0, 0));
      side.normalize();
      final n2 = side.cross(t)..normalize();
      ringStart.add(b.count);
      for (var k = 0; k < sides; k++) {
        final ang = k / sides * 2 * math.pi + i * 0.37;
        final jitter = 0.82 + 0.36 * rng.nextDouble();
        final dir = side * math.cos(ang) + n2 * math.sin(ang);
        final pos = c + dir * (radii[i] * jitter);
        final h = pos.length - radius;
        final grain = rng.nextDouble() * 2 - 1;
        var col = TerrainSampler.strataRock(h, grain);
        // Musgo arriba (caras que miran al cielo).
        final upness = dir.dot(pos.normalized());
        if (upness > 0.55) {
          col = col.lerp(const LinearColor(0.2, 0.32, 0.1),
              ((upness - 0.55) / 0.45).clamp(0.0, 1.0) * 0.6);
        }
        final tone = 0.92 + 0.05 * (rock % 3);
        b.vertex(pos, dir, col.r * tone, col.g * tone, col.b * tone, 1, 0, 0);
      }
    }
    for (var i = 0; i < rings; i++) {
      for (var k = 0; k < sides; k++) {
        final a0 = ringStart[i] + k, a1 = ringStart[i] + (k + 1) % sides;
        final b0 = ringStart[i + 1] + k, b1 = ringStart[i + 1] + (k + 1) % sides;
        b.quad(a0, b0, b1, a1);
      }
    }
    // Cápsulas para chocar (cada dos anillos).
    final solids = <double>[];
    for (var i = 0; i < rings; i += 2) {
      final c0 = centers[i], c1 = centers[math.min(i + 2, rings)];
      final axis = c1 - c0;
      final len = axis.length;
      axis.normalize();
      final center = (c0 + c1) * 0.5;
      solids.addAll([
        center.x, center.y, center.z, axis.x, axis.y, axis.z,
        (radii[i] + radii[math.min(i + 2, rings)]) * 0.45, len / 2, 1,
      ]);
    }
    return b.finish(LandmarkMesh.arch, Float32List.fromList(solids));
  }

  // ---------------------------------------------------------------------
  // Cascada: cinta que baja por la canaleta, más la niebla al pie.

  LandmarkMesh _waterfall(Landmark l) {
    final p = l.path;
    final n = p.length ~/ 4;
    final b = _Mesh();
    final w = l.a;
    var along = 0.0;
    var lastH = double.infinity;
    Vector3? prev;
    final rows = <int>[];
    final pts = <Vector3>[];
    for (var i = 0; i < n; i++) {
      final d = Vector3(p[i * 4], p[i * 4 + 1], p[i * 4 + 2])..normalize();
      // Sobre el terreno real (con la canaleta), sin subir nunca.
      var h = i == 0 ? l.topHeight : _ground(d) + 0.45;
      h = math.min(h, lastH);
      lastH = h;
      pts.add(d * (radius + h));
    }
    for (var i = 0; i < n; i++) {
      final c = pts[i];
      final up = c.normalized();
      final t = (i == n - 1 ? c - pts[i - 1] : pts[i + 1] - c);
      final flat = (t - up * t.dot(up))..normalize();
      final side = flat.cross(up)..normalize();
      if (prev != null) along += (c - prev).length;
      prev = c;
      // Se angosta un poco al caer y se abre al pie.
      final f = i / (n - 1);
      final half = w * 0.5 * (0.85 + 0.3 * f);
      final normal = (up * 0.6 - t.normalized() * 0.4)..normalize();
      rows.add(b.count);
      for (var k = 0; k < 3; k++) {
        final across = k / 2;
        final bulge = k == 1 ? 0.35 : 0.0;
        final pos = c + side * ((across - 0.5) * 2 * half) + up * bulge;
        b.vertex(pos, normal, 1, 0, 0, 1, across, along);
      }
    }
    for (var i = 0; i < n - 1; i++) {
      for (var k = 0; k < 2; k++) {
        b.quad(rows[i] + k, rows[i] + k + 1, rows[i + 1] + k + 1,
            rows[i + 1] + k);
      }
    }
    // Niebla: tres tarjetas cruzadas al pie (color.g = 1).
    final foot = pts.last;
    final up = foot.normalized();
    final size = w * 1.6 + 4;
    final center = foot + up * (size * 0.45);
    final tan = (up.cross(Vector3(0, 1, 0)).length2 > 1e-4
            ? up.cross(Vector3(0, 1, 0))
            : up.cross(Vector3(1, 0, 0)))
      ..normalize();
    for (var k = 0; k < 3; k++) {
      final ang = k * math.pi / 3;
      final q = Quaternion.axisAngle(up, ang);
      final s = q.rotated(tan);
      final first = b.count;
      for (final (u, v) in const [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]) {
        final pos = center + s * ((u - 0.5) * 2 * size) + up * ((v - 0.5) * size);
        b.vertex(pos, up, 1, 1, k / 3, 1, u, v);
      }
      b.quad(first, first + 1, first + 2, first + 3);
    }
    return b.finish(LandmarkMesh.waterfall, Float32List(0));
  }

  // ---------------------------------------------------------------------
  // Lago de montaña: disco plano a su nivel (el terreno tapa el borde).

  LandmarkMesh _lake(Landmark l) {
    final b = _Mesh();
    final c = l.direction.normalized();
    final up = c;
    final level = l.a;
    final helper = c.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = c.cross(helper)..normalize();
    final e2 = c.cross(e1)..normalize();
    final center = b.vertex(c * (radius + level), up, 0, 0, 0, 1, 0.5, 0.5);
    const segs = 40;
    // Apenas adentro del radio: ahí la cuenca ya está a nivel + labio
    // (`worldgen.md` §13.3), así que el borde nunca queda en el aire.
    final r = l.radius * 0.995;
    for (var k = 0; k < segs; k++) {
      final ang = k / segs * 2 * math.pi;
      final d = (c + (e1 * math.cos(ang) + e2 * math.sin(ang)) * (r / radius))
        ..normalize();
      b.vertex(d * (radius + level), d, 0, 0, 0, 1, 0.5 + 0.5 * math.cos(ang),
          0.5 + 0.5 * math.sin(ang));
    }
    for (var k = 0; k < segs; k++) {
      b.triangle(center, center + 1 + k, center + 1 + (k + 1) % segs);
    }
    return b.finish(LandmarkMesh.lake, Float32List(0));
  }
}

class _Mesh {
  final _pos = <double>[], _nor = <double>[], _col = <double>[];
  final _uv = <double>[];
  final _idx = <int>[];

  int get count => _pos.length ~/ 3;

  int vertex(Vector3 p, Vector3 n, double r, double g, double b, double a,
      double u, double v) {
    _pos.addAll([p.x, p.y, p.z]);
    _nor.addAll([n.x, n.y, n.z]);
    _col.addAll([r, g, b, a]);
    _uv.addAll([u, v]);
    return count - 1;
  }

  /// Caras en sentido antihorario vistas desde afuera.
  void triangle(int a, int b, int c) => _idx.addAll([a, b, c]);
  void quad(int a, int b, int c, int d) => _idx.addAll([a, b, c, a, c, d]);

  LandmarkMesh finish(int kind, Float32List solids) => LandmarkMesh(
    kind: kind,
    positions: Float32List.fromList(_pos),
    normals: Float32List.fromList(_nor),
    colors: Float32List.fromList(_col),
    uvs: Float32List.fromList(_uv),
    indices: Uint32List.fromList(_idx),
    obstacles: solids,
  );
}
