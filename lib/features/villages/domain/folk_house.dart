import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_grid.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/town_houses.dart';
import 'culture.dart';
import 'village.dart';

/// Estilo de una casa de aldea (`aldeas_y_liga.md` §16.1): qué piezas de
/// construcción usa.
enum FolkStyle { wood, brick, stone, adobe }

/// Las piezas de un estilo (todas de `Pieces.all`).
typedef FolkKit = ({
  String wall,
  String window,
  String door,
  String gable,
  String roof,
  String floor,
});

/// Un punto en el marco de un plano (x, z en el plano; h sobre el piso).
typedef FolkSpot = ({double x, double z, double h});

/// Algo armado con piezas en un asentamiento (`aldeas_y_liga.md` §16): una
/// casa, la plaza del pozo o lo de la calle (faroles y vallas). Las piezas
/// van en el marco del plano: vertical en (u, v), con el frente (+f, la
/// calle) hacia −z y el piso en [h0] sobre el mar.
class FolkPlan {
  FolkPlan({
    required this.u,
    required this.v,
    required this.yaw,
    required this.h0,
    required this.pieces,
    this.building = -1,
    this.house,
  });

  /// Centro en el plano de la aldea y hacia dónde mira el frente.
  final double u, v, yaw;

  /// Alto del piso (el centro del marco) sobre el mar.
  final double h0;
  final List<PlanPiece> pieces;

  /// Índice del edificio en `Village.buildings` (−1: no es un edificio).
  final int building;

  /// Lo de adentro, si es una casa.
  final FolkHouse? house;

  /// El mismo plano como el edificio [index] de su aldea.
  FolkPlan of(int index) => FolkPlan(
        u: u,
        v: v,
        yaw: yaw,
        h0: h0,
        pieces: pieces,
        building: index,
        house: house,
      );

  /// El marco del plano en un planeta de radio [planetRadius] (el de
  /// `BuildBase`): x hacia −s, z hacia −f (así el frente, +f, queda en −z).
  BaseFrame frame(Village village, double planetRadius) {
    final up = village.at(u, v, planetRadius);
    final (e1, e2) = village.basis;
    var f = e1 * math.cos(yaw) + e2 * math.sin(yaw);
    f = (f - up * f.dot(up))..normalize();
    final s = up.cross(f)..normalize();
    return BaseFrame.axes(up * (planetRadius + h0), up, -s);
  }

  /// El punto (x, z) del marco en el plano de la aldea (u, v).
  (double, double) uvOf(double x, double z) {
    final sn = math.sin(yaw), cs = math.cos(yaw);
    return (u + x * sn - z * cs, v - x * cs - z * sn);
  }

  /// El mismo punto en el plano de la aldea, con su alto sobre el mar.
  Vector3 villagePoint(FolkSpot p) {
    final (pu, pv) = uvOf(p.x, p.z);
    return Vector3(pu, pv, h0 + p.h);
  }
}

/// Lo de adentro de una casa (§16.1, §16.6): la puerta, el lecho y dónde
/// está el aldeano, en el marco de su [FolkPlan].
class FolkHouse {
  const FolkHouse({
    required this.style,
    required this.width,
    required this.floors,
    required this.door,
    required this.bed,
    required this.stand,
    required this.threshold,
    required this.outside,
    required this.wallTop,
    this.depth = FolkHouses.depth,
    this.otherDoors = const [],
    this.approach = const [],
    this.grand,
    this.apron = 1,
    this.below = 2,
  });

  /// Una sala de un templo (`mazmorras.md` §1): se pisa, choca y tapa la
  /// lluvia como una casa, sin puerta de hoja, lecho ni dueño. [apron]: lo
  /// que sale su escalinata; [below]: lo que baja del piso.
  const FolkHouse.hall({
    required this.width,
    required this.depth,
    required this.wallTop,
    this.apron = 0,
    this.below = 2,
  })  : style = FolkStyle.stone,
        floors = 1,
        door = -1,
        otherDoors = const [],
        approach = const [],
        grand = 'templo',
        bed = (x: 0, z: 0, h: 0, yaw: 0),
        stand = (x: 0, z: 0, h: 0),
        threshold = (x: 0, z: 0, h: 0),
        outside = (x: 0, z: 0, h: 0);

