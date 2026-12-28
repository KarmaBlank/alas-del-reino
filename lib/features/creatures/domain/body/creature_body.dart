import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../../../core/math/head_aim.dart';
import '../body_fit.dart';
import '../creature_family.dart';
import '../creature_genome.dart';
import 'leg_ik.dart';
import 'verlet_chain.dart';

/// Qué parte del cuerpo mueve una articulación (para armar la malla).
enum JointKind { spine, head, tail, thigh, shin, cannon, wing, ear, eye, sail }

/// Una articulación del esqueleto: qué es y de qué cadena.
class JointDef {
  const JointDef(this.kind, {this.chain = 0, this.index = 0, this.side = 0});
  final JointKind kind;

  /// Cola o pata a la que pertenece; eslabón dentro de ella.
  final int chain, index;

  /// −1 izquierda, 1 derecha, 0 al centro.
  final int side;
}

/// Gestos (`criaturas.md` §4.5): metas para el mismo cuerpo, no clips.
/// [die]: se echa y cae de lado (la fauna cazada, `fauna_por_planeta.md`
/// §6); no se levanta.
enum BodyGesture { stand, eat, sit, sleep, shake, die }

/// Devuelve el punto del terreno bajo [p] (para elegir un apoyo, §4.7).
typedef FootGroundQuery = Vector3 Function(Vector3 p);

/// El suelo local alrededor de [probe], con curvatura hasta [reach] u
/// (`criaturas.md` §4.7.1).
typedef GroundSource = LocalGround Function(Vector3 probe, double reach);

/// Empuje para sacar una esfera de radio `r` en `p` de lo sólido (rocas,
/// troncos, obra, colosos), o null si no toca nada (`criaturas.md`
/// §4.7.2). Como `FlightWorld.obstaclePush`.
typedef SolidPush = Vector3? Function(Vector3 p, double r);

/// El cuerpo procedural de una criatura (`criaturas.md` §4): columna,
/// colas, patas con IK y pasos planificados, cabeza que mira, nado.
///
/// El cerebro solo da [desiredVelocity], [lookTarget] y [gesture]; el
/// resto sale de la física a paso fijo ([step], 60 Hz o 30 Hz en el nivel
/// B). Las articulaciones se escriben como marcos (posición y tres ejes)
/// para el skinning; el orden lo fija [joints] al construirse.
///
/// Convención local: +Z adelante, +Y arriba (normal del suelo), +X derecha.
class CreatureBody {
  CreatureBody(
    this.genome, {
    Vector3? position,
    Vector3? heading,
    LocalGround? ground,
    this.reduced = false,
  }) : ground = ground ?? LocalGround() {
    assert(genome.species.plan != BodyPlan.bird, 'Las aves usan BirdModel');
    final sp = genome.species;
    final up = this.ground.normal;
    final fwd = _tangent(heading ?? Vector3(0, 0, 1), up);
    final pos0 = position ?? Vector3.zero();

    // Columna: el eslabón 0 es la cabeza; la cadena va hacia atrás.
    var n = sp.spineCount;
    if (reduced) n = math.max(3, (n + 1) ~/ 2);
    final radii = _resample(genome.spineRadii(), n);
    final segLen = genome.spineLength / math.max(1, n - 1);
    // Con patas, la columna entera (cuello incluido) dobla a lo más
    // [legBodyBend] (§4.2.1): nunca se enrosca, tenga los eslabones que
    // tenga. Las serpientes se pueden enroscar; peces, mantas y pulpos
    // doblan a lo más lo mismo que una con patas (§19.3).
    final totalBend = _legged || sp.plan != BodyPlan.serpent
        ? legBodyBend
        : math.pi;
    // Con muchos eslabones, la columna se endurece (§19.3).
    final stiff = math.max(1.0, (n - 1) / 5);
    spine = VerletChain(
      segmentLengths: List.filled(n - 1, segLen),
      radii: radii,
      maxBend: linkBend(n, totalBend, _isSwimmer ? 0.5 : 0.45),
      maxTotalBend: totalBend,
      drag: 0.08,
      straighten: (_isSwimmer ? 0.05 : 0.12) * stiff,
      buoyancy: _isSwimmer ? 1.0 : 2.0,
    );
    // Los de pezuña, de pie con las patas casi rectas, en columna
    // (`fauna_por_planeta.md` §6).
    _standHeight = _legged
        ? genome.legLength * (threeBone ? hoofStand : 0.85)
        : radii[n ~/ 2];
    final head = pos0 + up * (_standHeight + radii[0] * 0.5);
    spine.layOut(head, -fwd);

    for (var i = 0; i < n; i++) {
      joints.add(JointDef(JointKind.spine, index: i));
    }
    joints.add(const JointDef(JointKind.head));

    // Colas: cuelgan del último eslabón, abiertas en abanico.
    final tailSegs = reduced
        ? math.max(2, sp.tailSegments ~/ 2)
        : sp.tailSegments;
    for (var t = 0; t < sp.tailCount; t++) {
      final tl = genome.tailLength / tailSegs;
      final tipR = radii.last * 0.35;
      final chain = VerletChain(
        segmentLengths: List.filled(tailSegs, tl),
        radii: [
          for (var i = 0; i <= tailSegs; i++)
            radii.last * (1 - i / tailSegs) * 0.8 + tipR * i / tailSegs,
        ],
        maxBend: 0.15 + (1 - sp.tailStiffness) * 0.6,
        drag: 0.06,
        gravity: 9.8 * (1 - sp.tailStiffness * 0.8),
        straighten: sp.tailStiffness * 0.1,
        buoyancy: 1.0,
        maxSpeed: 3 + 3 * genome.size,
        relativeDrag: 0.35,
      );
      final spread = sp.tailCount == 1
          ? 0.0
          : (t / (sp.tailCount - 1) - 0.5) * 1.6;
      final right = up.cross(fwd)..normalize();
      final dir = (-fwd + up * (0.6 * sp.tailStiffness) + right * spread)
        ..normalize();
      chain.layOut(spine.point(n - 1), dir);
      tails.add(chain);
      for (var i = 1; i <= tailSegs; i++) {
        joints.add(JointDef(JointKind.tail, chain: t, index: i));
      }
    }

    // Patas: pares adelante y atrás (o un par, en las bípedas).
    final legs = sp.legCount;
    if (legs > 0) {
      planner = StepPlanner(
        legCount: legs,
        legLength: genome.legLength,
        bounds: sp.bounds,
      );
      // Hombros detrás de la cabeza y el cuello (§4.3.1): antes iban a un
      // eslabón fijo (el 25 % de la columna) y quedaban pegados al anca.
      // La bípeda, con la cadera bajo el centro de masa (§19.2).
      final (front, hind) = _anchors(genome, n, radii);
      final chest = legs == 4 ? _widest(radii, 0, n ~/ 2 + 1) : radii.last;
      final haunch = _widest(radii, n ~/ 2, n);
      for (var l = 0; l < legs; l++) {
        final isFront = l < 2 && legs == 4;
        final side = l.isEven ? -1 : 1;
        _hipAt.add(isFront ? front : hind);
        _hipWidth.add(
          isFront ? shoulderWidth * chest : hipWidth * haunch,
        );
        _side.add(side);
        final hip = _hip(l, up, fwd, Vector3.zero());
        final foot = hip - up * this.ground.heightOf(hip.x, hip.y, hip.z);
        _ideal.add(foot.clone());
        feet.add(FootState(foot));
        joints.add(JointDef(JointKind.thigh, chain: l, side: side));
        joints.add(JointDef(JointKind.shin, chain: l, side: side));
        // La pata de pezuña suma la caña (`fauna_por_planeta.md` §6).
        if (threeBone) {
          joints.add(JointDef(JointKind.cannon, chain: l, side: side));
        }
      }
    }

    // Patas largas de dos huesos (§4.3.5): de pie, que las rodillas no
    // se crucen en X.
    final cross = uncrossedStand(genome);
    if (_legged && cross > 0) {
      _standMin = cross;
      _standHeight = math.max(_standHeight, _standMin);
    }

    // Alas de manta: tres articulaciones por lado, movidas con fórmula.
    if (sp.plan == BodyPlan.manta) {
      for (final side in [-1, 1]) {
        for (var i = 1; i <= 3; i++) {
          joints.add(JointDef(JointKind.wing, index: i, side: side));
        }
      }
    }

    // Alas de plumas (§16.3): raíz y punta por lado, después de las de
    // manta y antes de las orejas. Las que vuelan con jinete (§17.13.1,
    // §20.3): hombro, codo y muñeca.
    if (sp.wings && sp.plan != BodyPlan.manta) {
      final segments = sp.fliesMounted ? 3 : 2;
      for (final side in [-1, 1]) {
        for (var i = 1; i <= segments; i++) {
          joints.add(JointDef(JointKind.wing, index: i, side: side));
        }
      }
    }

    // Vela de costillas (`criaturas.md` §20.4): una articulación por
    // costado, después de las alas.
    if (sp.glidePart == GlidePart.ribSail) {
      joints.add(const JointDef(JointKind.sail, side: -1));
      joints.add(const JointDef(JointKind.sail, side: 1));
    }

    // Orejas con resorte (§4.5): al final, para no correr los índices.
    if (sp.ears != EarStyle.none) {
      joints.add(const JointDef(JointKind.ear, side: -1));
      joints.add(const JointDef(JointKind.ear, side: 1));
    }
    // Ojos (§4.5.3): parpadean y miran por su cuenta. Si no caben en el
    // tope de 64 articulaciones (Nuevefaroles y sus nueve colas), quedan
    // fijos en la cabeza.
    if (joints.length + 2 <= maxJoints) {
      joints.add(const JointDef(JointKind.eye, side: -1));
      joints.add(const JointDef(JointKind.eye, side: 1));
    }

    _forward.setFrom(fwd);
    _prevForward.setFrom(fwd);
    _lookDir.setFrom(fwd);
    _tailDir.setFrom(-fwd);
    _rng = genome.seed * 2654435761 + 1;
    _pickIdleLook();
    frames = Float64List(joints.length * 12);
    _prevFrames = Float64List(joints.length * 12);
    _writeFrames(frames);
    _prevFrames.setAll(0, frames);
  }

  final CreatureGenome genome;
  final LocalGround ground;

  /// Nivel B de LOD: la mitad de eslabones (§4.8).
  final bool reduced;

  late final VerletChain spine;
  final List<VerletChain> tails = [];
  final List<FootState> feet = [];
  StepPlanner? planner;
  final List<int> _side = [];

  /// Dónde cuelga cada pata sobre la columna (índice con decimales) y a
  /// qué distancia del centro, de lado (§4.3.1).
  final List<double> _hipAt = [], _hipWidth = [];

  /// Separación de los hombros y de las caderas (× el radio más ancho
  /// del pecho o del anca).
  static const shoulderWidth = 0.85, hipWidth = 0.8;

  /// Si las patas son de pezuña (tres huesos, `fauna_por_planeta.md` §6).
  bool get hoofed => genome.species.foot == FootStyle.hoof;

  /// Ave de corral (gallina, faisán): bípeda con pata de ave.
  bool get taloned => genome.species.foot == FootStyle.talon;

  /// Pata de tres huesos (muslo, pierna, caña): pezuña y ave.
  bool get threeBone => hoofed || taloned;

  /// Altura del lomo de pie de los de pezuña, en largos de pata: la cadera
  /// al corvejón queda al 95 % de muslo + pierna.
  static const hoofStand = 0.97;

  /// Altura de pie de una pata de dos huesos de [leg] u con las caderas a
  /// [gap] u (`criaturas.md` §4.3.5): 0,85 × la pata, o más estirada si
  /// así las rodillas (la delantera dobla atrás, la trasera adelante) se
  /// cruzarían: las dos juntas salen a lo más 0,8 × [gap] de su cadera.
  /// Con las patas más largas que el cuerpo (Itor: 1,36 u de pata, 0,63
  /// u entre caderas) a 0,85 salían 0,44 u cada una y se cruzaban.
  /// Dónde van los hombros y la cadera en la columna de [n] eslabones
  /// (índices, §4.3.1 y §19.2): hombros detrás de la cabeza y el cuello,
  /// con el centro de masa entre ellos y la cadera; la bípeda, con la
  /// cadera bajo el centro de masa.
  static (double, double) _anchors(
    CreatureGenome genome,
    int n,
    List<double> radii,
  ) {
    final legs = genome.species.legCount;
    final hind = legs == 2 ? BodyFit.bipedHips(radii) : (n - 1).toDouble();
    final headR = radii[0] * 1.15 * genome.headScale;
    final len = genome.spineLength;
    final front = legs == 4
        ? BodyFit.shouldersFor(
            shoulderAt(genome, n, headR),
            BodyFit.massCenter(radii),
            hind,
            minFront: len <= 0
                ? 0
                : math.min(headR * 1.2, len * 0.42) / len * (n - 1),
          )
        : hind;
    return (front, hind);
  }

  /// La altura de pie que pide [standFor] si las rodillas se cruzarían
  /// (cuadrúpeda de dos huesos), o 0 si no hace falta. La usa también la
  /// silla (`MountTuning.saddleHeight`).
  static double uncrossedStand(CreatureGenome g) =>
      _uncrossed[g] ??= _computeUncrossed(g);

  /// Por individuo: la silla lo pide cada cuadro.
  static final Expando<double> _uncrossed = Expando('uncrossedStand');

  static double _computeUncrossed(CreatureGenome g) {
    final sp = g.species;
    if (sp.legCount != 4 || sp.foot == FootStyle.hoof) return 0;
    if (sp.foot == FootStyle.talon) return 0;
    final n = sp.spineCount;
    final (front, hind) = _anchors(g, n, _resample(g.spineRadii(), n));
    final gap = (front - hind).abs() / math.max(1, n - 1) * g.spineLength;
    final need = standFor(g.legLength, gap);
    return need > g.legLength * 0.85 + 1e-9 ? need : 0;
  }

  static double standFor(double leg, double gap) {
    final (a, b, _) = legShares(false);
    final up = leg * a, low = leg * b;
    double knee(double d) {
      final x = (up * up - low * low + d * d) / (2 * d);
      return math.sqrt(math.max(0.0, up * up - x * x));
    }

    var lo = leg * 0.85, hi = leg * 0.97;
    if (2 * knee(lo) <= 0.8 * gap) return lo;
    for (var k = 0; k < 30; k++) {
      final mid = (lo + hi) / 2;
      if (2 * knee(mid) <= 0.8 * gap) {
        hi = mid;
      } else {
        lo = mid;
      }
    }
    return hi;
  }

  /// Cuánto baja la nariz de los de pezuña (≈ 14°).
  static const hoofNod = 0.25;

  /// Partes del largo de la pata: muslo, pierna y caña. La de almohadilla
  /// no tiene caña.
  static (double, double, double) legShares(bool hoof) =>
      hoof ? (0.4, 0.34, 0.26) : (0.52, 0.48, 0.0);

  /// Ángulo de la caña con la vertical (rad, hacia atrás) según el avance
  /// del paso ([swing] 0–1): 0,12 apoyada y hasta 1,2 a mitad del paso.
  static double cannonAngle(double swing) =>
      0.12 + 1.08 * math.sin(math.pi * swing.clamp(0.0, 1.0));

  /// Volando, dónde va el pie desde la cadera (adelante, arriba; × el largo
  /// de la pata, §4.3.3): dobladas y sueltas bajo el cuerpo, como en
  /// pleno salto. Las de atrás, un poco más atrás y más largas.
  static (double, double) airFoot(bool threeBone, bool front) => threeBone
      ? (front ? (-0.18, -0.59) : (-0.22, -0.81))
      : (front ? (0.0, -0.62) : (-0.17, -0.75));

  /// Volando, cuánto se pliega la caña hacia atrás (rad desde la vertical).
  static const airCannonFront = 1.22, airCannonHind = 0.6;

  /// Cuánto van plegadas las cañas por volar (0–1, suave).
  double _airFold = 0;

  final Vector3 _sHock = Vector3.zero(),
      _sHock2 = Vector3.zero(),
      _sHoof = Vector3.zero();

  /// Cuánto sube la cabeza sobre el lomo por el cuello (u), en los de
  /// pezuña (`fauna_por_planeta.md` §6): el cuello sale en arco de la
  /// cruz, a 0,35 + 0,9 × cuello rad de la horizontal. 0 en los demás.
  late final double neckLift = () {
    if (!threeBone || _hipAt.isEmpty) return 0.0;
    final len = genome.spineLength;
    final n = spine.count;
    final run = _hipAt.first / math.max(1, n - 1) * len;
    final neck = genome.species.neckLength.clamp(0.0, 0.6);
    // El ave levanta el pecho con el cuello: menos ángulo, o queda parada.
    final a = taloned ? 0.1 + 0.5 * neck : 0.35 + 0.9 * neck;
    return run * math.sin(a);
  }();

  double _neckS = -1;

  /// El cuello ahora: baja al comer y a medias echada.
  double get _neckLiftNow => switch (gesture) {
    BodyGesture.eat => 0.0,
    BodyGesture.sleep || BodyGesture.sit => neckLift * 0.5,
    BodyGesture.die => 0.0,
    _ => neckLift,
  };

  /// Índice (con decimales) del hombro en una columna de [n] eslabones:
  /// detrás de la cabeza (radio [headR]) y del cuello de la especie, entre
  /// el 20 y el 42 % del largo.
  static double shoulderAt(CreatureGenome g, int n, double headR) {
    final len = g.spineLength;
    if (n < 2 || len <= 0) return 0;
    final neck = g.species.neckLength.clamp(0.0, 0.6);
    var d = len * (0.16 + 0.45 * neck);
    d = math.max(d, headR * 1.3);
    d = d.clamp(len * 0.2, len * 0.42);
    return d / len * (n - 1);
  }

  /// Dónde cuelga cada pata: índice de la columna con decimales.
  List<double> get legAnchors => List.unmodifiable(_hipAt);

  /// Distancia del centro del lomo a cada hombro o cadera (u).
  List<double> get legSpread => List.unmodifiable(_hipWidth);

  /// Medio ancho del cuerpo (u): el eslabón más grueso o, si sobresalen
  /// más, las caderas con el muslo (`criaturas.md` §7.2.3: el camino que
  /// rodea la obra tiene que dejar pasar las caderas, no solo la columna).
  late final double halfWidth = () {
    var w = spine.radii.reduce(math.max);
    final legR = math.max(0.05, genome.legLength * 0.14) * 1.2;
    for (final h in _hipWidth) {
      w = math.max(w, h.abs() + legR);
    }
    return math.max(0.12, w);
  }();

  static double _widest(List<double> r, int from, int to) {
    var m = 0.0;
    for (var i = from; i < to && i < r.length; i++) {
      if (r[i] > m) m = r[i];
    }
    return m;
  }

  /// Orden de las articulaciones (el mismo para la malla y la pose).
  final List<JointDef> joints = [];

  /// Marcos de cada articulación: posición y ejes X, Y, Z (12 por una).
  late final Float64List frames;
  late final Float64List _prevFrames;

  // Lo que pide el cerebro.
  final Vector3 desiredVelocity = Vector3.zero();
  Vector3? lookTarget;

  /// A quién encara el cuerpo (la pelea, `combate.md` §4.6.1): si está,
  /// gira hacia ahí aunque camine de lado o hacia atrás; si no, hacia
  /// donde va.
  Vector3? faceTarget;

  /// Un golpe recibido (`combate.md` §4.6.1): un resorte crítico empuja
  /// la cabeza [peak] u (pico) hacia [dir] y la columna la sigue; la
  /// cabeza además se alza.
  /// Con [at], el golpe entra ahí (`golpes_reales.md` §3.5): el eslabón
  /// de la columna más cercano sale empujado y la cabeza acusa menos.
  void recoil(Vector3 dir, double peak, {Vector3? at}) {
    final up = ground.normal;
    final t = dir - up * dir.dot(up);
    if (t.length2 < 1e-10 || peak <= 0) return;
    t.normalize();
    if (at != null) {
      var best = 0;
      for (var i = 1; i < spine.count; i++) {
        if (spine.point(i).distanceToSquared(at) <
            spine.point(best).distanceToSquared(at)) {
          best = i;
        }
      }
      if (best > 0) {
        spine.push(best, t * (peak * 0.35));
        peak *= 0.5;
      }
    }
    // Para un resorte crítico el pico es v0 / (ω·e).
    _recoilVel.addScaled(t, peak * recoilOmega * math.e);
    _recoilLift = math.min(
      recoilLiftMax,
      _recoilLift + peak / math.max(0.3, genome.size),
    );
  }

  /// Resorte del retroceso (rad/s) y lo más que se alza la cabeza (rad).
  static const recoilOmega = 16.0, recoilLiftMax = 0.25;

  /// La cabeza: resorte crítico (rad/s) y tope de velocidad (360°/s).
  static const lookOmega = 14.0, lookMaxSpeed = 2 * math.pi;

