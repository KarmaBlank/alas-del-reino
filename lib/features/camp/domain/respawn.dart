import 'package:vector_math/vector_math.dart';

/// Un lugar donde reaparecer: una fogata o un lecho (`recursos.md` §9.4).
class RespawnSpot {
  const RespawnSpot(this.placeId, this.type, this.position, this.up);
  final int placeId;
  final String type;
  final Vector3 position, up;

  Map<String, Object> toJson() => {
        'i': placeId,
        'o': type,
        'p': [position.x, position.y, position.z],
        'u': [up.x, up.y, up.z],
      };

  static RespawnSpot? fromJson(Object? m) {
    if (m is! Map) return null;
    Vector3? v(Object? l) => l is List && l.length == 3
        ? Vector3((l[0] as num).toDouble(), (l[1] as num).toDouble(),
            (l[2] as num).toDouble())
        : null;
    final p = v(m['p']), u = v(m['u']);
    final id = m['i'], type = m['o'];
    if (p == null || u == null || id is! num || type is! String) return null;
    return RespawnSpot(id.toInt(), type, p, u);
  }
}

/// Los últimos lugares donde descansaste o dormiste, en un mundo. Manda
/// **el último que siga en pie**; si no queda ninguno, el prado inicial
/// (null).
class RespawnBook {
  RespawnBook([List<RespawnSpot>? spots]) : spots = spots ?? [];

  static const keep = 5;

  /// Del más viejo al más nuevo.
  final List<RespawnSpot> spots;

  /// Descansaste junto a [s], dormiste en él o lo fijaste.
  void set(RespawnSpot s) {
    spots.removeWhere((o) => o.placeId == s.placeId);
    spots.add(s);
    while (spots.length > keep) {
      spots.removeAt(0);
    }
  }

  /// El punto de reaparición: el último cuyo lugar todavía existe.
  RespawnSpot? current(bool Function(int placeId) exists) {
    for (var i = spots.length - 1; i >= 0; i--) {
      if (exists(spots[i].placeId)) return spots[i];
    }
    return null;
  }

  bool isCurrent(int placeId, bool Function(int) exists) =>
      current(exists)?.placeId == placeId;

  List<Object> toJson() => [for (final s in spots) s.toJson()];

  static RespawnBook fromJson(Object? data) => RespawnBook([
        if (data is List)
          for (final e in data)
            ?RespawnSpot.fromJson(e),
      ]);
}
