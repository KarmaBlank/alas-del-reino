import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/plants.dart';
import '../../digging/domain/dig_materials.dart';
import '../../scenery/domain/scenery_obstacles.dart';

/// Números de la huerta (`granja.md` §3–§4).
abstract final class PlotRules {
  /// Una celda regada queda mojada esto (s del mundo), como Ecos.
  static const wetSec = 240.0;

  /// Seca crece a este ritmo; mojada, a 1 (`farming.md` §2.3 de Ecos).
  static const dryRate = 0.35;

  /// Celdas aradas por base.
  static const maxPerBase = 96;

  /// Lado máximo del rectángulo de la azada (celdas).
  static const rectMax = 6;

  /// Cargas de la regadera.
  static const canCharges = 10;

  /// Para llenar la regadera: agua a menos de esto (u).
  static const refillReach = 3.0;

  /// Alcance del rayo de la azada, la semilla y la regadera (u).
  static const reach = 6.0;

  /// Lluvia del clima que moja la huerta, y cada cuánto se mira (s).
  static const rainMin = 0.3, rainEvery = 30.0;

  /// La celda (i, j) de la grilla de la base que contiene (x, z).
  static (int, int) cellOf(double x, double z) => (
        (x / BaseRules.cell).floor(),
        (z / BaseRules.cell).floor(),
      );

  /// Centro (x, z) de la celda en el plano de la base.
  /// Lado aproximado de una tesela de hierba (2×2 cuadros del terreno
  /// más fino, ~1,2 u; `grass_v2.md`).
  static const grassTile = 1.2;

  /// Si una tesela de hierba con centro (x, z) en la grilla de la base se
  /// esconde por las celdas aradas [keys] (`granja.md` §4.2): si el
  /// centro de alguna cae dentro de la tesela. Así una sola celda arada
  /// siempre aplasta la tesela donde está.
  static bool coversTile(Iterable<int> keys, double x, double z) {
    // Toda tesela que pise la celda más de 0,1 u: la celda (0,7 u desde
    // la escala de la obra) es más de media tesela y por el centro solo
    // asomaba pasto en los bordes.
    const reach = (grassTile + BaseRules.cell) / 2 - 0.1;
    for (final k in keys) {
      final (i, j) = unkey(k);
      final (cx, cz) = center(i, j);
      if ((cx - x).abs() < reach && (cz - z).abs() < reach) return true;
    }
    return false;
  }

  /// Si el punto (x, z) del marco de la base está a ≤ [reach] del
  /// cuadrado de alguna celda arada (§4.2: picar no deja el cantero
  /// colgando).
  static bool near(Iterable<int> keys, double x, double z, double reach) {
    const h = BaseRules.cell / 2;
    for (final k in keys) {
      final (i, j) = unkey(k);
      final (cx, cz) = center(i, j);
      final dx = math.max((cx - x).abs() - h, 0.0);
      final dz = math.max((cz - z).abs() - h, 0.0);
      if (dx * dx + dz * dz <= reach * reach) return true;
    }
    return false;
  }

  /// La huerta no se ara en pendiente fuerte (§4.2): más de 15° de caída
  /// o una celda torcida (sus cuatro esquinas a más de 0,03 u de un
  /// plano, en una loma muy curva). Así el bancal y su borde, que siguen
  /// el suelo de esquina a esquina, no flotan.
  static const maxSlope = 15 * math.pi / 180, maxTwist = 0.03;

  /// Si la celda con sus esquinas a esas alturas (sur-oeste, sur-este,
  /// norte-oeste, norte-este; en u) es muy empinada.
  static bool tooSteep(double sw, double se, double nw, double ne) {
    const c = BaseRules.cell;
    final gx = ((se + ne) - (sw + nw)) / (2 * c);
    final gz = ((nw + ne) - (sw + se)) / (2 * c);
    final slope = math.atan(math.sqrt(gx * gx + gz * gz));
    final twist = ((sw + ne) - (se + nw)).abs() / 4;
    return slope > maxSlope || twist > maxTwist;
  }

  /// Alto que se pisa sobre una celda arada (§6.1): el bancal de tierra
  /// (`FarmMeshes.soilTop`, 0,04 u) y algo de los lomos; los pies no se
  /// hunden en la huerta. Las plantas no chocan.
  static const bedTop = 0.05;

  /// La capa de tierra que se pone sobre arena o nieve (§4.2): una
  /// esfera del pico ancha y baja (radio, alto máximo en u) en el centro
  /// de la celda. Sube el suelo ≤ 0,12 u y lo de encima es tierra hasta
  /// ~0,4 u del centro.
  static const soilRadius = 0.6, soilAmount = 0.12;

