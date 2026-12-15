import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/planet_names.dart';
import 'colossus_kinds.dart';

/// Las medidas del esqueleto de un titán (`colosales.md` §7.1) a escala 1:
/// las de [classic] son las de siempre; cada forma por planeta
/// (`fauna_por_planeta.md` §7) tiene las suyas. Datos puros: viajan a los
/// isolates de la malla y las rutas.
class ColossusDims {
  const ColossusDims({
    this.hipHeight = 70,
    this.hipX = 95,
    this.hipZ = 100,
    this.footX = 128,
    this.upper = 50,
    this.lower = 46,
    this.neckBaseY = 95,
    this.neckBaseZ = 150,
    this.neck = 72,
    this.head = 46,
    this.tailBaseY = 62,
    this.tailBaseZ = -158,
    this.tail = 46,
    this.neckPitch = 0.34,
    this.kneeOut = 1,
    this.spineL = 0,
    this.wave = 0,
    this.waveStill = 0,
    this.finFlap = 0.6,
    this.finReach = 0.92,
    this.finSweep = 0.15,
  });

  static const classic = ColossusDims();

  /// Altura de las caderas (y del origen del cuerpo) en reposo.
  final double hipHeight;

  /// Caderas: x a los lados, z adelante (+) o atrás (−).
  final double hipX, hipZ;

  /// Dónde apoya el pie, hacia afuera de la cadera.
  final double footX;

  /// Muslo y pierna.
  final double upper, lower;

  /// Base del cuello (y, z), su largo y el de la cabeza.
  final double neckBaseY, neckBaseZ, neck, head;

  /// Base de la cola (y, z) y su largo.
  final double tailBaseY, tailBaseZ, tail;

  /// Cuánto sube el cuello (rad; ~20° el de siempre).
  final double neckPitch;

  /// Hacia dónde dobla la rodilla: 1 afuera (tortuga, lagarto); 0 hacia
  /// adelante (patas de columna).
  final double kneeOut;

  /// Sin patas (la serpiente, §7.1): medio largo del lomo (escala 1) por
  /// el que van las 8 vértebras que usan las articulaciones de las patas;
  /// 0: con patas.
  final double spineL;

  /// Ondulación al andar (fracción de [spineL] de amplitud en las
  /// puntas) y la parte del medio que no ondula (fracción de [spineL]:
  /// la meseta del pueblo).
  final double wave, waveStill;

  /// Aletas de mar y cielo: cuánto baten (arriba/abajo) y cuánto se
  /// estiran (1: rectas).
  final double finFlap, finReach;

  /// Cuánto van barridas hacia atrás las aletas del cielo (se leen de
  /// perfil en vez de apuntar a la cámara).
  final double finSweep;

  bool get legless => spineL > 0;

  /// Largo de onda de la ondulación (escala 1).
  double get waveLength => spineL * 1.3;

  /// La z (escala 1) de la vértebra [i] (0 adelante … 7 atrás).
  double spineZ(int i) => spineL * (1 - (2 * i + 1) / 8);

  /// La articulación que lleva un punto del cuerpo en [z] (escala 1): el
  /// cuerpo en la meseta; si no, la vértebra más cercana.
  int spineJoint(double z) {
    if (!legless || z.abs() <= waveStill * spineL) return 0;
    final i = ((1 - z / spineL) * 4 - 0.5).round().clamp(0, 7);
    return 4 + i;
  }

  /// Corrimiento de costado (escala 1) y giro (rad) de la ondulación en
  /// [z] tras andar [travel] (escala 1): una S que corre hacia atrás.
  (double, double) waveAt(double z, double travel) {
    if (wave == 0) return (0, 0);
    final a = (z.abs() / spineL - waveStill) / (1 - waveStill);
    final ramp = a <= 0 ? 0.0 : (a >= 1 ? 1.0 : a * a * (3 - 2 * a));
    final amp = wave * spineL * ramp;
    final k = 2 * math.pi / waveLength;
    final ph = k * (z + travel);
    return (amp * math.sin(ph), math.atan(amp * k * math.cos(ph)));
  }

  Vector3 get neckBase => Vector3(0, neckBaseY, neckBaseZ);
  Vector3 get tailBase => Vector3(0, tailBaseY, tailBaseZ);

  /// El largo de la pata respecto del de siempre (el paso crece con él).
  double get legScale => (upper + lower) / 96;

