import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/domain/pieces.dart';
import '../domain/culture.dart';
import '../domain/folk_house.dart';
import '../domain/village.dart';

/// Una malla en arreglos planos (cruza isolates sin copias de objetos).
class VillageMesh {
  const VillageMesh({
    required this.positions,
    required this.normals,
    required this.colors,
    required this.uvs,
    required this.indices,
  });

  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;

  int get vertexCount => positions.length ~/ 3;
  int get triangleCount => indices.length ~/ 3;
}

/// Las dos mallas de una aldea (`aldeas_y_liga.md` §10): todo lo sólido
/// fusionado (material del terreno, facetado) y las ventanas que brillan
/// de noche.
class VillageMeshes {
  const VillageMeshes(this.solid, this.windows);
  final VillageMesh solid, windows;
}

/// Arma las casas de una aldea: zócalo, paredes, techo de su cultura,
/// puerta, ventanas, toldos, estandartes, la pieza de la plaza y el
/// estadio. Corre en un isolate.
class VillageMeshBuilder {
  VillageMeshBuilder(this.planetRadius);

  final double planetRadius;

  VillageMeshes build(Village v) => buildParts(v, maxVertices: 1 << 30).first;

  /// Lo mismo en trozos de ≤ ~[maxVertices] vértices sólidos (edificios
  /// enteros, en el orden del plan): el controlador sube uno por cuadro
  /// para que llegar a una ciudad no dé un tirón (§14.6).
  List<VillageMeshes> buildParts(Village v, {int maxVertices = 4000}) {
    final culture = Culture.of(v.culture);
    final parts = <VillageMeshes>[];
    var solid = _Builder(), glow = _Builder();
    void cut() {
      parts.add(VillageMeshes(solid.finish(), glow.finish()));
      solid = _Builder();
      glow = _Builder();
    }

    final rng = math.Random(v.id * 7717 + 3);
    final (e1, e2) = v.basis;
    // Las medidas de detalle están pensadas para escala 1: cada edificio se
    // arma «chico» y su marco lo agranda × k desde su piso (§14.10).
    final k = v.scale;
    _streets(v, culture, solid);
    // Las casas de piezas las dibuja la capa de construcción (§16.7);
    // aquí, solo el brillo de sus ventanas.
    final pieceBuilt = {
      for (final p in v.plans)
        if (p.building >= 0) p.building,
    };
    for (final (index, world) in v.buildings.indexed) {
      if (pieceBuilt.contains(index)) continue;
      if (solid._count >= maxVertices) cut();
      final up = v.at(world.u, world.v, planetRadius);
      final origin = up * planetRadius;
      var f = e1 * math.cos(world.yaw) + e2 * math.sin(world.yaw);
      f = (f - up * f.dot(up))..normalize();
      final s = up.cross(f)..normalize();
      final frame = _Frame(origin, f, s, up, k: k, h0: world.floor);
      final b = world.scaledDown(k);
      final tone = 0.92 + rng.nextDouble() * 0.12;
      switch (b.kind) {
        case BuildingKind.wall:
          _wall(frame, b, culture, tone, solid);
        case BuildingKind.garden:
          _garden(frame, b, solid, rng);
        case BuildingKind.stadium:
          _stadium(frame, b, culture, solid);
        case BuildingKind.tower:
          _tower(frame, b, culture, tone, solid, glow,
              broken: v.kind == VillageKind.ruin);
        case BuildingKind.ruin:
          _ruinWalls(frame, b, culture, tone, solid, rng);
        case BuildingKind.stele:
          _stele(frame, b, solid);
        default:
          _house(frame, b, culture, tone, solid, glow, rng);
      }
    }
    for (final plan in v.plans) {
      if (plan.house != null) _planWindows(v, plan, glow);
    }
    if (v.kind != VillageKind.camp &&
        v.kind != VillageKind.ruin &&
        !v.wellPlaza) {
      final up = v.direction;
      var f = e1 - up * e1.dot(up);
      f.normalize();
      final s = up.cross(f)..normalize();
      _plaza(_Frame(up * planetRadius, f, s, up, k: k, h0: v.ground), v.ground,
          culture, solid);
    }
    cut();
    return parts;
  }

  // ---------------------------------------------------------------------

  static const _windowPieces = {
    Pieces.ventana,
    Pieces.ventanaLadrillo,
    Pieces.ventanaSillar,
    Pieces.ventanaRedonda,
  };

