import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../combat/data/arrow_mesh.dart';
import '../../combat/domain/bow_tiers.dart';
import '../../combat/domain/combat_items.dart';
import '../../farm/domain/farm_items.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../map/domain/map_items.dart';
import '../../mount/data/mesh_arrays.dart';
import '../domain/planted_trees.dart';

/// Mallas procedurales de la fase 3 (`recursos.md` §5–7), facetadas y con
/// color por vértice. Todas miden en unidades del mundo (el viajero mide
/// 0,2), con el pie en el origen y +Y hacia arriba. Sin motor gráfico.
abstract final class ResourceMeshes {
  static final _bark = Vector3(0.36, 0.22, 0.12);
  static final _barkDark = Vector3(0.24, 0.14, 0.08);
  static final _wood = Vector3(0.78, 0.6, 0.38);
  static final _leather = Vector3(0.36, 0.2, 0.1);
  static final _leatherDark = Vector3(0.27, 0.15, 0.07);
  static final _stone = Vector3(0.52, 0.5, 0.46);
  static final _flint = Vector3(0.2, 0.22, 0.27);

  /// Guijarro: octaedro aplastado con algo de ruido.
  static MeshArrays pebble({bool flint = false, int seed = 0}) {
    final m = MeshArrays();
    final rng = math.Random(seed);
    final c = flint ? _flint : _stone;
    final pts = <Vector3>[
      Vector3(0, 0.035, 0),
      for (var k = 0; k < 6; k++)
        Vector3(math.cos(k * math.pi / 3) * (0.03 + rng.nextDouble() * 0.01),
            0.012 + rng.nextDouble() * 0.006,
            math.sin(k * math.pi / 3) * (0.026 + rng.nextDouble() * 0.01)),
      Vector3(0, -0.004, 0),
    ];
    for (var k = 0; k < 6; k++) {
      final a = pts[1 + k], b = pts[1 + (k + 1) % 6];
      m.tri(pts[0], b, a, c * 1.1, c, c);
      m.tri(pts[7], a, b, c * 0.7, c * 0.8, c * 0.8);
    }
    return m;
  }

  /// Rama suelta: un palo con una ramita.
  static MeshArrays branch() {
    final m = MeshArrays();
    _prism(m, Vector3(-0.08, 0.008, 0), Vector3(0.08, 0.01, 0.01), 0.008, 5,
        _bark, _barkDark);
    _prism(m, Vector3(0.02, 0.01, 0.005), Vector3(0.06, 0.02, 0.04), 0.004, 4,
        _bark, _barkDark);
    return m;
  }

  /// Mata de pasto alto: hojas largas por las dos caras.
  static MeshArrays tallGrass() {
    // Mata del mismo estilo que el prado (`grass_tiles.fmat`): briznas en
    // punta, base oscura del tono del suelo y punta clara y dorada, pero
    // más alta y tupida para que se lea (`recursos.md` §2.1). La punta
    // más alta queda en [tallGrassTop]; se mece en `CampView`.
    final m = MeshArrays();
    final c = Vector3(0.34, 0.47, 0.17);
    final base = Vector3(c.x * 0.62, c.y * 0.72, c.z * 0.8);
    final tip = c + Vector3(0.46, 0.34, 0.02) * 0.85;
    for (var k = 0; k < 16; k++) {
      final a = k * 2.4;
      final ring = k < 6 ? 0.008 : 0.022;
      final lean = 0.05 + (k % 3) * 0.025;
      final h = tallGrassTop * (0.62 + 0.38 * ((k * 7) % 5) / 4);
      final d = Vector3(math.cos(a), 0, math.sin(a));
      final side = Vector3(-d.z, 0, d.x) * 0.011;
      final root = d * ring;
      final top = d * (ring + lean) + Vector3(0, h, 0);
      m.tri2(root - side, root + side, top, base, base, tip);
    }
    return m;
  }

  /// Alto de la brizna más alta de [tallGrass] (u, antes de su escala).
  static const tallGrassTop = 0.34;

  /// Tronco: cilindro de 7 lados, de largo 1 y radio 1 en el eje Y (se
  /// escala por instancia), con anillos claros en las puntas.
  static MeshArrays log() {
    final m = MeshArrays();
    _prism(m, Vector3(0, -0.5, 0), Vector3(0, 0.5, 0), 1, 7, _bark, _barkDark,
        caps: _wood);
    return m;
  }

  /// Muesca: cuña oscura que mira a +Z (se escala por hondura).
  static MeshArrays notch() {
    final m = MeshArrays();
    final c = Vector3(0.5, 0.34, 0.18), d = Vector3(0.3, 0.2, 0.1);
    final a = Vector3(-0.5, 0, 1), b = Vector3(0.5, 0, 1);
    final top = Vector3(0, 0.6, 1), bot = Vector3(0, -0.4, 1);
    final back = Vector3(0, 0.1, 0);
    m.tri(a, top, back, c, c, d);
    m.tri(top, b, back, c, c, d);
    m.tri(b, bot, back, c, c, d);
    m.tri(bot, a, back, c, c, d);
    return m;
  }

  /// Cubito blanco de lado 1 centrado (los voxels del corte,
  /// `primera_persona.md` §5.3): el color va por instancia.
  static MeshArrays voxel() {
    final m = MeshArrays();
    _box(m, Vector3.all(-0.5), Vector3.all(0.5), Vector3.all(1),
        dark: Vector3.all(0.78));
    return m;
  }

  /// Hacha de piedra (en la mano: el mango a lo largo de −Y).
  /// Hacha de piedra (`recursos.md` §5.10): el mango a lo largo de −Y y la
  /// cabeza hacia +X con perfil de hacha: cuña gruesa atrás que se afina
  /// hasta el filo, filo curvo que sobresale arriba y abajo (más claro,
  /// tallado) y una atadura de fibra en la unión.
  static MeshArrays axe() {
    final m = MeshArrays();
    _prism(m, Vector3(0, 0.01, 0), Vector3(0, -0.075, 0), 0.0045, 5, _wood,
        _bark);
    // Silueta de la cabeza en XY, antihoraria vista desde +Z.
    final profile = [
      Vector2(-0.005, -0.081),
      Vector2(0.013, -0.077),
      Vector2(0.029, -0.094),
      Vector2(0.035, -0.081),
      Vector2(0.036, -0.068),
      Vector2(0.033, -0.053),
      Vector2(0.027, -0.044),
      Vector2(0.013, -0.061),
      Vector2(-0.005, -0.057),
    ];
    _wedge(m, profile, back: -0.005, edge: 0.036, thick: 0.0062, thin: 0.0009,
        backColor: _flint * 1.25, edgeColor: _flint * 2.3);
    // Atadura de fibra alrededor del mango, sobre la cabeza.
    final fiber = Vector3(0.62, 0.55, 0.36);
    _box(m, Vector3(-0.0062, -0.074, -0.0062), Vector3(0.0062, -0.064, 0.0062),
        fiber, dark: fiber * 0.7);
    return m;
  }