  /// Lo que se sale de la huella por el frente y el fondo, y lo que se pisa
  /// por debajo del piso (u).
  final double apron, below;

  /// Una sala sin puerta de hoja ni lecho ([FolkHouse.hall]).
  bool get bare => door < 0;

  final FolkStyle style;

  /// Celdas de ancho y de fondo, y pisos.
  final int width, floors, depth;

  /// Las demás puertas de la casa (índices en las piezas del plano).
  final List<int> otherDoors;

  /// Por dónde se pasa del umbral a [outside] (cruzar un patio).
  final List<FolkSpot> approach;

  /// Una casa con carácter (§17): el plano de `TownHouses`; su techo, su
  /// piso y su lluvia se leen de las piezas. null: una casa común.
  final String? grand;

  /// Índice de la puerta en las piezas del plano.
  final int door;

  /// El lecho de paja: centro, alto y giro (su largo va a lo largo de x).
  final ({double x, double z, double h, double yaw}) bed;

  /// Donde se queda el aldeano adentro (junto al lecho, en la planta baja).
  final FolkSpot stand;

  /// El umbral (en el hueco de la puerta) y afuera, ya en el suelo
  /// (pasada la escalera de entrada, si hay).
  final FolkSpot threshold, outside;

  /// Alto de la pared más alta sobre el piso: de ahí a la cumbrera es
  /// techo (la cámara no lo atraviesa, §16.4).
  final double wallTop;

  /// Medio ancho y medio fondo de la huella (u).
  double get halfWidth => width * FolkHouses.c / 2;
  double get halfDepth => depth * FolkHouses.c / 2;
}

/// Las casas de aldea hechas con piezas de construcción (`aldeas_y_liga.md`
/// §16.1). Dart puro.
abstract final class FolkHouses {
  static const c = BaseRules.cell, l = BuildGrid.level;

  /// Fondo en celdas (un faldón por lado).
  static const depth = 2;

  /// El lecho del campamento agrandado a la medida del viajero (§16.1).
  static const bedScale = VillageScale.k;

  /// Medio largo y medio ancho del lecho en el mundo (el de
  /// `ResourceMeshes.bed`, × [bedScale]).
  static const bedHalfLength = 0.13 * bedScale, bedHalfWidth = 0.065 * bedScale;

  /// La puerta se abre con alguien a menos de esto del umbral (§16.3).
  static const doorReach = 1.1;

  /// Del techo: lo que sube la cumbrera sobre la pared (0,24 de modelo).
  static const roofRise = 0.24 * BaseRules.scale + 0.05;

  /// Los estilos (§16.1), con el kit de `construccion_v3.md` (etapa 5b):
  /// marcos de puerta y de ventana del material de la pared, y la casa
  /// de madera, de troncos. La de adobe conserva su puerta redonda.
  static FolkKit kit(FolkStyle s) => switch (s) {
        FolkStyle.wood => (
            wall: Pieces.paredTroncos,
            window: Pieces.marcoVentanaTroncos,
            door: Pieces.marcoPuertaTroncos,
            gable: Pieces.hastialTroncos,
            roof: Pieces.techoTablas,
            floor: Pieces.suelo,
          ),
        FolkStyle.brick => (
            wall: Pieces.paredLadrillo,
            window: Pieces.marcoVentanaLadrillo,
            door: Pieces.marcoPuertaLadrillo,
            gable: Pieces.hastialLadrillo,
            roof: Pieces.techoTejas,
            floor: Pieces.sueloLadrillo,
          ),
        FolkStyle.stone => (
            wall: Pieces.paredSillar,
            window: Pieces.marcoVentanaSillar,
            door: Pieces.marcoPuertaSillar,
            gable: Pieces.hastialSillar,
            roof: Pieces.techoTejas,
            floor: Pieces.sueloSillar,
          ),
        FolkStyle.adobe => (
            wall: Pieces.paredAdobe,
            window: Pieces.marcoVentanaAdobe,
            door: Pieces.puertaRedonda,
            gable: Pieces.hastialAdobe,
            roof: Pieces.techo,
            floor: Pieces.suelo,
          ),
      };