  /// El cuerpo: aceleración angular (rad/s²) y tope base (rad/s, ÷ tamaño).
  static const turnAccel = 40.0, turnTop = 6.0;

  /// Lo más que el frente del cuerpo (patas) se adelanta a la columna
  /// dibujada al girar (rad, §4.5.6).
  static const spineLead = 0.6;

  /// Giro en el lugar hacia lo que mira (rad/s, §4.5.6): despacio.
  static const pivotTop = 1.5;

  /// Con patas y sin blanco que encarar, solo avanza dentro de este cono
  /// alrededor de su frente (rad, §4.5.6); lo demás lo gira primero.
  static const walkCone = 0.6;


  final Vector3 _recoil = Vector3.zero(), _recoilVel = Vector3.zero();
  double _recoilLift = 0;
  double _turnVel = 0;
  Vector3? _windupDir;
  final Vector3 _headRef = Vector3(0, 0, 1);

  /// El retroceso en curso (u), para probar.
  double get recoilOffset => _recoil.length;
  BodyGesture gesture = BodyGesture.stand;

  /// 0 = descansada; 1 = agotada (paso corto, cabeza baja, §4.3).
  double tiredness = 0;

  /// Cuánto más rápido acelera que lo normal (montada, sigue al jinete).
  double accelScale = 1;

  /// [accelScale] al lanzarse a golpear en la pelea (`combate.md` §18.8):
  /// arranca de golpe y llega a tocar en el tiempo del golpe.
  static const dashAccel = 8.0;

  /// Nado de superficie (`criaturas.md` §18.1): una nadadora que te sigue
  /// o te lleva puede subir hasta tener el lomo a ras del agua (si no, se
  /// queda a media agua).
  bool surfaceSwim = false;

  /// La lleva un jinete (§7.3.8): nadando sube y baja como él, sin la
  /// rampa suave ni la franja cómoda de [_swimPlane] (con ellas, al
  /// bucear montado bajaba solo el jinete).
  bool ridden = false;

  /// Una de patas en agua más honda que su altura de pie: flota con el
  /// lomo a ras y pedalea (§18.2).
  bool get swimming => _swimming;
  bool _swimming = false;

  /// Vuela (`combate.md` §17.10, §18.19): solo las de alas. La cabeza
  /// sigue la velocidad pedida en 3D (sin pegarse al suelo), el lomo se
  /// nivela detrás de ella, las patas van recogidas y las alas baten a
  /// tope. Lo prende y apaga quien la mueve (la pelea); el suelo sigue
  /// siendo un tope.
  bool airborne = false;

  bool _wasAirborne = false;

  void _landFeet() {
    final q = footQuery;
    if (q == null) return;
    for (var l = 0; l < feet.length; l++) {
      final f = feet[l];
      final real = q(f.swinging ? f.to : f.planted);
      // Escalonadas, para que no caigan las cuatro a la vez.
      f.lift(real, 0.12 + 0.04 * l, _standHeight * 0.1);
    }
  }

  /// Volando, lo menos que queda un pie sobre el suelo (u).
  static const airFootClear = 0.03;

  /// Volando, por debajo de esta altura (u) cada pie mide el suelo real.
  static const airFootCheck = 0.5;

  /// Lo hondo que debe estar el agua (sobre su altura de pie, × el radio
  /// del lomo) para que nade en vez de caminar por el fondo.
  static const swimAbove = 0.3;

  /// Flotando, la línea de la columna va a esto × el radio bajo el agua.
  static const floatSink = 0.35;

  /// Viento del clima que mece colas y bigotes.
  final Vector3 wind = Vector3.zero();

  /// Puntos del terreno exactos para los apoyos (si no, el plano local).
  /// Metida en la roca ([_inRock]), lo que da más de [buriedRise] sobre el
  /// punto preguntado sale de adentro del sólido (su cima, no un suelo):
  /// ahí vale el plano local. Si no, los pies y el lomo subían a esa cima
  /// y la siguiente consulta daba otra más arriba (2026-12-16). Fuera de
  /// la roca, la consulta tal cual (un escalón de verdad cuenta).
  FootGroundQuery? get footQuery => _footRaw == null ? null : _footGuard;
  set footQuery(FootGroundQuery? q) => _footRaw = q;
  FootGroundQuery? _footRaw;
  late final FootGroundQuery _footGuard = _footAt;

  Vector3 _footAt(Vector3 p) {
    final g = _footRaw!(p);
    if (!_inRock || (g - p).dot(ground.waterUp) <= buriedRise) return g;
    return p - ground.normal * ground.heightOf(p.x, p.y, p.z);
  }

  /// Si la última consulta del suelo salió de adentro de la roca.
  bool _inRock = false;

  /// De dónde sale el suelo local (§4.7.1): si está, el cuerpo lo
  /// refresca solo, adelantado a donde va, cada [groundPeriod] s o cada
  /// vez que avanza [groundRefreshDistance] (corriendo, más seguido). Si
  /// no, quien lo posee pone [ground] a mano.
  GroundSource? groundSource;

  /// Lo sólido del mundo (§4.7.2): si está, la cabeza, el pecho y el
  /// centro se resbalan por el costado de rocas, troncos, cercas y obra.
  /// Null: atraviesa (lejos, o saltando).
  SolidPush? solids;

  /// Cada cuánto se refresca el suelo quieta (s) y cuánto se adelanta.
  static const groundPeriod = 0.1,
      groundPeriodStill = 0.5,
      groundLead = 0.06;

  /// Cuánto avanza (u) antes de refrescar el suelo.
  double get groundRefreshDistance => 0.2 + 0.1 * genome.size;

  /// Alcance del parche: media columna, entre 0,6 y 1,5 u. Más grande
  /// ajusta peor cerca (una cuadrática no sigue una loma de 5 u); lo que
  /// queda más lejos mide el suelo real (`_fixFarLinks`).
  late final double groundReach = (spine.restLength * 0.5).clamp(0.6, 1.5);

  double _groundAge = double.infinity, _lastDt = 1 / 60;
  final Vector3 _groundAt = Vector3.zero();

  /// Cuántas veces refrescó el suelo (para medir el costo).
  int groundRefreshes = 0;

  void _refreshGround(double dt) {
    _lastDt = dt;
    final src = groundSource;
    if (src == null) return;
    _groundAge += dt;
    final probe = center..addScaled(velocity, groundLead);
    // Quieta y en seco, el suelo no cambia: cada [groundPeriodStill] s.
    final period =
        speed < 0.05 && ground.waterHeight <= 0 ? groundPeriodStill : groundPeriod;
    if (_groundAge < period &&
        probe.distanceToSquared(_groundAt) <
            groundRefreshDistance * groundRefreshDistance) {
      _fixFarLinks();
      return;
    }
    final next = src(probe, groundReach);
    _groundAt.setFrom(probe);
    _groundAge = 0;
    // Un suelo más de [buriedRise] sobre el propio centro es la roca en la
    // que se metió (una pared de cueva): la consulta busca desde 0,35 u
    // sobre el punto hacia abajo y, si empieza en la roca, da la cima del
    // sólido (hasta 1 u más arriba). El cuerpo subía a ella, la siguiente
    // daba otra más arriba y atravesaba la roca a metros por cuadro
    // (2026-12-16, «explosión de polígonos»). Se queda con el suelo que
    // tenía; la pared la empuja de lado.
    if (groundRefreshes > 0 &&
        (next.point - probe).dot(next.waterUp) > buriedRise) {
      _inRock = true;
      _fixFarLinks();
      return;
    }
    _inRock = false;
    ground.setFrom(next);
    if (airborne) {
      // Alto, a nivel; al bajar vuelve de a poco la inclinación real, que
      // hace falta para rozar una loma y posarse (§4.3.4).
      final high = (probe - next.point).dot(next.waterUp);
      final body = spine.restLength + _standHeight;
      final k = ((high - body) / body).clamp(0.0, 1.0);
      if (k > 0) ground.levelOut(k * k * (3 - 2 * k));
    }
    // Recién armada: los pies se apoyaron en el plano; al suelo real.
    final q = footQuery;
    if (groundRefreshes == 0 && q != null && !_swimming) {
      for (final f in feet) {
        f.snap(q(f.planted));
      }
    }
    groundRefreshes++;
    _fixFarLinks(all: true);
  }

  /// Después del paso: los eslabones lejanos que quedaron cerca del suelo
  /// se miden en donde terminaron y, si quedaron adentro, salen (§4.7.1).
  /// Así nada queda dentro aunque se haya movido mucho en el paso (15 Hz).
  void _settleFarLinks() {
    final q = footQuery;
    if (q == null) return;
    final n = ground.normal;
    final far2 = (groundReach * farShare) * (groundReach * farShare);
    for (final c in [spine, ...tails]) {
      final fix = c.groundFix, at = c.fixAt, pos = c.pos, prev = c.prev;
      for (var i = c.pinned ? 1 : 0; i < c.count; i++) {
        final k = i * 3;
        final dx = pos[k] - ground.point.x,
            dy = pos[k + 1] - ground.point.y,
            dz = pos[k + 2] - ground.point.z;
        final along = dx * n.x + dy * n.y + dz * n.z;
        if (dx * dx + dy * dy + dz * dz - along * along < far2) continue;
        final r = c.radii[i];
        final est = c.heightAt(ground, i);
        if (est > r + nearGround * math.max(0.5, genome.size)) continue;
        final p = _sFix..setValues(pos[k], pos[k + 1], pos[k + 2]);
        // Si casi no se movió desde la última medida, sirve la que hay.
        var fresh = at[k].isNaN;
        if (!fresh) {
          final mx = p.x - at[k], my = p.y - at[k + 1], mz = p.z - at[k + 2];
          fresh = mx * mx + my * my + mz * mz >= fixMove * fixMove;
        }
        if (fresh) {
          final g = q(p);
          fix[i] = ground.heightOf(g.x, g.y, g.z);
          at[k] = p.x;
          at[k + 1] = p.y;
          at[k + 2] = p.z;
          fixQueries++;
        }
        final h = c.heightAt(ground, i);
        if (h >= r) continue;
        final push = r - h;
        for (var a = 0; a < 3; a++) {
          final na = a == 0 ? n.x : (a == 1 ? n.y : n.z);
          pos[k + a] += na * push;
          // El empujón no es velocidad (como el choque de la cadena).
          prev[k + a] += na * push;
        }
      }
    }
  }

  /// Lejos del centro del parche (más de [farShare] de su alcance) la
  /// cuadrática se aparta del terreno: los eslabones de ahí que están
  /// cerca del suelo (colas, serpientes) miden el suelo real con
  /// [footQuery] y guardan la diferencia en `groundFix` (§4.7.1). Se
  /// vuelve a medir cuando el eslabón avanzó [fixMove] u, en el punto
  /// adelantado a donde va (como el parche); si el parche cambió, todos.
  void _fixFarLinks({bool all = false}) {
    final q = footQuery;
    if (q == null) return;
    final n = ground.normal;
    final far2 = (groundReach * farShare) * (groundReach * farShare);
    final margin = nearGround * math.max(0.5, genome.size);
    for (final c in [spine, ...tails]) {
      final fix = c.groundFix, at = c.fixAt, pos = c.pos, prev = c.prev;
      for (var i = 0; i < c.count; i++) {
        final k = i * 3;
        // Adelantado un paso (la raíz fija no guarda su paso anterior: la
        // cabeza va con la velocidad del cuerpo).
        final p = _sFix;
        if (i == 0 && c.pinned) {
          p
            ..setValues(pos[0], pos[1], pos[2])
            ..addScaled(velocity, _lastDt);
        } else {
          p.setValues(
            2 * pos[k] - prev[k],
            2 * pos[k + 1] - prev[k + 1],
            2 * pos[k + 2] - prev[k + 2],
          );
        }
        final h = ground.heightOf(p.x, p.y, p.z);
        final dx = p.x - ground.point.x,
            dy = p.y - ground.point.y,
            dz = p.z - ground.point.z;
        final along = dx * n.x + dy * n.y + dz * n.z;
        final off = dx * dx + dy * dy + dz * dz - along * along;
        if (off < far2 || h - fix[i] > c.radii[i] + margin) {
          fix[i] = 0;
          at[k] = double.nan;
          continue;
        }
        if (!all && !at[k].isNaN) {
          final mx = p.x - at[k], my = p.y - at[k + 1], mz = p.z - at[k + 2];
          if (mx * mx + my * my + mz * mz < fixMove * fixMove) continue;
        }
        final g = q(p);
        fix[i] = ground.heightOf(g.x, g.y, g.z);
        at[k] = p.x;
        at[k + 1] = p.y;
        at[k + 2] = p.z;
        fixQueries++;
      }
    }
  }

  /// Desde qué fracción del alcance del parche un eslabón es «lejano».
  static const farShare = 0.6;

  /// Cuánto avanza un eslabón lejano antes de volver a medir el suelo (u).
  static const fixMove = 0.04;

  /// Qué tan cerca del suelo (× tamaño) mide el suelo real un eslabón lejano.
  static const nearGround = 0.5;

  /// Consultas exactas de eslabones lejanos (para medir el costo).
  int fixQueries = 0;
  final Vector3 _sFix = Vector3.zero();

  /// Cuánto del radio del lomo baja el vientre dibujado (la malla lo
  /// achata a r × 0,9 × 0,9, `creature_mesh.dart`).
  static const bellyFlat = 0.81;


  final Vector3 velocity = Vector3.zero();
  final Vector3 _forward = Vector3(0, 0, 1);
  final Vector3 _lookDir = Vector3(0, 0, 1);

  /// Giro (+ a la derecha) y cabeceo (+ arriba) de la cabeza respecto del
  /// cuerpo, en radianes (§4.5.4).
  double get lookYaw => _lookYaw;
  double get lookPitch => _lookPitch;
  double _lookYaw = 0, _lookPitch = 0;

  /// Topes del cuello (§4.5.4): de lado, arriba y abajo.
  late final double lookYawMax = _isSwimmer
      ? 0.8
      : (_legged ? 1.4 : 1.1);
  late final double lookPitchUp = _isSwimmer ? 0.35 : 0.7;
  late final double lookPitchDown = _isSwimmer ? 0.35 : 0.9;

  /// Topes y rapidez del cuello de esta especie (§4.5.5): las grandes
  /// giran más lento; las nadadoras casi no tienen cuello.
  late final HeadLimits headLimits = HeadLimits(
    yawMax: lookYawMax,
    pitchUp: lookPitchUp,
    pitchDown: lookPitchDown,
    maxSpeed: lookMaxSpeed,
    omega: lookOmega,
    neckShare: _isSwimmer ? 0.25 : (_legged ? 0.5 : 0.6),
  ).scaled(genome.size);
  late final HeadAim _aim = HeadAim(headLimits);

  /// La mirada (para probar): meta, rapidez angular y reparto.
  HeadAim get headAim => _aim;

  /// Cabeza gacha al comer.
  static const eatPitch = 1.0;

  /// De dónde sale la cola: sigue al anca con giro limitado, para que un
  /// giro brusco del cuerpo no la barra de golpe.
  final Vector3 _tailDir = Vector3(0, 0, -1);
  double _standHeight = 0.3;

  /// Lo más bajo que va el lomo sobre los pies para que las rodillas no se
  /// crucen (§4.3.5, [standFor]); 0 si no hace falta. Vale en todo el lomo:
  /// la caída del lomo hacia el anca de las de garra no la baja.
  double _standMin = 0;
  double _swimPhase = 0, _breath = 0, _shake = 0;

  // ── Peso y gesto (`criaturas.md` §4.5, «Animación con peso») ─────────

  /// Aceleración hacia adelante suavizada (−1 frena, 1 arranca): el anca
  /// se agacha al arrancar y el pecho baja al frenar.
  double _surge = 0, _lastSpeed = 0;

  /// Anticipación: un instante agachada antes de arrancar desde quieta.
  double _windup = 0;

  /// Salto (§4.3.2): cuánto va el cuerpo dibujado sobre su apoyo (u). Lo
  /// pone quien la lleva (el jinete que saltó, el saltito de destrabarse)
  /// y lo suma a lo dibujado; el cuerpo solo acomoda las patas: impulso
  /// con las traseras, recogidas en el aire, estiradas al caer y el peso
  /// que amortigua al aterrizar.
  double lift = 0;
  double _liftPrev = 0, _leapT = -1, _absorb = 0, _liftV = 0;
  final List<Vector3> _push = [];

  /// Si va en el aire de un salto.
  bool get leaping => _leapT >= 0;

  /// Lo que tarda el impulso: las traseras siguen en el suelo (s).
  static const pushTime = 0.12;

  /// Cuánto del peso del aterrizaje baja la cabeza (del que baja el lomo).
  static const landHead = 0.5;

  /// Lo que dura el peso del aterrizaje (s).
  static const absorbTime = 0.35;
  bool _wanted = false;

  /// Inclinación hacia dentro de la curva (rad, + hacia la derecha).
  double _bank = 0;

  /// Bajada del paso, suavizada (cabeza y jinete).
  double _dipS = 0;
  final Vector3 _prevForward = Vector3(0, 0, 1);

  /// Mirada de reposo (sin [lookTarget]): a los lados, a veces arriba.
  double _idleYaw = 0, _idlePitch = 0, _idleLeft = 0;
  int _rng = 1;

  /// Orejas: ángulo hacia atrás y hacia afuera con su velocidad, y la
  /// próxima sacudida en reposo.
  final List<double> _earBack = [0, 0], _earBackV = [0, 0];
  final List<double> _earOut = [0, 0], _earOutV = [0, 0];
  double _earTwitch = 2;
  final Vector3 _headVel = Vector3.zero(), _lastHead = Vector3.zero();
  bool _headInit = false;

  double _rand() {
    _rng = (_rng * 1103515245 + 12345) & 0x7fffffff;
    return _rng / 0x7fffffff;
  }

  void _pickIdleLook() {
    _idleLeft = 2.0 + _rand() * 3.5;
    _idleYaw = (_rand() * 2 - 1) * 1.1;
    _idlePitch = _rand() < 0.2 ? 0.3 : (_rand() - 0.6) * 0.4;
  }

  /// Cuánto sube y baja el lomo con los pasos (u): para que el jinete
  /// sienta la montura (`criaturas.md` §7.3).
  double get riderBob => -_dipS * 1.4 - _surge.abs() * _standHeight * 0.02;

  /// Inclinación actual en la curva (rad), para el jinete.
  double get bank => _bank;

  // ── Silla (§7.3.1) ──────────────────────────────────────────────────

  /// Dónde va la silla sobre la columna (índice con decimales): en la
  /// cruz, entre los hombros y el medio del lomo; sin patas delanteras,
  /// en el medio, salvo las serpientes: sobre el cuello, el primer cuarto
  /// ([saddleShare], `criaturas.md` §7.3.6).
  late final double saddleAt = genome.species.legCount == 4
      ? (_hipAt[0] + (spine.count - 1) * 0.5) * 0.5
      : (spine.count - 1) * saddleShare(genome.species);

  /// Dónde va la silla a lo largo de la columna (0 cabeza – 1 cola) en
  /// las que no tienen patas delanteras (§7.3.1, §7.3.6): las serpientes
  /// sobre el cuello, el primer cuarto; las demás, al medio.
  static double saddleShare(SpeciesDef s) =>
      s.plan == BodyPlan.serpent ? 0.25 : 0.5;

  /// La línea de la columna en la silla (sin el alto del lomo), con los
  /// eslabones de ahora: lo que el jinete lleva debajo (§7.3).
  /// Cuánto le falta al cuerpo para llevar la silla a [seat] (§7.3.8):
  /// el resorte del jinete (`CreatureController._carry`). [fwd]: hacia
  /// donde mira el jinete (unitario; las de agua, con su cabeceo).
  ///
  /// Las nadadoras llevan la cabeza a su lugar delante de la silla, a lo
  /// largo de [fwd], y el cuerpo la sigue. Con el error medido en la silla
  /// y aplicado a la cabeza (la raíz de la cadena), un cuerpo doblado no
  /// iba hacia donde lo empujaban: la cabeza daba vueltas alrededor del
  /// jinete a ~5 u/s con la serpiente enroscada en anillo, para siempre.
  Vector3 rideError(Vector3 seat, Vector3 fwd) {
    if (!_isSwimmer) return seat - saddleSpine;
    final i = saddleAt.floor().clamp(0, spine.count - 1);
    var arc = 0.0;
    for (var j = 0; j < i && j < spine.lengths.length; j++) {
      arc += spine.lengths[j];
    }
    if (i < spine.lengths.length) arc += spine.lengths[i] * (saddleAt - i);
    return seat + fwd * arc - spine.point(0);
  }

  Vector3 get saddleSpine {
    final i = saddleAt.floor().clamp(0, spine.count - 1);
    final k = math.min(i + 1, spine.count - 1);
    final t = saddleAt - i;
    final a = spine.point(i);
    return a + (spine.point(k) - a) * t;
  }

