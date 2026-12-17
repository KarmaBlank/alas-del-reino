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
import 'package:alas_del_reino/features/digging/domain/cave_mouth.dart';
import 'package:alas_del_reino/features/digging/domain/cave_network.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/digging/domain/collapse_room.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:alas_del_reino/features/digging/domain/vadose_canyon.dart';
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
  if (Platform.environment['CAVE_PHOTO_ONLY'] == 'bocas') {
    const sea = 12500.0;
    final geo = CaveGeology(seed, sea);
    final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
    _mouthPhotos(out, geo, PhreaticGallery(geo, o.x, o.y, o.z), o);
    return;
  }
  if (Platform.environment['CAVE_PHOTO_ONLY'] == 'red') {
    _networkPhotos(out, seed);
    return;
  }
  if (Platform.environment['CAVE_PHOTO_ONLY'] == 'sala') {
    const sea = 12500.0;
    final geo = CaveGeology(seed, sea);
    final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
    _roomPhotos(out, geo, PhreaticGallery(geo, o.x, o.y, o.z), o);
    return;
  }
  _allPhotos(out, seed);
}

/// Las fotos de la sala de colapso (etapa 4); solas con
/// `CAVE_PHOTO_ONLY=sala`.
void _roomPhotos(Directory out, CaveGeology geo, PhreaticGallery gal, Vector3 o) {
  final sw = Stopwatch()..start();
  // La sala de colapso (etapa 4).
  sw.reset();
  final room = CollapseRoom(gal);
  final cc = CollapseCave(gal, room);
  final roomUs = sw.elapsedMicroseconds;
  Vector3 v3((double, double, double) p) => Vector3(p.$1, p.$2, p.$3);
  final top = room.steps.last;
  final mid = v3(gal.pointAt(room.center.$1, room.center.$2,
      room.floor + 0.6 * (top.roof - room.floor)));
  final rs = _Scene(geo, gal, o, collapse: cc, fill: mid);
  // Desde el tubo, antes de la sala, mirando adentro.
  final into = rs.axisFrame(room.along - 11);
  // Adentro, a 2 u sobre el piso del borde del cono (no en un bloque),
  // mirando al techo escalonado.
  final inside0 = rs.axisFrame(room.along - 4);
  var inside = inside0;
  for (var lift = 0.0; lift < 6; lift += 0.25) {
    final e = inside0.eye + inside0.up * lift;
    if (rs.d(e) < -1.2) {
      inside = (eye: e, forward: inside0.forward, up: inside0.up);
      break;
    }
  }
  _write('${out.path}/sala_desde_tubo.png',
      rs.render(960, 540, into.eye, into.forward, into.up, 0.12));
  _write('${out.path}/sala_techo.png',
      rs.render(960, 540, inside.eye, inside.forward, inside.up, 0.8));
  _write('${out.path}/sala_corte.png',
      rs.section(900, 700, span: 30, top: 0.62, at: room.along));
  final rm = _NetsMesh(rs.d, mid, 20);
  _write('${out.path}/malla_sala_desde_tubo.png',
      rs.render(960, 540, into.eye, into.forward, into.up, 0.12, mesh: rm));
  _write('${out.path}/malla_sala_techo.png',
      rs.render(960, 540, inside.eye, inside.forward, inside.up, 0.8, mesh: rm));
  print('sala: ${sw.elapsedMilliseconds} ms; armar $roomUs µs; '
      '${room.steps.length} escalones, techos '
      '${room.steps.map((s) => s.roof.toStringAsFixed(1)).toList()}, '
      '${room.blocks.length} bloques, malla ${rm.triangles} triángulos');
}

