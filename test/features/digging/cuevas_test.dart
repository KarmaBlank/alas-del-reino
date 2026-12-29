import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las cuevas (`picar.md` §13 y §16): una red de túneles de esferas
/// picadas por región, igual en todas las máquinas por semilla, conectada,
/// con bocas en las laderas, y que nunca pasa la roca dura ni baja al mar.
void main() {
  const sea = 12500.0;

  // Lomas de 20 u de alto cada ~90 u, 40 u sobre el mar.
  double ground(Vector3 d) {
    final x = d.x * sea, z = d.z * sea, y = d.y * sea;
    return sea + 40 + 20 * math.sin(x / 15) * math.cos(z / 13 + y / 17);
  }

  /// Todas las cuevas de una franja de regiones de la cara 0.
  List<DigCave> sample(int seed) => [
        for (var a = 20; a < 28; a++)
          for (var b = 20; b < 28; b++)
            ?DigCaves.networkOf(seed, (0, a, b), ground, sea),
      ];

  final caves = sample(7);

  // Desde cuevas v2.1 la red es lo menor (`DigCaves.networkChance` 0,5):
  // la entrada de siempre son las bocas grandes y los barrancos.
  test('la mitad de las regiones con lomas tiene su red, y la misma '
      'semilla arma las mismas', () {
    expect(caves.length, inInclusiveRange(25, 45));
    final again = sample(7);
    expect(again.length, caves.length);
    for (var k = 0; k < caves.length; k++) {
      expect(again[k].ops, caves[k].ops);
    }
    final other = sample(8);
    expect(other.map((c) => c.region).toSet(),
        isNot(caves.map((c) => c.region).toSet()));
  });

  test('ninguna esfera pasa la roca dura ni baja al mar', () {
    var all = 0, under = 0;
    for (final c in caves) {
      expect(c.ops.length, greaterThan(20));
      for (final op in c.ops) {
        // Las columnas de la caverna suman roca: no cavan.
        if (op.kind == DigOpKind.add) continue;
        final d = op.center.normalized();
        // La caverna es un elipsoide aplanado: su fondo, a su medio alto.
        final bottom = op.center.length - op.rise;
        // Las redes van a 12 u o menos; solo pasan más hondo bajo una
        // pared, que sube más rápido que el túnel (`cuevas_v2.md` §13.11),
        // y nunca hasta la roca dura.
        all++;
        if (ground(d) - bottom > DigCaves.networkFloor + 1e-6) under++;
        expect(ground(d) - bottom, lessThanOrEqualTo(CaveField.bottomFull),
            reason: 'bajo la roca dura en ${c.region}');
        expect(bottom, greaterThanOrEqualTo(sea + DigCaves.seaGap - 1e-6));
      }
    }
    // (En este terreno, muy ondulado, 18 %: laderas de más de 24°.)
    expect(under / all, lessThan(0.25));
  });

  test('las cavernas son amplias (picar.md §15.3)', () {
    final halls = [
      for (final c in caves)
        for (final op in c.ops)
          if (CavernDecor.isHall(op)) (op, c.ops.first.radius),
    ];
    expect(halls.length, greaterThanOrEqualTo(caves.length * 0.6));
    final big = halls.where((h) => h.$1.radius >= 3).length;
    expect(big / halls.length, greaterThan(0.6));
    // Donde cabe, de 5 u o más (el dueño pidió cavernas).
    final huge = halls.where((h) => h.$1.radius >= 5).length;
    expect(huge, greaterThan(0));
    for (final (h, _) in halls) {
      expect(h.radius, lessThanOrEqualTo(DigCaves.hallWant + 1e-9));
      // La amplia (no la chica de respaldo): el techo, bajo el suelo de
      // encima.
      if (!h.flattened) continue;
      final g = ground(h.center.normalized());
      // (Con el radio del túnel que llega: los de los costados son hasta
      // 0,85 × el del medio, y las ramas 0,85 × una esfera que ya puede
      // ser 0,85 × el suyo.)
      expect(g - (h.center.length + h.rise),
          greaterThan(0.6 * DigCaves.minRadius * 0.85 * 0.85 * 0.85 - 0.01)); // float32 a 12 500 u
      // Más ancha que alta, hasta hallRise de medio alto.
      expect(h.rise, lessThanOrEqualTo(DigCaves.hallRise + 1e-9));
      expect(h.rise, lessThanOrEqualTo(h.radius + 1e-9));
    }
  });

  test('la red está conectada: cada hueco toca a los demás', () {
    for (final c in caves) {
      final holes = [
        for (final o in c.ops)
          if (o.kind == DigOpKind.carve) o,
      ];
      expect(components(holes), 1, reason: 'red partida en ${c.region}');
    }
  });

  test('con el terreno de verdad (semilla 42) la red también queda '
      'conectada y sin pasar la roca dura', () {
    const config = PlanetConfig(seed: 42);
    final base = DigBase.of(config);
    final sea = config.radius;
    double real(Vector3 d) {
      final f = VoxelGrid.faceUv(d);
      final g = base.at(f.face, f.u, f.v);
      return g.wet ? sea : g.radius;
    }

    var n = 0;
    for (var a = 10; a < 40; a += 3) {
      for (var b = 10; b < 40; b += 3) {
        final c = DigCaves.networkOf(42, (0, a, b), real, sea);
        if (c == null) continue;
        n++;
        final holes = [
          for (final o in c.ops)
            if (o.kind == DigOpKind.carve) o,
        ];
        expect(components(holes), 1, reason: 'red partida en ${c.region}');
        expect(c.entrances.length + c.shafts.length, greaterThan(0));
        for (final o in holes) {
          final g = real(o.center.normalized());
          expect(g - (o.center.length - o.rise),
              lessThanOrEqualTo(CaveField.bottomFull));
          expect(o.center.length - o.rise,
              greaterThanOrEqualTo(sea + DigCaves.seaGap - 0.01));
        }
      }
    }
    expect(n, greaterThan(15));
  });

  test('cada red tiene bocas en la superficie, en las laderas', () {
    var slopes = 0;
    for (final c in caves) {
      expect(c.entrances.length + c.shafts.length, greaterThan(0));
      expect(c.open, isNotEmpty);
      for (final e in c.entrances) {
        // La primera esfera de la boca asoma sobre el suelo.
        final op = c.ops.firstWhere((o) => o.center.distanceTo(e) < 1e-6);
        expect(op.center.length + op.radius,
            greaterThan(ground(e.normalized())));
        slopes++;
      }
      for (final s in c.shafts) {
        // El pozo sale arriba del pasto.
        final top = c.ops.where((o) =>
            o.radius == s.radius &&
            o.center.normalized().distanceTo(s.top.normalized()) < 1e-6);
        expect(top.map((o) => o.center.length).reduce(math.max),
            greaterThan(ground(s.top.normalized()) + 0.3));
      }
    }
    expect(slopes, greaterThanOrEqualTo(caves.length));
  });

  test('hay cavernas, bifurcaciones, pozos y túneles largos', () {
    final halls = caves.fold(0, (n, c) => n + c.halls.length);
    final forks = caves.fold(0, (n, c) => n + c.junctions.length);
    final shafts = caves.fold(0, (n, c) => n + c.shafts.length);
    expect(halls / caves.length, greaterThanOrEqualTo(2.5));
    expect(forks / caves.length, greaterThanOrEqualTo(0.6));
    expect(shafts / caves.length, inInclusiveRange(0.3, 1.0));
    for (final c in caves) {
      // Un túnel de punta a punta: más de 150 u de esferas.
      final tube = c.ops.where((o) => o.kind == DigOpKind.carve && !o.flattened);
      expect(tube.length * DigCaves.minRadius * 0.75, greaterThan(150));
      expect(c.halls.first.center, c.chamber);
    }
  });

  test('las redes vecinas se juntan en el mismo punto del borde', () {
    final byRegion = {for (final c in caves) c.region: c};
    var shared = 0;
    for (final c in caves) {
      final (f, a, b) = c.region;
      for (final (da, db) in const [(1, 0), (0, 1)]) {
        final p = DigCaves.linkPoint(7, f, a, b, da, db, ground, sea);
        final q = DigCaves.linkPoint(7, f, a + da, b + db, -da, -db, ground, sea);
        expect(p == null, q == null);
        if (p == null) continue;
        expect(p.distanceTo(q!), lessThan(1e-9));
        final other = byRegion[(f, a + da, b + db)];
        if (other == null) continue;
        if (!c.links.contains(p) || !other.links.contains(p)) continue;
        // Las dos llegan con una esfera justo ahí: un solo túnel.
        final mine = c.ops.where((o) => o.center.distanceTo(p) < 1e-6);
        final theirs = other.ops.where((o) => o.center.distanceTo(p) < 1e-6);
        expect(mine, isNotEmpty);
        expect(theirs, isNotEmpty);
        expect(components([...c.ops, ...other.ops].where(
            (o) => o.kind == DigOpKind.carve).toList()), 1);
        shared++;
      }
    }
    expect(shared, greaterThan(0));
  });

  test('adentro se camina y se pica: aire en el túnel, piedra a 12 u', () {
    for (final c in caves.take(5)) {
      // Una esfera de túnel lejos de las cavernas (sus columnas suman roca).
      final tube = [
        for (final o in c.ops)
          if (o.kind == DigOpKind.carve &&
              !o.flattened &&
              !c.open.contains(o) &&
              c.halls.every((h) =>
                  h.center.distanceTo(o.center) > h.radius + o.radius + 2))
            o,
      ];
      final mid = tube[tube.length ~/ 3];
      final d = mid.center.normalized();
      final g = ground(d);
      final ops = c.ops;
      // En el centro del túnel, aire; bajo el piso, roca.
      expect(DigOps.densityWith(g, mid.x, mid.y, mid.z, ops), lessThan(0));
      // El piso: la primera roca bajo el centro (las esferas se
      // solapan, el piso puede estar un poco más abajo que una sola).
      double dens(double r) =>
          DigOps.densityWith(g, d.x * r, d.y * r, d.z * r, ops);
      final floor = DigOps.surfaceBelow(
          dens, mid.center.length, g - DigOps.maxDepth - 0.6);
      expect(floor, isNotNull);
      expect(mid.center.length - floor!, lessThan(mid.radius * 2));
      // Picar el piso de la cueva se puede salvo que ya sea la roca dura
      // (el fondo de las cuevas hondas, §3.1).
      final hit = floor - 0.08;
      expect(DigOps.carveAt(d * hit, g) == null,
          g - hit >= DigOps.maxDepth + 0.05);
      expect(g - floor, lessThanOrEqualTo(DigOps.maxDepth + 0.05));
    }
  });

  test('las regiones cercanas incluyen la propia y se arman rápido', () {
    final p = VoxelGrid.direction(0, -1 + 24.5 * 2 / DigCaves.regions,
            -1 + 24.5 * 2 / DigCaves.regions) *
        sea;
    final rs = DigCaves.regionsNear(p, 150);
    expect(rs, contains(DigCaves.regionOf(p.normalized())));
    final sw = Stopwatch()..start();
    DigCaves.near(7, p, 150, ground, sea);
    expect(sw.elapsedMilliseconds, lessThan(50));
  });

  test('en las operaciones: antes que todas, sin guardarse, hierba solo '
      'en la boca', () {
    final c = caves.first;
    final o = DigOps(sea);
    final mine = DigOp.carve(c.ops[3].center);
    o.push(mine);
    o.setNatural(c.ops, open: c.open);
    expect(c.open, isNotEmpty);
    expect(c.open.length, lessThan(c.ops.length));
    expect(o.all.first, c.ops.first);
    expect(o.all.last, mine);
    expect(o.isNatural(c.ops[5]), isTrue);
    expect(o.isNatural(mine), isFalse);
    // El trozo de una esfera enterrada la tiene, antes que las propias.
    final buried = c.ops.firstWhere((op) => !c.open.contains(op));
    final k = o.touched(buried).first;
    expect(o.chunks, contains(k));
    // Preguntar por uno da lo mismo que armar el conjunto entero.
    for (final x in [...o.chunks, for (var i = 1; i < 400; i++) k + i]) {
      expect(o.hasOps(x), o.chunks.contains(x));
    }
    expect(o.opsFor(k), contains(buried));
    // El guardado no las lleva; cargar no las borra.
    final j = o.toJson();
    expect((j['ops']! as List).length, 1);
    o.loadJson(j);
    expect(o.natural.length, c.ops.length);
    // La hierba: la boca sí, lo enterrado no.
    final m = c.open.first;
    expect(o.bareAt(m.center), isTrue);
    final b = buried.center;
    final far = DigOps(sea)..setNatural([buried]);
    expect(far.bareAt(b), isFalse);
    expect(far.nearest(b), isEmpty);
    expect(far.isEmpty, isFalse);
    o.clear();
    expect(o.natural, isEmpty);
  });

  test('el índice del pasto se arma por partes: igual que de cero y sin '
      'tirones al llegar cuevas (rendimiento, 2026-12-14)', () {
    final o = DigOps(sea);
    final rnd = math.Random(3);
    // Puntos de prueba alrededor de las bocas y de lo picado.
    final probes = <Vector3>[];
    for (final c in caves.take(4)) {
      for (final m in c.open.take(20)) {
        for (var i = 0; i < 6; i++) {
          probes.add(m.center +
              Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
                      rnd.nextDouble() - 0.5) *
                  (m.radius * 3));
        }
      }
    }
    final mine = DigOp.carve(caves.first.open.first.center + Vector3(0, 0.5, 0));
    List<bool> answers() => [for (final p in probes) o.bareAt(p)];
    List<bool> fresh() {
      o.rebuildBare();
      return answers();
    }

    // Armado una vez, después solo lo que entra o sale.
    o.setNatural(caves[0].ops, open: caves[0].open);
    answers();
    var worst = 0;
    for (var n = 1; n <= 4; n++) {
      final ops = [for (final c in caves.take(n)) ...c.ops];
      final open = {for (final c in caves.take(n)) ...c.open};
      final changed = o.setNatural(ops, open: open);
      expect(changed.length, caves[n - 1].open.length - (n == 1 ? caves[0].open.length : 0));
      final sw = Stopwatch()..start();
      final inc = answers();
      worst = math.max(worst, sw.elapsedMicroseconds);
      expect(inc, fresh());
    }
    o.push(mine);
    o.pushPending('a-1', DigOp.carve(probes.first));
    expect(answers(), fresh());
    // Al confirmarse, la pendiente sale del índice y entra la numerada.
    o.confirm(1, DigOp.carve(probes.first), id: 'a-1');
    expect(answers(), fresh());
    // Se van las cuevas: sus bocas salen.
    o.setNatural(caves[1].ops, open: caves[1].open);
    expect(answers(), fresh());
    expect(worst, lessThan(20000));
  });

  test('bajo techo de roca oscurece; en un pozo abierto no', () {
    // Al aire y apenas bajo el suelo: nada.
    expect(DigOps.roofCover(100, 100, 101), 0);
    expect(DigOps.roofCover(100, 100, 99.9), 0);
    // Pozo abierto: lo de más arriba es el fondo, bajo la cámara.
    expect(DigOps.roofCover(100, 90, 91), 0);
    // Túnel: roca encima; sube suave hasta 1.
    final a = DigOps.roofCover(100, 100, 99.2);
    final b = DigOps.roofCover(100, 100, 98.5);
    expect(a, greaterThan(0));
    expect(b, greaterThan(a));
    expect(DigOps.roofCover(100, 100, 96), 1);
    // En la cueva de verdad, a media hondura.
    final c = caves.first;
    final hallAt = c.ops.indexWhere(CavernDecor.isHall);
    final mid = c.ops[(hallAt > 0 ? hallAt : c.ops.length) ~/ 2];
    final d = mid.center.normalized();
    final g = ground(d);
    double dens(double r) =>
        DigOps.densityWith(g, d.x * r, d.y * r, d.z * r, c.ops);
    final top = DigOps.surfaceBelow(dens, g + 3.6, g - 13)!;
    expect(DigOps.roofCover(g, top, mid.center.length),
        greaterThan(0.5));
  });

  test('la caverna aplanada: elipsoide de pared exacta, la esfera igual',
      () {
    final c = Vector3(0, sea - 6, 0);
    final hall = DigOp.carve(c, radius: 6, rise: 4);
    expect(hall.flattened, isTrue);
    expect(hall.rise, closeTo(4, 1e-9));
    // La pared: a 6 u de lado y a 4 u arriba y abajo.
    expect(hall.carveDistance(6, sea - 6, 0).abs(), lessThan(1e-6));
    expect(hall.carveDistance(0, sea - 2, 0).abs(), lessThan(1e-6));
    expect(hall.carveDistance(0, sea - 10, 0).abs(), lessThan(1e-6));
    // A 5 u arriba ya es piedra (una esfera de 6 la cavaba).
    expect(hall.apply(1.0, 0, sea - 1, 0, sea - 1), greaterThan(0));
    expect(hall.apply(1.0, 0, sea - 3, 0, sea - 3), lessThan(0));
    expect(hall.drop(0), closeTo(4, 1e-9));
    expect(hall.drop(6), closeTo(0, 1e-9));
    // Va y vuelve igual (al isolate de la malla).
    expect(DigOp.fromList(hall.toList()), hall);
    // Lo picado por el jugador sigue siendo esfera (plane 0).
    final hit = DigOp.carve(c, radius: 0.25);
    expect(hit.flattened, isFalse);
    expect(hit.plane, 0);
    expect(hit.carveDistance(0, sea - 5.75, 0).abs(), lessThan(1e-6));
  });
}

/// Cuántos grupos de huecos que se tocan hay en [holes].
int components(List<DigOp> holes) {
  final parent = List<int>.generate(holes.length, (i) => i);
  int find(int i) {
    while (parent[i] != i) {
      parent[i] = parent[parent[i]];
      i = parent[i];
    }
    return i;
  }

  for (var i = 0; i < holes.length; i++) {
    final a = holes[i];
    for (var j = i + 1; j < holes.length; j++) {
      final b = holes[j];
      final reach = a.radius + b.radius;
      if ((a.x - b.x).abs() > reach ||
          (a.y - b.y).abs() > reach ||
          (a.z - b.z).abs() > reach) {
        continue;
      }
      // El centro de una, adentro de la otra crecida un 90 % de la suya.
      final c = a.carveDistance(b.x, b.y, b.z) < 0.9 * b.rise ||
          b.carveDistance(a.x, a.y, a.z) < 0.9 * a.rise;
      if (c) parent[find(i)] = find(j);
    }
  }
  return {for (var i = 0; i < holes.length; i++) find(i)}.length;
}
