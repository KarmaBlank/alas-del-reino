import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Árboles de semilla (`recursos.md` §5.16): qué semilla da cada árbol,
/// cómo crece lo plantado y con qué id. Dart puro.
///
/// Las especies son las de los árboles de la escenografía
/// (`PlantKind` de `plant_generator.dart`): 0 árbol alto, 1 roble, 2 pino,
/// 3 abedul, 4 sauce. Aquí van por número para no depender de los datos.
abstract final class TreeSeeds {
  static const nuezBosque = 'nuez_bosque';
  static const bellota = 'bellota';
  static const pina = 'pina';
  static const samaraAbedul = 'samara_abedul';
  static const amentoSauce = 'amento_sauce';

  /// Por especie (índice de `PlantKind`): objeto y nombre.
  static const List<(String, String)> bySpecies = [
    (nuezBosque, 'Nuez del bosque'),
    (bellota, 'Bellota'),
    (pina, 'Piña'),
    (samaraAbedul, 'Sámara de abedul'),
    (amentoSauce, 'Amento de sauce'),
  ];

  /// Los ids de todas las semillas de árbol.
  static final List<String> items = [for (final s in bySpecies) s.$1];

  /// La especie (índice de `PlantKind`) de la semilla [item], o null.
  static int? speciesOf(String? item) {
    if (item == null) return null;
    for (var i = 0; i < bySpecies.length; i++) {
      if (bySpecies[i].$1 == item) return i;
    }
    return null;
  }

  /// La semilla del árbol de especie [kind] (índice de `PlantKind`).
  static String? itemOf(int kind) =>
      kind >= 0 && kind < bySpecies.length ? bySpecies[kind].$1 : null;

  /// La especie de un nodo de árbol de los recursos
  /// (`ResourceNode.species`: el pino es 0, los demás `PlantKind.index +
  /// 1`).
  static int kindOfNode(int nodeSpecies) =>
      nodeSpecies == 0 ? 2 : (nodeSpecies - 1).clamp(0, bySpecies.length - 1);

  /// Al revés: la `ResourceNode.species` de un árbol de especie [kind].
  static int nodeSpeciesOf(int kind) => kind == 2 ? 0 : kind + 1;

  /// Semillas que suelta un árbol al caer (§5.16): la mitad de las veces,
  /// 1 o 2. [roll] en 0..1.
  static int onFell(double roll) => roll < 0.25
      ? 2
      : roll < 0.5
      ? 1
      : 0;

  /// Al recoger una rama bajo la copa, 1 de cada 5 veces.
  static bool underCrown(double roll) => roll < 0.2;

  /// Hasta dónde cuenta «bajo la copa» (u, del tronco a la rama).
  static const crownReach = 3.0;
}

/// Ids de los árboles plantados: fuera del rango de la escenografía
/// (`NodeIds` usa hasta el bit 61).
abstract final class PlantedIds {
  static const base = 1 << 62;
  static int of(int n) => base + n;
  static bool isPlanted(int id) => id >= base;
}

/// Las tres etapas (§5.16).
enum TreeStage { sprout, sapling, adult }

/// Números del crecimiento (§5.16).
abstract final class PlantTuning {
  /// Segundos «de crecer» hasta el árbol entero.
  static const growSec = 1200.0;

  /// Ritmo regado y seco.
  static const wetRate = 1.0, dryRate = 0.4;

  /// Cuánto queda mojado tras regar (como la huerta, `granja.md` §4.4).
  static const wetSec = 240.0;

  /// Donde termina el brote (fracción del crecimiento).
  static const sproutEnd = 0.25;

  /// Tramo del paso entre etapas (fracción del crecimiento): el brote se
  /// achica en [sproutEnd] ± [blend] y el arbolito sube al árbol entero en
  /// el último [adultBlend].
  static const blend = 0.03, adultBlend = 0.06;

  /// Tamaño del arbolito al nacer y al final de su etapa (del árbol
  /// entero).
  static const saplingFrom = 0.25, saplingTo = 0.55;

  /// Separación mínima entre plantados y otras cosas (u).
  static const minGap = 1.5;

  /// Tope por mundo.
  static const maxPerWorld = 200;
}

/// Un árbol plantado (§5.16). Su crecimiento sale de [plantedAt] y de los
/// ratos regados ([wet]): nada avanza cuadro a cuadro, así que crece
/// aunque nadie esté cerca y todas las PCs ven lo mismo.
class PlantedTree {
  PlantedTree({
    required this.id,
    required this.kind,
    required this.position,
    required this.up,
    required this.yaw,
    required this.plantedAt,
    this.author = '',
    List<(double, double)>? wet,
  }) : wet = wet ?? [];