  /// Una pieza plana de silueta [profile] (convexa respecto de su centro,
  /// antihoraria vista desde +Z) cuyo grosor en Z va de [thick] en
  /// x = [back] a [thin] en x = [edge] (una cuña), con el color de
  /// [backColor] a [edgeColor].
  static void _wedge(MeshArrays m, List<Vector2> profile,
      {required double back,
      required double edge,
      required double thick,
      required double thin,
      required Vector3 backColor,
      required Vector3 edgeColor}) {
    double k(double x) => ((x - back) / (edge - back)).clamp(0.0, 1.0);
    double half(double x) => (thick + (thin - thick) * k(x)) / 2;
    Vector3 col(double x) =>
        backColor + (edgeColor - backColor) * math.pow(k(x), 3).toDouble();
    Vector3 at(Vector2 p, double side) => Vector3(p.x, p.y, side * half(p.x));
    final c = Vector2.zero();
    for (final p in profile) {
      c.add(p);
    }
    c.scale(1 / profile.length);
    for (var i = 0; i < profile.length; i++) {
      final p = profile[i], q = profile[(i + 1) % profile.length];
      final cp = col(p.x), cq = col(q.x), cc = col(c.x);
      // Caras +Z y −Z (abanico desde el centro).
      m.tri(at(c, 1), at(p, 1), at(q, 1), cc, cp, cq);
      m.tri(at(c, -1), at(q, -1), at(p, -1), cc * 0.85, cq * 0.85, cp * 0.85);
      // El borde, entre las dos caras.
      m.tri(at(p, 1), at(p, -1), at(q, -1), cp * 0.75, cp * 0.75, cq * 0.75);
      m.tri(at(p, 1), at(q, -1), at(q, 1), cp * 0.75, cq * 0.75, cq * 0.75);
    }
  }

  /// Antorcha (en la mano: el palo a lo largo de −Y, la llama arriba).
  static MeshArrays torch() {
    final m = MeshArrays();
    _prism(m, Vector3(0, 0.005, 0), Vector3(0, -0.07, 0), 0.004, 5, _wood,
        _bark);
    _prism(m, Vector3(0, -0.068, 0), Vector3(0, -0.085, 0), 0.007, 6,
        Vector3(0.55, 0.48, 0.3), Vector3(0.3, 0.26, 0.16));
    return m;
  }

  /// Fogata: círculo de piedras y leños cruzados (radio ~0,07).
  static MeshArrays campfire() {
    final m = MeshArrays();
    for (var k = 0; k < 9; k++) {
      final a = k * 2 * math.pi / 9;
      final p = pebble(seed: k);
      m.addAll(
          p,
          Matrix4.translation(Vector3(math.cos(a) * 0.065, 0, math.sin(a) * 0.065))
            ..rotateY(a)
            ..scaleByDouble(0.75, 0.9, 0.75, 1));
    }
    for (var k = 0; k < 3; k++) {
      final a = k * 2 * math.pi / 3;
      final out = Vector3(math.cos(a) * 0.045, 0.004, math.sin(a) * 0.045);
      _prism(m, out, Vector3(0, 0.035, 0), 0.007, 5, _bark, _barkDark,
          caps: _wood);
    }
    // Brasas.
    final ember = Vector3(1.0, 0.36, 0.08);
    for (var k = 0; k < 5; k++) {
      final a = k * 1.3;
      final c = Vector3(math.cos(a) * 0.02, 0.003, math.sin(a) * 0.02);
      m.tri(c + Vector3(-0.008, 0, 0), c + Vector3(0, 0.008, 0),
          c + Vector3(0.008, 0, 0), ember, ember * 1.2, ember);
    }
    return m;
  }

  /// Lecho: marco de troncos y colchón de hojas (0,24 × 0,11).
  /// Trampa (`pesca_y_cocina.md` §3.5): un marco de palos atados, una
  /// piedra plana alzada en un palo (la que cae) y un cebo. ~0,1 u.
  static MeshArrays trap() {
    final m = MeshArrays();
    const h = 0.05;
    for (final (a, b) in [
      (Vector3(-h, 0.004, -h), Vector3(h, 0.004, -h)),
      (Vector3(h, 0.004, -h), Vector3(h, 0.004, h)),
      (Vector3(h, 0.004, h), Vector3(-h, 0.004, h)),
      (Vector3(-h, 0.004, h), Vector3(-h, 0.004, -h)),
    ]) {
      _prism(m, a, b, 0.004, 5, _wood, _bark);
    }
    // El palo que sostiene la piedra.
    _prism(m, Vector3(0, 0, 0.01), Vector3(0, 0.045, -0.005), 0.0025, 4,
        _wood, _bark);
    // Piedra plana, inclinada sobre el marco.
    _box(m, Vector3(-0.045, 0.04, -0.05), Vector3(0.045, 0.05, 0.03), _stone);
    // Cebo: tres bayas.
    for (var k = 0; k < 3; k++) {
      _box(m, Vector3(-0.012 + k * 0.009, 0.004, -0.004),
          Vector3(-0.006 + k * 0.009, 0.01, 0.002), Vector3(0.7, 0.12, 0.2));
    }
    return m;
  }

  static MeshArrays bed() {
    final m = MeshArrays();
    const l = 0.12, w = 0.055;
    for (final z in [-w, w]) {
      _prism(m, Vector3(-l, 0.01, z), Vector3(l, 0.01, z), 0.01, 6, _bark,
          _barkDark, caps: _wood);
    }
    for (final x in [-l, l]) {
      _prism(m, Vector3(x, 0.014, -w - 0.01), Vector3(x, 0.014, w + 0.01),
          0.009, 6, _bark, _barkDark, caps: _wood);
    }
    final leaf = Vector3(0.3, 0.46, 0.18), leafDark = Vector3(0.2, 0.32, 0.12);
    _box(m, Vector3(-l + 0.008, 0.008, -w + 0.004),
        Vector3(l - 0.008, 0.028, w - 0.004), leaf, dark: leafDark);
    // Almohada de hojas.
    _box(m, Vector3(-l + 0.012, 0.026, -w + 0.01),
        Vector3(-l + 0.05, 0.039, w - 0.01), leaf * 1.15, dark: leaf);
    return m;
  }

