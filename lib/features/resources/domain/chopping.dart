import 'dart:math' as math;

import 'resource_nodes.dart';

/// Números de la tala (`recursos.md` §5).
abstract final class ChopTuning {
  /// Un día de juego (s), como `DayCycle.dayLength`.
  static const day = 24 * 60.0;

  /// Sin golpes en este tiempo, la muesca se cierra (§5.3).
  static const notchHeal = 60.0;

  /// El tocón rebrota a los 2 días y es árbol completo al 3.º (§5.6).
  static const sproutAt = 2 * day, grownAt = 3 * day;

  /// Ramas, guijarros, matas, bayas y arbustos vuelven al día (§2).
  static const smallRegrow = day;

  /// Fundidos de la fruta del arbusto (s, §5.7.1): se va rápido al
  /// sacudirlo y vuelve, sin prisa, al recargarse.
  static const berryFadeOut = 0.35, berryFadeIn = 1.2;

  /// Golpes para partir un tronco caído y para deshacer un tronco corto.
  static const splitHits = 4, logHits = 3;

  /// Golpes extra para romper el tocón y para cortar un arbusto.
  static const stumpHits = 5, bushHits = 2;

  /// Largo de un tronco corto (a escala del árbol de hoy).
  static const logLength = 1.0;

  /// Golpes para derribar un árbol de tronco [radius] (§5.3): 4 a 8
  /// (chico 5, común 6, grande 8). Calibrado al grosor de los árboles de
  /// hoy (radio 0,1–0,22); antes eran 5–15 y 11 golpes sin aviso parecían
  /// «no se puede talar» (§5.10).
  static int hitsToFell(double radius) =>
      (4 + 25 * (radius - 0.07)).round().clamp(4, 8);

  /// Alcance del hacha a un árbol en pie (§5.10): del pecho al borde del
  /// tronco, de costado.
  static const treeReach = 1.0;

  /// Largo del tronco caído (§5.11.2): del corte [cut] al fin del fuste
  /// [stemTop] (sin copa); sin fuste conocido, hasta el alto [height].
  /// Nunca menos de 0,3 u.
  static double fallenLength(double height, double stemTop, double cut) {
    final top = stemTop > cut + 0.3 ? math.min(stemTop, height) : height;
    return math.max(0.3, top - cut);
  }

  /// Altura del corte de un árbol de alto [treeHeight] cuando la hoja le
  /// pegó a [y] u de su base (§5.13): entre [cutMin] (un poco sobre la
  /// raíz) y el menor de [cutMax] (lo que alcanza el viajero con el
  /// hacha) y el 40 % del árbol.
  static double cutAt(double y, double treeHeight) =>
      y.clamp(cutMin, math.max(cutMin, math.min(cutMax, treeHeight * 0.4)))
          .toDouble();

  /// Lo más bajo y lo más alto que corta el hacha (u sobre la base).
  static const cutMin = 0.05, cutMax = 0.5;

  /// Un golpe a más de esto (u) de la muesca abierta abre una nueva ahí
  /// (§5.13): la de antes deja de contar.
  static const newNotchGap = 0.12;

  /// El tajo que la hoja no barrió igual pega a lo que apuntas si es de
  /// talar (§5.17.1): un árbol en pie, un tocón o un tronco caído. El
  /// aviso ya dice que está al alcance; si el clic no sumara, el hacha
  /// parece dibujada y nada más.
  static bool axeByAim(ChopAimKind kind) => kind != ChopAimKind.other;

  /// El sacudón de un tronco golpeado: dura [joltTime] s.
  static const joltTime = 0.28;

  /// Cuánto se corre el tronco (en radios) a los [t] s del golpe: un
  /// empujón del 35 % que rebota y se apaga.
  static double jolt(double t) {
    if (t < 0 || t >= joltTime) return 0;
    final k = t / joltTime;
    return 0.35 * math.sin(k * 3 * math.pi) * (1 - k) * (1 - k);
  }
}