  /// Por qué no se ara un suelo cuya capa de arriba es [top] (§4.2):
  /// arena, nieve y piedra piden tierra encima (sumada con el pico). null: se ara.
  static String? groundProblem(DigMaterial top) => switch (top) {
        DigMaterial.sand => 'Arena: pon tierra para arar',
        DigMaterial.snow => 'Nieve: pon tierra para arar',
        // El fondo de un hoyo en la piedra (`picar.md` §3.1); lo aplanado
        // queda de tierra y se ara.
        DigMaterial.stone ||
        DigMaterial.copper ||
        DigMaterial.iron ||
        DigMaterial.crystal =>
          'Piedra: pon tierra para arar',
        _ => null,
      };

  static (double, double) center(int i, int j) =>
      ((i + 0.5) * BaseRules.cell, (j + 0.5) * BaseRules.cell);

  /// El rectángulo de la azada de [a] a [b], recortado a [rectMax] de
  /// lado desde [a] (la esquina donde empezó el arrastre).
  /// [max]: el lado máximo (la azada lo pide según su tier,
  /// `progresion_y_automatizacion.md` §2.1).
  static List<(int, int)> rect((int, int) a, (int, int) b,
      {int max = rectMax}) {
    int clampTo(int from, int to) {
      final d = to - from;
      if (d.abs() < max) return to;
      return from + d.sign * (max - 1);
    }

    final bi = clampTo(a.$1, b.$1), bj = clampTo(a.$2, b.$2);
    final i0 = math.min(a.$1, bi), i1 = math.max(a.$1, bi);
    final j0 = math.min(a.$2, bj), j1 = math.max(a.$2, bj);
    return [
      for (var j = j0; j <= j1; j++)
        for (var i = i0; i <= i1; i++) (i, j),
    ];
  }

  /// El cuadro de 3 × 3 que moja una carga de la regadera.
  static List<(int, int)> waterSquare((int, int) c) => [
        for (var dj = -1; dj <= 1; dj++)
          for (var di = -1; di <= 1; di++) (c.$1 + di, c.$2 + dj),
      ];

  /// El cuadro de 5 × 5 que moja un balde lleno volcado (§4.4): un balde
  /// rinde casi tres cargas de regadera, pero se vacía de una vez.
  static List<(int, int)> bucketSquare((int, int) c) => [
        for (var dj = -2; dj <= 2; dj++)
          for (var di = -2; di <= 2; di++) (c.$1 + di, c.$2 + dj),
      ];

  /// Clave entera estable de una celda (cabe en ±512 celdas: ±200 u).
  static int key(int i, int j) => (i + 512) * 1024 + (j + 512);
  static (int, int) unkey(int k) => (k ~/ 1024 - 512, k % 1024 - 512);

  /// Por qué la celda (i, j) de [base] no se puede arar por lo que hay
  /// construido (null: se puede). Lo del terreno (agua, pendiente) lo
  /// mira quien ara, como en la construcción.
  static String? blocked(BuildState build, int base, int i, int j) {
    final b = build.bases[base];
    if (b == null) return 'No hay base aquí';
    final (x, z) = center(i, j);
    // Sin zonas (`construccion_v3.md` §6): hasta donde llega su grilla.
    if (math.sqrt(x * x + z * z) > BaseRules.maxSpan) {
      return '${b.name} no llega tan lejos';
    }
    // Clave v2 (`construccion.md` §3): lleva el nivel; se ara bajo el
    // cielo, así que cuenta el suelo del nivel 0.
    // Un bloque del nivel 0 tapa la tierra igual (`construccion.md` §7.4).
    final floor = 'c:$i:$j:${CellLayer.floor.index}:0';
    final block = 'c:$i:$j:${CellLayer.block.index}:0';
    for (final p in build.piecesOf(base)) {
      final d = p.def;
      if (d.snap == Snap.cell) {
        if (d.layer == CellLayer.floor && p.slot == floor) {
          return 'Ahí hay un suelo';
        }
        if (d.layer == CellLayer.block && p.slot == block) {
          return 'Ahí hay un bloque';
        }
        continue;
      }
      if (d.snap == Snap.edge) continue;
      // El círculo de la pieza toca el cuadrado de la celda.
      const h = BaseRules.cell / 2;
      final dx = math.max(0.0, (p.x - x).abs() - h);
      final dz = math.max(0.0, (p.z - z).abs() - h);
      if (math.sqrt(dx * dx + dz * dz) < d.radius) {
        return 'Ahí hay ${d.name.toLowerCase()}';
      }
    }
    return null;
  }
}