  /// Lo alto del lomo sobre la línea de la columna (× radio): la malla
  /// aplana el anillo a 0,9 y el pelaje sobresale un poco.
  static const backTop = 0.95;

  /// El corte del cuerpo bajo la silla, para las piernas del jinete
  /// (§7.3.7): círculos (afuera, altura, radio) en u, medidos desde lo alto
  /// del lomo en el medio. El lomo y, si quedan a menos de [rideReach] de
  /// la silla a lo largo de la columna, la cadera y el muslo de las patas
  /// de un lado (las mismas esferas que [hitSpheres]). En reposo: no cambia.
  late final List<(double, double, double)> rideSection = () {
    final r = saddleGirth;
    final top = r * backTop;
    // El lomo: la malla llega a [backTop] × radio (aplana el anillo).
    final out = <(double, double, double)>[(0.0, -top, top)];
    final legR = math.max(0.05, genome.legLength * 0.14);
    final seg = genome.spineLength / math.max(1, spine.count - 1);
    for (var l = 0; l < _hipAt.length; l++) {
      if (_side[l] < 0) continue;
      if ((_hipAt[l] - saddleAt).abs() * seg > rideReach + legR) continue;
      out
        ..add((_hipWidth[l], -top, legR * 1.2))
        ..add((_hipWidth[l], -top - genome.legLength * 0.33, legR * 1.2));
    }
    return List<(double, double, double)>.unmodifiable(out);
  }();

  /// Hasta dónde (u, a lo largo de la columna) las patas cuentan para las
  /// piernas del jinete: más o menos lo que ocupan muslo y caña.
  static const rideReach = 0.15;

  /// Lo más que dobla la columna de una con patas, de la cabeza a la
  /// cadera (rad, §4.2.1): ~100°.
  static const legBodyBend = 100 * math.pi / 180;

  /// Topes de la cabeza al dibujarla (§19.3): contra su cuello (con
  /// patas, serpientes, peces y mantas) y contra la cadera (con patas,
  /// en planta).
  static const headToNeckLegged = 80 * math.pi / 180,
      headToNeckSerpent = 60 * math.pi / 180,
      headToNeckSwimmer = 40 * math.pi / 180,
      headToHips = 110 * math.pi / 180;

  /// Lo más que dobla un eslabón (rad): nunca más de 26°, y repartido
  /// para que la columna doble poco a poco (§19.3).
  static double linkBend(int n, double total, double cap) =>
      math.min(cap, 1.6 * total / math.max(1, n - 1));

  /// Tope de la cabeza contra el cuello de esta especie (rad).
  late final double headToNeck = _legged
      ? headToNeckLegged
      : (genome.species.plan == BodyPlan.serpent
            ? headToNeckSerpent
            : headToNeckSwimmer);

  /// Deja [look] dentro de los topes de §19.3: primero contra la cadera
  /// (girando sobre [up]) y al final contra el cuello, que manda.
  void _limitHead(Vector3 look, Vector3 up) {
    final n = spine.count;
    if (n < 2) return;
    final p = spine.pos;
    if (_legged && n >= 3) {
      final k = (n - 1) * 3, m = (n - 2) * 3;
      final hips = _tangentKeep(
        Vector3(p[m] - p[k], p[m + 1] - p[k + 1], p[m + 2] - p[k + 2]),
        up,
      );
      final flat = _tangentKeep(look, up);
      if (hips.length2 > 1e-10 && flat.length2 > 1e-10) {
        hips.normalize();
        flat.normalize();
        final yaw = math.atan2(up.dot(hips.cross(flat)), hips.dot(flat));
        if (yaw.abs() > headToHips) {
          _rotAbout(look, up, yaw.sign * headToHips - yaw);
        }
      }
    }
    final neck = Vector3(
      _neckHead.x - p[3],
      _neckHead.y - p[4],
      _neckHead.z - p[5],
    );
    if (neck.length2 < 1e-10) return;
    neck.normalize();
    final c = look.dot(neck).clamp(-1.0, 1.0);
    final ang = math.acos(c);
    if (ang <= headToNeck) return;
    var axis = neck.cross(look);
    if (axis.length2 < 1e-10) axis = up.cross(neck);
    if (axis.length2 < 1e-10) return;
    axis.normalize();
    look.setFrom(neck);
    _rotAbout(look, axis, headToNeck);
    look.normalize();
  }

  /// Por el aire (`criaturas.md` §4.3.4, §20.9.6): corre los marcos
  /// dibujados [f] para que la silla (a [gap] sobre el lomo) quede en
  /// [seat], el jinete dibujado, a lo más [most] u. Devuelve cuánto corrió.
  ///
  /// El cuerpo persigue al jinete con un resorte medido en la silla, pero
  /// la silla va atrás de la cabeza en la cadena y se queda más atrás cuanto
  /// más rápido va (medido en picada, 17,5 u/s: 0,55 u a 60 FPS), y el
  /// controlador le pide la velocidad una vez por cuadro: a 25 FPS, 1,07 u,
  /// más que lo que se corre el jinete (0,6 × tamaño). En el aire nada lo
  /// ata al suelo, así que el dibujo va pegado al jinete y la física sigue
  /// persiguiendo detrás.
  double seatFramesAt(
    Float64List f,
    Vector3 seat, {
    double gap = 0,
    double most = double.infinity,
  }) {
    saddleFrom(f, _seatTmpP, _seatTmpU, _seatTmpF, gap: gap);
    final d = seat - _seatTmpP;
    final len = d.length;
    if (len > most) d.scale(most / len);
    _drawShift.setFrom(d);
    _shiftFrames(f, d);
    return math.min(len, most);
  }

  /// Ya en el suelo, lo que [seatFramesAt] corría el dibujo se apaga en
  /// ~0,25 s: al posarse a 12 u/s eran ~0,4 u y saltaba de golpe.
  void fadeSeatFrames(Float64List f, double dt) {
    if (_drawShift.length2 < 1e-8) return;
    _drawShift.scale(math.exp(-12 * dt));
    _shiftFrames(f, _drawShift);
  }

  final Vector3 _drawShift = Vector3.zero();

  static void _shiftFrames(Float64List f, Vector3 d) {
    for (var o = 0; o + 2 < f.length; o += 12) {
      f[o] += d.x;
      f[o + 1] += d.y;
      f[o + 2] += d.z;
    }
  }

  final Vector3 _seatTmpP = Vector3.zero(),
      _seatTmpU = Vector3.zero(),
      _seatTmpF = Vector3.zero();

  /// Grosor del lomo en la silla (u): para abrir las piernas del jinete.
  double get saddleGirth {
    final i = saddleAt.floor().clamp(0, spine.count - 1);
    final k = math.min(i + 1, spine.count - 1);
    final f = saddleAt - i;
    return spine.radii[i] + (spine.radii[k] - spine.radii[i]) * f;
  }

  /// La silla en los marcos [f] (los que se dibujan, ya interpolados):
  /// [pos] encima del lomo a [gap] u, [up] la normal del lomo (con su
  /// cabeceo y su alabeo reales) y [fwd] hacia la cabeza. Así el jinete
  /// sube, baja y se inclina con el cuerpo, sin flotar ni hundirse.
  void saddleFrom(
    Float64List f,
    Vector3 pos,
    Vector3 up,
    Vector3 fwd, {
    double gap = 0,
  }) {
    final i = saddleAt.floor().clamp(0, spine.count - 1);
    final k = math.min(i + 1, spine.count - 1);
    final t = saddleAt - i;
    double at(int j, int c) => f[j * 12 + c] + (f[k * 12 + c] - f[j * 12 + c]) * t;
    pos.setValues(at(i, 0), at(i, 1), at(i, 2));
    up.setValues(at(i, 6), at(i, 7), at(i, 8));
    fwd.setValues(at(i, 9), at(i, 10), at(i, 11));
    if (up.length2 < 1e-12) up.setFrom(ground.normal);
    up.normalize();
    // Adelante, perpendicular a la normal del lomo.
    fwd.addScaled(up, -fwd.dot(up));
    if (fwd.length2 < 1e-12) fwd.setFrom(_forward);
    fwd.normalize();
    pos.addScaled(up, saddleRise(gap));
  }

  /// Del centro de la columna a la silla (u), con [gap] sobre el lomo.
  double saddleRise(double gap) => saddleGirth * backTop + gap;

  bool get _legged => genome.species.legCount > 0;
  bool get _swimmerPlan => switch (genome.species.plan) {
    BodyPlan.fish || BodyPlan.manta || BodyPlan.serpent => true,
    _ => false,
  };

  /// Nada como pez o serpiente de agua. Montada y fuera del agua no: va
  /// como una de tierra, con la cabeza y el lomo sobre el suelo. Antes la
  /// serpiente montada en la orilla quedaba con la cabeza en el aire y el
  /// lomo y la cola levantados y temblando (`criaturas.md` §7.3.8, dueño
  /// 0.5.4).
  bool get _isSwimmer =>
      _swimmerPlan && !(ridden && !_rideInWater);

  /// Montada: va nadando (la cabeza o el parche con agua). Pasa a tierra
  /// solo tras [rideDryDelay] s fuera del agua: en la orilla misma no
  /// salta de un modo al otro.
  bool get rideInWater => _rideInWater;
  bool _rideInWater = true;
  double _rideDry = 0;
  static const rideDryDelay = 0.4;

  /// Montada en tierra, la serpiente de agua apoya la cabeza a esta altura
  /// (× su radio) y baja hacia ella a este ritmo (1/s).
  static const rideHeadRest = 1.3, rideHeadSettle = 4.0;

  /// Posición de la cabeza (eslabón 0).
  Vector3 get headPosition => spine.point(0);

  /// Centro aproximado del cuerpo.
  Vector3 get center => spine.point(spine.count ~/ 2);

  /// Las esferas de su cuerpo para el contacto (`combate.md` §18.12): la
  /// cabeza, cada eslabón de la columna, cada pata (de la cadera al pie,
  /// en dos esferas) y cada eslabón de las colas. (parte, centro, radio).
  List<(JointKind, Vector3, double)> hitSpheres() {
    final out = <(JointKind, Vector3, double)>[
      (JointKind.head, headPosition, headRadius),
    ];
    for (var i = 1; i < spine.count; i++) {
      out.add((JointKind.spine, spine.point(i), math.max(0.04, spine.radii[i])));
    }
    final up = ground.normal;
    final legR = math.max(0.05, genome.legLength * 0.14);
    for (var l = 0; l < feet.length; l++) {
      final hip = _hip(l, up, _forward, Vector3.zero());
      final foot = feet[l].position;
      // La pierna: el muslo (a un tercio) y la caña (a dos tercios).
      out.add((JointKind.thigh, hip + (foot - hip) * 0.33, legR * 1.2));
      out.add((JointKind.shin, hip + (foot - hip) * 0.72, legR));
    }
    for (final t in tails) {
      for (var i = 1; i < t.count; i++) {
        out.add((JointKind.tail, t.point(i), math.max(0.03, t.radii[i])));
      }
    }
    return out;
  }
  Vector3 get forward => _forward;
  double get speed => velocity.length;
  Gait? get gait => planner?.gait;

