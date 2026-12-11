import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Qué arde en una celda (`fuego.md` §1).
enum FireFuel {
  /// Nada: agua, arena, roca, nieve, pantano o construcciones.
  none,

  /// Pasto verde: arde poco y se propaga corto.
  grass,

  /// Pasto seco: arde fuerte y se propaga mucho.
  dryGrass,

  /// Un árbol (madera y hojas): arde largo y alto.
  tree;

  /// Cuánto arde (s, sin lluvia).
  double get burnTime => switch (this) {
        none => 0,
        grass => 3,
        dryGrass => 6,
        tree => 14,
      };

  /// Probabilidad de prender cada vecino en cada paso (sin lluvia).
  double get spread => switch (this) {
        none => 0,
        grass => 0.015,
        dryGrass => 0.10,
        tree => 0.06,
      };
}

/// Una celda que arde.
class FireCell {
  FireCell(this.key, this.center, this.fuel, this.left, this.hops);

  /// La celda en la rejilla ([FireField.keyOf]).
  final int key;

  /// El punto del suelo donde arde.
  final Vector3 center;
  final FireFuel fuel;

  /// Lo que le falta por arder (s, sin lluvia).
  double left;

  /// Cuántas celdas de pasto verde seguidas lleva la cadena (§1): con
  /// [FireField.grassHops] ya no prende más pasto verde.
  final int hops;

  /// 1 recién prendida, 0 apagándose.
  double get strength => (left / fuel.burnTime).clamp(0.0, 1.0);
}

/// Una celda ya quemada: no vuelve a prender hasta recuperarse.
typedef BurnedCell = ({Vector3 center, int at});

/// El fuego que se propaga por celdas del suelo (`fuego.md` §2). Dart
/// puro, a paso fijo y determinista: el dado es un hash de la semilla, la
/// celda, el paso y la dirección.
class FireField {
  /// Radio de la llama de la antorcha como fuente de fuego (u, §5).
  static const torchRadius = 0.25;

  /// Los árboles que terminaron de arder en los eventos [events] (§7.1):
  /// las celdas de árbol que prenden se anotan en [tracked] (clave →
  /// centro) y, al apagarse, se devuelve su centro.
  static List<Vector3> treesBurnt(
      List<List<num>> events, Map<int, Vector3> tracked) {
    final out = <Vector3>[];
    for (final e in events) {
      if (e.length < 2) continue;
      final key = e[1].toInt();
      if (e[0] == 0 && e.length >= 6 && e[5] == FireFuel.tree.index) {
        tracked[key] = Vector3(
            e[2].toDouble(), e[3].toDouble(), e[4].toDouble());
      } else if (e[0] == 1) {
        final c = tracked.remove(key);
        if (c != null) out.add(c);
      }
    }
    // Sin crecer sin tope si se pierden eventos.
    if (tracked.length > maxActive * 2) tracked.clear();
    return out;
  }

  FireField({
    required this.seed,
    required this.fuelAt,
    required this.toGround,
  });

  final int seed;

  /// Qué arde en ese punto del suelo (lo dice el mundo).
  final FireFuel Function(Vector3 ground) fuelAt;

  /// [p] llevado al suelo (por la vertical del planeta).
  final Vector3 Function(Vector3 p) toGround;

  /// Lado de la celda (u), paso fijo (s), topes y recuperación (s).
  static const cell = 0.8,
      tick = 0.25,
      maxActive = 96,
      maxBurned = 512,
      recover = 240.0,
      maxFuelCache = 4096,
      grassHops = 3;

  /// Con esta lluvia una flecha encendida se apaga al caer.
  static const rainDouses = 0.6;

  /// Pasos dados desde que nació el campo.
  int step = 0;

  /// Sigue a otro (el invitado del coop, §6): no propaga ni apaga por su
  /// cuenta; solo aplica los cambios del anfitrión ([applyEvents]) y deja
  /// correr el reloj.
  bool follower = false;

  /// Lo que cambió desde el último [takeEvents] (el anfitrión lo manda):
  /// `[0, clave, x, y, z, combustible, resto, saltos]` cuando prende una
  /// celda y `[1, clave, paso]` cuando se apaga.
  final List<List<num>> _events = [];