/// Una celda arada (`granja.md` §4). El crecimiento sale de la hora de
/// sembrar y de los ratos mojados: nada avanza cuadro a cuadro.
class PlotState {
  PlotState({this.plant, this.plantedAt = 0, this.tilledAt = 0,
      List<(double, double)>? wet, String? plan})
      : wet = wet ?? [],
        plan = plan ?? plant;

  /// Id de la planta (null: arada y vacía).
  String? plant;
  double plantedAt;

  /// Cuándo se aró (para que la tierra entre con fundido).
  double tilledAt;

  /// Lo último que se sembró aquí (`granja.md` §9.2): queda al cosechar y
  /// Sembrar lo repone.
  String? plan;

  /// Ratos mojados [desde, hasta), en orden y sin solaparse.
  final List<(double, double)> wet;

  PlantDef? get def => plant == null ? null : Plants.of(plant!);

  /// Segundos efectivos de crecimiento a la hora [now].
  double _grown(double now) {
    var t = (now - plantedAt) * PlotRules.dryRate;
    for (final (a, b) in wet) {
      final lo = math.max(a, plantedAt), hi = math.min(b, now);
      if (hi > lo) t += (hi - lo) * (1 - PlotRules.dryRate);
    }
    return math.max(0, t);
  }

  /// 0..1 de crecida.
  double growth(double now) {
    final d = def;
    if (d == null) return 0;
    return (_grown(now) / d.growSec).clamp(0.0, 1.0);
  }

  /// 0 brote, 1 hojas, 2 botón, 3 madura (-1 vacía).
  int stage(double now) {
    if (plant == null) return -1;
    final g = growth(now);
    if (g >= 1) return 3;
    return (g * 3).floor().clamp(0, 2);
  }

  bool ripe(double now) => stage(now) == 3;

  bool wetAt(double now) => wet.any((w) => now >= w.$1 && now < w.$2);

  /// Moja desde [now] por [PlotRules.wetSec] (junta con el rato que corre).
  void water(double now) {
    final end = now + PlotRules.wetSec;
    if (wet.isNotEmpty && wet.last.$2 >= now) {
      final last = wet.removeLast();
      wet.add((last.$1, math.max(last.$2, end)));
    } else {
      wet.add((now, end));
    }
    // Lo de antes de sembrar ya no sirve (pero se guarda el rato vivo).
    final from = plant == null ? now : plantedAt;
    wet.removeWhere((w) => w.$2 < from);
  }

  void sow(String id, double now) {
    plant = id;
    plan = id;
    plantedAt = now;
    // Lo mojado antes de sembrar sigue mojando lo que queda del rato.
    wet.removeWhere((w) => w.$2 <= now);
  }

  void clear() => plant = null;

  /// Lo que da al cosechar (lo mismo que una maceta).
  static Map<String, int> harvest(PlantDef p, int roll) =>
      PotState.harvest(p, roll);

  Map<String, Object?> toJson() => {
        if (plant != null) 'p': plant,
        if (plant != null) 't': plantedAt,
        'a': tilledAt,
        if (plan != null && plan != plant) 'pl': plan,
        if (wet.isNotEmpty) 'r': [for (final w in wet) [w.$1, w.$2]],
      };

  static PlotState fromJson(Object? m) {
    if (m is! Map) return PlotState();
    final p = m['p'] as String?;
    final plan = m['pl'] as String?;
    return PlotState(
      plan: plan != null && Plants.of(plan) != null ? plan : null,
      plant: p != null && Plants.of(p) != null ? p : null,
      plantedAt: (m['t'] as num?)?.toDouble() ?? 0,
      tilledAt: (m['a'] as num?)?.toDouble() ?? 0,
      wet: [
        for (final w in (m['r'] as List?) ?? const [])
          if (w is List && w.length == 2)
            ((w[0] as num).toDouble(), (w[1] as num).toDouble()),
      ],
    );
  }
}

/// Un lado del borde de la huerta (§4.7): el de la celda (i, j) que mira
/// hacia (dx, dz) (uno de los dos es 0).
typedef BedEdge = ({int i, int j, int dx, int dz});

/// El borde bajo de tablas alrededor de la huerta (§4.7): rodea cada
/// grupo de celdas aradas que se tocan por un lado, con **una entrada**
/// de dos lados de celda (1,4 u; uno si no hay dos seguidos) en el lado
/// más cercano a la casa (el centro de la base). Sale de las celdas: no
/// se guarda y es igual en todas las PC.
abstract final class BedBorder {
  /// Alto de las tablas, y la cápsula que choca (radio y alto de su eje).
  static const height = 0.16, radius = 0.045, axisY = 0.07;