  /// Llama o chispa: octaedro alargado (se dibuja sin luz).
  static MeshArrays flame() {
    final m = MeshArrays();
    final w = Vector3(1, 1, 1);
    final top = Vector3(0, 1, 0), bot = Vector3(0, -0.4, 0);
    final ring = [
      for (var k = 0; k < 4; k++)
        Vector3(math.cos(k * math.pi / 2) * 0.4, 0,
            math.sin(k * math.pi / 2) * 0.4),
    ];
    for (var k = 0; k < 4; k++) {
      final a = ring[k], b = ring[(k + 1) % 4];
      m.tri(top, b, a, w, w, w);
      m.tri(bot, a, b, w, w, w);
    }
    return m;
  }

  /// Charco de luz: disco con alfa que baja hacia el borde (radio 1), en
  /// el plano XZ. El color va en la instancia.
  static ({List<double> pos, List<double> col, List<int> idx}) lightPool(
      int segments) {
    final pos = <double>[0, 0, 0];
    final col = <double>[1, 1, 1, 1];
    for (var ring = 1; ring <= 3; ring++) {
      final r = ring / 3;
      final a = math.pow(1 - r, 2).toDouble();
      for (var k = 0; k < segments; k++) {
        final t = k * 2 * math.pi / segments;
        pos.addAll([math.cos(t) * r, 0, math.sin(t) * r]);
        col.addAll([1, 1, 1, a]);
      }
    }
    final idx = <int>[];
    for (var k = 0; k < segments; k++) {
      final n = (k + 1) % segments;
      idx.addAll([0, 1 + n, 1 + k]);
    }
    for (var ring = 0; ring < 2; ring++) {
      final o = 1 + ring * segments, p = o + segments;
      for (var k = 0; k < segments; k++) {
        final n = (k + 1) % segments;
        idx.addAll([o + k, o + n, p + k, o + n, p + n, p + k]);
      }
    }
    return (pos: pos, col: col, idx: idx);
  }