  /// Los cambios acumulados, y los olvida.
  List<List<num>> takeEvents() {
    final out = List.of(_events);
    _events.clear();
    return out;
  }

  /// Aplica los cambios del anfitrión, que iba en el paso [hostStep].
  void applyEvents(List<Object?> events, int hostStep) {
    for (final e in events.cast<List>()) {
      final key = (e[1] as num).toInt();
      if ((e[0] as num).toInt() == 0) {
        burned.remove(key);
        burning[key] = FireCell(
          key,
          Vector3((e[2] as num).toDouble(), (e[3] as num).toDouble(),
              (e[4] as num).toDouble()),
          FireFuel.values[(e[5] as num).toInt()],
          (e[6] as num).toDouble(),
          (e[7] as num).toInt(),
        );
      } else {
        final c = burning.remove(key);
        if (c != null) {
          burned[key] = (center: c.center, at: (e[2] as num).toInt());
        }
      }
    }
    if (hostStep > step) {
      step = hostStep;
      _acc = 0;
    }
    _forget();
  }
  double _acc = 0;

  /// Las celdas que arden, por clave.
  final Map<int, FireCell> burning = {};

  /// Las quemadas, en el orden en que se apagaron.
  final Map<int, BurnedCell> burned = {};
  final Map<int, FireFuel> _fuel = {};

  bool get active => burning.isNotEmpty;

  /// La celda del punto [p] (ya en el suelo) en la rejilla de [cell] u.
  static int keyOf(Vector3 p) {
    int q(double v) => ((v / cell).floor() + 32768) & 0xffff;
    return (q(p.x) << 32) | (q(p.y) << 16) | q(p.z);
  }

  /// Prende el suelo bajo [p]. false si no hay qué arda, ya arde, está
  /// quemado, llueve fuerte o se llegó a [maxActive].
  bool ignite(Vector3 p, {double rain = 0}) {
    if (rain >= rainDouses) return false;
    final g = toGround(p);
    return _light(keyOf(g), g, 0);
  }

  bool _light(int key, Vector3 ground, int fromHops, {FireFuel? from}) {
    if (burning.length >= maxActive || burning.containsKey(key)) return false;
    final b = burned[key];
    if (b != null) {
      if ((step - b.at) * tick < recover) return false;
      burned.remove(key);
    }
    final fuel = _fuelOf(key, ground);
    if (fuel == FireFuel.none) return false;
    var hops = 0;
    if (fuel == FireFuel.grass) {
      hops = from == FireFuel.grass ? fromHops + 1 : (from == null ? 0 : 1);
      if (hops > grassHops) return false;
    }
    final c = burning[key] =
        FireCell(key, ground.clone(), fuel, fuel.burnTime, hops);
    _events.add([0, key, c.center.x, c.center.y, c.center.z, fuel.index,
      c.left, hops]);
    return true;
  }

  FireFuel _fuelOf(int key, Vector3 ground) {
    final known = _fuel[key];
    if (known != null) return known;
    if (_fuel.length >= maxFuelCache) _fuel.clear();
    return _fuel[key] = fuelAt(ground);
  }

  /// Avanza [dt] con la lluvia [rain] (0–1) del lugar.
  void update(double dt, {double rain = 0}) {
    if (follower) {
      // Solo el reloj y el consumirse a la vista; apaga el anfitrión.
      _acc += dt;
      final n = (_acc / tick).floor();
      _acc -= n * tick;
      if (n > 0) {
        step += n;
        for (final c in burning.values) {
          c.left = math.max(0.05, c.left - n * tick);
        }
        _forget();
      }
      return;
    }
    if (burning.isEmpty) {
      // Sin fuego, el reloj sigue (lo quemado se recupera igual).
      _acc += dt;
      final n = (_acc / tick).floor();
      step += n;
      _acc -= n * tick;
      if (n > 0) _forget();
      return;
    }
    _acc += dt;
    while (_acc >= tick) {
      _acc -= tick;
      _tick(rain.clamp(0.0, 1.0));
    }
  }

  final List<(Vector3, int, FireFuel)> _new = [];
  final List<int> _out = [];

