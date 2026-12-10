import 'dart:math' as math;

import '../../inventory/domain/item_catalog.dart';
import 'folk.dart';
import 'village.dart';
import 'village_planner.dart';
import 'village_progress.dart';

/// Cómo se convenció a un aldeano de mudarse a tu base
/// (`aldeas_y_liga.md` §15).
enum RecruitWay { friendship, payment, mission }

/// Qué sabe fabricar en la base (§15.4); la granja decide en qué
/// estación trabaja cada oficio.
enum RecruitCraft {
  /// Huerta (lo de `granja.md` §9.1).
  farmer,

  /// Yunque y horno.
  smith,

  /// Telar.
  weaver,

  /// Mesa de trabajo.
  carpenter,
}

/// Qué pide la misión de un aldeano antes de mudarse (§15.2).
enum RecruitMissionKind {
  /// Traer [RecruitMission.count] de [RecruitMission.item].
  fetch,

  /// Ir a conocer el asentamiento [RecruitMission.village].
  visit,

  /// Leer una estela de las ruinas [RecruitMission.village].
  read,
}

class RecruitMission {
  const RecruitMission.fetch(this.item, this.count, this.text)
    : kind = RecruitMissionKind.fetch,
      village = -1;
  const RecruitMission.visit(this.village, this.text)
    : kind = RecruitMissionKind.visit,
      item = null,
      count = 0;
  const RecruitMission.read(this.village, this.text)
    : kind = RecruitMissionKind.read,
      item = null,
      count = 0;

  final RecruitMissionKind kind;
  final String? item;
  final int count;

  /// Id del asentamiento o ruinas (visitar, leer), o −1.
  final int village;

  /// «Tráeme 6 cuero», «Ve a conocer Tirvanel (pueblo, al norte)».
  final String text;
}

/// Lo que pide un aldeano para mudarse (§15.2): las tres vías a la vez.
class RecruitTerms {
  const RecruitTerms(this.pay, this.mission);

  /// Pago en objetos (no hay monedas en el juego).
  final Map<String, int> pay;
  final RecruitMission mission;
}

/// Lo que recibe la granja cuando un aldeano se muda (§15.4): quién es,
/// de dónde viene y cómo se ve (su raza).
typedef Recruit = ({
  String villagerId,
  int villageId,
  String villageName,
  String name,
  int folk,
  String folkName,
  int tint,
  int skin,
  double tall,
  double wide,
  String trade,
  RecruitCraft craft,
  RecruitWay way,
});

/// Reglas de reclutar aldeanos (§15). Dart puro.
abstract final class RecruitRules {
  /// Amistad que alcanza para que se mude sin pedir nada.
  static const friendNeeded = 60;

  /// Amistad mínima para que te escuche (pago o misión).
  static const listenFrom = 20;

  /// Quién se puede mudar: vecinos, comerciantes y entrenadores de los
  /// asentamientos con gente. Los maestros y los sabios no dejan su lugar;
  /// el ermitaño tampoco.
  static bool canRecruit(Village v, Villager p) {
    if (!v.inhabited) return false;
    if (v.kind == VillageKind.hamlet && v.people.length < 2) return false;
    return switch (p.role) {
      VillagerRole.neighbor ||
      VillagerRole.trader ||
      VillagerRole.trainer => true,
      _ => false,
    };
  }

  static int _hash(String s) {
    var h = 0x811c9dc5;
    for (final c in s.codeUnits) {
      h = ((h ^ c) * 0x01000193) & 0x7fffffff;
    }
    return h;
  }

  /// Su oficio en palabras («comerciante», «vecina de la huerta»…).
  static String trade(Village v, Villager p) => switch (p.role) {
    VillagerRole.trader => 'comerciante',
    VillagerRole.trainer => 'entrenador',
    _ when v.kind == VillageKind.hamlet => 'hortelano',
    _ when p.night => 'sereno',
    _ => 'vecino',
  };