  /// Lo que se lleva en la mano y no trae su propio modelo de vista
  /// (`primera_persona.md` §4), como el hacha: el agarre en el origen, el
  /// resto a lo largo de −Y y lo ancho en +X. null si no es algo que se
  /// empuña.
  static MeshArrays? held(String id) {
    final m = MeshArrays();
    final metal = Vector3(0.62, 0.64, 0.68), metalDark = Vector3(0.4, 0.42, 0.46);
    switch (id) {
      case FarmItems.azada:
        _prism(m, Vector3(0, 0.01, 0), Vector3(0, -0.085, 0), 0.0042, 5, _wood,
            _bark);
        _box(m, Vector3(-0.003, -0.092, -0.011), Vector3(0.024, -0.083, 0.011),
            metal, dark: metalDark);
      case FarmItems.regadera:
        _prism(m, Vector3(0, 0.012, 0), Vector3(0, -0.012, 0), 0.004, 5, _wood,
            _bark);
        final tin = Vector3(0.45, 0.62, 0.55), tinDark = Vector3(0.3, 0.44, 0.38);
        _box(m, Vector3(-0.016, -0.05, -0.014), Vector3(0.016, -0.012, 0.014),
            tin, dark: tinDark);
        _prism(m, Vector3(0.016, -0.02, 0), Vector3(0.04, -0.045, 0), 0.0035,
            5, tin, tinDark);
      case CombatItems.espada:
        // De madera dura (`combate.md` §18.24): hoja de madera clara con el
        // filo más claro, guarda de madera oscura y mango de cuero.
        final hard = Vector3(0.74, 0.52, 0.3), hardDark = Vector3(0.56, 0.38, 0.2);
        final edge = Vector3(0.9, 0.76, 0.56);
        _prism(m, Vector3(0, 0.012, 0), Vector3(0, -0.012, 0), 0.0042, 5,
            _leather, _leatherDark);
        _prism(m, Vector3(0, 0.0125, 0), Vector3(0, 0.017, 0), 0.0055, 5,
            _bark, _barkDark);
        _box(m, Vector3(-0.017, -0.018, -0.0045), Vector3(0.017, -0.012, 0.0045),
            _bark, dark: _barkDark, face: _bark);
        // La hoja más ancha: en la vista se lee la cara (§18.26).
        _box(m, Vector3(-0.0062, -0.1, -0.0018), Vector3(0.0062, -0.018, 0.0018),
            hard, dark: hardDark, face: hard);
        for (final x in [-1.0, 1.0]) {
          _box(m, Vector3(x > 0 ? 0.0062 : -0.0082, -0.1, -0.0012),
              Vector3(x > 0 ? 0.0082 : -0.0062, -0.018, 0.0012), edge,
              dark: edge * 0.85, face: edge);
        }
        _prism(m, Vector3(0, -0.1, 0), Vector3(0, -0.113, 0), 0.0082, 4, edge,
            hard);
      case CombatItems.espadaEscudo:
        // La espada de la derecha (el escudo va aparte, `shield`).
        return held(CombatItems.espada);
      case CombatItems.mandoble:
        // Más larga y ancha, con mango para las dos manos (§17.2).
        // Acero claro con el filo brillante y mango de cuero (§18.24).
        final steel = Vector3(0.62, 0.68, 0.8), steelDark = Vector3(0.44, 0.49, 0.6);
        final shine = Vector3(0.88, 0.93, 1.0);
        _prism(m, Vector3(0, 0.03, 0), Vector3(0, -0.014, 0), 0.0047, 5,
            _leather, _leatherDark);
        _box(m, Vector3(-0.023, -0.021, -0.0055), Vector3(0.023, -0.014, 0.0055),
            steelDark, face: steel * 0.85);
        _box(m, Vector3(-0.0062, -0.15, -0.002), Vector3(0.0062, -0.021, 0.002),
            steel, dark: steelDark, face: steel);
        for (final x in [-1.0, 1.0]) {
          _box(m, Vector3(x > 0 ? 0.0062 : -0.0082, -0.15, -0.0013),
              Vector3(x > 0 ? 0.0082 : -0.0062, -0.021, 0.0013), shine,
              dark: shine * 0.85, face: shine);
        }
        _prism(m, Vector3(0, -0.15, 0), Vector3(0, -0.167, 0), 0.0082, 4,
            shine, steel);
      case CombatItems.baston:
        // Bastón (§17.4): largo, nudoso, con una piedra clara en la punta.
        _prism(m, Vector3(0, 0.05, 0), Vector3(0.002, -0.06, 0), 0.0038, 5,
            _bark, _barkDark);
        _prism(m, Vector3(0.002, -0.06, 0), Vector3(-0.002, -0.15, 0), 0.0034,
            5, _bark, _barkDark);
        _prism(m, Vector3(-0.002, -0.15, 0), Vector3(0.004, -0.17, 0), 0.0055,
            5, _bark, _barkDark);
        _prism(m, Vector3(0.004, -0.168, 0), Vector3(0.004, -0.186, 0), 0.0065,
            4, Vector3(0.75, 0.85, 1.0), Vector3(0.45, 0.55, 0.8));
      case CombatItems.varita:
        // Varita (§17.4): corta y fina, punta de resina.
        _prism(m, Vector3(0, 0.012, 0), Vector3(0, -0.06, 0), 0.0025, 5, _wood,
            _bark);
        _prism(m, Vector3(0, -0.06, 0), Vector3(0, -0.07, 0), 0.0032, 4,
            Vector3(0.95, 0.7, 0.3), Vector3(0.7, 0.45, 0.15));
      case CombatItems.lanza:
        _prism(m, Vector3(0, 0.03, 0), Vector3(0, -0.13, 0), 0.0035, 5, _wood,
            _bark);
        // Punta de hueso (Lanza de hueso, §18.24): marfil claro.
        _prism(m, Vector3(0, -0.128, 0), Vector3(0, -0.157, 0), 0.0065, 4,
            Vector3(0.93, 0.89, 0.78), Vector3(0.76, 0.71, 0.6));
      case CombatItems.maza:
        _prism(m, Vector3(0, 0.01, 0), Vector3(0, -0.07, 0), 0.0045, 5, _wood,
            _bark);
        _box(m, Vector3(-0.013, -0.095, -0.013), Vector3(0.013, -0.068, 0.013),
            _stone, dark: _stone * 0.7);
      case CombatItems.arco:
      case CombatItems.arcoCobre:
      case CombatItems.arcoHierro:
        // La madera del arco y la cuerda clara y con grosor: se tiene que
        // ver (§17.3). Los de tier, con sus refuerzos (§5.0.2).
        bowLimbs(m, BowTiers.of(id));
        _prism(m, bowTip(-1), bowTip(1), 0.0013, 3, Vector3(0.95, 0.92, 0.82),
            Vector3(0.8, 0.77, 0.68));
      case LiquidItems.balde:
      case LiquidItems.baldeAgua:
        // Colgado del asa (`combate.md` §18.28): el puño en el origen, en
        // lo alto del asa; la boca hacia +Y y el balde debajo. La mano lo
        // gira para que la boca quede siempre arriba (`HangPose`).
        // Abierto (`water.md` §12.4, 2026-12-10): paredes por fuera y por
        // dentro, fondo hondo y oscuro; el agua del lleno es un nodo
        // aparte ([bucketWater]) que chapotea. Antes la tapa del aro era
        // opaca y el lleno era un disco pegado encima.
        _bucketTub(m);
        // El asa de metal: medio arco de un lado de la boca al otro.
        const n = 6;
        for (var k = 0; k < n; k++) {
          Vector3 at(int i) {
            final a = math.pi * i / n;
            return Vector3(0.0205 * math.cos(a),
                -bucketRim + bucketRim * math.sin(a), 0);
          }

          _prism(m, at(k), at(k + 1), 0.0012, 4, metal, metalDark);
        }
      case Items.cana:
        _prism(m, Vector3(0, 0.015, 0), Vector3(0, -0.16, 0), 0.0028, 5, _wood,
            _bark);
      case MapItems.catalejo:
        // El catalejo (`mapa_y_marcas.md` §6): tubo de cuero y, más fino,
        // el de latón; aros en las juntas.
        final brass = Vector3(0.85, 0.68, 0.32), brassDark = Vector3(0.6, 0.45, 0.2);
        _prism(m, Vector3(0, 0.02, 0), Vector3(0, -0.04, 0), 0.011, 8,
            Vector3(0.48, 0.3, 0.18), Vector3(0.36, 0.22, 0.13));
        _prism(m, Vector3(0, -0.04, 0), Vector3(0, -0.085, 0), 0.008, 8,
            brass, brassDark);
        _prism(m, Vector3(0, 0.022, 0), Vector3(0, 0.012, 0), 0.0125, 8,
            brass, brassDark);
        _prism(m, Vector3(0, -0.036, 0), Vector3(0, -0.044, 0), 0.0115, 8,
            brass, brassDark);
      case Items.baya:
        heldBerries(m);
      case _ when TreeSeeds.speciesOf(id) != null:
        heldSeed(m, TreeSeeds.speciesOf(id)!);
      default:
        final fish = FishCatalog.byItem(id);
        if (fish == null) return null;
        heldFish(m, fish.color);
    }
    return m;
  }

