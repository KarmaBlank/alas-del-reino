import 'dart:io';

import '../../building/domain/build_materials.dart';
import '../../digging/domain/dig_materials.dart';
import '../../farm/domain/farm_items.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../player/domain/hang_pose.dart';
import '../../resources/domain/chop_swing.dart';
import '../domain/combat_items.dart';
import '../domain/melee.dart';
import '../domain/weapon_pose.dart';

/// Un paso del guion de fotos: nombre, qué se empuña (null: nada), la
/// pose del arma que manda, el momento del golpe de herramienta (o null)
/// y si va en 3.ª persona.
typedef PhotoStep = (
  String name,
  String? item,
  WeaponPose? pose,
  double? swingT,
  bool third,
);

/// `--foto-arco <carpeta>` y `--foto-armas <carpeta>` (herramientas de
/// desarrollo, `combate.md` §18.18 y §18.23): con `--prueba`, ponen el
/// arma en la mano y pasan solas por sus poses, 3 s cada una, y escriben
/// el nombre de cada una en `estado.txt` de la carpeta; un script de
/// afuera saca la captura al cambiar. Al final escriben «fin» y cierran
/// el juego. No tocan el guardado (`--prueba`).
/// - `--foto-arco`: el arco (reposo, encajando, a medias, a tope, recién
///   suelto) en 1.ª y 3.ª persona.
/// - `--foto-armas`: reposo, golpe y bloqueo de cada arma y herramienta,
///   y el arco en reposo, tensado y en 3.ª persona.
/// - `--foto-mano`: cada arma mirando al suelo (§18.27).
/// - `--foto-balde`: el balde colgado del asa, vacío, lleno, echando,
///   mirando al suelo y en 3.ª persona (§18.28).
abstract final class BowPhoto {
  /// La carpeta de `estado.txt` (null: apagado).
  static String? dir;

  /// El guion de todas las armas (`--foto-armas`) en vez del del arco.
  static bool weapons = false;

  /// El guion de la mano contra el suelo (`--foto-mano`, §18.27).
  static bool ground = false;

  /// El guion del balde (`--foto-balde`, §18.28).
  static bool bucket = false;

  static bool get on => dir != null;

  static List<PhotoStep> get steps => bucket
      ? bucketSteps
      : ground
          ? groundSteps
          : weapons
              ? weaponSteps
              : bowSteps;

  /// El paso de ahora (null: todavía no empieza o ya terminó).
  static String? _name;

  /// Con `--foto-mano`, la cámara mira al suelo todo lo que se puede
  /// (después de la primera foto, que mira al frente); con `--foto-balde`,
  /// en los pasos «suelo».
  static bool get lookDown =>
      (ground && _shown >= 1) || (bucket && (_name?.contains('suelo') ?? false));

  /// La inclinación del balde que manda en las fotos (null: la del
  /// juego): a tope en los pasos «balde…echa» (`--foto-balde` y
  /// `--foto-armas`).
  static double? get pourTilt {
    final n = _name;
    return n != null && n.startsWith('balde') && n.contains('echa')
        ? HangPose.pourAngle
        : null;
  }

  /// `--foto-balde` (§18.28): el balde con la boca arriba al frente, lleno,
  /// echando, en 3.ª persona y mirando al suelo (al final: la cámara se
  /// queda abajo).
  static final List<PhotoStep> bucketSteps = [
    ('inicio', LiquidItems.balde, null, null, false),
    ('balde_frente', LiquidItems.balde, null, null, false),
    ('balde_agua_frente', LiquidItems.baldeAgua, null, null, false),
    ('balde_agua_echa', LiquidItems.baldeAgua, null, null, false),
    ('balde_agua_3p', LiquidItems.baldeAgua, null, null, true),
    ('balde_agua_echa_3p', LiquidItems.baldeAgua, null, null, true),
    ('balde_agua_suelo', LiquidItems.baldeAgua, null, null, false),
    ('balde_suelo', LiquidItems.balde, null, null, false),
  ];

  /// `--foto-mano` (§18.27): cada arma mirando al suelo todo lo que deja
  /// la cámara (~63°), en reposo y a media pasada; la mano no debe entrar
  /// en el pasto.
  static final List<PhotoStep> groundSteps = [
    ('inicio', CombatItems.espada, WeaponPose.rest, null, false),
    for (final (name, id, strike) in const [
      ('espada', CombatItems.espada, SwingKind.light1),
      ('mandoble', CombatItems.mandoble, SwingKind.heavy),
      ('lanza', CombatItems.lanza, SwingKind.light3),
      ('escudo', CombatItems.espadaEscudo, SwingKind.light1),
    ]) ...[
      ('suelo_${name}_reposo', id, WeaponPose.rest, null, false),
      ('suelo_${name}_golpe', id, WeaponPose.swingFrame(strike, 0.45), null,
          false),
    ],
    ('suelo_hacha', Items.hacha, null, null, false),
    ('suelo_hacha_golpe', Items.hacha, null, ChopSwing.impactAt, false),
    ('suelo_azada', FarmItems.azada, null, null, false),
    ('suelo_arco_tenso', CombatItems.arco, WeaponPose.bow(1), null, false),
  ];