  /// El estilo de la cultura (por su techo) y, una de cada cinco casas, el
  /// vecino.
  static FolkStyle styleFor(RoofStyle roof, math.Random rng) {
    final base = switch (roof) {
      RoofStyle.dome => FolkStyle.brick,
      RoofStyle.flat => FolkStyle.stone,
      RoofStyle.cone => FolkStyle.adobe,
      _ => FolkStyle.wood,
    };
    if (rng.nextDouble() >= 0.2) return base;
    return switch (base) {
      FolkStyle.wood => FolkStyle.brick,
      FolkStyle.brick => FolkStyle.wood,
      FolkStyle.stone => FolkStyle.adobe,
      FolkStyle.adobe => FolkStyle.stone,
    };
  }

  // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; un
  // hastial con yaw π/2 sube hacia +z.
  static const _n = 0.0, _s = math.pi, _e = -math.pi / 2, _w = math.pi / 2;

  /// La casa sin asentar: piezas en celdas (esquina en 0, 0; el frente en
  /// z = 0), la puerta y lo de adentro, en las mismas coordenadas.
  static ({
    Blueprint plan,
    int door,
    ({double x, double z, double h, double yaw}) bed,
    FolkSpot stand,
    double wallTop,
  }) layout(int width, FolkStyle style, {bool twoStory = false}) {
    final k = kit(style);
    final p = _Cells();
    if (twoStory) return _twoStory(p, k);
    final w = width;
    final doorI = w.isOdd ? w ~/ 2 : 1;
    p.fill(k.floor, w, depth);
    for (var i = 0; i < w; i++) {
      // La puerta gira π: así la hoja abre hacia adentro (+z).
      if (i == doorI) {
        p.edgeX(k.door, i, 0, yaw: math.pi);
      } else {
        p.edgeX(k.window, i, 0);
      }
      p.edgeX(i.isEven ? k.window : k.wall, i, depth);
    }
    for (var j = 0; j < depth; j++) {
      p.edgeZ(k.gable, 0, j, yaw: _w + j * math.pi);
      p.edgeZ(k.gable, w, j, yaw: _w + j * math.pi);
    }
    for (var i = 0; i < w; i++) {
      p.cell(k.roof, i, 0, yaw: _n);
      p.cell(k.roof, i, 1, yaw: _s);
    }
    // Adentro, contra el fondo; la entrada y la celda de atrás de la
    // puerta quedan libres (§16.1).
    p.free(Pieces.cofre, 0.42, 0.4);
    p.free(Pieces.mesaComer, 0.5, 1.45);
    p.free(Pieces.banco, 0.5, 0.92);
    p.free(Pieces.farol, w - 0.3, 0.3);
    if (w == 5) p.free(Pieces.banco, 1.45, 1.6, yaw: math.pi / 2);
    final bed = (
      x: w * c - 0.06 - bedHalfLength,
      z: depth * c - 0.06 - bedHalfWidth,
      h: 0.0,
      yaw: 0.0,
    );
    final stand = (x: (doorI + 0.5) * c, z: 1.15 * c, h: 0.0);
    return (
      plan: p.done('casa_aldea', 'Casa', w, depth),
      door: p.doorIndex!,
      bed: bed,
      stand: stand,
      wallTop: l,
    );
  }