  /// El brillo cálido detrás de cada ventana de una casa de piezas
  /// (§16.5): un cuadro apenas adentro de la pared, mirando afuera.
  void _planWindows(Village v, FolkPlan plan, _Builder glow) {
    final f = plan.frame(v, planetRadius);
    const inset = 0.07, hw = 0.15, hh = 0.14, mid = 0.43;
    final warm = Vector3(1.0, 0.78, 0.42);
    for (final p in plan.pieces) {
      if (!_windowPieces.contains(p.type)) continue;
      // Corre a lo largo de x (giro 0 o π) o de z.
      final along = math.cos(p.yaw).abs() > 0.5;
      final nx = along ? 0.0 : p.x.sign, nz = along ? p.z.sign : 0.0;
      final cx = p.x - nx * inset, cz = p.z - nz * inset, cy = p.h + mid;
      final tx = along ? 1.0 : 0.0, tz = along ? 0.0 : 1.0;
      Vector3 at(double a, double b) =>
          f.toWorld(cx + tx * a, cz + tz * a, cy + b);
      glow.face([at(-hw, -hh), at(hw, -hh), at(hw, hh), at(-hw, hh)],
          f.east * nx + f.north * nz, warm);
    }
  }

  /// Escalones de piedra delante de la puerta cuando el suelo de enfrente
  /// queda más abajo que el piso (§14.11): uno cada ≤ 0,06 (en medidas
  /// de modelo; × k en el mundo, ~0,15 u), hasta 8.
  void _steps(_Frame fr, Building b, double from, double floor, Vector3 stone,
      _Builder out) {
    final drop = floor - b.door;
    if (drop < 0.05) return;
    final n = math.min(8, (drop / 0.06).ceil());
    final rise = drop / (n + 1);
    const run = 0.05, half = 0.075;
    final bottom = b.door - 0.06;
    for (var i = 0; i < n; i++) {
      final a0 = from + i * run;
      out.box(fr, a0 + run / 2, 0, run / 2, half, bottom,
          floor - (i + 1) * rise, stone);
    }
  }

  void _house(_Frame fr, Building b, Culture c, double tone, _Builder out,
      _Builder glow, math.Random rng) {
    final wall = _rgb(c.wall, tone), roof = _rgb(c.roof, tone);
    final trim = _rgb(c.trim, tone);
    // Zócalo de piedra (§14.11): gris piedra, apenas del tono de la pared,
    // con una hilada de remate más oscura bajo el piso.
    final plinth = _mix(_rgb(0x8f8a80, tone), wall, 0.12);
    final course = _mix(_rgb(0x6c675f, tone), plinth, 0.3);
    final big = b.kind == BuildingKind.masterHall;
    final hd = b.depth / 2, hw = b.width / 2;
    var floor = b.floor;
    if (c.roofStyle == RoofStyle.stilts) {
      // Palafito: pilotes y el piso más arriba.
      floor += 0.22;
      for (final (a, w) in [(-1, -1), (1, -1), (1, 1), (-1, 1)]) {
        out.box(fr, a * (hd - 0.04), w * (hw - 0.04), 0.03, 0.03, b.base,
            floor, trim);
      }
      out.box(fr, 0, 0, hd + 0.04, hw + 0.04, floor - 0.04, floor, trim);
    } else {
      out.box(fr, 0, 0, hd + 0.03, hw + 0.03, b.base, floor - 0.025, plinth);
      out.box(fr, 0, 0, hd + 0.045, hw + 0.045, floor - 0.025, floor, course);
      _steps(fr, b, hd + 0.045, floor, plinth, out);
    }
    final top = floor + b.height;
    out.box(fr, 0, 0, hd, hw, floor, top, wall);
    // Puerta (al frente, +f) y ventanas a los lados.
    out.box(fr, hd + 0.005, 0, 0.012, 0.07, floor, floor + b.height * 0.62,
        _rgb(0x3a2a1c, 1));
    for (var k = 0; k < b.windows; k++) {
      final side = k.isEven ? 1.0 : -1.0;
      final along = b.windows == 1 ? 0.0 : (k ~/ 2 == 0 ? -0.3 : 0.3) * hd;
      final wy = floor + b.height * 0.55;
      glow.quadFacing(fr, along, side * (hw + 0.006), wy, 0.06, 0.05,
          side > 0 ? fr.s : -fr.s, const [1.0, 0.78, 0.42]);
    }
    // Techo.
    final over = 0.07;
    switch (c.roofStyle) {
      case RoofStyle.gable:
      case RoofStyle.stilts:
        out.gable(fr, hd + over, hw + over, top, b.depth * 0.5, roof);
      case RoofStyle.hip:
        out.hip(fr, hd + over, hw + over, top, b.depth * 0.45, roof);
      case RoofStyle.pagoda:
        out.hip(fr, hd + over * 2, hw + over * 2, top, b.depth * 0.25, roof);
        out.box(fr, 0, 0, hd * 0.6, hw * 0.6, top + b.depth * 0.18,
            top + b.depth * 0.34, wall);
        out.hip(fr, hd * 0.75, hw * 0.75, top + b.depth * 0.34,
            b.depth * 0.3, roof);
      case RoofStyle.flat:
        out.box(fr, 0, 0, hd + 0.03, hw + 0.03, top, top + 0.04, roof);
        out.box(fr, 0, 0, hd * 0.95, hw * 0.95, top + 0.04, top + 0.07,
            trim);
      case RoofStyle.dome:
        out.box(fr, 0, 0, hd + 0.02, hw + 0.02, top, top + 0.04, trim);
        out.dome(fr, top + 0.04, math.min(hd, hw) * 0.9, roof);
      case RoofStyle.cone:
        out.cone(fr, top, math.max(hd, hw) * 1.25, b.height * 0.95, roof);
    }
    // Toldo del puesto de trueque y estandarte del maestro.
    if (b.kind == BuildingKind.market) {
      final awning = _rgb(b.color == 0 ? c.cloth[0] : b.color, 1);
      out.slope(fr, hd, hd + 0.32, hw * 0.9, floor + b.height * 0.8,
          floor + b.height * 0.55, awning);
      out.box(fr, hd + 0.22, 0, 0.06, hw * 0.6, floor, floor + 0.12, trim);
    }
    if (big) {
      final flag = _rgb(b.color == 0 ? c.cloth[1] : b.color, 1);
      out.box(fr, hd + 0.12, hw * 0.7, 0.015, 0.015, floor, top + 0.55, trim);
      out.box(fr, hd + 0.12, hw * 0.7 - 0.13, 0.008, 0.12, top + 0.3,
          top + 0.52, flag);
    }
  }

