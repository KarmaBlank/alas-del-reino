import 'dart:collection';

import 'build_state.dart';
import 'pieces.dart';

/// Un número que nunca se repite: la marca de un cambio
/// (`rendimiento.md` §10.12). Dos marcas iguales, nada cambió.
abstract final class ChangeStamp {
  static int _last = 0;
  static int next() => ++_last;
}

/// Las piezas de un mundo con su lista por obra al día: quien pregunta
/// por una obra no recorre las de las demás, y [revOf] dice si cambió.
class PieceMap extends MapBase<int, PieceRecord> {
  final Map<int, PieceRecord> _all = {};
  final Map<int, Map<int, PieceRecord>> _byBase = {};
  final Map<int, int> _rev = {};
  final Map<int, (int, Map<PieceUse, List<PieceRecord>>)> _uses = {};
  final Map<int, (int, List<PieceRecord>)> _usable = {};

  /// La marca del último cambio en cualquier obra.
  int get revision => _revision;
  int _revision = 0;

  /// La marca del último cambio en las piezas de [base] (0: nunca tuvo).
  int revOf(int base) => _rev[base] ?? 0;

  /// Las piezas de [base], en el orden en que se pusieron.
  Iterable<PieceRecord> of(int base) => _byBase[base]?.values ?? const [];

  int countOf(int base) => _byBase[base]?.length ?? 0;

  /// Las piezas de [base] que sirven para [use], de la más vieja a la más
  /// nueva. La lista se arma una vez por cambio.
  List<PieceRecord> withUse(int base, PieceUse use) {
    final rev = revOf(base);
    var c = _uses[base];
    if (c == null || c.$1 != rev) {
      final by = <PieceUse, List<PieceRecord>>{};
      for (final p in of(base)) {
        (by[p.def.use] ??= []).add(p);
      }
      for (final l in by.values) {
        l.sort((a, b) => a.id.compareTo(b.id));
      }
      _uses[base] = c = (rev, by);
    }
    return c.$2[use] ?? const [];
  }

  /// Las piezas de [base] que sirven para algo (cofres, estaciones,
  /// camas…), en el orden en que se pusieron.
  List<PieceRecord> usable(int base) {
    final rev = revOf(base);
    final c = _usable[base];
    if (c != null && c.$1 == rev) return c.$2;
    final l = [
      for (final p in of(base))
        if (p.def.use != PieceUse.none) p,
    ];
    _usable[base] = (rev, l);
    return l;
  }

  void _touch(int base) => _revision = _rev[base] = ChangeStamp.next();

  @override
  PieceRecord? operator [](Object? key) => _all[key];

  @override
  void operator []=(int key, PieceRecord value) {
    final old = _all[key];
    if (identical(old, value)) return;
    if (old != null && old.base != value.base) {
      _byBase[old.base]?.remove(key);
      _touch(old.base);
    }
    _all[key] = value;
    (_byBase[value.base] ??= {})[key] = value;
    _touch(value.base);
  }

  @override
  PieceRecord? remove(Object? key) {
    final old = _all.remove(key);
    if (old == null) return null;
    _byBase[old.base]?.remove(key);
    _touch(old.base);
    return old;
  }

  @override
  void clear() {
    for (final b in _byBase.keys) {
      _touch(b);
    }
    _all.clear();
    _byBase.clear();
    _uses.clear();
    _usable.clear();
  }

  @override
  Iterable<int> get keys => _all.keys;
  @override
  Iterable<PieceRecord> get values => _all.values;
  @override
  int get length => _all.length;
  @override
  bool get isEmpty => _all.isEmpty;
  @override
  bool get isNotEmpty => _all.isNotEmpty;
  @override
  bool containsKey(Object? key) => _all.containsKey(key);
}

/// Las puertas abiertas; avisa cuál cambió.
class DoorSet extends SetBase<int> {
  DoorSet(this.onChange);

  final void Function(int id) onChange;
  final Set<int> _open = {};

  @override
  bool add(int value) {
    final did = _open.add(value);
    if (did) onChange(value);
    return did;
  }

  @override
  bool remove(Object? value) {
    final did = _open.remove(value);
    if (did) onChange(value! as int);
    return did;
  }

  @override
  bool contains(Object? element) => _open.contains(element);
  @override
  int? lookup(Object? element) => _open.lookup(element);
  @override
  Iterator<int> get iterator => _open.iterator;
  @override
  int get length => _open.length;
  @override
  Set<int> toSet() => _open.toSet();
}
