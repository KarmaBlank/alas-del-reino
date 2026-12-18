import '../../building/domain/build_materials.dart';
import '../../building/domain/plants.dart';
import '../../combat/domain/combat_items.dart';
import '../../creatures/domain/creature_family.dart';
import '../../digging/domain/dig_materials.dart';
import '../../farm/domain/farm_items.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../liquid/domain/liquid_items.dart';

/// Lo que trae la mochila en `--prueba` (`guia.md` §6), en orden: las 8
/// primeras van a la barra. Todas las herramientas, materiales de obra,
/// semillas, cebo (la comida de los animales de granja) y algo de cada
/// cosa para armar; material de obra para cualquier plano.
abstract final class TestKit {
  static const List<(String, int)> hotbar = [
    (Items.hacha, 1),
    (DigItems.pico, 1),
    (BuildMaterials.martillo, 1),
    (FarmItems.azada, 1),
    (FarmItems.regadera, 1),
    (CombatItems.espada, 1),
    (Items.antorcha, 1),
    (LiquidItems.balde, 1),
  ];

  /// Las semillas comunes (las que se ven crecer rápido).
  static final List<String> seeds = [
    for (final p in Plants.all.take(5)) p.seed,
  ];

  static final List<(String, int)> bag = [
    (Items.cana, 1),
    (CombatItems.arco, 1),
    (CombatItems.flecha, 30),
    // Las armas de `combate.md` §17 (los hechizos activos, §17.8, se
    // conocen en `--prueba` sin pergaminos: no cabían).
    (CombatItems.espadaEscudo, 1),
    (CombatItems.mandoble, 1),
    (CombatItems.baston, 1),
    (CombatItems.varita, 1),
    (FarmItems.jaula, 3),
    (FarmItems.dardo, 20),
    (Items.fogata, 3),
    // Con sobra para cualquier plano del juego entero, con su cimiento
    // (`construccion.md` §9.1, §9.2; lo prueba test_kit_test.dart). Con
    // el kit de v3 (troncos, cimiento de piedra también en las casas de
    // tierra) piden más madera y piedra.
    (Items.madera, 150),
    (Items.piedra, 150),
    (Items.palo, 50),
    (Items.cuerda, 20),
    (Items.fibra, 30),
    (Items.resina, 10),
    (Items.hoja, 10),
    (BuildMaterials.arcilla, 30),
    (BuildMaterials.sillar, 100),
    (BuildMaterials.ladrillo, 150),
    (BuildMaterials.teja, 30),
    (BuildMaterials.adobe, 100),
    (BuildMaterials.vidrio, 20),
    (BuildMaterials.grava, 30),
    (BuildMaterials.cemento, 20),
    (DigItems.tierra, 350),
    for (final s in seeds) (s, 10),
    // Cebo: lo que comen los animales de granja (atraer y criar).
    for (final p in Plants.all.take(5)) (p.crop, 10),
    (Items.baya, 20),
  ];

  /// La mochila de `--prueba`: tres filas más que la de siempre (40),
  /// para que entre el kit con material de obra de sobra y quede lugar
  /// para lo que se junte.
  static const bagSize = 64;

  /// Toda la mochila: barra y luego el resto.
  static List<(String, int)> get all => [...hotbar, ...bag];

  /// La criatura domada de prueba: la primera especie hecha que se
  /// monta **en tierra** (`guia.md` §6: los combos en el suelo de
  /// `combate.md` §17.10; el aire lo prueba el ave, que empieza domada).
  /// Si no hay, la primera montable; si tampoco, la primera hecha.
  static SpeciesDef companionSpecies() => codexSpecies.firstWhere(
        (s) => s.implemented && s.mount == MountKind.land,
        orElse: () => codexSpecies.firstWhere(
          (s) => s.implemented && s.rideable,
          orElse: () => codexSpecies.firstWhere((s) => s.implemented),
        ),
      );

  /// Semilla fija del genoma (siempre la misma criatura).
  static const companionSeed = 7;
}
