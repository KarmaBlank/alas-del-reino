/// Los cuatro estilos del armero (`tutorial_combate.md` §5).
enum CourseStyle {
  shield('espada_escudo', 'Espada y escudo', 'defensa firme'),
  twoHand('mandoble', 'Mandoble', 'golpes anchos y lentos'),
  bow('arco', 'Arco', 'de lejos, sin bloqueo'),
  staff('baston', 'Bastón', 'hechizos con maná');

  const CourseStyle(this.itemId, this.label, this.line);

  /// El objeto que da el armero.
  final String itemId;
  final String label, line;

  bool get melee => this == shield || this == twoHand;

  static CourseStyle? byId(String? id) {
    for (final s in values) {
      if (s.name == id) return s;
    }
    return null;
  }
}

/// Los subpasos del circuito (§4), en orden. Se guarda el id.
enum CourseStep {
  pick('t_elegir'),
  attack('t_atacar'),
  heavy('t_fuerte'),
  dodge('t_esquivar'),
  defend('t_defender'),
  bars('t_barras');

  const CourseStep(this.id);
  final String id;
}

/// Cómo le fue al jugador contra el muñeco de brazo (§3).
enum ArmOutcome { blocked, parried, barrier, dodged, hit }

/// Un golpe tuyo a una pieza del claro: a un muñeco o a la diana.
class CourseHit {
  const CourseHit({
    required this.target,
    this.heavy = false,
    this.charge = 0,
    this.arrow = false,
    this.spell = false,
    this.distance = 0,
  });

  /// Le diste a la diana (si no, a un muñeco).
  final bool target;
  final bool heavy, arrow, spell;

  /// La carga del fuerte, la tensión del arco o la carga del hechizo.
  final double charge;

  /// Desde cuántas u.
  final double distance;
}

/// Lo que ve la tarjeta.
typedef CourseCard = ({String title, String body, String keys});

/// El circuito de combate (`tutorial_combate.md`), Dart puro y
/// serializable: el subpaso, el estilo elegido y el cambio usado. Avanza
/// con lo que haces en el claro.
class CombatCourse {
  CombatCourse({
    this.step = CourseStep.pick,
    this.done = false,
    this.skipped = false,
    this.style,
    this.swapUsed = false,
    this.legacy = false,
  });

  CourseStep step;

  /// Terminado o saltado (F2).
  bool done, skipped;
  CourseStyle? style;
  bool swapUsed;

  /// Guardado de antes del circuito: el armero da uno y un cambio (§5).
  bool legacy;

  /// Cuánto se miran las barras para el último paso (s).
  static const barsTime = 4.0;

  /// Lo que pide cada paso (§4).
  static const attackHits = 3, dodges = 2, blocks = 2, parries = 1;
  static const bowShots = 3, bowFrom = 8.0, spellShots = 2;
  static const heavyCharge = 0.5, fullDraw = 0.95;

  // Contadores del paso actual.
  int _hits = 0, _dodges = 0, _blocks = 0, _parries = 0, _shots = 0;
  int _armDodged = 0, _barrier = 0;
  double _bars = 0;

  bool get over => done || skipped;

  /// Sigue el circuito (no terminado, no saltado, no de un guardado viejo).
  bool get active => !over && !legacy;

  /// ¿El armero da algo ahora? Durante el circuito, cambiar es libre;
  /// después (o en un guardado viejo), uno y un cambio.
  bool canPick(CourseStyle s) {
    if (style == s) return false;
    if (style == null) return true;
    return active || !swapUsed;
  }

  /// Toma [s] del armero. Devuelve lo que hay que quitar (el estilo de
  /// antes, si cambió) o null si no se pudo.
  ({CourseStyle give, CourseStyle? take})? pick(CourseStyle s) {
    if (!canPick(s)) return null;
    final before = style;
    if (before != null && !active) swapUsed = true;
    style = s;
    if (active && step == CourseStep.pick) _next();
    return (give: s, take: before);
  }

  /// F2 durante el circuito: lo da por saltado.
  void skip() {
    if (over) return;
    skipped = true;
  }

  void _next() {
    _hits = _dodges = _blocks = _parries = _shots = 0;
    _armDodged = _barrier = 0;
    _bars = 0;
    final i = step.index + 1;
    if (i >= CourseStep.values.length) {
      done = true;
    } else {
      step = CourseStep.values[i];
    }
  }

  /// Un golpe tuyo a un muñeco o a la diana. true si avanzó.
  bool hit(CourseHit h) {
    final s = style;
    if (!active || s == null) return false;
    switch (step) {
      case CourseStep.attack:
        final counts = s.melee ? !h.target : h.target;
        if (counts) _hits++;
        if (_hits >= attackHits) return _advance();
      case CourseStep.heavy:
        final ok = switch (s) {
          CourseStyle.shield ||
          CourseStyle.twoHand => h.heavy && h.charge >= heavyCharge,
          CourseStyle.bow => h.arrow && h.charge >= fullDraw,
          CourseStyle.staff => h.spell && h.charge >= heavyCharge,
        };
        if (ok) return _advance();
      case CourseStep.defend:
        if (s == CourseStyle.bow && h.target && h.arrow &&
            h.distance >= bowFrom) {
          _shots++;
        }
        if (s == CourseStyle.staff && h.target && h.spell &&
            h.charge >= heavyCharge) {
          _shots++;
        }
        return _checkDefend();
      case CourseStep.pick:
      case CourseStep.dodge:
      case CourseStep.bars:
        break;
    }
    return false;
  }