  @override
  bool operator ==(Object other) =>
      other is ColossusDims &&
      other.hipHeight == hipHeight &&
      other.hipX == hipX &&
      other.hipZ == hipZ &&
      other.footX == footX &&
      other.upper == upper &&
      other.lower == lower &&
      other.neckBaseY == neckBaseY &&
      other.neckBaseZ == neckBaseZ &&
      other.neck == neck &&
      other.head == head &&
      other.tailBaseY == tailBaseY &&
      other.tailBaseZ == tailBaseZ &&
      other.tail == tail &&
      other.neckPitch == neckPitch &&
      other.kneeOut == kneeOut &&
      other.spineL == spineL &&
      other.wave == wave &&
      other.waveStill == waveStill &&
      other.finFlap == finFlap &&
      other.finReach == finReach &&
      other.finSweep == finSweep;

  @override
  int get hashCode => Object.hash(
    hipHeight,
    hipX,
    hipZ,
    footX,
    upper,
    lower,
    neckBaseY,
    neckBaseZ,
    neck,
    head,
    tailBaseY,
    tailBaseZ,
    tail,
    neckPitch,
    kneeOut,
    Object.hash(spineL, wave, waveStill, finFlap, finReach, finSweep),
  );
}

/// Los esqueletos posibles de un titán (`fauna_por_planeta.md` §7), con su
/// rol: caminante, excavador, nadador o volador lento.
enum TitanArchetype {
  /// Caparazón en cúpula sobre patas de columna (la tortuga de siempre).
  shell('caminante de caparazón', TitanRole.walker),

  /// Cuadrúpedo alto que carga un bosque: patas largas, lomo más chato.
  forestBearer('caminante que carga un bosque', TitanRole.walker),

  /// Serpiente de montaña: largo y angosto, patas cortas, cola enorme.
  mountainSerpent('serpiente de montaña', TitanRole.walker),

  /// Excavador: bajo y ancho, cabeza grande y pala, sin cuello.
  digger('excavador', TitanRole.digger),

  /// Cangrejo isla: muy ancho y chato, patas abiertas, sin cuello.
  islandCrab('cangrejo isla', TitanRole.swimmer),

  /// Caracola: caparazón en cono que asoma como un peñón.
  conch('caracola nadadora', TitanRole.swimmer),

  /// Ballena de nubes: larga, cola larga.
  cloudWhale('ballena de nubes', TitanRole.flyer),

  /// Raya del cielo: aletas enormes y lomo bajo.
  skyRay('raya del cielo', TitanRole.flyer);

  const TitanArchetype(this.label, this.role);
  final String label;
  final TitanRole role;
}

/// Los roles de los titanes de un planeta (todos los planetas tienen los
/// cuatro).
enum TitanRole { walker, digger, swimmer, flyer }

/// La forma de un titán: su esqueleto, su caparazón, sus colores y su
/// nombre. En modo clásico, [TitanForm.classic] da los de siempre; en un
/// planeta generado sale de la semilla ([TitanForms.generate]).
class TitanForm {
  const TitanForm({
    required this.slot,
    required this.look,
    required this.archetype,
    required this.name,
    required this.scale,
    required this.shellW,
    required this.shellL,
    required this.rimY,
    required this.topY,
    required this.plaza,
    required this.cone,
    required this.fins,
    required this.dims,
    this.hueShift = 0,
    this.saturation = 1,
    this.speedScale = 1,
    this.generated = false,
    this.backPower = 2,
    this.segments = 0,
    this.segmentAmp = 0,
    this.flyHeight,
  });

  /// La ranura (el valor del enum: guardado, red e id).
  final ColossusKind slot;

  /// Qué crece encima y la paleta base (la de esa especie clásica).
  final ColossusKind look;
  final TitanArchetype archetype;
  final String name;

  /// Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.
  final double scale, shellW, shellL, rimY, topY, plaza, cone;

  /// Aletas (paletas chatas) en vez de patas con pie.
  final bool fins;
  final ColossusDims dims;

  /// Giro del tono de la paleta (vueltas) y su saturación (1: la misma).
  final double hueShift, saturation;

  /// Rapidez respecto de la de siempre (los pesados, más lentos).
  final double speedScale;

  /// Si salió de la semilla (false: la de siempre, modo clásico). Solo
  /// las generadas cambian el lomo según el esqueleto (§7.1).
  final bool generated;

