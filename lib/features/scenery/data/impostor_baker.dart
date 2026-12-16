import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'leaf_atlas.dart';
import 'mesh_arrays.dart';
import 'plant_generator.dart';

/// Impostores de los árboles (`scenery_v2.md` §5): cada variante vista
/// desde [impostorFrames] direcciones, pintada con un rasterizador propio
/// (determinista, sin GPU) en dos atlas:
///
/// - **color**: rgb = √albedo (más precisión en los verdes oscuros; el
///   shader lo eleva al cuadrado), a = cobertura;
/// - **normal**: rgb = normal en el espacio de la planta (× 0,5 + 0,5),
///   a = marca de superficie (0,9 hojas, 0,3 corteza).
///
/// Las tarjetas de hojas se recortan con [leafKeeps], como en el juego;
/// los planos con atlas del roble (§26.5) con el alfa del atlas y su
/// erosión por ángulo, y su color se multiplica por el del atlas.
///
/// Vistas: 8 alrededor × 3 alturas (0°, 30°, 60°) + 1 desde arriba = 25,
/// en un cuadro de 5 × 5 por variante. `impostor.fmat` elige la vista con
/// la misma cuenta que [impostorFrameFor].
const impostorFrames = 25;
const impostorFramesPerSide = 5;
const impostorAzimuths = 8;
const impostorElevations = 3;

/// Variantes por fila del atlas.
const impostorTilesPerRow = 4;

/// Dirección (en la planta, y arriba) desde la que se ve la vista [frame].
Vector3 impostorViewDir(int frame) {
  if (frame == impostorFrames - 1) return Vector3(0, 1, 0);
  final e = (frame ~/ impostorAzimuths) * math.pi / 6;
  final a = (frame % impostorAzimuths) * 2 * math.pi / impostorAzimuths;
  return Vector3(math.cos(e) * math.cos(a), math.sin(e), math.cos(e) * math.sin(a));
}

/// La vista más parecida a mirar desde [dir] (en la planta).
int impostorFrameFor(Vector3 dir) {
  final d = dir.normalized();
  final e = math.asin(d.y.clamp(-1.0, 1.0));
  if (e > 75 * math.pi / 180) return impostorFrames - 1;
  final elev = (e / (math.pi / 6)).round().clamp(0, impostorElevations - 1);
  var a = math.atan2(d.z, d.x);
  if (a < 0) a += 2 * math.pi;
  final az = (a / (2 * math.pi / impostorAzimuths)).round() % impostorAzimuths;
  return elev * impostorAzimuths + az;
}

/// Ejes de la imagen de una vista desde [dir]: derecha y arriba. Los
/// mismos que usa el shader para orientar el cuadro hacia la cámara.
(Vector3, Vector3) impostorAxes(Vector3 dir) {
  final d = dir.normalized();
  var right = Vector3(0, 1, 0).cross(d);
  if (right.length2 < 1e-6) {
    right = Vector3(1, 0, 0);
  } else {
    right.normalize();
  }
  final up = d.cross(right)..normalize();
  return (right, up);
}

/// Los dos atlas y dónde quedó cada variante.
class ImpostorAtlas {
  ImpostorAtlas(this.width, this.height, this.frame, this.color, this.normal,
      this.tiles);

  final int width, height;

  /// Lado de cada vista (px).
  final int frame;
  final Uint8List color, normal;

  /// Por variante (en el orden recibido): esquina de su cuadro de 5 × 5
  /// en el atlas (px), centro de la esfera que la envuelve (en la planta)
  /// y su radio.
  final List<({int x, int y, Vector3 center, double radius})> tiles;

  int get tileSize => frame * impostorFramesPerSide;
}

/// Pinta los impostores de [plants] con vistas de [frame] px.
ImpostorAtlas bakeImpostors(List<PlantVariant> plants, {int frame = 64}) {
  final tile = frame * impostorFramesPerSide;
  final cols = math.min(impostorTilesPerRow, math.max(1, plants.length));
  final rows = (plants.length / cols).ceil();
  final w = cols * tile, h = math.max(1, rows) * tile;
  final color = Uint8List(w * h * 4);
  final normal = Uint8List(w * h * 4);
  final tiles = <({int x, int y, Vector3 center, double radius})>[];
  for (var p = 0; p < plants.length; p++) {
    final tx = (p % cols) * tile, ty = (p ~/ cols) * tile;
    final plant = plants[p];
    tiles.add((
      x: tx,
      y: ty,
      center: plant.boundsCenter,
      radius: plant.boundsRadius,
    ));
    for (var f = 0; f < impostorFrames; f++) {
      final fx = tx + (f % impostorFramesPerSide) * frame;
      final fy = ty + (f ~/ impostorFramesPerSide) * frame;
      _bakeFrame(plant, impostorViewDir(f), frame, color, normal, w, fx, fy);
    }
  }
  return ImpostorAtlas(w, h, frame, color, normal, tiles);
}