  /// Una semilla de árbol en la mano (`recursos.md` §5.16), con «arriba»
  /// en −Y como lo empuñado: bellota con su capuchón, piña con escamas,
  /// sámara o amento alargados, nuez redonda. [kind]: especie
  /// (`PlantKind`).
  static void heldSeed(MeshArrays m, int kind) {
    final brown = Vector3(0.55, 0.36, 0.18), brownDark = Vector3(0.38, 0.24, 0.12);
    final cap = Vector3(0.42, 0.33, 0.2), capDark = Vector3(0.3, 0.23, 0.13);
    switch (kind) {
      case 1: // bellota
        _lathe(m, Vector3(0, -0.02, 0),
            [(-1.0, 0.0), (-0.6, 0.8), (0.1, 1.0), (0.6, 0.85), (1.0, 0.0)],
            0.014, 0.009, 0.009, brown, brownDark);
        _lathe(m, Vector3(0, -0.008, 0),
            [(-1.0, 0.0), (-0.4, 1.0), (0.6, 1.05), (1.0, 0.2)],
            0.006, 0.0105, 0.0105, cap, capDark);
        _prism(m, Vector3(0, -0.003, 0), Vector3(0, 0.004, 0), 0.0014, 4,
            capDark, capDark);
      case 2: // piña
        final scale = Vector3(0.5, 0.33, 0.17), scaleDark = Vector3(0.34, 0.21, 0.1);
        _lathe(m, Vector3(0, -0.024, 0),
            [(-1.0, 0.0), (-0.7, 0.75), (-0.1, 1.0), (0.5, 0.8), (1.0, 0.0)],
            0.022, 0.011, 0.011, scale, scaleDark);
        for (var k = 0; k < 8; k++) {
          final a = k * math.pi / 4 + (k.isEven ? 0 : 0.4);
          final y = -0.012 - 0.003 * k;
          final o = Vector3(math.cos(a) * 0.011, y, math.sin(a) * 0.011);
          _prism(m, o, o * 1.35 + Vector3(0, -0.004, 0), 0.0026, 3, scale,
              scaleDark);
        }
      case 3: // sámara de abedul: semilla con dos alas
        final wing = Vector3(0.82, 0.72, 0.5), wingDark = Vector3(0.66, 0.55, 0.36);
        _lathe(m, Vector3(0, -0.016, 0),
            [(-1.0, 0.0), (0.0, 1.0), (1.0, 0.0)], 0.008, 0.004, 0.004,
            brown, brownDark);
        for (final x in [-1.0, 1.0]) {
          final a = Vector3(0, -0.009, 0), b = Vector3(0, -0.023, 0);
          final tip = Vector3(0.017 * x, -0.018, 0.001);
          final top = Vector3(0.012 * x, -0.008, 0.001);
          m.tri(a, top, tip, wing, wing, wing);
          m.tri(a, tip, top, wingDark, wingDark, wingDark);
          m.tri(a, tip, b, wing, wing, wing);
          m.tri(a, b, tip, wingDark, wingDark, wingDark);
        }
      case 4: // amento de sauce: alargado y lanudo
        final fluff = Vector3(0.86, 0.84, 0.66), fluffDark = Vector3(0.7, 0.68, 0.5);
        _lathe(m, Vector3(0, -0.026, 0),
            [(-1.0, 0.0), (-0.7, 0.85), (0.5, 1.0), (1.0, 0.0)],
            0.024, 0.006, 0.006, fluff, fluffDark);
        _prism(m, Vector3(0, -0.002, 0), Vector3(0, 0.004, 0), 0.0013, 4,
            brownDark, brownDark);
      default: // nuez del bosque
        _lathe(m, Vector3(0, -0.016, 0),
            [(-1.0, 0.0), (-0.5, 0.9), (0.3, 1.0), (0.8, 0.7), (1.0, 0.0)],
            0.013, 0.011, 0.011, brown * 1.1, brownDark);
    }
  }

  /// Brote recién plantado (`recursos.md` §5.16): tallito con dos hojas y
  /// una más chica arriba, sobre un poco de tierra removida. Mide ~0,12 u
  /// (se dibuja a [sproutScale]).
  /// Tamaño al que se dibuja el brote (~0,22 u): se ve sobre el pasto.
  static const sproutScale = 1.9;

  static MeshArrays sprout() {
    final m = MeshArrays();
    final soil = Vector3(0.36, 0.26, 0.16), soilDark = Vector3(0.26, 0.18, 0.11);
    final stem = Vector3(0.42, 0.6, 0.25), stemDark = Vector3(0.3, 0.44, 0.18);
    final leaf = Vector3(0.38, 0.68, 0.26), leafDark = Vector3(0.26, 0.5, 0.18);
    // Montoncito de tierra.
    _lathe(m, Vector3(0, 0.004, 0), [(-1.0, 1.0), (0.0, 0.8), (1.0, 0.0)],
        0.006, 0.045, 0.045, soil, soilDark);
    _prism(m, Vector3(0, 0.005, 0), Vector3(0.004, 0.1, 0), 0.0035, 5, stem,
        stemDark);
    void blade(Vector3 base, Vector3 tip, Vector3 side) {
      final mid = (base + tip) * 0.5;
      final a = mid + side, b = mid - side;
      final lift = Vector3(0, 0.006, 0);
      m.tri(base, a + lift, tip, leaf, leaf, leaf);
      m.tri(base, tip, a + lift, leafDark, leafDark, leafDark);
      m.tri(base, tip, b + lift, leaf, leaf, leaf);
      m.tri(base, b + lift, tip, leafDark, leafDark, leafDark);
    }

    final top = Vector3(0.004, 0.1, 0);
    blade(Vector3(0.002, 0.06, 0), Vector3(0.05, 0.085, 0.01),
        Vector3(0, 0, 0.013));
    blade(Vector3(0.002, 0.06, 0), Vector3(-0.045, 0.08, -0.012),
        Vector3(0, 0, 0.012));
    blade(top, top + Vector3(0.01, 0.03, 0.02), Vector3(0.009, 0, -0.004));
    return m;
  }

  /// Las bayas en la mano (`primera_persona.md` §12.2): racimo de tres
  /// sobre el puño, con tallo y hoja. Como lo empuñado, «arriba» es −Y.
  static void heldBerries(MeshArrays m) {
    final red = Vector3(0.72, 0.1, 0.16), redDark = Vector3(0.5, 0.06, 0.1);
    final leaf = Vector3(0.3, 0.55, 0.22), leafDark = Vector3(0.2, 0.38, 0.15);
    _prism(m, Vector3(0, 0.004, 0), Vector3(0, -0.026, 0), 0.0012, 4, leaf,
        leafDark);
    for (final (c, r) in [
      (Vector3(-0.007, -0.012, 0.003), 0.0075),
      (Vector3(0.007, -0.014, -0.002), 0.007),
      (Vector3(0.0, -0.024, 0.004), 0.0068),
    ]) {
      _lathe(m, c, [(-1.0, 0.0), (-0.55, 0.85), (0.2, 1.0), (0.8, 0.6), (1.0, 0.0)],
          r, r, r, red, redDark);
    }
    // La hoja: un rombo plano junto al tallo.
    final a = Vector3(0, -0.026, 0), tip = Vector3(0.016, -0.036, 0.002);
    final s1 = Vector3(0.007, -0.027, 0.0055), s2 = Vector3(0.009, -0.035, -0.004);
    m.tri(a, s1, tip, leaf, leaf, leaf);
    m.tri(a, tip, s1, leafDark, leafDark, leafDark);
    m.tri(a, tip, s2, leaf, leaf, leaf);
    m.tri(a, s2, tip, leafDark, leafDark, leafDark);
  }

