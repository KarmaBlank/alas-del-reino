import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'culture.dart';
import 'duel.dart';

/// Aldea, la ciudad de la liga o el campamento de un entrenador solo (en
/// una pista o arena, sin casas) (`aldeas_y_liga.md` §4). Los
/// asentamientos al azar (§14) suman caserío, pueblo, ciudad y ruinas.
enum VillageKind { village, city, camp, hamlet, town, metropolis, ruin }

/// Qué es cada edificio (§5). Torre o campanario, muro roto y estela de
/// las ruinas (§14).
enum BuildingKind {
  house,
  market,
  sage,
  masterHall,
  stadium,
  tower,
  ruin,
  stele,
}

/// Un edificio, en el plano tangente de su aldea: centro (u, v) en u,
/// [yaw] (radianes, 0 = mira hacia +u), medidas y alturas sobre el mar.
class Building {
  const Building({
    required this.kind,
    required this.u,
    required this.v,
    required this.yaw,
    required this.width,
    required this.depth,
    required this.height,
    required this.base,
    required this.floor,
    required this.windows,
    this.color = 0,
  });

  final BuildingKind kind;
  final double u, v, yaw;
  final double width, depth, height;

  /// Abajo del zócalo (bajo el suelo más bajo de las esquinas) y el piso.
  final double base, floor;
  final int windows;

  /// Color del toldo o del estandarte (0: el de la cultura).
  final int color;

  /// El mismo edificio con otro uso.
  Building as(BuildingKind k) => Building(
    kind: k,
    u: u,
    v: v,
    yaw: yaw,
    width: width,
    depth: depth,
    height: height,
    base: base,
    floor: floor,
    windows: windows,
    color: color,
  );
}

/// Oficio de un aldeano (§6).
enum VillagerRole { trader, sage, master, trainer, neighbor }

/// Carácter (cambia lo que dice).
enum Temper { kind, grumpy, curious, shy }

/// Un encargo opcional (§7): traer [count] de [item], o mostrar una
/// criatura de la especie [species] (o de la familia, si [family] no es
/// null).
class QuestDef {
  const QuestDef({
    required this.id,
    this.item,
    this.count = 0,
    this.species,
    this.family,
    required this.rewardItem,
    required this.rewardCount,
    this.hint,
  });

  final String id;
  final String? item;
  final int count;
  final int? species;
  final String? family;
  final String rewardItem;
  final int rewardCount;

  /// Pista del Códice que da al cumplirlo (o null).
  final String? hint;

  bool get isShow => item == null;
}

/// Un aldeano: quién es y su rutina (§6). Los puntos están en el plano de
/// su aldea (u, v, altura sobre el mar).
class Villager {
  Villager({
    required this.id,
    required this.name,
    required this.role,
    required this.temper,
    required this.home,
    required this.work,
    required this.plaza,
    required this.legs,
    required this.team,
    required this.level,
    required this.shift,
    required this.tint,
    this.quest,
    this.element,
    this.folk = -1,
    this.night = false,
    this.patrol,
  });

  /// Sereno: trabaja de noche (su horario va corrido 12 h, §14.4).
  final bool night;

  /// Vuelta que da en su trabajo (u, v, h por punto, cerrada), o null.
  final Float32List? patrol;

  /// Raza (índice en `FolkRoster.all`), o −1: la de su aldea (§14.1).
  final int folk;

  /// «aldea:3:5».
  final String id;
  final String name;
  final VillagerRole role;
  final Temper temper;

  /// Puntos (u, v, h): la puerta de su casa, su trabajo y su lugar en la
  /// plaza.
  final Vector3 home, work, plaza;

  /// Caminos casa→trabajo, trabajo→plaza y plaza→casa: (u, v, h) cada
  /// ~0,5 u, siguiendo el suelo.
  final List<Float32List> legs;
  final List<DuelCreature> team;
  final int level;

  /// Corre su horario (horas, ±0,4) para que no se muevan todos juntos.
  final double shift;

  /// Color de su ropa (0xRRGGBB).
  final int tint;
  final QuestDef? quest;

  /// Elemento del maestro (nombre del enum), o null.
  final String? element;
}

/// Una aldea ya armada. Es función de la semilla: no se guarda.
class Village {
  Village({
    required this.id,
    required this.name,
    required this.kind,
    required this.culture,
    required this.continentId,
    required this.x,
    required this.y,
    required this.z,
    required this.ground,
    required this.radius,
    required this.buildings,
    required this.people,
    required this.level,
    this.folk = 0,
    List<String>? rumors,
  }) : rumors = rumors ?? [];

  /// Lo que se cuenta de otros lugares cercanos (§14.4). Lo llena el
  /// planificador al final.
  final List<String> rumors;

  final int id;
  final String name;
  final VillageKind kind;

  /// Raza del lugar (índice en `FolkRoster.all`, §14.1).
  final int folk;

  /// Tiene gente que vive ahí (no campamento ni ruina).
  bool get inhabited => kind != VillageKind.camp && kind != VillageKind.ruin;

  /// Aldea o ciudad de la liga (con arena, maestro y estadio, §4).
  bool get leagueSite => kind == VillageKind.village || kind == VillageKind.city;

  /// «caserío», «pueblo», «ruinas»… (§14.2).
  String get kindLabel => switch (kind) {
    VillageKind.village => 'aldea',
    VillageKind.city => 'ciudad de la liga',
    VillageKind.camp => 'campamento',
    VillageKind.hamlet => 'caserío',
    VillageKind.town => 'pueblo',
    VillageKind.metropolis => 'ciudad',
    VillageKind.ruin => 'ruinas',
  };

  /// «un caserío», «una ciudad», «unas ruinas».
  String get kindWithArticle => switch (kind) {
    VillageKind.village || VillageKind.city || VillageKind.metropolis =>
      'una $kindLabel',
    VillageKind.ruin => 'unas ruinas',
    _ => 'un $kindLabel',
  };
  final CultureId culture;
  final int continentId;

  /// Centro (dirección unitaria) y altura del suelo ahí.
  final double x, y, z, ground;

  /// Hasta dónde llegan sus casas (u).
  final double radius;
  final List<Building> buildings;
  final List<Villager> people;

  /// Nivel de la zona (de 5 cerca del inicio a 40 en lo más lejano).
  final int level;

  /// Índice del maestro de la liga en [League.masters], o null.
  int? masterSlot;

  Vector3 get direction => Vector3(x, y, z);

  /// Base del plano tangente (la misma para armar, dibujar y caminar).
  (Vector3, Vector3) get basis => tangentBasis(direction);

  /// Dirección unitaria del punto (u, v) del plano, en un planeta de
  /// radio [planetRadius].
  Vector3 at(double u, double v, double planetRadius) {
    final (e1, e2) = basis;
    return (direction + (e1 * u + e2 * v) / planetRadius)..normalize();
  }
}

/// Base del plano tangente en [n] (unitaria): dos ejes perpendiculares.
(Vector3, Vector3) tangentBasis(Vector3 n) {
  final helper = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
  final e1 = n.cross(helper)..normalize();
  final e2 = n.cross(e1)..normalize();
  return (e1, e2);
}
