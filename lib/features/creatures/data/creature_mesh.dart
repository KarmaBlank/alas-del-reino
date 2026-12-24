import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../domain/body_fit.dart';
import '../domain/body/creature_body.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';

/// Malla facetada con pesos de skinning, como arreglos planos
/// (`criaturas.md` §4.6). Cada vértice va pegado a **una** articulación:
/// los anillos de cada eslabón se mueven rígidos y los triángulos entre
/// dos anillos se estiran, así que el cuerpo se dobla sin costuras.
class SkinnedArrays {
  final List<double> _p = [], _n = [], _c = [];
  final List<int> _j = [];

  int get vertexCount => _j.length;
  int get triangleCount => _j.length ~/ 3;

  /// Un triángulo (antihorario visto desde afuera) con la articulación
  /// de cada vértice.
  void tri(
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 ca,
    Vector3 cb,
    Vector3 cc,
    int ja,
    int jb,
    int jc,
  ) {
    final n = (b - a).cross(c - a);
    if (n.length2 < 1e-16) return;
    n.normalize();
    for (final (v, col, j) in [(a, ca, ja), (b, cb, jb), (c, cc, jc)]) {
      _p.addAll([v.x, v.y, v.z]);
      _n.addAll([n.x, n.y, n.z]);
      _c.addAll([col.x, col.y, col.z]);
      _j.add(j);
    }
  }

  /// Como [tri], pero lo da vuelta si su cara mira hacia [inside].
  void triOut(
    Vector3 inside,
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 col,
    int j, {
    Vector3? colB,
  }) {
    final n = (b - a).cross(c - a);
    final mid = (a + b + c) / 3;
    final cb = colB ?? col;
    if (n.dot(mid - inside) >= 0) {
      tri(a, b, c, col, cb, cb, j, j, j);
    } else {
      tri(a, c, b, col, cb, cb, j, j, j);
    }
  }

  /// Por las dos caras (aletas, orejas, alas de manta).
  void tri2(
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 col,
    int ja,
    int jb,
    int jc,
  ) {
    tri(a, b, c, col, col, col, ja, jb, jc);
    final back = col * 0.8;
    tri(a, c, b, back, back, back, ja, jc, jb);
  }

  /// Vértices intercalados como los quiere `SkinnedGeometry` de
  /// `flutter_scene`: posición 3, normal 3, uv 2, uv1 2, color 4,
  /// tangente 4, articulaciones 4, pesos 4 (26 floats).
  Float32List interleaved() {
    final out = Float32List(vertexCount * 26);
    for (var v = 0; v < vertexCount; v++) {
      final o = v * 26;
      out[o] = _p[v * 3];
      out[o + 1] = _p[v * 3 + 1];
      out[o + 2] = _p[v * 3 + 2];
      out[o + 3] = _n[v * 3];
      out[o + 4] = _n[v * 3 + 1];
      out[o + 5] = _n[v * 3 + 2];
      // uv y uv1 en 0.
      out[o + 10] = _c[v * 3];
      out[o + 11] = _c[v * 3 + 1];
      out[o + 12] = _c[v * 3 + 2];
      out[o + 13] = 1;
      out[o + 14] = 1; // tangente cualquiera (sin mapas de normales)
      out[o + 17] = 1;
      out[o + 18] = _j[v].toDouble();
      out[o + 22] = 1; // un solo peso
    }
    return out;
  }

  /// Índices 0..n−1 (cada triángulo tiene sus vértices: facetado).
  TypedData indices() => vertexCount < 65536
      ? Uint16List.fromList(List.generate(vertexCount, (i) => i))
      : Uint32List.fromList(List.generate(vertexCount, (i) => i));

  /// Articulación de cada vértice (para los tests).
  List<int> get jointOfVertex => _j;
  List<double> get positions => _p;
}

/// La malla de una criatura, armada desde su genoma y la pose de reposo de
/// su cuerpo (`criaturas.md` §4.6). Sin motor gráfico: corre en un
/// isolate y se prueba con `flutter test`.
class CreatureMesh {
  CreatureMesh(this.genome, {this.reduced = false})
    : body = CreatureBody(genome, reduced: reduced) {
    // Los de pezuña, un lado más (y par): la grupa redonda (§6).
    _sides = reduced ? 6 : (body.hoofed ? 16 : 14);
    _build();
  }

  final CreatureGenome genome;
  final bool reduced;

  /// El cuerpo en reposo (en el origen, mirando a +Z): de él salen los
  /// marcos de reposo (las matrices de bind).
  final CreatureBody body;

  final SkinnedArrays main = SkinnedArrays();

  /// Partes que brillan (faroles de las colas, marcas, ojos).
  final SkinnedArrays glow = SkinnedArrays();

  late final int _sides;

  /// Marcos de reposo (12 floats por articulación).
  Float64List get restFrames => body.frames;

  // ── Colores ─────────────────────────────────────────────────────────

  Vector3 _col(int hex) => _tint(
    Vector3(
      ((hex >> 16) & 255) / 255,
      ((hex >> 8) & 255) / 255,
      (hex & 255) / 255,
    ),
  );

  Vector3 _tint(Vector3 c) {
    // Rotación de tono alrededor del eje gris (como las aves).
    final a = genome.hueShift * 2 * math.pi;
    final k = Vector3.all(1 / math.sqrt(3));
    final cos = math.cos(a), sin = math.sin(a);
    final out = c * cos + k.cross(c) * sin + k * (k.dot(c) * (1 - cos));
    return Vector3(
      out.x.clamp(0.0, 1.0),
      out.y.clamp(0.0, 1.0),
      out.z.clamp(0.0, 1.0),
    );
  }

  late final Vector3 _base = _col(genome.palette.base);
  late final Vector3 _belly = _col(genome.palette.belly);
  late final Vector3 _marks = _col(genome.palette.marks);
  late final Vector3 _eye = _col(genome.palette.eye);
  late final Vector3 _glowCol = _col(
    genome.palette.glow ?? genome.palette.marks,
  );

  // ── Armado ──────────────────────────────────────────────────────────

