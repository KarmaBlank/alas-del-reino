/// Lo que la guía necesita saber del juego para ver si cumpliste un paso
/// (`guia.md` §2). Lo arma la presentación; aquí no se toca el mundo.
class GuideSnapshot {
  const GuideSnapshot({
    this.walked = 0,
    this.flownSeconds = 0,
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

  /// Unidades caminadas a pie y segundos en el aire montado en el ave.
  final double walked, flownSeconds;
  final int feathers, shrines, wood, stone, seen, bonded, bases;
  final bool hasCampfireItem, campfirePlaced;
}

/// Un paso de «Primeros pasos»: qué hacer, con qué teclas y cuándo se da
/// por hecho.
class GuideStep {
  const GuideStep(this.title, this.body, this.keys, this.done);

  final String title, body, keys;
  final bool Function(GuideSnapshot s) done;
}

/// Los pasos de `guia.md` §2, en orden.
final List<GuideStep> guideSteps = [
  GuideStep(
    'Camina y mira',
    'Da unos pasos por el mundo.',
    'WASD caminar · Shift correr · Espacio saltar · clic: mirar con el mouse',
    (s) => s.walked >= 15,
  ),
  GuideStep(
    'Monta el ave y vuela',
    'Acércate a tu ave (o llámala) y súbete.',
    'E montar o llamarla · Espacio aletear · W/S subir y bajar · Shift impulso',
    (s) => s.flownSeconds >= 4,
  ),
  GuideStep(
    'Junta plumas doradas',
    'Vuela a través de las plumas que brillan. Cada pluma mejora tu vuelo.',
    'Pasa volando por encima · el contador sale arriba al centro',
    (s) => s.feathers >= 3,
  ),
  GuideStep(
    'Despierta un santuario',
    'Busca el rayo de luz (el punto dorado del radar). Los de cerca del '
        'inicio tienen 3 puertas de luz en el suelo: pásalas todas, a pie o '
        'en montura, antes de que se apaguen.',
    'Puertas a pie en 24 s · aros volando en 8 s · luego cruza su rayo '
        'volando para correr',
    (s) => s.shrines >= 1,
  ),
  GuideStep(
    'Junta madera y piedra',
    'Golpea árboles y rocas para sacar materiales.',
    'Clic: golpear con lo que tienes en la mano · E recoger · Tab inventario',
    (s) => (s.wood >= 3 && s.stone >= 5) || s.hasCampfireItem ||
        s.campfirePlaced,
  ),
  GuideStep(
    'Arma y pon una fogata',
    'Abre el inventario y arma una fogata (5 piedras y 3 maderas). '
        'Ponla con la fogata en la mano. Ahí reapareces.',
    'Tab inventario · 1–8 elegir en la barra · clic poner',
    (s) => s.campfirePlaced,
  ),
  GuideStep(
    'Encuentra una criatura',
    'Acércate a una criatura salvaje hasta verla bien: queda en tu Códice.',
    'J abre el Códice',
    (s) => s.seen >= 1,
  ),
  GuideStep(
    'Vincúlate con una',
    'Acércate despacio y extiende la mano hasta que confíe en ti.',
    'Mantén H · V sacarla o guardarla · X llamarla · E montarla',
    (s) => s.bonded >= 1,
  ),
  GuideStep(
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

  Map<String, Object?> toJson() => {'paso': index, 'oculta': hidden};

  static Guide fromJson(Map<String, Object?> j) => Guide(
    index: ((j['paso'] as num?)?.toInt() ?? 0).clamp(0, guideSteps.length),
    hidden: j['oculta'] == true,
  );
}