  /// Un paso fijo de física (`dt` = 1/60 en el nivel A, 1/30 en el B).
  void step(double dt) {
    _prevFrames.setAll(0, frames);
    // Al despegar y al posarse mide el suelo de nuevo (§4.3.4).
    if (_wasAirborne != airborne) _groundAge = double.infinity;
    _refreshGround(dt);
    final wet =
        !ridden || ground.waterHeight > 0 || spine.underWater(ground, 0);
    _rideDry = wet ? 0 : _rideDry + dt;
    _rideInWater = wet || _rideDry < rideDryDelay;
    // Aterrizó (§4.7.1): las patas recogidas bajan al suelo real con un
    // paso corto cada una (si no, quieta, ninguna da un paso y el lomo
    // queda sobre pies apoyados en el aire).
    if (_wasAirborne && !airborne) _landFeet();
    if (!airborne && _airFold > 0) {
      _airFold = _airFold < 1e-3 ? 0 : _airFold * math.exp(-12 * dt);
    }
    _wasAirborne = airborne;
    final up = ground.normal;
    // ¿Nada una de patas? (§18.2): el agua le pasa la altura de pie.
    final midR = spine.radii[spine.count ~/ 2];
    _swimming =
        !airborne &&
        _legged &&
        !_isSwimmer &&
        ground.waterHeight > _standHeight + midR * swimAbove;
    final floatH = ground.waterHeight - midR * floatSink;

    // ── Locomoción: la cabeza sigue la velocidad pedida ───────────────
    final maxAccel = (4.0 + 6 * genome.size) * accelScale;
    var want = desiredVelocity.clone();
    // Anticipación: quieta y le piden andar, se agacha 0,08–0,16 s antes
    // de arrancar (no montada: ahí manda el jinete).
    final wants = want.length > 0.15 * math.max(0.5, genome.size);
    // Las chicas salen disparadas; las grandes se preparan más.
    if (_legged &&
        genome.size >= 0.3 &&
        accelScale <= 1.5 &&
        wants &&
        !_wanted &&
        speed < 0.05) {
      _windup = 0.08 + 0.08 * math.min(1.0, genome.size);
    }
    _wanted = wants;
    if (_windup > 0) {
      _windup -= dt;
      // Gira hacia donde va a salir y apenas avanza (si se quedara quieta,
      // las patas tendrían que alcanzarla después a saltos).
      if (want.length2 > 1e-8) {
        if (_isSwimmer) {
          _turnToward(_forward, _tangent(want, up), 3 * dt);
        } else {
          _windupDir = _tangent(want, up);
        }
      }
      want.scale(0.25);
    }
    if (airborne) {
      // En el aire va donde le piden, también arriba y abajo.
    } else if (!_isSwimmer) {
      want = ridden ? _alongSlope(want, up) : _tangentKeep(want, up);
      // Con patas gira antes de ir hacia atrás o de lado (§4.5.6): avanza
      // dentro de un cono, más lento cuanto más tiene que girar.
      // (Montada o lanzándose, accelScale alto, manda quien la lleva.)
      if (_legged && faceTarget == null && accelScale <= 1.5) {
        _steer = want.length2 > 1e-6 ? want.normalized() : null;
        want = _turnFirst(want, up);
      } else {
        _steer = null;
      }
    } else {
      want = _swimPlane(want, up);
    }
    if (_isSwimmer || airborne) _steer = null;
    final dv = want - velocity;

    final dvl = dv.length;
    if (dvl > maxAccel * dt) dv.scale(maxAccel * dt / dvl);
    velocity.add(dv);
    final sp2 = velocity.length;
    final face = faceTarget;
    if (_isSwimmer || airborne) {
      // Gira con un tope: las grandes giran más despacio. Volando, quieta
      // en el aire, encara a su blanco.
      final turn = (6 / math.max(0.6, genome.size)) * dt;
      if (!airborne && face != null && (face - center).length2 > 1e-4) {
        // Montada (§7.3.8): mira hacia donde mira el jinete, no hacia
        // donde la empuja el resorte de la silla.
        _turnToward(_forward, (face - center).normalized(), turn);
      } else if (sp2 > 0.05) {
        _turnToward(_forward, velocity.normalized(), turn);
      } else if (airborne && face != null && (face - center).length2 > 1e-4) {
        _turnToward(_forward, (face - center).normalized(), turn);
      }
    } else if (face != null && _tangentKeep(face - center, up).length2 > 1e-4) {
      // Encara a su blanco (§4.6.1), aunque se mueva de lado.
      _turnSmooth(_tangent(face - center, up), up, dt);
    } else if (_windupDir != null) {
      // La anticipación: gira hacia donde va a salir (§4.6.1, suave).
      _turnSmooth(_windupDir, up, dt);
    } else if (_steer != null && _wanted) {
      // Gira hacia donde le piden ir, no hacia donde ya va (§4.5.6).
      _turnSmooth(_steer, up, dt);
    } else if (sp2 > 0.05) {
      _turnSmooth(_tangent(velocity, up), up, dt);
    } else {
      // Quieta: si lo que mira pasa el tope del cuello, gira el cuerpo
      // (§4.5.6); si no, deja de girar.
      // Despacio, a pasitos: como mucho [pivotTop] rad/s.
      _turnSmooth(
        _lookBeyondNeck(up),
        up,
        dt,
        topScale: pivotTop * math.max(0.6, genome.size) / turnTop,
      );
    }
    _windupDir = null;
    // Peso: aceleración hacia adelante, suavizada.
    final accel = dt > 0 ? (sp2 - _lastSpeed) / dt : 0.0;
    _lastSpeed = sp2;
    // (En la anticipación solo se agacha: el anca baja con el arranque.)
    final surgeWant = _windup > 0
        ? 0.0
        : (accel / math.max(1e-6, maxAccel / accelScale)).clamp(-1.0, 1.0);
    _surge += (surgeWant - _surge) * math.min(1.0, 8 * dt);
    // Curva: se inclina hacia dentro (aceleración centrípeta = giro × v).
    final turnSin = up.dot(_prevForward.cross(_forward));
    final yawRate = dt > 0 ? math.asin(turnSin.clamp(-1.0, 1.0)) / dt : 0.0;
    _prevForward.setFrom(_forward);
    final bankWant = _isSwimmer
        ? (yawRate * sp2 / 9.8 * 0.6).clamp(-0.35, 0.35)
        : (yawRate * sp2 / 9.8 * 1.2).clamp(-0.3, 0.3);
    _bank += (bankWant - _bank) * math.min(1.0, 6 * dt);

    // Girando despacio o quieta (§4.5.6): la columna gira con el cuerpo
    // alrededor de su centro (si no, solo giraban las patas). Andando
    // rápido, la cabeza ya lleva la columna.
    if (_legged && !airborne && _yawStep != 0) {
      final slow = 1 - math.min(1.0, sp2 / (0.5 * math.max(0.5, genome.size)));
      // Despacio, a pasitos: como mucho [pivotTop] rad/s.
      final most = pivotTop * dt;
      if (slow > 0) _pivotSpine(up, (_yawStep * slow).clamp(-most, most));
    }
    _yawStep = 0;
    final head = spine.point(0)..addScaled(velocity, dt);
    if (airborne) {
      // Volando: sin resorte a la altura de pie; el suelo, solo tope.
      final h = ground.heightOf(head.x, head.y, head.z) - spine.groundFix[0];
      final floor = spine.radii[0] + _standHeight * 0.5;
      if (h < floor) head.addScaled(up, floor - h);
    } else if (_legged) {
      final ground0 = _feetHeight();
      final lower = switch (gesture) {
        BodyGesture.sit => 0.25,
        BodyGesture.sleep || BodyGesture.die => 0.6,
        _ => 0.0,
      };
      final targetH =
          ground0 +
          _standHeight *
              (1 - lower - tiredness * 0.12 - (_windup > 0 ? 0.04 : 0)) +
          spine.radii[0] * 0.5 -
          (gesture == BodyGesture.eat ? _standHeight * 0.55 : 0) -
          _stepDip() -
          // Al aterrizar el pecho carga algo del peso del lomo (§4.3.2).
          landHead * _landDip * _standHeight;
      final h = ground.heightOf(head.x, head.y, head.z) - spine.groundFix[0];
      // Nadando: la cabeza afuera del agua, sin buscar el fondo (§18.2),
      // pero el cuello a lo más a [neckAfloat] sobre el lomo que flota
      // (§7.3.8): con la cabeza más alta el cuello quedaba vertical.
      final want = _swimming
          ? math.min(
              floatH + spine.radii[0] * 0.9,
              ground.waterHeight -
                  spine.radii[1] * floatSink +
                  spine.lengths[0] * math.sin(neckAfloat),
            )
          : targetH;
      // El agua es un nivel: nadando se mide en vertical, no sobre el
      // suelo real bajo la cabeza (§7.3.8).
      final at = _swimming ? _level(head) : h;
      // Con rapidez acotada: si el suelo bajo ella cambia metros (el borde
      // de un escalón de cueva, el parche que salta de un nivel a otro),
      // el resorte la llevaba a 60 u/s y la columna estallaba
      // (2026-12-16). Así baja o sube a lo más [VerletChain.maxGroundLift].
      final most = VerletChain.maxGroundLift * dt;
      head.addScaled(
        _swimming ? ground.waterUp : up,
        ((want - at) * math.min(1.0, 12 * dt)).clamp(-most, most),
      );
      // Nunca dentro del suelo (al subir una loma corriendo, el resorte se
      // atrasa): tope duro en su radio (§4.7.1).
      final hh =
          ground.heightOf(head.x, head.y, head.z) - spine.groundFix[0];
      if (hh < spine.radii[0]) head.addScaled(up, spine.radii[0] - hh);
    } else if (!_isSwimmer) {
      // Sin patas (serpiente…): la cabeza nunca dentro del suelo (§4.7.1).
      final h = ground.heightOf(head.x, head.y, head.z) - spine.groundFix[0];
      if (h < spine.radii[0]) head.addScaled(up, spine.radii[0] - h);
      // La serpiente de agua montada en tierra (§7.3.8): la cabeza baja
      // despacio a ras del suelo; nada más la sostiene en el aire.
      if (ridden && _swimmerPlan && h > rideHeadRest * spine.radii[0]) {
        final drop = (h - rideHeadRest * spine.radii[0]) *
            math.min(1.0, rideHeadSettle * dt);
        head.addScaled(up, -drop);
        final fall = velocity.dot(up);
        if (fall > 0) velocity.addScaled(up, -fall);
      }
    } else {
      // Debajo de la superficie y sobre el fondo (en nado de superficie,
      // la cabeza puede asomar, §18.1). Con el suelo real si está lejos
      // del centro del parche (§4.7.1).
      // La superficie es un nivel (§7.3.8): el tope se mide en vertical.
      // Medido sobre el suelo real (lejos del parche, junto a la orilla),
      // quieta montada la cabeza se hundía donde el fondo baja y salía
      // como una columna donde sube.
      final r = spine.radii[0];
      final top = ground.waterHeight - r * (surfaceSwim ? 0.2 : 1.5);
      final lv = _level(head);
      if (ground.waterHeight > 0 && lv > top) {
        head.addScaled(ground.waterUp, top - lv);
        // Topó con la superficie: lo que subía se acaba. Si no, montada
        // quieta guardaba ~1,3 u/s hacia arriba que nunca la movían y que
        // el agua le pasaba a la cola como empuje.
        final rise = velocity.dot(ground.waterUp);
        if (rise > 0) velocity.addScaled(ground.waterUp, -rise);
      }
      final h = ground.heightOf(head.x, head.y, head.z) - spine.groundFix[0];
      if (h < r) {
        head.addScaled(up, r - h);
        // Topó con el fondo (en la orilla, la playa): lo que iba hacia
        // él se acaba, y otra vez lo que subía contra la superficie. Si
        // no, montada en la orilla el resorte de la silla la empujaba
        // contra la cuña de fondo y superficie sin moverla, y el lomo y la
        // cola se doblaban hacia arriba y temblaban (§7.3.8, 0.5.4).
        if (ridden) {
          final into = velocity.dot(up);
          if (into < 0) velocity.addScaled(up, -into);
          if (ground.waterHeight > 0 && _level(head) >= top - 1e-6) {
            final rise = velocity.dot(ground.waterUp);
            if (rise > 0) velocity.addScaled(ground.waterUp, -rise);
          }
        }
      }
    }
    // Retroceso de un golpe (§4.6.1): resorte crítico en la cabeza; la
    // columna la sigue.
    if (_recoil.length2 > 1e-10 || _recoilVel.length2 > 1e-10) {
      // Paso exacto del resorte crítico (estable con cualquier dt):
      // x' = (x + (v + ωx)·dt)·e^(−ωdt); v' = (v − ω(v + ωx)·dt)·e^(−ωdt).
      const w = recoilOmega;
      final ox = _recoil.x, oy = _recoil.y, oz = _recoil.z;
      final e = math.exp(-w * dt);
      final bx = _recoilVel.x + w * ox,
          by = _recoilVel.y + w * oy,
          bz = _recoilVel.z + w * oz;
      _recoil.setValues((ox + bx * dt) * e, (oy + by * dt) * e, (oz + bz * dt) * e);
      _recoilVel.setValues(
        (_recoilVel.x - w * bx * dt) * e,
        (_recoilVel.y - w * by * dt) * e,
        (_recoilVel.z - w * bz * dt) * e,
      );
      head
        ..x += _recoil.x - ox
        ..y += _recoil.y - oy
        ..z += _recoil.z - oz;
      if (_recoil.length2 < 1e-10 && _recoilVel.length2 < 1e-8) {
        head.sub(_recoil);
        _recoil.setZero();
        _recoilVel.setZero();
      }
    }
    spine.setRoot(head.x, head.y, head.z);
    _tieSpineToHeading(up);
    spine.step(dt, ground, windX: wind.x, windY: wind.y, windZ: wind.z);

    // Apoyo: el lomo se sostiene sobre las patas (no se hunde al suelo).
    if (_legged && !airborne) _supportSpine(dt, up);
    // Nadando con patas (§7.3.8): el lomo derecho a ras del agua detrás
    // de la cabeza. Sin esto el cuello quedaba vertical (67–73°) y el
    // cuerpo colgaba como cadena bajo la cabeza.
    if (_swimming) _stretchAfloat(dt, up, afloatStretch);
    // Montada y casi quieta, la nadadora se estira despacio detrás de la
    // cabeza (§7.3.8). El resorte de la silla sujeta el cuello bajo el
    // jinete y la cabeza es la raíz: para enderezarse la cabeza tendría
    // que alejarse de la silla, y el resorte la devolvía. Tras girar y
    // nadar, la serpiente quedaba enroscada en anillo para siempre.
    if (_isSwimmer && ridden && !airborne) {
      final slow =
          1 - math.min(1.0, sp2 / (idleStretchBelow * math.max(0.5, genome.size)));
      if (slow > 0) _stretchAfloat(dt, ground.waterUp, idleStretch * slow);
    }
    // En el agua: cada eslabón flota a la altura de la cabeza (resorte al
    // plano del nado). Sin esto la cola quedaba colgando o subía sola.
    if (_isSwimmer) {
      // A nivel con el agua, no con el fondo (§7.3.8).
      _levelInWater(dt, ground.waterUp);
    } else if (airborne) {
      _levelInAir(dt, up);
    }
    if (!_isSwimmer && !airborne) _keepOutOfSolids(up);

    // ── Colas ─────────────────────────────────────────────────────────
    final tailRoot = spine.point(spine.count - 1);
    final hipDir = (tailRoot - spine.point(spine.count - 2))..normalize();
    _turnToward(_tailDir, hipDir, 3 * dt);
    final tailDir = _tailDir;
    for (final t in tails) {
      t.setRoot(tailRoot.x, tailRoot.y, tailRoot.z);
      // Sale del lomo hacia atrás: nunca se dobla bajo el cuerpo.
      t.useRootDir = true;
      t.rootDir[0] = tailDir.x;
      t.rootDir[1] = tailDir.y;
      t.rootDir[2] = tailDir.z;
      t.step(dt, ground, windX: wind.x, windY: wind.y, windZ: wind.z);
    }

    // ── Salto (§4.3.2) ────────────────────────────────────────────────
    final leapNow =
        !airborne &&
        !_swimming &&
        feet.isNotEmpty &&
        this.lift > 0.04 * math.max(0.3, genome.size);
    _liftV = dt > 0 ? (this.lift - _liftPrev) / dt : 0;
    _liftPrev = this.lift;
    if (leapNow && _leapT < 0) {
      _leapT = 0;
      // Empujan desde el suelo bajo donde estaban (corriendo, alguna iba
      // en el aire de su paso).
      _push
        ..clear()
        ..addAll([
          for (final f in feet)
            f.position -
                up * ground.heightOf(f.position.x, f.position.y, f.position.z),
        ]);
    } else if (leapNow) {
      _leapT += dt;
    } else if (_leapT >= 0) {
      _leapT = -1;
      // De un salto pasó a volar o planear: no aterrizó, los pies no
      // buscan el suelo (§4.3.4).
      if (!airborne) _land(up);
    }
    _absorb = math.max(0.0, _absorb - dt / absorbTime);

    // ── Patas ─────────────────────────────────────────────────────────
    final pl = planner;
    if (pl != null && _leapT >= 0) {
      _tuckLegs(dt, up);
    } else if (pl != null && airborne) {
      _flyLegs(dt, up);
    } else if (pl != null) {
      _airLegs = false;
      final fwd = _forward;
      final ideal = _ideal;
      // Volando o nadando, las patas no galopan: el adelanto de siempre.
      final lead = airborne || _swimming
          ? pl.walkSwingTimeFor(sp2)
          : pl.leadFor(sp2);
      for (var l = 0; l < feet.length; l++) {
        final hip = _hip(l, up, fwd, _sHip);
        final h = ground.heightOf(hip.x, hip.y, hip.z);
        // Nadando, las patas pedalean a media pata, sin buscar el fondo.
        // Volando, recogidas bajo el cuerpo.
        final drop = airborne
            ? genome.legLength * 0.35
            : (_swimming ? genome.legLength * 0.5 : h);
        ideal[l]
          ..setFrom(hip)
          ..addScaled(up, -drop)
          ..addScaled(velocity, lead);
        // Volando bajo, las patas recogidas no se meten en el suelo
        // (§4.7.1).
        if (airborne) {
          final p = ideal[l];
          final hi = ground.heightOf(p.x, p.y, p.z);
          if (hi < airFootClear) p.addScaled(up, airFootClear - hi);
        }
      }
      final stepping =
          gesture != BodyGesture.sleep && gesture != BodyGesture.die;
      if (stepping) {
        pl.update(
          dt,
          feet,
          ideal,
          sp2 * (1 - tiredness * 0.3),
          up,
          pickTarget: footQuery == null || _swimming || airborne
              ? null
              : (l, p) => _footClear(l, footQuery!(p), up),
          // Volando o nadando, las patas no galopan (§4.3.0).
          phased: !_swimming && !airborne,
          heightOf: _swimming || airborne
              ? null
              : (p) => ground.heightOf(p.x, p.y, p.z),
        );
      }
    }

    // También volando: solo saca del suelo lo que quedó adentro (una cola
    // que roza una loma); no levanta nada que esté en el aire.
    _settleFarLinks();

    // ── Mirada, respiración, nado ─────────────────────────────────────
    final look = lookTarget;
    final Vector3 wantLook;
    if (look != null) {
      wantLook = (look - spine.point(0)).normalized();
    } else if (sp2 < 0.2 * math.max(0.5, genome.size) && _legged) {
      // Quieta y sin nada que mirar: mira alrededor, a ratos.
      _idleLeft -= dt;
      if (_idleLeft <= 0) _pickIdleLook();
      final right = up.cross(_forward)..normalize();
      wantLook =
          (_forward * math.cos(_idleYaw) +
                right * math.sin(_idleYaw) +
                up * _idlePitch)
            ..normalize();
    } else {
      wantLook = _forward.clone();
    }
    // Cuello y cabeza (§4.5.4, §4.5.5): giro y cabeceo respecto del
    // cuerpo con topes, meta estable y resorte crítico exacto (estable a
    // 60, 30 o 15 Hz). Ver `HeadAim`.
    final right = up.cross(_forward)..normalize();
    // Estabilizada en el mundo (§4.6.1): lo que giró el cuerpo desde el
    // cuadro anterior se descuenta, así la cabeza no se arrastra con él.
    final turned = math.atan2(
      up.dot(_headRef.cross(_forward)),
      _headRef.dot(_forward),
    );
    _headRef.setFrom(_forward);
    final wx = wantLook.dot(right), wz = wantLook.dot(_forward);
    final yaw = math.atan2(wx, wz);
    var pitch = math.atan2(wantLook.dot(up), math.sqrt(wx * wx + wz * wz));
    if (_legged && !_isSwimmer) {
      if (gesture == BodyGesture.eat) pitch = -eatPitch;
      pitch -= 0.35 * tiredness;
    }
    // El golpe alza la cabeza un momento (sin esperar a la meta).
    final lift = _recoilLift;
    if (_recoilLift > 0) {
      _recoilLift *= math.exp(-8 * dt);
      if (_recoilLift < 1e-3) _recoilLift = 0;
    }
    _aim.step(
      dt,
      wantYaw: yaw,
      wantPitch: pitch,
      bodyTurn: turned,
      lift: lift,
    );
    _lookYaw = _aim.yaw;
    _lookPitch = _aim.pitch;
    final cp = math.cos(_lookPitch);
    _lookDir
      ..setFrom(_forward)
      ..scale(math.cos(_lookYaw) * cp)
      ..addScaled(right, math.sin(_lookYaw) * cp)
      ..addScaled(up, math.sin(_lookPitch))
      ..normalize();
    _breath += dt * (1.2 + 1.5 * tiredness);
    _airSit += ((airborne ? 1.0 : 0.0) - _airSit) * (1 - math.exp(-3 * dt));
    if (genome.species.wings) _stepWings(dt);
    if (genome.species.glidePart != GlidePart.none) {
      // Membrana y vela (§20.4): abiertas planeando, plegadas en el suelo.
      final want = gliding || airborne ? 1.0 : 0.0;
      _partOpen += (want - _partOpen) * (1 - math.exp(-5 * dt));
    }
    _swimPhase += dt * (2.5 + 3.0 * sp2 / math.max(0.3, genome.size));
    _stepEars(dt, up);
    _stepEyes(dt);
    // El cabeceo al pisar, suavizado (si no, la cabeza salta al levantar
    // una pata).
    _dipS += (_stepDip() - _dipS) * math.min(1.0, 10 * dt);
    final fallTo = gesture == BodyGesture.die ? 1.0 : 0.0;
    _fallen += (fallTo - _fallen).clamp(-dt / 0.8, dt / 0.8);
    if (gesture == BodyGesture.shake) {
      _shake += dt;
      if (_shake > 0.6) {
        _shake = 0;
        gesture = BodyGesture.stand;
      }
    }
    _writeFrames(frames);
  }

  /// Orejas con resorte: se van hacia atrás cuando la cabeza acelera
  /// hacia adelante, hacia afuera en las curvas y, en reposo, una sacudida
  /// de vez en cuando (`criaturas.md` §4.5).
  void _stepEars(double dt, Vector3 up) {
    if (genome.species.ears == EarStyle.none || dt <= 0) return;
    final head = spine.point(0);
    if (!_headInit) {
      _lastHead.setFrom(head);
      _headInit = true;
    }
    final v = (head - _lastHead) / dt;
    final acc = (v - _headVel) / dt;
    _headVel.setFrom(v);
    _lastHead.setFrom(head);
    final fwdAcc = acc.dot(_lookDir) / math.max(0.5, genome.size);
    final rest = speed < 0.15 * math.max(0.5, genome.size);
    _earTwitch -= dt;
    var kick = 0.0;
    var kickSide = 0;
    if (rest && _earTwitch <= 0) {
      _earTwitch = 3 + _rand() * 5;
      kick = 9;
      kickSide = _rand() < 0.5 ? 0 : 1;
    }
    for (var e = 0; e < 2; e++) {
      final side = e == 0 ? -1.0 : 1.0;
      // Hacia atrás: con la rapidez (viento) y con el tirón al arrancar.
      final backWant =
          (0.25 * math.min(1.0, speed / math.max(0.5, genome.size)) +
                  0.04 * fwdAcc)
              .clamp(-0.3, 0.7);
      // Hacia afuera: la de afuera de la curva se abre.
      final outWant = (-side * _bank * 1.5).clamp(-0.4, 0.4);
      const k = 90.0, damp = 9.0;
      _earBackV[e] += ((backWant - _earBack[e]) * k - _earBackV[e] * damp) * dt;
      _earOutV[e] += ((outWant - _earOut[e]) * k - _earOutV[e] * damp) * dt;
      if (kick > 0 && e == kickSide) _earOutV[e] += kick;
      _earBack[e] += _earBackV[e] * dt;
      _earOut[e] += _earOutV[e] * dt;
      _earBack[e] = _earBack[e].clamp(-0.5, 0.9);
      _earOut[e] = _earOut[e].clamp(-0.6, 0.6);
    }
  }

  /// Marcos interpolados entre los dos últimos pasos ([alpha] 0–1).
  void interpolatedFrames(double alpha, Float64List out) {
    for (var i = 0; i < frames.length; i++) {
      out[i] = _prevFrames[i] + (frames[i] - _prevFrames[i]) * alpha;
    }
  }

  /// Vuelve a buscar el suelo de verdad bajo cada pie apoyado (§4.7):
  /// quieta, una pata nunca da un paso y se quedaría donde se apoyó al
  /// aparecer (con el terreno a medio cargar, o en una loma, quedaba
  /// hundida). Si el apoyo real está a más de [tolerance] × tamaño, da un
  /// paso corto hasta él (nada salta de golpe). Usa [footQuery]; sin ella
  /// no hace nada. Devuelve cuántas patas se movieron.
  int settleFeet({double tolerance = 0.03}) {
    final q = footQuery;
    if (q == null || feet.isEmpty) return 0;
    var moved = 0;
    final tol = tolerance * genome.size;
    for (final f in feet) {
      if (f.swinging) continue;
      final real = q(f.planted);
      final d = real.distanceTo(f.planted);
      if (d <= tol) continue;
      // Muy lejos (el terreno recién cargó) o dormida (sus patas no dan
      // pasos): se apoya de una.
      if (d > _standHeight * 2 ||
          gesture == BodyGesture.sleep ||
          gesture == BodyGesture.die) {
        f.snap(real);
      } else {
        f.lift(real, 0.25, math.min(d, _standHeight * 0.3));
      }
      moved++;
    }
    return moved;
  }

  /// Mueve el cuerpo entero (al aparecer o al llamarla, §7.2).
  /// La lleva algo que se mueve bajo ella (el lomo de un titán,
  /// `criaturas.md` §7.1.1): todo el cuerpo se corre [delta] sin cortar
  /// el paso ni la velocidad, y lo dibujado también (sin salto).
  void carry(Vector3 delta) {
    for (final c in [spine, ...tails]) {
      c.shift(delta.x, delta.y, delta.z);
    }
    for (final f in feet) {
      f.shift(delta);
    }
    ground.point.add(delta);
    for (var o = 0; o + 2 < frames.length; o += 12) {
      frames[o] += delta.x;
      frames[o + 1] += delta.y;
      frames[o + 2] += delta.z;
      _prevFrames[o] += delta.x;
      _prevFrames[o + 1] += delta.y;
      _prevFrames[o + 2] += delta.z;
    }
  }

  /// Como [carry], pero cada punto se corre lo que diga [at] en él: un
  /// lomo que avanza **y gira** (`colosales.md` §12.6.4). Con un solo
  /// [carry] (el del centro) la criatura no giraba con el titán, se
  /// reacomodaba en sus patas y resbalaba de a poco (~19 cm en 2 min con
  /// una vuelta de 70°).
  void carryEach(Vector3 Function(Vector3 p) at) {
    for (final c in [spine, ...tails]) {
      c.shiftEach(at);
    }
    for (final f in feet) {
      f.shift(at(f.planted));
    }
    // Gira con el lomo: el rumbo y sus referencias, también.
    final c = center;
    final dc = at(c);
    for (final f in [_forward, _prevForward, _headRef, velocity]) {
      if (f.length2 < 1e-12) continue;
      final len = f.length;
      final tip = c + f / len;
      final moved = tip + at(tip) - (c + dc);
      f.setFrom(moved.normalized() * len);
    }
    ground.point.add(at(ground.point));
    final p = Vector3.zero();
    for (var o = 0; o + 2 < frames.length; o += 12) {
      p.setValues(frames[o], frames[o + 1], frames[o + 2]);
      final d = at(p);
      frames[o] += d.x;
      frames[o + 1] += d.y;
      frames[o + 2] += d.z;
      _prevFrames[o] += d.x;
      _prevFrames[o + 1] += d.y;
      _prevFrames[o + 2] += d.z;
    }
  }

  /// Pasa a ir por el aire de verdad, [by] más arriba (§4.3.4): montada y
  /// cayendo, el cuerpo iba por el suelo y se dibujaba subido. Conserva la
  /// rapidez y la postura.
  void liftOff(Vector3 by) {
    if (airborne) return;
    for (final c in [spine, ...tails]) {
      c.shift(by.x, by.y, by.z);
    }
    for (final f in feet) {
      f.snap(f.position + by);
    }
    airborne = true;
    lift = 0;
    _writeFrames(frames);
    _prevFrames.setAll(0, frames);
  }

  void teleport(Vector3 to) {
    final delta = to - center;
    for (final c in [spine, ...tails]) {
      c.shift(delta.x, delta.y, delta.z);
    }
    for (final f in feet) {
      f.snap(f.planted + delta);
    }
    velocity.setZero();
    _writeFrames(frames);
    _prevFrames.setAll(0, frames);
  }

  // ── Internos ────────────────────────────────────────────────────────

