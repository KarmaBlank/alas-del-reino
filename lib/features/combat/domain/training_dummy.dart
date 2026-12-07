import 'action_fight.dart';
import 'combatant.dart';
import 'elements.dart';

/// El muñeco de práctica (`combate.md` §18.5): un poste con un saco de
/// paja que se queda quieto, nunca ataca y nunca se cansa. Cada golpe
/// pasa por la misma cuenta que una salvaje ([ActionFight.playerHit]:
/// combo, carga, afinidad, estados y reacciones) y queda anotado para
/// mostrar el número. Dart puro; no entra en ninguna pelea ni en la red.
class TrainingDummy {
  TrainingDummy() {
    _reset();
  }

  /// Su clave entre los blancos (no choca con las de criaturas).
  static const key = 'muneco';

  /// Radio del saco para los golpes y las flechas, su alto y la altura
  /// del centro del saco sobre los pies (u; el viajero mide ~0,5).
  static const radius = 0.3, height = 0.6, center = 0.36;

  /// Sin golpes por este tiempo, se le van los estados (s).
  static const calmAfter = 4.0;

  static const _id = 'w0', _player = 'prueba';

  late ActionFight _fight;
  double _idle = 0;

  /// Los golpes recibidos: (daño, reacción, momento). Los últimos 20.
  final List<({int damage, bool reaction, double at})> hits = [];

  /// Reloj propio (s), para [hits].
  double clock = 0;

  Fighter get _bag => _fight.fighters[_id]!;

  void _reset() {
    _fight = ActionFight(
      zoneId: -1,
      seed: 7,
      wild: [
        Fighter(
          Combatant(
            id: _id,
            side: Side.wild,
            species: 0,
            seed: 0,
            level: 1,
            // Sin elemento: ninguna afinidad a favor ni en contra (×1).
            elements: const [],
            maxHp: 100000,
            atk: 0,
            def: 0,
            spd: 0,
            techniques: const [],
          ),
        ),
      ],
    )..firstStrikePending = false;
    _fight.join(_player);
  }

  /// Recibe [h]; devuelve el daño (lo mismo que le haría a una salvaje
  /// de nivel 1 sin defensa ni afinidad).
  int hit(PlayerHit h) {
    final before = _fight.events.length;
    final dmg = _fight.playerHit(_player, _id, h).round();
    final reacted = _fight.events
        .skip(before)
        .any((e) => e.kind == FightEventKind.reaction);
    _fight.events.clear();
    // Nunca se cansa: vuelve a estar entero.
    _bag.c.hp = _bag.c.maxHp.toDouble();
    _idle = 0;
    hits.add((damage: dmg, reaction: reacted, at: clock));
    if (hits.length > 20) hits.removeAt(0);
    return dmg;
  }

  /// Avanza [dt]: el reloj y, tras [calmAfter] sin golpes, se le van los
  /// estados (mojado, cargado, quemado…). Nunca ataca ni se mueve.
  void step(double dt) {
    clock += dt;
    _idle += dt;
    final bag = _bag;
    bag
      ..stagger = 0
      ..flinch = 0
      ..broken = 0;
    if (_idle > calmAfter && bag.c.statuses.isNotEmpty) {
      bag.c.statuses.clear();
    }
  }

  /// Los estados que tiene ahora (para el letrero).
  Iterable<Status> get statuses => _bag.c.statuses.keys;
}
