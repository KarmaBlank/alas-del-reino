import '../../digging/domain/dig_materials.dart';

/// Qué clase de herramienta (`progresion_y_automatizacion.md` §2.1).
enum ToolKind { axe, pick, hoe, can }

/// Una herramienta con su tier: 0 pedernal, 1 piedra, 2 cobre, 3 hierro.
typedef ToolTier = ({String id, ToolKind kind, int tier});

/// Los tiers de herramientas de la fase A (`progresion_y_automatizacion.md`
/// §2–§2.1). Lógica pura: qué rompe cada pico, cuánto vale un golpe y qué
/// área ara o moja cada azada y regadera.
abstract final class ToolTiers {
  static const flint = 0, stone = 1, copper = 2, iron = 3;

  static const names = ['pedernal', 'piedra', 'cobre', 'hierro'];

  // Ids (los de antes no cambian: `hacha_piedra` es la de pedernal).
  static const hachaPedernal = 'hacha_piedra';
  static const hachaRoca = 'hacha_roca';
  static const hachaCobre = 'hacha_cobre';
  static const hachaHierro = 'hacha_hierro';
  static const picoPiedra = 'pico_piedra';
  static const picoCobre = 'pico_cobre';
  static const picoHierro = 'pico_hierro';
  static const azada = 'azada';
  static const azadaCobre = 'azada_cobre';
  static const azadaHierro = 'azada_hierro';
  static const regadera = 'regadera';
  static const regaderaCobre = 'regadera_cobre';
  static const regaderaHierro = 'regadera_hierro';

  static const List<ToolTier> all = [
    (id: hachaPedernal, kind: ToolKind.axe, tier: flint),
    (id: hachaRoca, kind: ToolKind.axe, tier: stone),
    (id: hachaCobre, kind: ToolKind.axe, tier: copper),
    (id: hachaHierro, kind: ToolKind.axe, tier: iron),
    (id: picoPiedra, kind: ToolKind.pick, tier: stone),
    (id: picoCobre, kind: ToolKind.pick, tier: copper),
    (id: picoHierro, kind: ToolKind.pick, tier: iron),
    (id: azada, kind: ToolKind.hoe, tier: stone),
    (id: azadaCobre, kind: ToolKind.hoe, tier: copper),
    (id: azadaHierro, kind: ToolKind.hoe, tier: iron),
    (id: regadera, kind: ToolKind.can, tier: stone),
    (id: regaderaCobre, kind: ToolKind.can, tier: copper),
    (id: regaderaHierro, kind: ToolKind.can, tier: iron),
  ];

  static final Map<String, ToolTier> _byId = {for (final t in all) t.id: t};

  static ToolTier? of(String? id) => id == null ? null : _byId[id];

  static bool isKind(String? id, ToolKind k) => of(id)?.kind == k;

  /// El tier de [id] si es de la clase [k]; si no, -1.
  static int tierOf(String? id, ToolKind k) {
    final t = of(id);
    return t == null || t.kind != k ? -1 : t.tier;
  }

  /// Golpes por árbol relativos (§2.1: 3 · 2,5 · 2 · 1,5): un golpe vale
  /// 3 / golpes del de pedernal.
  static const axePower = [1.0, 1.2, 1.5, 2.0];

  /// Velocidad de picado: un golpe vale esto de uno de piedra.
  static const pickPower = [1.0, 1.0, 1.3, 1.6];

  /// Lo que vale un golpe de [id] (1 si no es hacha ni pico).
  static double power(String? id) {
    final t = of(id);
    if (t == null) return 1;
    return switch (t.kind) {
      ToolKind.axe => axePower[t.tier],
      ToolKind.pick => pickPower[t.tier],
      _ => 1,
    };
  }

  /// El pico que hace falta para romper [m] (0: cualquiera o a mano).
  /// Con piedra se pica piedra, cobre y carbón; el hierro pide cobre; el
  /// cristal (la futura mena de ámbar, tier 4) pide hierro.
  static int needs(DigMaterial m) => switch (m) {
    DigMaterial.stone || DigMaterial.copper || DigMaterial.coal => stone,
    DigMaterial.iron => copper,
    DigMaterial.crystal => iron,
    _ => 0,
  };

  /// Si el pico [id] rompe [m]. Lo blando (tierra, arena…) se cava con
  /// cualquier pico.
  static bool canBreak(String? id, DigMaterial m) {
    final need = needs(m);
    return need == 0 || tierOf(id, ToolKind.pick) >= need;
  }

  /// El aviso cuando no puede: «Muy duro: necesitas un pico de cobre».
  static String tooHard(DigMaterial m) =>
      'Muy duro: necesitas un pico de ${names[needs(m)]}';

  /// La azada: lo que ara un clic sin arrastrar (§2.1: 1, 1×3, 3×3) y el
  /// lado máximo del rectángulo al arrastrar (`granja.md` §4.2).
  static List<(int, int)> hoeStamp(String? id, (int, int) c) {
    final t = tierOf(id, ToolKind.hoe);
    final (i, j) = c;
    if (t >= iron) {
      return [
        for (var dj = -1; dj <= 1; dj++)
          for (var di = -1; di <= 1; di++) (i + di, j + dj),
      ];
    }
    if (t == copper) return [(i - 1, j), (i, j), (i + 1, j)];
    return [c];
  }

  static int hoeRectMax(String? id) => switch (tierOf(id, ToolKind.hoe)) {
    >= iron => 6,
    copper => 4,
    _ => 3,
  };

  /// La regadera: el lado del cuadro que moja una carga (3, 3, 5) y las
  /// cargas por llenado (10, 20, 20).
  static int canSide(String? id) => tierOf(id, ToolKind.can) >= iron ? 5 : 3;

  static int canCharges(String? id) =>
      tierOf(id, ToolKind.can) >= copper ? 20 : 10;

  /// El cuadro de [side] × [side] alrededor de [c].
  static List<(int, int)> square((int, int) c, int side) {
    final r = side ~/ 2;
    return [
      for (var dj = -r; dj <= r; dj++)
        for (var di = -r; di <= r; di++) (c.$1 + di, c.$2 + dj),
    ];
  }
}
