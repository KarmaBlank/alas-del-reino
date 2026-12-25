import 'dart:math' as math;

import '../../building/domain/build_materials.dart';
import '../../building/domain/building_items.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import '../../planet/domain/biome.dart';

/// De qué es un cubito (`picar.md` §3). El índice es el código que se
/// guarda: no reordenar; se agrega al final.
enum DigMaterial {
  /// Aire (picado). Código 0.
  air,

  /// La capa de arriba de las praderas y bosques: tierra con pasto.
  sod,
  soil,
  sand,
  stone,
  snow,

  /// Barro del pantano.
  mud,

  /// Arcilla: bajo la arena de la playa y el barro del pantano
  /// (`construccion.md` §5.1). Se cuece en ladrillos y tejas.
  clay,

  /// Menas en la capa de piedra (`picar.md` §14): vetas de cobre y de
  /// hierro y racimos de cristal. Nunca son la capa natural de un bioma:
  /// salen de `DigOres` donde la piedra está a la vista.
  copper,
  iron,
  crystal,

  /// Carbón de piedra: vetas negras en la roca
  /// (`progresion_y_automatizacion.md` §2). Código 11.
  coal,
}

/// Lo que se recoge y lo que se pone (`picar.md` §3).
abstract final class DigItems {
  static const pico = 'pico_piedra';
  static const tierra = 'tierra';
  static const arena = 'arena';
  static const nieve = 'nieve';
  static const barro = 'barro';

  /// Lo que dan las menas (`picar.md` §14). Los objetos los declara
  /// `estaciones.md` §2 (`MetalItems`); el cristal es el de la obra.
  static const menaCobre = 'mena_cobre';
  static const menaHierro = 'mena_hierro';
  static const cristal = BuildingItems.cristal;
  static const carbonMineral = 'carbon_mineral';

  static final List<ItemDef> all = [
    const ItemDef(pico, 'Pico de piedra', ItemKind.tool),
    // Materiales que se ponen con clic como cubitos ([blocks]); no son
    // «placeable» (esos son piezas con fantasma, `recursos.md` §7).
    const ItemDef(tierra, 'Tierra', ItemKind.material),
    const ItemDef(arena, 'Arena', ItemKind.material),
    const ItemDef(nieve, 'Nieve', ItemKind.material),
    const ItemDef(barro, 'Barro', ItemKind.material),
  ];

  /// Lo que se puede poner como cubito: el objeto y su material. La
  /// piedra (que ya existe para fogatas) también se pone.
  static const blocks = <String, DigMaterial>{
    tierra: DigMaterial.soil,
    arena: DigMaterial.sand,
    nieve: DigMaterial.snow,
    barro: DigMaterial.mud,
    Items.piedra: DigMaterial.stone,
    BuildMaterials.arcilla: DigMaterial.clay,
  };

  static bool isBlock(String id) => blocks.containsKey(id);

  /// El pico se hace a mano y se aprende al recoger piedra.
  static const List<Recipe> recipes = [
    Recipe(
      result: pico,
      ingredients: {Items.palo: 3, Items.piedra: 3, Items.fibra: 2},
      learnedBy: {Items.piedra},
      group: RecipeGroup.tools,
    ),
  ];
}

/// Reglas de cada material (Dart puro).
abstract final class DigRules {
  /// Golpes de pico para romper un cubito.
  static int hits(DigMaterial m) => switch (m) {
        DigMaterial.air => 0,
        DigMaterial.sod || DigMaterial.soil || DigMaterial.sand => 1,
        DigMaterial.snow || DigMaterial.mud || DigMaterial.clay => 1,
        DigMaterial.stone => 3,
        DigMaterial.crystal => 3,
        DigMaterial.copper => 4,
        DigMaterial.iron => 5,
        DigMaterial.coal => 3,
      };

  /// Piedra o mena: suena a piedra, no se ara, sale al picar hondo.
  static bool isRock(DigMaterial m) =>
      m == DigMaterial.stone ||
      m == DigMaterial.copper ||
      m == DigMaterial.iron ||
      m == DigMaterial.crystal ||
      m == DigMaterial.coal;

  /// Lo que da al romperse (un objeto).
  static String? yieldOf(DigMaterial m) => switch (m) {
        DigMaterial.air => null,
        DigMaterial.sod || DigMaterial.soil => DigItems.tierra,
        DigMaterial.sand => DigItems.arena,
        DigMaterial.stone => Items.piedra,
        DigMaterial.snow => DigItems.nieve,
        DigMaterial.mud => DigItems.barro,
        DigMaterial.clay => BuildMaterials.arcilla,
        DigMaterial.copper => DigItems.menaCobre,
        DigMaterial.iron => DigItems.menaHierro,
        DigMaterial.crystal => DigItems.cristal,
        DigMaterial.coal => DigItems.carbonMineral,
      };

  /// La capa de arriba **como se ve** (`granja.md` §4.2): el bioma no
  /// alcanza, porque las dunas del interior son tierra seca pintada de
  /// arena (meseta con el tinte del continente) y la nieve se pinta por
  /// altura sobre cualquier bioma. Por el color lineal [c] de la
  /// superficie: casi blanco → nieve; amarillo o tostado claro (rojo
  /// ≥ 0,3, verde 0,5–0,9 del rojo, azul ≤ 0,5 del rojo; la roca y los
  /// acantilados son más grises) → arena; si no, la capa natural de [b].
  static DigMaterial top(Biome b, LinearColor c) => looks(c) ?? natural(b, 0);

