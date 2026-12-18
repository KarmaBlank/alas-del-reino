import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../mount/domain/bird.dart';
import '../domain/base_grid.dart';
import '../domain/blueprints.dart';
import '../domain/build_grid.dart';
import '../domain/build_state.dart';
import '../domain/pieces.dart';
import '../domain/walk_surfaces.dart';

/// Un mundo para la prueba de obra (`construccion.md` §7.2): el suelo y
/// lo que choca los da quien la corre (el planeta en el juego, un suelo
/// liso en `flutter test`); los pisos de la base salen de sus piezas, como
/// `BuildingController._updateFloors`.
class ProbeYard implements FlightWorld {
  ProbeYard(
    this.base,
    List<PieceRecord> pieces, {
    required this.ground,
    required this.push,
    this.mounted = false,
  }) : walk = WalkSurfaces([
          for (final p in pieces)
            if (p.def.walk != WalkShape.none && !p.def.isPath)
              (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
        ]);

  final BuildBase base;
  final WalkSurfaces walk;

  /// Radio del terreno (sin la obra) en una dirección.
  final double Function(Vector3 unitDirection) ground;

  /// El empuje de lo sólido (rocas, árboles y las piezas).
  final Vector3? Function(Vector3 position, double radius) push;

  /// Montado: pisa la obra igual (§7.3), pero sin el golpe de cabeza.
  final bool mounted;

  /// Pies del que camina (los pone [probeWalk] cada paso).
  double feet = 0;
  double radius = 0;

  BaseFrame get f => base.frame;

  double? _floor(Vector3 d) {
    final l = f.toLocal(d * radius);
    final top = walk.floorAt(l.x, l.z, feet);
    if (top == null) return null;
    return f.toWorld(l.x, l.z, top).length;
  }

  @override
  double get seaRadius => 0;
  @override
  double surfaceRadius(Vector3 d) => math.max(_floor(d) ?? 0, ground(d));
  @override
  double floorRadius(Vector3 d) => ground(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => push(p, r);
}

/// Lo que hizo una caminata: dónde quedó (en el plano de la base y los
/// pies), cuánto anduvo, los pies más bajos y más altos, si se cayó y el
/// recorrido (x, z, pies).
typedef ProbeWalk = ({
  double x,
  double z,
  double feet,
  double path,
  double minFeet,
  double maxFeet,
  bool fell,
  List<(double, double, double)> track,
});

/// Camina (o corre) desde (x, z) de la base hacia (dirX, dirZ) durante
/// [seconds] a 120 Hz, como `FixedStep`, con la física de verdad. Arranca
/// apoyado en lo que haya en (x, z) a la altura [h] (o debajo). [jumpAt]:
/// salta en ese segundo; [reach]: para al avanzar eso; [pace]: cuánto
/// del stick (1 entero, 0,1 casi quieto).
ProbeWalk probeWalk(
  ProbeYard yard,
  double x,
  double z,
  double dirX,
  double dirZ, {
  double seconds = 3,
  bool boost = true,
  double h = 0,
  FlightTuning tuning = const FlightTuning(),
  double? jumpAt,
  double? reach,
  double pace = 1,
}) {
  final f = yard.f;
  // Apoyado: el piso más alto que no pase de h (o el terreno).
  final guess = f.toWorld(x, z, h + tuning.groundOffset);
  final d0 = guess.normalized();
  yard
    ..feet = h
    ..radius = guess.length;
  final start = d0 * (yard.surfaceRadius(d0) + tuning.groundOffset);
  final dir = (f.east * dirX + f.north * dirZ)..normalize();
  final s = FlightState(position: start, forward: dir.clone());
  final phys = FlightPhysics(
    world: yard,
    abilities: walkerAbilities,
    canFly: false,
    tuning: tuning,
  );
  final n = math.sqrt(dirX * dirX + dirZ * dirZ);
  final ux = dirX / n, uz = dirZ / n;
  var minFeet = double.infinity, maxFeet = -double.infinity, path = 0.0;
  var fell = false;
  final first = f.toLocal(s.position);
  var last = first;
  final track = <(double, double, double)>[
    (first.x, first.z, first.h - tuning.groundOffset),
  ];
  const dt = 1 / 120;
  final steps = (seconds / dt).round();
  for (var k = 0; k < steps; k++) {
    final me = f.toLocal(s.position);
    yard
      ..feet = me.h - tuning.groundOffset
      ..radius = s.position.length;
    final jump = jumpAt != null && k == (jumpAt / dt).round();
    phys.step(
        s, FlightInput(walk: dir * pace, boost: boost, action: jump), dt);
    var now = f.toLocal(s.position);
    // Saltando, la cabeza da contra lo de arriba (como el juego,
    // `BuildingController._updateFloors`).
    if (!yard.mounted && s.mode != MotionMode.grounded) {
      final most = yard.walk.headroom(now.x, now.z, yard.feet);
      final feetNow = now.h - tuning.groundOffset;
      if (most != null && feetNow > most) {
        s.position = s.position - s.position.normalized() * (feetNow - most);
        s.climb = math.min(s.climb, 0);
        now = f.toLocal(s.position);
      }
    }
    if (s.mode == MotionMode.falling && jumpAt == null) fell = true;
    path += math.sqrt(
        (now.x - last.x) * (now.x - last.x) + (now.z - last.z) * (now.z - last.z));
    last = now;
    final feet = now.h - tuning.groundOffset;
    minFeet = math.min(minFeet, feet);
    maxFeet = math.max(maxFeet, feet);
    track.add((now.x, now.z, feet));
    if (reach != null &&
        (now.x - first.x) * ux + (now.z - first.z) * uz >= reach) {
      break;
    }
  }
  final end = f.toLocal(s.position);
  return (
    x: end.x,
    z: end.z,
    feet: end.h - tuning.groundOffset,
    path: path,
    minFeet: minFeet,
    maxFeet: maxFeet,
    fell: fell,
    track: track,
  );
}

/// La prueba de obra (`construccion.md` §7.2): una obra chica (un suelo,
/// una escalera hasta un piso alto, una pared con puerta y una cerca) y
/// las caminatas que la recorren a pie y montado. Anota si sube, si
/// atraviesa algo o si se traba. Dart puro: la corre `--prueba-obra` en
/// el juego (sobre el terreno de verdad) y `flutter test` (en un suelo
/// liso).
abstract final class ObraProbe {
  static const c = BaseRules.cell, l = BuildGrid.level;

  /// La obra, como plano de 7 × 4 celdas: suelo de 3 × 2 con la escalera
  /// encima (sube hacia +z), piso alto de 3 × 2 donde llega, una pared de
  /// 4 tramos con la puerta en el segundo y una cerca de 4 tramos.
  static final Blueprint blueprint = Blueprint(
    'obra_prueba',
    'Obra de prueba',
    7,
    4,
    [
      for (var i = 0; i < 3; i++)
        for (var j = 0; j < 2; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: 0.0,
              yaw: 0.0),
      (type: Pieces.escalera, x: 1.5 * c, z: 1.5 * c, h: 0.0, yaw: 0.0),
      for (var i = 0; i < 3; i++)
        for (var j = 2; j < 4; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: l,
              yaw: 0.0),
      for (var j = 0; j < 4; j++)
        (type: j == 1 ? Pieces.puerta : Pieces.pared, x: 4 * c,
            z: (j + 0.5) * c, h: 0.0, yaw: math.pi / 2),
      // La pared, sobre zócalos de piedra hasta el suelo: sin faldón
      // automático (`construccion_v3.md` §2.4), en una loma quedaría en el
      // aire y se pasaría por debajo. La puerta no (su choque sí baja a
      // los lados y con la hoja cerrada; abierta, se pasa).
      for (var j = 0; j < 4; j++)
        if (j != 1)
          (type: Pieces.zocaloPiedra, x: 4 * c, z: (j + 0.5) * c, h: -l,
              yaw: math.pi / 2),
      for (var j = 0; j < 4; j++)
        (type: Pieces.cerca, x: 6 * c, z: (j + 0.5) * c, h: 0.0,
            yaw: math.pi / 2),
    ],
  );

  /// Paredes apiladas y sin faldón (`construccion_v3.md` §2.4): un piso
  /// de madera sobre 9 pilares, a un nivel, y encima paredes de madera de
  /// dos pisos sin entrepiso. Atrás (+z), una puerta con una pared encima.
  /// Para la foto: sin franja entre las paredes y nada colgando bajo el
  /// piso.
  static final Blueprint stackedWalls = Blueprint(
    'v3_apiladas',
    'Paredes apiladas',
    2,
    2,
    [
      for (var i = 0; i <= 2; i++)
        for (var j = 0; j <= 2; j++)
          (type: Pieces.pilarPiedra, x: i * c, z: j * c, h: 0.0, yaw: 0.0),
      for (var i = 0; i < 2; i++)
        for (var j = 0; j < 2; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: l,
              yaw: 0.0),
      for (var k = 1; k <= 2; k++) ...[
        for (var i = 0; i < 2; i++) ...[
          (type: Pieces.pared, x: (i + 0.5) * c, z: 0.0, h: k * l, yaw: 0.0),
          (
            type: i == 0 && k == 1 ? Pieces.puerta : Pieces.pared,
            x: (i + 0.5) * c,
            z: 2 * c,
            h: k * l,
            yaw: 0.0,
          ),
        ],
        for (var j = 0; j < 2; j++) ...[
          (type: Pieces.pared, x: 0.0, z: (j + 0.5) * c, h: k * l,
              yaw: math.pi / 2),
          (type: Pieces.pared, x: 2 * c, z: (j + 0.5) * c, h: k * l,
              yaw: math.pi / 2),
        ],
      ],
    ],
  );

  /// v3 (`construccion_v3.md` §11, etapa 1): una casa de 3 × 3 celdas
  /// sobre 16 pilares de piedra (cada uno baja entero hasta el terreno) y
  /// vigas de capitel a capitel, con el piso a un nivel y paredes en tres
  /// lados (el frente, −z, abierto para ver adentro). En una ladera, los
  /// pilares bajan hasta el terreno.
  static final Blueprint pillarHouse = Blueprint(
    'v3_pilares',
    'Casa sobre pilares',
    3,
    3,
    [
      for (var i = 0; i <= 3; i++)
        for (var j = 0; j <= 3; j++)
          (type: Pieces.pilarPiedra, x: i * c, z: j * c, h: 0.0, yaw: 0.0),
      for (var i = 0; i < 3; i++)
        for (var j = 0; j < 3; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: l,
              yaw: 0.0),
      // Vigas bajo el piso, de capitel a capitel (donde no hay pared: la
      // pared ya ocupa su borde).
      for (var i = 0; i < 3; i++)
        for (var j = 0; j < 3; j++)
          (type: Pieces.vigaMadera, x: (i + 0.5) * c, z: j * c, h: l,
              yaw: 0.0),
      for (var i = 1; i < 3; i++)
        for (var j = 0; j < 3; j++)
          (type: Pieces.vigaMadera, x: i * c, z: (j + 0.5) * c, h: l,
              yaw: math.pi / 2),
      for (var i = 0; i < 3; i++)
        (type: Pieces.pared, x: (i + 0.5) * c, z: 3 * c, h: l, yaw: 0.0),
      for (final x in [0.0, 3 * c])
        for (var j = 0; j < 3; j++)
          (type: Pieces.pared, x: x, z: (j + 0.5) * c, h: l,
              yaw: math.pi / 2),
    ],
  );

  /// v3: un zócalo de piedra de 4 tramos (en z = c; se hunde en el
  /// terreno, así va en una ladera) y encima un piso de madera que sale 3
  /// celdas hacia +z (y 1 hacia atrás): el balcón más largo de la madera
  /// (§4). La 4.ª celda (j = 4) ya no tiene apoyo.
  static final Blueprint balcony = Blueprint(
    'v3_balcon',
    'Balcón de madera',
    4,
    4,
    [
      for (var i = 0; i < 4; i++)
        (type: Pieces.zocaloPiedra, x: (i + 0.5) * c, z: c, h: 0.0,
            yaw: 0.0),
      for (var i = 0; i < 4; i++)
        for (var j = 0; j < 4; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: l,
              yaw: 0.0),
    ],
  );

  /// v3, etapa 2: casa de madera de 3 × 3 con techo de tejas a 45°
  /// (faldones enfrentados y la cumbrera al medio) y hastiales de 45° en
  /// los costados (el hastial es la pared con su triángulo: va en el
  /// nivel de la pared). Al lado, dos paredes diagonales (madera y
  /// piedra) que cortan en zigzag las celdas (3, 0) y (4, 1).
  static final Blueprint steepHouse = () {
    const n = 0.0, s = math.pi, w = math.pi / 2;
    final ps = <PlanPiece>[
      for (var i = 0; i < 3; i++)
        for (var j = 0; j < 3; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: 0.0,
              yaw: 0.0),
      for (var i = 0; i < 3; i++) ...[
        (type: i == 1 ? Pieces.puerta : Pieces.pared, x: (i + 0.5) * c,
            z: 0.0, h: 0.0, yaw: 0.0),
        (type: Pieces.pared, x: (i + 0.5) * c, z: 3 * c, h: 0.0, yaw: 0.0),
      ],
      for (final x in [0.0, 3 * c]) ...[
        (type: Pieces.hastial45, x: x, z: 0.5 * c, h: 0.0, yaw: w),
        (type: Pieces.hastialCumbrera45, x: x, z: 1.5 * c, h: 0.0, yaw: w),
        (type: Pieces.hastial45, x: x, z: 2.5 * c, h: 0.0, yaw: w + s),
      ],
      for (var i = 0; i < 3; i++) ...[
        (type: Pieces.faldon45Tejas, x: (i + 0.5) * c, z: 0.5 * c, h: 0.0,
            yaw: n),
        (type: Pieces.cumbrera45Tejas, x: (i + 0.5) * c, z: 1.5 * c, h: 0.0,
            yaw: n),
        (type: Pieces.faldon45Tejas, x: (i + 0.5) * c, z: 2.5 * c, h: 0.0,
            yaw: s),
      ],
      // Pisos bajo las diagonales: sin ellos quedan sueltas en la loma.
      for (final (i, j) in [(3, 0), (4, 1)])
        (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: 0.0,
            yaw: 0.0),
      (type: Pieces.paredDiagonal, x: 3.5 * c, z: 0.5 * c, h: 0.0,
          yaw: math.pi / 4),
      (type: Pieces.paredDiagonalPiedra, x: 4.5 * c, z: 1.5 * c, h: 0.0,
          yaw: math.pi / 4),
    ];
    return Blueprint('v3_techo45', 'Casa con techo a 45°', 5, 3, ps);
  }();

  /// v3 etapa 2b (`construccion_v3.md` §2.1, §2.2): adelante, una pared de
  /// cada material en fila sobre pisos (madera, troncos, piedra, sillar,
  /// ladrillo, adobe); atrás, una cabaña de troncos de 4 × 2 con marco de
  /// puerta y dos de ventana (atrás y al costado −x) y techo de tejas a
  /// cuatro aguas (faldones y las cuatro esquinas exteriores).
  static final Blueprint kitCabin = () {
    const e = 0.0, s = math.pi, w = math.pi / 2;
    final ps = <PlanPiece>[
      for (final (i, t) in const [
        Pieces.pared,
        Pieces.paredTroncos,
        Pieces.paredPiedra,
        Pieces.paredSillar,
        Pieces.paredLadrillo,
        Pieces.paredAdobe,
      ].indexed) ...[
        (type: Pieces.suelo, x: (i + 0.5) * c, z: 0.5 * c, h: 0.0, yaw: 0.0),
        (type: t, x: (i + 0.5) * c, z: c, h: 0.0, yaw: 0.0),
      ],
      // La cabaña: celdas i 1..4, j 3..4.
      for (var i = 1; i <= 4; i++)
        for (var j = 3; j <= 4; j++)
          (type: Pieces.suelo, x: (i + 0.5) * c, z: (j + 0.5) * c, h: 0.0,
              yaw: 0.0),
      // La fachada de atrás (z = 5c) con la puerta y una ventana, y la
      // del costado −x con otra: las dos que mira v3_kit_cabana de 3/4
      // (la de adelante queda detrás de la fila de materiales).
      for (var i = 1; i <= 4; i++) ...[
        (type: Pieces.paredTroncos, x: (i + 0.5) * c, z: 3 * c, h: 0.0,
            yaw: 0.0),
        (
          type: switch (i) {
            2 => Pieces.marcoPuertaTroncos,
            3 => Pieces.marcoVentanaTroncos,
            _ => Pieces.paredTroncos,
          },
          x: (i + 0.5) * c,
          z: 5 * c,
          h: 0.0,
          yaw: 0.0,
        ),
      ],
      for (final x in [1 * c, 5 * c])
        for (var j = 3; j <= 4; j++)
          (
            type: x < c * 1.5 && j == 4
                ? Pieces.marcoVentanaTroncos
                : Pieces.paredTroncos,
            x: x,
            z: (j + 0.5) * c,
            h: 0.0,
            yaw: w,
          ),
      // El techo: faldones al medio y las esquinas en las puntas.
      for (var i = 2; i <= 3; i++) ...[
        (type: Pieces.techoTejas, x: (i + 0.5) * c, z: 3.5 * c, h: 0.0,
            yaw: e),
        (type: Pieces.techoTejas, x: (i + 0.5) * c, z: 4.5 * c, h: 0.0,
            yaw: s),
      ],
      (type: Pieces.esquinaExtTejas, x: 1.5 * c, z: 3.5 * c, h: 0.0, yaw: e),
      (type: Pieces.esquinaExtTejas, x: 4.5 * c, z: 3.5 * c, h: 0.0, yaw: w),
      (type: Pieces.esquinaExtTejas, x: 4.5 * c, z: 4.5 * c, h: 0.0, yaw: s),
      (type: Pieces.esquinaExtTejas, x: 1.5 * c, z: 4.5 * c, h: 0.0, yaw: -w),
    ];
    return Blueprint('v3_kit', 'Cabaña de troncos y materiales', 6, 5, ps);
  }();

  /// v3 etapa 3 (`construccion_v3.md` §5): una pared de cada material en
  /// fila (en z = c), con pisos delante; [holeMasks] dice qué huecos le
  /// abre la prueba a cada una.
  static final Blueprint holedWalls = Blueprint(
    'v3_ventanas',
    'Paredes con ventanas',
    5,
    2,
    [
      for (final (i, t) in _holedTypes.indexed)
        (type: t, x: (i + 0.5) * c, z: c, h: 0.0, yaw: 0.0),
      for (var i = 0; i < 5; i++)
        (type: Pieces.suelo, x: (i + 0.5) * c, z: 0.5 * c, h: 0.0, yaw: 0.0),
    ],
  );

  static const _holedTypes = [
    Pieces.paredPiedra,
    Pieces.paredLadrillo,
    Pieces.pared,
    Pieces.paredAdobe,
    Pieces.paredSillar,
  ];

  static int _cells(List<(int, int)> rc, {bool glass = false}) {
    var m = 0;
    for (final (r, col) in rc) {
      m |= 1 << (r * 4 + col);
    }
    return glass ? m | (m << 16) : m;
  }

  /// Los huecos de cada pared de [holedWalls]: puerta en la piedra,
  /// ventana con vidrio en el ladrillo, dos ventanitas en la madera,
  /// puerta y ventana en el adobe, ventana grande con vidrio en el sillar.
  static final Map<String, int> holeMasks = {
    Pieces.paredPiedra:
        _cells([(0, 1), (0, 2), (1, 1), (1, 2), (2, 1), (2, 2)]),
    Pieces.paredLadrillo: _cells([(2, 1), (2, 2)], glass: true),
    Pieces.pared: _cells([(2, 0), (2, 3)]),
    Pieces.paredAdobe: _cells([(0, 1), (1, 1), (2, 1), (2, 3)]),
    Pieces.paredSillar: _cells([(1, 1), (1, 2), (2, 1), (2, 2)], glass: true),
  };

  /// Una montura de tierra de tamaño 1,2 (asiento a 0,7 u, como las de
  /// `mount_tuning.dart`).
  static const mount = FlightTuning(
    walkSpeed: 3.5,
    runSpeed: 8,
    groundOffset: 0.7,
    bodyRadius: 0.36,
    jumpLift: 4.5,
    stepDownToFall: 0.6,
    faceTurnRate: 3,
  );

  /// Las piezas de la prueba en [pieces] (la obra ya construida): la
  /// escalera, un piso alto que no esté sobre ella, una pared, la puerta y
  /// una cerca. null si falta alguna.
  static ({
    PieceRecord stair,
    PieceRecord upper,
    PieceRecord wall,
    PieceRecord door,
    PieceRecord fence,
  })? find(List<PieceRecord> pieces) {
    PieceRecord? of(String type, [bool Function(PieceRecord)? ok]) {
      for (final p in pieces) {
        if (p.type == type && (ok == null || ok(p))) return p;
      }
      return null;
    }

    final stair = of(Pieces.escalera);
    final door = of(Pieces.puerta);
    if (stair == null || door == null) return null;
    // Una pared que no sea la puerta y esté lejos de las puntas (la del
    // medio de la hilera), un piso alto a una celda de la punta de la
    // escalera y una cerca del medio.
    final (dax, daz) = (math.cos(door.yaw), math.sin(door.yaw));
    final wall = of(Pieces.pared, (p) {
      final along = (p.x - door.x) * dax + (p.z - door.z) * daz;
      return (along - c).abs() < 0.05 && (p.h - door.h).abs() < 0.05;
    });
    final (ux, uz) = _rise(stair);
    final upper = of(Pieces.suelo, (p) {
      final tx = stair.x + ux * c, tz = stair.z + uz * c;
      return p.h > stair.h + l / 2 &&
          (p.x - tx).abs() < 0.05 &&
          (p.z - tz).abs() < 0.05;
    });
    final fences = [for (final p in pieces) if (p.type == Pieces.cerca) p];
    if (wall == null || upper == null || fences.length < 3) return null;
    return (
      stair: stair,
      upper: upper,
      wall: wall,
      door: door,
      fence: fences[1],
    );
  }

  /// Hacia dónde sube la escalera, en el plano de la base (unitario).
  static (double, double) _rise(PieceRecord s) =>
      (-math.sin(s.yaw), math.cos(s.yaw));

  /// La normal y el largo de una pieza de borde, en el plano de la base.
  static ((double, double) along, (double, double) normal) _edge(
          PieceRecord p) =>
      (
        (math.cos(p.yaw), math.sin(p.yaw)),
        (-math.sin(p.yaw), math.cos(p.yaw)),
      );

  /// Corre todo y arma el texto de `prueba_obra.txt`: la primera línea
  /// resume; cada otra es «BIEN», «FALLA» o «NOTA» con lo que pasó.
  static String report(
    BuildBase base,
    List<PieceRecord> pieces, {
    required double Function(Vector3) ground,
    required Vector3? Function(Vector3, double) push,
    required void Function(bool open) setDoor,
  }) {
    final found = find(pieces);
    if (found == null) {
      return 'Prueba de obra: no encontré la escalera, el piso alto, la '
          'pared, la puerta y la cerca en la obra';
    }
    final lines = <String>[];
    var ok = 0, bad = 0;
    void check(bool good, String what, String detail) {
      good ? ok++ : bad++;
      lines.add('${good ? 'BIEN ' : 'FALLA'}  $what  ·  $detail');
    }

    void note(String what, String detail) =>
        lines.add('NOTA   $what  ·  $detail');
    String u(double v) => '${v.toStringAsFixed(2).replaceAll('.', ',')} u';

    final foot = ProbeYard(base, pieces, ground: ground, push: push);
    final ride =
        ProbeYard(base, pieces, ground: ground, push: push, mounted: true);
    final (:stair, :upper, :wall, :door, :fence) = found;
    final (ux, uz) = _rise(stair);
    final (px, pz) = (uz, -ux);
    final top = upper.h + WalkSurfaces.slabTop;

    // ── La escalera, a pie ──
    for (final run in [false, true]) {
      final how = run ? 'corriendo' : 'caminando';
      final up = probeWalk(foot, stair.x - ux * 1.4 * c, stair.z - uz * 1.4 * c,
          ux, uz,
          seconds: 4, reach: 3.2 * c, boost: run, h: stair.h + 0.1);
      check((up.feet - top).abs() < 0.05 && !up.fell,
          'a pie, sube la escalera $how',
          'pies a ${u(up.feet)}; el piso alto, a ${u(top)}'
              '${up.fell ? '; se cayó' : ''}');
      final down = probeWalk(foot, stair.x + ux * 2.2 * c,
          stair.z + uz * 2.2 * c, -ux, -uz,
          seconds: 4, reach: 3.4 * c, boost: run, h: top);
      check(down.feet < stair.h + 0.1 && !down.fell && down.path > 2.2 * c,
          'a pie, baja la escalera $how',
          'pies a ${u(down.feet)}; anduvo ${u(down.path)}'
              '${down.fell ? '; se cayó' : ''}');
    }

    // De costado, contra la parte alta: no se atraviesa.
    for (final s in [-1.0, 1.0]) {
      final ax = stair.x + ux * 0.3 * c, az = stair.z + uz * 0.3 * c;
      final w = probeWalk(foot, ax + px * s * 1.2, az + pz * s * 1.2,
          -px * s, -pz * s,
          seconds: 1.5, h: stair.h + 0.1);
      final side = (w.x - ax) * px * s + (w.z - az) * pz * s;
      check(side > 0, 'a pie, contra la escalera de costado',
          'quedó a ${u(side)} de su eje');
    }

    // Saltando bajo el piso alto: da la cabeza, no se sube.
    {
      final w = probeWalk(foot, upper.x, upper.z, px, pz,
          seconds: 1.2, boost: false, h: stair.h, jumpAt: 0.05, pace: 0.1);
      check(w.maxFeet < upper.h - 0.05, 'a pie, salta bajo el piso alto',
          'pies hasta ${u(w.maxFeet)}; el piso, a ${u(upper.h)}');
    }

    // ── Pared, puerta y cerca ──
    void against(ProbeYard yard, FlightTuning t, String who, PieceRecord p,
        String what) {
      final ((ax, az), (nx, nz)) = _edge(p);
      for (final s in [-1.0, 1.0]) {
        for (final (k, name) in [(0.0, 'de frente'), (0.6, 'en diagonal')]) {
          final dx = -nx * s * 0.8 + ax * k, dz = -nz * s * 0.8 + az * k;
          // Caminando y poco rato: de lado se resbala, pero no llega a
          // dar la vuelta a la punta de la hilera.
          final w = probeWalk(yard, p.x + nx * s * 1.0 - ax * k * 0.8,
              p.z + nz * s * 1.0 - az * k * 0.8, k == 0 ? -nx * s : dx,
              k == 0 ? -nz * s : dz,
              seconds: t.groundOffset > 0.3 ? 0.6 : 0.9,
              boost: false,
              tuning: t,
              h: p.h);
          final side = (w.x - p.x) * nx * s + (w.z - p.z) * nz * s;
          check(side > 0, '$who, contra $what $name',
              'quedó a ${u(side)} de su línea');
        }
      }
    }

    against(foot, const FlightTuning(), 'a pie', wall, 'la pared');
    against(foot, const FlightTuning(), 'a pie', fence, 'la cerca');
    against(ride, mount, 'montado', wall, 'la pared');
    against(ride, mount, 'montado', fence, 'la cerca');

    // La puerta (§7.3): cerrada no deja pasar; abierta, el hueco sí y el
    // marco no.
    {
      final ((ax, az), (nx, nz)) = _edge(door);
      setDoor(false);
      for (final s in [-1.0, 1.0]) {
        final w = probeWalk(foot, door.x + nx * s * 1.0, door.z + nz * s * 1.0,
            -nx * s, -nz * s,
            seconds: 1.2, boost: false, h: door.h);
        final side = (w.x - door.x) * nx * s + (w.z - door.z) * nz * s;
        check(side > 0, 'a pie, contra la puerta cerrada',
            'quedó a ${u(side)} de su línea');
        final m = probeWalk(ride, door.x + nx * s * 1.5, door.z + nz * s * 1.5,
            -nx * s, -nz * s,
            seconds: 1.2, boost: false, tuning: mount, h: door.h);
        final mSide = (m.x - door.x) * nx * s + (m.z - door.z) * nz * s;
        check(mSide > 0, 'montado, contra la puerta cerrada',
            'quedó a ${u(mSide)} de su línea');
      }
      setDoor(true);
      for (final s in [-1.0, 1.0]) {
        final w = probeWalk(foot, door.x + nx * s * 1.0, door.z + nz * s * 1.0,
            -nx * s, -nz * s,
            seconds: 1.2, boost: false, h: door.h);
        final side = (w.x - door.x) * nx * s + (w.z - door.z) * nz * s;
        check(side < -0.5, 'a pie, pasa por la puerta abierta',
            'quedó a ${u(-side)} del otro lado');
        final m = probeWalk(foot, door.x + nx * s * 1.0 + ax * 0.37,
            door.z + nz * s * 1.0 + az * 0.37, -nx * s, -nz * s,
            seconds: 1.2, boost: false, h: door.h);
        final mSide = (m.x - door.x) * nx * s + (m.z - door.z) * nz * s;
        final off = ((m.x - door.x) * ax + (m.z - door.z) * az).abs();
        // Puede resbalar al hueco y pasar por él; por el marco, no.
        check(mSide > 0 || off < 0.2, 'a pie, contra el marco de la puerta',
            'quedó a ${u(mSide)} de su línea y a ${u(off)} del medio');
      }
      final w = probeWalk(ride, door.x + nx * 1.5, door.z + nz * 1.5, -nx, -nz,
          seconds: 1.5, boost: false, tuning: mount, h: door.h);
      final side = (w.x - door.x) * nx + (w.z - door.z) * nz;
      note('montado, por la puerta abierta',
          side < 0 ? 'cabe y pasa' : 'no cabe (quedó a ${u(side)})');
      setDoor(false);
    }

    // Resbalar a lo largo de la pared sin trabarse.
    {
      final ((ax, az), (nx, nz)) = _edge(wall);
      final w = probeWalk(foot, wall.x + nx * 0.5 - ax * 0.3,
          wall.z + nz * 0.5 - az * 0.3, -nx * 0.5 + ax, -nz * 0.5 + az,
          seconds: 0.5, boost: false, h: wall.h);
      check(w.path > 0.5 * 0.5 * 2.2, 'a pie, se resbala por la pared',
          'anduvo ${u(w.path)} en 0,5 s');
    }

    // Montado, contra la escalera de costado y de frente.
    {
      final ax = stair.x + ux * 0.3 * c, az = stair.z + uz * 0.3 * c;
      final w = probeWalk(ride, ax + px * 1.5, az + pz * 1.5, -px, -pz,
          seconds: 1.5, tuning: mount, h: stair.h);
      final side = (w.x - ax) * px + (w.z - az) * pz;
      check(side > 0, 'montado, contra la escalera de costado',
          'quedó a ${u(side)} de su eje');
    }

    // Montado, la escalera (§7.3): la montura de tierra sube y baja.
    for (final run in [false, true]) {
      final how = run ? 'corriendo' : 'caminando';
      final up = probeWalk(ride, stair.x - ux * 1.4 * c,
          stair.z - uz * 1.4 * c, ux, uz,
          seconds: 3, reach: 3.4 * c, boost: run, tuning: mount, h: stair.h);
      check((up.feet - top).abs() < 0.05 && !up.fell,
          'montado, sube la escalera $how',
          'pies a ${u(up.feet)}; el piso alto, a ${u(top)}'
              '${up.fell ? '; se cayó' : ''}');
      final down = probeWalk(ride, stair.x + ux * 2.2 * c,
          stair.z + uz * 2.2 * c, -ux, -uz,
          seconds: 3, reach: 3.4 * c, boost: run, tuning: mount, h: top);
      check(down.feet < stair.h + 0.1 && down.path > 2.2 * c,
          'montado, baja la escalera $how',
          'pies a ${u(down.feet)}; anduvo ${u(down.path)}');
    }

    return [
      'Prueba de obra: $ok bien, $bad fallas',
      ...lines,
    ].join('\n');
  }
}
