import 'combat_course.dart';

/// Lo que la guía necesita saber del juego para ver si cumpliste un paso
/// (`guia.md` §2). Lo arma la presentación; aquí no se toca el mundo.
class GuideSnapshot {
  const GuideSnapshot({
    this.walked = 0,
    this.flownSeconds = 0,
    this.riddenSeconds = 0,
    this.birdTamed = false,
    this.feathers = 0,
    this.shrines = 0,
    this.wood = 0,
    this.stone = 0,
    this.hasCampfireItem = false,
    this.campfirePlaced = false,
    this.hasAxe = false,
    this.seen = 0,
    this.bonded = 0,
    this.bases = 0,
  });

  /// Unidades caminadas a pie, segundos en el aire montado en el ave y
  /// segundos montado en una criatura.
  final double walked, flownSeconds, riddenSeconds;
  final int feathers, shrines, wood, stone, seen, bonded, bases;
  final bool hasCampfireItem, campfirePlaced;

  /// Hay un hacha en la mochila (`guia.md` §2, paso «Haz un hacha»).
  final bool hasAxe;

  /// El ave del nido ya es tuya (`mount.md` §16).
  final bool birdTamed;

  /// La misma, con los segundos montado en una criatura.
  GuideSnapshot withRidden(double seconds) => GuideSnapshot(
    walked: walked,
    flownSeconds: flownSeconds,
    riddenSeconds: seconds,
    birdTamed: birdTamed,
    feathers: feathers,
    shrines: shrines,
    wood: wood,
    stone: stone,
    hasCampfireItem: hasCampfireItem,
    campfirePlaced: campfirePlaced,
    hasAxe: hasAxe,
    seen: seen,
    bonded: bonded,
    bases: bases,
  );
}

/// Un paso de «Primeros pasos»: qué hacer, con qué teclas y cuándo se da
/// por hecho. [id] es lo que se guarda (el orden puede cambiar).
class GuideStep {
  const GuideStep(this.id, this.title, this.body, this.keys, this.done);

  final String id, title, body, keys;
  final bool Function(GuideSnapshot s) done;
}

/// Los pasos de `guia.md` §2, en orden. Desde 2026-12-07 se empieza sin
/// ave: primero lo que se hace a pie y con la montura de cerca del
/// inicio; el ave del nido y el vuelo vienen después.
final List<GuideStep> guideSteps = [
  GuideStep(
    'camina',
    'Camina y mira',
    'Da unos pasos por el mundo. Ojo: las caídas altas lastiman. Si te '
        'quedas sin vida vuelves a la fogata que fijaste (R junto a ella).',
    'WASD caminar · Shift correr · Espacio saltar · clic: mirar con el mouse',
    (s) => s.walked >= 15,
  ),
  // El circuito de combate (`tutorial_combate.md` §6): sus subpasos los
  // lleva [Guide.course]; la tarjeta los muestra en su lugar.
  GuideStep(
    Guide.combat,
    'Aprende a pelear',
    'Sigue la marca ⟡ en la brújula hasta el claro de práctica.',
    'E en el armero',
    (s) => false,
  ),
  GuideStep(
    'santuario',
    'Despierta un santuario',
    'Busca el rayo de luz (el punto dorado del radar). Los de cerca del '
        'inicio tienen 3 puertas de luz en el suelo: pásalas todas, a pie, '
        'antes de que se apaguen.',
    'Corre por las 3 puertas en 24 s · Shift correr',
    (s) => s.shrines >= 1,
  ),
  GuideStep(
    'criatura',
    'Encuentra una criatura',
    'Cerca del inicio anda una criatura que se puede montar. Acércate '
        'hasta verla bien: queda en tu Códice.',
    'J abre el Códice',
    (s) => s.seen >= 1,
  ),
  GuideStep(
    'vinculo',
    'Dómala',
    'Dale la comida que le gusta hasta 3 corazones (el Códice dice cuál), '
        'o gánale una pelea: rendida, se deja. Luego mantén H.',
    'Comida en la mano: dásela o lánzala · Mantén H domarla · X llamarla',
    (s) => s.bonded >= 1,
  ),
  GuideStep(
    'montar',
    'Móntala',
    'Súbete a tu criatura y recorre un poco el mundo con ella.',
    'E montarla y bajarte · WASD · Shift correr',
    (s) => s.riddenSeconds >= 3 || s.flownSeconds >= 4,
  ),
  // Sin hacha no sale madera (`recursos.md` §5.10): primero se arma.
  GuideStep(
    'hacha',
    'Haz un hacha',
    'Junta 3 palos (ramas del suelo), 2 fibras (hierba alta) y 2 '
        'pedernales (salen entre los guijarros). Arma el hacha en el '
        'inventario.',
    'E recoger · Mantén E arrancar hierba · Tab inventario',
    (s) =>
        s.hasAxe || s.wood >= 3 || s.hasCampfireItem || s.campfirePlaced,
  ),
  GuideStep(
    'materiales',
    'Tala un árbol y junta piedra',
    'Con el hacha en la mano, golpea el tronco de un árbol hasta que '
        'caiga; parte el tronco en leña. Recoge guijarros para la piedra.',
    'Clic: golpear con el hacha · E recoger · 1–8 elegir en la barra',
    (s) =>
        (s.wood >= 3 && s.stone >= 5) || s.hasCampfireItem || s.campfirePlaced,
  ),
  GuideStep(
    'fogata',
    'Arma y pon una fogata',
    'Abre el inventario y arma una fogata (5 piedras y 3 maderas). '
        'Ponla con la fogata en la mano y fíjala: ahí reapareces.',
    'Tab inventario · 1–8 elegir en la barra · clic poner · R fijar reaparición',
    (s) => s.campfirePlaced,
  ),
  GuideStep(
    'ave',
    'Doma el ave de su nido',
    'En lo alto, cerca del inicio, hay un ave posada en su nido. Junta 3 '
        'bayas de los arbustos y llévaselas.',
    'E recoger bayas · E junto al ave: darle las bayas',
    (s) => s.birdTamed || s.flownSeconds >= 4,
  ),
  GuideStep(
    'volar',
    'Monta el ave y vuela',
    'Acércate a tu ave (o llámala) y súbete.',
    'E montar o llamarla · Espacio aletear · W/S subir y bajar · Shift impulso',
    (s) => s.flownSeconds >= 4,
  ),
  GuideStep(
    'plumas',
    'Junta plumas doradas',
    'Vuela a través de las plumas que brillan. Cada pluma mejora tu vuelo.',
    'Pasa volando por encima · el contador sale arriba al centro',
    (s) => s.feathers >= 3,
  ),
  GuideStep(
    'base',
    'Funda tu base',
    'Junto a tu fogata, entra a construir y funda tu base.',
    'B construir · clic fundar · 1–9 piezas · R girar · B salir',
    (s) => s.bases >= 1,
  ),
];