/// Las fotos de las tres bocas (etapa 5); solas con
/// `CAVE_PHOTO_ONLY=bocas`. Afuera, con sol y cielo; cada una en SDF y en
/// la malla de 0,5 u (se juzga en la malla).
void _mouthPhotos(
    Directory out, CaveGeology geo, PhreaticGallery gal, Vector3 o) {
  Vector3 v3((double, double, double) p) => Vector3(p.$1, p.$2, p.$3);
  final sw = Stopwatch()..start();
  void shoot(String name, _Scene s, Vector3 eye, Vector3 look, _NetsMesh m) {
    final up = v3(s.mouth!.up);
    final f = (look - eye)..normalize();
    // El adelante sin la parte vertical y el cabeceo aparte (render).
    final flat = (f - up * f.dot(up))..normalize();
    final pitch = f.dot(up) / math.max(0.2, flat.dot(f));
    _write('${out.path}/$name.png',
        s.render(960, 540, eye, flat, up, pitch));
    _write('${out.path}/malla_$name.png',
        s.render(960, 540, eye, flat, up, pitch, mesh: m));
  }

  Vector3 at(CaveMouth m, double u, double v, double h) {
    final out = v3(m.out), up = v3(m.up);
    return v3(m.origin) + out * u + up.cross(out) * v + up * h;
  }

  Vector3 sunOf(CaveMouth m, double outK, double sideK) {
    final out = v3(m.out), up = v3(m.up);
    return (up * 0.75 + out * outK + up.cross(out) * sideK)..normalize();
  }

  // Cornisa: desde el valle, mirando la boca bajo el alero; y desde
  // adentro, mirando afuera.
  final ledge = CaveMouth.ledge(gal);
  final ls = _Scene(geo, gal, o, mouth: ledge, sun: sunOf(ledge, 0.55, 0.35));
  final lm = _NetsMesh(ls.d, at(ledge, 3, 0, 0), 17);
  final th = ledge.faceAngle * math.pi / 180;
  final foot = -ledge.valley / math.tan(th);
  // Lejos (18 u) y de costado: de cerca, el cono del talud tapa la boca.
  shoot('cornisa_afuera', ls, at(ledge, foot + 18, 3, ledge.valley + 1.7),
      at(ledge, 0, 0, -1.3), lm);
  // Subiendo por el talud, a la altura del labio: se ve adentro.
  final ta = -ledge.talusTop / math.tan(th) + 3.5;
  shoot('cornisa_talud', ls,
      at(ledge, ta, 1, ledge.talusTop - ledge.talusSlope * 3.5 + 1.7),
      at(ledge, -4, 0, ledge.exitFloor + 1), lm);
  shoot('cornisa_adentro', ls, at(ledge, -7, 0.5, ledge.exitFloor + 1.1),
      at(ledge, 6, 0, ledge.exitFloor + 0.4), lm);
  _write('${out.path}/cornisa_perfil.png',
      ls.profile(900, 700, at(ledge, 1, 0, (ledge.valley + ledge.plateau) / 2),
          v3(ledge.out), v3(ledge.up), 26));
  print('cornisa: ${sw.elapsedMilliseconds} ms, malla ${lm.triangles} '
      'triángulos');

  // Grieta: desde la ladera de abajo, mirando la ranura; y desde el tubo.
  sw.reset();
  final crack = CaveMouth.crack(gal);
  final cs = _Scene(geo, gal, o, mouth: crack, sun: sunOf(crack, 0.5, -0.4));
  // El medio de la ranura de costado (el plano no pasa por el eje).
  var v0 = 0.0, best = 1e9;
  for (var v = -3.0; v <= 3; v += 0.05) {
    final p = at(crack, 0.5 * crack.gap, v, crack.exitFloor + 0.5);
    final d = crack.distance(p.x, p.y, p.z);
    if (d < best) {
      best = d;
      v0 = v;
    }
  }
  final slopeTan = math.tan(crack.slopeAngle * math.pi / 180);
  final ue = crack.gap + 8;
  final cm = _NetsMesh(cs.d, at(crack, crack.gap, v0, 0), 15);
  shoot('grieta_afuera', cs,
      at(crack, ue, v0 + 2, crack.exitFloor - (ue - crack.gap) * slopeTan + 1.7),
      at(crack, crack.gap, v0, crack.exitFloor + 0.5 * crack.scarpHeight), cm);
  final inside = cs.axisFrame(crack.exitAlong - 7);
  shoot('grieta_adentro', cs, inside.eye,
      at(crack, crack.gap + 2, v0, crack.exitFloor + 0.8), cm);
  print('grieta: ${sw.elapsedMilliseconds} ms, malla ${cm.triangles} '
      'triángulos');

  // Dolina: desde el borde, mirando abajo al pozo; y desde el cono,
  // mirando arriba al cielo.
  sw.reset();
  final room = CollapseRoom(gal);
  final sink = CaveMouth.sinkhole(gal, room);
  final ss = _Scene(geo, gal, o, mouth: sink, sun: sunOf(sink, 0.25, 0.2));
  final top = room.steps.last;
  final mid = v3(gal.pointAt(room.coneCenter.$1, room.coneCenter.$2,
      0.5 * (room.floor + top.roof)));
  final sm = _NetsMesh(ss.d, mid + v3(sink.up) * 4, 17);
  final ground = top.roof + sink.cover;
  // En el borde del pozo: 1,5 u afuera del lado lo1, a media planta.
  final pt = sink.pit.last;
  final (s1, s2) = (pt.lo1 - 3, 0.5 * (pt.lo2 + pt.hi2));
  final det = room.n1.$1 * room.n2.$2 - room.n1.$2 * room.n2.$1;
  final ea = (s1 * room.n2.$2 - s2 * room.n1.$2) / det;
  final eb = (room.n1.$1 * s2 - room.n2.$1 * s1) / det;
  // A 1,7 u sobre el suelo de verdad (horizontal; los estratos se
  // inclinan hasta 12°).
  final onT = v3(gal.pointAt(ea, eb, ground));
  final upv = v3(sink.up);
  final rimEye = onT + upv * (3.5 - (onT - v3(sink.groundPoint)).dot(upv));
  shoot('dolina_borde', ss, rimEye,
      v3(gal.pointAt(room.coneCenter.$1, room.coneCenter.$2, room.floor)), sm);
  final low = v3(gal.pointAt(room.coneCenter.$1 - 3.5, room.coneCenter.$2,
      room.floorAt(3.5) + 1.7));
  shoot('dolina_desde_abajo', ss, low,
      v3(gal.pointAt(room.coneCenter.$1, room.coneCenter.$2, ground + 4)), sm);
  print('dolina: ${sw.elapsedMilliseconds} ms, malla ${sm.triangles} '
      'triángulos');
}