  void _tick(double rain) {
    step++;
    final burnRate = 1 / math.max(0.3, 1 - 0.7 * rain);
    _new.clear();
    _out.clear();
    for (final c in burning.values) {
      c.left -= tick * burnRate;
      // La lluvia frena la propagación; fuerte (≥ 0,5), la para.
      final p = c.fuel.spread * math.max(0.0, 1 - 2 * rain);
      for (var d = 0; d < 8; d++) {
        if (_roll(c.key, d) >= p) continue;
        final n = _neighbor(c.center, d);
        _new.add((n, c.hops, c.fuel));
      }
      if (c.left <= 0) _out.add(c.key);
    }
    for (final k in _out) {
      final c = burning.remove(k)!;
      burned[k] = (center: c.center, at: step);
      _events.add([1, k, step]);
    }
    for (final (n, hops, from) in _new) {
      final k = keyOf(n);
      _light(k, n, hops, from: from);
    }
    _forget();
  }

  void _forget() {
    while (burned.length > maxBurned) {
      burned.remove(burned.keys.first);
    }
    final old = <int>[];
    for (final e in burned.entries) {
      if ((step - e.value.at) * tick < recover) break;
      old.add(e.key);
    }
    old.forEach(burned.remove);
  }

  /// La celda vecina en la dirección [d] (0–7, cada 45°) del plano
  /// tangente, llevada al suelo.
  Vector3 _neighbor(Vector3 center, int d) {
    final up = center.normalized();
    final ref = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e = ref.cross(up)..normalize();
    final n = up.cross(e);
    final a = d * math.pi / 4;
    return toGround(center +
        (e * math.cos(a) + n * math.sin(a)) * (cell * (d.isOdd ? 1.42 : 1)));
  }

  /// El dado (0–1) de la celda [key] en este paso y dirección [d].
  double _roll(int key, int d) {
    var h = seed * 0x9E3779B1 ^ key ^ (step * 0x85EBCA77) ^ (d * 0xC2B2AE3D);
    h = (h ^ (h >> 31)) * 0x7FEB352D;
    h = (h ^ (h >> 29)) * 0x846CA68B;
    h ^= h >> 32;
    return (h & 0xffffff) / 0x1000000;
  }

  /// Cuánto se recuperó lo quemado en [key] (0 recién quemado, 1 listo).
  double recovered(BurnedCell b) =>
      ((step - b.at) * tick / recover).clamp(0.0, 1.0);

  /// Las fuentes que prenden flechas: centro y radio (§5).
  Iterable<({Vector3 center, double radius})> get sources sync* {
    for (final c in burning.values) {
      yield (center: c.center, radius: 0.5);
    }
  }

  Map<String, Object> toJson() => {
        's': step,
        'b': [
          for (final c in burning.values)
            [c.key, c.center.x, c.center.y, c.center.z, c.fuel.index, c.left,
              c.hops],
        ],
        'q': [
          for (final e in burned.entries)
            [e.key, e.value.center.x, e.value.center.y, e.value.center.z,
              e.value.at],
        ],
      };

  /// Sin fuego ni quemado (un mundo nuevo).
  void reset() {
    step = 0;
    _acc = 0;
    burning.clear();
    burned.clear();
    _events.clear();
  }

  void loadJson(Map<String, Object?> j) {
    step = (j['s'] as num).toInt();
    _acc = 0;
    _events.clear();
    burning.clear();
    burned.clear();
    for (final r in (j['b'] as List).cast<List>()) {
      final key = (r[0] as num).toInt();
      burning[key] = FireCell(
        key,
        Vector3((r[1] as num).toDouble(), (r[2] as num).toDouble(),
            (r[3] as num).toDouble()),
        FireFuel.values[(r[4] as num).toInt()],
        (r[5] as num).toDouble(),
        (r[6] as num).toInt(),
      );
    }
    for (final r in (j['q'] as List).cast<List>()) {
      burned[(r[0] as num).toInt()] = (
        center: Vector3((r[1] as num).toDouble(), (r[2] as num).toDouble(),
            (r[3] as num).toDouble()),
        at: (r[4] as num).toInt(),
      );
    }
  }
}
