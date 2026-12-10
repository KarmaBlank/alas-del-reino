import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../player/domain/traveler_body.dart';

/// Qué es un nodo de recurso (`recursos.md` §2–3). Las piedras de la
/// escenografía (`rock`, §5.12) van al final: el índice viaja en los
/// pedidos y no debe cambiar.
enum NodeKind {
  tree,
  bush,
  branch,
  pebble,
  flint,
  tallGrass,
  rock,

  /// Planta que brilla de noche (`scenery_v2.md` §21); su especie
  /// (`GlowSpecies`) va en `ResourceNode.species`.
  glowPlant,
}

/// Un objeto del mundo que se puede talar o recoger. Su [id] es estable:
/// sale de la semilla y de su lugar en la rejilla (el id
/// `(parche, capa, celda)` de `scenery_v2.md` §2), igual en todas las PCs.
class ResourceNode {
  const ResourceNode({
    required this.id,
    required this.kind,
    required this.base,
    required this.up,
    this.species = 0,
    this.height = 0.1,
    this.trunkRadius = 0.05,
    this.scale = 1,
    this.hasBerries = false,
    this.stemTop = 0,
  });

  final int id;
  final NodeKind kind;

  /// Especie (pino 0, frondoso 1…; la define la escenografía). En una
  /// piedra, su variante.
  final int species;

  /// Donde toca el suelo y su "arriba".
  final Vector3 base, up;
  final double height, trunkRadius, scale;
  final bool hasBerries;

  /// Hasta dónde llega el fuste de un árbol sobre su pie (u; 0: no se
  /// sabe, se usa el alto). Lo que mide el tronco caído (§5.11.2).
  final double stemTop;

  bool get isPine => kind == NodeKind.tree && species == 0;

  /// Especie del arbusto de rama seca (`PlantKind.dryBush.index + 1`, la
  /// numeración de `nodeFromScenery`).
  static const drySpecies = 9;

  /// Arbusto de rama seca: da más ramas (§5.7).
  bool get isDryBush => kind == NodeKind.bush && species == drySpecies;

  /// Altura del golpe sobre el suelo (§5.3): a la cintura del viajero
  /// (`primera_persona.md` §2, 0,2 u) pero nunca más de un quinto del
  /// árbol.
  double get hitHeight => cutHeight(height);

  /// Altura del corte (y del tocón) de un árbol de [height] u.
  static double cutHeight(double height) =>
      math.min(TravelerBody.chopHeight, height * 0.2);

  /// Radio para apuntar (§5.1).
  double get pickRadius => switch (kind) {
        NodeKind.tree => trunkRadius,
        NodeKind.bush => 0.35 * scale,
        NodeKind.tallGrass => 0.08,
        // Una piedra: su ancho es el radio de su planta (§5.12).
        NodeKind.rock => 0.85 * scale,
        _ => 0.05,
      };
}

/// Los nodos cercanos. La escenografía (fase 2) y esta fase (ramas,
/// guijarros, matas) dan cada una los suyos.
abstract interface class ResourceNodeSource {
  /// Los nodos cuyo pie está a menos de [radius] de [p] (solo lo ya
  /// cargado; no construye nada nuevo).
  Iterable<ResourceNode> near(Vector3 p, double radius);
}

/// Junta varias fuentes.
class MergedNodeSource implements ResourceNodeSource {
  MergedNodeSource(this.sources);
  final List<ResourceNodeSource> sources;

  @override
  Iterable<ResourceNode> near(Vector3 p, double radius) sync* {
    for (final s in sources) {
      yield* s.near(p, radius);
    }
  }
}

/// Cómo está un nodo para dibujarlo (§3).
enum NodeShow { present, stump, gone, growing }

class NodePresence {
  const NodePresence(this.show, [this.growth = 1]);
  final NodeShow show;

  /// 0..1 mientras crece (escala del brote al árbol).
  final double growth;

  static const present = NodePresence(NodeShow.present);
  static const stump = NodePresence(NodeShow.stump, 0);
  static const gone = NodePresence(NodeShow.gone, 0);
}

/// Lo que la escenografía lee para no dibujar lo talado o tomado, dibujar
/// el tocón o escalar lo que vuelve a crecer.
abstract interface class NodeStateView {
  NodePresence presenceOf(int id, double worldTime);

  /// Sube con cada cambio: quien dibuja rearma solo entonces (y cada tanto
  /// para lo que crece).
  int get revision;
}

/// Ids de nodos: cara (3 bits), nivel (5), x e y del parche (20 + 20),
/// celda (10) y capa (4). Caben en un int de 64 bits.
abstract final class NodeIds {
  static int pack(int face, int level, int x, int y, int cell, int layer) =>
      ((((((face & 7) << 5 | (level & 31)) << 20 | (x & 0xFFFFF)) << 20 |
                      (y & 0xFFFFF)) <<
                  10 |
              (cell & 0x3FF)) <<
          4) |
      (layer & 15);

  static int layerOf(int id) => id & 15;
  static int cellOf(int id) => (id >> 4) & 0x3FF;
}
