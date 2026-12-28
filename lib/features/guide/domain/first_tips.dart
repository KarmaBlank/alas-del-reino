import '../../threads/domain/thread_powers.dart';

/// Lo que los avisos necesitan saber del juego ahora mismo (`guia.md`
/// §2.1). Lo arma la presentación.
class TipFacts {
  const TipFacts({
    required this.has,
    this.held,
    this.fighting = false,
    this.health = 1,
    this.bonded = 0,
    this.riding = false,
    this.flying = false,
    this.powers = const ThreadPowers(0),
    this.night = false,
    this.bases = 0,
    this.stations = 0,
    this.villages = 0,
  });

  /// Si llevas el objeto (en la barra o la mochila).
  final bool Function(String id) has;

  /// Lo que llevas en la mano.
  final String? held;
  final bool fighting, riding, flying, night;

  /// Vida, 0–1.
  final double health;
  final int bonded, bases, stations, villages;

  /// Los hilos que ya tienes (`santuarios_y_mazmorras.md` §3).
  final ThreadPowers powers;
}

/// Un aviso de «Primera vez»: por un objeto ([items]) o por un hecho
/// ([when]). Los de [fight] pueden salir en plena pelea.
class FirstTip {
  const FirstTip(
    this.id,
    this.title,
    this.body,
    this.keys, {
    this.items = const [],
    this.when,
    this.fight = false,
  });

  final String id, title, body, keys;
  final List<String> items;
  final bool Function(TipFacts f)? when;
  final bool fight;

  /// Si ya pasó lo que lo dispara (tener el objeto o el hecho).
  bool met(TipFacts f) => (when?.call(f) ?? false) || items.any(f.has);
}