  /// Casa de dos pisos (4 × 2), como la de ladrillo de construcción (§9.1):
  /// escalera adentro que sube al este, piso alto de tablas.
  static ({
    Blueprint plan,
    int door,
    ({double x, double z, double h, double yaw}) bed,
    FolkSpot stand,
    double wallTop,
  }) _twoStory(_Cells p, FolkKit k) {
    const w = 4;
    for (var i = 0; i < w; i++) {
      for (var j = 0; j < depth; j++) {
        if (i != 3 || j != 0) p.cell(k.floor, i, j);
      }
    }
    for (var lvl = 0; lvl < 2; lvl++) {
      for (var i = 0; i < w; i++) {
        if (lvl == 0 && i == 1) {
          p.edgeX(k.door, i, 0, yaw: math.pi);
        } else {
          p.edgeX(i == 2 || lvl == 1 ? k.window : k.wall, i, 0, level: lvl);
        }
        p.edgeX(i.isOdd ? k.window : k.wall, i, depth, level: lvl);
      }
      for (var j = 0; j < depth; j++) {
        final side = lvl == 1 ? k.gable : k.wall;
        final yaw = lvl == 1 ? _w + j * math.pi : _w;
        p.edgeZ(side, 0, j, level: lvl, yaw: yaw);
        p.edgeZ(side, w, j, level: lvl, yaw: yaw);
      }
    }
    p.cell(Pieces.escalera, 3, 0, yaw: _e);
    for (var i = 0; i < w; i++) {
      for (var j = 0; j < depth; j++) {
        if (i == 3 && j == 0) continue;
        p.cell(Pieces.suelo, i, j, level: 1);
      }
    }
    for (var i = 0; i < w; i++) {
      p.cell(k.roof, i, 0, level: 1, yaw: _n);
      p.cell(k.roof, i, 1, level: 1, yaw: _s);
    }
    // Abajo, como la de un piso: la entrada (1, 0), la celda de atrás y la
    // de la escalera (2, 0) quedan libres.
    p.free(Pieces.cofre, 0.42, 0.4);
    p.free(Pieces.mesaComer, 0.5, 1.45);
    p.free(Pieces.banco, 0.5, 0.92);
    p.free(Pieces.farol, 0.3, 0.3, level: 1);
    p.free(Pieces.cofre, 2.5, 1.6, level: 1);
    final bed = (
      x: 0.06 + bedHalfLength,
      z: depth * c - 0.06 - bedHalfWidth,
      h: l,
      yaw: 0.0,
    );
    return (
      plan: p.done('casa_aldea_alta', 'Casa alta', w, depth),
      door: p.doorIndex!,
      bed: bed,
      stand: (x: 1.5 * c, z: 1.15 * c, h: 0.0),
      wallTop: 2 * l,
    );
  }

  /// Arma la casa de ancho [width] (3–5) en (u, v) mirando a [yaw], sobre
  /// el suelo [heightAt] (alto sobre el mar en el plano de la aldea).
  /// null si el desnivel pide más de 2 bloques de cimiento (§16.1).
  static FolkPlan? seat({
    required double u,
    required double v,
    required double yaw,
    required int width,
    required FolkStyle style,
    required double Function(double u, double v) heightAt,
    bool twoStory = false,
    int building = -1,
  }) {
    final lay = layout(width, style, twoStory: twoStory);
    final w = lay.plan.width;
    final ox = -w * c / 2, oz = -depth * c / 2;
    // Un plano provisorio para pasar del marco al plano de la aldea.
    final probe = FolkPlan(u: u, v: v, yaw: yaw, h0: 0, pieces: const []);
    double ground(double x, double z) {
      final (pu, pv) = probe.uvOf(x, z);
      return heightAt(pu, pv);
    }

    // El piso, apenas sobre lo más alto de la huella (lo mismo que mira
    // `PlanSeat`): nada del terreno lo atraviesa.
    var top = -double.infinity;
    for (var j = 0; j <= 2 * depth; j++) {
      for (var i = 0; i <= 2 * w; i++) {
        top = math.max(top, ground(ox + i * c / 2, oz + j * c / 2));
      }
    }
    final h0 = top + 0.02;
    final seat = PlanSeat.seat(
        lay.plan, 0, ox, oz, (x, z) => ground(x, z) - h0);
    if (seat.why != null || seat.level != 0) return null;
    final door = seat.pieces[lay.door];
    // Afuera: pasada la escalinata de entrada, si la hay (un tramo por
    // celda hacia afuera).
    final stairs = seat.pieces
        .skip(seat.pieces.length - seat.foundations)
        .where((p) =>
            p.type == PlanSeat.stoneStep || p.type == PlanSeat.woodStep)
        .length;
    final outZ = oz - (stairs > 0 ? (stairs + 0.3) * c : 0.65 * c);
    final house = FolkHouse(
      style: style,
      width: w,
      floors: twoStory ? 2 : 1,
      door: lay.door,
      bed: (
        x: ox + lay.bed.x,
        z: oz + lay.bed.z,
        h: lay.bed.h,
        yaw: lay.bed.yaw,
      ),
      stand: (x: ox + lay.stand.x, z: oz + lay.stand.z, h: lay.stand.h),
      threshold: (x: door.x, z: door.z, h: 0.0),
      outside: (x: door.x, z: outZ, h: ground(door.x, outZ) - h0),
      wallTop: lay.wallTop,
    );
    return FolkPlan(
      u: u,
      v: v,
      yaw: yaw,
      h0: h0,
      pieces: List.unmodifiable(seat.pieces),
      building: building,
      house: house,
    );
  }

