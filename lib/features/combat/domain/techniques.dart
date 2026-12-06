import '../../creatures/domain/creature_family.dart';

/// Clases de técnica (`combate.md` §6.2).
enum TechniqueKind {
  /// Cuesta 0 Pulso y da +1.
  basic,

  /// Golpe a una.
  strike,

  /// A todas las del otro bando.
  area,

  /// Embestida: rompe (quiebra a una fisurada). No se puede hundida.
  charge,

  /// Solo salvajes: apunta a un jugador con marca de 1 s.
  atPlayer,
}

/// Una técnica: datos fijos.
class Technique {
  const Technique(this.id, this.name, this.element, this.kind);

  final String id;
  final String name;
  final CreatureElement element;
  final TechniqueKind kind;

  double get power => switch (kind) {
    TechniqueKind.basic => 1.0,
    TechniqueKind.strike => 1.4,
    TechniqueKind.area => 0.8,
    TechniqueKind.charge => 1.8,
    TechniqueKind.atPlayer => 1.2,
  };

  int get pulse => switch (kind) {
    TechniqueKind.basic => 0,
    TechniqueKind.strike || TechniqueKind.atPlayer => 1,
    TechniqueKind.area || TechniqueKind.charge => 2,
  };

  bool get physical =>
      kind == TechniqueKind.charge ||
      element == CreatureElement.earth ||
      element == CreatureElement.stone;

  /// Puntos de quiebre a cada blanco (Ecos: físico 6, mágico 4).
  double get breakPoints => physical ? 6 : 4;

  /// Si quiebra a una fisurada.
  bool get breaks => kind == TechniqueKind.charge;

  /// Nivel en que se aprende.
  int get level => switch (kind) {
    TechniqueKind.basic || TechniqueKind.strike || TechniqueKind.atPlayer => 1,
    TechniqueKind.area => 5,
    TechniqueKind.charge => 10,
  };
}

/// El catálogo (`combate.md` §6.2): 4 por elemento y una al jugador.
abstract final class Techniques {
  static const _f = CreatureElement.fire, _w = CreatureElement.water;
  static const _v = CreatureElement.wind, _p = CreatureElement.plant;
  static const _t = CreatureElement.earth, _s = CreatureElement.stone;
  static const _l = CreatureElement.light;
  static const _b = TechniqueKind.basic, _k = TechniqueKind.strike;
  static const _a = TechniqueKind.area, _c = TechniqueKind.charge;
  static const _j = TechniqueKind.atPlayer;

  static const List<Technique> all = [
    Technique('chispa', 'Chispa', _f, _b),
    Technique('llamarada', 'Llamarada', _f, _k),
    Technique('anillo_fuego', 'Anillo de fuego', _f, _a),
    Technique('carga_ignea', 'Carga ígnea', _f, _c),
    Technique('brasa_lanzada', 'Brasa lanzada', _f, _j),
    Technique('salpicon', 'Salpicón', _w, _b),
    Technique('chorro', 'Chorro', _w, _k),
    Technique('oleada', 'Oleada', _w, _a),
    Technique('marea_embiste', 'Marea que embiste', _w, _c),
    Technique('geiser', 'Géiser', _w, _j),
    Technique('soplo', 'Soplo', _v, _b),
    Technique('cuchilla_aire', 'Cuchilla de aire', _v, _k),
    Technique('remolino', 'Remolino', _v, _a),
    Technique('picada', 'Picada', _v, _c),
    Technique('rafaga_baja', 'Ráfaga baja', _v, _j),
    Technique('hojarasca', 'Hojarasca', _p, _b),
    Technique('latigo_liana', 'Látigo de liana', _p, _k),
    Technique('nube_esporas', 'Nube de esporas', _p, _a),
    Technique('raiz_embiste', 'Raíz que embiste', _p, _c),
    Technique('semilla_salta', 'Semilla saltarina', _p, _j),
    Technique('terron', 'Terrón', _t, _b),
    Technique('zarpazo_barro', 'Zarpazo de barro', _t, _k),
    Technique('temblor', 'Temblor', _t, _a),
    Technique('avalancha', 'Avalancha', _t, _c),
    Technique('pisoton', 'Pisotón', _t, _j),
    Technique('guijarro', 'Guijarro', _s, _b),
    Technique('puno_roca', 'Puño de roca', _s, _k),
    Technique('lluvia_piedras', 'Lluvia de piedras', _s, _a),
    Technique('cabezazo', 'Cabezazo de piedra', _s, _c),
    Technique('roca_lanzada', 'Roca lanzada', _s, _j),
    Technique('destello', 'Destello', _l, _b),
    Technique('rayo_luz', 'Rayo de luz', _l, _k),
    Technique('aurora', 'Aurora', _l, _a),
    Technique('lanza_luz', 'Lanza de luz', _l, _c),
    Technique('fogonazo', 'Fogonazo', _l, _j),
  ];

  static final Map<String, Technique> _byId = {for (final t in all) t.id: t};

  static Technique? byId(String id) => _byId[id];

  /// Las de [element] en orden de aprendizaje (sin la del jugador).
  static List<Technique> ofElement(CreatureElement element) => [
    for (final t in all)
      if (t.element == element && t.kind != TechniqueKind.atPlayer) t,
  ];

  /// La técnica «al jugador» de [element].
  static Technique atPlayer(CreatureElement element) => all.firstWhere(
    (t) => t.element == element && t.kind == TechniqueKind.atPlayer,
  );

  /// Las que sabe una criatura de estos [elements] a [level], en orden de
  /// aprendizaje (la básica del primer elemento siempre primero).
  static List<Technique> known(List<CreatureElement> elements, int level) {
    final out = <Technique>[];
    for (final kind in [_b, _k, _a, _c]) {
      for (final e in elements) {
        final t = ofElement(e).firstWhere((t) => t.kind == kind);
        if (t.level <= level) out.add(t);
      }
    }
    return out;
  }

  /// Las cuatro que lleva (las cuatro últimas aprendidas, con la básica
  /// del primer elemento siempre dentro).
  static List<Technique> loadout(List<CreatureElement> elements, int level) {
    final k = known(elements, level);
    if (k.length <= 4) return k;
    final basic = k.first;
    final rest = k.sublist(k.length - 3);
    return [basic, ...rest];
  }
}