  /// Forma del lomo de costado: 2 cúpula; más, lomo chato de costados
  /// empinados (`(1 − u^p)^½`).
  final double backPower;

  /// Segmentos a lo largo (la serpiente): el ancho se angosta [segments]
  /// veces en ±[segmentAmp] (0: sin segmentos).
  final int segments;
  final double segmentAmp;

  /// Alto de vuelo sobre el mar (null: el de siempre).
  final double? flyHeight;

  /// Hasta dónde se camina y dónde avisa el borde (fracción radial del
  /// lomo): la serpiente solo en su meseta (lo demás ondula).
  double get walkable => dims.legless ? plaza + 0.1 : 0.92;
  double get edge => dims.legless ? plaza + 0.05 : 0.85;

  /// Factor del ancho del lomo en [z] (escala 1): con segmentos, se
  /// angosta en cada unión.
  double widthAt(double z) {
    final t = z / shellL; // -1..1
    var w = 1.0;
    if (dims.legless) {
      // La serpiente: ancha solo en la meseta del pueblo; hacia las puntas
      // se angosta a un tubo.
      final s = dims.waveStill * dims.spineL / shellL;
      final a = ((t.abs() - s) / (1 - s)).clamp(0.0, 1.0);
      w = 1 - (1 - taperEnd) * a * a * (3 - 2 * a);
    }
    if (segments == 0) return w;
    return w *
        (1 - segmentAmp * (0.5 - 0.5 * math.cos(t * segments * math.pi)));
  }

  /// Ancho en las puntas de la serpiente (fracción del de la meseta).
  static const taperEnd = 0.4;

  /// El rol en palabras, debajo del nombre.
  String get descriptor => 'titán ${archetype.label}';

  static final Map<ColossusKind, TitanForm> _classic = {};

  /// La de siempre de [k] (`colosales.md` §12.2).
  static TitanForm classic(ColossusKind k) => _classic[k] ??= TitanForm(
    slot: k,
    look: k,
    archetype: switch (k) {
      ColossusKind.tortuga || ColossusKind.escarcha => TitanArchetype.shell,
      ColossusKind.arboleda => TitanArchetype.forestBearer,
      ColossusKind.cresta => TitanArchetype.mountainSerpent,
      ColossusKind.duna => TitanArchetype.digger,
      ColossusKind.isla => TitanArchetype.islandCrab,
      ColossusKind.caracola => TitanArchetype.conch,
      ColossusKind.manta => TitanArchetype.skyRay,
      ColossusKind.ballena => TitanArchetype.cloudWhale,
    },
    name: k.baseLabel,
    scale: k.baseScale,
    shellW: k.baseShellW,
    shellL: k.baseShellL,
    rimY: k.baseRimY,
    topY: k.baseTopY,
    plaza: k.basePlaza,
    cone: k.baseCone,
    fins: k.baseFins,
    dims: ColossusDims.classic,
  );
}

/// Los titanes del planeta cargado (`fauna_por_planeta.md` §7).
abstract final class TitanForms {
  /// Las formas del planeta, o null en modo clásico (las de siempre).
  static Map<ColossusKind, TitanForm>? active;

  /// La forma de [k] ahora.
  static TitanForm of(ColossusKind k) => active?[k] ?? TitanForm.classic(k);

  /// Las especies (ranuras) de [realm] en este planeta, en orden.
  static List<ColossusKind> kindsOf(TitanRealm realm) {
    final a = active;
    return [
      for (final k in ColossusKind.values)
        if (k.realm == realm && (a == null || a.containsKey(k))) k,
    ];
  }

  static final Map<int, Map<ColossusKind, TitanForm>> _cache = {};

  /// Pone las de [seed] (o las clásicas con [classic]).
  static void use(int seed, {required bool classic}) =>
      active = classic ? null : generate(seed);

  /// Las 4 a 6 especies de titán de [seed]:
  /// - tierra: la del inicio (ranura `tortuga`, lleva el pueblo; un
  ///   caminante que no tiene por qué ser tortuga) y un excavador, más a
  ///   veces otro caminante;
  /// - mar: 1 o 2 nadadores;
  /// - cielo: 1 volador lento.
  static Map<ColossusKind, TitanForm> generate(int seed) =>
      _cache[seed] ??= Map.unmodifiable(_build(seed));