  /// Velocidad de nado en un plano (`criaturas.md` §4.4): lo vertical se
  /// limita a una fracción de lo horizontal y un resorte lleva a la
  /// profundidad preferida (mitad del agua, lejos del fondo y de la
  /// superficie). Así huir de alguien que está arriba no la pone vertical.
  Vector3 _swimPlane(Vector3 want, Vector3 up) {
    if (ridden) return want;
    final vUp = want.dot(up);
    final horiz = want - up * vUp;
    // Sube o baja en rampa suave (≤ ~15°), nunca en picada.
    final maxV = 0.25 * horiz.length + 0.08 * genome.size;
    var v = vUp.clamp(-maxV, maxV);
    final p = spine.point(0);
    final h = ground.heightOf(p.x, p.y, p.z);
    final r = spine.radii.reduce(math.max);
    // Franja cómoda: ni rozando el fondo ni asomada. Dentro de ella no
    // tira (en reposo no deriva); fuera, vuelve despacio.
    final lo = r * 2.5;
    final hi = math.max(
      lo,
      ground.waterHeight - r * (surfaceSwim ? 0.6 : 3),
    );
    if (ground.waterHeight > 0) {
      final edge = h < lo ? lo : (h > hi ? hi : h);
      v += ((edge - h) * 2).clamp(-maxV, maxV);
    }
    return horiz..addScaled(up, v.clamp(-maxV * 1.5, maxV * 1.5));
  }

  /// Nadando una de patas: cada eslabón va, en planta, detrás del
  /// anterior a lo largo del rumbo (su altura la pone [_supportSpine]). Se
  /// mueven la posición y la anterior: no mete velocidad.
  void _stretchAfloat(double dt, Vector3 up, double rate) {
    final back = _forward - up * _forward.dot(up);
    if (back.length2 < 1e-10) return;
    back
      ..normalize()
      ..negate();
    final k = math.min(1.0, rate * dt);
    final p = spine.pos, q = spine.prev;
    final want = _sPivot;
    for (var i = 1; i < spine.count; i++) {
      final a = (i - 1) * 3, o = i * 3;
      want.setValues(
        p[a] + back.x * spine.lengths[i - 1] - p[o],
        p[a + 1] + back.y * spine.lengths[i - 1] - p[o + 1],
        p[a + 2] + back.z * spine.lengths[i - 1] - p[o + 2],
      );
      // Solo en planta.
      final h = want.dot(up);
      want
        ..addScaled(up, -h)
        ..scale(k);
      p[o] += want.x;
      p[o + 1] += want.y;
      p[o + 2] += want.z;
      q[o] += want.x;
      q[o + 1] += want.y;
      q[o + 2] += want.z;
    }
  }

  /// Qué tan rápido se estira el lomo nadando (1/s).
  static const afloatStretch = 16.0;

  /// Montada y quieta, qué tan rápido se estira la nadadora (1/s, §7.3.8):
  /// despacio, para que se vea desenroscarse y no un salto.
  static const idleStretch = 1.2;

  /// Bajo esta rapidez (u/s × tamaño) cuenta como quieta: nadando más
  /// rápido, la curva del giro es suya.
  static const idleStretchBelow = 0.6;

  /// Lo más que sube el cuello nadando, sobre el lomo (rad): 30°.
  static const neckAfloat = 30 * math.pi / 180;

  /// Lleva cada eslabón a la altura de la cabeza, sin sumarle velocidad, y
  /// frena lo vertical (flotación y arrastre del agua por eslabón).
  /// Volando (§18.19): cada eslabón sigue la altura de la cabeza (más
  /// suave que en el agua: el cuerpo se inclina al subir o bajar) y la
  /// gravedad de la cadena no lo cuelga.
  void _levelInAir(double dt, Vector3 up) {
    final k = 1 - math.exp(-10 * dt);
    final pos = spine.pos, prev = spine.prev;
    final h0 = ground.heightOf(pos[0], pos[1], pos[2]);
    // Lo que sube o baja todo el cuerpo con la cabeza en este paso: el
    // amortiguado es solo del resto (§20.9.6). Antes frenaba también eso:
    // bajando a 9,5 u/s el lomo quedaba ~v/10 sobre la cabeza, de nariz a
    // −69°, y al posarse se enderezaba de golpe (cabeceo ±35°, 500°/s).
    final rootVy = velocity.dot(up) * dt;
    for (var i = 1; i < spine.count; i++) {
      final o = i * 3;
      final h = ground.heightOf(pos[o], pos[o + 1], pos[o + 2]);
      final d = (h0 - h) * k;
      final vy =
          (pos[o] - prev[o]) * up.x +
          (pos[o + 1] - prev[o + 1]) * up.y +
          (pos[o + 2] - prev[o + 2]) * up.z -
          rootVy;
      for (var a = 0; a < 3; a++) {
        final u = a == 0 ? up.x : (a == 1 ? up.y : up.z);
        pos[o + a] += u * d;
        prev[o + a] += u * (d + vy * 0.6);
        final rootV =
            (a == 0 ? velocity.x : (a == 1 ? velocity.y : velocity.z)) * dt;
        final rel = pos[o + a] - prev[o + a] - rootV;
        prev[o + a] += rel * 0.5;
      }
    }
  }

  /// Altura de [p] en vertical: la que se compara con
  /// [LocalGround.waterHeight] (la superficie es un nivel, §7.3.8).
  double _level(Vector3 p) => ground.levelOf(p.x, p.y, p.z);

  void _levelInWater(double dt, Vector3 up) {
    final k = 1 - math.exp(-20 * dt);
    final pos = spine.pos, prev = spine.prev;
    // A la altura de la cabeza en vertical: el agua es un nivel (§7.3.8).
    final h0 = ground.levelOf(pos[0], pos[1], pos[2]);
    for (var i = 1; i < spine.count; i++) {
      final o = i * 3;
      // Fuera del agua (o sobre lo seco), gravedad.
      if (!spine.underWater(ground, i)) continue;
      final h = spine.levelAt(ground, i);
      final d = (h0 - h) * k;
      final vy =
          (pos[o] - prev[o]) * up.x +
          (pos[o + 1] - prev[o + 1]) * up.y +
          (pos[o + 2] - prev[o + 2]) * up.z;
      for (var a = 0; a < 3; a++) {
        final u = a == 0 ? up.x : (a == 1 ? up.y : up.z);
        pos[o + a] += u * d;
        // El arrastre del agua se come la mitad de lo vertical por paso.
        prev[o + a] += u * (d + vy * 0.5);
        // Y casi todo lo que va distinto de la cabeza: en el agua el cuerpo
        // sigue el camino de la cabeza, sin latigazos.
        final rootV =
            (a == 0 ? velocity.x : (a == 1 ? velocity.y : velocity.z)) * dt;
        final rel = pos[o + a] - prev[o + a] - rootV;
        prev[o + a] += rel * 0.7;
      }
    }
  }

  /// Cadera u hombro de [leg], escrito en [out] (sin Vector3 nuevos):
  /// entre dos eslabones de la columna, al ancho del pecho o del anca.
  /// Si [leg] es delantera (en las de dos patas, ninguna: empujan las
  /// dos).
  bool _front(int leg) => feet.length > 2 && leg < feet.length ~/ 2;

  // ── Patas en el aire (§4.3.3) ────────────────────────────────────────
  /// Cuánto tardan en recogerse al despegar (y en estirarse al bajar).
  static const legTuckTime = 0.3;

  /// Cuánto antes de tocar el suelo se estiran hacia él.
  static const legReachTime = 0.4;

  /// Tope del balanceo por la inercia (rad, ~2,3° a cada lado).
  static const legSwayMax = 0.04;

  bool _airLegs = false;
  final List<Vector3> _airLeg = [];
  final Vector3 _swayAng = Vector3.zero(),
      _swayVel = Vector3.zero(),
      _prevVel = Vector3.zero(),
      _aFwd = Vector3.zero(),
      _aUp = Vector3.zero(),
      _aRight = Vector3.zero(),
      _aWant = Vector3.zero(),
      _aAcc = Vector3.zero(),
      _aFoot = Vector3.zero();

  /// Si las patas van recogidas o estirándose para aterrizar.
  bool get reachingGround => _reaching;
  bool _reaching = false;

  /// Ejes del cuerpo en vuelo: adelante (con la nariz arriba o abajo),
  /// derecha y arriba del cuerpo.
  void _airAxes(Vector3 up) {
    _aFwd.setFrom(_forward);
    if (_aFwd.length2 < 1e-8) _aFwd.setValues(1, 0, 0);
    _aFwd.normalize();
    up.crossInto(_aFwd, _aRight);
    if (_aRight.length2 < 1e-8) _aRight.setValues(0, 0, 1);
    _aRight.normalize();
    _aFwd.crossInto(_aRight, _aUp);
    _aUp.normalize();
  }

  /// Ángulo (rad) de la pata [leg] en el plano adelante–arriba del cuerpo,
  /// de la cadera al pie: 0 = recta hacia abajo, positivo hacia adelante.
  double legPitch(int leg) {
    final up = ground.normal;
    _airAxes(up);
    final hip = _hip(leg, up, _forward, _sHip);
    final d = feet[leg].position - hip;
    return math.atan2(d.dot(_aFwd), -d.dot(_aUp));
  }

  /// Volando (también el ave que planea o la que salta lejos): las patas
  /// no hacen el paso. Al despegar se recogen en [legTuckTime]: las de
  /// adelante dobladas bajo el pecho, las de atrás estiradas hacia atrás
  /// (un caballo que salta, un ave con las patas recogidas). En vuelo solo
  /// se balancean unos grados con la inercia del aleteo y de los giros
  /// (resorte amortiguado). Cerca del suelo, bajando, se estiran hacia él
  /// [legReachTime] antes de tocar; al posarse, `_landFeet` las apoya y
  /// retoman el paso.
  void _flyLegs(double dt, Vector3 up) {
    _airAxes(up);
    final leg = genome.legLength;
    if (!_airLegs) {
      _airLegs = true;
      _airLeg.clear();
      for (var l = 0; l < feet.length; l++) {
        final d = feet[l].position - _hip(l, up, _forward, _sHip);
        // Un pie que venía lejos nunca sale más largo que la pata.
        if (d.length > leg) d.scale(leg / d.length);
        _airLeg.add(Vector3(d.dot(_aFwd), d.dot(_aRight), d.dot(_aUp)));
      }
      _prevVel.setFrom(velocity);
      _swayAng.setZero();
      _swayVel.setZero();
    }
    // Inercia: lo que acelera el cuerpo empuja las patas al revés, con un
    // resorte amortiguado y un tope de pocos grados.
    if (dt > 0) {
      final ax = _aAcc
        ..setFrom(velocity)
        ..sub(_prevVel)
        ..scale(1 / dt);
      // Adelante/atrás (cabeceo de las patas) y de costado (giros).
      final wantPitch = (-ax.dot(_aFwd) - 0.5 * ax.dot(_aUp)) * 0.006;
      final wantRoll = -ax.dot(_aRight) * 0.006;
      const k = 70.0, c = 9.0;
      _swayVel
        ..x += (k * (wantPitch - _swayAng.x) - c * _swayVel.x) * dt
        ..y += (k * (wantRoll - _swayAng.y) - c * _swayVel.y) * dt;
      _swayAng
        ..x = (_swayAng.x + _swayVel.x * dt).clamp(-legSwayMax, legSwayMax)
        ..y = (_swayAng.y + _swayVel.y * dt).clamp(-legSwayMax, legSwayMax);
    }
    _prevVel.setFrom(velocity);
    // ¿Toca el suelo en menos de [legReachTime]?
    final hip0 = _hip(0, up, _forward, _sHip);
    final h0 = ground.heightOf(hip0.x, hip0.y, hip0.z);
    final sink = math.max(0.0, -velocity.dot(up));
    _reaching = h0 < leg * 1.05 + sink * legReachTime;
    final rate = 1 - math.exp(-3 * dt / legTuckTime);
    _airFold += ((_reaching ? 0.0 : 1.0) - _airFold) * rate;
    for (var l = 0; l < feet.length; l++) {
      final front = _front(l);
      if (_reaching) {
        // Estiradas hacia el suelo, algo adelante: listas para correr.
        _aWant.setValues((front ? 0.2 : 0.05) * leg, 0, -0.95 * leg);
      } else if (_spread) {
        // Planeando con membrana (§20.4): las cuatro abiertas hacia el
        // costado, la piel tensa entre ellas.
        _aWant.setValues(
          (front ? 0.25 : -0.25) * leg,
          _side[l] * 0.65 * leg,
          -0.3 * leg,
        );
      } else {
        final (x, z) = airFoot(threeBone, front);
        _aWant.setValues(x * leg, 0, z * leg);
      }
      final o = _airLeg[l];
      o.x += (_aWant.x - o.x) * rate;
      o.y += (_aWant.y - o.y) * rate;
      o.z += (_aWant.z - o.z) * rate;
      // Balanceo: gira la pata unos grados alrededor de la cadera.
      final a = _swayAng.x, b = _swayAng.y;
      final ca = math.cos(a), sa = math.sin(a);
      final fx = o.x * ca + o.z * sa, fz = -o.x * sa + o.z * ca;
      final cb = math.cos(b), sb = math.sin(b);
      final ry = o.y * cb + fz * sb, rz = -o.y * sb + fz * cb;
      final p = _aFoot
        ..setFrom(_hip(l, up, _forward, _sHip))
        ..addScaled(_aFwd, fx)
        ..addScaled(_aRight, ry)
        ..addScaled(_aUp, rz);
      // Volando bajo, no se meten en el suelo (§4.7.1).
      var hi = ground.heightOf(p.x, p.y, p.z);
      final q = footQuery;
      if (q != null && hi < airFootCheck) hi = (p - q(p)).dot(up);
      if (hi < airFootClear) p.addScaled(up, airFootClear - hi);
      feet[l].snap(p);
    }
  }

  /// Planea con membrana (§20.4): abre las patas.
  bool get _spread =>
      gliding && genome.species.glidePart == GlidePart.membrane;

  /// Cuánto abre la membrana o la vela (0 plegada, 1 abierta, §20.4).
  double _partOpen = 0;
  double get partOpen => _partOpen;

  /// Largo de las costillas de la vela (u, §20.4): media columna.
  double get sailLength => 0.5 * genome.spineLength;

  /// Dónde va la vela o la membrana en la columna: entre los hombros y la
  /// cadera (o al medio sin patas).
  int get _flankJoint {
    final n = spine.count;
    if (_hipAt.length >= 4) {
      return ((_hipAt.first + _hipAt.last) / 2).round().clamp(0, n - 1);
    }
    return n ~/ 2;
  }

  /// Vela de costillas (§20.4): una articulación por costado en el
  /// flanco. Abierta, el abanico mira afuera y algo arriba, plano como un
  /// ala; plegada, las costillas van atrás pegadas al flanco y el abanico
  /// se cierra (una franja de color).
  int _writeSail(Float64List out, int j, Vector3 up) {
    final n = spine.count;
    final at = _flankJoint;
    final c = spine.point(at);
    final fwd = _wF
      ..setFrom(spine.point(math.max(0, at - 1)))
      ..sub(spine.point(math.min(n - 1, at + 1)));
    if (fwd.length2 < 1e-12) fwd.setFrom(_forward);
    fwd.normalize();
    final right = _wR;
    up.crossInto(fwd, right).normalize();
    final r = spine.radii[at];
    final o = _partOpen;
    for (var e = 0; e < 2; e++) {
      final side = e == 0 ? -1.0 : 1.0;
      final out1 = _wOut
        ..setFrom(right)
        ..scale(side);
      final root = _wRoot
        ..setFrom(c)
        ..addScaled(out1, r * 0.92)
        ..addScaled(up, r * 0.25);
      final dir = _dir(_wA, fwd, -0.95, out1, 0.08, up, -0.12);
      _blend(dir, _open(_wD, out1, up, fwd, 0.12, 0), o);
      final face = _wE
        ..setFrom(out1)
        ..scale(1 - o)
        ..addScaled(up, o);
      _frame(out, j++, root, dir, face.normalized(),
          scaleX: 0.12 + 0.88 * o, fallbackRight: right);
    }
    return j;
  }

  /// En el aire de un salto (§4.3.2). Al despegar, las traseras empujan
  /// desde el suelo ([pushTime]); las delanteras se recogen enseguida.
  /// Subiendo, todas recogidas bajo el cuerpo; cayendo, se estiran hacia
  /// el suelo que viene (lo dibujado va [lift] más arriba).
  void _tuckLegs(double dt, Vector3 up) {
    final fwd = _forward;
    final leg = genome.legLength;
    final k = math.min(1.0, 14 * dt);
    for (var l = 0; l < feet.length; l++) {
      final f = feet[l];
      if (!_front(l) && _leapT < pushTime && l < _push.length) {
        // Empuja: en lo dibujado el pie sigue donde estaba.
        f.snap(_push[l] - up * lift);
        continue;
      }
      final hip = _hip(l, up, fwd, _sHip);
      final want = hip.clone();
      final h = ground.heightOf(hip.x, hip.y, hip.z);
      if (_liftV < 0) {
        // Cae: la pata busca el suelo, hasta casi estirada.
        want.addScaled(up, -math.min(h + lift, leg * 0.95));
        want.addScaled(fwd, (_front(l) ? 0.2 : -0.05) * leg);
      } else {
        // Sube: recogidas, las delanteras hacia atrás y las traseras
        // hacia adelante, bajo el vientre.
        // A media altura de la cadera (la de pie ya va doblada).
        want.addScaled(up, -math.min(leg * 0.5, h * 0.4));
        want.addScaled(fwd, (_front(l) ? -0.25 : 0.25) * leg);
      }
      final p = f.position;
      f.snap(p + (want - p) * k);
    }
  }

  /// Aterriza (§4.3.2): las patas bajan al suelo en un instante (primero
  /// las delanteras) y el cuerpo carga el peso.
  void _land(Vector3 up) {
    _absorb = 1;
    final fwd = _forward;
    for (var l = 0; l < feet.length; l++) {
      final hip = _hip(l, up, fwd, _sHip);
      final h = ground.heightOf(hip.x, hip.y, hip.z);
      final at = hip - up * h + velocity * 0.05;
      final q = footQuery;
      feet[l].lift(q == null ? at : q(at), _front(l) ? 0.05 : 0.09, 0);
    }
  }

  /// Cuánto baja el cuerpo por el aterrizaje (0–1 × la altura de pie):
  /// carga el peso y se repone.
  double get _landDip =>
      0.18 * math.sin(math.pi * (1 - _absorb)) * (_absorb > 0 ? 1 : 0);

  Vector3 _hip(int leg, Vector3 up, Vector3 fwd, Vector3 out) {
    final at = _hipAt[leg];
    final i = at.floor().clamp(0, spine.count - 1);
    final k = math.min(i + 1, spine.count - 1);
    final f = at - i;
    final o = i * 3, q = k * 3;
    up.crossInto(fwd, _sRight);
    _sRight.normalize();
    return out
      ..setValues(
        spine.pos[o] + (spine.pos[q] - spine.pos[o]) * f,
        spine.pos[o + 1] + (spine.pos[q + 1] - spine.pos[o + 1]) * f,
        spine.pos[o + 2] + (spine.pos[q + 2] - spine.pos[o + 2]) * f,
      )
      ..addScaled(_sRight, _side[leg] * _hipWidth[leg]);
  }

  // Vectores de trabajo reutilizados en cada paso (cero basura).
  final List<Vector3> _ideal = [];
  final Vector3 _sHip = Vector3.zero(),
      _sRight = Vector3.zero(),
      _sKnee = Vector3.zero(),
      _sLegDir = Vector3.zero(),
      _sPole = Vector3.zero();

  double _feetHeight() {
    // En el aire de un salto (§4.3.2), sobre el suelo y no sobre las
    // patas recogidas: si no, la cabeza subía con ellas y el cuerpo se
    // empinaba como un canguro (hasta 69°).
    if (feet.isEmpty || _leapT >= 0) return 0;
    var s = 0.0;
    for (final f in feet) {
      final p = f.planted;
      s += ground.heightOf(p.x, p.y, p.z);
    }
    return s / feet.length * (1 - _runSupport);
  }

  /// Corriendo, el lomo se sostiene sobre el suelo bajo él, no sobre los
  /// pies apoyados (§4.3.1, `criaturas.md` §7.3.11): al galope la zancada
  /// es de 3–4 u y los pies quedan hasta 5 u atrás. Medidos contra el
  /// parche de una loma, los que seguían en el llano «estaban arriba» y el
  /// lomo subía hasta 1,5 u: montada, el jinete quedaba despegado de la
  /// silla. 0 al paso (el peso se ve en los pies), 1 desde el trote franco.
  /// Solo montada: suelta, bajando un risco, seguir a los pies la frena.
  double get _runSupport {
    final pl = planner;
    return pl == null || !ridden ? 0 : pl.fastness(velocity.length);
  }

  /// Sostiene cada eslabón a la altura de pie, interpolando entre los
  /// pies de adelante y los de atrás (en una loma el cuerpo se inclina).
  /// Peso al pisar: mientras una pata va en el aire el cuerpo baja un
  /// poco (más a mitad del paso), como un animal que carga el peso.
  /// Corriendo (§4.3.1) el vaivén es menor (la mitad) y, al galope, con
  /// todas las patas en el aire el cuerpo sube un poco: la fase en vuelo.
  double _stepDip() {
    if (feet.isEmpty) return 0;
    var dip = 0.0, up = 0;
    for (final f in feet) {
      dip += math.sin(f.swingProgress * math.pi);
      if (f.swinging) up++;
    }
    final pl = planner;
    final fast = pl == null ? 0.0 : pl.fastness(velocity.length);
    var out = dip / feet.length * _standHeight * (0.06 - 0.03 * fast);
    if (up == feet.length && feet.length > 2 && pl?.gait == Gait.gallop) {
      out -= _standHeight * 0.04;
    }
    return out;
  }