  /// Un pez en la mano (`primera_persona.md` §12.2): cuerpo en rombo de
  /// 6 lados, de lado (la cara mira ±Z, como la hoja de la espada),
  /// agarrado de la cabeza (+Y, en el puño) con la cola al frente (−Y):
  /// la aleta de la cola es lo que lo hace leer como pez. [rgb]: el lomo
  /// de la especie (`FishDef.color`); la panza, más clara.
  static void heldFish(MeshArrays m, int rgb) {
    final back = Vector3(((rgb >> 16) & 0xff) / 255, ((rgb >> 8) & 0xff) / 255,
        (rgb & 0xff) / 255);
    final belly = back + (Vector3.all(1) - back) * 0.25;
    _lathe(m, Vector3(0, -0.028, 0), [
      (-1.0, 0.22), // nace la cola
      (-0.45, 0.7),
      (0.2, 1.0),
      (0.7, 0.62),
      (1.0, 0.0), // hocico
    ], 0.03, 0.011, 0.0042, back, belly);
    // La cola: abanico en V, de los dos lados.
    final tc = back * 0.85;
    final root = Vector3(0, -0.056, 0);
    final t1 = Vector3(0.013, -0.08, 0), t2 = Vector3(-0.013, -0.08, 0);
    final notch = Vector3(0, -0.071, 0);
    for (final (a, b) in [(t1, notch), (notch, t2)]) {
      m.tri(root, a, b, tc, tc, tc);
      m.tri(root, b, a, tc, tc, tc);
    }
    // La aleta del lomo.
    final f0 = Vector3(0.0095, -0.018, 0), f1 = Vector3(0.0075, -0.04, 0);
    final f2 = Vector3(0.017, -0.034, 0);
    m.tri(f0, f1, f2, tc, tc, tc);
    m.tri(f0, f2, f1, tc, tc, tc);
    // Los ojos, de los dos lados, cerca del hocico.
    final eye = Vector3(0.05, 0.05, 0.06);
    for (final z in [-1.0, 1.0]) {
      _box(m, Vector3(0.0015, -0.007, z > 0 ? 0.0024 : -0.0036),
          Vector3(0.0045, -0.004, z > 0 ? 0.0036 : -0.0024), eye);
    }
  }

  /// Un cuerpo de revolución facetado (6 lados) alrededor de Y, centrado
  /// en [c]: [profile] son pares (y de −1 a 1, radio de 0 a 1); mide
  /// [halfLen] de largo a cada lado, [rx] de ancho en X y [rz] en Z. Las
  /// caras de +X llevan [top] y las de −X [low].
  static void _lathe(MeshArrays m, Vector3 c, List<(double, double)> profile,
      double halfLen, double rx, double rz, Vector3 top, Vector3 low) {
    const sides = 6;
    Vector3 at(int i, int k) {
      final (y, r) = profile[i];
      final a = k * 2 * math.pi / sides;
      return c + Vector3(math.cos(a) * r * rx, y * halfLen, math.sin(a) * r * rz);
    }

    for (var i = 0; i + 1 < profile.length; i++) {
      for (var k = 0; k < sides; k++) {
        final k2 = (k + 1) % sides;
        final mid = math.cos((k + 0.5) * 2 * math.pi / sides);
        final col = (top * (0.5 + 0.5 * mid) + low * (0.5 - 0.5 * mid)) *
            (i.isEven ? 1.0 : 0.92);
        final a = at(i, k), b = at(i, k2), d = at(i + 1, k), e = at(i + 1, k2);
        m.tri(a, d, b, col, col, col);
        m.tri(b, d, e, col, col, col);
      }
    }
  }

  /// Del puño a la superficie del agua del balde lleno (malla de mano):
  /// un poco bajo el borde, se ve desde casi cualquier ángulo.
  static const bucketWaterAt = bucketRim + 0.005;

  /// El radio de adentro del balde (malla de mano).
  static const bucketInner = 0.0172;

  /// El cuerpo del balde abierto: paredes de afuera (madera en duelas),
  /// el aro oscuro de la boca, paredes de adentro y el fondo de adentro
  /// más oscuros (se lee vacío de un vistazo) y la base.
  static void _bucketTub(MeshArrays m) {
    const sides = 8, ro = 0.02, ri = bucketInner, rr = 0.0215;
    final top = -bucketRim, bottom = -0.065, floor = -0.06;
    Vector3 ring(double r, int k, double y) {
      final a = k * 2 * math.pi / sides;
      return Vector3(r * math.cos(a), y, r * math.sin(a));
    }

    final inner = _bark * 0.55, innerDark = _barkDark * 0.6;
    for (var k = 0; k < sides; k++) {
      final k1 = (k + 1) % sides;
      final shade = k.isEven ? _wood : _bark;
      // Afuera.
      m.tri(ring(ro, k, top), ring(ro, k1, bottom), ring(ro, k, bottom),
          shade, shade, shade);
      m.tri(ring(ro, k, top), ring(ro, k1, top), ring(ro, k1, bottom),
          shade, shade, shade);
      // El aro de la boca (banda de afuera y la tapa hasta adentro).
      final ry = top + 0.001, rb = top - 0.004;
      m.tri(ring(rr, k, ry), ring(rr, k1, rb), ring(rr, k, rb), _bark,
          _bark, _bark);
      m.tri(ring(rr, k, ry), ring(rr, k1, ry), ring(rr, k1, rb), _bark,
          _bark, _bark);
      m.tri(ring(rr, k, ry), ring(ri, k, ry), ring(ri, k1, ry), _barkDark,
          _barkDark, _barkDark);
      m.tri(ring(rr, k, ry), ring(ri, k1, ry), ring(rr, k1, ry), _barkDark,
          _barkDark, _barkDark);
      // Adentro (mirando al centro).
      final ish = k.isEven ? inner : innerDark;
      m.tri(ring(ri, k, ry), ring(ri, k, floor), ring(ri, k1, floor), ish,
          ish, ish);
      m.tri(ring(ri, k, ry), ring(ri, k1, floor), ring(ri, k1, ry), ish,
          ish, ish);
      // El fondo de adentro y la base.
      m.tri(Vector3(0, floor, 0), ring(ri, k1, floor), ring(ri, k, floor),
          innerDark, innerDark, innerDark);
      m.tri(Vector3(0, bottom, 0), ring(ro, k, bottom), ring(ro, k1, bottom),
          _barkDark, _barkDark, _barkDark);
    }
  }

