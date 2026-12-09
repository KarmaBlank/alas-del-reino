import 'package:vector_math/vector_math.dart';

import 'colossus_kinds.dart';

/// Un titán visto desde las pistas (§11.8.1): su reino, dónde anda y qué
/// se sabe de él.
typedef TitanSpot = ({
  TitanRealm realm,
  Vector3 at,
  bool seen,
  bool rumored,
});

/// Las pistas para encontrar titanes jugando (`colosales.md` §11.8.1):
/// qué marca la brújula y de quién hablan en las aldeas. Dart puro.
abstract final class TitanHints {
  /// Hasta dónde marca la brújula a uno de tierra (u).
  static const landReach = 3000.0;

  /// Hasta dónde marca la brújula a uno de mar o de cielo (u).
  static const farReach = 9000.0;

  /// A cuánto del centro de una aldea se oyen los rumores (u).
  static const villageReach = 600.0;

  static double reachOf(TitanRealm realm) =>
      realm == TitanRealm.tierra ? landReach : farReach;

  /// Los índices de [titans] que marca la brújula desde [me]: los que
  /// están al alcance de su reino y, de cada reino, el más cercano visto o
  /// rumoreado a cualquier distancia. Sin repetir, en el orden de
  /// [titans].
  static List<int> marked(List<TitanSpot> titans, Vector3 me) {
    final out = <int>{};
    final known = <TitanRealm, int>{};
    for (var i = 0; i < titans.length; i++) {
      final t = titans[i];
      final d = t.at.distanceTo(me);
      if (d <= reachOf(t.realm)) out.add(i);
      if (!t.seen && !t.rumored) continue;
      final best = known[t.realm];
      if (best == null || d < titans[best].at.distanceTo(me)) {
        known[t.realm] = i;
      }
    }
    out.addAll(known.values);
    return out.toList()..sort();
  }

  /// A quién toca el rumor desde [me]: de cada reino, el más cercano que
  /// ni se vio ni era rumor (índices de [titans], en el orden de los
  /// reinos).
  static List<int> rumors(List<TitanSpot> titans, Vector3 me) => [
    for (final realm in TitanRealm.values) ?_nearest(titans, me, realm),
  ];

  static int? _nearest(List<TitanSpot> titans, Vector3 me, TitanRealm realm) {
    int? best;
    var bestD = double.infinity;
    for (var i = 0; i < titans.length; i++) {
      final t = titans[i];
      if (t.realm != realm || t.seen || t.rumored) continue;
      final d = t.at.distanceTo(me);
      if (d < bestD) {
        bestD = d;
        best = i;
      }
    }
    return best;
  }

  /// Cómo se mueve uno de [realm], para el aviso del rumor.
  static String verb(TitanRealm realm) => switch (realm) {
    TitanRealm.tierra => 'camina por tierra',
    TitanRealm.mar => 'nada en el mar',
    TitanRealm.cielo => 'vuela sobre las nubes',
  };

  /// «unos 14 km» / «unos 800 m».
  static String about(double meters) => meters >= 950
      ? 'unos ${(meters / 1000).round()} km'
      : 'unos ${(meters / 100).round() * 100} m';

  /// El aviso de los rumores: «En la aldea hablan de titanes: una Isla
  /// viva nada en el mar a unos 14 km y …. Salen en tu brújula.».
  static String rumorText(List<({String label, TitanRealm realm, double d})> heard) {
    final parts = [
      for (final h in heard) 'una ${h.label} ${verb(h.realm)} a ${about(h.d)}',
    ];
    final list = parts.length <= 1
        ? parts.join()
        : '${parts.sublist(0, parts.length - 1).join(', ')} y ${parts.last}';
    return 'En la aldea hablan de titanes: $list. Salen en tu brújula.';
  }
}