  /// Torre o campanario (2,5–4 u): se ve de lejos (§14.5). En las ruinas,
  /// rota, sin techo y del gris de la piedra vieja.
  void _tower(_Frame fr, Building b, Culture c, double tone, _Builder out,
      _Builder glow, {required bool broken}) {
    final hw = b.width / 2;
    final top = b.floor + b.height;
    if (broken) {
      final stone = _mix(_rgb(c.wall, tone), _rgb(0x8c9086, 1), 0.65);
      final moss = _mix(stone, _rgb(0x6f8a52, 1), 0.35);
      out.box(fr, 0, 0, hw + 0.06, hw + 0.06, b.base, b.floor + 0.3, moss);
      out.box(fr, 0, 0, hw, hw, b.floor + 0.3, top * 0.6 + b.floor * 0.4,
          stone);
      // Dos pedazos de muro más altos: la torre se partió.
      out.box(fr, hw * 0.45, -hw * 0.5, hw * 0.55, hw * 0.5,
          top * 0.6 + b.floor * 0.4, top, stone);
      out.box(fr, -hw * 0.6, hw * 0.55, hw * 0.4, hw * 0.45,
          top * 0.6 + b.floor * 0.4, top * 0.85 + b.floor * 0.15, moss);
      // Piedras caídas al pie.
      out.box(fr, hw + 0.35, hw * 0.3, 0.12, 0.1, b.floor - 0.05,
          b.floor + 0.12, stone);
      out.box(fr, -hw - 0.25, -hw * 0.6, 0.09, 0.14, b.floor - 0.05,
          b.floor + 0.09, moss);
      return;
    }
    final wall = _rgb(c.wall, tone), roof = _rgb(c.roof, tone);
    final trim = _rgb(c.trim, tone);
    out.box(fr, 0, 0, hw + 0.04, hw + 0.04, b.base, b.floor + 0.1,
        _mix(_rgb(0x8a8478, tone), wall, 0.3));
    out.box(fr, 0, 0, hw, hw, b.floor + 0.1, top, wall);
    // Cornisa y campanario con ventanas que brillan de noche.
    out.box(fr, 0, 0, hw + 0.05, hw + 0.05, top - 0.35, top - 0.28, trim);
    out.box(fr, 0, 0, hw + 0.05, hw + 0.05, top, top + 0.05, trim);
    for (final (n, side) in [(fr.f, 1.0), (-fr.f, -1.0)]) {
      glow.quadFacing(fr, side * (hw + 0.006), 0, top - 0.15, 0.08, 0.1, n,
          const [1.0, 0.78, 0.42]);
    }
    for (final (n, side) in [(fr.s, 1.0), (-fr.s, -1.0)]) {
      glow.quadFacing(fr, 0, side * (hw + 0.006), top - 0.15, 0.08, 0.1, n,
          const [1.0, 0.78, 0.42]);
    }
    final cap = top + 0.05;
    switch (c.roofStyle) {
      case RoofStyle.flat:
        for (final (a, w) in [(-1, -1), (1, -1), (1, 1), (-1, 1)]) {
          out.box(fr, a * hw * 0.75, w * hw * 0.75, hw * 0.22, hw * 0.22,
              cap, cap + 0.16, trim);
        }
      case RoofStyle.dome:
        out.dome(fr, cap, hw * 1.05, roof);
      case RoofStyle.cone:
        out.cone(fr, cap, hw * 1.4, b.width * 1.3, roof);
      case RoofStyle.pagoda:
        out.hip(fr, hw * 1.5, hw * 1.5, cap, hw * 0.5, roof);
        out.box(fr, 0, 0, hw * 0.7, hw * 0.7, cap + hw * 0.4, cap + hw * 0.8,
            wall);
        out.hip(fr, hw * 1.2, hw * 1.2, cap + hw * 0.8, hw * 0.9, roof);
      case RoofStyle.gable:
      case RoofStyle.hip:
      case RoofStyle.stilts:
        out.hip(fr, hw + 0.08, hw + 0.08, cap, b.width * 1.2, roof);
    }
    // Banderín arriba.
    final flag = _rgb(b.color == 0 ? c.cloth[0] : b.color, 1);
    final peak = cap + b.width * 1.25;
    out.box(fr, 0, 0, 0.012, 0.012, cap, peak + 0.35, trim);
    out.box(fr, 0, -0.1, 0.006, 0.09, peak + 0.2, peak + 0.34, flag);
  }