  /// Nieve o arena si el color lineal [c] de la superficie lo parece; si
  /// no, null (ver [top]).
  static DigMaterial? looks(LinearColor c) {
    final lo = math.min(c.r, math.min(c.g, c.b));
    if (lo >= 0.55 && c.b >= c.r * 0.8) return DigMaterial.snow;
    if (c.r >= 0.3 &&
        c.g >= c.r * 0.5 &&
        c.g <= c.r * 0.9 &&
        c.b <= c.r * 0.5) {
      return DigMaterial.sand;
    }
    return null;
  }

  /// El perfil del suelo **como se ve** a [depth] capas (`picar.md`,
  /// `granja.md` §4.2): donde la tierra se ve de arena ([top]) es arena
  /// hasta la capa 6 y donde se ve nevada, nieve en las 2 de arriba; lo
  /// de abajo (y lo que no es tierra) sigue el perfil de [b].
  static DigMaterial layer(Biome b, LinearColor c, int depth) {
    final n = natural(b, depth);
    // Una pared pelada en la zona nevada se ve de roca: es piedra. Con
    // nieve abajo, las bocas de las cuevas salían con un borde de dientes
    // blancos (2026-12-25).
    if (n == DigMaterial.snow && looks(c) != DigMaterial.snow) {
      return DigMaterial.stone;
    }
    if (n != DigMaterial.sod && n != DigMaterial.soil) return n;
    return switch (top(b, c)) {
      DigMaterial.sand when depth < 6 => DigMaterial.sand,
      DigMaterial.snow when depth < 2 => DigMaterial.snow,
      _ => n,
    };
  }

  /// Material natural a [depth] capas bajo la superficie (0 la de
  /// arriba) en el bioma [b]: el perfil del suelo de cada bioma.
  static DigMaterial natural(Biome b, int depth) {
    switch (b) {
      case Biome.beach:
      case Biome.deepSea:
      case Biome.shallowSea:
        return depth < 6
            ? DigMaterial.sand
            : depth < 8
                ? DigMaterial.clay
                : DigMaterial.stone;
      case Biome.meadow:
      case Biome.forest:
      case Biome.dryGrass:
      case Biome.plateau:
        return depth == 0
            ? DigMaterial.sod
            : depth < 5
                ? DigMaterial.soil
                : DigMaterial.stone;
      case Biome.coldForest:
      case Biome.tundra:
        return depth == 0
            ? DigMaterial.sod
            : depth < 3
                ? DigMaterial.soil
                : DigMaterial.stone;
      case Biome.swamp:
        return depth < 4
            ? DigMaterial.mud
            : depth < 6
                ? DigMaterial.clay
                : DigMaterial.soil;
      case Biome.hills:
        // 2 de tierra antes de la piedra (2026-12-09: el primer golpe ya
        // sacaba piedra).
        return depth == 0
            ? DigMaterial.sod
            : depth < 3
                ? DigMaterial.soil
                : DigMaterial.stone;
      case Biome.rock:
      case Biome.cliffs:
        return DigMaterial.stone;
      case Biome.snow:
        return depth < 2 ? DigMaterial.snow : DigMaterial.stone;
    }
  }

  /// La capa que deja aplanar (`picar.md` §1.1): la de arriba del lugar
  /// como se ve, sin pasto (tierra donde hay pasto).
  static DigMaterial flatTop(Biome b, LinearColor c) {
    final m = layer(b, c, 0);
    return m == DigMaterial.sod ? DigMaterial.soil : m;
  }

  /// Color lineal del cubito: [top] es el color del bioma en la superficie
  /// (el del terreno), para que el pasto de un cubito sea el del prado. La
  /// arena y la nieve que se ven ([looks]) son del color de su suelo: la
  /// duna tostada no abre un hoyo amarillo claro.
  static (double, double, double) color(DigMaterial m, LinearColor top) =>
      switch (m) {
        DigMaterial.sod => (top.r, top.g, top.b),
        DigMaterial.sand || DigMaterial.snow when looks(top) == m =>
          (top.r, top.g, top.b),
        // La piedra, la roca del terreno un poco más clara; la de antes
        // (0,46) se veía casi blanca al sol (2026-12-09, `picar.md` §3).
        DigMaterial.soil => (0.26, 0.17, 0.10),
        DigMaterial.sand => (0.78, 0.68, 0.46),
        DigMaterial.stone => (0.20, 0.185, 0.165),
        DigMaterial.snow => (0.92, 0.94, 0.97),
        DigMaterial.mud => (0.24, 0.19, 0.12),
        DigMaterial.clay => (0.42, 0.24, 0.15),
        // Las menas, bien distintas de la piedra (0,20) a la luz de una
        // antorcha: cobre anaranjado con verdín, hierro óxido, cristal
        // celeste claro (§14).
        DigMaterial.copper => (0.62, 0.30, 0.12),
        DigMaterial.iron => (0.40, 0.14, 0.08),
        DigMaterial.crystal => (0.55, 0.80, 0.95),
        // El carbón, casi negro con un brillo frío.
        DigMaterial.coal => (0.06, 0.06, 0.07),
        DigMaterial.air => (0, 0, 0),
      };
}