  static Map<ColossusKind, TitanForm> _build(int seed) {
    final r = math.Random(mixSeed(seed, 0x717a));
    final hue = (r.nextDouble() * 2 - 1) * 0.12;
    final sat = 0.85 + 0.35 * r.nextDouble();
    const walkers = [
      TitanArchetype.shell,
      TitanArchetype.forestBearer,
      TitanArchetype.mountainSerpent,
    ];
    final first = walkers[r.nextInt(walkers.length)];
    final out = <ColossusKind, TitanForm>{};
    void add(ColossusKind slot, TitanArchetype a) =>
        out[slot] = _make(seed, slot, a, hue, sat);
    add(ColossusKind.tortuga, first);
    // El excavador, en una ranura de tierra al azar.
    final landSlots = [
      ColossusKind.escarcha,
      ColossusKind.arboleda,
      ColossusKind.cresta,
      ColossusKind.duna,
    ]..shuffle(r);
    add(landSlots[0], TitanArchetype.digger);
    var total = 4;
    if (r.nextDouble() < 0.6) {
      final other = walkers.where((w) => w != first).toList();
      add(landSlots[1], other[r.nextInt(other.length)]);
      total++;
    }
    // Mar: uno o dos.
    final seaFirst = r.nextBool();
    add(
      seaFirst ? ColossusKind.isla : ColossusKind.caracola,
      seaFirst ? TitanArchetype.islandCrab : TitanArchetype.conch,
    );
    if (total < 6 && r.nextDouble() < 0.5) {
      add(
        seaFirst ? ColossusKind.caracola : ColossusKind.isla,
        seaFirst ? TitanArchetype.conch : TitanArchetype.islandCrab,
      );
      total++;
    }
    // Cielo: uno.
    final ray = r.nextBool();
    add(
      ray ? ColossusKind.manta : ColossusKind.ballena,
      ray ? TitanArchetype.skyRay : TitanArchetype.cloudWhale,
    );
    return out;
  }

  /// El look (lo que crece encima y la paleta base) de cada esqueleto.
  static ColossusKind _lookOf(TitanArchetype a, math.Random r) => switch (a) {
    TitanArchetype.shell =>
      r.nextBool() ? ColossusKind.tortuga : ColossusKind.escarcha,
    TitanArchetype.forestBearer => ColossusKind.arboleda,
    TitanArchetype.mountainSerpent => ColossusKind.cresta,
    TitanArchetype.digger => ColossusKind.duna,
    TitanArchetype.islandCrab => ColossusKind.isla,
    TitanArchetype.conch => ColossusKind.caracola,
    TitanArchetype.cloudWhale => ColossusKind.ballena,
    TitanArchetype.skyRay => ColossusKind.manta,
  };