  /// Casa en ruinas (§14.3): muros rotos a distintas alturas, sin techo,
  /// y piedras caídas.
  void _ruinWalls(_Frame fr, Building b, Culture c, double tone, _Builder out,
      math.Random rng) {
    final stone = _mix(_rgb(c.wall, tone), _rgb(0x8c9086, 1), 0.65);
    final moss = _mix(stone, _rgb(0x6f8a52, 1), 0.4);
    final hd = b.depth / 2, hw = b.width / 2;
    const t = 0.035;
    out.box(fr, 0, 0, hd + 0.03, hw + 0.03, b.base, b.floor, moss);
    // Cuatro muros; cada uno, entero, partido o caído.
    final walls = [
      (hd, 0.0, t, hw),
      (-hd, 0.0, t, hw),
      (0.0, hw, hd, t),
      (0.0, -hw, hd, t),
    ];
    for (final (a, w, ha, hb) in walls) {
      final r = rng.nextDouble();
      if (r < 0.2) continue;
      final ht = b.height * (0.3 + rng.nextDouble() * 0.7);
      final col = rng.nextBool() ? stone : moss;
      if (r < 0.55) {
        // Partido: dos tramos de alturas distintas.
        final along = ha > hb;
        final half = (along ? ha : hb) / 2;
        for (final (k, f) in [(-1.0, 1.0), (1.0, 0.45)]) {
          out.box(
            fr,
            along ? a + k * half : a,
            along ? w : w + k * half,
            along ? half * 0.9 : ha,
            along ? hb : half * 0.9,
            b.floor,
            b.floor + ht * f,
            col,
          );
        }
      } else {
        out.box(fr, a, w, ha, hb, b.floor, b.floor + ht, col);
      }
    }
    // Piedras caídas.
    for (var k = 0; k < 2; k++) {
      final a = (rng.nextDouble() - 0.5) * b.depth;
      final w = (rng.nextDouble() - 0.5) * b.width;
      out.box(fr, a, w, 0.07, 0.06, b.floor - 0.03, b.floor + 0.07, stone);
    }
  }

  /// Tramo de muralla (§14.10): muro grueso con almenas.
  void _wall(_Frame fr, Building b, Culture c, double tone, _Builder out) {
    final stone = _mix(_rgb(c.wall, tone), _rgb(0x9a948a, 1), 0.5);
    final trim = _rgb(c.trim, tone);
    final hd = b.depth / 2, hw = b.width / 2;
    final top = b.floor + b.height;
    out.box(fr, 0, 0, hd + 0.02, hw, b.base, b.floor + 0.04, trim);
    out.box(fr, 0, 0, hd, hw, b.floor, top, stone);
    // Almenas.
    const n = 4;
    for (var i = 0; i < n; i++) {
      final cb = -hw + (i + 0.5) * (2 * hw / n);
      out.box(fr, 0, cb, hd, hw / n * 0.55, top, top + 0.07, stone);
    }
  }