  /// El guion del arco. La primera, sin arco: el inicio mirando al claro.
  static final List<PhotoStep> bowSteps = [
    ('inicio', null, null, null, false),
    for (final (name, draw, release, third) in const [
      ('reposo', 0.0, 0.0, false),
      ('encaja', 0.12, 0.0, false),
      ('medio', 0.5, 0.0, false),
      ('tenso', 1.0, 0.0, false),
      ('suelta', 0.0, 0.85, false),
      ('vuelve', 0.0, 0.15, false),
      ('reposo_3p', 0.0, 0.0, true),
      ('tenso_3p', 1.0, 0.0, true),
    ])
      (
        name,
        CombatItems.arco,
        WeaponPose.bow(draw, release: release),
        null,
        third,
      ),
  ];

  /// El bloqueo con el arma sola (la hoja cruzada al frente).
  static const block = WeaponPose(x: -0.04, y: 0.06, z: 0.02, roll: 1.25);

  /// El guion de todas las armas: reposo, golpe (a media pasada) y
  /// bloqueo; las herramientas, reposo y golpe.
  static final List<PhotoStep> weaponSteps = [
    ('inicio', null, null, null, false),
    for (final (name, id, strike) in const [
      ('espada', CombatItems.espada, SwingKind.light1),
      ('mandoble', CombatItems.mandoble, SwingKind.heavy),
      ('lanza', CombatItems.lanza, SwingKind.light3),
      ('maza', CombatItems.maza, SwingKind.light2),
    ]) ...[
      ('${name}_reposo', id, WeaponPose.rest, null, false),
      ('${name}_golpe', id, WeaponPose.swingFrame(strike, 0.45), null, false),
      ('${name}_bloqueo', id, block, null, false),
    ],
    ('escudo_reposo', CombatItems.espadaEscudo, WeaponPose.rest, null, false),
    (
      'escudo_golpe',
      CombatItems.espadaEscudo,
      WeaponPose.swingFrame(SwingKind.light1, 0.45),
      null,
      false,
    ),
    ('escudo_bloqueo', CombatItems.espadaEscudo, const WeaponPose(off: 1),
        null, false),
    for (final (name, id) in const [
      ('hacha', Items.hacha),
      ('pico', DigItems.pico),
      ('azada', FarmItems.azada),
      ('martillo', BuildMaterials.martillo),
    ]) ...[
      ('${name}_reposo', id, null, null, false),
      ('${name}_golpe', id, null, ChopSwing.impactAt, false),
    ],
    // El balde colgado del asa (§18.28).
    ('balde_vacio', LiquidItems.balde, null, null, false),
    ('balde_lleno', LiquidItems.baldeAgua, null, null, false),
    ('balde_lleno_echa', LiquidItems.baldeAgua, null, null, false),
    ('arco_reposo', CombatItems.arco, WeaponPose.bow(0), null, false),
    ('arco_tenso', CombatItems.arco, WeaponPose.bow(1), null, false),
    ('arco_reposo_3p', CombatItems.arco, WeaponPose.bow(0), null, true),
    ('arco_tenso_3p', CombatItems.arco, WeaponPose.bow(1), null, true),
  ];

  /// Espera a que cargue el mundo antes de empezar (s).
  static const warmUp = 14.0, hold = 3.0;

  static double _t = 0;
  static int _shown = -2;

  /// La pose del arma que manda (null: la del juego).
  static WeaponPose? pose;

  /// El momento del golpe de herramienta que manda (null: el del juego).
  static double? swingT;

  /// Avanza el guion. [equip] pone el arma en la mano; [thirdPerson]
  /// cambia la cámara.
  static void tick(
    double dt, {
    required void Function(String itemId) equip,
    required void Function(bool third) thirdPerson,
  }) {
    if (!on) return;
    _t += dt;
    if (_t < warmUp) return;
    final all = steps;
    final i = ((_t - warmUp) / hold).floor();
    if (i >= all.length) {
      if (_shown != all.length) {
        _shown = all.length;
        _name = null;
        pose = null;
        swingT = null;
        _write('fin');
        Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
      }
      return;
    }
    final (name, item, p, swing, third) = all[i];
    _name = name;
    pose = p;
    swingT = swing;
    if (i != _shown) {
      _shown = i;
      if (item != null) equip(item);
      thirdPerson(third);
      // La captura se saca a la mitad del paso (el cambio de cámara y
      // el fundido ya terminaron).
      Future<void>.delayed(const Duration(milliseconds: 1600), () {
        _write(name);
      });
    }
  }

  static void _write(String s) {
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