  static TitanForm _make(
    int seed,
    ColossusKind slot,
    TitanArchetype a,
    double hue,
    double sat,
  ) {
    final r = math.Random(mixSeed(seed, 0x7174 + slot.index * 7919));
    double j(double spread) => 1 + (r.nextDouble() * 2 - 1) * spread;
    final look = _lookOf(a, r);
    final base = TitanForm.classic(look);
    // Medidas del esqueleto por arquetipo, con un poco de semilla.
    const c = ColossusDims.classic;
    var w = base.shellW * j(0.08), l = base.shellL * j(0.08);
    var rim = base.rimY, top = base.topY * j(0.06);
    var cone = base.cone, plaza = base.plaza;
    var leg = 1.0, hip = 1.0, spread = 1.0, neck = 1.0, head = 1.0;
    var tail = 1.0, speed = 1.0, power = 2.0, amp = 0.0;
    var pitch = 0.34, knee = 1.0, under = false, legless = false;
    var flap = 0.6, reach = 0.92, sweep = 0.15;
    var segments = 0;
    double? fly;
    switch (a) {
      case TitanArchetype.shell:
        break;
      case TitanArchetype.forestBearer:
        // Patas de columna altas: el bosque va muy arriba, sobre un lomo
        // alargado y chato (sin cúpula), con cuello y hombros.
        leg = 1.75 * j(0.08);
        hip = leg;
        under = true;
        neck = 1.7;
        head = 1.2;
        w *= 0.72;
        l *= 1.3;
        top = rim + (top - rim) * 0.42;
        power = 5;
        pitch = 0.85;
        knee = 0.2;
        speed = 0.85;
      case TitanArchetype.mountainSerpent:
        // Sin patas, angosto y ondulante (una S al andar), con la meseta
        // del pueblo en el medio del lomo.
        w *= 0.85;
        l *= 1.55;
        leg = 0.45;
        hip = 0.45;
        legless = true;
        plaza = 0.5;
        spread = 1.25;
        neck = 1.6;
        head = 1.1;
        tail = 3.2 * j(0.1);
        top = rim + (top - rim) * 0.42;
        segments = 11;
        amp = 0.16;
        pitch = 0.4;
        power = 3.2;
      case TitanArchetype.digger:
        // Bajo y largo (pangolín, topo), sin cuello, cabeza de pala y
        // placas en hilera.
        w *= 0.95;
        l *= 1.2;
        leg = 0.72;
        hip = 0.72;
        spread = 1.3;
        neck = 0.35;
        head = 1.55;
        tail = 1.1;
        top = rim + (top - rim) * 0.75;
        power = 2.4;
        pitch = 0.08;
        speed = 0.8;
      case TitanArchetype.islandCrab:
        w *= 1.25;
        l *= 0.78;
        neck = 0.2;
        head = 0.8;
        tail = 0.35;
        spread = 1.45;
      case TitanArchetype.conch:
        // La espiral sale de la plaza (más ancha): ya no se corta el cono.
        cone = math.max(cone, 0.7) * j(0.1);
        plaza = 0.55;
      case TitanArchetype.cloudWhale:
        // Fusiforme: largo, sin cuello, cabeza roma y cola con aleta. Las
        // pectorales casi rectas y baten poco: nunca bajan de −30°.
        flap = 0.28;
        reach = 0.995;
        sweep = 0.6;
        l *= 1.2 * j(0.06);
        w *= 0.85;
        neck = 0.25;
        head = 1.9;
        tail = 2.2 * j(0.1);
        power = 2.2;
        fly = 200;
      case TitanArchetype.skyRay:
        // Un ala chata enorme: lomo bajo, sin patas, cola de látigo.
        w *= 1.1 * j(0.08);
        top = rim + (top - rim) * 0.6;
        neck = 0.2;
        head = 0.7;
        tail = 2.6;
        power = 4;
        fly = 200;
    }
    final dy = c.hipHeight * (hip - 1);
    final lk = l / base.shellL;
    final dims = ColossusDims(
      hipHeight: c.hipHeight * hip,
      hipX: c.hipX * (w / base.shellW),
      hipZ: c.hipZ * lk,
      // Patas de columna: el pie bajo la cadera.
      footX: under
          ? c.hipX * (w / base.shellW) * 1.05
          : c.footX * (w / base.shellW) * spread,
      upper: c.upper * leg,
      lower: c.lower * leg,
      neckBaseY: c.neckBaseY + dy,
      neckBaseZ: c.neckBaseZ * lk,
      neck: c.neck * neck,
      head: c.head * head,
      tailBaseY: c.tailBaseY + dy,
      tailBaseZ: c.tailBaseZ * lk,
      tail: c.tail * tail,
      neckPitch: pitch,
      kneeOut: knee,
      spineL: legless ? l : 0,
      wave: legless ? 0.16 : 0,
      waveStill: legless ? plaza + 0.12 : 0,
      finFlap: flap,
      finReach: reach,
      finSweep: sweep,
    );
    final region = switch (slot.realm) {
      TitanRealm.tierra => 1,
      TitanRealm.mar => 4,
      TitanRealm.cielo => 0,
    };
    return TitanForm(
      slot: slot,
      look: look,
      archetype: a,
      name: Phonotactics.of(seed, region).name(r),
      scale: base.scale * j(0.08),
      shellW: w,
      shellL: l,
      rimY: rim + dy,
      topY: top + dy,
      plaza: plaza,
      cone: cone,
      // Los nadadores de patas (el cangrejo) caminan por el fondo.
      fins: slot.realm != TitanRealm.tierra && a != TitanArchetype.islandCrab,
      dims: dims,
      hueShift: hue + (r.nextDouble() * 2 - 1) * 0.03,
      saturation: sat,
      speedScale: speed,
      generated: true,
      backPower: power,
      segments: segments,
      segmentAmp: amp,
      flyHeight: fly,
    );
  }
}