  /// Huerta de un caserío (§14.10): tierra arada con surcos de matas.
  void _garden(_Frame fr, Building b, _Builder out, math.Random rng) {
    final soil = _rgb(0x6e5038, 1), dark = _rgb(0x553c2a, 1);
    final hd = b.depth / 2, hw = b.width / 2;
    out.box(fr, 0, 0, hd, hw, b.base, b.floor + 0.015, soil);
    const rows = 4;
    for (var r = 0; r < rows; r++) {
      final a = -hd + (r + 0.5) * (2 * hd / rows);
      out.box(fr, a, 0, hd / rows * 0.35, hw * 0.92, b.floor + 0.015,
          b.floor + 0.03, dark);
      // Matas a lo largo del surco.
      for (var m = 0; m < 6; m++) {
        final cb = -hw * 0.85 + m * (hw * 1.7 / 5);
        final green = _rgb(rng.nextBool() ? 0x5f9440 : 0x77a84a, 1);
        out.box(fr, a, cb, 0.025, 0.025, b.floor + 0.03,
            b.floor + 0.06 + rng.nextDouble() * 0.03, green);
      }
    }
    // Cerco bajo en las cuatro esquinas.
    final wood = _rgb(0x7a5a3a, 1);
    for (final (x, y) in [(-1, -1), (1, -1), (1, 1), (-1, 1)]) {
      out.box(fr, x * hd, y * hw, 0.01, 0.01, b.floor, b.floor + 0.1, wood);
    }
  }

  /// Las calles (§14.10): una cinta del color del camino que sigue el suelo
  /// (con un faldón hacia abajo para que el borde no flote).
  void _streets(Village v, Culture c, _Builder out) {
    if (v.streets.isEmpty || v.streetWidth <= 0) return;
    final top = _mix(_rgb(0xb49c78, 1), _rgb(c.trim, 1), 0.15);
    final side = _mix(top, _rgb(0x6e5a44, 1), 0.5);
    final half = v.streetWidth / 2;
    final lift = 0.04 * v.scale, skirt = 0.5 * v.scale;
    Vector3 world(double u, double w, double h) =>
        v.at(u, w, planetRadius) * (planetRadius + h);
    for (final line in v.streets) {
      final n = line.length ~/ 3;
      for (var i = 0; i < n - 1; i++) {
        final au = line[i * 3], av = line[i * 3 + 1], ah = line[i * 3 + 2];
        final bu = line[i * 3 + 3], bv = line[i * 3 + 4], bh = line[i * 3 + 5];
        final du = bu - au, dv = bv - av;
        final len = math.sqrt(du * du + dv * dv);
        if (len < 1e-6) continue;
        final su = -dv / len * half, sv = du / len * half;
        final a0 = world(au - su, av - sv, ah + lift);
        final a1 = world(au + su, av + sv, ah + lift);
        final b0 = world(bu - su, bv - sv, bh + lift);
        final b1 = world(bu + su, bv + sv, bh + lift);
        final up = v.at((au + bu) / 2, (av + bv) / 2, planetRadius);
        out.face([a0, a1, b1, b0], up, top);
        // Faldones a los dos lados.
        final sideOut = (world(au + su, av + sv, ah) - world(au, av, ah))
          ..normalize();
        for (final (p, q, o) in [(a1, b1, sideOut), (a0, b0, -sideOut)]) {
          final pd = p - up * skirt, qd = q - up * skirt;
          out.face([p, q, qd, pd], o, side);
        }
      }
    }
  }

  /// Estela con su historia grabada (§14.3): una losa sobre un zócalo.
  void _stele(_Frame fr, Building b, _Builder out) {
    final stone = _rgb(0xb8b2a2, 1), dark = _rgb(0x5c5a52, 1);
    out.box(fr, 0, 0, 0.09, 0.2, b.base, b.floor + 0.06, dark);
    out.box(fr, 0, 0, 0.04, 0.15, b.floor + 0.06, b.floor + b.height, stone);
    out.gable(fr, 0.05, 0.16, b.floor + b.height, 0.06, stone);
    // Las líneas grabadas al frente.
    for (var k = 0; k < 4; k++) {
      final y = b.floor + b.height * (0.35 + k * 0.13);
      out.box(fr, 0.041, 0, 0.002, 0.1, y, y + 0.015, dark);
    }
  }

  void _stadium(_Frame fr, Building b, Culture c, _Builder out) {
    final stone = _rgb(c.wall, 0.95), trim = _rgb(c.trim, 1);
    final sand = _rgb(0xd8c8a0, 1);
    const segs = 20;
    const rIn = 2.5, rOut = 3.1;
    for (var k = 0; k < segs; k++) {
      final a0 = k / segs * math.pi * 2, a1 = (k + 1) / segs * math.pi * 2;
      // Una entrada al frente.
      if (k == 0) continue;
      out.ringSegment(fr, a0, a1, rIn, rOut, b.base, b.floor + 0.35,
          b.floor + 0.6, k.isEven ? stone : _mix(stone, trim, 0.25));
    }
    out.disc(fr, rIn, b.floor + 0.01, sand, b.base);
  }