/// Los avisos, en orden de prioridad (`guia.md` §2.1).
final List<FirstTip> firstTips = [
  FirstTip(
    'pelea',
    'Una pelea',
    'Cuando la criatura brille va a pegar: esquiva o bloquea. Nadie muere: '
        'se cansa, y rendida se deja domar.',
    'Clic atacar · clic derecho bloquear · Ctrl esquivar',
    when: (f) => f.fighting,
    fight: true,
  ),
  FirstTip(
    'herido',
    'Te queda poca vida',
    'Aléjate: la vida vuelve sola si pasas un rato sin daño. Si te quedas '
        'sin vida reapareces en tu fogata sin perder nada.',
    'Shift correr · Ctrl esquivar',
    when: (f) => f.health < 0.4,
    fight: true,
  ),
  const FirstTip(
    'espada',
    'Tu primera arma',
    'Tres clics seguidos hacen un combo; mantenerlo carga un golpe fuerte. '
        'Practica con los muñecos del claro, cerca de donde empezaste.',
    'Clic atacar · mantén clic: fuerte · clic derecho bloquear',
    items: ['espada', 'lanza', 'maza'],
  ),
  const FirstTip(
    'escudo',
    'Espada y escudo',
    'El escudo para casi todo el golpe. Si lo levantas justo cuando te van '
        'a pegar es un parry y el otro queda abierto.',
    'Clic atacar · mantén clic derecho: escudo',
    items: ['espada_escudo'],
  ),
  const FirstTip(
    'mandoble',
    'Mandoble',
    'Lento, pero barre ancho y rompe la guardia. Pega y sal: gasta mucha '
        'estamina.',
    'Clic atacar · mantén clic: barrido · Ctrl esquivar',
    items: ['mandoble'],
  ),
  const FirstTip(
    'arco',
    'Tu primer arco',
    'Cuanto más tensas, más lejos y más fuerte va la flecha. Necesitas '
        'flechas en la mochila y no puedes bloquear.',
    'Mantén clic tensar · suelta disparar · clic derecho cancelar',
    items: ['arco', 'arco_cobre', 'arco_hierro'],
  ),
  const FirstTip(
    'hechizos',
    'Bastón y varita',
    'Lanzan hechizos y gastan maná, que vuelve solo. Mantener el clic carga '
        'el hechizo. Se aprenden más con pergaminos.',
    'Clic lanzar · mantén clic cargar · R cambiar hechizo',
    items: ['baston', 'varita'],
  ),
  const FirstTip(
    'hacha',
    'Tu primera hacha',
    'Golpea el tronco donde quieras cortarlo. Cuando el árbol caiga, sigue '
        'con el tronco del suelo para sacar la madera.',
    '1–8 llevarla en la mano · clic talar',
    items: ['hacha_piedra', 'hacha_roca', 'hacha_cobre', 'hacha_hierro'],
  ),
  const FirstTip(
    'pico',
    'Tu primer pico',
    'Pica la roca y entra a las cuevas: ahí están el cobre y el carbón. El '
        'hierro es más duro y pide un pico de cobre.',
    '1–8 llevarlo en la mano · mantén clic picar',
    items: ['pico_piedra', 'pico_cobre', 'pico_hierro'],
  ),
  const FirstTip(
    'armadura',
    'Tu primera armadura',
    'Póntela para recibir menos daño. En Personaje ves cuánto resta cada '
        'una antes de elegir.',
    'Con ella en la mano, clic · o Esc → Personaje',
    items: ['peto_corteza', 'cota_cuero', 'cota_escamas', 'manto_plumas'],
  ),
  const FirstTip(
    'complemento',
    'Tu primer complemento',
    'Da una ventaja pequeña mientras lo llevas. Solo puedes usar uno a la '
        'vez: en Personaje ves qué hace.',
    'Con él en la mano, clic · o Esc → Personaje',
    items: ['colmillo', 'pluma_ligera', 'brote', 'lazo', 'ojo_halcon'],
  ),
  const FirstTip(
    'cana',
    'Tu primera caña',
    'Apunta al agua y lanza. Cuando el corcho se hunda, clava y recoge. Los '
        'peces se cocinan y sirven para domar monturas de agua.',
    'Mantén clic y suelta: lanzar · clic clavar · mantén clic recoger',
    items: ['cana'],
  ),
  const FirstTip(
    'azada',
    'Tu primera azada',
    'Ara la tierra dentro de tu base, siembra y riega. Lo maduro se cosecha '
        'y da comida para ti y tus animales.',
    'Clic y arrastrar: arar · semilla en la mano: clic sembrar',
    items: ['azada', 'azada_cobre', 'azada_hierro'],
  ),
  const FirstTip(
    'regadera',
    'Tu primera regadera',
    'Llénala en cualquier agua y riega lo sembrado: seco, no crece.',
    'Clic en el agua: llenar · clic en el cultivo: regar',
    items: ['regadera', 'regadera_cobre', 'regadera_hierro'],
  ),
  const FirstTip(
    'martillo',
    'El martillo',
    'Con él construyes lo que quieras: paredes, pisos, techos y estaciones. '
        'Se construye donde sea, no hace falta terreno plano.',
    'Clic colocar · Q catálogo · R girar · clic derecho desarmar',
    items: ['martillo'],
  ),
  const FirstTip(
    'fogata',
    'Tu primera fogata',
    'Ponla donde quieras vivir y fíjala: si te quedas sin vida, reapareces '
        'ahí. También cocina, y es el centro de tu base.',
    'En la mano, clic poner · R fijar reaparición',
    items: ['fogata'],
  ),
  const FirstTip(
    'mena',
    'Encontraste metal',
    'La mena se funde en un horno y sale un lingote. El horno se construye '
        'en tu base y quema madera o carbón.',
    'B construir · E en el horno: encargar',
    items: ['mena_cobre', 'mena_hierro'],
  ),
  const FirstTip(
    'lingote',
    'Tu primer lingote',
    'Con lingotes y un yunque haces hachas, picos, azadas y arcos mejores. '
        'El pico de cobre ya rompe hierro.',
    'B construir el yunque · E encargar',
    items: ['lingote_cobre', 'lingote_hierro'],
  ),
  const FirstTip(
    'comida',
    'Comida para cocinar',
    'Junto a una fogata se vuelve un plato que te ayuda un rato. Cruda '
        'también sirve: muchas criaturas la quieren.',
    'Junto a la fogata, Tab · o lánzala con clic a una criatura',
    items: ['carne', 'huevo'],
  ),
  const FirstTip(
    'bayas',
    'Bayas',
    'Sobre una cumbre, no muy lejos del inicio, da vueltas un ave. Súbele '
        '3 bayas a su nido, con riendas de cobre, y aguanta su primer vuelo.',
    'E junto al ave: darle las bayas',
    items: ['baya'],
  ),
  const FirstTip(
    'riendas',
    'Tus primeras riendas',
    'Con ellas en la mochila aguantas criaturas más grandes. Las de fibra '
        'sirven para las medianas, las de cobre para las grandes y el ave, y '
        'las de hierro para las gigantes.',
    'J libro: qué pide cada una',
    items: ['riendas_fibra', 'riendas_cobre', 'riendas_hierro'],
  ),
  FirstTip(
    'domada',
    '¡Tu primera criatura!',
    'Te sigue y pelea a tu lado. Su habilidad se carga en la pelea. En el '
        'libro ves qué come, qué sabe hacer y si se monta.',
    'X llamarla · Q su habilidad · V guardarla o sacarla · J libro',
    when: (f) => f.bonded >= 1,
  ),
  FirstTip(
    'montar',
    'Vas montado',
    'Tu montura se cansa si corre mucho: déjala respirar y dale de comer. '
        'Montado también peleas.',
    'WASD · Shift correr · E bajarte · clic su técnica',
    when: (f) => f.riding,
  ),
  FirstTip(
    'volar',
    '¡Estás volando!',
    'Aletear gasta estamina; bajar en picada te da velocidad gratis para '
        'volver a subir.',
    'Espacio aletear · W/S subir y bajar · Shift impulso · E bajarte',
    when: (f) => f.flying,
  ),
  FirstTip(
    'planear',
    'Ahora planeas',
    'Salta desde un lugar alto y mantén Espacio: se teje una tela de luz '
        'entre tus manos. También al bajarte de tu montura en el aire.',
    'En el aire, mantén Espacio · W más rápido · S frenar',
    when: (f) => f.powers.glide > 0,
  ),
  FirstTip(
    'gancho',
    'Ahora tienes un gancho',
    'Se prende de rocas, árboles y techos. Suéltalo a medio camino para '
        'salir volando, o tíraselo a tu criatura para montarla de una.',
    'Mira y mantén Z · suelta Z para salir volando',
    when: (f) => f.powers.hook > 0,
  ),
  FirstTip(
    'noche',
    'Cae la noche',
    'Hay criaturas que solo salen de noche y algunas atacan. La luz de una '
        'fogata o una antorcha las mantiene lejos.',
    'T antorcha · E en la fogata: descansar',
    when: (f) => f.night,
  ),
  FirstTip(
    'base',
    'Tu primera base',
    'Aquí puedes poner estaciones, cofres, huerto y camas. Tus criaturas '
        'pueden quedarse a trabajar.',
    'B vista de obra · Q catálogo · K guardar en los cofres',
    when: (f) => f.bases >= 1,
  ),
  FirstTip(
    'estacion',
    'Tu primera estación',
    'Encarga aquí y sigue con lo tuyo. Una criatura que sepa el oficio la '
        'atiende sola, con lo que haya en los cofres cercanos.',
    'E abrir la estación',
    when: (f) => f.stations >= 1,
  ),
  FirstTip(
    'aldea',
    'Una aldea',
    'Aquí puedes comprar, vender y conocer gente. Vuelve cuando tengas algo '
        'que cambiar.',
    'E hablar',
    when: (f) => f.villages >= 1,
  ),
];