  /// El agua del balde lleno (`water.md` §12.4): un disco en el origen
  /// (arriba +Y) que va en [bucketWaterAt] bajo el puño y se ladea solo
  /// (chapoteo). Azul con un brillo claro al centro: se lee lleno.
  static MeshArrays bucketWater() {
    final m = MeshArrays();
    const sides = 10, r = bucketInner - 0.0004;
    final edge = Vector3(0.3, 0.58, 0.86), mid = Vector3(0.62, 0.84, 1.0);
    for (var k = 0; k < sides; k++) {
      final a0 = k * 2 * math.pi / sides, a1 = (k + 1) * 2 * math.pi / sides;
      final p0 = Vector3(r * math.cos(a0), 0, r * math.sin(a0));
      final p1 = Vector3(r * math.cos(a1), 0, r * math.sin(a1));
      m.tri2(Vector3.zero(), p1, p0, mid, edge, edge);
    }
    return m;
  }

  /// Medio arco y hondo de la curva (unidades de la malla de mano).
  static const bowHalf = 0.09, bowDepth = 0.022;

  /// Del puño (lo alto del asa) a la boca del balde (malla de mano).
  static const bucketRim = 0.03;

  /// Las puntas del arco: [side] 1 arriba (+Y), −1 abajo.
  static Vector3 bowTip(double side) => Vector3(-bowDepth, side * bowHalf, 0);

  /// La madera del arco (`combate.md` §18.17) en el plano XY: el **agarre
  /// en el origen** (antes era la cuerda: la mano del cuerpo tomaba la
  /// cuerda), la curva hacia +X y las puntas atrás, en [bowTip]. Sin
  /// cuerda: el cuerpo en 3.ª persona la arma hasta la mano que tira.
  ///
  /// Con [tier] de metal (§5.0.2), el tier se ve: anillos del metal en el
  /// agarre y en cada brazo, y las puntas forradas; el compuesto, además,
  /// de madera oscura.
  static MeshArrays bowLimbs([MeshArrays? into, BowTier? tier]) {
    final m = into ?? MeshArrays();
    final t = tier?.tint;
    final wood = tier != null && tier.tier >= 3 ? _bark : _wood;
    final bark = tier != null && tier.tier >= 3 ? _barkDark : _bark;
    const n = 6;
    Vector3 at(int k) {
      final t = (k / n) * 2 - 1;
      return Vector3(bowDepth * (1 - t * t) - bowDepth, t * bowHalf, 0);
    }
    for (var k = 0; k < n; k++) {
      // Más grueso en el agarre que en las puntas.
      final mid = 1 - ((k + 0.5) / n * 2 - 1).abs();
      _prism(m, at(k), at(k + 1), 0.0024 + 0.0012 * mid, 5, wood, bark);
    }
    if (t != null) {
      final metal = Vector3(t[0], t[1], t[2]);
      final dark = metal * 0.7;
      // Anillos: el agarre y un punto de cada brazo.
      for (final k in [1, 3, 5]) {
        final c = at(k), d = (at(k + 1) - at(k - 1)).normalized();
        final w = k == 3 ? 0.012 : 0.005;
        _prism(m, c - d * (w / 2), c + d * (w / 2), 0.0046, 6, metal, dark);
      }
      // Las puntas, forradas.
      for (final k in [0, n]) {
        final c = at(k), d = (at(k == 0 ? 1 : n - 1) - c).normalized();
        _prism(m, c, c + d * 0.01, 0.0034, 5, metal, dark);
      }
    }
    return m;
  }

  /// El escudo de la mano izquierda (`combate.md` §17.2): redondo y
  /// facetado, de tablas con una cruzada y el umbo de metal. Plano en XY (la
  /// cara hacia +Z), el agarre en el origen.
  static MeshArrays shield() {
    final m = MeshArrays();
    final metal = Vector3(0.74, 0.76, 0.8), metalDark = Vector3(0.52, 0.54, 0.6);
    // El borde de metal: un octógono apenas más grande, detrás de la
    // madera (§18.24).
    _prism(m, Vector3(0, 0, -0.0034), Vector3(0, 0, 0.0034), 0.0545, 8,
        metal, metalDark, caps: metalDark);
    // Las tablas, claras de las dos caras.
    _prism(m, Vector3(0, 0, -0.004), Vector3(0, 0, 0.004), 0.05, 8, _wood,
        _bark, caps: _wood * 0.95);
    // Las juntas de las tablas (de las dos caras).
    for (final x in [-0.025, 0.0, 0.025]) {
      final h = math.sqrt(0.05 * 0.05 - x * x) * 0.92;
      for (final z in [0.004, -0.0047]) {
        _box(m, Vector3(x - 0.0009, -h, z), Vector3(x + 0.0009, h, z + 0.0007),
            _barkDark, face: _barkDark);
      }
    }
    // Una tabla cruzada, el umbo al frente y la correa de cuero detrás.
    _box(m, Vector3(-0.046, -0.006, 0.0047), Vector3(0.046, 0.006, 0.006),
        _bark, face: _bark);
    _prism(m, Vector3(0, 0, 0.004), Vector3(0, 0, 0.013), 0.012, 6, metal,
        metalDark, caps: metal);
    _box(m, Vector3(-0.014, -0.0045, -0.0062), Vector3(0.014, 0.0045, -0.004),
        _leather, face: _leather);
    return m;
  }