  void _plaza(_Frame fr, double ground, Culture c, _Builder out) {
    final stone = _rgb(0x9a948a, 1), trim = _rgb(c.trim, 1);
    final g = ground;
    switch (c.plaza) {
      case PlazaPiece.well:
        out.ringSegments(fr, 0.16, 0.22, g - 0.1, g + 0.14, stone, 8);
        out.box(fr, 0, 0.2, 0.015, 0.015, g, g + 0.4, trim);
        out.box(fr, 0, -0.2, 0.015, 0.015, g, g + 0.4, trim);
        out.gable(fr, 0.12, 0.26, g + 0.4, 0.12, _rgb(c.roof, 1));
      case PlazaPiece.fountain:
        out.ringSegments(fr, 0.3, 0.36, g - 0.1, g + 0.1, stone, 10);
        out.box(fr, 0, 0, 0.05, 0.05, g - 0.1, g + 0.35, stone);
        out.disc(fr, 0.3, g + 0.06, _rgb(0x6aa8c8, 1), g - 0.1);
      case PlazaPiece.totem:
        for (var k = 0; k < 4; k++) {
          final col = _rgb(c.cloth[k % c.cloth.length], 1);
          out.box(fr, 0, 0, 0.06 - k * 0.006, 0.06 - k * 0.006,
              g - 0.1 + k * 0.16, g + 0.06 + k * 0.16, col);
        }
      case PlazaPiece.obelisk:
        out.box(fr, 0, 0, 0.12, 0.12, g - 0.1, g + 0.06, stone);
        out.taper(fr, 0.07, 0.03, g + 0.06, g + 0.9, _rgb(c.wall, 1));
      case PlazaPiece.menhir:
        out.taper(fr, 0.09, 0.05, g - 0.1, g + 0.55, stone);
    }
  }
}

// -------------------------------------------------------------------------

/// Marco de un edificio: origen al nivel del mar, frente [f], costado
/// [s] y arriba [up] (unitarios).
class _Frame {
  _Frame(this.origin, this.f, this.s, this.up, {this.k = 1, this.h0 = 0});
  final Vector3 origin, f, s, up;

  /// Escala del edificio alrededor de su piso [h0] (§14.10).
  final double k, h0;

  Vector3 p(double a, double b, double h) =>
      origin + f * (a * k) + s * (b * k) + up * (h0 + (h - h0) * k);
}

Vector3 _rgb(int hex, double tone) {
  double lin(int c) => math.pow(c / 255, 2.2).toDouble() * tone;
  return Vector3(lin((hex >> 16) & 255), lin((hex >> 8) & 255), lin(hex & 255));
}

Vector3 _mix(Vector3 a, Vector3 b, double t) => a + (b - a) * t;

class _Builder {
  final _pos = <double>[], _nor = <double>[], _col = <double>[];
  final _uv = <double>[];
  final _idx = <int>[];

  int get _count => _pos.length ~/ 3;

  int _vertex(Vector3 p, Vector3 n, List<double> c) {
    _pos.addAll([p.x, p.y, p.z]);
    _nor.addAll([n.x, n.y, n.z]);
    _col.addAll([c[0], c[1], c[2], 1]);
    _uv.addAll([0, 0]);
    return _count - 1;
  }

  /// Un polígono plano (3 o 4 puntos) con su normal hacia [outward]: si
  /// el orden queda al revés, se da vuelta.
  void face(List<Vector3> pts, Vector3 outward, Vector3 color) {
    final n = (pts[1] - pts[0]).cross(pts[2] - pts[0]);
    if (n.length2 < 1e-14) return;
    n.normalize();
    var order = pts;
    if (n.dot(outward) < 0) {
      order = pts.reversed.toList();
      n.negate();
    }
    final c = [color.x, color.y, color.z];
    final first = _count;
    for (final p in order) {
      _vertex(p, n, c);
    }
    for (var k = 1; k < order.length - 1; k++) {
      _idx.addAll([first, first + k, first + k + 1]);
    }
  }