void _allPhotos(Directory out, int seed) {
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
  // La cerradura (etapa 3).
  sw.reset();
  final canyon = VadoseCanyon(gal);
  final key = KeyholeCave(gal, canyon);
  final keyUs = sw.elapsedMicroseconds;
  final ks = _Scene(geo, gal, o, keyhole: key);
  sw.reset();
  _write('${out.path}/cerradura_corte.png',
      ks.section(900, 700, span: 14, top: 0.18, at: 6));
  _write('${out.path}/cerradura_corte_b.png',
      ks.section(900, 700, span: 14, top: 0.18, at: -10));
  print('corte cerradura: ${sw.elapsedMilliseconds} ms');
  sw.reset();
  // Adentro del cañón, cerca del fondo, mirando a lo largo.
  final low = ks.canyonEye(canyon, -22, 1.4);
  _write('${out.path}/canon_adentro.png',
      ks.render(960, 540, low.eye, low.forward, low.up, 0.15));
  // Desde el tubo, mirando abajo al cañón.
  final hi = ks.axisFrame(-18);
  _write('${out.path}/cerradura_desde_arriba.png',
      ks.render(960, 540, hi.eye, hi.forward, hi.up, -0.6));
  // La malla de picado (0,5 u, caras planas): lo que ve el dueño.
  sw.reset();
  final gm = _NetsMesh(scene.d, along.eye + along.forward * 12, 22);
  final meshMs = sw.elapsedMilliseconds;
  _write('${out.path}/malla_galeria_adentro.png',
      scene.render(960, 540, along.eye, along.forward, along.up, 0.0, mesh: gm));
  _write('${out.path}/malla_galeria_techo.png',
      scene.render(960, 540, up.eye, up.forward, up.up, 0.55, mesh: gm));
  final km = _NetsMesh(ks.d, hi.eye + hi.forward * 6, 18);
  _write('${out.path}/malla_cerradura_desde_arriba.png',
      ks.render(960, 540, hi.eye, hi.forward, hi.up, -0.6, mesh: km));
  _write('${out.path}/malla_canon_adentro.png',
      ks.render(960, 540, low.eye, low.forward, low.up, 0.15, mesh: km));
  print('malla: ${gm.triangles} triángulos, $meshMs ms; '
      'fotos de malla ${sw.elapsedMilliseconds} ms');
  print('cerradura adentro: ${sw.elapsedMilliseconds} ms; armar: $keyUs µs; '
      'cañón ${(2 * canyon.halfWidth).toStringAsFixed(2)} u de ancho, '
      '${canyon.depth.toStringAsFixed(2)} u bajo el tubo, serpenteo '
      '${canyon.amplitude.toStringAsFixed(2)} u');
  _roomPhotos(out, geo, gal, o);
  _mouthPhotos(out, geo, gal, o);
  print('armar la galería: $buildUs µs; techo en el estrato '
      '${gal.ceilingLayer}; ancho medio ${gal.baseWidth.toStringAsFixed(2)} u; '
      'alto/ancho ${gal.ratio.toStringAsFixed(2)}');
}

class _Scene {
  _Scene(this.geo, this.gal, this.o,
      {this.keyhole, this.collapse, this.fill, this.mouth, this.sun})
      : e1 = Vector3(gal.e1.$1, gal.e1.$2, gal.e1.$3),
        e2 = Vector3(gal.e2.$1, gal.e2.$2, gal.e2.$3),
        n = Vector3(gal.normal.$1, gal.normal.$2, gal.normal.$3);

  final CaveGeology geo;
  final PhreaticGallery gal;

  /// Si está, la foto es de la cerradura (tubo + cañón).
  final KeyholeCave? keyhole;

  /// Si está, la foto es de la sala de colapso.
  final CollapseCave? collapse;

  /// Si está, la foto es de una boca (etapa 5), afuera.
  final CaveMouth? mouth;