  static const _dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];

  /// Las cápsulas que chocan (`Obstacle`) de los lados con tabla de
  /// [cells]: cada una a lo largo de su lado, a [axisY] sobre el suelo.
  /// [frame] da el punto del suelo en el medio del lado, la dirección del
  /// lado (por unidad de la base: con la caída de la loma) y el arriba.
  static Float32List solids(Iterable<int> cells,
      ({Vector3 at, Vector3 along, Vector3 up}) Function(BedEdge e) frame) {
    final out = <double>[];
    for (final e in of(cells).fence) {
      final f = frame(e);
      // [along] puede venir con la caída de la loma (no unitario).
      Obstacle(f.at + f.up * axisY, f.along.normalized(), radius,
              halfLength: BaseRules.cell / 2 * f.along.length)
          .writeTo(out);
    }
    return Float32List.fromList(out);
  }

  /// El punto medio (x, z) del lado [e] en la base.
  static (double, double) mid(BedEdge e) {
    final (cx, cz) = PlotRules.center(e.i, e.j);
    return (cx + e.dx * BaseRules.cell / 2, cz + e.dz * BaseRules.cell / 2);
  }

  /// Los lados con tabla y los de la entrada de las celdas [cells]
  /// (claves `PlotRules.key`), con la casa en ([homeX], [homeZ]).
  static ({List<BedEdge> fence, List<BedEdge> door}) of(Iterable<int> cells,
      {double homeX = 0, double homeZ = 0}) {
    final set = {for (final k in cells) PlotRules.unkey(k)};
    final seen = <(int, int)>{};
    final fence = <BedEdge>[], door = <BedEdge>[];
    final sorted = set.toList()
      ..sort((a, b) => a.$1 != b.$1 ? a.$1 - b.$1 : a.$2 - b.$2);
    for (final start in sorted) {
      if (!seen.add(start)) continue;
      // Un grupo: las celdas que se tocan por un lado.
      final group = <(int, int)>[start];
      for (var q = 0; q < group.length; q++) {
        final (i, j) = group[q];
        for (final (dx, dz) in _dirs) {
          final n = (i + dx, j + dz);
          if (set.contains(n) && seen.add(n)) group.add(n);
        }
      }
      final outer = <BedEdge>[
        for (final (i, j) in group)
          for (final (dx, dz) in _dirs)
            if (!set.contains((i + dx, j + dz))) (i: i, j: j, dx: dx, dz: dz),
      ];
      double far(double x, double z) =>
          (x - homeX) * (x - homeX) + (z - homeZ) * (z - homeZ);
      int rank(BedEdge e) =>
          PlotRules.key(e.i, e.j) * 4 + _dirs.indexOf((e.dx, e.dz));

      // La entrada: dos lados seguidos del mismo costado (1,4 u: pasa una
      // montura grande), el par más cercano a la casa; si no hay pares, el
      // lado más cercano.
      final outerSet = outer.toSet();
      final pairs = <(BedEdge, BedEdge)>[
        for (final e in outer)
          if (e.dx != 0 &&
              outerSet.contains((i: e.i, j: e.j + 1, dx: e.dx, dz: e.dz)))
            (e, (i: e.i, j: e.j + 1, dx: e.dx, dz: e.dz))
          else if (e.dz != 0 &&
              outerSet.contains((i: e.i + 1, j: e.j, dx: e.dx, dz: e.dz)))
            (e, (i: e.i + 1, j: e.j, dx: e.dx, dz: e.dz)),
      ];
      double pairFar((BedEdge, BedEdge) p) {
        final (x0, z0) = mid(p.$1);
        final (x1, z1) = mid(p.$2);
        return far((x0 + x1) / 2, (z0 + z1) / 2);
      }

      final Set<BedEdge> open;
      if (pairs.isNotEmpty) {
        pairs.sort((a, b) {
          final d = pairFar(a).compareTo(pairFar(b));
          return d != 0 ? d : rank(a.$1) - rank(b.$1);
        });
        open = {pairs.first.$1, pairs.first.$2};
      } else {
        double one(BedEdge e) {
          final (x, z) = mid(e);
          return far(x, z);
        }

        outer.sort((a, b) {
          final d = one(a).compareTo(one(b));
          return d != 0 ? d : rank(a) - rank(b);
        });
        open = {outer.first};
      }
      for (final e in outer) {
        (open.contains(e) ? door : fence).add(e);
      }
    }
    return (fence: fence, door: door);
  }
}