  /// Caja alineada al marco: centro (a, b), medias medidas (ha, hb),
  /// de la altura [h0] a [h1] (sin cara de abajo).
  void box(_Frame fr, double a, double b, double ha, double hb, double h0,
      double h1, Vector3 color) {
    Vector3 p(double x, double y, double h) => fr.p(a + x, b + y, h);
    final x0 = -ha, x1 = ha, y0 = -hb, y1 = hb;
    face([p(x0, y0, h1), p(x1, y0, h1), p(x1, y1, h1), p(x0, y1, h1)], fr.up,
        color);
    face([p(x1, y0, h0), p(x1, y1, h0), p(x1, y1, h1), p(x1, y0, h1)], fr.f,
        color);
    face([p(x0, y0, h0), p(x0, y1, h0), p(x0, y1, h1), p(x0, y0, h1)], -fr.f,
        color);
    face([p(x0, y1, h0), p(x1, y1, h0), p(x1, y1, h1), p(x0, y1, h1)], fr.s,
        color);
    face([p(x0, y0, h0), p(x1, y0, h0), p(x1, y0, h1), p(x0, y0, h1)], -fr.s,
        color);
  }

  /// Techo a dos aguas: la cumbrera corre a lo ancho (eje s).
  void gable(_Frame fr, double hd, double hw, double base, double rise,
      Vector3 color) {
    final front = [fr.p(hd, -hw, base), fr.p(hd, hw, base), fr.p(0, hw, base + rise),
      fr.p(0, -hw, base + rise)];
    final back = [fr.p(-hd, -hw, base), fr.p(-hd, hw, base),
      fr.p(0, hw, base + rise), fr.p(0, -hw, base + rise)];
    face(front, fr.f + fr.up, color);
    face(back, -fr.f + fr.up, color);
    face([fr.p(hd * 0.95, hw * 0.98, base), fr.p(-hd * 0.95, hw * 0.98, base),
      fr.p(0, hw * 0.98, base + rise)], fr.s, color);
    face([fr.p(hd * 0.95, -hw * 0.98, base), fr.p(-hd * 0.95, -hw * 0.98, base),
      fr.p(0, -hw * 0.98, base + rise)], -fr.s, color);
  }

  /// Techo a cuatro aguas (cumbrera corta).
  void hip(_Frame fr, double hd, double hw, double base, double rise,
      Vector3 color) {
    final rw = hw * 0.45;
    final top = base + rise;
    final a = fr.p(hd, -hw, base), b = fr.p(hd, hw, base);
    final c = fr.p(-hd, hw, base), d = fr.p(-hd, -hw, base);
    final r0 = fr.p(0, -rw, top), r1 = fr.p(0, rw, top);
    face([a, b, r1, r0], fr.f + fr.up, color);
    face([c, d, r0, r1], -fr.f + fr.up, color);
    face([b, c, r1], fr.s + fr.up, color);
    face([d, a, r0], -fr.s + fr.up, color);
  }

  /// Cúpula facetada.
  void dome(_Frame fr, double base, double r, Vector3 color) {
    const segs = 8, rings = 3;
    for (var i = 0; i < rings; i++) {
      final t0 = i / rings * math.pi / 2, t1 = (i + 1) / rings * math.pi / 2;
      for (var k = 0; k < segs; k++) {
        final a0 = k / segs * math.pi * 2, a1 = (k + 1) / segs * math.pi * 2;
        Vector3 p(double t, double a) => fr.p(math.cos(a) * math.cos(t) * r,
            math.sin(a) * math.cos(t) * r, base + math.sin(t) * r);
        final mid = (a0 + a1) / 2, tm = (t0 + t1) / 2;
        final out = fr.f * (math.cos(mid) * math.cos(tm)) +
            fr.s * (math.sin(mid) * math.cos(tm)) +
            fr.up * math.sin(tm);
        if (i == rings - 1) {
          face([p(t0, a0), p(t0, a1), p(t1, 0)], out, color);
        } else {
          face([p(t0, a0), p(t0, a1), p(t1, a1), p(t1, a0)], out, color);
        }
      }
    }
  }

  /// Techo cónico de paja (8 lados).
  void cone(_Frame fr, double base, double r, double rise, Vector3 color) {
    const segs = 8;
    final apex = fr.p(0, 0, base + rise);
    for (var k = 0; k < segs; k++) {
      final a0 = k / segs * math.pi * 2, a1 = (k + 1) / segs * math.pi * 2;
      final mid = (a0 + a1) / 2;
      face([
        fr.p(math.cos(a0) * r, math.sin(a0) * r, base),
        fr.p(math.cos(a1) * r, math.sin(a1) * r, base),
        apex,
      ], fr.f * math.cos(mid) + fr.s * math.sin(mid) + fr.up, color);
      // Por debajo (se ve desde cerca).
      face([
        fr.p(math.cos(a0) * r, math.sin(a0) * r, base),
        fr.p(math.cos(a1) * r, math.sin(a1) * r, base),
        fr.p(0, 0, base + 0.01),
      ], -fr.up, color * 0.6);
    }
  }

