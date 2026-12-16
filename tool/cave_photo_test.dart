// ignore_for_file: avoid_print

// La foto aislada de las etapas 2–5 de `cuevas_v3.md` (§8): un trazador de
// rayos sobre el SDF, sin el juego ni la pantalla.
//
//   $env:CAVE_PHOTO_OUT='<carpeta>'; flutter test tool/cave_photo_test.dart
//
// (con `flutter test` porque el ruido de `flutter_scene` trae Flutter; sin
// CAVE_PHOTO_OUT no hace nada, y `flutter test` a secas no mira `tool/`.)
//
// Escribe:
// - `galeria_corte.png`: el corte ⟂ al eje, con los estratos y las
//   fracturas pintados en la roca (el techo tiene que coincidir con un
//   borde de estrato);
// - `galeria_adentro.png`: adentro, a la luz de una linterna, mirando a lo
//   largo del eje;
// - `galeria_techo.png`: lo mismo, mirando al techo en diagonal.
import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:flutter_scene/noise.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final dir = Platform.environment['CAVE_PHOTO_OUT'];
  test('foto de la galería freática', () {
    _photos(Directory(dir!)..createSync(recursive: true),
        int.parse(Platform.environment['CAVE_PHOTO_SEED'] ?? '42'));
  }, skip: dir == null, timeout: const Timeout(Duration(minutes: 20)));
}

void _photos(Directory out, int seed) {
  // El radio de `PlanetConfig` (sin importarlo: trae Flutter y esto corre
  // con `dart run`).
  const sea = 12500.0;
  final geo = CaveGeology(seed, sea);
  final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
  final sw = Stopwatch()..start();
  final gal = PhreaticGallery(geo, o.x, o.y, o.z);
  final buildUs = sw.elapsedMicroseconds;
  final scene = _Scene(geo, gal, o);

  sw.reset();
  _write('${out.path}/galeria_corte.png', scene.section(900, 560));
  print('corte: ${sw.elapsedMilliseconds} ms');
  sw.reset();
  final along = scene.axisFrame(-30);
  _write('${out.path}/galeria_adentro.png',
      scene.render(960, 540, along.eye, along.forward, along.up, 0.0));
  print('adentro: ${sw.elapsedMilliseconds} ms');
  sw.reset();
  final up = scene.axisFrame(-12);
  _write('${out.path}/galeria_techo.png',
      scene.render(960, 540, up.eye, up.forward, up.up, 0.55));
  print('techo: ${sw.elapsedMilliseconds} ms');
  print('armar la galería: $buildUs µs; techo en el estrato '
      '${gal.ceilingLayer}; ancho medio ${gal.baseWidth.toStringAsFixed(2)} u; '
      'alto/ancho ${gal.ratio.toStringAsFixed(2)}');
}

class _Scene {
  _Scene(this.geo, this.gal, this.o)
      : e1 = Vector3(gal.e1.$1, gal.e1.$2, gal.e1.$3),
        e2 = Vector3(gal.e2.$1, gal.e2.$2, gal.e2.$3),
        n = Vector3(gal.normal.$1, gal.normal.$2, gal.normal.$3);

  final CaveGeology geo;
  final PhreaticGallery gal;
  final Vector3 o, e1, e2, n;

  double d(Vector3 p) => gal.distance(p.x, p.y, p.z);

  /// Un punto del eje a [v] u del medio, a media altura de la galería, con
  /// su dirección.
  ({Vector3 eye, Vector3 forward, Vector3 up}) axisFrame(double v) {
    final a = gal.axis;
    final mid = a.length ~/ 2;
    final i = (mid + v / PhreaticGallery.step).round().clamp(0, a.length - 2);
    final (x, y) = a[i];
    final (x2, y2) = a[i + 1];
    var p = o + e1 * x + e2 * y;
    p += n * (gal.ceiling - geo.strataHeight(p.x, p.y, p.z));
    // Bajar del techo a un tercio del alto.
    final h = gal.ratio * gal.widthAt(0);
    p -= n * (h * 0.4);
    final f = (e1 * (x2 - x) + e2 * (y2 - y))..normalize();
    return (eye: p, forward: f, up: n.clone());
  }