  // ── Casas con carácter (§17) ───────────────────────────────────────

  static const farm = 'casa_granja',
      inn = 'posada',
      sage = 'casa_sabio',
      forge = 'herreria';

  /// De cada una: su puerta principal, dónde se queda el dueño y el
  /// centro del lecho, en celdas del plano y pisos.
  static const _grand = <String, ({
    String door,
    double x,
    double z,
    double bedX,
    double bedZ,
    int bedLevel,
    int floors,
    FolkStyle style,
  })>{
    farm: (door: Pieces.marcoPuertaPiedra, x: 2.5, z: 3.2, bedX: 4.3,
        bedZ: 5.6, bedLevel: 0, floors: 2, style: FolkStyle.wood),
    inn: (door: Pieces.marcoPuertaPiedra, x: 3.5, z: 2.2, bedX: 1.0,
        bedZ: 4.5, bedLevel: 1, floors: 3, style: FolkStyle.stone),
    sage: (door: Pieces.puertaRedonda, x: 5.5, z: 2.2, bedX: 4.0,
        bedZ: 4.6, bedLevel: 0, floors: 4, style: FolkStyle.adobe),
    forge: (door: Pieces.marcoPuertaLadrillo, x: 3.6, z: 3.2, bedX: 5.2,
        bedZ: 5.6, bedLevel: 0, floors: 1, style: FolkStyle.brick),
  };

  static Blueprint grandPlan(String id) =>
      TownHouses.all.firstWhere((b) => b.id == id);

  /// Lo que en el patio va en el suelo y no a la altura del piso (§17.4).
  static const _yard = {
    Pieces.vallaTablas,
    Pieces.maceta,
    Pieces.farol,
    Pieces.banco,
    Pieces.lenera,
  };