/// Lo que apunta el hacha (§5.17.1).
enum ChopAimKind { tree, stump, log, other }

/// Números del pico en las piedras del mundo (`recursos.md` §5.12).
abstract final class RockTuning {
  /// Golpes para partir una piedra de [width] u de ancho: 3 a 12 (una de
  /// 0,35 u: 4; de 1 u: 6; una enorme de 3,5 u: 12).
  static int hitsToBreak(double width) =>
      (3 + 2.5 * width).round().clamp(3, 12);

  /// Alcance extra del pico por cada u de ancho: la cara de una piedra
  /// está a 0,8–1,2 anchos de su eje (el aviso se mide al eje).
  static const reachExtra = 0.45;

  /// Etapas de lascas: una al 25, 50 y 75 % de los golpes.
  static const stages = 4;

  /// La etapa (0..3) con [damage] golpes de [need].
  static int stageOf(double damage, int need) =>
      (damage * stages / need).floor().clamp(0, stages - 1);
}

/// Los golpes que lleva un árbol (o un tronco o un tocón): cuánto daño,
/// desde qué lados y cuándo fue el último.
class HitState {
  HitState(
      {this.damage = 0, List<double>? sides, this.lastHit = 0, this.height})
      : sides = sides ?? [];

  double damage;

  /// Altura de la muesca sobre la base (§5.13): la del primer golpe de
  /// una muesca nueva. Null: la de siempre (`ResourceNode.cutHeight`).
  double? height;

  /// Ángulo de cada golpe alrededor del tronco (rad).
  final List<double> sides;
  double lastHit;

  /// El lado promedio de los golpes (media circular).
  double get side {
    if (sides.isEmpty) return 0;
    var x = 0.0, y = 0.0;
    for (final a in sides) {
      x += math.cos(a);
      y += math.sin(a);
    }
    return math.atan2(y, x);
  }

  /// Hondura de la muesca (0..1) para un total de [needed].
  double depth(int needed) => (damage / needed).clamp(0.0, 1.0);

  /// La muesca ya se cerró (nadie la golpeó en [ChopTuning.notchHeal]).
  bool healed(double now) => now - lastHit > ChopTuning.notchHeal;

  /// Un golpe a [height] empieza una muesca nueva: la de antes se curó, o
  /// pega claramente en otro lado del fuste (a más de
  /// [ChopTuning.newNotchGap], §5.13).
  bool startsNew(double? height, double now, {bool heals = true}) =>
      (heals && healed(now)) ||
      (height != null &&
          this.height != null &&
          (height - this.height!).abs() > ChopTuning.newNotchGap);

  /// [heals]: false en una piedra (sus lascas no se curan, §5.12).
  void hit(double angle, double amount, double now,
      {bool heals = true, double? height}) {
    if (startsNew(height, now, heals: heals)) {
      damage = 0;
      sides.clear();
      this.height = null;
    }
    // La muesca nace donde pegó el primer golpe y ahí se queda: los
    // siguientes cerca la ahondan.
    if (damage == 0 && sides.isEmpty) this.height = height;
    damage += amount;
    sides.add(angle);
    if (sides.length > 16) sides.removeAt(0);
    lastHit = now;
  }

  Map<String, Object> toJson() => {
        'd': damage,
        'l': sides,
        't': lastHit,
        'y': ?height,
      };

  static HitState fromJson(Map<String, Object?> m) => HitState(
        damage: (m['d'] as num?)?.toDouble() ?? 0,
        sides: [
          for (final v in (m['l'] as List?) ?? const [])
            if (v is num) v.toDouble(),
        ],
        lastHit: (m['t'] as num?)?.toDouble() ?? 0,
        height: (m['y'] as num?)?.toDouble(),
      );
}

/// Hacia dónde cae un árbol (§5.4): al lado opuesto de la muesca, con
/// ±10° que salen del id (los mismos en todas las PCs).
double fallAngle(double notchSide, int nodeId) {
  final jitter = (((nodeId * 2654435761) >> 7) % 2001 - 1000) / 1000;
  return notchSide + math.pi + jitter * 10 * math.pi / 180;
}