  /// Lo que se hunde el lomo entre la cabeza y el anca por la gravedad
  /// contra el resorte (medido: ~4 % de la pata): se suma a [_standMin].
  double get _standSag => _standMin > 0 ? genome.legLength * 0.04 : 0;

  /// Montada en el suelo, el primer tramo de la columna sale hacia atrás
  /// del frente ([_forward]), con el doblez de siempre: la columna va
  /// atada al rumbo (§20.9.6). Suelta, solo seguía a la cabeza: en una
  /// ladera la silla se corría, el resorte del jinete empujaba la cabeza
  /// hacia atrás y la cadena se plegaba como un remolque en reversa
  /// (Grozis daba vueltas en el lugar, hasta 1682°/s).
  void _tieSpineToHeading(Vector3 up) {
    final tie = ridden && _legged && !_isSwimmer && !airborne;
    spine.useRootDir = tie;
    if (!tie) return;
    final back = _forward - up * _forward.dot(up);
    if (back.length2 < 1e-10) {
      spine.useRootDir = false;
      return;
    }
    back
      ..normalize()
      ..negate();
    spine.rootDir[0] = back.x;
    spine.rootDir[1] = back.y;
    spine.rootDir[2] = back.z;
  }

  void _supportSpine(double dt, Vector3 up) {
    final n = spine.count;
    double avg(int from, int to) {
      var s = 0.0, c = 0;
      // En el aire de un salto (§4.3.2) el cuerpo no se apoya en las
      // patas recogidas; al aterrizar, en donde van a pisar.
      if (_leapT >= 0) return 0;
      for (var l = from; l < to && l < feet.length; l++) {
        final f = feet[l];
        final p = f.swinging && _absorb > 0 ? f.to : f.planted;
        s += ground.heightOf(p.x, p.y, p.z);
        c++;
      }
      return c == 0 ? 0 : s / c;
    }

    final run = 1 - _runSupport;
    final frontH = avg(0, 2) * run,
        hindH = (feet.length > 2 ? avg(2, 4) : avg(0, 2)) * run;
    final lower = switch (gesture) {
      BodyGesture.sit => (double t) => 0.5 * t,
      BodyGesture.sleep || BodyGesture.die => (double t) => 0.75,
      _ => (double t) => 0.0,
    };
    final k = math.min(1.0, 20 * dt);
    for (var i = 1; i < n; i++) {
      final t = i / (n - 1);
      final base = frontH + (hindH - frontH) * t;
      // Peso: al arrancar el anca baja y el pecho sube; al frenar, al
      // revés (lo marca [_surge]).
      final surge =
          -_surge * 0.09 * _standHeight * (2 * t - 1) - _landDip * _standHeight;
      // Nadando (§18.2): el lomo flota a ras del agua.
      final target = _swimming
          ? ground.waterHeight - spine.radii[i] * floatSink
          : base +
                math.max(
                  _standHeight *
                      (1 - lower(t) - tiredness * 0.12) *
                      (1 - (hoofed ? 0.0 : 0.1) * t),
                  _standMin * (1 - lower(t) - tiredness * 0.12) + _standSag,
                ) +
                surge;
      final o = i * 3;
      final h = spine.heightAt(ground, i);
      // El vientre dibujado nunca dentro del suelo (§4.7.1).
      final floor = spine.radii[i] * bellyFlat + 0.01;
      // Nadando, el agua es un nivel: en vertical (§7.3.8). Subir por la
      // normal sube su coseno en vertical.
      var d = _swimming
          ? (target - spine.levelAt(ground, i)) *
                k /
                math.max(0.5, up.dot(ground.waterUp))
          : (math.max(target, floor) - h) * k;
      // El resorte con rapidez acotada, como la cabeza: el suelo que salta
      // de nivel (un escalón de cueva) no lanza el lomo metros en un paso.
      final most = VerletChain.maxGroundLift * dt;
      d = d.clamp(-most, most);
      if (h + d < floor) d = floor - h;
      spine.pos[o] += up.x * d;
      spine.pos[o + 1] += up.y * d;
      spine.pos[o + 2] += up.z * d;
      // Las patas sostienen: se quita la velocidad vertical (si no, la
      // gravedad la acumula y el lomo se hunde).
      final vy =
          (spine.pos[o] - spine.prev[o]) * up.x +
          (spine.pos[o + 1] - spine.prev[o + 1]) * up.y +
          (spine.pos[o + 2] - spine.prev[o + 2]) * up.z;
      spine.prev[o] += up.x * vy;
      spine.prev[o + 1] += up.y * vy;
      spine.prev[o + 2] += up.z * vy;
      // El lomo va con el cuerpo: lo que se mueve distinto de la cabeza se
      // amortigua (si no, al girar el anca se bambolea y la cola latiguea).
      spine.prev[o] += (spine.pos[o] - spine.prev[o] - velocity.x * dt) * 0.5;
      spine.prev[o + 1] +=
          (spine.pos[o + 1] - spine.prev[o + 1] - velocity.y * dt) * 0.5;
      spine.prev[o + 2] +=
          (spine.pos[o + 2] - spine.prev[o + 2] - velocity.z * dt) * 0.5;
    }
  }

  /// Escribe el marco de cada articulación en [out].
  void _writeFrames(Float64List out) {
    final up = ground.normal;
    final sp = genome.species;
    final n = spine.count;
    final right0 = up.cross(_forward)..normalize();
    var j = 0;

    // Desvío lateral del nado (§4.4): A(s)·sin(k·s − ω·t).
    final swims = _isSwimmer || (sp.plan == BodyPlan.quadruped && _inWater());
    final total = spine.restLength;
    double wave(double s) {
      if (!swims || sp.plan == BodyPlan.manta) return 0;
      final amp = genome.size * 0.08 * (s / math.max(1e-6, total));
      return amp *
          math.sin(s / math.max(1e-6, total) * 2 * math.pi - _swimPhase);
    }

    final p = Vector3.zero(), a = Vector3.zero(), b = Vector3.zero();
    var s = 0.0;
    // El cuello sube en arco desde la cruz (`fauna_por_planeta.md` §6):
    // solo en lo dibujado; la columna de la física sigue igual (silla,
    // saltos y giros no cambian).
    _neckS = _neckS < 0 ? _neckLiftNow : _neckS + (_neckLiftNow - _neckS) * 0.08;
    final shoulder = _hipAt.isEmpty ? 0.0 : _hipAt.first;
    double neckAt(int i) {
      if (_neckS == 0 || i >= shoulder) return 0;
      final t = 1 - i / shoulder;
      return _neckS * t * (2 - t);
    }

    for (var i = 0; i < n; i++) {
      p.setValues(spine.pos[i * 3], spine.pos[i * 3 + 1], spine.pos[i * 3 + 2]);
      p.addScaled(up, neckAt(i));
      if (i > 0) s += spine.lengths[i - 1];
      // Adelante: hacia el eslabón anterior (la cabeza).
      if (i == 0) {
        a.setFrom(p);
        b
          ..setValues(spine.pos[3], spine.pos[4], spine.pos[5])
          ..addScaled(up, neckAt(1));
      } else {
        a
          ..setValues(
            spine.pos[(i - 1) * 3],
            spine.pos[(i - 1) * 3 + 1],
            spine.pos[(i - 1) * 3 + 2],
          )
          // El torso (desde la cruz) no se inclina por el cuello.
          ..addScaled(up, i < shoulder ? neckAt(i - 1) : 0);
        b.setFrom(p);
      }
      final fwd = (a - b)..normalize();
      p.addScaled(right0, wave(s));
      // El cuello hace su parte del giro (§4.5.5): el eslabón de la
      // cabeza gira alrededor del siguiente; la cabeza, el resto.
      if (i == 0 && n > 1) {
        final ny = _aim.neckYaw;
        if (ny != 0) {
          _sNeck
            ..setValues(spine.pos[3], spine.pos[4], spine.pos[5])
            ..addScaled(up, neckAt(1));
          _rotAbout(p..sub(_sNeck), up, ny);
          p.add(_sNeck);
          _rotAbout(fwd, up, ny);
        }
        _neckHead.setFrom(p);
      }
      // Respiración: el pecho se infla un poco (lo lleva la escala en Y).
      final breathe = i == 1
          ? 1 + 0.03 * math.sin(_breath * 2 * math.pi * 0.3)
          : 1.0;
      // Curva: el lomo se inclina hacia dentro, más en el medio.
      final lean =
          _bank * (0.5 + 0.5 * math.sin(math.pi * i / math.max(1, n - 1)));
      _frame(
        out,
        j++,
        p,
        fwd,
        _banked(up, right0, lean),
        scaleY: breathe,
        fallbackRight: right0,
      );
    }
    // Cabeza: en el eslabón 0, mirando a donde mira. En reposo sube y
    // baja apenas con la respiración (como las aves).
    p.setFrom(_neckHead);
    final rest = (1 - speed / math.max(0.2, genome.size)).clamp(0.0, 1.0);
    p.addScaled(
      up,
      math.sin(_breath * 2 * math.pi * 0.3) * 0.012 * genome.size * rest,
    );
    // Al pisar, la cabeza acompaña el peso: baja un poco y cabecea.
    final dip = _dipS;
    p.addScaled(up, -dip * 1.2);
    final shake = gesture == BodyGesture.shake
        ? math.sin(_shake * 40) * 0.5 * (1 - _shake / 0.6)
        : 0.0;
    final lookFwd = _lookDir.clone()
      ..addScaled(right0, shake)
      ..addScaled(up, -dip / math.max(1e-6, _standHeight) * 0.5);
    lookFwd.normalize();
    _limitHead(lookFwd, up);
    // Los de pezuña llevan la cabeza un poco gacha: la unión con el
    // cuello queda en ángulo, no en línea (`fauna_por_planeta.md` §6).
    if (hoofed && gesture != BodyGesture.eat) {
      lookFwd
        ..addScaled(up, -hoofNod)
        ..normalize();
    }
    final headUp = _banked(up, right0, _bank * 0.5);
    _frame(out, j++, p, lookFwd, headUp, fallbackRight: right0);
    _headP.setFrom(p);
    _headZ.setFrom(lookFwd);
    _headUp.setFrom(headUp);

    // Colas.
    for (final t in tails) {
      for (var i = 1; i < t.count; i++) {
        p.setValues(t.pos[i * 3], t.pos[i * 3 + 1], t.pos[i * 3 + 2]);
        a.setValues(
          t.pos[(i - 1) * 3],
          t.pos[(i - 1) * 3 + 1],
          t.pos[(i - 1) * 3 + 2],
        );
        // El marco de la cola mira hacia su raíz (como la columna).
        final fwd = (a - p)..normalize();
        _frame(out, j++, p, fwd, up, fallbackRight: right0);
      }
    }

    // Patas: muslo en la cadera, pierna en la rodilla (y caña en el
    // corvejón, la de pezuña).
    for (var l = 0; l < feet.length; l++) {
      final hip = _hip(l, up, _forward, _sHip);
      final hoof = _sHoof..setFrom(feet[l].position);
      final (su, sl, sc) = legShares(threeBone);
      final upper = genome.legLength * su, lower = genome.legLength * sl;
      // La caña: casi vertical apoyada y plegada hacia atrás al levantar
      // el pie (la pezuña se da vuelta). El resto (dos huesos) va de la
      // cadera al corvejón.
      final Vector3 foot;
      if (threeBone) {
        final walk = cannonAngle(feet[l].swingProgress);
        final fold = feet.length == 4 && l < 2 ? airCannonFront : airCannonHind;
        final a = walk + (-fold - walk) * _airFold;
        foot = _sHock
          ..setFrom(hoof)
          ..addScaled(up, genome.legLength * sc * math.cos(a))
          ..addScaled(_forward, -genome.legLength * sc * math.sin(a));
        if (_spread && _airFold > 0) {
          // Con las patas abiertas de la membrana (§20.4), la caña sigue
          // la línea de la pata hacia el costado (vertical sobre la pezuña
          // parecía un poste en la punta de cada pata).
          final along = _sHock2
            ..setFrom(hip)
            ..sub(hoof);
          if (along.length2 > 1e-9) {
            along
              ..normalize()
              ..scale(genome.legLength * sc)
              ..add(hoof)
              ..sub(foot)
              ..scale(_airFold);
            foot.add(along);
          }
        }
      } else {
        foot = hoof;
      }
      // Los huesos no se estiran (`criaturas.md` §5.2.5): si el pie quedó
      // más lejos que la pata, se levanta hacia la cadera.
      final far = foot.distanceTo(hip), most = (upper + lower) * 0.999;
      final least = (upper - lower).abs() * 1.001;
      if (far > most || (far < least && far > 1e-6)) {
        // (Y más cerca que muslo − pierna tampoco cierra: se aleja.)
        final back = 1 - (far > most ? most : least) / far;
        final dx = (hip.x - foot.x) * back;
        final dy = (hip.y - foot.y) * back;
        final dz = (hip.z - foot.z) * back;
        if (threeBone) {
          foot.setValues(foot.x + dx, foot.y + dy, foot.z + dz);
        }
        hoof.setValues(hoof.x + dx, hoof.y + dy, hoof.z + dz);
      }
      // Delanteras doblan hacia atrás; traseras hacia adelante (§4.3).
      final isFront = feet.length == 4 && l < 2;
      // El polo se toma en el plano de la pata (perpendicular a la
      // dirección cadera→pie): así la rodilla no da la vuelta cuando el pie
      // pasa muy adelante o atrás al galope.
      final legRight = up.crossInto(_forward, _sRight);
      final legDir = _sLegDir
        ..setFrom(foot)
        ..sub(hip);
      final sign = isFront ? -1.0 : 1.0;
      final Vector3 pole;
      if (legDir.length2 > 1e-12 && legRight.length2 > 1e-12) {
        legDir.normalize();
        legRight.normalize();
        pole = legDir.crossInto(legRight, _sPole)..scale(sign);
      } else {
        pole = _sPole
          ..setFrom(_forward)
          ..scale(sign);
      }
      final knee = solveTwoBone(hip, foot, upper, lower, pole, _sKnee);
      // La rodilla nunca bajo el suelo.
      final kh = ground.heightOf(knee.x, knee.y, knee.z);
      final minK = genome.legLength * 0.08;
      if (kh < minK) {
        // Sin estirar los huesos más de un 4 % (§5.2.5): lo que no se
        // puede subir se queda.
        var rise = minK - kh;
        knee.addScaled(up, rise);
        for (var t = 0; t < 5; t++) {
          if (knee.distanceTo(hip) <= upper * 1.04 &&
              knee.distanceTo(foot) <= lower * 1.04) {
            break;
          }
          final less = t == 4 ? rise : rise * 0.5;
          knee.addScaled(up, -less);
          rise -= less;
        }
      }
      _boneFrame(out, j++, hip, knee, _forward);
      _boneFrame(out, j++, knee, foot, _forward);
      if (threeBone) _boneFrame(out, j++, foot, hoof, _forward);
    }

    // Alas de manta: ola de adelante hacia atrás (§4.4).
    if (sp.plan == BodyPlan.manta) {
      final c = spine.point(1);
      final fwd = (spine.point(0) - spine.point(2))..normalize();
      final right = up.cross(fwd)..normalize();
      final span = genome.size * 0.55;
      final calm = (speed / math.max(0.3, genome.size)).clamp(0.25, 1.0);
      for (final side in [-1.0, 1.0]) {
        for (var i = 1; i <= 3; i++) {
          final x = i / 3;
          final lift =
              math.sin(_swimPhase * 0.6 - x * 1.8) * span * 0.35 * x * calm;
          final q = c.clone()
            ..addScaled(right, side * span * x)
            ..addScaled(up, lift)
            ..addScaled(fwd, -span * 0.15 * x);
          _frame(out, j++, q, fwd, up);
        }
      }
    }

    if (sp.wings && sp.plan != BodyPlan.manta) j = _writeWings(out, j, up);
    if (sp.glidePart == GlidePart.ribSail) j = _writeSail(out, j, up);

    if (sp.ears != EarStyle.none) {
      _writeEars(out, j);
      j += 2;
    }
    if (j + 2 <= joints.length) _writeEyes(out, j);
    if (_fallen > 0) _rollOver(out, up, right0);
  }

  /// Cuánto cayó de lado (0–1): sube con [BodyGesture.die].
  double _fallen = 0;

  /// Ángulo de la caída de lado (rad): casi acostado del todo.
  static const fallAngle = 1.4;

  /// Muerta: el cuerpo entero (patas incluidas) gira sobre su costado
  /// alrededor de una línea en el suelo, al lado del lomo. Solo el dibujo;
  /// la física queda echada (como dormida).
  void _rollOver(Float64List out, Vector3 up, Vector3 right) {
    final e = _fallen * _fallen * (3 - 2 * _fallen);
    final ang = fallAngle * e;
    final c = spine.point(spine.count ~/ 2);
    final h = ground.heightOf(c.x, c.y, c.z);
    var r = 0.0;
    for (final x in spine.radii) {
      r = math.max(r, x);
    }
    // El eje: en el suelo, bajo el costado hacia el que cae (el giro
    // lleva el lomo hacia −right).
    final pivot = c.clone()
      ..addScaled(up, -h)
      ..addScaled(right, -r);
    final axis = _forward.clone()..normalize();
    final q = Quaternion.axisAngle(axis, -ang);
    final v = Vector3.zero();
    for (var j = 0; j < joints.length; j++) {
      final o = j * 12;
      v
        ..setValues(out[o], out[o + 1], out[o + 2])
        ..sub(pivot);
      q.rotate(v);
      v.add(pivot);
      out[o] = v.x;
      out[o + 1] = v.y;
      out[o + 2] = v.z;
      for (var k = 3; k < 12; k += 3) {
        v.setValues(out[o + k], out[o + k + 1], out[o + k + 2]);
        q.rotate(v);
        out[o + k] = v.x;
        out[o + k + 1] = v.y;
        out[o + k + 2] = v.z;
      }
    }
  }

  /// Cuánto abre las alas de plumas (0 plegadas, 1 abiertas), su fase de
  /// batido y la fuerza del batido de ahora (0 quietas, 1 a tope; solo
  /// las que vuelan con jinete).
  double _wingOpen = 0, _wingPhase = 0, _flapAmp = 0;

  /// La fuerza del batido la da quien la monta volando (`criaturas.md`
  /// §17.13.1, portado de 61528a68): el empuje de la física sobre el
  /// aletazo (0 planeando, 1 recién aleteó). −1: la suya (sola en el aire,
  /// 0,7).
  double flapDrive = -1;

  void _stepWings(double dt) {
    final flier = genome.species.fliesMounted;
    final rel = speed / math.max(0.2, genome.legLength);
    var want = rel > 1.8 ? 0.8 : (rel > 0.8 ? 0.35 : 0.05);
    // La que vuela montada, en el suelo, plegadas: no le pegan al jinete.
    if (flier && ridden) want = 0;
    if (gesture == BodyGesture.shake || airborne || gliding) want = 1;
    _wingOpen += (want - _wingOpen) * (1 - math.exp(-(flier ? 3 : 4) * dt));
    _wingGlide += ((gliding ? 1.0 : 0.0) - _wingGlide) * (1 - math.exp(-5 * dt));
    if (flier) {
      final drive = flapDrive >= 0 ? flapDrive : (airborne ? 0.7 : 0.25);
      _flapAmp += (drive - _flapAmp) * (1 - math.exp(-4 * dt));
      // Aletazos lentos y fuertes (~1 por segundo batiendo a tope).
      _wingPhase += dt * (0.3 + 0.9 * _flapAmp);
    } else {
      _wingPhase += dt * (1.2 + 3 * _wingOpen) * (1 - 0.8 * _wingGlide);
    }
  }

  /// Montada planeando (`criaturas.md` §17.13): las alas abiertas y casi
  /// quietas, sosteniendo el planeo. Lo prende quien la monta.
  bool gliding = false;
  double _wingGlide = 0;

  /// Cuánto planea con las alas abiertas (0–1, suave).
  double get glideAmount => _wingGlide;

  /// Cuánto va por el aire (0–1, suave, `criaturas.md` §4.3.4): lo que se
  /// endereza el jinete. No sigue a [glideAmount]: volando, «planea» se
  /// prende y apaga entre aletazos y el jinete cabeceaba ~27° dos veces
  /// por segundo; y las de membrana o vela no tienen alas que lo muevan.
  double get airAmount => _airSit;
  double _airSit = 0;