  /// Arma la casa [id] de `TownHouses` con el centro de su huella en
  /// (u, v) mirando a [yaw]. null si la ladera pide pilares o más cimiento
  /// del que hay: en una aldea estas casas van donde el suelo acompaña.
  static FolkPlan? grand({
    required String id,
    required double u,
    required double v,
    required double yaw,
    required double Function(double u, double v) heightAt,
  }) {
    final bp = grandPlan(id);
    final kit = _grand[id]!;
    final w = bp.width, d = bp.depth;
    final ox = -w * c / 2, oz = -d * c / 2;
    final probe = FolkPlan(u: u, v: v, yaw: yaw, h0: 0, pieces: const []);
    double ground(double x, double z) {
      final (pu, pv) = probe.uvOf(x, z);
      return heightAt(pu, pv);
    }

    var top = -double.infinity, low = double.infinity;
    for (var j = 0; j <= 2 * d; j++) {
      for (var i = 0; i <= 2 * w; i++) {
        final g = ground(ox + i * c / 2, oz + j * c / 2);
        top = math.max(top, g);
        low = math.min(low, g);
      }
    }
    if (top - low > PlanSeat.tallFooting) return null;
    final h0 = top + 0.02;
    final seat = PlanSeat.seat(bp, 0, ox, oz, (x, z) => ground(x, z) - h0);
    if (seat.why != null || seat.level != 0) return null;

    // Las celdas con piso: lo demás de la huella es patio.
    final n = seat.pieces.length - seat.foundations;
    (int, int) cellOf(double x, double z) =>
        (((x - ox) / c).floor(), ((z - oz) / c).floor());
    final floored = <(int, int)>{
      for (final p in seat.pieces.take(n))
        if (Pieces.of(p.type) case final def?
            when def.snap == Snap.cell && !def.isPath && p.h.abs() < 0.06)
          cellOf(p.x, p.z),
    };
    final pieces = [
      for (final (i, p) in seat.pieces.indexed)
        if (i < n &&
            p.h.abs() < 0.06 &&
            _yard.contains(p.type) &&
            !floored.contains(cellOf(p.x, p.z)))
          (
            type: p.type,
            x: p.x,
            z: p.z,
            h: [
                  for (final k in const [-0.5, 0.0, 0.5])
                    ground(p.x + math.cos(p.yaw) * c * k,
                        p.z + math.sin(p.yaw) * c * k),
                ].reduce(math.min) -
                h0 -
                0.03,
            yaw: p.yaw,
          )
        else
          p,
    ];
    final doors = [
      for (final (i, p) in bp.pieces.indexed)
        if (Pieces.of(p.type)!.use == PieceUse.door) i,
    ];
    final main = doors.firstWhere((i) =>
        bp.pieces[i].type == kit.door && bp.pieces[i].h.abs() < 0.06);
    final door = pieces[main];
    final stairs = seat.pieces
        .skip(n)
        .where((p) =>
            (p.type == PlanSeat.stoneStep || p.type == PlanSeat.woodStep) &&
            (p.x - door.x).abs() < 0.1 &&
            p.z < door.z)
        .length;
    // Al pie de la entrada y, si queda un patio delante, hasta la calle.
    final footZ = door.z - (stairs > 0 ? (stairs + 0.3) * c : 0.65 * c);
    final outZ = math.min(footZ, oz - 0.4 * c);
    FolkSpot at(double z) => (x: door.x, z: z, h: ground(door.x, z) - h0);
    var peak = 0.0;
    for (final p in bp.pieces) {
      final def = Pieces.of(p.type)!;
      peak = math.max(peak, p.h + def.height);
    }
    return FolkPlan(
      u: u,
      v: v,
      yaw: yaw,
      h0: h0,
      pieces: List.unmodifiable(pieces),
      house: FolkHouse(
        style: kit.style,
        width: w,
        depth: d,
        floors: kit.floors,
        grand: id,
        door: main,
        otherDoors: [for (final i in doors) if (i != main) i],
        bed: (
          x: ox + kit.bedX * c,
          z: oz + kit.bedZ * c,
          h: kit.bedLevel * l,
          yaw: 0.0,
        ),
        stand: (x: ox + kit.x * c, z: oz + kit.z * c, h: 0.0),
        threshold: (x: door.x, z: door.z, h: 0.0),
        approach: [if (outZ < footZ - 0.1) at(footZ)],
        outside: at(outZ),
        wallTop: peak,
      ),
    );
  }

  /// La plaza del pozo de construcción (§16.2) en el centro. No lleva
  /// piso: las losas van pegadas al suelo (como todo camino) y cada pieza
  /// se apoya en el suelo de donde cae (el pozo, en lo más bajo de su
  /// lado), así en una ladera nada queda en el aire.
  static FolkPlan plaza(double Function(double u, double v) heightAt,
      {double yaw = 0}) {
    final bp = Blueprints.of('plaza_pozo')!;
    final ox = -bp.width * c / 2, oz = -bp.depth * c / 2;
    final probe = FolkPlan(u: 0, v: 0, yaw: yaw, h0: 0, pieces: const []);
    final h0 = heightAt(0, 0);
    double ground(double x, double z) {
      final (pu, pv) = probe.uvOf(x, z);
      return heightAt(pu, pv) - h0;
    }

    final out = <PlanPiece>[];
    for (final p in bp.placed(ox, oz, 0, 0)) {
      final def = Pieces.of(p.type)!;
      double g;
      if (def.isPath) {
        g = ground(p.x, p.z);
      } else if (def.snap == Snap.edge) {
        // Lo más bajo de sus dos puntas y el medio, hundido apenas: el
        // faldón de la pieza tapa el resto.
        final along = math.cos(p.yaw), across = math.sin(p.yaw);
        g = [
          ground(p.x, p.z),
          ground(p.x - along * c / 2, p.z - across * c / 2),
          ground(p.x + along * c / 2, p.z + across * c / 2),
        ].reduce(math.min) - 0.03;
      } else {
        g = ground(p.x, p.z) - 0.03;
      }
      out.add((type: p.type, x: p.x, z: p.z, h: g, yaw: p.yaw));
    }
    return FolkPlan(u: 0, v: 0, yaw: yaw, h0: h0, pieces: List.unmodifiable(out));
  }