  /// Su oficio en la base (§15.4): los de caserío y el sereno, la
  /// huerta; los comerciantes tejen; los de montaña y cumbres, herreros;
  /// los del bosque, carpinteros; los demás, por su id.
  static RecruitCraft craft(VillageWorld w, Village v, Villager p) {
    if (p.role == VillagerRole.trader) return RecruitCraft.weaver;
    if (v.kind == VillageKind.hamlet) return RecruitCraft.farmer;
    final folk = folkOf(w, v, p);
    final h = _hash(p.id);
    return switch (folk.home) {
      FolkHome.mountains || FolkHome.peaks when h % 3 != 0 => RecruitCraft.smith,
      FolkHome.forest when h % 3 != 0 => RecruitCraft.carpenter,
      _ => RecruitCraft.values[h % RecruitCraft.values.length],
    };
  }

  /// Nombre del oficio, neutro (lo dice el panel de la granja).
  static String craftLabel(RecruitCraft c) => switch (c) {
    RecruitCraft.farmer => 'huerta',
    RecruitCraft.smith => 'herrería',
    RecruitCraft.weaver => 'telar',
    RecruitCraft.carpenter => 'carpintería',
  };

  /// Lo que trae cada raza de su tierra (para el pago).
  static String _homeItem(FolkHome h) => switch (h) {
    FolkHome.coast => Items.concha,
    FolkHome.forest => Items.resina,
    FolkHome.mountains => Items.pedernal,
    FolkHome.peaks => Items.piedra,
    FolkHome.plains => Items.fibra,
  };

  static Folk folkOf(VillageWorld w, Village v, Villager p) =>
      w.roster[p.folk >= 0 ? p.folk : v.folk];

  /// Lo que pide (siempre lo mismo para la misma semilla).
  static RecruitTerms terms(VillageWorld w, Village v, Villager p) {
    final rng = math.Random(_hash(p.id) ^ 0x5eed);
    final folk = folkOf(w, v, p);
    final pay = <String, int>{
      Items.madera: 8 + rng.nextInt(5),
      Items.cuerda: 2 + rng.nextInt(3),
      _homeItem(folk.home): 4 + rng.nextInt(4),
    };
    if (p.role == VillagerRole.trader) pay[Items.cuero] = 2 + rng.nextInt(2);
    return RecruitTerms(pay, _mission(w, v, p, rng));
  }

  static RecruitMission _mission(
    VillageWorld w,
    Village v,
    Villager p,
    math.Random rng,
  ) {
    final roll = rng.nextInt(3);
    // Lo más cercano de cada tipo (por la dirección, sin radio).
    Village? nearest(bool Function(Village) ok) {
      Village? best;
      var bd = -2.0;
      for (final o in w.villages) {
        if (o.id == v.id || !ok(o)) continue;
        final d = o.direction.dot(v.direction);
        if (d > bd) {
          bd = d;
          best = o;
        }
      }
      return best;
    }

    if (roll == 1) {
      final ruin = nearest(
        (o) =>
            o.kind == VillageKind.ruin &&
            o.buildings.any((b) => b.kind == BuildingKind.stele),
      );
      if (ruin != null) {
        return RecruitMission.read(
          ruin.id,
          'Lee una estela de las ruinas de ${ruin.name} y cuéntame',
        );
      }
    }
    if (roll != 0) {
      final other = nearest(
        (o) => o.inhabited && o.kind != VillageKind.camp && o.people.length > 1,
      );
      if (other != null) {
        return RecruitMission.visit(
          other.id,
          'Ve a conocer ${other.name} (${other.kindLabel}) y vuelve',
        );
      }
    }
    final (item, count) = switch (rng.nextInt(4)) {
      0 => (Items.cuero, 4 + rng.nextInt(3)),
      1 => (Items.carne, 4 + rng.nextInt(3)),
      2 => (Items.pluma, 6 + rng.nextInt(4)),
      _ => (Items.baya, 10 + rng.nextInt(6)),
    };
    return RecruitMission.fetch(
      item,
      count,
      'Tráeme ${Items.of(item).name.toLowerCase()} ×$count',
    );
  }