  /// Ancho de un ala (u), de la raíz a la punta. Las cuadrúpedas que
  /// planean o vuelan (§17.13) tienen alas que sostendrían su cuerpo: antes
  /// eran 0,85 × el tamaño («alas chiquitas» que no servían de nada).
  /// Las que vuelan con jinete (§17.13.1): 1,45 × el largo del cuerpo,
  /// alas que levantarían su peso (envergadura ~3 ×).
  double get wingSpan => genome.species.fliesMounted
      ? 1.45 * genome.spineLength
      : genome.size * (genome.species.plan == BodyPlan.biped ? 1.1 : 1.55);

  /// Tramos del ala de volador (× [wingSpan]): brazo y antebrazo; la mano
  /// con las primarias es el resto.
  static const armShare = 0.28, foreShare = 0.30;

  /// El ala de volador (§17.13.1) en los marcos de sus tres articulaciones:
  /// cada vértice es (tramo 0 brazo, 1 antebrazo, 2 mano; a lo largo del
  /// tramo; hacia el borde de atrás), en u para un ala de [span] u. Lo
  /// usan la malla y la prueba de que plegada no atraviesa al jinete.
  /// [WingTri.shade]: 0 cobertera, 1 secundaria, 2 primaria.
  static List<WingTri> wingLayout(double span, {bool reduced = false}) {
    final a = armShare * span, f = foreShare * span;
    final cR = 0.22 * span, cE = 0.26 * span, cW = 0.2 * span;
    final out = <WingTri>[];
    void quad(
      int seg,
      (double, double) p0,
      (double, double) p1,
      (double, double) p2,
      (double, double) p3,
      int shade, [
      int k = 0,
    ]) {
      out
        ..add(
          WingTri(
            [(seg, p0.$1, p0.$2), (seg, p1.$1, p1.$2), (seg, p2.$1, p2.$2)],
            shade,
            k,
          ),
        )
        ..add(
          WingTri(
            [(seg, p0.$1, p0.$2), (seg, p2.$1, p2.$2), (seg, p3.$1, p3.$2)],
            shade,
            k,
          ),
        );
    }

    // Brazo: coberteras del hombro al codo, todo el ancho.
    quad(0, (0, 0), (a, 0), (a, cE), (0, cR), 0);
    // Antebrazo: coberteras adelante y secundarias atrás, encimadas, con
    // las puntas sueltas (el borde de atrás dentado).
    quad(1, (0, 0), (f, 0), (f, 0.5 * cW), (0, 0.5 * cE), 0);
    final n2 = reduced ? 4 : 7;
    for (var k = 0; k < n2; k++) {
      final z0 = f * k / n2, z1 = f * math.min(1.0, (k + 1.3) / n2);
      double chord(double z) => cE + (cW - cE) * (z / f);
      final zt = (z0 + z1) * 0.5;
      quad(
        1,
        (z0, 0.35 * chord(z0)),
        (z1, 0.35 * chord(z1)),
        (z1 - 0.012 * span, chord(z1)),
        (z0 + 0.012 * span, chord(z0) + 0.02 * span),
        1,
        k,
      );
      out.add(
        WingTri(
          [
            (1, z1 - 0.012 * span, chord(z1)),
            (1, zt, chord(zt) + 0.045 * span),
            (1, z0 + 0.012 * span, chord(z0) + 0.02 * span),
          ],
          1,
          k,
        ),
      );
    }
    // Mano: coberteras y primarias en abanico, las de afuera largas.
    quad(
      2,
      (0, 0),
      (0.13 * span, 0),
      (0.07 * span, 0.15 * span),
      (0, 0.9 * cW),
      0,
    );
    final n3 = reduced ? 4 : 7;
    for (var k = 0; k < n3; k++) {
      final t = k / (n3 - 1);
      final zb = (0.12 * (1 - t) + 0.01) * span;
      final xb = (0.02 + 0.15 * t) * span;
      final zt = 0.42 * (1 - 0.4 * t) * span;
      final xt = (0.03 + 0.22 * t) * span;
      final wb = 0.035 * span, wt = 0.024 * span;
      // Perpendicular a la pluma, en el plano del ala.
      final dz = zt - zb, dx = xt - xb;
      final l = math.sqrt(dz * dz + dx * dx);
      final nz = -dx / l, nx = dz / l;
      quad(
        2,
        (zb - nz * wb, xb - nx * wb),
        (zb + nz * wb, xb + nx * wb),
        (zt + nz * wt, xt + nx * wt),
        (zt - nz * wt, xt - nx * wt),
        2,
        k,
      );
      out.add(
        WingTri(
          [
            (2, zt + nz * wt, xt + nx * wt),
            (2, zt + dz / l * wt * 1.6, xt + dx / l * wt * 1.6),
            (2, zt - nz * wt, xt - nx * wt),
          ],
          2,
          k,
        ),
      );
    }
    return out;
  }

  /// Los triángulos del ala de volador de [side] (−1 izquierda, 1 derecha)
  /// en los marcos [f] (los del cuerpo o los dibujados), en el mundo.
  List<(Vector3, Vector3, Vector3)> wingTriangles(int side, Float64List f) {
    final ids = [
      for (var k = 0; k < joints.length; k++)
        if (joints[k].kind == JointKind.wing && joints[k].side == side) k,
    ];
    if (ids.length < 3) return const [];
    Vector3 at((int, double, double) v) {
      final o = ids[v.$1] * 12, x = v.$3 * side, z = v.$2;
      return Vector3(
        f[o] + f[o + 3] * x + f[o + 9] * z,
        f[o + 1] + f[o + 4] * x + f[o + 10] * z,
        f[o + 2] + f[o + 5] * x + f[o + 11] * z,
      );
    }

    return [
      for (final t in wingLayout(wingSpan, reduced: reduced))
        (at(t.v[0]), at(t.v[1]), at(t.v[2])),
    ];
  }

  /// Lo más ancho del torso (u): plegadas, las alas van por afuera.
  late final double _torsoR = spine.radii.fold(0.0, math.max);

  /// Alas de plumas (§16.3): plegadas sobre el lomo respiran; al trotar
  /// se entreabren, al galopar baten despacio y al sacudirse se abren.
  int _writeWings(Float64List out, int j, Vector3 up) {
    final sp = genome.species;
    final n = spine.count;
    final at = sp.plan == BodyPlan.serpent
        ? math.min(2, n - 1)
        : math.min(1, n - 1);
    final c = spine.point(at);
    final fwd = _wF
      ..setFrom(spine.point(math.max(0, at - 1)))
      ..sub(spine.point(math.min(n - 1, at + 1)));
    if (fwd.length2 < 1e-12) fwd.setFrom(_forward);
    fwd.normalize();
    final right = _wR;
    up.crossInto(fwd, right).normalize();
    final r = spine.radii[at];
    if (sp.fliesMounted) return _writeFlierWings(out, j, up, c, fwd, right, r);
    final flap = math.sin(_wingPhase * 2 * math.pi) *
        0.45 *
        _wingOpen *
        (1 - 0.85 * _wingGlide);
    final breath = math.sin(_breath * 1.3) * 0.03;
    final span = wingSpan;
    final ang = 0.15 + flap;
    for (var e = 0; e < 2; e++) {
      final side = e == 0 ? -1.0 : 1.0;
      final root = _wRoot
        ..setFrom(c)
        ..addScaled(right, side * r * 0.7)
        ..addScaled(up, r * 0.7);
      // Plegada: hacia atrás, apoyada en el flanco como la de un ave (se
      // lee de lado, `fauna_por_planeta.md` §6); abierta: hacia el lado.
      final folded = _wFold
        ..setFrom(fwd)
        ..negate()
        ..addScaled(right, side * 0.3)
        ..addScaled(up, 0.05 + breath)
        ..normalize();
      final open = _wOpen
        ..setZero()
        ..addScaled(right, side * math.cos(ang))
        ..addScaled(up, math.sin(ang))
        ..normalize();
      final dir = _wDir
        ..setZero()
        ..addScaled(folded, 1 - _wingOpen)
        ..addScaled(open, _wingOpen)
        ..normalize();
      // El borde de atrás del ala: plegada cae por el flanco (la «arriba»
      // del marco mira hacia el cuerpo), abierta queda horizontal.
      final ref = _wRef
        ..setFrom(up)
        ..addScaled(right, -side * 0.4 * (1 - _wingOpen))
        ..normalize();
      _frame(out, j++, root, dir, ref, fallbackRight: right);
      final elbow = _wElbow
        ..setFrom(root)
        ..addScaled(dir, span * 0.45);
      final tipDir = _wTip
        ..setFrom(dir)
        ..addScaled(up, -0.25 * _wingOpen)
        ..addScaled(fwd, -0.15 * _wingOpen)
        ..normalize();
      _frame(out, j++, elbow, tipDir, ref, fallbackRight: right);
    }
    return j;
  }

  /// Alas de volador (§17.13.1, portadas de 61528a68). Plegadas, como un
  /// manto sobre el flanco: el brazo atrás y abajo, el antebrazo adelante
  /// y la mano atrás hasta la grupa, la cara afuera y por debajo de los
  /// pies del jinete. Abiertas, hacia el lado; batiendo, la mano
  /// retrasada y la bajada más rápida que la subida.
  int _writeFlierWings(
    Float64List out,
    int j,
    Vector3 up,
    Vector3 c,
    Vector3 fwd,
    Vector3 right,
    double r,
  ) {
    final o = _wingOpen;
    final amp = (0.06 + 0.7 * _flapAmp) * o * (1 - 0.85 * _wingGlide);
    double beat(double lag) {
      final p = (_wingPhase - lag) * 2 * math.pi;
      return math.sin(p + 0.45 * math.sin(p));
    }

    final breath = math.sin(_breath * 1.3) * 0.02;
    final span = wingSpan;
    final a = armShare * span, fl = foreShare * span;
    final big = math.max(r, _torsoR);
    const rootUp = 25 * math.pi / 180, elbowUp = 8 * math.pi / 180;
    for (var e = 0; e < 2; e++) {
      final side = e == 0 ? -1.0 : 1.0;
      final out1 = _wOut
        ..setFrom(right)
        ..scale(side);
      // Hombro: abierta, sobre la cruz; plegada, al costado del hombro.
      final root = _wRoot
        ..setFrom(c)
        ..addScaled(out1, (0.55 * o + 1.02 * math.cos(rootUp) * (1 - o)) * r)
        ..addScaled(up, (0.75 * o + math.sin(rootUp) * (1 - o)) * r);
      // Plegada: el codo atrás, por afuera del flanco y algo abajo.
      final lat = big * 1.1 * math.cos(elbowUp) - r * 1.02 * math.cos(rootUp);
      final dv = big * math.sin(elbowUp) - r * math.sin(rootUp) + breath * r;
      final back = math.sqrt(math.max(0.0, a * a - lat * lat - dv * dv));
      final arm = _dir(_wA, fwd, -back, out1, lat, up, dv);
      final fore = _dir(_wB, fwd, 1, out1, 0.05, up, -0.08);
      final hand = _dir(_wC, fwd, -1, out1, 0.06, up, -0.1);
      final t1 = 0.12 + amp * beat(0), t2 = 0.12 + amp * 1.05 * beat(0.06);
      final t3 = 0.08 + amp * 1.2 * beat(0.14);
      _blend(arm, _open(_wD, out1, up, fwd, t1, 0.18), o);
      _blend(fore, _open(_wD, out1, up, fwd, t2, 0.04), o);
      _blend(hand, _open(_wD, out1, up, fwd, t3, -0.22), o);
      // La cara del ala: abierta, arriba; plegada, afuera (las plumas
      // cuelgan hacia el vientre).
      final faceIn = _wE
        ..setFrom(out1)
        ..scale(-(1 - o))
        ..addScaled(up, o);
      final faceOut = _wG
        ..setFrom(out1)
        ..scale(1 - o)
        ..addScaled(up, o);
      // Plegadas, las plumas se encogen una sobre otra: un haz angosto con
      // las primarias atrás, no una tabla.
      final narrow = 0.18 + 0.82 * o, fan = 0.45 + 0.55 * o;
      _frame(out, j++, root, arm, faceIn.normalized(),
          scaleX: narrow, fallbackRight: right);
      final elbow = _wElbow
        ..setFrom(root)
        ..addScaled(arm, a);
      _frame(out, j++, elbow, fore, faceOut.normalized(),
          scaleX: narrow, fallbackRight: right);
      final wrist = _wTip
        ..setFrom(elbow)
        ..addScaled(fore, fl);
      _frame(out, j++, wrist, hand, faceIn.normalized(),
          scaleX: fan, fallbackRight: right);
    }
    return j;
  }

  /// [into] = adelante × [f] + afuera × [s] + arriba × [u], unitario.
  static Vector3 _dir(
    Vector3 into,
    Vector3 fwd,
    double f,
    Vector3 out,
    double s,
    Vector3 up,
    double u,
  ) => into
    ..setZero()
    ..addScaled(fwd, f)
    ..addScaled(out, s)
    ..addScaled(up, u)
    ..normalize();

  /// Un tramo abierto: hacia afuera, alzado [angle] rad y barrido [sweep]
  /// hacia adelante (− atrás).
  static Vector3 _open(
    Vector3 into,
    Vector3 out,
    Vector3 up,
    Vector3 fwd,
    double angle,
    double sweep,
  ) => into
    ..setZero()
    ..addScaled(out, math.cos(angle))
    ..addScaled(up, math.sin(angle))
    ..addScaled(fwd, sweep)
    ..normalize();

  /// [folded] pasa a ser la mezcla con [open] según [o] (unitario).
  static void _blend(Vector3 folded, Vector3 open, double o) {
    folded
      ..scale(1 - o)
      ..addScaled(open, o)
      ..normalize();
  }

  final Vector3 _wOut = Vector3.zero(),
      _wA = Vector3.zero(),
      _wB = Vector3.zero(),
      _wC = Vector3.zero(),
      _wD = Vector3.zero(),
      _wE = Vector3.zero(),
      _wG = Vector3.zero();

  // Sin basura en el paso fijo (alas).
  final Vector3 _wF = Vector3.zero(),
      _wR = Vector3.zero(),
      _wRoot = Vector3.zero(),
      _wFold = Vector3.zero(),
      _wOpen = Vector3.zero(),
      _wDir = Vector3.zero(),
      _wRef = Vector3.zero(),
      _wElbow = Vector3.zero(),
      _wTip = Vector3.zero();

  final Vector3 _headP = Vector3.zero(),
      _headZ = Vector3(0, 0, 1),
      _headUp = Vector3(0, 1, 0);

  /// [up] inclinado [angle] rad hacia [right] (la curva).
  static Vector3 _banked(Vector3 up, Vector3 right, double angle) {
    if (angle.abs() < 1e-5) return up;
    return (up * math.cos(angle) + right * math.sin(angle))..normalize();
  }

  /// Marcos de las orejas: en su base sobre el cráneo, girados por sus
  /// resortes (hacia atrás y hacia afuera).
  void _writeEars(Float64List out, int j) {
    final r = headRadius;
    final z = _headZ;
    final x = _headUp.cross(z)..normalize();
    final y = z.cross(x)..normalize();
    for (var e = 0; e < 2; e++) {
      final side = e == 0 ? -1.0 : 1.0;
      final base =
          _headP + x * (side * r * 0.5) + y * (r * 0.72) - z * (r * 0.1);
      // Hacia atrás: gira alrededor de X; hacia afuera: alrededor de Z.
      final b = _earBack[e], o = _earOut[e] * side;
      final cb = math.cos(b), sb = math.sin(b);
      final y1 = y * cb - z * sb, z1 = z * cb + y * sb;
      final co = math.cos(o), so = math.sin(o);
      final y2 = y1 * co + x * so;
      final x2 = z1.cross(y2)..normalize();
      final o12 = (j + e) * 12;
      out[o12] = base.x;
      out[o12 + 1] = base.y;
      out[o12 + 2] = base.z;
      out[o12 + 3] = -x2.x;
      out[o12 + 4] = -x2.y;
      out[o12 + 5] = -x2.z;
      out[o12 + 6] = y2.x;
      out[o12 + 7] = y2.y;
      out[o12 + 8] = y2.z;
      out[o12 + 9] = z1.x;
      out[o12 + 10] = z1.y;
      out[o12 + 11] = z1.z;
    }
  }

  /// Radio del cráneo (u): la malla y los marcos usan el mismo.
  double get headRadius => spine.radii[0] * 1.15 * genome.headScale;

  /// Cuánto se hunde el globo del ojo en el cráneo y su cuenca (× radio
  /// del ojo; §4.5.3). El 2026-12-07 el globo asomaba 0,65 radios y aún
  /// se veían «fuera de la cuenca, disturbantes» (dueño, 0.5.4): ahora
  /// asoma 0,3 y la cuenca, un aro apenas más ancho que el ojo, 0,25.
  static const eyeSink = 0.7, socketSink = 0.95, socketScale = 1.2;

  /// El párpado de arriba (× radio del ojo): una faceta de piel que tapa
  /// el tercio de arriba del globo y le da mirada (§4.5.3).
  static const lidRise = 0.75, lidHeight = 0.55, lidSink = 0.5;

  /// Tamaño del ojo (× radio del cráneo): bípedas y las demás.
  static const eyeBiped = 0.22, eyeOther = 0.15;

  /// Dónde va el ojo de [side] en el marco de la cabeza (§4.5.3), con
  /// cráneo de radio [r]: el centro del iris, la normal del cráneo ahí, el
  /// radio del ojo y hacia dónde mira la pupila en reposo ([gaze]: casi
  /// al frente, no hacia afuera, para que no se vea virola). La malla y
  /// el marco del ojo usan lo mismo.
  static ({
    Vector3 center,
    Vector3 normal,
    Vector3 onSkull,
    double radius,
    Vector3 gaze,
  })
  eyeSpot(CreatureGenome g, double r, double side) {
    final er =
        r *
        (g.species.plan == BodyPlan.biped ? eyeBiped : eyeOther) *
        g.eyeScale;
    final skullC = Vector3(0, r * 0.08, 0);
    final skullR = Vector3(r * 0.92, r * 0.86, r * 1.0);
    final d = Vector3(side * 0.62, 0.34, 0.7)..normalize();
    final onSkull = Vector3(
      skullC.x + d.x * skullR.x,
      skullC.y + d.y * skullR.y,
      skullC.z + d.z * skullR.z,
    );
    final n = Vector3(d.x / skullR.x, d.y / skullR.y, d.z / skullR.z)
      ..normalize();
    final gaze = (n * 0.35 + Vector3(0, 0.05, 1) * 0.65)..normalize();
    return (
      center: onSkull - n * (er * eyeSink),
      normal: n,
      onSkull: onSkull,
      radius: er,
      gaze: gaze,
    );
  }

  // ── Ojos: parpadeo y mirada (§4.5.3) ────────────────────────────────

  /// Tope de articulaciones por criatura (§10.2).
  static const maxJoints = 64;

  /// Lo que miran los ojos sin girar la cabeza (el jugador cerca). Si hay
  /// [lookTarget], miran eso.
  Vector3? gazeTarget;

  /// Apertura del párpado (0 cerrado, 1 abierto) y giro de los ojos.
  double eyeOpen = 1;

  /// A gusto (s que le quedan): la acariciaron y entorna los ojos
  /// (§17.10.5).
  double pleased = 0;
  double _blinkIn = 1.5, _blinkT = -1, _eyeYaw = 0, _eyePitch = 0;
  double _saccadeIn = 1, _sacYaw = 0, _sacPitch = 0;
  bool _doubleBlink = false;

  static const blinkTime = 0.16;

  // Sin basura en el paso fijo.
  final Vector3 _eyeTo = Vector3.zero(),
      _eyeX = Vector3.zero(),
      _eyeY = Vector3.zero();

