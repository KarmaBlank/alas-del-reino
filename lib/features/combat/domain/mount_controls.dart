import '../../creatures/domain/mount_strike.dart';
import 'mount_moves.dart';
import 'techniques.dart';

/// Una tecla montado en el HUD (`combate.md` §9.1): la tecla, qué hace y
/// cuánto falta (1 = lista).
typedef MountSlot = ({String key, String label, double ready});

/// Qué hace cada tecla montado, para que se lea en pantalla (§9.1). Dart
/// puro.
abstract final class MountControls {
  /// Las teclas de la pelea montada. [rider]: el arma del jinete manda el
  /// clic ('arco', 'hechizo', 'tajo' o null: la montura); [basic],
  /// [second] y [charged]: los nombres de las técnicas de la montura
  /// (null si no sabe); [basicLeft]/[basicFull] y [secondLeft]/
  /// [secondFull]: sus recargas (s); [charge]: la carga de Q (0–1).
  static List<MountSlot> slots({
    String? rider,
    String? basic,
    String? second,
    String? charged,
    double basicLeft = 0,
    double basicFull = 1,
    double secondLeft = 0,
    double secondFull = 1,
    double charge = 0,
  }) {
    double left(double l, double full) =>
        full <= 0 ? 1 : (1 - l / full).clamp(0.0, 1.0);
    final ranged = rider == 'arco' || rider == 'hechizo';
    return [
      (
        key: 'Clic',
        label: switch (rider) {
          'arco' => 'Tu arco',
          'hechizo' => 'Tu hechizo',
          'tajo' => 'Tu tajo',
          _ => basic ?? 'Sin técnica',
        },
        ready: rider != null ? 1.0 : left(basicLeft, basicFull),
      ),
      if (ranged)
        (key: 'Clic der.', label: rider == 'arco' ? 'Apuntar' : 'Barrera', ready: 1.0)
      else if (second != null)
        (key: 'Clic der.', label: second, ready: left(secondLeft, secondFull)),
      if (charged != null)
        (key: 'Q', label: charged, ready: charge.clamp(0.0, 1.0)),
      (key: 'Ctrl', label: 'Esquiva', ready: 1.0),
    ];
  }

  /// Cómo se mueve la montura con [move] y la técnica de tipo [kind]:
  /// la básica muerde, la de área pisa, la de golpe se encabrita y la
  /// embestida embiste.
  static MountStrikeKind strikeFor(MountMove move, TechniqueKind? kind) =>
      switch (kind) {
        TechniqueKind.area => MountStrikeKind.stomp,
        TechniqueKind.charge => MountStrikeKind.ram,
        TechniqueKind.strike || TechniqueKind.atPlayer =>
          move == MountMove.basic ? MountStrikeKind.bite : MountStrikeKind.shot,
        _ => move == MountMove.charged
            ? MountStrikeKind.ram
            : MountStrikeKind.bite,
      };

  /// El sacudón de cámara de cada golpe (rad: giro, cabeceo).
  static (double, double) kickFor(MountStrikeKind k) => switch (k) {
    MountStrikeKind.bite => (0.0, 0.015),
    MountStrikeKind.shot => (0.0, 0.02),
    MountStrikeKind.stomp => (0.0, 0.035),
    MountStrikeKind.ram => (0.0, 0.04),
  };
}