  /// La misión de [p] está aceptada.
  static bool missionTaken(Villager p, VillageProgress pr) =>
      pr.recruitMissions.contains(p.id);

  /// Si ya la cumplió (sin contar lo que se entrega a mano: [has] dice si
  /// llevas los objetos de una misión de traer).
  static bool missionDone(
    RecruitMission m,
    VillageProgress pr, {
    required bool Function(String item, int count) has,
  }) => switch (m.kind) {
    RecruitMissionKind.fetch => has(m.item!, m.count),
    RecruitMissionKind.visit => pr.visited.contains(m.village),
    RecruitMissionKind.read => pr.lore.any(
      (id) => id.startsWith('estela:${m.village}:'),
    ),
  };

  /// Por qué todavía no se muda por esa vía, o null si sí.
  static String? blocked(
    RecruitWay way,
    RecruitTerms t,
    Villager p,
    VillageProgress pr, {
    required bool Function(String item, int count) has,
  }) {
    final f = pr.friendOf(p.id);
    switch (way) {
      case RecruitWay.friendship:
        return f >= friendNeeded
            ? null
            : 'Todavía no te conoce tanto (amistad $f de $friendNeeded)';
      case RecruitWay.payment:
        if (f < listenFrom) {
          return 'Charlen unos días primero (amistad $listenFrom)';
        }
        for (final e in t.pay.entries) {
          if (!has(e.key, e.value)) {
            return 'Te falta ${Items.of(e.key).name.toLowerCase()} ×${e.value}';
          }
        }
        return null;
      case RecruitWay.mission:
        if (f < listenFrom) {
          return 'Charlen unos días primero (amistad $listenFrom)';
        }
        if (!missionTaken(p, pr)) return 'Primero acepta la misión';
        return missionDone(t.mission, pr, has: has)
            ? null
            : 'Todavía no: ${t.mission.text}';
    }
  }

  /// Lo que se le entrega al mudarse por [way] (se saca de la mochila).
  static Map<String, int> cost(RecruitWay way, RecruitTerms t) => switch (way) {
    RecruitWay.payment => t.pay,
    RecruitWay.mission when t.mission.kind == RecruitMissionKind.fetch => {
      t.mission.item!: t.mission.count,
    },
    _ => const {},
  };

  /// Quién se muda, con su raza y su aspecto.
  static Recruit recruitOf(
    VillageWorld w,
    Village v,
    Villager p,
    RecruitWay way,
  ) {
    final folk = folkOf(w, v, p);
    return (
      villagerId: p.id,
      villageId: v.id,
      villageName: v.name,
      name: p.name,
      folk: folk.id,
      folkName: folk.name,
      tint: p.tint,
      skin: folk.skin,
      tall: folk.height,
      wide: folk.girth,
      trade: trade(v, p),
      craft: craft(w, v, p),
      way: way,
    );
  }
}

/// Cómo se tiñe la cabeza de `PersonMesh` para una piel (§14.1): la malla
/// trae la piel de los Llaneros; las demás razas multiplican canal por
/// canal por su piel dividida por esa, en lineal.
abstract final class RecruitLook {
  static const meshSkin = 0xdcb08e;

  static double _lin(int c) => math.pow(c / 255, 2.2).toDouble();

  /// Multiplicador (r, g, b) para el color de instancia de la cabeza.
  static (double, double, double) headTint(int skin) {
    double ch(int shift) =>
        (_lin((skin >> shift) & 255) / _lin((meshSkin >> shift) & 255))
            .clamp(0.0, 1.6);
    return (ch(16), ch(8), ch(0));
  }
}
