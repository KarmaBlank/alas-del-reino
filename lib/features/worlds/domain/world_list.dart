import 'dart:math' as math;

/// Un mundo guardado (`mundos.md` §2): su nombre, su semilla y dónde
/// guarda. [folder] vacío: la raíz del guardado («Mi primer mundo», la
/// partida de antes de los mundos, que no se mueve).
class WorldEntry {
  WorldEntry({
    required this.id,
    required this.name,
    required this.seed,
    this.folder = '',
    DateTime? created,
    this.lastPlayed,
  }) : created = created ?? DateTime.now();

  final String id;
  String name;
  final int seed;
  final String folder;
  final DateTime created;
  DateTime? lastPlayed;

  Map<String, Object?> toJson() => {
        'id': id,
        'nombre': name,
        'semilla': seed,
        'carpeta': folder,
        'creado': created.toIso8601String(),
        if (lastPlayed != null) 'jugado': lastPlayed!.toIso8601String(),
      };

  static WorldEntry? fromJson(Object? j) {
    if (j is! Map) return null;
    final id = j['id'], seed = j['semilla'];
    if (id is! String || id.isEmpty || seed is! num) return null;
    final name = j['nombre'];
    return WorldEntry(
      id: id,
      name: name is String && name.trim().isNotEmpty ? name : 'Mundo',
      seed: seed.toInt(),
      folder: j['carpeta'] is String ? j['carpeta'] as String : '',
      created: DateTime.tryParse('${j['creado']}'),
      lastPlayed: DateTime.tryParse('${j['jugado']}'),
    );
  }
}

/// La lista de mundos (`mundos.md` §2–§3). Dart puro: el guardado lo hace
/// `WorldStore`.
class WorldList {
  WorldList(this.worlds, {this.lastId});

  final List<WorldEntry> worlds;
  String? lastId;

  /// El mundo de antes de los mundos: la partida de siempre, en la raíz.
  static const firstId = 'principal';
  static const firstName = 'Mi primer mundo';
  static const firstSeed = 42;

  /// La lista nueva (o migrada): solo «Mi primer mundo», con la partida
  /// de la raíz tal como está (semilla 42, Códice clásico si ya tenía).
  factory WorldList.initial() => WorldList(
        [WorldEntry(id: firstId, name: firstName, seed: firstSeed)],
        lastId: firstId,
      );

  /// El último jugado (o el primero de la lista).
  WorldEntry get last =>
      byId(lastId) ?? (worlds.isEmpty ? WorldList.initial().worlds.first : worlds.first);

  WorldEntry? byId(String? id) {
    for (final w in worlds) {
      if (w.id == id) return w;
    }
    return null;
  }

  /// Los mundos, el último jugado primero.
  List<WorldEntry> get sorted {
    final l = [...worlds];
    l.sort((a, b) =>
        (b.lastPlayed ?? b.created).compareTo(a.lastPlayed ?? a.created));
    return l;
  }

  /// Agrega un mundo nuevo con su carpeta propia (`partidas\<id>\`).
  WorldEntry create(String name, int seed, {DateTime? now}) {
    final t = now ?? DateTime.now();
    var id = 'm${t.millisecondsSinceEpoch.toRadixString(36)}';
    var n = 2;
    while (byId(id) != null) {
      id = 'm${t.millisecondsSinceEpoch.toRadixString(36)}_${n++}';
    }
    final clean = name.trim().isEmpty ? 'Mundo ${worlds.length + 1}' : name.trim();
    final w = WorldEntry(id: id, name: clean, seed: seed, folder: id, created: t);
    worlds.add(w);
    return w;
  }

  /// Marca [id] como el que se está jugando.
  void played(String id, {DateTime? now}) {
    final w = byId(id);
    if (w == null) return;
    w.lastPlayed = now ?? DateTime.now();
    lastId = id;
  }

  /// Una semilla al azar para un mundo nuevo (positiva, < 2³⁰, como la
  /// de «planeta nuevo»).
  static int randomSeed([math.Random? r]) =>
      (r ?? math.Random()).nextInt(1 << 30);

  Map<String, Object?> toJson() => {
        'ultimo': lastId,
        'mundos': [for (final w in worlds) w.toJson()],
      };

  static WorldList fromJson(Object? j) {
    if (j is! Map) return WorldList.initial();
    final list = [
      for (final e in (j['mundos'] as List?) ?? const [])
        ?WorldEntry.fromJson(e),
    ];
    if (list.isEmpty) return WorldList.initial();
    // La partida de la raíz no se pierde aunque alguien la borre de la
    // lista a mano.
    if (!list.any((w) => w.folder.isEmpty)) {
      list.insert(0, WorldList.initial().worlds.first);
    }
    return WorldList(list, lastId: j['ultimo'] as String?);
  }
}