/// Una vista: rasteriza la malla completa con 2 × 2 muestras por píxel.
void _bakeFrame(PlantVariant plant, Vector3 dir, int frame, Uint8List color,
    Uint8List normal, int atlasWidth, int fx, int fy) {
  const ss = 2;
  final s = frame * ss;
  final c = plant.boundsCenter, r = plant.boundsRadius;
  final d = dir.normalized();
  // Las matas que miran a la cámara (§3.10 de vegetacion_matematica.md),
  // abiertas hacia esta vista como en el shader.
  final m = expandBillboards(plant.lod0, d, oakClumpAtlas.tiles);
  final (right, up) = impostorAxes(d);
  final n = m.vertexCount;
  final sx = Float64List(n), sy = Float64List(n), sz = Float64List(n);
  for (var i = 0; i < n; i++) {
    final p = m.position(i) - c;
    sx[i] = (p.dot(right) / r * 0.5 + 0.5) * s;
    sy[i] = (0.5 - p.dot(up) / r * 0.5) * s;
    sz[i] = p.dot(d);
  }
  final depth = Float64List(s * s)..fillRange(0, s * s, double.negativeInfinity);
  final tri = Int32List(s * s)..fillRange(0, s * s, -1);
  final bu = Float64List(s * s), bv = Float64List(s * s);
  final idx = m.indices;
  final uv = m.uvs;
  for (var t = 0; t < idx.length; t += 3) {
    final a = idx[t], b = idx[t + 1], e = idx[t + 2];
    // Las hojas sueltas (§3.9 de `vegetacion_matematica.md`) solo se ven
    // de cerca: de lejos, las matas.
    if ((m.colors[a * 4 + 3] - SurfaceMark.singleLeaf).abs() < 0.005) continue;
    // Tarjeta de hojas: se recorta como en el shader.
    final leaf = (m.colors[a * 4 + 3] - SurfaceMark.leaves).abs() < 0.01;
    final card = SurfaceMark.isCard(m.colors[a * 4 + 3]);
    var cut = 0;
    if (card) {
      final pa = m.position(a);
      final fn = (m.position(b) - pa).cross(m.position(e) - pa);
      if (fn.length2 < 1e-18) continue;
      // Fronda de pino (§3.11): dos caras gemelas; como en la GPU, solo
      // la que mira a esta vista (la de abajo es oscura).
      if ((m.colors[a * 4 + 3] - SurfaceMark.frondCard).abs() < 0.001 &&
          fn.dot(d) <= 0) {
        continue;
      }
      cut = (erosionThreshold(fn.normalized().dot(d)) * 255).ceil();
      if (cut > 255) continue;
    }
    final area = (sx[b] - sx[a]) * (sy[e] - sy[a]) - (sx[e] - sx[a]) * (sy[b] - sy[a]);
    if (area.abs() < 1e-12) continue;
    final x0 = math.max(0, math.min(sx[a], math.min(sx[b], sx[e])).floor());
    final x1 = math.min(s - 1, math.max(sx[a], math.max(sx[b], sx[e])).ceil());
    final y0 = math.max(0, math.min(sy[a], math.min(sy[b], sy[e])).floor());
    final y1 = math.min(s - 1, math.max(sy[a], math.max(sy[b], sy[e])).ceil());
    for (var y = y0; y <= y1; y++) {
      final py = y + 0.5;
      for (var x = x0; x <= x1; x++) {
        final px = x + 0.5;
        final w1 = ((sx[e] - sx[a]) * (py - sy[a]) - (px - sx[a]) * (sy[e] - sy[a])) / -area;
        final w2 = ((px - sx[a]) * (sy[b] - sy[a]) - (sx[b] - sx[a]) * (py - sy[a])) / -area;
        final w0 = 1 - w1 - w2;
        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
        final z = w0 * sz[a] + w1 * sz[b] + w2 * sz[e];
        final k = y * s + x;
        if (z <= depth[k]) continue;
        if (leaf &&
            !leafKeeps(w0 * uv[a * 2] + w1 * uv[b * 2] + w2 * uv[e * 2],
                w0 * uv[a * 2 + 1] + w1 * uv[b * 2 + 1] + w2 * uv[e * 2 + 1])) {
          continue;
        }
        if (card &&
            _atlasAt(w0 * uv[a * 2] + w1 * uv[b * 2] + w2 * uv[e * 2],
                    w0 * uv[a * 2 + 1] + w1 * uv[b * 2 + 1] + w2 * uv[e * 2 + 1], 3) <
                cut) {
          continue;
        }
        depth[k] = z;
        tri[k] = t;
        bu[k] = w1;
        bv[k] = w2;
      }
    }
  }

  // Promedio de cada 2 × 2 muestras; lo vacío toma el color medio de la
  // vista (si no, los mipmaps oscurecen el borde).
  final mean = Vector3.zero();
  var meanN = 0;
  final px = Float64List(frame * frame * 8);
  for (var y = 0; y < frame; y++) {
    for (var x = 0; x < frame; x++) {
      var hits = 0;
      final col = Vector3.zero(), nor = Vector3.zero();
      var mark = 0.0;
      for (var j = 0; j < ss; j++) {
        for (var i = 0; i < ss; i++) {
          final k = (y * ss + j) * s + x * ss + i;
          final t = tri[k];
          if (t < 0) continue;
          hits++;
          final a = idx[t], b = idx[t + 1], e = idx[t + 2];
          final w1 = bu[k], w2 = bv[k], w0 = 1 - w1 - w2;
          final card = SurfaceMark.isCard(m.colors[a * 4 + 3]);
          final tu = w0 * uv[a * 2] + w1 * uv[b * 2] + w2 * uv[e * 2];
          final tv = w0 * uv[a * 2 + 1] + w1 * uv[b * 2 + 1] + w2 * uv[e * 2 + 1];
          for (var ch = 0; ch < 3; ch++) {
            col[ch] += (m.colors[a * 4 + ch] * w0 +
                    m.colors[b * 4 + ch] * w1 +
                    m.colors[e * 4 + ch] * w2) *
                (card ? _linear(_atlasAt(tu, tv, ch)) : 1);
            nor[ch] += m.normals[a * 3 + ch] * w0 +
                m.normals[b * 3 + ch] * w1 +
                m.normals[e * 3 + ch] * w2;
          }
          // Los planos con atlas cuentan como hojas para el impostor.
          mark += card ? SurfaceMark.leaves : m.colors[a * 4 + 3];
        }
      }
      final o = (y * frame + x) * 8;
      if (hits > 0) {
        col.scale(1 / hits);
        if (nor.length2 > 1e-12) nor.normalize();
        // Las caras de atrás (vistas por un hueco) no deben verse claras.
        // Las hojas no: llevan la normal de la copa entera.
        final leafPx = (mark / hits - SurfaceMark.leaves).abs() < 0.05;
        if (!leafPx && nor.dot(d) < 0) nor.sub(d * (2 * nor.dot(d)));
        mean.add(col);
        meanN++;
        px
          ..[o] = col.x
          ..[o + 1] = col.y
          ..[o + 2] = col.z
          ..[o + 3] = hits / (ss * ss)
          ..[o + 4] = nor.x
          ..[o + 5] = nor.y
          ..[o + 6] = nor.z
          ..[o + 7] = mark / hits;
      } else {
        px[o + 3] = -1;
      }
    }
  }
  _softenCanopy(px, frame);
  if (meanN > 0) mean.scale(1 / meanN);
  int byte(double v) => (v.clamp(0.0, 1.0) * 255).round();
  for (var y = 0; y < frame; y++) {
    for (var x = 0; x < frame; x++) {
      final o = (y * frame + x) * 8;
      final q = ((fy + y) * atlasWidth + fx + x) * 4;
      if (px[o + 3] < 0) {
        color
          ..[q] = byte(math.sqrt(mean.x))
          ..[q + 1] = byte(math.sqrt(mean.y))
          ..[q + 2] = byte(math.sqrt(mean.z))
          ..[q + 3] = 0;
        normal
          ..[q] = byte(d.x * 0.5 + 0.5)
          ..[q + 1] = byte(d.y * 0.5 + 0.5)
          ..[q + 2] = byte(d.z * 0.5 + 0.5)
          ..[q + 3] = byte(0.9);
        continue;
      }
      color
        ..[q] = byte(math.sqrt(px[o]))
        ..[q + 1] = byte(math.sqrt(px[o + 1]))
        ..[q + 2] = byte(math.sqrt(px[o + 2]))
        ..[q + 3] = byte(px[o + 3]);
      normal
        ..[q] = byte(px[o + 4] * 0.5 + 0.5)
        ..[q + 1] = byte(px[o + 5] * 0.5 + 0.5)
        ..[q + 2] = byte(px[o + 6] * 0.5 + 0.5)
        ..[q + 3] = byte(px[o + 7]);
    }
  }
}