  /// Plano inclinado (toldo) que sale del frente.
  void slope(_Frame fr, double from, double to, double hw, double h0,
      double h1, Vector3 color) {
    face([fr.p(from, -hw, h0), fr.p(from, hw, h0), fr.p(to, hw, h1),
      fr.p(to, -hw, h1)], fr.up + fr.f * 0.3, color);
    face([fr.p(from, -hw, h0 - 0.01), fr.p(from, hw, h0 - 0.01),
      fr.p(to, hw, h1 - 0.01), fr.p(to, -hw, h1 - 0.01)], -fr.up, color * 0.7);
  }

  /// Tronco de pirámide (obelisco, menhir).
  void taper(_Frame fr, double r0, double r1, double h0, double h1,
      Vector3 color) {
    final lo = [fr.p(r0, -r0, h0), fr.p(r0, r0, h0), fr.p(-r0, r0, h0),
      fr.p(-r0, -r0, h0)];
    final hi = [fr.p(r1, -r1, h1), fr.p(r1, r1, h1), fr.p(-r1, r1, h1),
      fr.p(-r1, -r1, h1)];
    final outs = [fr.f, fr.s, -fr.f, -fr.s];
    for (var k = 0; k < 4; k++) {
      face([lo[k], lo[(k + 1) % 4], hi[(k + 1) % 4], hi[k]], outs[k] + fr.up * 0.1,
          color);
    }
    face([hi[0], hi[1], hi[2], hi[3]], fr.up, color);
  }

  /// Un tramo de anillo (gradas): techo inclinado hacia adentro.
  void ringSegment(_Frame fr, double a0, double a1, double rIn, double rOut,
      double h0, double hIn, double hOut, Vector3 color) {
    Vector3 p(double r, double a, double h) =>
        fr.p(math.cos(a) * r, math.sin(a) * r, h);
    final mid = (a0 + a1) / 2;
    final radial = fr.f * math.cos(mid) + fr.s * math.sin(mid);
    face([p(rIn, a0, hIn), p(rIn, a1, hIn), p(rOut, a1, hOut), p(rOut, a0, hOut)],
        fr.up - radial * 0.3, color);
    face([p(rOut, a0, h0), p(rOut, a1, h0), p(rOut, a1, hOut), p(rOut, a0, hOut)],
        radial, color);
    face([p(rIn, a0, h0), p(rIn, a1, h0), p(rIn, a1, hIn), p(rIn, a0, hIn)],
        -radial, color * 0.85);
  }

  /// Anillo cerrado (pozo, fuente).
  void ringSegments(_Frame fr, double rIn, double rOut, double h0, double h1,
      Vector3 color, int segs) {
    for (var k = 0; k < segs; k++) {
      ringSegment(fr, k / segs * math.pi * 2, (k + 1) / segs * math.pi * 2,
          rIn, rOut, h0, h1, h1, color);
    }
  }

  /// Disco plano con faldón hasta [skirt] (ruedo, agua de la fuente).
  void disc(_Frame fr, double r, double h, Vector3 color, double skirt) {
    const segs = 16;
    final c = fr.p(0, 0, h);
    for (var k = 0; k < segs; k++) {
      final a0 = k / segs * math.pi * 2, a1 = (k + 1) / segs * math.pi * 2;
      final p0 = fr.p(math.cos(a0) * r, math.sin(a0) * r, h);
      final p1 = fr.p(math.cos(a1) * r, math.sin(a1) * r, h);
      face([c, p0, p1], fr.up, color);
      final mid = (a0 + a1) / 2;
      face([p0, p1, fr.p(math.cos(a1) * r, math.sin(a1) * r, skirt),
        fr.p(math.cos(a0) * r, math.sin(a0) * r, skirt)],
          fr.f * math.cos(mid) + fr.s * math.sin(mid), color * 0.8);
    }
  }

  /// Un rectángulo vertical que mira a [normal] (ventana), centrado en
  /// (a, b) a la altura [h].
  void quadFacing(_Frame fr, double a, double b, double h, double hw,
      double hh, Vector3 normal, List<double> rgb) {
    final along = fr.f;
    final o = fr.p(a, b, h);
    face([
      o - along * hw - fr.up * hh,
      o + along * hw - fr.up * hh,
      o + along * hw + fr.up * hh,
      o - along * hw + fr.up * hh,
    ], normal, Vector3(rgb[0], rgb[1], rgb[2]));
  }

  VillageMesh finish() => VillageMesh(
    positions: Float32List.fromList(_pos),
    normals: Float32List.fromList(_nor),
    colors: Float32List.fromList(_col),
    uvs: Float32List.fromList(_uv),
    indices: Uint32List.fromList(_idx),
  );
}
