import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_bricks.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_network.dart';
import 'package:alas_del_reino/features/digging/domain/cave_world_v3.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La etapa 7 de las cuevas v3 (`cuevas_v3.md` §7): el campo que lee la
/// física, sobre el terreno real de la semilla 42.
void main() {
  const config = PlanetConfig(seed: 42);
  final sea = config.radius;
  final base = DigBase.of(config);
  double ground(double x, double y, double z) {
    final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  }

  final world = CaveWorldV3(CaveGeology(42, sea), ground);
  final field = CaveField(42, sea)..v3 = world;
  double groundAt(Vector3 p) => ground(p.x, p.y, p.z);
  double density(Vector3 p) => field.density(p.x, p.y, p.z, groundAt(p));

  // Las 4 regiones: las primeras con galerías y con boca de una vuelta
  // por las caras.
  final regions = <(int, int, int)>[];
  for (var t = 0; regions.length < 4 && t < 200; t++) {
    final r = (t % 6, 4 + (t * 7) % 40, 4 + (t * 13) % 40);
    final net = world.network(r.$1, r.$2, r.$3);
    if (net.mouths.isNotEmpty) regions.add(r);
  }

  test('|∇| del campo cerca de las paredes (§7)', () {
    // Como en las etapas 2–5: diferencias de 0,002 u, a < 3 u de la pared.
    // La rejilla: lo guardado es la interpolación de los nodos exactos
    // (su |∇| baja donde las facetas son más chicas que la celda; se
    // informa, no se exige).
    final rnd = math.Random(5);
    var n = 0, ok = 0, nSampled = 0, okSampled = 0, apart = 0;
    for (final r in regions) {
      final net = world.network(r.$1, r.$2, r.$3);
      double exactAt(double x, double y, double z) =>
          net.evaluate(x, y, z).distance;
      double tri(Vector3 q) {
        const c = CaveChunkField.cell;
        final fx = q.x / c, fy = q.y / c, fz = q.z / c;
        final i = fx.floor(), j = fy.floor(), l = fz.floor();
        final tx = fx - i, ty = fy - j, tz = fz - l;
        double at(int a, int b, int d) =>
            exactAt((i + a) * c, (j + b) * c, (l + d) * c)
                .clamp(-CaveChunkField.clampDistance, CaveChunkField.clampDistance);
        final c00 = at(0, 0, 0) * (1 - tx) + at(1, 0, 0) * tx;
        final c10 = at(0, 1, 0) * (1 - tx) + at(1, 1, 0) * tx;
        final c01 = at(0, 0, 1) * (1 - tx) + at(1, 0, 1) * tx;
        final c11 = at(0, 1, 1) * (1 - tx) + at(1, 1, 1) * tx;
        return (c00 * (1 - ty) + c10 * ty) * (1 - tz) +
            (c01 * (1 - ty) + c11 * ty) * tz;
      }

      for (final p in net.pieces) {
        for (var k = 0; k < 150; k++) {
          final a = p.probes[rnd.nextInt(p.probes.length)];
          final q = Vector3(a.$1 + (rnd.nextDouble() - 0.5) * 8,
              a.$2 + (rnd.nextDouble() - 0.5) * 8,
              a.$3 + (rnd.nextDouble() - 0.5) * 8);
          double exact(Vector3 v) => exactAt(v.x, v.y, v.z);
          double sampled(Vector3 v) => world.distance(v.x, v.y, v.z);
          double grad(double Function(Vector3) f) {
            const e = 0.002;
            final gx = f(q + Vector3(e, 0, 0)) - f(q - Vector3(e, 0, 0));
            final gy = f(q + Vector3(0, e, 0)) - f(q - Vector3(0, e, 0));
            final gz = f(q + Vector3(0, 0, e)) - f(q - Vector3(0, 0, e));
            return math.sqrt(gx * gx + gy * gy + gz * gz) / (2 * e);
          }

          final d = exact(q);
          if (d.abs() < 3) {
            n++;
            final g = grad(exact);
            if (g >= 0.9 && g <= 1.1) ok++;
          }
          if (d.abs() < 0.5) {
            nSampled++;
            final g = grad(sampled);
            if (g >= 0.8 && g <= 1.2) okSampled++;
            if ((sampled(q) - tri(q)).abs() > 0.05) apart++;
          }
        }
      }
    }
    final share = ok / n;
    // ignore: avoid_print
    print('|∇| en rango: exacto ${(share * 100).toStringAsFixed(1)} % de $n '
        '(a < 3 u); rejilla ${(100 * okSampled / nSampled).toStringAsFixed(1)} % '
        'de $nSampled (a < 0,5 u, 0,8–1,2), $apart lejos de los nodos exactos');
    expect(share, greaterThanOrEqualTo(0.99));
    expect(apart, 0);
  });

  // Búsqueda de camino sobre los pisos de una pieza, como un jugador:
  // celdas de 0,5 u en el plano de la pieza (hasta 6 u de su eje); cada
  // nodo es un piso (celda y altura). Sube escalones de 0,35 u caminando
  // y hasta 1 u saltando (con aire arriba), baja cualquier altura y
  // cruza de un salto un hoyo de hasta 3 u (el viajero salta ~3,8 u de
  // largo: jumpLift 3,2, gravedad 7, 4,2 u/s). Nunca con el cuerpo en la
  // roca (aire a 0,1 y 0,5 u sobre el piso).
  //
  // Devuelve si llega de la primera punta a la última y cuántos nodos son
  // trampa: se llega a ellos pero desde ahí no se llega ni a la otra
  // punta ni a salir del área (a otra pieza de la red).
  ({bool reached, int traps}) walkPiece(CavePiece p, {bool reverse = false}) {
    final inAir = [
      for (final q in p.probes)
        if (p.evaluate(q.$1, q.$2, q.$3).distance < -0.3) Vector3(q.$1, q.$2, q.$3),
    ];
    final path = reverse ? inAir.reversed.toList() : inAir;
    if (path.length < 2) return (reached: true, traps: 0);
    final o = path.first;
    final up = o.normalized();
    final ref = up.z.abs() < 0.9 ? Vector3(0, 0, 1) : Vector3(1, 0, 0);
    final e1 = up.cross(ref)..normalize();
    final e2 = up.cross(e1);
    const cell = 0.5, reach = 6.0;
    Vector3 dirOf(int i, int j) => (o + e1 * (i * cell) + e2 * (j * cell)).normalized();
    (int, int) cellOf(Vector3 v) =>
        (((v - o).dot(e1) / cell).round(), ((v - o).dot(e2) / cell).round());
    int ck(int i, int j) => (i + 4096) * 8192 + (j + 4096);
    final allowed = <int>{};
    const rc = 12; // reach / cell
    for (final q in p.probes) {
      final (ci, cj) = cellOf(Vector3(q.$1, q.$2, q.$3));
      for (var a = -rc; a <= rc; a++) {
        for (var b = -rc; b <= rc; b++) {
          if (a * a + b * b <= rc * rc) allowed.add(ck(ci + a, cj + b));
        }
      }
    }
    assert(reach / cell == rc);
    double? floorAt(int i, int j, double from, double down) {
      final u = dirOf(i, j);
      double dens(double len) => density(u * len);
      if (dens(from) > 0) return null;
      final f = DigOps.surfaceBelow(dens, from, from - down);
      if (f == null) return null;
      if (dens(f + 0.1) > 0 || dens(f + 0.5) > 0) return null;
      return f;
    }

    final height = <int, double>{};
    final cellOfNode = <int, (int, int)>{};
    int nk(int i, int j, double h) =>
        ck(i, j) * 4096 + ((h - o.length) * 4).round() + 2048;
    final (si, sj) = cellOf(path.first);
    final s0 = floorAt(si, sj, o.length, 14);
    if (s0 == null) return (reached: false, traps: 0);
    final start = nk(si, sj, s0);
    height[start] = s0;
    cellOfNode[start] = (si, sj);
    final edges = <int, List<int>>{};
    final exits = <int>{};
    final queue = [start];
    for (var qi = 0; qi < queue.length; qi++) {
      final n = queue[qi];
      final h = height[n]!;
      final (i, j) = cellOfNode[n]!;
      final out = edges[n] = [];
      void add(int a, int b, double f) {
        final k = nk(a, b, f);
        out.add(k);
        if (height.containsKey(k)) return;
        height[k] = f;
        cellOfNode[k] = (a, b);
        queue.add(k);
      }

      for (final (di, dj) in const [
        (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1),
      ]) {
        final a = i + di, b = j + dj;
        if (!allowed.contains(ck(a, b))) {
          exits.add(n);
          continue;
        }
        // Caminando (sube 0,35; para bajar o seguir al ras alcanza con
        // aire a 0,1 u: el viajero mide 0,2) o saltando 1 u.
        var f = floorAt(a, b, h + 0.35, 30) ?? floorAt(a, b, h + 0.1, 30);
        if (f == null && density(dirOf(i, j) * (h + 1.5)) <= 0) {
          f = floorAt(a, b, h + 1.0, 30);
        }
        if (f != null) add(a, b, f);
        // Un hoyo de más de 1 u (o sin piso): el salto largo.
        if (f == null || f < h - 1.0) {
          for (var d = 2; d <= 6; d++) {
            final c = i + di * d, e = j + dj * d;
            if (!allowed.contains(ck(c, e))) break;
            final mid = dirOf(i + di * (d ~/ 2), j + dj * (d ~/ 2));
            if (density(mid * (h + 0.8)) > 0) break;
            final g = floorAt(c, e, h + 1.0, 2.0);
            if (g != null && g >= h - 1.0) {
              add(c, e, g);
              break;
            }
          }
        }
      }
    }
    // La otra punta: a ≤ 2 u en el plano, no más de 6 u abajo.
    final (gi, gj) = cellOf(path.last);
    final goals = {
      for (final n in height.keys)
        if (() {
          final (i, j) = cellOfNode[n]!;
          return (i - gi) * (i - gi) + (j - gj) * (j - gj) <= 16 &&
              height[n]! > path.last.length - 6;
        }())
          n,
    };
    final back = <int, List<int>>{};
    edges.forEach((a, l) {
      for (final b in l) {
        (back[b] ??= []).add(a);
      }
    });
    final ok = {...goals, ...exits};
    final stack = [...ok];
    while (stack.isNotEmpty) {
      for (final m in back[stack.removeLast()] ?? const <int>[]) {
        if (ok.add(m)) stack.add(m);
      }
    }
    return (
      reached: goals.isNotEmpty,
      traps: height.keys.where((n) => !ok.contains(n)).length,
    );
  }

  test('cada galería y bajada se recorre de punta a punta, sin trampas (§7)',
      () {
    var pieces = 0, walked = 0, traps = 0;
    for (final r in regions) {
      final net = world.network(r.$1, r.$2, r.$3);
      for (final p in net.pieces) {
        if (p.gallery == null && p.kind != CavePieceKind.ramp) continue;
        pieces++;
        // En algún sentido (una bajada que arranca sobre el cañón de una
        // cerradura se baja, y el cañón se sale por sus rampas); las
        // trampas, desde las dos puntas.
        final a = walkPiece(p);
        final b = walkPiece(p, reverse: true);
        if (a.reached || b.reached) {
          walked++;
        } else {
          // ignore: avoid_print
          print('sin camino: ${p.kind.name} ${net.pieces.indexOf(p)} de $r');
        }
        if (a.traps + b.traps > 0) {
          // ignore: avoid_print
          print('trampa: ${p.kind.name} ${net.pieces.indexOf(p)} de $r, '
              '${a.traps + b.traps} nodos');
        }
        traps += a.traps + b.traps;
      }
    }
    // ignore: avoid_print
    print('Caminante: $walked de $pieces galerías y bajadas de punta a '
        'punta en ${regions.length} regiones; $traps nodos trampa');
    expect(walked, pieces);
    expect(traps, 0);
  });

  test('entre dos niveles con pozo siempre hay bajada (§6.1)', () {
    var pairs = 0, withShaft = 0, linked = 0;
    for (var t = 0; t < 30; t++) {
      final r = (t % 6, 4 + (t * 7) % 40, 4 + (t * 13) % 40);
      final net = world.network(r.$1, r.$2, r.$3);
      final levels = {for (final p in net.pieces) ?p.level}.toList()..sort();
      bool touches((double, double, double) q, int lv) => net.pieces.any((g) =>
          g.level == lv &&
          g.gallery != null &&
          g.evaluate(q.$1, q.$2, q.$3).distance < 1.5);
      for (var i = 0; i + 1 < levels.length; i++) {
        pairs++;
        bool joins(CavePieceKind k) => net.pieces.any((p) =>
            p.kind == k &&
            touches(p.probes.first, levels[i]) &&
            touches(p.probes.last, levels[i + 1]));
        if (!joins(CavePieceKind.shaft)) continue;
        withShaft++;
        if (joins(CavePieceKind.ramp)) {
          linked++;
        } else {
          // ignore: avoid_print
          print('pozo sin bajada entre ${levels[i]} y ${levels[i + 1]} en $r');
        }
      }
    }
    // ignore: avoid_print
    print('Niveles: $pairs pares, $withShaft con pozo, $linked con bajada');
    expect(linked, withShaft);
  });

  test('una criatura cae a una sala y camina (§7)', () {
    var rooms = 0, landed = 0, walks = 0;
    for (final r in regions) {
      final net = world.network(r.$1, r.$2, r.$3);
      for (final p in net.pieces) {
        final sp = p.sphere;
        if (sp == null) continue;
        rooms++;
        // Desde lo más alto del aire de la sala (cerca del centro), cae
        // hasta el piso.
        final c0 = Vector3(sp.c.$1, sp.c.$2, sp.c.$3);
        final up = c0.normalized();
        final ref = up.z.abs() < 0.9 ? Vector3(0, 0, 1) : Vector3(1, 0, 0);
        final e1 = up.cross(ref)..normalize();
        final e2 = up.cross(e1);
        Vector3? q;
        for (var h = 8.0; h >= -10 && q == null; h -= 0.5) {
          for (var a = -4; a <= 4 && q == null; a++) {
            for (var b = -4; b <= 4; b++) {
              final v = c0 + up * h + e1 * (a * 1.5) + e2 * (b * 1.5);
              if (density(v) < -0.5) {
                q = v;
                break;
              }
            }
          }
        }
        if (q == null) continue;
        double dens(double len) => density(q!.normalized() * len);
        final floor = DigOps.surfaceBelow(dens, q.length, q.length - 30);
        if (floor == null) continue;
        landed++;
        // Camina (sin saltar) por el piso alrededor, buscando camino como
        // un animal: sube escalones de ≤ 0,35 u, baja hasta 1 u, nunca con
        // el cuerpo en la roca; celdas de 0,5 u hasta 6 u de donde cayó.
        // En línea recta se frenaba en el primer canto de una losa.
        final land = q.normalized() * floor;
        Vector3 at(int i, int j) =>
            (land + e1 * (i * 0.5) + e2 * (j * 0.5)).normalized();
        final seen = <(int, int), double>{(0, 0): floor};
        final queue = [(0, 0)];
        final far = [0.0, 0.0, 0.0, 0.0];
        for (var k = 0; k < queue.length; k++) {
          final (i, j) = queue[k];
          final h = seen[(i, j)]!;
          for (final (di, dj) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
            final a = i + di, b = j + dj;
            if (seen.containsKey((a, b)) || a * a + b * b > 144) continue;
            final u = at(a, b);
            double d2(double len) => density(u * len);
            final from = d2(h + 0.35) <= 0 ? h + 0.35 : h + 0.1;
            if (d2(from) > 0) continue;
            final f = DigOps.surfaceBelow(d2, from, h - 1.0);
            if (f == null || density(u * (f + 0.3)) > 0) continue;
            seen[(a, b)] = f;
            queue.add((a, b));
            far[0] = math.max(far[0], a * 0.5);
            far[1] = math.max(far[1], b * 0.5);
            far[2] = math.max(far[2], -a * 0.5);
            far[3] = math.max(far[3], -b * 0.5);
          }
        }
        // Se aleja ≥ 2 u en ≥ 2 de los 4 rumbos.
        final ok = far.where((x) => x >= 2).length;
        if (ok >= 2) walks++;
      }
    }
    // ignore: avoid_print
    print('Salas: $rooms, la criatura llega al piso en $landed y camina '
        '≥ 2 u en ≥ 2 rumbos en $walks');
    expect(landed, rooms);
    expect(walks, landed);
  });
}