/// Hojas de una vista [px] (8 canales por píxel; cobertura −1 = vacío):
/// cierra los agujeritos dentro de la copa y suaviza su color a medias con
/// las vecinas. De lejos la copa se lee como una masa pintada (la
/// referencia del dueño) y no como puntitos que chispean al achicarse.
void _softenCanopy(Float64List px, int frame) {
  // Hasta que no quede hueco por cerrar (un hueco de varios píxeles se
  // cierra de afuera hacia adentro); el color se suaviza una sola vez.
  for (var pass = 0; pass < 8; pass++) {
    if (!_softenPass(px, frame, smooth: pass == 0) && pass > 0) break;
  }
}

/// Una pasada; true si llenó algún hueco.
bool _softenPass(Float64List px, int frame, {required bool smooth}) {
  var filled = false;
  bool leafAt(int x, int y) {
    if (x < 0 || y < 0 || x >= frame || y >= frame) return false;
    final o = (y * frame + x) * 8;
    return px[o + 3] >= 0.5 &&
        (px[o + 7] - SurfaceMark.leaves).abs() < 0.05;
  }

  bool solidAt(int x, int y) {
    if (x < 0 || y < 0 || x >= frame || y >= frame) return false;
    return px[(y * frame + x) * 8 + 3] >= 0.5;
  }

  final src = Float64List.fromList(px);
  final solid = [
    for (var y = 0; y < frame; y++)
      for (var x = 0; x < frame; x++) solidAt(x, y),
  ];
  final leaf = [
    for (var y = 0; y < frame; y++)
      for (var x = 0; x < frame; x++) leafAt(x, y),
  ];
  for (var y = 0; y < frame; y++) {
    for (var x = 0; x < frame; x++) {
      final o = (y * frame + x) * 8;
      final sumAll = Float64List(8), sumLeaf = Float64List(8);
      var nAll = 0, nLeaf = 0;
      for (var j = -1; j <= 1; j++) {
        for (var i = -1; i <= 1; i++) {
          final xx = x + i, yy = y + j;
          if ((i == 0 && j == 0) ||
              xx < 0 || yy < 0 || xx >= frame || yy >= frame) {
            continue;
          }
          final k = yy * frame + xx;
          if (!solid[k]) continue;
          for (var ch = 0; ch < 8; ch++) {
            sumAll[ch] += src[k * 8 + ch];
            if (leaf[k]) sumLeaf[ch] += src[k * 8 + ch];
          }
          nAll++;
          if (leaf[k]) nLeaf++;
        }
      }
      final k = y * frame + x;
      if (!solid[k]) {
        // Hueco rodeado (6 de 8 vecinas con algo): se llena con ellas.
        if (nAll < 6) continue;
        for (var ch = 0; ch < 8; ch++) {
          px[o + ch] = sumAll[ch] / nAll;
        }
        filled = true;
        continue;
      }
      // Hoja: la mitad de su color, la otra mitad el de las hojas vecinas.
      if (!smooth || !leaf[k] || nLeaf == 0) continue;
      for (var ch = 0; ch < 3; ch++) {
        px[o + ch] = src[o + ch] * 0.5 + sumLeaf[ch] / nLeaf * 0.5;
      }
    }
  }
  return filled;
}

/// Canal [ch] del atlas de matas del roble en (u, v) (el texel más
/// cercano).
int _atlasAt(double u, double v, int ch) {
  final a = oakClumpAtlas;
  final x = (cardAtlasCoord(u) * a.size).floor().clamp(0, a.size - 1);
  final y = (cardAtlasCoord(v) * a.size).floor().clamp(0, a.size - 1);
  return a.rgba[(y * a.size + x) * 4 + ch];
}

/// Un canal del atlas (sRGB, 0–255) a lineal, como en `scenery.fmat`
/// (cuadrado: barato y cerca de la curva).
double _linear(int c) => (c / 255) * (c / 255);