  /// El objeto [id] suelto en el suelo (o en la mano, para la barra).
  static MeshArrays item(String id) {
    switch (id) {
      case Items.madera:
        final m = MeshArrays();
        m.addAll(log(),
            Matrix4.translation(Vector3(0, 0.018, 0))
              ..rotateZ(math.pi / 2)
              ..scaleByDouble(0.018, 0.07, 0.018, 1));
        return m;
      case Items.palo:
        return branch();
      case Items.hoja:
        final m = MeshArrays();
        final g = Vector3(0.3, 0.52, 0.2), d = Vector3(0.2, 0.36, 0.12);
        for (var k = 0; k < 3; k++) {
          final a = k * 2.1;
          final dir = Vector3(math.cos(a), 0, math.sin(a));
          final side = Vector3(-dir.z, 0, dir.x) * 0.018;
          final tip = dir * 0.06 + Vector3(0, 0.012, 0);
          final mid = dir * 0.03 + Vector3(0, 0.008, 0);
          m.tri2(Vector3(0, 0.004, 0), mid + side, tip, g, g, d);
          m.tri2(Vector3(0, 0.004, 0), tip, mid - side, g, d, g);
        }
        return m;
      case Items.fibra:
        final m = MeshArrays()
          ..addAll(tallGrass(),
              Matrix4.rotationZ(math.pi / 2.2)..scaleByDouble(0.5, 0.5, 0.5, 1));
        return m;
      case Items.piedra:
        return pebble(seed: 3);
      case Items.pedernal:
        return pebble(flint: true, seed: 5);
      case Items.carbon:
        return _tint(pebble(seed: 7), Vector3(0.16, 0.14, 0.13));
      case Items.resina:
        final m = MeshArrays()
          ..addAll(flame(),
              Matrix4.translation(Vector3(0, 0.012, 0))..scaleByDouble(0.02, 0.02, 0.02, 1));
        return _tint(m, Vector3(0.9, 0.55, 0.12));
      case Items.cuerda:
        final m = MeshArrays();
        for (var k = 0; k < 8; k++) {
          final a = k * math.pi / 4, b = (k + 1) * math.pi / 4;
          _prism(m, Vector3(math.cos(a) * 0.03, 0.006, math.sin(a) * 0.03),
              Vector3(math.cos(b) * 0.03, 0.006, math.sin(b) * 0.03), 0.005, 4,
              Vector3(0.7, 0.6, 0.38), Vector3(0.5, 0.42, 0.26));
        }
        return m;
      case Items.baya:
        final m = MeshArrays();
        for (var k = 0; k < 3; k++) {
          final p = pebble(seed: 10 + k);
          m.addAll(_tint(p, Vector3(0.75, 0.12, 0.2)),
              Matrix4.translation(Vector3(k * 0.02 - 0.02, 0, (k % 2) * 0.015))
                ..scaleByDouble(0.4, 0.6, 0.4, 1));
        }
        return m;
      case Items.hacha:
        return MeshArrays()
          ..addAll(axe(), Matrix4.rotationZ(math.pi / 2)..translateByDouble(0.0, 0.04, 0.0, 1));
      case Items.antorcha:
        return MeshArrays()
          ..addAll(torch(), Matrix4.rotationZ(math.pi / 2)..translateByDouble(0.0, 0.04, 0.0, 1));
      case Items.fogata:
        return MeshArrays()..addAll(campfire(), Matrix4.diagonal3Values(0.5, 0.5, 0.5));
      case Items.lecho:
        return MeshArrays()..addAll(bed(), Matrix4.diagonal3Values(0.4, 0.4, 0.4));
      case Items.trampa:
        return MeshArrays()..addAll(trap(), Matrix4.diagonal3Values(0.6, 0.6, 0.6));
      case MapItems.catalejo:
        final m = MeshArrays();
        _prism(m, Vector3(-0.05, 0.011, 0), Vector3(0.01, 0.011, 0), 0.011, 8,
            Vector3(0.48, 0.3, 0.18), Vector3(0.36, 0.22, 0.13));
        _prism(m, Vector3(0.01, 0.011, 0), Vector3(0.055, 0.011, 0), 0.008, 8,
            Vector3(0.85, 0.68, 0.32), Vector3(0.6, 0.45, 0.2));
        return m;
      case CombatItems.flecha:
        // Acostada en el suelo, centrada (`combate.md` §18.32): antes
        // caía el guijarro de respaldo y la flecha tirada no se veía.
        return MeshArrays()..addAll(
          ArrowMesh.build(),
          Matrix4.translation(
            Vector3(
              0,
              ArrowMesh.shaftRadius + ArrowMesh.featherHeight,
              ArrowMesh.length / 2,
            ),
          ),
        );
      case Items.cana:
        final m = MeshArrays();
        _prism(m, Vector3(-0.07, 0.006, 0), Vector3(0.07, 0.006, 0), 0.0035, 5,
            _wood, _bark);
        return m;
      default:
        return pebble(seed: 9);
    }
  }

  // ── Piezas ─────────────────────────────────────────────────────────

  /// Prisma de [sides] lados de [a] a [b] con radio [r].
  static void _prism(MeshArrays m, Vector3 a, Vector3 b, double r, int sides,
      Vector3 c, Vector3 dark, {Vector3? caps}) {
    final axis = b - a;
    final dir = axis.normalized();
    final helper =
        dir.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final u = dir.cross(helper)..normalize();
    final v = dir.cross(u)..normalize();
    final ring = [
      for (var k = 0; k < sides; k++)
        (u * math.cos(k * 2 * math.pi / sides) +
                v * math.sin(k * 2 * math.pi / sides)) *
            r,
    ];
    for (var k = 0; k < sides; k++) {
      final p = ring[k], q = ring[(k + 1) % sides];
      final shade = k.isEven ? c : dark;
      m.tri(a + p, b + q, b + p, shade, shade, shade);
      m.tri(a + p, a + q, b + q, shade, shade, shade);
    }
    final cap = caps ?? dark;
    for (var k = 0; k < sides; k++) {
      final p = ring[k], q = ring[(k + 1) % sides];
      m.tri(b, b + p, b + q, cap * 1.1, cap, cap);
      m.tri(a, a + q, a + p, cap * 1.1, cap, cap);
    }
  }

  /// Caja alineada a los ejes de [lo] a [hi], con las caras hacia afuera.
  static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c,
      {Vector3? dark, Vector3? face}) {
    final d = dark ?? c * 0.7;
    // [face]: las caras ±Z (el plano de una hoja, que es lo que se ve).
    final fz = face ?? d;
    Vector3 p(int x, int y, int z) =>
        Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    final mid = (lo + hi) * 0.5;
    void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col) {
      final n = (b - a).cross(cc - a);
      final out = (a + cc) * 0.5 - mid;
      if (n.dot(out) < 0) {
        m.tri(a, cc, b, col, col, col);
        m.tri(a, dd, cc, col, col, col);
      } else {
        m.tri(a, b, cc, col, col, col);
        m.tri(a, cc, dd, col, col, col);
      }
    }

    quad(p(0, 0, 0), p(1, 0, 0), p(1, 1, 0), p(0, 1, 0), fz * 0.92); // −Z
    quad(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1), fz); // +Z
    quad(p(0, 1, 0), p(1, 1, 0), p(1, 1, 1), p(0, 1, 1), c); // +Y
    quad(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1), d * 0.8); // −Y
    quad(p(0, 0, 0), p(0, 1, 0), p(0, 1, 1), p(0, 0, 1), d); // −X
    quad(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1), c * 0.9); // +X
  }

  static MeshArrays _tint(MeshArrays src, Vector3 color) {
    // Recolorea una malla gris a [color] conservando su sombreado.
    final out = MeshArrays();
    final pos = src.positions, idx = src.indices;
    for (var k = 0; k < idx.length; k += 3) {
      Vector3 v(int i) => Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
      out.tri(v(idx[k]), v(idx[k + 1]), v(idx[k + 2]), color, color * 0.9,
          color * 0.8);
    }
    return out;
  }
}