  /// El sol (hacia él): con sol hay cielo, sombras y luz de cielo.
  final Vector3? sun;

  /// Una luz de relleno (la linterna sola no llega a las paredes de una
  /// sala de 10 u): como las luces del juego que alumbran.
  final Vector3? fill;

  GallerySurface surf(Vector3 p) =>
      mouth?.surfaceAt(p.x, p.y, p.z) ??
      collapse?.surfaceAt(p.x, p.y, p.z) ??
      keyhole?.surfaceAt(p.x, p.y, p.z) ??
      gal.surfaceAt(p.x, p.y, p.z);
  final Vector3 o, e1, e2, n;

  double d(Vector3 p) =>
      mouth?.distance(p.x, p.y, p.z) ??
      collapse?.distance(p.x, p.y, p.z) ??
      keyhole?.distance(p.x, p.y, p.z) ??
      gal.distance(p.x, p.y, p.z);

  /// Un punto del eje a [v] u del medio, a media altura de la galería, con
  /// su dirección.
  ({Vector3 eye, Vector3 forward, Vector3 up}) axisFrame(double v) {
    // Sobre la curva del eje, a un 40 % del alto bajo el techo.
    final h = gal.ratio * gal.widthAt(v + gal.length / 2);
    final at = gal.onCurve(v, 0, -h * 0.4);
    final f = Vector3(at.tangent.$1, at.tangent.$2, at.tangent.$3)..normalize();
    return (eye: Vector3(at.p.$1, at.p.$2, at.p.$3), forward: f, up: n.clone());
  }

  /// Un ojo en el cañón a [v] u del medio y [up] u sobre su fondo, en el
  /// medio del aire de ese nivel, mirando a lo largo.
  ({Vector3 eye, Vector3 forward, Vector3 up}) canyonEye(
      VadoseCanyon c, double v, double up) {
    final f = axisFrame(v);
    Vector3 level(double b) {
      final q = gal.onCurve(v, b, c.floorAt(v) + up).p;
      return Vector3(q.$1, q.$2, q.$3);
    }

    var sum = 0.0, k = 0;
    for (var b = -8.0; b < 8; b += 0.05) {
      final p = level(b);
      if (c.distance(p.x, p.y, p.z) < 0) {
        sum += b;
        k++;
      }
    }
    final eye = level(k == 0 ? 0 : sum / k);
    return (eye: eye, forward: f.forward, up: f.up);
  }