  /// El corte ⟂ al eje en el medio: 16 × 10 u.
  Uint8List section(int w, int h) {
    final f = axisFrame(0);
    final side = f.forward.cross(f.up)..normalize();
    final px = Uint8List(w * h * 3);
    const span = 16.0;
    final scale = span / w;
    for (var j = 0; j < h; j++) {
      for (var i = 0; i < w; i++) {
        final p = f.eye +
            side * ((i - w / 2) * scale) +
            f.up * ((h * 0.45 - j) * scale);
        final dd = d(p);
        Vector3 c;
        if (dd < 0) {
          c = Vector3(0.035, 0.04, 0.05);
        } else if (gal.surfaceAt(p.x, p.y, p.z) == GallerySurface.sediment) {
          c = Vector3(0.24, 0.19, 0.14);
        } else if (gal.surfaceAt(p.x, p.y, p.z) == GallerySurface.block) {
          c = Vector3(0.42, 0.39, 0.33);
        } else {
          c = rock(p);
          // La pared, una línea clara de 1 px.
          if (dd < scale * 1.2) c = Vector3(0.9, 0.85, 0.6);
        }
        _put(px, (j * w + i) * 3, c);
      }
    }
    return _png(w, h, px);
  }

  /// El color lineal de la roca en [p]: el mismo código que la foto de la
  /// etapa 1 (duro claro, blando ocre, bordes y fracturas oscuros).
  Vector3 rock(Vector3 p) {
    final st = geo.stratumAt(p.x, p.y, p.z);
    var c = st.hard ? Vector3(0.62, 0.57, 0.47) : Vector3(0.33, 0.22, 0.12);
    c *= 0.9 + 0.2 * (((st.layer * 37) % 11) / 10);
    final edge = math.min(st.along, 1 - st.along) * st.thickness;
    final e = (1 - (edge / 0.04).clamp(0.0, 1.0)) * 0.55;
    final fd = geo.fractureAt(p.x, p.y, p.z).distance;
    final fr = 1 - ((fd - 0.04) / 0.08).clamp(0.0, 1.0);
    final k = math.max(e, fr * 0.9);
    return c * (1 - k) + Vector3(0.03, 0.025, 0.02) * k;
  }

  /// Adentro, con una linterna en el ojo. [pitch]: cuánto mirar arriba.
  Uint8List render(
      int w, int h, Vector3 eye, Vector3 fwd, Vector3 up, double pitch) {
    final f = (fwd + up * pitch)..normalize();
    final right = f.cross(up)..normalize();
    final u = right.cross(f)..normalize();
    final px = Uint8List(w * h * 3);
    final fov = math.tan(70 * math.pi / 360);
    final lamp = eye + u * 0.3 + right * 0.2;
    for (var j = 0; j < h; j++) {
      for (var i = 0; i < w; i++) {
        final sx = (2 * (i + 0.5) / w - 1) * fov * w / h;
        final sy = (1 - 2 * (j + 0.5) / h) * fov;
        final dir = (f + right * sx + u * sy)..normalize();
        var t = 0.02;
        var hit = false;
        for (var k = 0; k < 160 && t < 80; k++) {
          final dist = -d(eye + dir * t);
          if (dist < 0.002 * t) {
            hit = true;
            break;
          }
          t += dist * 0.9;
        }
        var c = Vector3(0.01, 0.012, 0.016);
        if (hit) {
          // Refinar hasta la pared: si no, el sombreado depende de en qué
          // paso se cortó el rayo y salen anillos.
          for (var k = 0; k < 4; k++) {
            t += -d(eye + dir * t);
          }
          final p = eye + dir * t;
          final geomN = normal(p);
          final nrm = rough(p, geomN);
          final l = lamp - p;
          final ld = l.length;
          l.scale(1 / ld);
          final diff = math.max(0.0, nrm.dot(l));
          final fall = 1 / (1 + 0.025 * ld * ld);
          final ao = occlusion(p, geomN);
          final light = (diff * 1.6 * fall + 0.03) * ao;
          // El color de un poco adentro de la roca: el techo es el borde
          // del estrato y se tiene que ver duro, no la línea del borde.
          c = surfaceColor(p, geomN) * light;
        }
        _put(px, (j * w + i) * 3, c);
      }
    }
    return _png(w, h, px);
  }

  /// El color de lo que hay en [p]: el sedimento y los bloques tienen el
  /// suyo; la roca, el de su estrato.
  Vector3 surfaceColor(Vector3 p, Vector3 nrm) {
    switch (gal.surfaceAt(p.x, p.y, p.z)) {
      case GallerySurface.sediment:
        final v = 0.85 + 0.3 * _grain.getNoise3(p.x * 3, p.y * 3, p.z * 3);
        return Vector3(0.24, 0.19, 0.14) * v;
      case GallerySurface.block:
        // Del estrato duro del techo: caliza clara.
        return Vector3(0.42, 0.39, 0.33);
      default:
        // Un poco adentro de la roca: el techo es el borde del estrato y se
        // tiene que ver duro, no la línea del borde.
        return rock(p - nrm * 0.06);
    }
  }