  final int id;

  /// Especie (índice de `PlantKind`).
  final int kind;
  final Vector3 position, up;
  final double yaw, plantedAt;
  final String author;

  /// Ratos mojado (desde, hasta), en hora del mundo.
  final List<(double, double)> wet;

  /// Segundos «de crecer» a la hora [now].
  double grown(double now) {
    final span = now - plantedAt;
    if (span <= 0) return 0;
    var wetTime = 0.0;
    for (final (a, b) in wet) {
      final lo = math.max(a, plantedAt), hi = math.min(b, now);
      if (hi > lo) wetTime += hi - lo;
    }
    wetTime = math.min(wetTime, span);
    return wetTime * PlantTuning.wetRate +
        (span - wetTime) * PlantTuning.dryRate;
  }

  /// 0..1 hasta el árbol entero.
  double growth(double now) =>
      (grown(now) / PlantTuning.growSec).clamp(0.0, 1.0);

  TreeStage stage(double now) {
    final g = growth(now);
    if (g >= 1) return TreeStage.adult;
    return g < PlantTuning.sproutEnd ? TreeStage.sprout : TreeStage.sapling;
  }

  bool isAdult(double now) => stage(now) == TreeStage.adult;

  bool wetAt(double now) => wet.any((w) => now >= w.$1 && now < w.$2);

  /// Moja desde [now] por [PlantTuning.wetSec] (junta con el rato que
  /// corre).
  void water(double now) {
    final end = now + PlantTuning.wetSec;
    if (wet.isNotEmpty && wet.last.$2 >= now) {
      final last = wet.removeLast();
      wet.add((last.$1, math.max(last.$2, end)));
    } else {
      wet.add((now, end));
    }
    // Solo los últimos 32 ratos (el resto ya está contado en el pasado
    // lejano: se junta en uno).
    if (wet.length > 32) {
      final a = wet.removeAt(0), b = wet.removeAt(0);
      wet.insert(0, (a.$1, a.$1 + (a.$2 - a.$1) + (b.$2 - b.$1)));
    }
  }

  /// Cómo se ve a [now]: el tamaño del brote (1 entero, 0 nada) y el del
  /// árbol (fracción del árbol entero; 0 nada). Sin cortes: entre etapa y
  /// etapa cambia en un tramo corto con suavizado (§5.16).
  ({double sprout, double tree}) look(double now) => lookAt(growth(now));

  static ({double sprout, double tree}) lookAt(double g) {
    const e = PlantTuning.sproutEnd, b = PlantTuning.blend;
    // El brote: nace con fundido (los primeros 5 %) y se va al pasar a
    // arbolito.
    final born = _smooth(g / 0.05);
    final sprout = born * (1 - _smooth((g - (e - b)) / (2 * b)));
    // El arbolito: nace en el mismo tramo, crece despacio y al final sube
    // al árbol entero.
    final enter = _smooth((g - (e - b)) / (2 * b));
    const a0 = 1 - PlantTuning.adultBlend;
    final k = ((g - e) / (a0 - e)).clamp(0.0, 1.0);
    var tree =
        PlantTuning.saplingFrom +
        (PlantTuning.saplingTo - PlantTuning.saplingFrom) * k;
    tree += (1 - PlantTuning.saplingTo) * _smooth((g - a0) / (1 - a0));
    return (sprout: sprout, tree: enter * tree);
  }

  static double _smooth(double x) {
    final t = x.clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  Map<String, Object?> toJson() => {
    'i': id,
    'e': kind,
    'p': [position.x, position.y, position.z],
    'u': [up.x, up.y, up.z],
    'g': yaw,
    't': plantedAt,
    'j': author,
    'w': [
      for (final (a, b) in wet) [a, b],
    ],
  };

  static PlantedTree fromJson(Map<String, Object?> j) {
    Vector3 v(Object? o) {
      final l = (o as List?) ?? const [0, 0, 0];
      return Vector3(
        (l[0] as num).toDouble(),
        (l[1] as num).toDouble(),
        (l[2] as num).toDouble(),
      );
    }

    return PlantedTree(
      id: (j['i'] as num).toInt(),
      kind: (j['e'] as num?)?.toInt() ?? 1,
      position: v(j['p']),
      up: v(j['u']),
      yaw: (j['g'] as num?)?.toDouble() ?? 0,
      plantedAt: (j['t'] as num?)?.toDouble() ?? 0,
      author: (j['j'] as String?) ?? '',
      wet: [
        for (final w in (j['w'] as List?) ?? const [])
          (((w as List)[0] as num).toDouble(), (w[1] as num).toDouble()),
      ],
    );
  }
}