  /// El corte ⟂ al eje en el medio: [span] × (span·h/w) u, con el ojo a
  /// [top] de la altura desde arriba.
  Uint8List section(int w, int h,
      {double span = 16, double top = 0.45, double at = 0}) {
    final f = axisFrame(at);
    final side = f.forward.cross(f.up)..normalize();
    final px = Uint8List(w * h * 3);
    final scale = span / w;
    for (var j = 0; j < h; j++) {
      for (var i = 0; i < w; i++) {
        final p = f.eye +
            side * ((i - w / 2) * scale) +
            f.up * ((h * top - j) * scale);
        final dd = d(p);
        Vector3 c;
        if (dd < 0) {
          c = Vector3(0.035, 0.04, 0.05);
        } else if (surf(p) == GallerySurface.sediment) {
          c = Vector3(0.24, 0.19, 0.14);
        } else if (surf(p) == GallerySurface.block) {
          c = blockColor(p);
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
      int w, int h, Vector3 eye, Vector3 fwd, Vector3 up, double pitch,
      {_NetsMesh? mesh}) {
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
        Vector3? faceN;
        final far = sun == null ? 80.0 : 160.0;
        if (mesh != null) {
          // La malla de picado: el triángulo más cercano y su normal plana.
          final m = mesh.cast(eye, dir, far);
          if (m != null) {
            hit = true;
            t = m.t;
            faceN = m.n;
          }
        }
        // Afuera, lo que queda fuera de la caja de la malla (el terreno
        // lejos) sale del SDF.
        if (mesh == null || (!hit && sun != null)) {
          var dist = 1.0;
          for (var k = 0; k < 400 && t < far; k++) {
            dist = -d(eye + dir * t);
            if (dist < 0.002 * t) {
              hit = true;
              break;
            }
            t += dist * 0.9;
          }
          // Un rayo rasante (a lo largo del piso, junto al labio) se queda
          // sin pasos pegado a la pared: es un choque, no el fondo negro.
          if (!hit && t < far && dist < 0.05) hit = true;
        }
        var c = sun == null ? Vector3(0.01, 0.012, 0.016) : sky(dir);
        if (hit) {
          if (faceN == null) {
            // Refinar hasta la pared: si no, el sombreado depende de en qué
            // paso se cortó el rayo y salen anillos.
            for (var k = 0; k < 4; k++) {
              t += -d(eye + dir * t);
            }
          }
          final p = eye + dir * t;
          final geomN = faceN ?? normal(p);
          // En la malla, la cara plana tal cual (como en el juego).
          final nrm = faceN ?? rough(p, geomN);
          final l = lamp - p;
          final ld = l.length;
          l.scale(1 / ld);
          final diff = math.max(0.0, nrm.dot(l));
          final fall = 1 / (1 + 0.025 * ld * ld);
          final ao = occlusion(p, geomN);
          var light = (diff * 1.6 * fall * (sun == null ? 1 : 0.35) + 0.03) * ao;
          final sn = sun;
          final skyLight = Vector3.all(1);
          if (sn != null) {
            // El sol con sombra y la luz del cielo (azulada, más arriba).
            final up = Vector3(mouth!.up.$1, mouth!.up.$2, mouth!.up.$3);
            final sd = math.max(0.0, nrm.dot(sn));
            final sh = sd > 0 ? shadow(p + geomN * 0.06, sn, mesh) : 0.0;
            light += 1.25 * sd * sh;
            // La luz del cielo, tapada adentro de la cueva: un rayo hacia el
            // cielo (la normal inclinada arriba).
            final skyDir = (geomN + up)..normalize();
            final vis = shadow(p + geomN * 0.06, skyDir, mesh);
            final amb = (0.18 + 0.14 * nrm.dot(up)) * ao * (0.08 + 0.92 * vis);
            light += amb;
            skyLight.setValues(
                1 - 0.08 * amb / math.max(light, 1e-3),
                1,
                1 + 0.15 * amb / math.max(light, 1e-3));
          }
          final fl = fill;
          if (fl != null) {
            final l2 = fl - p;
            final d2 = l2.length;
            l2.scale(1 / d2);
            light += math.max(0.0, nrm.dot(l2)) * 0.9 / (1 + 0.006 * d2 * d2) * ao;
          }
          // El color de un poco adentro de la roca: el techo es el borde
          // del estrato y se tiene que ver duro, no la línea del borde.
          c = (surfaceColor(p, geomN) * light)
            ..multiply(skyLight);
        }
        _put(px, (j * w + i) * 3, c);
      }
    }
    return _png(w, h, px);
  }

  /// El cielo: celeste arriba, blanquecino en el horizonte, y el sol.
  Vector3 sky(Vector3 dir) {
    final up = Vector3(mouth!.up.$1, mouth!.up.$2, mouth!.up.$3);
    final k = dir.dot(up).clamp(0.0, 1.0);
    final c = Vector3(0.62, 0.74, 0.88) * (1 - k) + Vector3(0.26, 0.45, 0.78) * k;
    final s = math.max(0.0, dir.dot(sun!));
    return c + Vector3(1, 0.9, 0.7) * (math.pow(s, 600) * 4 + math.pow(s, 8) * 0.15);
  }

  /// La sombra del sol desde [p]: suave sobre el SDF; en la malla, dura
  /// (el rayo contra los triángulos, y el SDF más allá de la caja).
  double shadow(Vector3 p, Vector3 l, _NetsMesh? mesh) {
    if (mesh != null && mesh.cast(p, l, 60) != null) return 0;
    var res = 1.0, t = 0.05;
    for (var k = 0; k < 96 && t < 60; k++) {
      final h = -d(p + l * t);
      if (h < 0.002) return 0;
      res = math.min(res, 10 * h / t);
      t += h.clamp(0.04, 2.0);
    }
    return res.clamp(0.0, 1.0);
  }

  /// Un corte vertical por [center] a lo largo de [along] (horizontal):
  /// [span] u de ancho. El aire, oscuro; la roca, con sus estratos.
  Uint8List profile(
      int w, int h, Vector3 center, Vector3 along, Vector3 up, double span) {
    final px = Uint8List(w * h * 3);
    final scale = span / w;
    for (var j = 0; j < h; j++) {
      for (var i = 0; i < w; i++) {
        final p = center + along * ((i - w / 2) * scale) + up * ((h / 2 - j) * scale);
        final dd = d(p);
        Vector3 c;
        if (dd < 0) {
          c = Vector3(0.035, 0.04, 0.05);
        } else {
          c = switch (surf(p)) {
            GallerySurface.sediment => Vector3(0.24, 0.19, 0.14),
            GallerySurface.block => blockColor(p),
            _ => rock(p),
          };
          if (dd < scale * 1.2) c = Vector3(0.9, 0.85, 0.6);
        }
        _put(px, (j * w + i) * 3, c);
      }
    }
    return _png(w, h, px);
  }

  /// El color de lo que hay en [p]: el sedimento y los bloques tienen el
  /// suyo; la roca, el de su estrato.
  Vector3 surfaceColor(Vector3 p, Vector3 nrm) {
    switch (surf(p)) {
      case GallerySurface.sediment:
        final v = 0.85 + 0.3 * _grain.getNoise3(p.x * 3, p.y * 3, p.z * 3);
        return Vector3(0.24, 0.19, 0.14) * v;
      case GallerySurface.block:
        return blockColor(p);
      case GallerySurface.ground:
        // Afuera: pasto donde es llano, tierra en lo empinado.
        final up = Vector3(mouth!.up.$1, mouth!.up.$2, mouth!.up.$3);
        final flat = ((nrm.dot(up) - 0.6) / 0.2).clamp(0.0, 1.0);
        final v = 0.85 + 0.3 * _grain.getNoise3(p.x * 2, p.y * 2, p.z * 2);
        return (Vector3(0.30, 0.24, 0.16) * (1 - flat) +
                Vector3(0.20, 0.30, 0.11) * flat) *
            v;
      default:
        // Un poco adentro de la roca: el techo es el borde del estrato y se
        // tiene que ver duro, no la línea del borde.
        return rock(p - nrm * 0.06);
    }
  }

  /// Los bloques: de la roca del techo de donde cayeron (el estrato
  /// duro), con el mismo grano; un poco más oscuros por el polvo.
  Vector3 blockColor(Vector3 p) {
    final v = 0.88 + 0.16 * _grain.getNoise3(p.x * 2, p.y * 2, p.z * 2);
    return Vector3(0.62, 0.57, 0.47) * (0.9 * v);
  }

  /// La rugosidad de la roca, solo en el sombreado (`cuevas_v3.md` §4.1):
  /// dos ruidos de 0,3 y 0,12 u que tuercen la normal. En el sedimento,
  /// un grano más fino y suave.
  Vector3 rough(Vector3 p, Vector3 n) {
    final soft = surf(p) == GallerySurface.sediment;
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

/// La red de una región desde arriba (etapa 6, §6.1):
/// `CAVE_PHOTO_ONLY=red`. Una planta de 480 × 480 u a 1 u por píxel; en
/// cada píxel, el aire de cada nivel cortado a 1 u bajo su techo, con un
/// color por nivel (el más alto arriba). El suelo es sintético.
void _networkPhotos(Directory out, int seed) {
  const sea = 12500.0;
  final geo = CaveGeology(seed, sea);
  final ground = _syntheticGround(sea);
  for (final region in const [
    (0, 20, 24), (0, 21, 24), (2, 10, 30), (1, 5, 40), (3, 33, 12), (4, 24, 24),
  ]) {
    final sw = Stopwatch()..start();
    final net = CaveNetwork(geo, region, ground);
    final ms = sw.elapsedMilliseconds;
    const n = 480;
    final px = Uint8List(n * n * 3);
    for (var i = 0; i < px.length; i++) {
      px[i] = 34;
    }
    final (face, ra, rb) = region;
    double uv(int i) => -1 + (i + 0.5) * 2 / CaveNetwork.regions;
    final c = VoxelGrid.direction(face, uv(ra), uv(rb));
    final e1 = (c.cross(c.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0)))
      ..normalize();
    final e2 = c.cross(e1)..normalize();
    // Colores por nivel (techo a 24, 42 y 60 u): claro, ocre, rojizo.
    const colors = [(236, 226, 200), (214, 160, 90), (170, 80, 70)];
    // Los niveles: el techo de cada pieza, por su galería.
    for (final piece in net.pieces) {
      final g = piece.gallery;
      if (g == null) continue;
      final depth = ground(g.up.$1, g.up.$2, g.up.$3) -
          math.sqrt(g.origin.$1 * g.origin.$1 +
              g.origin.$2 * g.origin.$2 +
              g.origin.$3 * g.origin.$3);
      final lv = depth < 33 ? 0 : depth < 51 ? 1 : 2;
      for (var j = 0; j < n; j++) {
        for (var i = 0; i < n; i++) {
          final q = c * (sea + 60) + e1 * (i - n / 2) + e2 * (j - n / 2);
          final r = q.normalized();
          // A 1 u bajo el techo: en la altura del estrato del techo.
          var p = r * (sea + 60 - depth);
          if (piece.boundDistance(p.x, p.y, p.z) > 0) continue;
          for (var k = 0; k < 3; k++) {
            final off = g.ceiling - 1 - geo.strataHeight(p.x, p.y, p.z);
            p += r * off;
          }
          final d = piece.evaluate(p.x, p.y, p.z).distance;
          if (d >= 0) continue;
          final o = ((n - 1 - j) * n + i) * 3;
          // El nivel de arriba gana (se pinta si no hay uno más alto).
          final cur = (px[o], px[o + 1], px[o + 2]);
          final rank = colors.indexOf(cur);
          if (rank != -1 && rank < lv) continue;
          final (cr, cg, cb) = colors[lv];
          // Sombreado por lo hondo del aire (borde oscuro).
          final k = (0.55 + 0.45 * math.min(1.0, -d / 1.5));
          px[o] = (cr * k).round();
          px[o + 1] = (cg * k).round();
          px[o + 2] = (cb * k).round();
        }
      }
    }
    _write('${out.path}/red_${face}_${ra}_$rb.png', _png(n, n, px));
    print('red $region: ${net.pieces.length} piezas '
        '(${net.pieces.where((p) => p.kind == CavePieceKind.room).length} salas, '
        '${net.pieces.where((p) => p.kind == CavePieceKind.keyhole).length} '
        'cerraduras), ${net.dropped} fuera de hondura y ${net.shortened} acortadas, armar $ms ms, '
        '${net.connectivity()}');
  }
}

/// Un suelo sintético para la red: 60 u sobre el mar con lomas de ±25 u
/// (onda 300 u).
double Function(double, double, double) _syntheticGround(double sea) {
  final n = FastNoiseLite(seed: 7)
    ..noiseType = NoiseType.openSimplex2
    ..frequency = 1 / 300;
  return (x, y, z) => sea + 60 + 25 * n.getNoise3(x * sea, y * sea, z * sea);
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

/// La malla de picado como en el juego (`picar.md` §5): surface nets sobre
/// una rejilla de [h] u del SDF, con caras planas. Los triángulos van en
/// cubetas de 1 u para tirar rayos.
class _NetsMesh {
  _NetsMesh(double Function(Vector3) f, Vector3 center, double half) {
    n = (2 * half / h).ceil() + 1;
    origin = center - Vector3.all(half);
    final v = Float64List(n * n * n);
    for (var k = 0; k < n; k++) {
      for (var j = 0; j < n; j++) {
        for (var i = 0; i < n; i++) {
          v[(k * n + j) * n + i] =
              f(origin + Vector3(i * h, j * h, k * h));
        }
      }
    }
    // Un vértice por celda con cambio de signo: el promedio de los cortes
    // en sus aristas.
    final m = n - 1;
    final vert = Int32List(m * m * m)..fillRange(0, m * m * m, -1);
    const corners = [
      [0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0],
      [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1],
    ];
    const edges = [
      [0, 1], [2, 3], [4, 5], [6, 7], [0, 2], [1, 3],
      [4, 6], [5, 7], [0, 4], [1, 5], [2, 6], [3, 7],
    ];
    double at(int i, int j, int k) => v[(k * n + j) * n + i];
    for (var k = 0; k < m; k++) {
      for (var j = 0; j < m; j++) {
        for (var i = 0; i < m; i++) {
          final c = [
            for (final q in corners) at(i + q[0], j + q[1], k + q[2]),
          ];
          var neg = 0;
          for (final x in c) {
            if (x < 0) neg++;
          }
          if (neg == 0 || neg == 8) continue;
          final sum = Vector3.zero();
          var cnt = 0;
          for (final e in edges) {
            final a = c[e[0]], b = c[e[1]];
            if ((a < 0) == (b < 0)) continue;
            final t = a / (a - b);
            final pa = corners[e[0]], pb = corners[e[1]];
            sum.add(Vector3(pa[0] + (pb[0] - pa[0]) * t,
                pa[1] + (pb[1] - pa[1]) * t, pa[2] + (pb[2] - pa[2]) * t));
            cnt++;
          }
          vert[(k * m + j) * m + i] = pos.length;
          pos.add(origin +
              (Vector3(i.toDouble(), j.toDouble(), k.toDouble()) +
                      sum / cnt.toDouble()) *
                  h);
        }
      }
    }
    int cell(int i, int j, int k) => vert[(k * m + j) * m + i];
    void quad(int a, int b, int c, int d, bool flip) {
      if (a < 0 || b < 0 || c < 0 || d < 0) return;
      if (flip) {
        tris.addAll([a, c, b, a, d, c]);
      } else {
        tris.addAll([a, b, c, a, c, d]);
      }
    }

    // Una cara por arista de la rejilla con cambio de signo, entre las 4
    // celdas que la comparten.
    for (var k = 1; k < m; k++) {
      for (var j = 1; j < m; j++) {
        for (var i = 0; i < m; i++) {
          final a = at(i, j, k), b = at(i + 1, j, k);
          if ((a < 0) == (b < 0)) continue;
          quad(cell(i, j - 1, k - 1), cell(i, j, k - 1), cell(i, j, k),
              cell(i, j - 1, k), a < 0);
        }
      }
    }
    for (var k = 1; k < m; k++) {
      for (var j = 0; j < m; j++) {
        for (var i = 1; i < m; i++) {
          final a = at(i, j, k), b = at(i, j + 1, k);
          if ((a < 0) == (b < 0)) continue;
          quad(cell(i - 1, j, k - 1), cell(i - 1, j, k), cell(i, j, k),
              cell(i, j, k - 1), a < 0);
        }
      }
    }
    for (var k = 0; k < m; k++) {
      for (var j = 1; j < m; j++) {
        for (var i = 1; i < m; i++) {
          final a = at(i, j, k), b = at(i, j, k + 1);
          if ((a < 0) == (b < 0)) continue;
          quad(cell(i - 1, j - 1, k), cell(i, j - 1, k), cell(i, j, k),
              cell(i - 1, j, k), a < 0);
        }
      }
    }
    // Cubetas.
    nb = (2 * half / bucket).ceil() + 1;
    buckets = List.generate(nb * nb * nb, (_) => <int>[]);
    for (var t = 0; t < tris.length; t += 3) {
      final a = pos[tris[t]], b = pos[tris[t + 1]], c = pos[tris[t + 2]];
      final lo = Vector3(math.min(a.x, math.min(b.x, c.x)),
          math.min(a.y, math.min(b.y, c.y)), math.min(a.z, math.min(b.z, c.z)));
      final hi = Vector3(math.max(a.x, math.max(b.x, c.x)),
          math.max(a.y, math.max(b.y, c.y)), math.max(a.z, math.max(b.z, c.z)));
      int bi(double x, double o) =>
          ((x - o) / bucket).floor().clamp(0, nb - 1);
      for (var k = bi(lo.z, origin.z); k <= bi(hi.z, origin.z); k++) {
        for (var j = bi(lo.y, origin.y); j <= bi(hi.y, origin.y); j++) {
          for (var i = bi(lo.x, origin.x); i <= bi(hi.x, origin.x); i++) {
            buckets[(k * nb + j) * nb + i].add(t);
          }
        }
      }
    }
  }

  /// El paso de la rejilla de picado (u).
  static const h = 0.5;
  static const bucket = 1.0;
  late final int n, nb;
  late final Vector3 origin;
  final pos = <Vector3>[];
  final tris = <int>[];
  late final List<List<int>> buckets;

  int get triangles => tris.length ~/ 3;

  /// El primer triángulo que corta el rayo, su distancia y su normal plana
  /// (hacia el ojo).
  ({double t, Vector3 n})? cast(Vector3 eye, Vector3 dir, double maxT) {
    // DDA por las cubetas (Amanatides y Woo).
    final rel = (eye - origin) / bucket;
    var i = rel.x.floor(), j = rel.y.floor(), k = rel.z.floor();
    if (i < 0 || j < 0 || k < 0 || i >= nb || j >= nb || k >= nb) return null;
    final si = dir.x > 0 ? 1 : -1, sj = dir.y > 0 ? 1 : -1, sk = dir.z > 0 ? 1 : -1;
    double next(double r, int c, double d) =>
        d == 0 ? double.infinity : ((d > 0 ? c + 1 : c) - r) / d * bucket;
    var tx = next(rel.x, i, dir.x), ty = next(rel.y, j, dir.y), tz = next(rel.z, k, dir.z);
    final dx = dir.x == 0 ? double.infinity : bucket / dir.x.abs();
    final dy = dir.y == 0 ? double.infinity : bucket / dir.y.abs();
    final dz = dir.z == 0 ? double.infinity : bucket / dir.z.abs();
    var best = double.infinity;
    Vector3? bestN;
    var tCell = 0.0;
    while (tCell < maxT) {
      for (final t in buckets[(k * nb + j) * nb + i]) {
        final a = pos[tris[t]], b = pos[tris[t + 1]], c = pos[tris[t + 2]];
        final e1 = b - a, e2 = c - a;
        final pv = dir.cross(e2);
        final det = e1.dot(pv);
        if (det.abs() < 1e-12) continue;
        final inv = 1 / det;
        final tv = eye - a;
        final u = tv.dot(pv) * inv;
        if (u < 0 || u > 1) continue;
        final qv = tv.cross(e1);
        final v = dir.dot(qv) * inv;
        if (v < 0 || u + v > 1) continue;
        final tt = e2.dot(qv) * inv;
        if (tt > 1e-4 && tt < best) {
          best = tt;
          bestN = e1.cross(e2)..normalize();
        }
      }
      final exit = math.min(tx, math.min(ty, tz));
      if (best <= exit) break;
      tCell = exit;
      if (tx <= ty && tx <= tz) {
        i += si;
        tx += dx;
      } else if (ty <= tz) {
        j += sj;
        ty += dy;
      } else {
        k += sk;
        tz += dz;
      }
      if (i < 0 || j < 0 || k < 0 || i >= nb || j >= nb || k >= nb) break;
    }
    if (bestN == null) return null;
    if (bestN.dot(dir) > 0) bestN.negate();
    return (t: best, n: bestN);
  }
}