  /// La rugosidad de la roca, solo en el sombreado (`cuevas_v3.md` §4.1):
  /// dos ruidos de 0,3 y 0,12 u que tuercen la normal. En el sedimento,
  /// un grano más fino y suave.
  Vector3 rough(Vector3 p, Vector3 n) {
    final soft = gal.surfaceAt(p.x, p.y, p.z) == GallerySurface.sediment;
    Vector3 grad(FastNoiseLite f, double scale) {
      const e = 0.01;
      double v(Vector3 q) => f.getNoise3(q.x * scale, q.y * scale, q.z * scale);
      return Vector3(
            v(p + Vector3(e, 0, 0)) - v(p - Vector3(e, 0, 0)),
            v(p + Vector3(0, e, 0)) - v(p - Vector3(0, e, 0)),
            v(p + Vector3(0, 0, e)) - v(p - Vector3(0, 0, e)),
          ) /
          (2 * e * scale);
    }

    // Amplitudes en u: la pendiente del relieve queda en ~0,2–0,3.
    final g = grad(_bumpA, 1 / 0.3) * (soft ? 0.003 : 0.012) +
        grad(_bumpB, 1 / 0.12) * (soft ? 0.0012 : 0.004);
    // Solo la parte tangente tuerce la normal.
    final tang = g - n * g.dot(n);
    return (n - tang)..normalize();
  }

  final _bumpA = FastNoiseLite(seed: 71)
    ..noiseType = NoiseType.openSimplex2
    ..fractalType = FractalType.none
    ..frequency = 1;
  final _bumpB = FastNoiseLite(seed: 72)
    ..noiseType = NoiseType.openSimplex2
    ..fractalType = FractalType.none
    ..frequency = 1;
  final _grain = FastNoiseLite(seed: 73)
    ..noiseType = NoiseType.openSimplex2
    ..frequency = 1;

  /// Hacia el aire (−∇d).
  Vector3 normal(Vector3 p) {
    const e = 0.005;
    return Vector3(
      d(p - Vector3(e, 0, 0)) - d(p + Vector3(e, 0, 0)),
      d(p - Vector3(0, e, 0)) - d(p + Vector3(0, e, 0)),
      d(p - Vector3(0, 0, e)) - d(p + Vector3(0, 0, e)),
    )..normalize();
  }

  double occlusion(Vector3 p, Vector3 nrm) {
    var occ = 0.0, wgt = 1.0;
    for (var k = 1; k <= 4; k++) {
      final s = 0.25 * k;
      occ += wgt * (s + d(p + nrm * s)).clamp(0.0, s);
      wgt *= 0.6;
    }
    return (1 - occ * 0.9).clamp(0.25, 1.0);
  }
}

void _put(Uint8List px, int at, Vector3 c) {
  int g(double v) =>
      (255 * math.pow(v.clamp(0.0, 1.0), 1 / 2.2)).round().clamp(0, 255);
  px[at] = g(c.x);
  px[at + 1] = g(c.y);
  px[at + 2] = g(c.z);
}

void _write(String path, Uint8List png) => File(path).writeAsBytesSync(png);

/// Un PNG RGB de 8 bits, sin dependencias.
Uint8List _png(int w, int h, Uint8List rgb) {
  final raw = BytesBuilder();
  for (var j = 0; j < h; j++) {
    raw.addByte(0);
    raw.add(Uint8List.sublistView(rgb, j * w * 3, (j + 1) * w * 3));
  }
  final out = BytesBuilder()
    ..add([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
  void chunk(String type, List<int> data) {
    final len = ByteData(4)..setUint32(0, data.length);
    out.add(len.buffer.asUint8List());
    final body = [...type.codeUnits, ...data];
    out.add(body);
    final crc = ByteData(4)..setUint32(0, _crc(body));
    out.add(crc.buffer.asUint8List());
  }

  final ihdr = ByteData(13)
    ..setUint32(0, w)
    ..setUint32(4, h)
    ..setUint8(8, 8)
    ..setUint8(9, 2);
  chunk('IHDR', ihdr.buffer.asUint8List());
  chunk('IDAT', ZLibCodec().encode(raw.toBytes()));
  chunk('IEND', const []);
  return out.toBytes();
}

final List<int> _crcTable = List.generate(256, (n) {
  var c = n;
  for (var k = 0; k < 8; k++) {
    c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
  }
  return c;
});

int _crc(List<int> data) {
  var c = 0xFFFFFFFF;
  for (final b in data) {
    c = _crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
  }
  return c ^ 0xFFFFFFFF;
}