  /// La valla de tablas de una huerta (§16.2) de [w] × [d] celdas en
  /// (u, v) mirando a [yaw], con el portón al frente y postes en las
  /// esquinas. Cada tramo va apoyado en el suelo.
  static FolkPlan fence({
    required double u,
    required double v,
    required double yaw,
    required int w,
    required int d,
    required double Function(double u, double v) heightAt,
  }) {
    final probe = FolkPlan(u: u, v: v, yaw: yaw, h0: 0, pieces: const []);
    final h0 = heightAt(u, v);
    double at(double x, double z) {
      final (pu, pv) = probe.uvOf(x, z);
      return heightAt(pu, pv) - h0;
    }

    final ox = -w * c / 2, oz = -d * c / 2;
    final gate = w ~/ 2;
    final out = <PlanPiece>[];
    void add(String t, double x, double z, double yaw) {
      // Hundido 0,03: en ladera ningún extremo queda en el aire.
      out.add((type: t, x: x, z: z, h: at(x, z) - 0.03, yaw: yaw));
    }

    for (var i = 0; i < w; i++) {
      final x = ox + (i + 0.5) * c;
      if (i != gate) add(Pieces.vallaTablas, x, oz, 0);
      add(Pieces.vallaTablas, x, oz + d * c, 0);
    }
    for (var j = 0; j < d; j++) {
      final z = oz + (j + 0.5) * c;
      add(Pieces.vallaTablas, ox, z, math.pi / 2);
      add(Pieces.vallaTablas, ox + w * c, z, math.pi / 2);
    }
    for (final (i, j) in [(0, 0), (w, 0), (0, d), (w, d), (gate, 0), (gate + 1, 0)]) {
      add(Pieces.poste, ox + i * c, oz + j * c, 0);
    }
    return FolkPlan(u: u, v: v, yaw: yaw, h0: h0, pieces: out);
  }

  /// Faroles sueltos en el plano de la aldea (u, v), cada uno en el suelo
  /// (§16.2): un plano en el centro, de frente a +u.
  static FolkPlan lamps(List<(double, double)> at,
      double Function(double u, double v) heightAt) {
    final h0 = heightAt(0, 0);
    // Con yaw 0: x = −v, z = −u (ver [FolkPlan.uvOf]).
    return FolkPlan(u: 0, v: 0, yaw: 0, h0: h0, pieces: [
      for (final (pu, pv) in at)
        (type: Pieces.farol, x: -pv, z: -pu, h: heightAt(pu, pv) - h0 - 0.02,
            yaw: 0.0),
    ]);
  }
}

/// Ayuda para armar en celdas (como `_Plan` de `Blueprints`).
class _Cells {
  final List<PlanPiece> pieces = [];
  int? doorIndex;
  static const c = BaseRules.cell, l = BuildGrid.level;

  void _add(String t, double x, double z, int level, double yaw) {
    if (Pieces.of(t)?.use == PieceUse.door && level == 0) {
      doorIndex = pieces.length;
    }
    pieces.add((type: t, x: x, z: z, h: level * l, yaw: _wrap(yaw)));
  }

  void cell(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      _add(t, (i + 0.5) * c, (j + 0.5) * c, level, yaw);

  void fill(String t, int w, int d) {
    for (var i = 0; i < w; i++) {
      for (var j = 0; j < d; j++) {
        cell(t, i, j);
      }
    }
  }

  void edgeX(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      _add(t, (i + 0.5) * c, j * c, level, yaw);

  void edgeZ(String t, int i, int j,
          {int level = 0, double yaw = math.pi / 2}) =>
      _add(t, i * c, (j + 0.5) * c, level, yaw);

  void free(String t, double x, double z, {int level = 0, double yaw = 0}) =>
      _add(t, x * c, z * c, level, yaw);

  Blueprint done(String id, String name, int w, int d) =>
      Blueprint(id, name, w, d, List.unmodifiable(pieces));
}

double _wrap(double a) {
  const tau = 2 * math.pi;
  var r = a % tau;
  if (r < 0) r += tau;
  if ((r - tau).abs() < 1e-9) r = 0;
  return r;
}