/// El avance por los pasos. [index] == número de pasos: guía terminada.
class Guide {
  Guide({
    this.index = 0,
    this.hidden = false,
    List<GuideStep>? steps,
    CombatCourse? course,
  }) : steps = steps ?? guideSteps,
       course = course ?? CombatCourse();

  final List<GuideStep> steps;
  int index;
  bool hidden;

  /// El circuito de combate (`tutorial_combate.md`), que es el paso
  /// [combat] de la guía.
  final CombatCourse course;

  /// Id del paso del circuito.
  static const combat = 'combate';

  /// Se está en el circuito ahora.
  bool get inCourse => current?.id == combat && course.active;

  bool get finished => index >= steps.length;
  GuideStep? get current => finished ? null : steps[index];

  /// Avanza por todos los pasos que ya están hechos. Devuelve si cambió
  /// el paso.
  bool update(GuideSnapshot s) {
    final from = index;
    while (!finished && _done(steps[index], s)) {
      index++;
    }
    return index != from;
  }

  /// El circuito se cumple terminándolo o saltándolo; un guardado viejo
  /// no lo fuerza (§6).
  bool _done(GuideStep st, GuideSnapshot s) =>
      st.id == combat ? course.over || course.legacy : st.done(s);

  /// Se guarda el **id** del paso (el orden cambió el 2026-12-07).
  Map<String, Object?> toJson() => {
    'paso': index,
    'id': current?.id ?? fin,
    'oculta': hidden,
    'combate': course.toJson(),
  };

  /// Id guardado cuando la guía terminó.
  static const fin = 'fin';

  /// Cuántos pasos tenía la guía antes de guardar ids (2026-12-06).
  static const legacyLength = 9;

  static Guide fromJson(Map<String, Object?> j) {
    final hidden = j['oculta'] == true;
    final id = j['id'];
    final int index;
    if (id is String) {
      if (id == fin) {
        index = guideSteps.length;
      } else {
        final i = guideSteps.indexWhere((s) => s.id == id);
        index = i < 0 ? 0 : i;
      }
    } else {
      // Guardado viejo (solo el número, con el orden de antes): si la había
      // terminado sigue terminada; si no, vuelve al principio y [update]
      // salta sola lo que ya está hecho.
      final old = (j['paso'] as num?)?.toInt() ?? 0;
      index = old >= legacyLength ? guideSteps.length : 0;
    }
    // Sin `combate`: si aún no pasó del circuito, lo hace entero; si no,
    // es un guardado viejo (`tutorial_combate.md` §5).
    final c = j['combate'];
    final atStart = index <= guideSteps.indexWhere((s) => s.id == combat);
    return Guide(
      index: index,
      hidden: hidden,
      course: CombatCourse.fromJson(
        c is Map<String, Object?> ? c : null,
        fresh: atStart,
      ),
    );
  }
}