  void _stepEyes(double dt) {
    if (dt <= 0) return;
    // Parpadeo: cada 2–6 s, a veces doble.
    _blinkIn -= dt;
    if (_blinkT < 0 && _blinkIn <= 0) {
      _blinkT = 0;
      _blinkIn = _doubleBlink ? 0.22 : 2 + _rand() * 4;
      _doubleBlink = !_doubleBlink && _rand() < 0.2;
    }
    var blink = 0.0;
    if (_blinkT >= 0) {
      _blinkT += dt;
      final t = _blinkT / blinkTime;
      blink = t < 0.4 ? t / 0.4 : math.max(0.0, 1 - (t - 0.4) / 0.6);
      if (t >= 1) _blinkT = -1;
    }
    // Dormida, cerrados; comiendo, entornados; cansada, caídos.
    final rest = switch (gesture) {
      BodyGesture.sleep || BodyGesture.die => 0.05,
      BodyGesture.eat => 0.55,
      _ => 1.0 - 0.4 * tiredness,
    };
    if (pleased > 0) pleased = math.max(0.0, pleased - dt);
    final want = (pleased > 0 ? math.min(rest, 0.3) : rest) * (1 - blink);
    eyeOpen += (want - eyeOpen) * math.min(1.0, (want < eyeOpen ? 40 : 14) * dt);

    // Mirada: a lo que mira la cabeza, al jugador, o saltitos en reposo.
    final target = lookTarget ?? gazeTarget;
    var yaw = 0.0, pitch = 0.0;
    if (target != null) {
      final to = _eyeTo
        ..setFrom(target)
        ..sub(_headP);
      final x = _eyeX;
      _headUp.crossInto(_headZ, x).normalize();
      final y = _eyeY;
      _headZ.crossInto(x, y).normalize();
      final fz = to.dot(_headZ);
      yaw = math.atan2(to.dot(x), math.max(1e-6, fz.abs()));
      pitch = math.atan2(to.dot(y), math.max(1e-6, fz.abs()));
    } else {
      _saccadeIn -= dt;
      if (_saccadeIn <= 0) {
        _saccadeIn = 0.6 + _rand() * 1.8;
        _sacYaw = (_rand() * 2 - 1) * 0.25;
        _sacPitch = (_rand() * 2 - 1) * 0.12;
      }
      yaw = _sacYaw;
      pitch = _sacPitch;
    }
    yaw = yaw.clamp(-0.45, 0.45);
    pitch = pitch.clamp(-0.25, 0.25);
    // Los ojos son rápidos: casi un salto, pero sin teletransportarse.
    final k = math.min(1.0, 18 * dt);
    _eyeYaw += (yaw - _eyeYaw) * k;
    _eyePitch += (pitch - _eyePitch) * k;
  }

  /// Marcos de los ojos: la base de la cabeza en el centro del iris,
  /// girada por la mirada y aplastada en Y por el párpado.
  void _writeEyes(Float64List out, int j) {
    final h = _headIndex * 12;
    final px = out[h], py = out[h + 1], pz = out[h + 2];
    final xx = out[h + 3], xy = out[h + 4], xz = out[h + 5];
    final yx = out[h + 6], yy = out[h + 7], yz = out[h + 8];
    final zx = out[h + 9], zy = out[h + 10], zz = out[h + 11];
    final cy = math.cos(_eyeYaw), sy = math.sin(_eyeYaw);
    final cp = math.cos(_eyePitch), spp = math.sin(_eyePitch);
    // Giro sobre Y (Z hacia X con yaw > 0) y luego sobre X (Z hacia Y
    // con pitch > 0), como se mide en [_stepEyes].
    final x1x = xx * cy - zx * sy, x1y = xy * cy - zy * sy;
    final x1z = xz * cy - zz * sy;
    final z1x = zx * cy + xx * sy, z1y = zy * cy + xy * sy;
    final z1z = zz * cy + xz * sy;
    final z2x = z1x * cp + yx * spp, z2y = z1y * cp + yy * spp;
    final z2z = z1z * cp + yz * spp;
    final y2x = yx * cp - z1x * spp, y2y = yy * cp - z1y * spp;
    final y2z = yz * cp - z1z * spp;
    final open = math.max(0.06, eyeOpen);
    for (var e = 0; e < 2; e++) {
      final c = _eyeLocal[e];
      final o = (j + e) * 12;
      out[o] = px + xx * c.x + yx * c.y + zx * c.z;
      out[o + 1] = py + xy * c.x + yy * c.y + zy * c.z;
      out[o + 2] = pz + xz * c.x + yz * c.y + zz * c.z;
      out[o + 3] = x1x;
      out[o + 4] = x1y;
      out[o + 5] = x1z;
      out[o + 6] = y2x * open;
      out[o + 7] = y2y * open;
      out[o + 8] = y2z * open;
      out[o + 9] = z2x;
      out[o + 10] = z2y;
      out[o + 11] = z2z;
    }
  }

  late final List<Vector3> _eyeLocal = [
    for (final side in [-1.0, 1.0]) eyeSpot(genome, headRadius, side).center,
  ];

  late final int _headIndex = joints.indexWhere(
    (q) => q.kind == JointKind.head,
  );

  bool _inWater() {
    final c = center;
    return ground.waterHeight > 0 &&
        ground.heightOf(c.x, c.y, c.z) < ground.waterHeight;
  }

  /// Marco con Z = [fwd], Y lo más cerca posible de [up], X = Y × Z.
  static void _frame(
    Float64List out,
    int j,
    Vector3 p,
    Vector3 fwd,
    Vector3 up, {
    double scaleY = 1,
    double scaleX = 1,
    Vector3? fallbackRight,
  }) {
    var x = up.cross(fwd);
    if (x.length2 < 1e-4) {
      // Casi vertical: se usa la derecha del cuerpo (nunca se da vuelta).
      x = fallbackRight?.clone() ?? Vector3(1, 0, 0);
    }
    x.normalize();
    final y = fwd.cross(x)..normalize();
    final o = j * 12;
    out[o] = p.x;
    out[o + 1] = p.y;
    out[o + 2] = p.z;
    out[o + 3] = x.x * scaleX;
    out[o + 4] = x.y * scaleX;
    out[o + 5] = x.z * scaleX;
    out[o + 6] = y.x * scaleY;
    out[o + 7] = y.y * scaleY;
    out[o + 8] = y.z * scaleY;
    out[o + 9] = fwd.x;
    out[o + 10] = fwd.y;
    out[o + 11] = fwd.z;
  }

  /// Marco de un hueso de pata: Y apunta del extremo al origen (hacia
  /// arriba en reposo), Z hacia adelante del cuerpo.
  static void _boneFrame(
    Float64List out,
    int j,
    Vector3 from,
    Vector3 to,
    Vector3 bodyFwd,
  ) {
    var y = from - to;
    if (y.length2 < 1e-12) y = Vector3(0, 1, 0);
    y.normalize();
    var z = bodyFwd - y * bodyFwd.dot(y);
    if (z.length2 < 1e-10) z = Vector3(0, 0, 1);
    z.normalize();
    final x = y.cross(z)..normalize();
    final o = j * 12;
    out[o] = from.x;
    out[o + 1] = from.y;
    out[o + 2] = from.z;
    out[o + 3] = x.x;
    out[o + 4] = x.y;
    out[o + 5] = x.z;
    out[o + 6] = y.x;
    out[o + 7] = y.y;
    out[o + 8] = y.z;
    out[o + 9] = z.x;
    out[o + 10] = z.y;
    out[o + 11] = z.z;
  }

  static Vector3 _tangent(Vector3 v, Vector3 up) {
    final t = v - up * v.dot(up);
    if (t.length2 < 1e-10) {
      return (up.cross(Vector3(1, 0, 0)).length2 > 1e-6
              ? up.cross(Vector3(1, 0, 0))
              : up.cross(Vector3(0, 0, 1)))
          .normalized();
    }
    return t.normalized();
  }

  Vector3? _steer;

  /// Lo que giró el frente en este paso (rad, + a la derecha).
  double _yawStep = 0;

  /// Lo pedido, dentro del cono [walkCone] alrededor del frente (§4.5.6).
  /// Fuera de él va por el borde del cono y más lento: a 180° avanza al
  /// 20 %, así traza una curva corta en vez de recular o patinar de lado.
  Vector3 _turnFirst(Vector3 want, Vector3 up) {
    final l = want.length;
    if (l < 1e-6) return want;
    // El frente, sobre la loma: a nivel, en una de más de 34° el rumbo
    // caía fuera del cono y el cuerpo se torcía (§5.2.5).
    final front = _tangent(_forward, up);
    final c = want.dot(front) / l;
    if (c >= math.cos(walkCone)) return want;
    final side = up.cross(front);
    final s = want.dot(side) >= 0 ? 1.0 : -1.0;
    final k = math.max(0.2, (1 + c) * 0.5) * l;
    return (front * math.cos(walkCone) + side * (s * math.sin(walkCone)))
      ..scale(k);
  }

  /// Quieta: hacia dónde girar el cuerpo si lo que mira pasa el 80 % del
  /// tope de la cabeza; null si no hace falta.
  Vector3? _lookBeyondNeck(Vector3 up) {
    final look = lookTarget;
    if (look == null || !_legged || airborne) return null;
    final d = _tangentKeep(look - center, up);
    if (d.length2 < 1e-6) return null;
    d.normalize();
    final err = math.atan2(up.dot(_forward.cross(d)), _forward.dot(d));
    return err.abs() > lookYawMax * 0.8 ? d : null;
  }

  /// Gira la columna (posición y la anterior, sin meterle velocidad)
  /// [ang] rad alrededor de [up] por su centro (§4.5.6).
  void _pivotSpine(Vector3 up, double ang) {
    final c = center;
    final r = _sPivot;
    for (final arr in [spine.pos, spine.prev]) {
      for (var i = 0; i < spine.count; i++) {
        final k = i * 3;
        r.setValues(arr[k] - c.x, arr[k + 1] - c.y, arr[k + 2] - c.z);
        _rotAbout(r, up, ang);
        arr[k] = c.x + r.x;
        arr[k + 1] = c.y + r.y;
        arr[k + 2] = c.z + r.z;
      }
    }
  }

  final Vector3 _sPivot = Vector3.zero();

  /// Radio mínimo de la esfera de patas (u): ni la más chica pasa por
  /// debajo de una cerca (§4.7.2).
  static const solidFeet = 0.12;

  /// Si algo sólido toca la esfera que envuelve todo el cuerpo (lo
  /// midió el último paso, §4.7.5): entonces se prueban el cuerpo entero
  /// y los pasos.
  bool solidNear = false;

  /// La esfera que envuelve el cuerpo (u, desde el centro): media
  /// columna, las patas y un margen.
  late final double _bodyReach =
      spine.restLength * 0.5 + spine.radii.reduce(math.max) +
      genome.legLength + 0.2;

  /// Saca de lo sólido la columna entera, la cabeza y las patas
  /// (§4.7.2, §4.7.5), solo de lado y sin meterles velocidad (se mueven
  /// la posición y la anterior). Bajo cada eslabón prueba también una
  /// esfera de patas apoyada en el suelo. A la cabeza se le quita la
  /// velocidad que entra: se resbala. Primero, una sola consulta con la
  /// esfera de todo el cuerpo: lejos de todo (lo común) no hace más.
  void _keepOutOfSolids(Vector3 up) {
    final q = solids;
    if (q == null) {
      solidNear = false;
      return;
    }
    solidNear = q(center, _bodyReach) != null;
    if (!solidNear) return;
    final n = spine.count;
    for (var i = 0; i < n; i++) {
      final p = spine.point(i);
      final r = spine.radii[i];
      var push = q(p, r);
      final h = spine.heightAt(ground, i);
      final rl = math.max(r, solidFeet);
      // (La más chica, más baja que eso: la esfera de patas va más alta.)
      if (rl > r || h > rl + 0.02) {
        final low = q(p - up * (h - rl), rl);
        if (low != null) push = push == null ? low : push + low;
      }
      if (push == null) continue;
      // Solo de lado, pero lo que haga falta para salir: si la forma la
      // toca de costado y un poco de arriba (una roca baja bajo el lomo),
      // el lado solo saca una parte; se estira hasta 4 veces.
      final all2 = push.length2;
      push.sub(up * push.dot(up));
      final l2 = push.length2;
      if (l2 < 1e-12) continue;
      push.scale(math.min(4.0, all2 / l2));
      final k = i * 3;
      for (final arr in [spine.pos, spine.prev]) {
        arr[k] += push.x;
        arr[k + 1] += push.y;
        arr[k + 2] += push.z;
      }
      if (i == 0) {
        final nrm = push.normalized();
        final into = velocity.dot(nrm);
        if (into < 0) velocity.addScaled(nrm, -into);
      }
      solidHits++;
    }
    _hipsOutOfSolids(up, q);
    _legsOutOfSolids(up, q);
  }

  /// Las caderas van a los costados de la columna: la punta de una pared
  /// puede quedar entre la columna y una pata (§4.7.5). Si la cadera toca
  /// algo sólido, se corre de lado el eslabón del que cuelga.
  void _hipsOutOfSolids(Vector3 up, SolidPush q) {
    if (feet.isEmpty) return;
    final legR = math.max(0.05, genome.legLength * 0.14) * 1.2;
    for (var l = 0; l < feet.length; l++) {
      final hip = _hip(l, up, _forward, _sHip);
      final push = q(hip, legR);
      if (push == null) continue;
      push.sub(up * push.dot(up));
      if (push.length2 < 1e-12) continue;
      final i = _hipAt[l].round().clamp(0, spine.count - 1);
      final k = i * 3;
      for (final arr in [spine.pos, spine.prev]) {
        arr[k] += push.x;
        arr[k + 1] += push.y;
        arr[k + 2] += push.z;
      }
      solidHits++;
    }
  }

  /// Una pata metida en algo sólido (el pie quedó del otro lado, §4.7.5):
  /// da un paso al suelo bajo su cadera, que está del lado del cuerpo; si
  /// ya iba en el aire (el arco del paso cruzaba la pared), cambia hacia
  /// allí el final del paso.
  void _legsOutOfSolids(Vector3 up, SolidPush q) {
    if (feet.isEmpty) return;
    final legR = math.max(0.05, genome.legLength * 0.14);
    for (var l = 0; l < feet.length; l++) {
      final f = feet[l];
      final hip = _hip(l, up, _forward, _sHip);
      final foot = f.position;
      var inside = false;
      for (final t in const [0.33, 0.72]) {
        _sKnee
          ..setFrom(foot)
          ..sub(hip)
          ..scale(t)
          ..add(hip);
        if (q(_sKnee, t < 0.5 ? legR * 1.2 : legR) != null) {
          inside = true;
          break;
        }
      }
      if (!inside) continue;
      final under = _groundUnder(hip, up);
      if (f.swinging) {
        f.to.setFrom(under);
      } else {
        f.lift(under, 0.12 + 0.04 * genome.legLength, _standHeight * 0.1);
      }
      solidHits++;
    }
  }

  /// El suelo bajo [p] (el de los pies si lo hay; si no, el parche).
  Vector3 _groundUnder(Vector3 p, Vector3 up) {
    final fq = footQuery;
    if (fq != null) return fq(p);
    final h = ground.heightOf(p.x, p.y, p.z);
    return p - up * h;
  }

  /// Dónde apoya el pie [leg] que quiere ir a [target] (§4.7.5): si una
  /// esfera de su caña, apoyada ahí, toca algo sólido, el último punto
  /// libre entre el suelo bajo la cadera y [target] (4 muestras).
  Vector3 _footClear(int leg, Vector3 target, Vector3 up) {
    final q = solids;
    if (q == null || !solidNear) return target;
    final legR = math.max(0.05, genome.legLength * 0.14);
    bool free(Vector3 p) => q(p + up * (legR + 0.02), legR) == null;
    if (free(target)) return target;
    final hip = _hip(leg, up, _forward, Vector3.zero());
    final from = _groundUnder(hip, up);
    var best = from;
    for (final t in const [0.25, 0.5, 0.75]) {
      final p = from + (target - from) * t;
      if (!free(p)) break;
      best = p;
    }
    return best;
  }

  /// Cuánto sobre el centro tiene que dar la consulta del suelo para
  /// leerse como «metida en la roca» (u): la del mundo empieza 0,35 u
  /// arriba, así que más que eso solo sale de adentro de un sólido.
  static const buriedRise = 0.4;

  /// Cuántas veces lo sacó de algo sólido (para las pruebas).
  int solidHits = 0;

  /// La parte tangente de [v], con su largo.
  static Vector3 _tangentKeep(Vector3 v, Vector3 up) => v - up * v.dot(up);

  /// Montada: [v] sobre el plano del suelo ([up], su normal) sin perder
  /// lo que avanza en planta (`criaturas.md` §7.3.11): sube la loma lo que
  /// haga falta. Quitarle la parte de la normal le restaba ×cos² a lo que
  /// avanzaba (0,73 en 31°) y, montada, el cuerpo se atrasaba del jinete
  /// en cada loma.
  Vector3 _alongSlope(Vector3 v, Vector3 up) {
    final r = center..normalize();
    final rn = r.dot(up);
    final flat = v - r * v.dot(r);
    if (rn < 0.5) return _tangentKeep(v, up);
    // Hasta 40°: el parche de un risco no es una loma que subir.
    final rise = (-flat.dot(up) / rn).clamp(-0.84 * flat.length, 0.84 * flat.length);
    return flat..addScaled(r, rise);
  }

  /// Gira el cuerpo hacia [dir] (tangente, unitario; null: deja de girar) con
  /// velocidad angular limitada (§4.6.1): sube con [turnAccel] hasta
  /// [turnTop] / tamaño y frena al llegar, sin pasarse.
  void _turnSmooth(Vector3? dir, Vector3 up, double dt, {double topScale = 1}) {
    if (dir == null) {
      // Quieta: deja de girar (las patas plantadas no la siguen).
      _turnVel = 0;
      return;
    }
    var top = turnTop * topScale / math.max(0.6, genome.size);
    final err = math.atan2(up.dot(_forward.cross(dir)), _forward.dot(dir));
    // El frente no se adelanta a la columna dibujada más de [spineLead]
    // (§4.5.6): si no, las patas giran y el lomo no, y la cabeza queda
    // detrás. Frena antes de llegar al tope, como en la meta.
    var lead = 0.0;
    final leadCheck = _legged && !airborne;
    if (leadCheck) {
      final sd = _tangentKeep(
        spine.point(0) - spine.point(spine.count ~/ 2),
        up,
      );
      if (sd.length2 > 1e-8) {
        sd.normalize();
        lead = math.atan2(up.dot(sd.cross(_forward)), sd.dot(_forward));
        final room = math.max(0.0, spineLead - lead * err.sign);
        top = math.min(top, math.sqrt(2 * turnAccel * room));
      }
    }
    // Busca 20 × el error, pero nunca más de lo que deja frenar a tiempo
    // (ω ≤ √(2·a·|error|)): llega sin pasarse ni pararse de golpe.
    final brake = math.sqrt(2 * turnAccel * err.abs()) + turnAccel * dt * 0.5;
    final want = (err * 20).clamp(-math.min(top, brake), math.min(top, brake));
    final dw = (want - _turnVel).clamp(-turnAccel * dt, turnAccel * dt);
    _turnVel += dw;
    var ang = _turnVel * dt;
    if (ang.sign == err.sign && ang.abs() > err.abs()) {
      ang = err;
      _turnVel = err / math.max(dt, 1e-6) * 0.5;
    }
    // Tope duro, por si la columna se fue de golpe.
    if (leadCheck) {
      final next = lead + ang;
      if (next.abs() > spineLead + 0.15 && next.abs() > lead.abs()) {
        ang = next.sign * math.max(spineLead + 0.15, lead.abs()) - lead;
      }
    }
    if (ang.abs() < 1e-7) return;
    _yawStep += ang;
    final side = up.cross(_forward);
    _forward
      ..scale(math.cos(ang))
      ..addScaled(side, math.sin(ang))
      ..normalize();
  }

  /// Gira [v] (unitario) hacia [target] como mucho [maxAngle] rad.
  /// Gira [v] en su lugar [ang] rad alrededor de [axis] (unitario, mano
  /// derecha: alrededor de arriba, + va hacia la derecha).
  void _rotAbout(Vector3 v, Vector3 axis, double ang) {
    final c = math.cos(ang), sn = math.sin(ang);
    final k = axis.crossInto(v, _sRot);
    final d = axis.dot(v) * (1 - c);
    v
      ..scale(c)
      ..addScaled(k, sn)
      ..addScaled(axis, d);
  }

  final Vector3 _sNeck = Vector3.zero(),
      _sRot = Vector3.zero(),
      _neckHead = Vector3.zero();

  static void _turnToward(Vector3 v, Vector3 target, double maxAngle) {
    final dot = v.dot(target).clamp(-1.0, 1.0);
    final ang = math.acos(dot);
    if (ang <= maxAngle || ang < 1e-6) {
      v.setFrom(target);
      v.normalize();
      return;
    }
    final t = maxAngle / ang;
    v
      ..scale(1 - t)
      ..addScaled(target, t)
      ..normalize();
  }

  static List<double> _resample(List<double> src, int n) {
    if (src.length == n) return src;
    return [
      for (var i = 0; i < n; i++)
        () {
          final t = n == 1 ? 0.0 : i / (n - 1) * (src.length - 1);
          final k = t.floor().clamp(0, src.length - 2);
          final f = t - k;
          return src[k] * (1 - f) + src[k + 1] * f;
        }(),
    ];
  }
}

/// Un triángulo del ala de volador (`criaturas.md` §17.13.1): tres
/// vértices (tramo, a lo largo, hacia atrás) en u, su tono (0 cobertera,
/// 1 secundaria, 2 primaria) y qué pluma es (para alternar el tono).
class WingTri {
  const WingTri(this.v, this.shade, [this.feather = 0]);
  final List<(int, double, double)> v;
  final int shade, feather;
}