/// Cuánto sueltan las cosas (§5.4–5.7). [roll] es un número fijo por nodo
/// (0..1) para que todas las PCs den lo mismo.
abstract final class Yields {
  /// Troncos cortos que salen de un árbol de alto [height].
  static int logsFor(double height) =>
      (height / ChopTuning.logLength * 0.8).round().clamp(2, 4);

  /// Madera de un tronco corto.
  static int woodPerLog(double roll) => 4 + (roll * 3).floor().clamp(0, 2);

  static ({int leaves, int sticks, int resin}) crown(
          double roll, bool pine) =>
      (
        leaves: 3 + (roll * 4).floor().clamp(0, 3),
        sticks: 2 + (roll * 7 % 3).floor().clamp(0, 2),
        resin: pine && roll < 0.2 ? 1 : 0,
      );

  /// Carbón de un árbol quemado (`fuego.md` §7.1): 2–4, más el grande.
  static int charcoal(double roll, double height) =>
      2 + (roll * 2).floor().clamp(0, 1) + (height > 2.5 ? 1 : 0);

  /// Qué parte del árbol queda en pie, chamuscada, al quemarse.
  static const burntStump = 0.3;

  static ({int wood, int resin}) stump(double roll, bool pine) =>
      (wood: 2, resin: pine ? 1 + (roll * 2).floor().clamp(0, 1) : 0);

  /// Al cortar un arbusto: palos 1–2 y hojas 2–3; el de rama seca
  /// (arrancado) palos 3–4 y hojas 0–1 (§5.7).
  static ({int sticks, int leaves}) bush(double roll, {bool dry = false}) =>
      dry
          ? (
              sticks: 3 + (roll * 2).floor().clamp(0, 1),
              leaves: (roll * 2).floor().clamp(0, 1),
            )
          : (
              sticks: 1 + (roll * 2).floor().clamp(0, 1),
              leaves: 2 + (roll * 2).floor().clamp(0, 1),
            );

  /// Bayas al sacudir un arbusto que las tiene.
  static const berriesPerShake = 3;

  /// Palos al sacudir un arbusto (§5.7): 1–2; el de rama seca 2–3.
  static int shakeSticks(double roll, {bool dry = false}) =>
      (dry ? 2 : 1) + (roll * 2).floor().clamp(0, 1);

  static int fiber(double roll) => 1 + (roll * 2).floor().clamp(0, 1);

  /// Lo que da una piedra de [width] u al partirse (§5.12), contando la
  /// piedra de cada lasca (3): 4–10 piedras; pedernal 1 de cada 3
  /// piedras de 1 u o más (2 en las enormes).
  static ({int stone, int flint}) rock(double width, double roll) => (
        stone: (2 + 2.5 * width).round().clamp(4, 10),
        flint: width >= 1 && roll < 1 / 3 ? (width >= 1.8 ? 2 : 1) : 0,
      );

  /// 1 de cada 4 guijarros es pedernal.
  static bool isFlint(double roll) => roll < 0.25;
}

/// Un número fijo 0..1 por id (para lo que debe salir igual en todas las
/// PCs).
double rollOf(int id, [int salt = 0]) {
  var h = (id ^ (salt * 0x9E3779B9)) & 0x7FFFFFFFFFFFFFFF;
  h = (h ^ (h >> 33)) * 0x7f51afd7ed558ccd;
  h = h ^ (h >> 29);
  return (h & 0xFFFFFF) / 0x1000000;
}

/// Lo que pasa al golpear un nodo con [kind]: cuántos golpes pide.
int hitsFor(ResourceNode n) => switch (n.kind) {
      NodeKind.tree => ChopTuning.hitsToFell(n.trunkRadius * n.scale),
      NodeKind.bush => ChopTuning.bushHits,
      NodeKind.rock => RockTuning.hitsToBreak(n.scale),
      _ => 1,
    };
