import 'dart:math' as math;
import 'dart:typed_data';

import '../domain/terrain_sampler.dart';

/// La malla del mar. Las olas y su detalle los pone el material del agua.
class OceanArrays {
  const OceanArrays({
    required this.positions,
    required this.normals,
    required this.indices,
  });

  final Float32List positions;
  final Float32List normals;
  final Uint32List indices;
}

/// El mar como un "casquete" de la esfera centrado bajo la cámara.
///
/// Los anillos están apretados en el centro (bajo el jugador, donde se ven
/// las olas de cerca) y se abren hacia el horizonte. La malla viaja con la
/// cámara, así que con pocos vértices el mar siempre tiene detalle donde
/// importa, en un planeta de cualquier tamaño.
///
/// Coordenadas locales: el centro del casquete es el origen y +Y apunta
/// hacia afuera del planeta (el polo del casquete está en (0, 0, 0) y el
/// centro del planeta en (0, -[radius], 0)).
///
/// [firstStep] es la separación (en unidades del mundo) entre los primeros
/// anillos; [maxAngle] es hasta qué ángulo desde el polo llega (1,75 rad
/// cubre todo lo que se ve desde órbita).
OceanArrays buildOceanCap({
  required double radius,
  int rings = 160,
  int segments = 128,
  double firstStep = 0.3,
  double maxAngle = 1.75,
}) {
  // Distancia del anillo i: s(i) = a·(e^(b·i) − 1), con s'(0) = firstStep y
  // s(rings) = el arco total. Se busca b por bisección.
  final arc = maxAngle * radius;
  var lo = 1e-6, hi = 1.0;
  for (var it = 0; it < 80; it++) {
    final b = (lo + hi) / 2;
    final total = firstStep / b * (math.exp(b * rings) - 1);
    if (total > arc) {
      hi = b;
    } else {
      lo = b;
    }
  }
  final b = (lo + hi) / 2, a = firstStep / b;

  final count = (rings + 1) * segments;
  final positions = Float32List(count * 3);
  final normals = Float32List(count * 3);
  for (var i = 0; i <= rings; i++) {
    final theta = a * (math.exp(b * i) - 1) / radius;
    final st = math.sin(theta), ct = math.cos(theta);
    for (var j = 0; j < segments; j++) {
      final phi = 2 * math.pi * j / segments;
      final nx = st * math.cos(phi), ny = ct, nz = st * math.sin(phi);
      final v = (i * segments + j) * 3;
      positions
        ..[v] = nx * radius
        ..[v + 1] = ny * radius - radius
        ..[v + 2] = nz * radius;
      normals
        ..[v] = nx
        ..[v + 1] = ny
        ..[v + 2] = nz;
    }
  }

  final indices = Uint32List(rings * segments * 6);
  var k = 0;
  // De afuera hacia adentro: el agua es transparente y no escribe
  // profundidad, así que manda el orden. Al revés, el horizonte se pintaba
  // encima de las olas cercanas más altas que el ojo (`water.md` §19).
  for (var i = rings - 1; i >= 0; i--) {
    for (var j = 0; j < segments; j++) {
      final j1 = (j + 1) % segments;
      final v00 = i * segments + j, v01 = i * segments + j1;
      final v10 = (i + 1) * segments + j, v11 = (i + 1) * segments + j1;
      indices
        ..[k++] = v00
        ..[k++] = v01
        ..[k++] = v10
        ..[k++] = v01
        ..[k++] = v11
        ..[k++] = v10;
    }
  }
  return OceanArrays(positions: positions, normals: normals, indices: indices);
}

/// Cuánto oleaje lleva cada vértice del casquete del mar puesto en
/// [frame] (columnas de una Matrix4: el casquete en el mundo). Ver
/// [TerrainSampler.swell]: 1 en mar abierto, 0 en lagos.
Float32List oceanSwell(
  TerrainSampler sampler,
  Float32List positions,
  List<double> frame, {
  double farCut = 1500,
}) {
  final count = positions.length ~/ 3;
  final out = Float32List(count);
  for (var i = 0; i < count; i++) {
    final lx = positions[i * 3], ly = positions[i * 3 + 1];
    final lz = positions[i * 3 + 2];
    // Muy lejos (más de [farCut] del centro) las olas no se distinguen: no
    // vale la pena preguntarle al terreno.
    if (lx * lx + lz * lz > farCut * farCut) {
      out[i] = 1;
      continue;
    }
    final wx = frame[0] * lx + frame[4] * ly + frame[8] * lz + frame[12];
    final wy = frame[1] * lx + frame[5] * ly + frame[9] * lz + frame[13];
    final wz = frame[2] * lx + frame[6] * ly + frame[10] * lz + frame[14];
    final len = math.sqrt(wx * wx + wy * wy + wz * wz);
    out[i] = sampler.swell(wx / len, wy / len, wz / len);
  }
  return out;
}

/// Profundidad del fondo bajo cada vértice del casquete (en u, como mucho
/// [maxDepth]; negativa en tierra, hasta −[maxDepth]: el agua no se dibuja
/// bajo tierra, `water.md` §16). El agua toma de aquí su color (turquesa en lo
/// bajo, azul hondo en lo hondo): leída del búfer de profundidad, cambiaba
/// de golpe cuando el terreno sumergido cambiaba de detalle y se veían
/// manchas oscuras que se prendían y apagaban.
Float32List oceanFloorDepth(
  TerrainSampler sampler,
  Float32List positions,
  List<double> frame, {
  double maxDepth = 60,
}) {
  final count = positions.length ~/ 3;
  final out = Float32List(count);
  for (var i = 0; i < count; i++) {
    final lx = positions[i * 3], ly = positions[i * 3 + 1];
    final lz = positions[i * 3 + 2];
    final wx = frame[0] * lx + frame[4] * ly + frame[8] * lz + frame[12];
    final wy = frame[1] * lx + frame[5] * ly + frame[9] * lz + frame[13];
    final wz = frame[2] * lx + frame[6] * ly + frame[10] * lz + frame[14];
    final len = math.sqrt(wx * wx + wy * wy + wz * wz);
    final e = sampler.elevation(wx / len, wy / len, wz / len);
    out[i] = (-e * sampler.config.maxElevation).clamp(-maxDepth, maxDepth);
  }
  return out;
}

/// Distancia sobre la superficie (arco) desde el centro del casquete hasta
/// el vértice con agua ([seabed] > 0) más cercano; infinito si no hay
/// agua. Sirve para no capturar el reflejo tierra adentro.
double nearestWaterArc(Float32List positions, Float32List seabed, double radius) {
  var best = double.infinity;
  for (var i = 0; i < seabed.length; i++) {
    if (seabed[i] <= 0) continue;
    // Local: y = R·cos(θ) − R.
    final ny = ((positions[i * 3 + 1] + radius) / radius).clamp(-1.0, 1.0);
    final arc = math.acos(ny) * radius;
    if (arc < best) best = arc;
  }
  return best;
}