  Vector3 _framePos(int j) {
    final f = restFrames;
    return Vector3(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
  }

  /// Punto local (x, y, z) del marco [j] a coordenadas de reposo.
  Vector3 _local(int j, double x, double y, double z) {
    final f = restFrames;
    final o = j * 12;
    return Vector3(
      f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z,
      f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z,
      f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z,
    );
  }

  /// Cómo va cubierta (§4.6): pelaje por capas, escamas, caparazón u
  /// hojas. Sale del plano y la familia (no hace falta un dato nuevo).
  _Cover get _cover {
    final sp = genome.species;
    return switch (sp.plan) {
      BodyPlan.fish || BodyPlan.serpent || BodyPlan.manta => _Cover.scales,
      BodyPlan.quadruped when sp.family == CreatureFamilyId.reef =>
        _Cover.shell,
      // Caparazón (§16.3): tortugas, escarabajos, armadillos, kappas.
      _ when sp.shell => _Cover.shell,
      _ when sp.foot == FootStyle.talon => _Cover.feathers,
      BodyPlan.biped => _Cover.leaves,
      _ => _Cover.fur,
    };
  }

  static Vector3 _mixC(Vector3 a, Vector3 b, double t) => a + (b - a) * t;
  static final Vector3 _white = Vector3(1, 0.98, 0.94);
  static final Vector3 _dark = Vector3(0.07, 0.06, 0.06);

  void _build() {
    final joints = body.joints;
    final n = body.spine.count;
    final sp = genome.species;
    final headJ = joints.indexWhere((j) => j.kind == JointKind.head);
    final flat = sp.plan == BodyPlan.manta ? 0.45 : 0.9;

    // Columna: un anillo por eslabón y otro abombado entre cada par, así
    // el lomo se ve redondo (no un prisma) y la piel lleva degradé por
    // vértice.
    final rings = <_Ring>[];
    for (var i = 0; i < n; i++) {
      final ring = _bodyRing(i, body.spine.radii[i], flat, i / (n - 1));
      if (rings.isNotEmpty && body.hoofed) {
        // Los de pezuña: dos anillos intermedios con la silueta en su
        // lugar (vientre que sube a la ingle, pecho que baja entre las
        // manos, §6), no el promedio de los vecinos.
        for (final f in const [1 / 3, 2 / 3]) {
          rings.add(_profiledMid(i - 1, i, f, flat, n));
        }
      } else if (rings.isNotEmpty) {
        rings.add(_midRing(rings.last, ring, (i - 0.5) / (n - 1)));
      }
      rings.add(ring);
    }
    for (var k = 0; k + 1 < rings.length; k++) {
      _skinTube(rings[k], rings[k + 1]);
    }
    _cap(rings.last.pts, n - 1, _framePos(n - 1), back: true);
    // El cuello cerrado: la cabeza nunca deja ver un hueco.
    _cap(rings.first.pts, 0, _framePos(0), color: rings.first.cols.first);

    if (!reduced) {
      switch (_cover) {
        // Pelo corto en todas (`fauna_por_planeta.md` §6, F3b): la
        // silueta limpia y facetada se lee mejor que las lascas en púas.
        case _Cover.fur:
          break;
        // Plumas: el cuerpo liso, las alas plegadas encima.
        case _Cover.feathers:
          _foldedWings(n);
        case _Cover.leaves:
          _furOn(rings, length: 0.75, tip: _marks);
        case _Cover.scales:
          _scalesOn(rings);
        case _Cover.shell:
          _shell();
      }
    } else if (_cover == _Cover.shell) {
      _shell();
    }

    _head(headJ);
    _tails(joints, n);
    _legs(joints);
    // Silueta de la fase 10 (§16.3).
    if (sp.horns != HornStyle.none) _horns(headJ);
    if (sp.mane == ManeStyle.mane) {
      // Cresta continua en todo cuadrúpedo (F3b): las lascas de la crin
      // vieja se leían como púas (`fauna_por_planeta.md` §6).
      sp.plan == BodyPlan.quadruped ? _crestMane(rings) : _mane(rings);
    }
    if (sp.mane == ManeStyle.spikes) _spikes(rings);
    if (sp.wings && sp.plan != BodyPlan.manta) _featherWings(joints);
    if (sp.glidePart == GlidePart.membrane) _membrane(joints);
    if (sp.glidePart == GlidePart.ribSail) _ribSail(joints);

    // Alas de manta: una hoja de la columna a cada articulación del ala,
    // con degradé (el centro como el lomo, la punta hacia las marcas).
    if (sp.plan == BodyPlan.manta) {
      for (final side in [-1, 1]) {
        final ids = [
          for (var k = 0; k < joints.length; k++)
            if (joints[k].kind == JointKind.wing && joints[k].side == side) k,
        ];
        final front = _framePos(0), mid = _framePos(1), back = _framePos(2);
        var prevInner = mid, prevJ = 1;
        for (var k = 0; k < ids.length; k++) {
          final p = _framePos(ids[k]);
          final t0 = k / ids.length, t1 = (k + 1) / ids.length;
          final c0 = _mixC(_base, _marks, t0 * 0.5);
          final c1 = _mixC(_base, _marks, t1 * 0.5);
          final u0 = _mixC(_belly, _base, t0 * 0.3);
          final u1 = _mixC(_belly, _base, t1 * 0.3);
          main.tri(front, prevInner, p, c0, c0, c1, 0, prevJ, ids[k]);
          main.tri(front, p, prevInner, u0, u1, u0, 0, ids[k], prevJ);
          main.tri(prevInner, back, p, c0, c0, c1, prevJ, 2, ids[k]);
          main.tri(prevInner, p, back, u0, u1, u0, prevJ, ids[k], 2);
          prevInner = p;
          prevJ = ids[k];
        }
      }
    }

    // Aletas (peces y guardián): velas sobre el lomo con pliegue central.
    if (sp.finCount > 0) {
      // En mantas y serpientes el lomo es ancho: la vela, más baja y del
      // color del cuerpo hacia las marcas (antes eran velas negras
      // enormes, `fauna_por_planeta.md` §6).
      final broad = sp.plan == BodyPlan.manta || sp.plan == BodyPlan.serpent;
      final tall = broad ? 1.0 : 2.4;
      final finC = broad ? _mixC(_mixC(_base, _marks, 0.3), _white, 0.2) : _marks;
      final tipC = _mixC(finC, _white, 0.25);
      for (var f = 0; f < sp.finCount; f++) {
        final i = sp.plan == BodyPlan.fish
            ? (f == 0 ? n ~/ 2 : n - 1)
            : 1 + (f * (n - 2) ~/ sp.finCount);
        final i1 = math.min(n - 1, i + 1);
        final r = body.spine.radii[i];
        final a = _local(i, 0, r * 0.8, r * 0.6);
        final b = _local(i, 0, r * 0.8, -r * 1.2);
        final c = _local(i1, 0, r * tall, -r * 0.4);
        final m = (a + b) * 0.5 + _local(i, r * 0.05, 0, 0) - _framePos(i);
        main.tri(a, m, c, finC, finC * 0.85, tipC, i, i, i1);
        main.tri(a, c, m, finC * 0.8, tipC * 0.8, finC * 0.7, i, i1, i);
        main.tri(m, b, c, finC * 0.85, finC, tipC, i, i, i1);
        main.tri(m, c, b, finC * 0.7, tipC * 0.8, finC * 0.8, i, i1, i);
      }
      if (sp.plan == BodyPlan.fish) {
        // Cola de pez: dos lóbulos.
        final last = n - 1;
        final r = body.spine.radii[last] * 3;
        final root = _local(last, 0, 0, 0);
        final up = _local(last, 0, r, -r * 1.2);
        final mid = _local(last, 0, 0, -r * 0.7);
        final down = _local(last, 0, -r, -r * 1.2);
        main.tri2(root, up, mid, _marks, last, last, last);
        main.tri2(root, mid, down, _marks * 0.9, last, last, last);
      }
    }
  }

  // ── Cuernos, melena, púas y alas (§16.3) ───────────────────────────

  /// Un tubo fino de [pts] con radios [radii] pegado a [j] (cuernos,
  /// astas): se afina hasta la punta.
  void _thinTube(
    List<Vector3> pts,
    List<double> radii,
    int j,
    Vector3 col,
    Vector3 tipCol,
  ) {
    final sides = reduced ? 3 : 5;
    final rings = <List<Vector3>>[];
    for (var q = 0; q < pts.length; q++) {
      final along = q + 1 < pts.length
          ? pts[q + 1] - pts[q]
          : pts[q] - pts[q - 1];
      along.normalize();
      var ref = Vector3(0, 1, 0);
      if (along.dot(ref).abs() > 0.9) ref = Vector3(1, 0, 0);
      final u = along.cross(ref)..normalize();
      final v = u.cross(along)..normalize();
      rings.add([
        for (var k = 0; k < sides; k++)
          pts[q] +
              u * (math.cos(k / sides * 2 * math.pi) * radii[q]) +
              v * (math.sin(k / sides * 2 * math.pi) * radii[q]),
      ]);
    }
    for (var q = 0; q + 1 < rings.length; q++) {
      final mid = (pts[q] + pts[q + 1]) * 0.5;
      final t0 = q / (rings.length - 1), t1 = (q + 1) / (rings.length - 1);
      final c0 = _mixC(col, tipCol, t0), c1 = _mixC(col, tipCol, t1);
      for (var k = 0; k < sides; k++) {
        final k1 = (k + 1) % sides;
        final a = rings[q][k], b = rings[q][k1];
        final c = rings[q + 1][k], d = rings[q + 1][k1];
        final out = (a + d) * 0.5 - mid;
        _triFacing(a, c, b, c0, c1, c0, j, out);
        _triFacing(b, c, d, c0, c1, c1, j, out);
      }
    }
    final tip =
        pts.last +
        (pts.last - pts[pts.length - 2]).normalized() * radii.last * 2;
    for (var k = 0; k < sides; k++) {
      final a = rings.last[k], b = rings.last[(k + 1) % sides];
      _triFacing(a, b, tip, tipCol, tipCol, tipCol, j, tip - pts.last);
    }
  }

  /// Cuernos en la cabeza: botones, curvos (carnero), rectos (antílope)
  /// o astas ramificadas (ciervo).
  void _horns(int j) {
    final sp = genome.species;
    final r = body.headRadius;
    final ivory = _mixC(_white, _base, 0.25);
    final dark = _mixC(_base, _dark, 0.45);
    for (final side in [-1.0, 1.0]) {
      Vector3 p(double x, double y, double z) => _local(j, side * x, y, z);
      switch (sp.horns) {
        case HornStyle.none:
          break;
        case HornStyle.nubs:
          _thinTube(
            [p(r * 0.4, r * 0.7, r * 0.15), p(r * 0.48, r * 1.15, r * 0.0)],
            [r * 0.16, r * 0.07],
            j,
            dark,
            ivory,
          );
        // Los pesados de pezuña (toro): cuernos que salen de lado y se
        // curvan arriba y adelante (`fauna_por_planeta.md` §6).
        case HornStyle.curved when body.hoofed && _heavy > 0.3:
          final steps = reduced ? 3 : 6;
          _thinTube(
            [
              for (var q = 0; q <= steps; q++)
                () {
                  final t = q / steps;
                  return p(
                    r * (0.5 + 0.95 * t),
                    r * (0.55 + 0.6 * t * t),
                    r * (0.1 + 0.4 * t * t),
                  );
                }(),
            ],
            [for (var q = 0; q <= steps; q++) r * (0.2 - 0.16 * q / steps)],
            j,
            ivory,
            dark,
          );
        case HornStyle.curved:
          // Espiral de carnero: atrás, abajo y adelante.
          final pts = <Vector3>[], radii = <double>[];
          final steps = reduced ? 3 : 6;
          for (var q = 0; q <= steps; q++) {
            final t = q / steps;
            final a = t * math.pi * 1.25;
            pts.add(
              p(
                r * (0.45 + 0.45 * t),
                r * (0.7 + 0.55 * math.sin(a)),
                r * (0.1 - 0.75 * math.sin(a * 0.8) + 0.3 * t),
              ),
            );
            radii.add(r * (0.24 - 0.17 * t));
          }
          _thinTube(pts, radii, j, ivory, dark);
        case HornStyle.straight:
          _thinTube(
            [
              p(r * 0.32, r * 0.7, r * 0.1),
              p(r * 0.42, r * 1.6, -r * 0.45),
              p(r * 0.5, r * 2.5, -r * 1.0),
            ],
            [r * 0.13, r * 0.08, r * 0.03],
            j,
            dark,
            ivory,
          );
        case HornStyle.antlers:
          final antler = _mixC(_base, _white, 0.35);
          final beam = [
            p(r * 0.35, r * 0.75, r * 0.05),
            p(r * 0.75, r * 1.5, -r * 0.3),
            p(r * 1.05, r * 2.3, -r * 0.55),
            p(r * 1.1, r * 3.0, -r * 0.4),
          ];
          _thinTube(
            beam,
            [r * 0.12, r * 0.09, r * 0.07, r * 0.04],
            j,
            antler * 0.8,
            antler,
          );
          if (!reduced) {
            // Puntas hacia adelante y arriba.
            for (var t = 0; t < 3; t++) {
              final b = beam[t + 1];
              _thinTube(
                [
                  b,
                  b +
                      _local(j, side * r * 0.1, r * 0.55, r * 0.45) -
                      _framePos(j),
                ],
                [r * 0.06, r * 0.03],
                j,
                antler * 0.9,
                antler,
              );
            }
          }
      }
    }
  }

  /// Melena: mechones largos alrededor del cuello y el pecho, hacia atrás.
  void _mane(List<_Ring> rings) {
    final take = math.min(rings.length, reduced ? 2 : 3);
    final col = _mixC(_marks, _base, 0.45);
    final tip = _mixC(col, _white, 0.2);
    for (var q = 0; q < take; q++) {
      final ring = rings[q];
      final back =
          (_framePos(math.min(ring.joint + 1, body.spine.count - 1)) -
          ring.center);
      if (back.length2 < 1e-12) continue;
      back.normalize();
      final step = reduced ? 2 : 1;
      for (var k = 0; k < ring.pts.length; k += step) {
        if (ring.ups[k] < -0.35) continue; // no por debajo del cuello
        final a = ring.pts[k], b = ring.pts[(k + 1) % ring.pts.length];
        final out = ((a + b) * 0.5 - ring.center)..normalize();
        final len = ring.radius * (1.1 - 0.25 * q);
        final c = (a + b) * 0.5 + out * len * 0.7 + back * len * 0.8;
        _triFacing(a, b, c, col, col, tip, ring.joint, out);
        main.tri(
          a,
          c,
          b,
          col * 0.8,
          tip * 0.8,
          col * 0.8,
          ring.joint,
          ring.joint,
          ring.joint,
        );
      }
    }
  }

  /// Crin de los de pezuña (`fauna_por_planeta.md` §6): una cresta
  /// continua y facetada sobre el cuello, de la nuca a la cruz, que cae
  /// un poco hacia atrás. Sin púas.
  void _crestMane(List<_Ring> rings) {
    final shoulder = body.legAnchors.isEmpty ? 1.0 : body.legAnchors.first;
    final col = _mixC(_marks, _base, 0.35);
    final tip = _mixC(col, _dark, 0.25);
    final tops = <(Vector3, Vector3, int, double)>[];
    for (final ring in rings) {
      if (ring.joint > shoulder + 0.5) break;
      var best = 0;
      for (var k = 1; k < ring.pts.length; k++) {
        if (ring.ups[k] > ring.ups[best]) best = k;
      }
      final p = ring.pts[best];
      final out = (p - ring.center)..normalize();
      tops.add((p, out, ring.joint, ring.radius));
    }
    for (var q = 0; q + 1 < tops.length; q++) {
      final (a, oa, ja, ra) = tops[q];
      final (b, ob, _, rb) = tops[q + 1];
      // Alta en la nuca, se afina hacia la cruz.
      final f = q / math.max(1, tops.length - 1);
      final f1 = (q + 1) / math.max(1, tops.length - 1);
      final ha = ra * (0.55 - 0.25 * f), hb = rb * (0.55 - 0.25 * f1);
      final back = (b - a)..normalize();
      final ea = a + oa * ha + back * ha * 0.35;
      final eb = b + ob * hb + back * hb * 0.35;
      final side = oa.cross(back)..normalize();
      for (final s in [1.0, -1.0]) {
        _triFacing(a, b, eb, col, col, tip, ja, side * s);
        _triFacing(a, eb, ea, col, tip, tip, ja, side * s);
      }
    }
  }

  /// Púas en el lomo: conos hacia arriba y atrás.
  void _spikes(List<_Ring> rings) {
    final col = _mixC(_base, _dark, 0.3);
    final tip = _mixC(_white, _base, 0.2);
    for (var q = 1; q < rings.length - 1; q += reduced ? 3 : 1) {
      final ring = rings[q];
      final back =
          (_framePos(math.min(ring.joint + 1, body.spine.count - 1)) -
          ring.center);
      if (back.length2 < 1e-12) continue;
      back.normalize();
      for (var k = 0; k < ring.pts.length; k += 2) {
        if (ring.ups[k] < 0.25) continue;
        final base = ring.pts[k];
        final out = (base - ring.center)..normalize();
        final len = ring.radius * 0.9;
        final w = ring.radius * 0.12;
        final side = out.cross(back)..normalize();
        final peak = base + out * len + back * len * 0.5;
        final a = base + side * w,
            b = base - side * w,
            c = base + back * w * 1.5;
        _triFacing(a, b, peak, col, col, tip, ring.joint, out - back);
        _triFacing(b, c, peak, col, col, tip, ring.joint, out + side);
        _triFacing(c, a, peak, col, col, tip, ring.joint, out - side);
      }
    }
  }

  /// Alas de plumas: un panel de la raíz al codo y plumas largas del codo a
  /// la punta (las dos caras), pegados a las articulaciones del ala.
  /// Alas de volador (`criaturas.md` §17.13.1, portadas de 61528a68):
  /// coberteras en el brazo, secundarias a lo largo del antebrazo y
  /// primarias en abanico desde la muñeca, por las dos caras
  /// ([CreatureBody.wingLayout]). Del color del cuerpo hacia el de las
  /// marcas, las puntas con las marcas y las plumas largas alternando el
  /// tono: plegadas se distinguen del cuerpo.
  void _flierWings(List<JointDef> joints) {
    final covert = _mixC(_base, _marks, 0.45);
    final second = _mixC(_base, _marks, 0.6);
    final primary = _mixC(_base, _marks, 0.8);
    final tipC = _mixC(_marks, _white, 0.1);
    final layout = CreatureBody.wingLayout(body.wingSpan, reduced: reduced);
    for (final side in [-1, 1]) {
      final ids = [
        for (var k = 0; k < joints.length; k++)
          if (joints[k].kind == JointKind.wing && joints[k].side == side) k,
      ];
      if (ids.length < 3) continue;
      Vector3 at((int, double, double) v) =>
          _local(ids[v.$1], v.$3 * side, 0, v.$2);
      for (final t in layout) {
        final alt = t.feather.isEven ? 1.0 : 0.88;
        final col = switch (t.shade) {
          0 => covert,
          1 => second * alt,
          _ => _mixC(primary, tipC, 0.35 + 0.4 * (t.feather % 3) / 2) * alt,
        };
        main.tri2(
          at(t.v[0]),
          at(t.v[1]),
          at(t.v[2]),
          col,
          ids[t.v[0].$1],
          ids[t.v[1].$1],
          ids[t.v[2].$1],
        );
      }
    }
  }

  /// Membrana de planeo (`criaturas.md` §20.4): piel del flanco a la
  /// mitad de la caña de la pata delantera y de la trasera, por las dos
  /// caras. Cada borde va pegado a su hueso, así que sigue a las patas
  /// (abiertas planeando, recogidas o caminando) sin despegarse. De su
  /// color, hacia el vientre.
  void _membrane(List<JointDef> joints) {
    final n = body.spine.count;
    final anchors = body.legAnchors;
    if (body.feet.length < 4 || anchors.length < 4) return;
    final skin = _mixC(_base, _belly, 0.35);
    final edge = _mixC(_base, _marks, 0.25);
    for (final side in [-1, 1]) {
      Vector3 legPoint(int l, double t) {
        final thigh = joints.indexWhere(
          (j) => j.kind == JointKind.thigh && j.chain == l,
        );
        final knee = _framePos(thigh + 1);
        return knee + (body.feet[l].planted - knee) * t;
      }

      // Las patas: 0 y 1 delanteras, 2 y 3 traseras; par a la derecha.
      final fl = side < 0 ? 0 : 1, hl = side < 0 ? 2 : 3;
      int shinOf(int l) =>
          joints.indexWhere((j) => j.kind == JointKind.thigh && j.chain == l) +
          1;
      final f = legPoint(fl, 0.55), h = legPoint(hl, 0.45);
      final jf = shinOf(fl), jh = shinOf(hl);
      final i0 = anchors.first.ceil().clamp(0, n - 1);
      final i1 = math.max(i0, anchors.last.floor().clamp(0, n - 1));
      final inner = <(Vector3, int)>[
        for (var i = i0; i <= i1; i++)
          () {
            final r = body.spine.radii[i];
            return (_local(i, side * r * 0.9, -r * 0.2, 0), i);
          }(),
      ];
      final mid = inner.length ~/ 2;
      for (var k = 0; k < inner.length - 1; k++) {
        final (a, ja) = inner[k];
        final (b, jb) = inner[k + 1];
        if (k < mid) {
          main.tri2(f, a, b, skin, jf, ja, jb);
        } else {
          main.tri2(h, a, b, skin, jh, ja, jb);
        }
      }
      final (m, jm) = inner[mid];
      main.tri2(f, m, h, edge, jf, jm, jh);
    }
  }

  /// Vela de costillas (§20.4): un abanico de piel en cada costado con 5
  /// costillas largas, pegado a su articulación de vela. Plegada, la
  /// articulación lo cierra en una franja de color en el flanco.
  void _ribSail(List<JointDef> joints) {
    final len = body.sailLength;
    final skin = _mixC(_base, _marks, 0.55);
    final skin2 = skin * 0.9;
    final rib = _mixC(_base, _dark, 0.45);
    for (final side in [-1, 1]) {
      final id = joints.indexWhere(
        (j) => j.kind == JointKind.sail && j.side == side,
      );
      if (id < 0) continue;
      const ribs = 5;
      Vector3 tip(int k, [double dx = 0, double lift = 0]) {
        final a = -0.95 + 1.9 * k / (ribs - 1);
        final l = len * (1 - 0.25 * (a.abs() / 0.95));
        return _local(id, (math.sin(a) * l + dx) * side, lift, math.cos(a) * l);
      }

      final o = _local(id, 0, 0, 0);
      for (var k = 0; k < ribs - 1; k++) {
        main.tri2(o, tip(k), tip(k + 1), k.isEven ? skin : skin2, id, id, id);
      }
      // Las costillas, un poco por encima de la piel.
      final w = len * 0.025;
      for (var k = 0; k < ribs; k++) {
        main.tri2(
          _local(id, -w * side, w * 0.4, 0),
          tip(k, -w * 0.4, w * 0.4),
          _local(id, w * side, w * 0.4, 0),
          rib,
          id,
          id,
          id,
        );
      }
    }
  }

  void _featherWings(List<JointDef> joints) {
    if (body.genome.species.fliesMounted) return _flierWings(joints);
    final feather = _mixC(_base, _white, 0.35);
    final tipC = _mixC(_marks, _white, 0.15);
    final span = body.wingSpan;
    for (final side in [-1, 1]) {
      final ids = [
        for (var k = 0; k < joints.length; k++)
          if (joints[k].kind == JointKind.wing && joints[k].side == side) k,
      ];
      if (ids.length < 2) continue;
      final root = ids[0], elbow = ids[1];
      // En el marco del ala: z a lo largo, x hacia el borde de atrás (con
      // el lado, para que las dos alas queden iguales).
      Vector3 at(int j, double z, double x) => _local(j, x * side, 0, z);
      final chord = span * 0.42;
      final p0 = at(root, 0, 0), p1 = at(elbow, 0, 0);
      final q0 = at(root, span * 0.05, chord * 0.7);
      final q1 = at(elbow, 0, chord);
      main.tri2(p0, p1, q1, feather, root, elbow, elbow);
      main.tri2(p0, q1, q0, feather * 0.95, root, elbow, root);
      // Plumas primarias: del codo hacia la punta, anchas y solapadas para
      // que el ala se lea llena en la silueta (§6), no como varillas.
      final count = reduced ? 3 : 5;
      for (var f = 0; f < count; f++) {
        final t = f / (count - 1);
        final w = 1.4 / count;
        final len = span * (0.6 - 0.22 * t);
        final baseZ = span * 0.02;
        final b0 = at(elbow, baseZ, chord * t * (1 - w));
        final b1 = at(elbow, baseZ, chord * (t * (1 - w) + w));
        final t0 = at(elbow, len, chord * (t * 1.1));
        final t1 = at(elbow, len * 0.92, chord * (t * 1.1 + w * 1.1));
        final c = _mixC(feather, tipC, 0.4 + 0.6 * t);
        main.tri2(b0, t0, b1, c, elbow, elbow, elbow);
        main.tri2(b1, t0, t1, c * 0.96, elbow, elbow, elbow);
      }
    }
  }

  // ── Columna ─────────────────────────────────────────────────────────

  _Ring _bodyRing(int i, double r, double flat, double s) {
    final pts = <Vector3>[], cols = <Vector3>[], ups = <double>[];
    for (var k = 0; k < _sides; k++) {
      final a = k / _sides * 2 * math.pi;
      final up = math.cos(a);
      // Vientre un poco más chato y una cresta suave en el lomo.
      var y =
          up * r * flat * (up < 0 ? 0.9 : 1.0) +
          r * 0.07 * math.pow(math.max(0.0, up), 6).toDouble();
      var x = math.sin(a) * r;
      if (body.hoofed) {
        final (sx, dy) = _ungulate(s, up, r, _heavy, _hump);
        x *= sx;
        y = y * 1.1 + dy;
      }
      // Lana: un volumen redondo sobre torso y cuello (§6), con pezuña o
      // no (las del frío por planeta).
      if (_wool) {
        final k = _woolPuff(s);
        x *= k;
        y *= k;
      }
      pts.add(_local(i, x, y, 0));
      cols.add(_skinV(s, up, a));
      ups.add(up);
    }
    return _Ring(pts, cols, ups, i, _framePos(i), r);
  }

  /// Silueta de animal de pezuña (`fauna_por_planeta.md` §6) a lo largo
  /// del lomo ([s] 0 cabeza → 1 cola): cuello que sale alto del pecho,
  /// pecho hondo y angosto con quilla, cruz, vientre recogido al flanco y
  /// grupa. Devuelve el ancho relativo y cuánto correr el punto en
  /// altura (u), según si es lomo ([up] > 0) o vientre.
  late final double _heavy = BodyFit.heaviness(genome.species);

  /// Giba y papada (0–1): la de la especie o la de su pesadez.
  late final double _hump = genome.species.hump ?? _heavy;

  late final bool _wool =
      genome.species.plan == BodyPlan.quadruped &&
      genome.species.coat == CoatStyle.wool;

  /// Cuánto se infla la lana a lo largo del lomo: nada en la cabeza, todo
  /// del cuello a la grupa.
  static double _woolPuff(double s) =>
      1 + 0.35 * ((s - 0.05) / 0.15).clamp(0.0, 1.0);

  static (double, double) _ungulate(
    double s,
    double up,
    double r,
    double heavy,
    double hump,
  ) {
    double bump(double c, double w) {
      final t = (s - c) / w;
      return math.exp(-t * t);
    }

    final top = math.max(0.0, up), low = math.max(0.0, -up);
    final neck = bump(0.16, 0.12);
    final chest = bump(0.4, 0.12);
    final flank = bump(0.72, 0.12);
    final rump = bump(0.9, 0.1);
    // El cuello es fino: el ancho y el alto se achican.
    // El pesado tiene cuello grueso: la papada es volumen, no lámina.
    final thin = 1 - 0.4 * neck * (1 - 0.8 * heavy);
    // El pesado, pecho ancho; el liviano, angosto.
    final width = (1 - (0.25 - 0.4 * heavy) * chest + 0.05 * rump) * thin;
    final dy = r *
        (top *
                ((0.12 + 0.22 * hump) * bump(0.36, 0.16) +
                    0.07 * rump -
                    0.4 * neck) +
            // Papada del pesado: cuelga bajo el cuello y el pecho.
            low *
                (0.4 * neck * (1 - hump) -
                    0.35 * chest -
                    0.22 * hump * bump(0.28, 0.16) +
                    0.4 * flank));
    return (width, dy);
  }

  /// Anillo entre dos: el promedio, un poco hacia afuera (redondea).
  /// Anillo de pezuña entre los eslabones [i] y [k], a la fracción [f]:
  /// la silueta (`_ungulate`) evaluada ahí, con el radio interpolado.
  _Ring _profiledMid(int i, int k, double f, double flat, int n) {
    final radii = body.spine.radii;
    final r = radii[i] + (radii[k] - radii[i]) * f;
    final s = (i + f) / (n - 1);
    final a = _bodyRing(i, r, flat, s), b = _bodyRing(k, r, flat, s);
    final pts = <Vector3>[
      for (var q = 0; q < a.pts.length; q++)
        a.pts[q] * (1 - f) + b.pts[q] * f,
    ];
    final c = a.center * (1 - f) + b.center * f;
    return _Ring(pts, a.cols, a.ups, f < 0.5 ? i : k, c, r);
  }

  _Ring _midRing(_Ring a, _Ring b, double s) {
    final c = (a.center + b.center) * 0.5;
    final pts = <Vector3>[], cols = <Vector3>[];
    for (var k = 0; k < a.pts.length; k++) {
      final p = (a.pts[k] + b.pts[k]) * 0.5;
      pts.add(c + (p - c) * 1.05);
      cols.add(_skinV(s, a.ups[k], k / a.pts.length * 2 * math.pi));
    }
    return _Ring(pts, cols, a.ups, a.joint, c, (a.radius + b.radius) * 0.525);
  }

  void _skinTube(_Ring a, _Ring b) {
    final na = a.pts.length;
    for (var k = 0; k < na; k++) {
      final k1 = (k + 1) % na;
      main.tri(
        a.pts[k],
        a.pts[k1],
        b.pts[k],
        a.cols[k],
        a.cols[k1],
        b.cols[k],
        a.joint,
        a.joint,
        b.joint,
      );
      main.tri(
        a.pts[k1],
        b.pts[k1],
        b.pts[k],
        a.cols[k1],
        b.cols[k1],
        b.cols[k],
        a.joint,
        b.joint,
        b.joint,
      );
    }
  }

  /// Color de piel por vértice: degradé suave lomo → flancos → vientre,
  /// el lomo un poco más oscuro y el patrón de la especie (§2.3).
  Vector3 _skinV(double s, double up, double around) {
    if (body.threeBone) return _zoneV(s, up, around);
    final belly = ((0.25 - up) / 0.7).clamp(0.0, 1.0);
    final soft = belly * belly * (3 - 2 * belly);
    var c = _mixC(_base, _belly, soft);
    c = c * (1 - 0.12 * math.pow(math.max(0.0, up), 3).toDouble());
    // La cara y el pecho, un poco más claros.
    if (s < 0.2) c = _mixC(c, _belly, (0.2 - s) * 0.6);
    if (_marked(s, up, around)) c = _mixC(c, _marks, 0.9);
    return c;
  }

  /// Color por zonas de los de pezuña, en tonos planos (estilo low-poly,
  /// `fauna_por_planeta.md` §6): lomo un poco más oscuro, flancos del
  /// color base, vientre y garganta claros. Sin degradés: cada zona es un
  /// tono, y el borde cae entre facetas.
  Vector3 _zoneV(double s, double up, double around) {
    // La lana es de un tono (el claro); la cara, oscura.
    if (_wool) return s < 0.06 ? _marks : _mixC(_base, _belly, 0.3);
    // Faisán (ave sin cresta): la cabeza y el cuello oscuros.
    if (body.taloned && !genome.species.comb && s < 0.16) return _marks;
    // Jabalí: la línea del lomo oscura (en vez de crin de láminas).
    if (genome.species.tusks && up > 0.8 && s > 0.1) return _mixC(_base, _dark, 0.5);
    Vector3 c;
    if (up < -0.35 || (s < 0.3 && up < 0.05)) {
      c = _belly;
    } else if (up > 0.7) {
      c = _base * 0.86;
    } else {
      c = _base;
    }
    if (_marked(s, up, around)) c = _mixC(c, _marks, 0.9);
    return c;
  }

  /// Si en ese punto cae la marca de la especie.
  bool _marked(double s, double up, double around) {
    final ph = genome.patternPhase;
    return switch (genome.species.pattern) {
      SkinPattern.gradient => false,
      SkinPattern.stripes => up > -0.2 && ((s * 9 + ph) % 1) < 0.35,
      SkinPattern.spots =>
        up > 0 &&
            math.sin(s * 23 + ph * 6) * math.sin(around * 3 + ph * 4) > 0.55,
      SkinPattern.rings => ((s * 5 + ph) % 1) < 0.22 && s > 0.6,
      // Marcas rojas de santuario: en la cara y en los hombros.
      SkinPattern.shrineMarks =>
        up > 0.3 && (s < 0.12 || (s > 0.3 && s < 0.38)),
      // Bandas en zigzag (motivo del arrecife).
      SkinPattern.zigzagBands =>
        up > 0.1 && (((s * 6 + (around.abs() * 0.3)) + ph) % 1) < 0.25,
    };
  }

  /// Un triángulo con la cara hacia [out] (una dirección).
  void _triFacing(
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 ca,
    Vector3 cb,
    Vector3 cc,
    int j,
    Vector3 out, {
    SkinnedArrays? into,
  }) {
    final m = into ?? main;
    final nrm = (b - a).cross(c - a);
    if (nrm.dot(out) >= 0) {
      m.tri(a, b, c, ca, cb, cc, j, j, j);
    } else {
      m.tri(a, c, b, ca, cc, cb, j, j, j);
    }
  }

  // ── Pelaje, escamas y caparazón ─────────────────────────────────────

  /// Mechones en capas: cada anillo (y el abombado entre dos) lleva una
  /// fila, alternada con la de al lado, que se monta sobre la de atrás.
  void _furOn(
    List<_Ring> rings, {
    required double length,
    required Vector3 tip,
  }) {
    for (var q = 1; q < rings.length - 1; q++) {
      final ring = rings[q];
      final toTail = rings[q + 1].center - ring.center;
      if (toTail.length2 < 1e-12) continue;
      toTail.normalize();
      final na = ring.pts.length;
      for (var k = 0; k < na; k++) {
        if ((k + q).isOdd || ring.ups[k] < -0.35) continue;
        final p = ring.pts[k];
        final out = (p - ring.center)..normalize();
        final side = out.cross(toTail);
        if (side.length2 < 1e-12) continue;
        side.normalize();
        final w = ring.radius * 0.32;
        final len = ring.radius * length * (0.8 + 0.4 * ring.ups[k].abs());
        final b0 = p + side * w - out * (w * 0.2);
        final b1 = p - side * w - out * (w * 0.2);
        final t = p + toTail * len + out * (len * 0.4);
        final root = ring.cols[k] * 0.9;
        _triFacing(
          b0,
          b1,
          t,
          root,
          root,
          _mixC(ring.cols[k], tip, 0.6),
          ring.joint,
          out,
        );
      }
    }
  }

  /// Escamas: placas en rombo que se montan (el borde de atrás se alza y
  /// brilla un poco), en filas alternadas.
  void _scalesOn(List<_Ring> rings) {
    for (var q = 1; q < rings.length - 1; q++) {
      final ring = rings[q];
      final toTail = rings[q + 1].center - ring.center;
      if (toTail.length2 < 1e-12) continue;
      toTail.normalize();
      final na = ring.pts.length;
      for (var k = 0; k < na; k++) {
        if ((k + q).isOdd || ring.ups[k] < -0.6) continue;
        final p0 = ring.pts[k];
        final out = (p0 - ring.center)..normalize();
        final side = out.cross(toTail);
        if (side.length2 < 1e-12) continue;
        side.normalize();
        final h = ring.radius * 0.3;
        final p = p0 + out * (h * 0.08);
        final f = p - toTail * h;
        final b = p + toTail * (h * 1.3) + out * (h * 0.3);
        final l = p + side * (h * 0.8), r = p - side * (h * 0.8);
        final c = ring.cols[k];
        final edge = _mixC(c, _white, 0.18);
        _triFacing(f, l, b, c * 0.92, c, edge, ring.joint, out);
        _triFacing(f, b, r, c * 0.92, edge, c, ring.joint, out);
      }
    }
  }

  /// Caparazón de tortuga: un domo de placas sobre el lomo (rígido, en el
  /// eslabón del medio) con el borde oscuro. Su cima queda a la altura
  /// del lomo, donde va sentado el viajero (`MountTuning.saddleHeight`).
  void _shell() {
    final n = body.spine.count;
    final m = n ~/ 2;
    final front = _framePos(math.min(1, n - 1));
    final back = _framePos(math.max(0, n - 2));
    final c = (front + back) * 0.5;
    var rMax = 0.0;
    for (final r in body.spine.radii) {
      rMax = math.max(rMax, r);
    }
    final along = back - front;
    final half = along.length * 0.62 + rMax * 0.3;
    final fwd = along.length2 > 1e-12
        ? (-along).normalized()
        : Vector3(0, 0, 1);
    final side = Vector3(0, 1, 0).cross(fwd)..normalize();
    final up = fwd.cross(side)..normalize();
    final wide = rMax * 1.38;
    final high = body.spine.radii[m] * 1.02 + 0.01;
    final segs = reduced ? 8 : 14, rows = reduced ? 3 : 5;
    final plate = _mixC(_base, _marks, 0.35);
    final seam = _base * 0.55;
    Vector3 at(int s, int r) {
      // r = 0 en la cima, r = rows en el borde (un poco hacia afuera).
      final th = r / rows * (math.pi / 2) * 1.04;
      final ph = s / segs * 2 * math.pi;
      return c +
          fwd * (math.cos(ph) * math.sin(th) * half) +
          side * (math.sin(ph) * math.sin(th) * wide) +
          up * (math.cos(th) * high);
    }

    for (var r = 0; r < rows; r++) {
      for (var s = 0; s < segs; s++) {
        final a = at(s, r), b = at(s + 1, r);
        final d = at(s, r + 1), e = at(s + 1, r + 1);
        final out = ((a + b + d + e) * 0.25 - c)..normalize();
        // Placas: el centro claro y las juntas oscuras; el borde, más.
        final rim = r == rows - 1;
        final face = rim ? _base * 0.7 : plate * (0.92 + 0.08 * ((s + r) % 2));
        final edge = rim ? seam : _mixC(face, seam, 0.5);
        if (r > 0) _triFacing(a, b, e, edge, edge, face, m, out);
        _triFacing(a, e, d, edge, face, face, m, out);
      }
    }
  }

  // ── Elipsoides ──────────────────────────────────────────────────────

  /// Un elipsoide con color por vértice según su dirección. [place] lleva
  /// un punto local a reposo (el marco de la cabeza, o nada).
  void _ellipsoid(
    Vector3 c,
    Vector3 r,
    Vector3 Function(Vector3 d) color,
    int j, {
    Vector3 Function(Vector3 p)? place,
    int segs = 8,
    int rows = 5,
    SkinnedArrays? into,
  }) {
    final to = place ?? (Vector3 p) => p;
    Vector3 dir(int s, int q) {
      final th = q / rows * math.pi;
      final ph = s / segs * 2 * math.pi;
      return Vector3(
        math.sin(th) * math.sin(ph),
        math.cos(th),
        math.sin(th) * math.cos(ph),
      );
    }

    Vector3 pos(Vector3 d) =>
        to(Vector3(c.x + d.x * r.x, c.y + d.y * r.y, c.z + d.z * r.z));
    final center = to(c);
    for (var q = 0; q < rows; q++) {
      for (var s = 0; s < segs; s++) {
        final d00 = dir(s, q), d10 = dir(s + 1, q);
        final d01 = dir(s, q + 1), d11 = dir(s + 1, q + 1);
        final p00 = pos(d00), p10 = pos(d10), p01 = pos(d01), p11 = pos(d11);
        final out = (p00 + p10 + p01 + p11) * 0.25 - center;
        if (q > 0) {
          _triFacing(
            p00,
            p10,
            p11,
            color(d00),
            color(d10),
            color(d11),
            j,
            out,
            into: into,
          );
        }
        if (q < rows - 1) {
          _triFacing(
            p00,
            p11,
            p01,
            color(d00),
            color(d11),
            color(d01),
            j,
            out,
            into: into,
          );
        }
      }
    }
  }

  // ── Cabeza ──────────────────────────────────────────────────────────

  /// Cabeza (§2.2): cráneo redondo, hocico, nariz, boca, ojos con iris,
  /// pupila y brillo, cejas, orejas con volumen y bigotes; en el marco de
  /// la articulación de la cabeza (+Z adelante).
  void _head(int j) {
    final sp = genome.species;
    final r = body.headRadius;
    final s = genome.size;
    Vector3 place(Vector3 p) => _local(j, p.x, p.y, p.z);
    final skullC = Vector3(0, r * 0.08, 0);
    // Herbívoro de pezuña: cráneo más chico y hocico largo, cuadrado y
    // que baja (`fauna_por_planeta.md` §6).
    final graze = body.hoofed;
    final bird = body.taloned;
    final skullR = graze
        ? Vector3(r * 0.74, r * 0.8, r * 0.95)
        : Vector3(r * 0.92, r * 0.86, r * 1.0);
    final shrine = sp.pattern == SkinPattern.shrineMarks;
    _ellipsoid(
      skullC,
      skullR,
      (d) {
        final c = _skinV(0.02, d.y, 0);
        // Marca de santuario: la frente y el entrecejo.
        return shrine && d.y > 0.35 && d.z > 0.2 ? _mixC(c, _marks, 0.9) : c;
      },
      j,
      place: place,
      segs: reduced ? 7 : 12,
      rows: reduced ? 4 : 7,
    );

    // Hocico: anillos que se afinan hasta la nariz.
    final snoutLen = graze
        ? math.max(r * 1.1, sp.snout * s * 0.7)
        : math.max(r * 0.6, sp.snout * s * 0.5);
    final sides = reduced ? 5 : 8;
    double zAt(double t) => graze
        ? r * 0.45 + (r * 0.55 + snoutLen) * t
        : r * 0.7 + (r * 0.3 + snoutLen) * t;
    List<Vector3> ring(double t) {
      // Cuña: nace del ancho del cráneo y se afina hasta el hocico; la
      // frente sigue en línea (§6).
      final w = graze ? r * (0.7 - 0.4 * t) : r * (0.55 - 0.25 * t);
      final h = graze ? r * (0.72 - 0.42 * t) : r * (0.45 - 0.2 * t);
      final y = graze ? -r * (0.05 + 0.4 * t) : -r * (0.05 + 0.12 * t);
      return [
        for (var k = 0; k < sides; k++)
          _local(
            j,
            math.sin(k / sides * 2 * math.pi) * w,
            y + math.cos(k / sides * 2 * math.pi) * h,
            zAt(t),
          ),
      ];
    }

    // El hocico del herbívoro, un tono más oscuro.
    Vector3 snoutCol(int k) {
      final c = _skinV(0.0, math.cos(k / sides * 2 * math.pi), 0);
      return graze ? _mixC(c, _dark, 0.3) : c;
    }
    if (bird) {
      _beak(j, r, place, skullC, skullR);
    } else {
      final steps = reduced ? 1 : 3;
      var prev = ring(0);
      for (var q = 1; q <= steps; q++) {
        final next = ring(q / steps);
        final axis = _local(j, 0, -r * 0.1, zAt((q - 0.5) / steps));
        for (var k = 0; k < sides; k++) {
          final k1 = (k + 1) % sides;
          final out = (prev[k] + prev[k1] + next[k] + next[k1]) * 0.25 - axis;
          _triFacing(
            prev[k],
            prev[k1],
            next[k1],
            snoutCol(k),
            snoutCol(k1),
            snoutCol(k1),
            j,
            out,
          );
          _triFacing(
            prev[k],
            next[k1],
            next[k],
            snoutCol(k),
            snoutCol(k1),
            snoutCol(k),
            j,
            out,
          );
        }
        prev = next;
      }
      final tipZ = zAt(1);
      final tip = _local(j, 0, -r * 0.15, tipZ + r * 0.06);
      final behind = _local(j, 0, -r * 0.15, tipZ - r * 0.2);
      for (var k = 0; k < sides; k++) {
        final k1 = (k + 1) % sides;
        _triFacing(
          prev[k],
          prev[k1],
          tip,
          snoutCol(k),
          snoutCol(k1),
          _belly,
          j,
          (prev[k] + prev[k1] + tip) / 3 - behind,
        );
      }
      if (sp.snoutTip == SnoutTip.disc) {
        // Disco chato del cerdo (§6): un tronco corto y ancho, rosado, con
        // la cara de adelante plana.
        final rr = r * 0.34;
        final y0 = -r * 0.42;
        _frustum(
          _local(j, 0, y0, tipZ - r * 0.1),
          _local(j, 0, y0, tipZ + r * 0.06),
          rr * 0.9,
          rr,
          _mixC(_belly, Vector3(0.9, 0.55, 0.55), 0.4),
          j,
        );
      }
      if (sp.tusks) {
        // Colmillos: salen de la boca y se curvan hacia arriba y atrás.
        final ivory = _mixC(_white, _base, 0.15);
        for (final side in [-1.0, 1.0]) {
          _thinTube(
            [
              _local(j, side * r * 0.3, -r * 0.5, tipZ - r * 0.35),
              _local(j, side * r * 0.42, -r * 0.2, tipZ - r * 0.25),
              _local(j, side * r * 0.45, r * 0.05, tipZ - r * 0.4),
            ],
            [r * 0.07, r * 0.05, r * 0.015],
            j,
            ivory,
            _white,
          );
        }
      }
      // Nariz: una almohadilla oscura con un brillo arriba.
      final noseCol = _mixC(_dark, _base, 0.15);
      if (sp.snoutTip != SnoutTip.disc) {
        _ellipsoid(
          Vector3(0, -r * 0.06, tipZ),
          Vector3(r * 0.17, r * 0.11, r * 0.1),
          (d) => _mixC(noseCol, _white, d.y > 0.6 && d.z > 0.2 ? 0.25 : 0),
          j,
          place: place,
          segs: reduced ? 4 : 6,
          rows: reduced ? 2 : 4,
        );
      }
      if (!reduced) {
        // Boca: una línea oscura a cada lado, de la nariz a la mejilla.
        for (final side in [-1.0, 1.0]) {
          final a = _local(j, side * r * 0.12, -r * 0.3, tipZ - r * 0.05);
          final b = _local(j, side * r * 0.47, -r * 0.33, r * 0.75);
          final c = _local(j, side * r * 0.47, -r * 0.26, r * 0.78);
          _triFacing(
            a,
            b,
            c,
            noseCol,
            noseCol,
            noseCol,
            j,
            _local(j, side, -0.2, 0.3) - _framePos(j),
          );
        }
      }
    }

    // Ojos sobre la superficie del cráneo: párpado, iris con degradé,
    // pupila y un brillo blanco. El iris, la pupila y el brillo van en la
    // articulación del ojo (parpadea y mira, §4.5.3); el párpado y la
    // ceja, en la cabeza.
    for (final side in [-1.0, 1.0]) {
      final spot = CreatureBody.eyeSpot(genome, r, side);
      final er = spot.radius;
      final onSkull = spot.onSkull;
      final nL = spot.normal;
      var ej = body.joints.indexWhere(
        (q) => q.kind == JointKind.eye && q.side == side.toInt(),
      );
      if (ej < 0) ej = j;
      if (reduced) {
        _diamond(place(spot.center + nL * (er * 0.5)), er * 0.7, _eye, ej);
        continue;
      }
      // Cuenca hundida en el cráneo (§4.5.3): un aro oscuro que asoma
      // 0,25 radios, apenas más ancho que el ojo.
      _ellipsoid(
        onSkull - nL * (er * CreatureBody.socketSink),
        Vector3.all(er * CreatureBody.socketScale),
        (_) => _skinV(0.02, 0.5, 0) * 0.78,
        j,
        place: place,
        segs: 8,
        rows: 4,
      );
      final iris = spot.center;
      final irisLight = _mixC(_eye, _white, 0.3);
      _ellipsoid(
        iris,
        Vector3.all(er),
        (n) => _mixC(_eye * 0.75, irisLight, 0.5 - n.y * 0.5),
        ej,
        place: place,
        segs: 8,
        rows: 6,
      );
      // Pupila y brillo hacia [gaze] (casi al frente): las dos miran
      // al mismo lado, no cada una para afuera.
      final gz = spot.gaze;
      // Pupila chata sobre el iris (no una bola que sale).
      _ellipsoid(
        iris + gz * (er * 0.78),
        Vector3(er * 0.42, er * 0.42, er * 0.24),
        (_) => _dark,
        ej,
        place: place,
        segs: 6,
        rows: 4,
      );
      final shine = iris + gz * (er * 0.86) + Vector3(0, er * 0.3, 0);
      _ellipsoid(
        shine,
        Vector3.all(er * 0.14),
        (_) => _white,
        ej,
        place: place,
        segs: 5,
        rows: 3,
      );
      // Párpado de arriba: una faceta de piel que tapa el tercio de
      // arriba del globo (el ojo queda dentro de la cuenca, §4.5.3).
      _ellipsoid(
        onSkull -
            nL * (er * CreatureBody.lidSink) +
            Vector3(0, er * CreatureBody.lidRise, 0),
        Vector3(er * 1.15, er * CreatureBody.lidHeight, er * 1.0),
        (_) => _skinV(0.02, 0.8, 0) * 0.9,
        j,
        place: place,
        segs: 6,
        rows: 3,
      );
      // Ceja: una cuña oscura que da mirada.
      final brow = _skinV(0.02, 0.9, 0) * 0.6;
      final b0 = onSkull + Vector3(-side * er * 0.9, er * 1.0, er * 0.6);
      final b1 = onSkull + Vector3(side * er * 1.1, er * 1.15, -er * 0.4);
      final b2 = onSkull + Vector3(0, er * 1.55, 0) + nL * (er * 0.2);
      _triFacing(
        place(b0),
        place(b1),
        place(b2),
        brow,
        brow,
        brow * 0.8,
        j,
        place(nL) - _framePos(j),
      );
    }

    // Orejas con volumen: pirámides de tres caras, el interior claro.
    if (sp.ears != EarStyle.none) {
      final h = switch (sp.ears) {
        EarStyle.pointed => r * 1.5,
        EarStyle.round => r * 0.75,
        EarStyle.droopy => r * 0.95,
        EarStyle.flop => r * 0.9,
        EarStyle.none => 0.0,
      } * sp.earSize;
      Vector3 onSkull(double x, double y, double z) {
        final d = Vector3(x, y, z)..normalize();
        return Vector3(
          skullC.x + d.x * skullR.x * 0.92,
          skullC.y + d.y * skullR.y * 0.92,
          skullC.z + d.z * skullR.z * 0.92,
        );
      }

      final inner = shrine ? _marks : _mixC(_belly, _marks, 0.25);
      final outer = _skinV(0.02, 0.7, 0);
      final tipC = _mixC(outer, _marks, 0.6);
      final fwdL = place(Vector3(0, 0, 1)) - _framePos(j);
      for (final side in [-1.0, 1.0]) {
        final f = onSkull(side * 0.35, 0.9, 0.15);
        final b = onSkull(side * 0.45, 0.8, -0.4);
        final o = onSkull(side * 0.75, 0.6, -0.1);
        final base = (f + b + o) / 3;
        final tipL = switch (sp.ears) {
          EarStyle.droopy => base + Vector3(side * h * 0.9, -h * 0.55, -h * 0.1),
          // Caídas hacia adelante, sobre los ojos.
          EarStyle.flop => base + Vector3(side * h * 0.6, h * 0.3, h * 0.8),
          _ => base + Vector3(side * h * 0.3, h, -h * 0.25),
        };
        final pf = place(f), pb = place(b), po = place(o), pt = place(tipL);
        final mid = place(base);
        // Cada oreja en su articulación (con resorte, `CreatureBody`).
        final ej = body.joints.indexWhere(
          (q) => q.kind == JointKind.ear && q.side == side.toInt(),
        );
        final ea = ej < 0 ? j : ej;
        _triFacing(
          pf,
          po,
          pt,
          inner,
          inner,
          _mixC(inner, tipC, 0.5),
          ea,
          (pf + po + pt) / 3 - mid + fwdL,
        );
        _triFacing(
          pb,
          pf,
          pt,
          outer,
          outer,
          tipC,
          ea,
          (pb + pf + pt) / 3 - mid,
        );
        _triFacing(
          po,
          pb,
          pt,
          outer * 0.9,
          outer * 0.9,
          tipC,
          ea,
          (po + pb + pt) / 3 - mid,
        );
      }
    }

    // Bigotes: hilos finos desde el hocico.
    for (var w = 0; w < sp.whiskers; w++) {
      final side = w.isEven ? -1.0 : 1.0;
      final row = (w ~/ 2) * 0.15;
      final a = _local(
        j,
        side * r * 0.3,
        -r * 0.05 - row * r,
        r + snoutLen * 0.7,
      );
      final b = _local(j, side * r * 0.3, -row * r, r + snoutLen * 0.75);
      final c = _local(
        j,
        side * r * 1.6,
        -r * 0.3 - row * r,
        r + snoutLen * 0.2,
      );
      main.tri2(a, b, c, _belly, j, j, j);
    }

    // Marcas que brillan (zorros de farol, guardián): una gota en la
    // frente, pegada al cráneo.
    if (bird) {
      // Ave de corral: sin brillo.
    } else if (genome.palette.glow != null && sp.plan != BodyPlan.biped) {
      final d = Vector3(0, 0.78, 0.62)..normalize();
      final p = Vector3(
        skullC.x,
        skullC.y + d.y * skullR.y * 0.97,
        skullC.z + d.z * skullR.z * 0.97,
      );
      _diamond(place(p), r * 0.15, _glowCol, j, into: glow);
    } else if (sp.plan == BodyPlan.biped) {
      // Brote: la cabeza entera brilla un poco al atardecer.
      _diamond(_local(j, 0, r * 0.95, 0), r * 0.25, _glowCol, j, into: glow);
    }
  }

  // ── Colas ───────────────────────────────────────────────────────────

  void _tails(List<JointDef> joints, int n) {
    final sp = genome.species;
    final sides = reduced ? 5 : 8;
    // Los de pezuña, cola lisa (solo la borla si la tiene, §6).
    final fur =
        !reduced && !body.hoofed && _cover == _Cover.leaves;
    for (var t = 0; t < sp.tailCount; t++) {
      final ids = [
        for (var k = 0; k < joints.length; k++)
          if (joints[k].kind == JointKind.tail && joints[k].chain == t) k,
      ];
      if (ids.isEmpty) continue;
      if (sp.tailTip == TailTip.fan) {
        _fanTail(ids, n);
        continue;
      }
      final rings = <_Ring>[
        _tailRing(n - 1, body.spine.radii[n - 1] * 0.55, sides, 0),
      ];
      for (var k = 0; k < ids.length; k++) {
        final f = (k + 1) / ids.length;
        var r = body.tails[t].radii[k + 1];
        if (sp.tailTip == TailTip.tuft && k == ids.length - 1) r *= 2.2;
        if (sp.tailTip == TailTip.lantern) r *= 1 + 0.9 * f; // se abre
        rings.add(_tailRing(ids[k], r, sides, f));
      }
      for (var k = 0; k + 1 < rings.length; k++) {
        _skinTube(rings[k], rings[k + 1]);
      }
      if (fur) {
        _furOn(
          rings,
          length: sp.tailTip == TailTip.tuft ? 0.9 : 0.6,
          tip: _mixC(_base, _white, 0.25),
        );
      }
      final last = ids.last;
      final end = rings.last;
      final tip = _framePos(last);
      if (sp.tailTip == TailTip.lantern) {
        // Farol de fuego frío: brilla.
        _octa(glow, tip, body.tails[t].radii.first * 0.6, _glowCol, last);
        _cap(end.pts, last, tip, back: true, into: glow, color: _glowCol);
        continue;
      }
      _cap(end.pts, last, tip, back: true, color: end.cols.first);
      if (sp.tailTip == TailTip.tuft && body.hoofed) {
        // Borla de pezuña: un mechón macizo y facetado que cae (§6).
        final back = (_local(last, 0, 0, -1) - tip)..normalize();
        final hang = (_local(last, 0, -1, 0) - tip)..normalize();
        final dir = (back + hang * 0.6)..normalize();
        _frustum(
          tip,
          tip + dir * (end.radius * 3.2),
          end.radius * 1.3,
          end.radius * 0.35,
          _mixC(_marks, _dark, 0.3),
          last,
        );
      } else if (sp.tailTip == TailTip.tuft && !reduced) {
        // Borla: mechones claros que se abren hacia atrás.
        final back = _local(last, 0, 0, -1) - tip;
        final light = _mixC(_marks, _white, 0.3);
        for (var q = 0; q < 8; q++) {
          final a = q / 8 * 2 * math.pi;
          final o0 = _local(last, math.sin(a), math.cos(a), 0) - tip;
          final o1 =
              _local(last, math.sin(a + 0.6), math.cos(a + 0.6), 0) - tip;
          final len = end.radius * 1.4;
          final b0 = tip + o0 * (end.radius * 0.6);
          final b1 = tip + o1 * (end.radius * 0.6);
          final e = tip + back * len + o0 * (len * 0.5);
          _triFacing(
            b0,
            b1,
            e,
            end.cols.first,
            end.cols.first,
            light,
            last,
            o0,
          );
        }
      }
    }
  }

  _Ring _tailRing(int j, double r, int sides, double f) {
    final pts = <Vector3>[], cols = <Vector3>[], ups = <double>[];
    final toward = genome.species.tailTip == TailTip.tuft ? _marks : _base;
    for (var k = 0; k < sides; k++) {
      final a = k / sides * 2 * math.pi;
      final up = math.cos(a);
      pts.add(_local(j, math.sin(a) * r, up * r, 0));
      cols.add(_mixC(_skinV(1.0, up, a), toward, f * f * 0.6));
      ups.add(up);
    }
    return _Ring(pts, cols, ups, j, _framePos(j), r);
  }

  // ── Patas ───────────────────────────────────────────────────────────

  void _legs(List<JointDef> joints) {
    final sock = _mixC(_base, _dark, 0.35);
    for (var l = 0; l < body.feet.length; l++) {
      final thigh = joints.indexWhere(
        (j) => j.kind == JointKind.thigh && j.chain == l,
      );
      final shin = thigh + 1;
      final hip = _framePos(thigh), knee = _framePos(shin);
      final foot = body.feet[l].planted;
      final w = genome.legRadius;
      if (body.threeBone) {
        _hoofLeg(l, thigh, hip, knee, sock);
        continue;
      }
      final upper = _base, lower = _mixC(_base, sock, 0.6);
      final kneeC = _mixC(upper, lower, 0.4);
      // Muslo con músculo (abombado al medio) y canilla que se afina.
      _limbTube(
        [hip, _mixC(hip, knee, 0.45), knee],
        [w * 1.25, w * 1.3, w * 0.85],
        [upper, upper * 0.95, kneeC],
        thigh,
        thigh,
      );
      _limbTube(
        [knee, _mixC(knee, foot, 0.5), foot + Vector3(0, w * 0.35, 0)],
        [w * 0.8, w * 0.68, w * 0.55],
        [kneeC, lower, sock],
        shin,
        shin,
      );
      // Rodilla: una bola que tapa la unión.
      if (!reduced) _sphere(knee, w * 0.86, kneeC, shin);
      // Pata: almohadilla chata y tres dedos con uñas claras.
      final paw = foot + Vector3(0, w * 0.4, w * 0.15);
      _ellipsoid(
        paw,
        Vector3(w * 0.9, w * 0.42, w * 1.0),
        (d) => _mixC(sock, _dark, d.y < -0.3 ? 0.4 : 0),
        shin,
        segs: reduced ? 5 : 8,
        rows: reduced ? 3 : 4,
      );
      if (reduced) continue;
      final claw = _mixC(_white, _belly, 0.4);
      for (final x in [-0.55, 0.0, 0.55]) {
        final toe = foot + Vector3(x * w, w * 0.32, w * 0.95);
        _sphere(toe, w * 0.34, sock, shin, segs: 6, rows: 3);
        final c0 = toe + Vector3(-w * 0.12, -w * 0.05, w * 0.22);
        final c1 = toe + Vector3(w * 0.12, -w * 0.05, w * 0.22);
        final c2 = toe + Vector3(0, w * 0.12, w * 0.22);
        final ct = toe + Vector3(0, -w * 0.12, w * 0.55);
        final cc = claw * 0.85;
        _triFacing(c0, c1, ct, claw, claw, cc, shin, Vector3(0, -1, 0.3));
        _triFacing(c1, c2, ct, claw, claw, cc, shin, Vector3(1, 1, 0.3));
        _triFacing(c2, c0, ct, claw, claw, cc, shin, Vector3(-1, 1, 0.3));
      }
    }
  }

  /// Pata de pezuña (`fauna_por_planeta.md` §6): muslo con músculo que
  /// nace del cuerpo, pierna que se afina hasta el corvejón, caña fina,
  /// menudillo y pezuña partida, oscura y facetada.
  void _hoofLeg(int l, int thigh, Vector3 hip, Vector3 knee, Vector3 sock) {
    final shin = thigh + 1, cannon = thigh + 2;
    final hock = _framePos(cannon);
    final hoof = body.feet[l].planted;
    // Los pesados, patas gruesas (§6).
    final w = genome.legRadius * (1 + 0.6 * _heavy);
    final front = body.feet.length == 4 && l < 2;
    // Con lana, las patas finas y oscuras (§6).
    final upper = _wool ? _mixC(_marks, _base, 0.25) : _base;
    // Ave: el muslo y la pierna con plumas (del color del cuerpo).
    final lower = _wool
        ? _marks
        : (body.taloned ? _base : _mixC(_base, sock, 0.5));
    final kneeC = _mixC(upper, lower, 0.4);
    // Muslo: ancho arriba (el anca o la paleta), se afina a la rodilla.
    // Nunca más de la mitad del torso ahí: si no, de lado el muslo es una
    // plancha que tapa el vientre (§6).
    final r = body.spine.radii;
    final torso = r[body.legAnchors[l].round().clamp(0, r.length - 1)];
    final top = math.min(w * (front ? 1.55 : 1.9), torso * 0.5);
    _limbTube(
      [hip + Vector3(0, w * 0.4, 0), _mixC(hip, knee, 0.4), knee],
      [top, math.max(w * 0.8, top * 0.8), w * 0.8],
      [upper, upper * 0.97, kneeC],
      thigh,
      thigh,
    );
    // Pierna (gaskin o antebrazo): del grosor de la rodilla al corvejón.
    _limbTube(
      [knee, _mixC(knee, hock, 0.45), hock],
      [w * 0.78, w * 0.62, w * 0.5],
      [kneeC, lower, lower],
      shin,
      shin,
    );
    if (!reduced) _sphere(knee, w * 0.8, kneeC, shin, segs: 6, rows: 3);
    // Corvejón: un nudo marcado.
    _sphere(hock, w * 0.52, lower, cannon, segs: reduced ? 5 : 6, rows: 3);
    if (body.taloned) {
      _birdFoot(hock, hoof, w, cannon);
      return;
    }
    // Caña fina hasta el menudillo, un poco sobre la pezuña.
    final fet = hoof + Vector3(0, w * 0.75, w * 0.05);
    _limbTube(
      [hock, _mixC(hock, fet, 0.5), fet],
      [w * 0.42, w * 0.36, w * 0.4],
      [lower, _mixC(lower, sock, 0.5), sock],
      cannon,
      cannon,
    );
    if (!reduced) _sphere(fet, w * 0.44, sock, cannon, segs: 6, rows: 3);
    // Pezuña: tronco de pirámide de 6 caras, más ancho abajo y adelante,
    // partida al medio (dos dedos) si no es reducida.
    final horn = _mixC(_dark, Vector3(0.18, 0.14, 0.1), 0.5);
    final halves = reduced ? [0.0] : [-0.5, 0.5];
    for (final x in halves) {
      final c = hoof + Vector3(x * w * 0.36, 0, w * 0.12);
      final s = reduced ? 1.0 : 0.55;
      _frustum(
        c + Vector3(0, w * 0.5, -w * 0.08),
        c + Vector3(0, w * 0.02, w * 0.08),
        w * 0.38 * s + w * 0.1,
        w * 0.55 * s + w * 0.12,
        horn,
        cannon,
      );
    }
  }

  /// Amarillo de pico y patas de ave.
  static final Vector3 _horny = Vector3(0.85, 0.62, 0.22);

  /// Caña escamosa fina del corvejón al suelo y cuatro dedos: tres hacia
  /// adelante abiertos y uno atrás (`fauna_por_planeta.md` §6, (d)).
  void _birdFoot(Vector3 hock, Vector3 foot, double w, int j) {
    final ankle = foot + Vector3(0, w * 0.35, 0);
    _limbTube(
      [hock, _mixC(hock, ankle, 0.5), ankle],
      [w * 0.36, w * 0.3, w * 0.3],
      [_horny, _horny, _horny],
      j,
      j,
    );
    final toe = w * 5.5;
    final dark = _mixC(_horny, _dark, 0.3);
    for (final a in [-0.6, 0.0, 0.6, math.pi]) {
      final len = a == math.pi ? toe * 0.5 : toe;
      final tip =
          ankle + Vector3(math.sin(a) * len, -w * 0.3, math.cos(a) * len);
      _thinTube(
        [ankle, _mixC(ankle, tip, 0.5), tip],
        [w * 0.22, w * 0.18, w * 0.08],
        j,
        _horny,
        dark,
      );
    }
  }

  /// Pico (y la cresta y la barbilla de la gallina) en lugar de hocico.
  void _beak(
    int j,
    double r,
    Vector3 Function(Vector3) place,
    Vector3 skullC,
    Vector3 skullR,
  ) {
    final sp = genome.species;
    final z0 = skullC.z + skullR.z * 0.8;
    final base = Vector3(0, -r * 0.12, z0);
    final tip = Vector3(0, -r * 0.32, z0 + r * 0.75);
    // Dos mitades (arriba y abajo) para que de lado se lea el pico.
    _thinTube(
      [place(base), place(_mixC(base, tip, 0.5)), place(tip)],
      [r * 0.3, r * 0.17, r * 0.02],
      j,
      _horny,
      _mixC(_horny, _dark, 0.35),
    );
    if (!sp.comb) return;
    final red = Vector3(0.78, 0.12, 0.1);
    // Cresta: tres lóbulos en fila sobre el cráneo.
    for (var k = 0; k < 3; k++) {
      final z = skullC.z + skullR.z * (0.35 - 0.35 * k);
      final y = skullC.y + skullR.y * (0.95 + (k == 1 ? 0.15 : 0.05));
      _ellipsoid(
        Vector3(0, y, z),
        Vector3(r * 0.1, r * 0.26, r * 0.2),
        (d) => red * (0.85 + 0.15 * d.y),
        j,
        place: place,
        segs: reduced ? 4 : 6,
        rows: 3,
      );
    }
    // Barbilla: cuelga bajo el pico.
    _ellipsoid(
      Vector3(0, -r * 0.6, z0 + r * 0.05),
      Vector3(r * 0.12, r * 0.24, r * 0.14),
      (d) => red * (0.8 + 0.2 * d.y),
      j,
      place: place,
      segs: reduced ? 4 : 6,
      rows: 3,
    );
  }

  /// Alas plegadas: un óvalo chato a cada lado del cuerpo, del hombro a
  /// la grupa, un tono más oscuro con la punta hacia atrás.
  void _foldedWings(int n) {
    final m = (n - 1) ~/ 2;
    final R = body.spine.radii[m];
    final edge = _mixC(_base, _marks, 0.55);
    for (final side in [-1.0, 1.0]) {
      _ellipsoid(
        Vector3(side * R * 0.78, R * 0.12, -R * 0.2),
        Vector3(R * 0.28, R * 0.62, R * 1.25),
        (d) => _mixC(_base, edge, (0.5 - 0.5 * d.z).clamp(0.0, 1.0)),
        m,
        place: (p) => _local(m, p.x, p.y, p.z),
        segs: 8,
        rows: 5,
      );
    }
  }

  /// Cola de abanico: plumas planas que nacen del final del lomo. Corta,
  /// se para hacia arriba (gallina); larga, sigue el lomo (faisán).
  void _fanTail(List<int> ids, int n) {
    final sp = genome.species;
    final base = _framePos(n - 1);
    // En reposo el mundo es Y arriba: atrás es el lomo, aplanado.
    final up = Vector3(0, 1, 0);
    final back = base - _framePos(math.max(0, n - 2));
    back.y = 0;
    if (back.length2 < 1e-12) back.setValues(0, 0, -1);
    back.normalize();
    final side = up.cross(back)..normalize();
    final len = math.max(genome.tailLength, body.spine.radii[n - 1] * 3);
    // Ángulo sobre el lomo: alto si la cola es corta.
    final a = (1.4 - 0.6 * sp.tailLength).clamp(0.15, 1.2);
    final dir = (back * math.cos(a) + up * math.sin(a))..normalize();
    final perp = dir.cross(side)..normalize();
    final count = reduced ? 3 : 7;
    final spread = sp.tailLength > 0.6 ? 0.08 : 0.32;
    final dark = _mixC(_marks, _dark, 0.2);
    for (var k = 0; k < count; k++) {
      final o = count == 1 ? 0.0 : k / (count - 1) * 2 - 1;
      final l = len * (1 - 0.25 * o.abs());
      final tip = base + dir * l + perp * (o * l * spread);
      final mid = _mixC(base, tip, 0.55);
      final wv = side * (l * (sp.tailLength > 0.6 ? 0.07 : 0.14));
      final pv = perp * (l * 0.1 * (1 - o.abs() * 0.5));
      final a1 = mid + pv, a2 = mid - pv;
      final c0 = _mixC(_base, _marks, 0.4), c1 = _mixC(_marks, dark, 0.5);
      final jt = ids.first;
      for (final s in [-1.0, 1.0]) {
        final out = side * s;
        final off = wv * (0.04 * s);
        _triFacing(base + off, a1 + off, tip + off, c0, c0, c1, jt, out);
        _triFacing(base + off, tip + off, a2 + off, c0, c1, c0, jt, out);
      }
    }
  }

  /// Tronco de pirámide de 6 caras de [a] (arriba) a [b] (abajo), con tapa
  /// abajo y arriba.
  void _frustum(
    Vector3 a,
    Vector3 b,
    double ra,
    double rb,
    Vector3 col,
    int j,
  ) {
    const n = 6;
    Vector3 at(Vector3 c, double r, int k) => c +
        Vector3(math.cos(k / n * 2 * math.pi) * r, 0,
            math.sin(k / n * 2 * math.pi) * r);
    for (var k = 0; k < n; k++) {
      final k1 = (k + 1) % n;
      final shade = 0.85 + 0.15 * math.cos(k / n * 2 * math.pi);
      final c = col * shade;
      final p0 = at(a, ra, k), p1 = at(a, ra, k1);
      final q0 = at(b, rb, k), q1 = at(b, rb, k1);
      _triFacing(p0, q0, p1, c, c, c, j,
          (p0 + p1 + q0 + q1) * 0.25 - (a + b) * 0.5);
      _triFacing(p1, q0, q1, c, c, c, j,
          (p0 + p1 + q0 + q1) * 0.25 - (a + b) * 0.5);
      _triFacing(a, p0, p1, c, c, c, j, Vector3(0, 1, 0));
      _triFacing(b, q1, q0, col * 0.6, col * 0.6, col * 0.6, j,
          Vector3(0, -1, 0));
    }
  }

  /// Un tubo por varios centros (en reposo), con anillos perpendiculares
  /// al eje y color por anillo. Todo pegado a una articulación por tramo.
  void _limbTube(
    List<Vector3> centers,
    List<double> radii,
    List<Vector3> cols,
    int j0,
    int j1,
  ) {
    final axis = centers.last - centers.first;
    if (axis.length2 < 1e-10) return;
    final dir = axis.normalized();
    var side = dir.cross(Vector3(0, 0, 1));
    if (side.length2 < 1e-6) side = dir.cross(Vector3(1, 0, 0));
    side.normalize();
    final other = dir.cross(side)..normalize();
    final sides = reduced ? 5 : 7;
    List<Vector3> ring(int q) => [
      for (var k = 0; k < sides; k++)
        centers[q] +
            side * (math.cos(k / sides * 2 * math.pi) * radii[q]) +
            other * (math.sin(k / sides * 2 * math.pi) * radii[q]),
    ];
    var prev = ring(0);
    for (var q = 1; q < centers.length; q++) {
      final next = ring(q);
      final mid = (centers[q - 1] + centers[q]) * 0.5;
      final ja = q == 1 ? j0 : j1, jb = j1;
      for (var k = 0; k < sides; k++) {
        final k1 = (k + 1) % sides;
        final shade = 0.94 + 0.06 * math.cos(k / sides * 2 * math.pi);
        final ca = cols[q - 1] * shade, cb = cols[q] * shade;
        final out = (prev[k] + prev[k1] + next[k] + next[k1]) * 0.25 - mid;
        final nrm = (prev[k1] - prev[k]).cross(next[k] - prev[k]);
        if (nrm.dot(out) >= 0) {
          main.tri(prev[k], prev[k1], next[k], ca, ca, cb, ja, ja, jb);
          main.tri(prev[k1], next[k1], next[k], ca, cb, cb, ja, jb, jb);
        } else {
          main.tri(prev[k], next[k], prev[k1], ca, cb, ca, ja, jb, ja);
          main.tri(prev[k1], next[k], next[k1], ca, cb, cb, ja, jb, jb);
        }
      }
      prev = next;
    }
  }

  void _sphere(
    Vector3 c,
    double r,
    Vector3 col,
    int j, {
    int segs = 7,
    int rows = 4,
  }) => _ellipsoid(
    c,
    Vector3.all(r),
    (d) => col * (0.9 + 0.1 * d.y),
    j,
    segs: segs,
    rows: rows,
  );

  void _cap(
    List<Vector3> ring,
    int j,
    Vector3 center, {
    bool back = false,
    SkinnedArrays? into,
    Vector3? color,
  }) {
    final m = into ?? main;
    final c = color ?? _base;
    final tip =
        center +
        (_local(j, 0, 0, back ? -1 : 1) - center) *
            (body.spine.radii.last * 0.3);
    // Centro un poco hacia adentro para orientar las caras.
    center = center + (center - tip);
    for (var k = 0; k < ring.length; k++) {
      final a = ring[k], b = ring[(k + 1) % ring.length];
      m.triOut(center, a, b, tip, c, j);
    }
  }

  void _octa(SkinnedArrays m, Vector3 c, double r, Vector3 col, int j) {
    final px = c + Vector3(r, 0, 0), nx = c - Vector3(r, 0, 0);
    final py = c + Vector3(0, r * 1.4, 0), ny = c - Vector3(0, r, 0);
    final pz = c + Vector3(0, 0, r), nz = c - Vector3(0, 0, r);
    for (final (a, b) in [(px, pz), (pz, nx), (nx, nz), (nz, px)]) {
      m.triOut(c, a, b, py, col, j);
      m.triOut(c, b, a, ny, col * 0.8, j);
    }
  }

  void _diamond(
    Vector3 c,
    double r,
    Vector3 col,
    int j, {
    SkinnedArrays? into,
  }) {
    final m = into ?? main;
    final pts = [
      c + Vector3(r, 0, 0),
      c + Vector3(0, r, 0),
      c + Vector3(-r, 0, 0),
      c + Vector3(0, -r, 0),
    ];
    final f = c + Vector3(0, 0, r * 0.8), b = c - Vector3(0, 0, r * 0.8);
    for (var k = 0; k < 4; k++) {
      final a = pts[k], d = pts[(k + 1) % 4];
      m.triOut(c, a, d, f, col, j);
      m.triOut(c, d, a, b, col * 0.7, j);
    }
  }
}

/// Cómo va cubierta una criatura (`criaturas.md` §4.6).
enum _Cover { fur, scales, shell, leaves, feathers }

/// Un anillo de la malla: puntos, color por punto, «arriba» de cada uno
/// (−1 vientre, 1 lomo), su articulación, centro y radio.
class _Ring {
  _Ring(this.pts, this.cols, this.ups, this.joint, this.center, this.radius);
  final List<Vector3> pts, cols;
  final List<double> ups;
  final int joint;
  final Vector3 center;
  final double radius;
}
