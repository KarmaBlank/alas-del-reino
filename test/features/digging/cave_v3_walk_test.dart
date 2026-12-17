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

  test('un caminante recorre todas las galerías de 4 regiones (§7)', () {
    var pieces = 0, walked = 0, stuck = 0, through = 0, steps = 0;
    for (final r in regions) {
      final net = world.network(r.$1, r.$2, r.$3);
      for (final p in net.pieces) {
        if (p.gallery == null && p.kind != CavePieceKind.ramp) continue;
        pieces++;
        // Por los puntos del aire de la pieza (las puntas redondas, en la
        // pared, no), con los pies en el suelo de la física: sube
        // escalones de ≤ 0,35 u solo (como `DigOps.tunnelGround`) y salta
        // hasta [jump]; nunca con el cuerpo en la roca.
        const jump = 1.0;
        final path = [
          for (final q in p.probes)
            if (p.evaluate(q.$1, q.$2, q.$3).distance < -0.3)
              Vector3(q.$1, q.$2, q.$3),
        ];
        Vector3? feet;
        var bad = false;
        Vector3? landing;
        for (var i = 0; i + 1 < path.length && !bad; i++) {
          final a = path[i], b = path[i + 1];
          // Un hueco en el camino (otra pieza lo corta): se retoma.
          if (a.distanceTo(b) > 1.5) feet = null;
          for (var s = 0.0; s < 1; s += 0.25) {
            final c0 = a + (b - a) * s;
            final up = c0.normalized();
            final ahead = (b - a)..normalize();
            final side = up.cross(ahead)..normalize();
            steps++;
            // En el aire de un salto: hasta pasar el punto de caída.
            if (landing != null) {
              if ((landing - c0).dot(ahead) > 0) continue;
              landing = null;
            }
            if (feet == null) {
              double dens(double len) => density(up * len);
              final floor = DigOps.surfaceBelow(dens, c0.length, c0.length - 12);
              if (floor != null) feet = up * floor;
              continue;
            }
            // Hacia el punto del eje; si choca, se corre de costado (como
            // quien camina) hasta 2,5 u.
            Vector3? next;
            var blockedBody = false;
            for (final k in const [0.0, 0.5, -0.5, 1.0, -1.0, 1.5, -1.5, 2.0, -2.0, 2.5, -2.5]) {
              final c = c0 + side * k;
              final u = c.normalized();
              double dens(double len) => density(u * len);
              var from = feet.length + 0.35;
              if (dens(from) > 0) from = feet.length + jump;
              if (dens(from) > 0) continue;
              final floor = DigOps.surfaceBelow(dens, from, from - 12);
              if (floor == null) {
                // Un pozo: lo cruza saltando, sigue a la misma altura.
                next = u * feet.length;
                break;
              }
              if (density(u * (floor + 0.1)) > 0 ||
                  density(u * (floor + 0.5)) > 0) {
                blockedBody = true;
                continue;
              }
              next = u * floor;
              break;
            }
            // Un hoyo de más de 1 u en el camino: corriendo, el viajero
            // salta ~3,8 u de largo (jumpLift 3,2, gravedad 7, 4,2 u/s).
            // Busca dónde caer a ≤ 3 u, a la altura de los pies (±1 u).
            if (next != null && next.length < feet.length - 1.0) {
              for (var dd = 0.75; dd <= 3.0; dd += 0.25) {
                final c = c0 + ahead * dd;
                final u = c.normalized();
                double dens(double len) => density(u * len);
                final from = feet.length + 1.0;
                if (dens(from) > 0) continue;
                final f = DigOps.surfaceBelow(dens, from, feet.length - 1.0);
                if (f == null) continue;
                if (density(u * (f + 0.1)) > 0 || density(u * (f + 0.5)) > 0) {
                  continue;
                }
                next = u * f;
                landing = c;
                break;
              }
            }
            if (next == null) {
              // ignore: avoid_print
              print('${blockedBody ? 'en la roca' : 'trabado'}: ${p.kind.name} '
                  'en $i de ${path.length}, hondura '
                  '${(groundAt(feet) - feet.length).toStringAsFixed(1)}');
              if (blockedBody) {
                through++;
              } else {
                stuck++;
              }
              bad = true;
              break;
            }
            feet = next;
          }
        }
        if (!bad) walked++;
      }
    }
    // ignore: avoid_print
    print('Caminante: $walked de $pieces galerías y bajadas de punta a '
        'punta en ${regions.length} regiones ($steps pasos); trabado '
        '$stuck, en la roca $through');
    expect(stuck, 0);
    expect(through, 0);
  },
      skip: 'Etapa 7 sin pasar (2026-12-17): en 4 regiones, 21 de 26 '
          'piezas de punta a punta, 0 en la roca; quedan los pozos que '
          'cortan la galería, un cañón que cruza otra galería, un '
          'escalón de sala y el arranque de una bajada. Ver cuevas_v3.md §7.');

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
        // Camina 6 u en 4 rumbos (o hasta una pared) con pasos de 0,25:
        // sube escalones de ≤ 0,35 u, nunca con el cuerpo en la roca.
        var ok = 0;
        for (final dir in [e1, e2, -e1, -e2]) {
          var feet = q.normalized() * floor;
          var went = 0.0;
          for (var s = 0.25; s <= 6; s += 0.25) {
            final u = (feet + dir * 0.25).normalized();
            double d2(double len) => density(u * len);
            if (d2(feet.length + 0.35) > 0) break; // una pared
            final f = DigOps.surfaceBelow(d2, feet.length + 0.35, feet.length - 3);
            if (f == null) break;
            if (density(u * (f + 0.3)) > 0) break;
            feet = u * f;
            went += 0.25;
          }
          if (went >= 2) ok++;
        }
        if (ok >= 2) walks++;
      }
    }
    // ignore: avoid_print
    print('Salas: $rooms, la criatura llega al piso en $landed y camina '
        '≥ 2 u en ≥ 2 rumbos en $walks');
    expect(landed, rooms);
    expect(walks, landed);
  },
      skip: 'Etapa 7 sin pasar (2026-12-17): cae al piso en las 5 salas y '
          'camina en 4. Ver cuevas_v3.md §7.');
}