  /// Esquivaste (Ctrl). true si avanzó.
  bool dodge() {
    if (!active || step != CourseStep.dodge) return false;
    _dodges++;
    return _dodges >= dodges ? _advance() : false;
  }

  /// El muñeco de brazo te barrió y le fue [o]. true si avanzó.
  bool arm(ArmOutcome o) {
    final s = style;
    if (!active || s == null) return false;
    if (step == CourseStep.dodge && o == ArmOutcome.dodged) return _advance();
    if (step != CourseStep.defend) return false;
    switch (o) {
      case ArmOutcome.blocked:
        _blocks++;
      case ArmOutcome.parried:
        _parries++;
      case ArmOutcome.barrier:
        _barrier++;
      case ArmOutcome.dodged:
        _armDodged++;
      case ArmOutcome.hit:
        break;
    }
    return _checkDefend();
  }

  bool _checkDefend() {
    final ok = switch (style) {
      CourseStyle.shield ||
      CourseStyle.twoHand => _blocks >= blocks && _parries >= parries,
      CourseStyle.bow => _shots >= bowShots && _armDodged >= 1,
      CourseStyle.staff => _shots >= spellShots && _barrier >= 1,
      null => false,
    };
    return ok ? _advance() : false;
  }

  /// El tiempo pasa: el último paso se cumple mirando las barras.
  bool tick(double dt) {
    if (!active || step != CourseStep.bars) return false;
    _bars += dt;
    return _bars >= barsTime ? _advance() : false;
  }

  bool _advance() {
    _next();
    return true;
  }

  /// La tarjeta del paso actual (§4).
  CourseCard card() {
    final s = style;
    return switch (step) {
      CourseStep.pick => (
          title: 'Elige tu estilo',
          body: 'Sigue la marca ⟡ en la brújula hasta el claro de práctica '
              '(su estandarte se ve de lejos). En el armero hay cuatro '
              'estilos: toma uno, los otros se fabrican después.',
          keys: 'E en el armero · 1–4 elegir',
        ),
      CourseStep.attack => s != null && !s.melee
          ? (
              title: 'Acierta a la diana',
              body: 'Tres aciertos a la diana del fondo del claro.',
              keys: s == CourseStyle.bow
                  ? 'Mantén clic tensar · suelta disparar'
                  : 'Clic lanzar · R cambiar hechizo',
            )
          : (
              title: 'Pégale al muñeco',
              body: 'Tres golpes a un muñeco: clic, clic, clic es el combo.',
              keys: 'Clic atacar',
            ),
      CourseStep.heavy => switch (s) {
          CourseStyle.bow => (
              title: 'Tiro a tope',
              body: 'Tensa del todo antes de soltar y acierta.',
              keys: 'Mantén clic hasta que la mira se cierre',
            ),
          CourseStyle.staff => (
              title: 'Hechizo cargado',
              body: 'Carga el hechizo antes de soltarlo y acierta.',
              keys: 'Mantén clic cargar · suelta lanzar',
            ),
          _ => (
              title: 'Golpe fuerte',
              body: 'Carga un golpe fuerte y dale al muñeco.',
              keys: 'Mantén clic · suelta',
            ),
        },
      CourseStep.dodge => (
          title: 'Esquiva',
          body: 'Esquiva dos veces, o esquiva el brazo del muñeco del frente.',
          keys: 'Ctrl esquivar (hacia donde camines)',
        ),
      CourseStep.defend => switch (s) {
          CourseStyle.bow => (
              title: 'Defiéndete',
              body: 'El arco no bloquea: tres aciertos a la diana desde '
                  'lejos (8 u) y esquiva una vez el brazo del muñeco.',
              keys: 'Clic disparar · Ctrl esquivar',
            ),
          CourseStyle.staff => (
              title: 'Defiéndete',
              body: 'Dos hechizos cargados a la diana y levanta la Barrera '
                  'contra el brazo del muñeco.',
              keys: 'Mantén clic cargar · clic derecho Barrera',
            ),
          _ => (
              title: 'Defiéndete',
              body: 'Bloquea dos veces el brazo del muñeco y haz un parry: '
                  'clic derecho justo antes del golpe.',
              keys: 'Clic derecho bloquear · justo a tiempo: parry',
            ),
        },
      CourseStep.bars => (
          title: 'Mira tus barras',
          body: 'Abajo: tu vida, tu estamina (atacar, correr y bloquear la '
              'gastan)${s == CourseStyle.staff ? ' y tu maná' : ''}. Se '
              'recuperan solas.',
          keys: 'F2 ocultar la guía',
        ),
    };
  }

  Map<String, Object?> toJson() => {
        'paso': step.id,
        if (done) 'hecho': true,
        if (skipped) 'saltado': true,
        if (style != null) 'arma': style!.name,
        if (swapUsed) 'cambio': true,
        if (legacy) 'viejo': true,
      };

  /// Sin `combate` en el guardado: un guardado viejo (§5), salvo que la
  /// guía esté en sus primeros pasos ([fresh]).
  static CombatCourse fromJson(Map<String, Object?>? j, {bool fresh = false}) {
    if (j == null) return CombatCourse(legacy: !fresh);
    final id = j['paso'];
    return CombatCourse(
      step: CourseStep.values.firstWhere(
        (s) => s.id == id,
        orElse: () => CourseStep.pick,
      ),
      done: j['hecho'] == true,
      skipped: j['saltado'] == true,
      style: CourseStyle.byId(j['arma'] as String?),
      swapUsed: j['cambio'] == true,
      legacy: j['viejo'] == true,
    );
  }
}