/// La cola de avisos (`guia.md` §2.1): de a uno, sin repetir. Dart puro.
class FirstTips {
  FirstTips({Set<String>? seen, this.prime = false, List<FirstTip>? tips})
    : seen = seen ?? {},
      tips = tips ?? firstTips;

  final List<FirstTip> tips;

  /// Los que ya salieron (es lo que se guarda).
  final Set<String> seen;

  /// Partida de antes de los avisos: la primera mirada marca como visto
  /// todo lo que ya tienes.
  bool prime;

  /// Cuánto dura cada uno, la pausa entre dos y la espera de un objeto
  /// que no tomaste en la mano (s).
  static const showFor = 10.0, pause = 3.0, bagWait = 5.0;

  /// El que se ve ahora.
  FirstTip? current;
  double _left = 0, _rest = 0;
  final Map<String, double> _inBag = {};

  /// Pasan [dt] s. [blocked]: hay otra tarjeta en su lugar. [silent]: la
  /// guía está oculta y lo que pase cuenta como visto. Devuelve si cambió
  /// algo (hay que guardar o repintar).
  bool update(
    TipFacts f,
    double dt, {
    bool blocked = false,
    bool silent = false,
  }) {
    if (prime || silent) {
      prime = false;
      final had = current != null;
      current = null;
      final before = seen.length;
      seen.addAll([
        for (final t in tips)
          if (t.met(f)) t.id,
      ]);
      return had || seen.length != before;
    }
    // Lo que llevas en la mochila sigue madurando aunque haya otra tarjeta.
    for (final t in tips) {
      if (t.items.isEmpty || seen.contains(t.id)) continue;
      if (t.items.any(f.has)) {
        _inBag[t.id] = (_inBag[t.id] ?? 0) + dt;
      } else {
        _inBag.remove(t.id);
      }
    }
    final now = current;
    if (now != null) {
      _left -= dt;
      // Empezó una pelea: el que no es de pelear deja su lugar.
      final out = f.fighting && !now.fight;
      if (_left > 0 && !blocked && !out) return false;
      current = null;
      _rest = out ? 0 : pause;
      return true;
    }
    if (_rest > 0) _rest -= dt;
    if (blocked || _rest > 0) return false;
    for (final t in tips) {
      if (seen.contains(t.id) || (f.fighting && !t.fight)) continue;
      final ready =
          (t.when?.call(f) ?? false) ||
          t.items.contains(f.held) ||
          (_inBag[t.id] ?? 0) >= bagWait;
      if (!ready) continue;
      seen.add(t.id);
      current = t;
      _left = showFor;
      return true;
    }
    return false;
  }
}
