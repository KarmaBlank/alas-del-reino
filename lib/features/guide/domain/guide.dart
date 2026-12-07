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
    this.seen = 0,
    this.bonded = 0,
    this.bases = 0,
  });

  /// Unidades caminadas a pie, segundos en el aire montado en el ave y
  /// segundos montado en una criatura.
  final double walked, flownSeconds, riddenSeconds;
  final int feathers, shrines, wood, stone, seen, bonded, bases;
  final bool hasCampfireItem, campfirePlaced;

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
    'Da unos pasos por el mundo.',
    'WASD caminar · Shift correr · Espacio saltar · clic: mirar con el mouse',
    (s) => s.walked >= 15,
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
  GuideStep(
    'materiales',
    'Junta madera y piedra',
    'Golpea árboles y rocas para sacar materiales.',
    'Clic: golpear con lo que tienes en la mano · E recoger · Tab inventario',
    (s) =>
        (s.wood >= 3 && s.stone >= 5) || s.hasCampfireItem || s.campfirePlaced,
  ),
  GuideStep(
    'fogata',
    'Arma y pon una fogata',
    'Abre el inventario y arma una fogata (5 piedras y 3 maderas). '
        'Ponla con la fogata en la mano. Ahí reapareces.',
    'Tab inventario · 1–8 elegir en la barra · clic poner',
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
  Guide({this.index = 0, this.hidden = false, List<GuideStep>? steps})
    : steps = steps ?? guideSteps;

  final List<GuideStep> steps;
  int index;
  bool hidden;

  bool get finished => index >= steps.length;
  GuideStep? get current => finished ? null : steps[index];

  /// Avanza por todos los pasos que ya están hechos. Devuelve si cambió
  /// el paso.
  bool update(GuideSnapshot s) {
    final from = index;
    while (!finished && steps[index].done(s)) {
      index++;
    }
    return index != from;
  }

  /// Se guarda el **id** del paso (el orden cambió el 2026-12-07).
  Map<String, Object?> toJson() => {
    'paso': index,
    'id': current?.id ?? fin,
    'oculta': hidden,
  };

  /// Id guardado cuando la guía terminó.
  static const fin = 'fin';

  /// Cuántos pasos tenía la guía antes de guardar ids (2026-12-06).
  static const legacyLength = 9;

  static Guide fromJson(Map<String, Object?> j) {
    final hidden = j['oculta'] == true;
    final id = j['id'];
    if (id is String) {
      if (id == fin) return Guide(index: guideSteps.length, hidden: hidden);
      final i = guideSteps.indexWhere((s) => s.id == id);
      return Guide(index: i < 0 ? 0 : i, hidden: hidden);
    }
    // Guardado viejo (solo el número, con el orden de antes): si la había
    // terminado sigue terminada; si no, vuelve al principio y [update]
    // salta sola lo que ya está hecho.
    final old = (j['paso'] as num?)?.toInt() ?? 0;
    return Guide(
      index: old >= legacyLength ? guideSteps.length : 0,
      hidden: hidden,
    );
  }
}
