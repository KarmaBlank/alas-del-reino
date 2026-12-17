import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'cave_shaping.dart';
import 'collapse_room.dart';
import 'phreatic_gallery.dart';

/// Las tres bocas de `cuevas_v3.md` §5 (etapa 5).
enum MouthKind {
  /// Cornisa: ladera de más de 35° o acantilado. El estrato duro del techo
  /// sobresale de 1 a 3 u; la boca es ancha y baja, con un talud de
  /// bloques al pie.
  ledge,

  /// Grieta: ladera en la línea de una fractura. Una ranura vertical de
  /// 0,8–2 u que sigue el plano de fractura hacia arriba y se cierra arriba
  /// con bordes rectos.
  crack,

  /// Dolina: terreno llano sobre una sala. El techo hundido: un pozo de
  /// paredes casi verticales con el borde dado por las fracturas y el cono
  /// de bloques al fondo.
  sinkhole,
}

typedef _V = (double, double, double);

/// Una galería que sale al suelo por una boca. El suelo es local y
/// sintético (un plano o un acantilado), para la foto aislada; en la etapa
/// 6 lo da el terreno del planeta.
///
/// Todo son planos y conos: el SDF es max y min de distancias exactas a
/// semiespacios, y encima las facetas de §4.3.
class CaveMouth {
  /// Qué boca le toca a una galería según dónde corta el suelo (§5):
  /// - llano (< [flatMax]°) sobre una sala: dolina;
  /// - ladera de más de [cliffMin]°: cornisa;
  /// - ladera más suave en la línea de una fractura: grieta;
  /// - el resto de las laderas: cornisa.
  static MouthKind choose(
      {required double slopeDeg,
      required bool onFracture,
      required bool overRoom}) {
    if (slopeDeg < flatMax && overRoom) return MouthKind.sinkhole;
    if (slopeDeg >= cliffMin) return MouthKind.ledge;
    return onFracture ? MouthKind.crack : MouthKind.ledge;
  }

  static const flatMax = 15.0, cliffMin = 35.0;

  /// Cornisa en la punta de [gallery] (la de a > 0).
  CaveMouth.ledge(this.gallery, {int id = 0})
      : kind = MouthKind.ledge,
        room = null,
        collapse = null {
    final next = _rng(gallery.geology.seed * 613 + id * 37 + 1);
    final g = gallery.geology;
    // La boca: 8 u antes de la punta (el tubo sigue afuera, en el aire).
    exitAlong = gallery.length / 2 - 8;
    _frame(exitAlong, 0);
    exitFloor = gallery.floorAt(exitAlong);
    faceAngle = 60 + 20 * next();
    final th = faceAngle * math.pi / 180;
    _face = _add(_scale(out, math.sin(th)), _scale(up, math.cos(th)));
    // La cornisa: el estrato duro del techo, todo su espesor.
    ledgeThickness =
        g.layerBottom(gallery.ceilingLayer + 1) - gallery.ceiling;
    ledgeOut = 1 + 2 * next();
    // La capa blanda de abajo, comida 0,3–0,8 u a lo largo de todo el
    // acantilado; en la boca, 1–2,5 u.
    softBottom = g.layerBottom(gallery.ceilingLayer - 1) - gallery.ceiling;
    bandRecess = 0.3 + 0.5 * next();
    mouthRecess = 1 + 1.5 * next();
    final height = -exitFloor;
    final width = gallery.widthAt(exitAlong + gallery.length / 2);
    mouthHalf = 0.5 * (width + 1).clamp(2.2 * height, 4 * height);
    // El acantilado: de una meseta a 2–5 u sobre la cornisa hasta un valle
    // a 2,5–5 u bajo el piso de la boca.
    plateau = ledgeThickness + 2 + 3 * next();
    valley = exitFloor - 2.5 - 2.5 * next();
    _ledgeNoise = FastNoiseLite(seed: g.seed * 71 + id + 3)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 7;
    // El talud: un cono de bloques contra el pie, bajo la boca, hasta
    // 0,4 u bajo el labio (da subida).
    talusTop = exitFloor - 0.4;
    talusSlope = maxTalusSlope;
    _talusNorm = math.sqrt(1 + talusSlope * talusSlope);
    _talusApex = -talusTop / math.tan(th);
    _talusBlocks(next);
    _facets(g.seed * 977 + id * 13 + 71);
  }

  /// Grieta: el tubo termina adentro de una ladera y sale por una ranura
  /// en el plano de una fractura de la familia principal.
  CaveMouth.crack(this.gallery, {int id = 0})
      : kind = MouthKind.crack,
        room = null,
        collapse = null {
    final next = _rng(gallery.geology.seed * 619 + id * 41 + 2);
    final g = gallery.geology;
    // Dónde: desde 6 u antes de la punta hacia adentro, el primer punto
    // del eje con una fractura de la familia principal a menos de 0,3
    // anchos (la ranura tiene que cortar el tubo).
    var aCut = gallery.length / 2 - 6;
    _V? onPlane;
    _V? planeN;
    for (var a = aCut; a > gallery.length / 2 - 30; a -= 0.5) {
      final p = gallery.onCurve(a, 0, gallery.floorAt(a) / 2).p;
      final f = g.fractureAt(p.$1, p.$2, p.$3);
      if (f.family != 0 ||
          f.distance > 0.3 * gallery.widthAt(a + gallery.length / 2)) {
        continue;
      }
      // La normal real del tramo (girado hasta ±13° del polo): el
      // gradiente de la distancia, medido de un lado del plano.
      final side = _unit(_sub(g.families[0].pole, _scale(gallery.up,
          _dot(g.families[0].pole, gallery.up))));
      final probe = _add(p, _scale(side, f.distance < 0.15 ? 0.3 : 0));
      final n = _fractureNormal(probe);
      final dd = g.fractureAt(probe.$1, probe.$2, probe.$3).distance;
      aCut = a;
      onPlane = _sub(probe, _scale(n, dd));
      planeN = n;
      break;
    }
    exitAlong = aCut;
    exitFloor = gallery.floorAt(aCut);
    final tan0 = gallery.onCurve(aCut, 0, 0).tangent;
    _cutN = _unit(tan0);
    _cutP = gallery.onCurve(aCut, 0, 0).p;
    final ahead = _unit(_sub(tan0, _scale(gallery.up, _dot(tan0, gallery.up))));
    // Sin fractura cerca (no pasa con las familias de hoy): el plano del
    // eje.
    _slotN = planeN ?? _cross(gallery.up, ahead);
    _slotP = onPlane ?? gallery.onCurve(aCut, 0, 0).p;
    // La traza de la ranura, horizontal en el plano, hacia afuera. La
    // ladera cae a lo largo de ella: la grieta sale derecho por la
    // pendiente (la fractura puede ir hasta ~35° del tubo).
    var strike = _unit(_cross(gallery.up, _slotN));
    if (_dot(strike, ahead) < 0) strike = _scale(strike, -1);
    _slotStrike = strike;
    _frame(aCut, 0, outDir: strike);
    final side = _cross(up, out);
    // Empieza 4 u adentro del tubo.
    final back = gallery.onCurve(aCut - 4, 0, exitFloor).p;
    _slotStart = _dot(_sub(back, _slotP), strike);
    slotWidth = minSlot + (maxSlot - minSlot) * next();
    // Las paredes se cierran arriba: se juntan a 4–8 u del piso, o antes
    // en el techo plano de un estrato (un dintel). Bordes rectos.
    final apex = 4 + 4 * next();
    _slotTaper = 0.5 * slotWidth / apex;
    slotTop = math.min(
        exitFloor + apex,
        g.layerBottom(gallery.ceilingLayer + (next() < 0.5 ? 1 : 2)) -
            gallery.ceiling);
    // La ladera: 30–45°, con un resalte de roca de 75° donde sale la
    // ranura (1 u más alto que ella y ≥ 1,5 u sobre el techo del tubo).
    // Sin el resalte, en una ladera pareja la cuña salía como una zanja
    // larga cuesta arriba, no como una grieta. La ranura cruza 2,5–4,5 u
    // de roca (más si la traza va cruzada al tubo, para que la punta del
    // tubo no asome).
    slopeAngle = 30 + 15 * next();
    final th = slopeAngle * math.pi / 180;
    final skew = _dot(side, ahead).abs() *
        0.5 *
        gallery.widthAt(aCut + gallery.length / 2);
    gap = skew + 2.5 + 2 * next();
    scarpHeight = math.max(slotTop - exitFloor, 1.5 - exitFloor) + 1;
    const sa = scarpAngle * math.pi / 180;
    _scarpN = _add(_scale(out, math.sin(sa)), _scale(up, math.cos(sa)));
    _slopeN = _add(_scale(out, math.sin(th)), _scale(up, math.cos(th)));
    // El pie del resalte, al piso de la ranura; el borde de arriba.
    _slopeP = _add(_add(origin, _scale(out, gap)), _scale(up, exitFloor));
    _scarpTop = _add(
        _add(origin, _scale(out, gap - scarpHeight / math.tan(sa))),
        _scale(up, exitFloor + scarpHeight));
    _facets(g.seed * 977 + id * 13 + 73);
  }

  /// Dolina: el techo de la sala de colapso se hundió hasta el suelo llano.
  CaveMouth.sinkhole(this.gallery, CollapseRoom this.room, {int id = 0})
      : kind = MouthKind.sinkhole,
        collapse = CollapseCave(gallery, room) {
    final room = this.room!;
    final next = _rng(gallery.geology.seed * 631 + id * 43 + 3);
    final g = gallery.geology;
    final top = room.steps.last;
    exitAlong = room.along;
    _frame(room.along, room.center.$2 - gallery.meanderAt(room.along));
    exitFloor = room.floor;
    // El suelo: horizontal, 2,5–5 u sobre el techo del escalón alto en el
    // medio.
    final mid = gallery.pointAt(room.center.$1, room.center.$2, top.roof);
    cover = 2.5 + 2.5 * next();
    _groundP = _add(mid, _scale(up, cover));
    // El pozo: un prisma por estrato desde el escalón alto hasta el suelo,
    // con la planta del escalón corrida por lado y por estrato. Los duros
    // entran 0,2–0,7 u (sobresalen); los blandos salen 0–0,4 u (comidos).
    final k0 = gallery.ceilingLayer + room.steps.length;
    final topT = top.roof + cover + 3;
    for (var k = k0; g.layerBottom(k) - gallery.ceiling < topT; k++) {
      final hard = g.isHard(k);
      double inset() => hard ? 0.2 + 0.5 * next() : -0.4 * next();
      _pit.add((
        lo1: top.lo1 + inset(),
        hi1: top.hi1 - inset(),
        lo2: top.lo2 + inset(),
        hi2: top.hi2 - inset(),
        bottom: g.layerBottom(k) - gallery.ceiling,
        top: g.layerBottom(k + 1) - gallery.ceiling,
      ));
    }
    // El de arriba abre al cielo.
    final last = _pit.removeLast();
    _pit.add((
      lo1: last.lo1,
      hi1: last.hi1,
      lo2: last.lo2,
      hi2: last.hi2,
      bottom: last.bottom,
      top: double.infinity,
    ));
    // Los puentes: en cada borde entre dos prismas (y entre la sala y el
    // primero), la intersección de sus plantas, ±1,4 u. No sacan roca
    // (están adentro de la unión) pero sin ellos el min de los dos daba,
    // en pleno aire, la distancia a la cara de adentro (el techo viejo de
    // la sala): −0,4 u, y las facetas ponían ahí losas sueltas en el aire.
    final below = [
      (
        lo1: top.lo1,
        hi1: top.hi1,
        lo2: top.lo2,
        hi2: top.hi2,
        bottom: double.negativeInfinity,
        top: top.roof,
      ),
      ..._pit,
    ];
    for (var i = 0; i < _pit.length; i++) {
      final a = below[i], b = _pit[i];
      final thin = math.min(a.top - a.bottom, b.top - b.bottom);
      final o = math.min(bridge, 0.5 * thin);
      _bridges.add((
        lo1: math.max(a.lo1, b.lo1),
        hi1: math.min(a.hi1, b.hi1),
        lo2: math.max(a.lo2, b.lo2),
        hi2: math.min(a.hi2, b.hi2),
        bottom: b.bottom - o,
        top: b.bottom + o,
      ));
    }
    _facets(g.seed * 977 + id * 13 + 79);
  }

  /// Medio alto de un puente entre prismas del pozo (> el tope de una
  /// losa, 0,6 u).
  static const bridge = 1.4;

  final PhreaticGallery gallery;
  final MouthKind kind;

  /// La sala (solo la dolina).
  final CollapseRoom? room;
  final CollapseCave? collapse;

  /// La pendiente máxima del talud (35°, el reposo de los bloques).
  static const maxTalusSlope = 0.7;

  /// El ancho de la grieta al piso.
  static const minSlot = 0.8, maxSlot = 2.0;

  /// Dónde sale (a lo largo del eje) y el piso ahí (desde el techo).
  late final double exitAlong, exitFloor;

  /// El marco de la boca: el punto del techo en el eje, hacia afuera
  /// (horizontal) y arriba (la vertical del planeta).
  late final (double, double, double) origin, out, up;

  // Cornisa.
  late final double faceAngle, ledgeThickness, ledgeOut, softBottom;
  late final double bandRecess, mouthRecess, mouthHalf, plateau, valley;
  late final double talusTop, talusSlope;
  late final double _talusNorm, _talusApex;
  late final _V _face;
  late final FastNoiseLite _ledgeNoise;
  final talus = <CollapseBlock>[];

  // Grieta.
  late final double slotWidth, slotTop, slopeAngle, gap, scarpHeight;

  /// La pendiente del resalte de roca donde sale la grieta.
  static const scarpAngle = 75.0;
  late final double _slotTaper, _slotStart;
  late final _V _slotN, _slotP, _slotStrike, _slopeN, _slopeP, _cutN, _cutP;
  late final _V _scarpN, _scarpTop;


  // Dolina.
  late final double cover;
  late final _V _groundP;

  /// Un punto del suelo llano de la dolina (horizontal, normal [up]).
  (double, double, double) get groundPoint => _groundP;
  final _bridges = <({
    double lo1,
    double hi1,
    double lo2,
    double hi2,
    double bottom,
    double top,
  })>[];
  final _pit = <({
    double lo1,
    double hi1,
    double lo2,
    double hi2,
    double bottom,
    double top,
  })>[];

  late final FacetRock facets;

  /// La planta del pozo de la dolina por estrato (para la vegetación del
  /// borde, más adelante).
  List<({double lo1, double hi1, double lo2, double hi2, double bottom, double top})>
      get pit => _pit;

  void _frame(double a, double lat, {_V? outDir}) {
    final at = gallery.onCurve(a, lat, 0);
    origin = at.p;
    up = gallery.up;
    out = outDir ??
        _unit(_sub(at.tangent, _scale(up, _dot(at.tangent, up))));
  }

  /// La normal de la fractura más cercana en [p] (el gradiente de la
  /// distancia; [p] no tiene que estar sobre el plano).
  _V _fractureNormal(_V p) {
    final g = gallery.geology;
    const e = 0.05;
    double f(double x, double y, double z) => g.fractureAt(x, y, z).distance;
    final n = _unit((
      f(p.$1 + e, p.$2, p.$3) - f(p.$1 - e, p.$2, p.$3),
      f(p.$1, p.$2 + e, p.$3) - f(p.$1, p.$2 - e, p.$3),
      f(p.$1, p.$2, p.$3 + e) - f(p.$1, p.$2, p.$3 - e),
    ));
    // Vertical: sin la parte de arriba.
    return _unit(_sub(n, _scale(gallery.up, _dot(n, gallery.up))));
  }

  /// Los bloques del talud: losas caídas de la cornisa (0,6–2,4 u, más
  /// anchas que altas), apoyadas en el talud y hundidas un 50 %.
  void _talusBlocks(double Function() next) {
    final side = _cross(up, out);
    final reach = talusTop - valley;
    final radius = reach / talusSlope;
    final count = 5 + (4 * next()).floor();
    var tries = 0;
    while (talus.length < count && tries++ < count * 10) {
      final u = next();
      final size = 0.3 + 0.9 * u * u;
      final hx = size, hz = size * (0.6 + 0.4 * next());
      final hy = size * (0.35 + 0.25 * next());
      final r = radius * (0.25 + 0.65 * next());
      final phi = (next() - 0.5) * 2.6;
      final du = _talusApex + r * math.cos(phi), dv = r * math.sin(phi);
      // Afuera del acantilado y sobre el valle.
      if (du < _faceU(valley) + hx) continue;
      final h = math.max(valley, talusTop - talusSlope * r) + hy * 0.5;
      final c = _add(
          _add(_add(origin, _scale(out, du)), _scale(side, dv)), _scale(up, h));
      var clash = false;
      for (final o in talus) {
        final dd = math.sqrt(_dot(_sub(o.c, c), _sub(o.c, c)));
        if (dd < 0.8 * (o.reach + math.sqrt(hx * hx + hy * hy + hz * hz))) {
          clash = true;
          break;
        }
      }
      if (clash) continue;
      talus.add(CollapseBlock.tumbled(c, (hx, hy, hz), next, out, side, up));
    }
  }

  /// Dónde está la cara del acantilado (hacia afuera) a la altura [h].
  double _faceU(double h) {
    final th = faceAngle * math.pi / 180;
    return -h * math.cos(th) / math.sin(th);
  }

  void _facets(int seed) {
    final g = gallery.geology;
    facets = FacetRock(
      seed: seed,
      base: (x, y, z) => evaluateBase(x, y, z).distance,
      kindOf: (x, y, z) {
        final s = evaluateBase(x, y, z).surface;
        if (kind == MouthKind.crack && _slotAir(x, y, z, null).abs() < 1.0) {
          // La ranura es angosta: facetas del cañón (no la cierran).
          return s == GallerySurface.wall ? FacetKind.canyon : FacetKind.none;
        }
        if (s != GallerySurface.wall && s != GallerySurface.roof) {
          return FacetKind.none;
        }
        // Lo de afuera (lejos del tubo o la sala): escala grande sola.
        final inner = (collapse?.evaluateBase(x, y, z).distance ??
                gallery.evaluateBase(x, y, z).distance)
            .abs();
        if (inner > 0.5) return FacetKind.outdoor;
        return PhreaticGallery.facetKindOf(s);
      },
      bias: [gallery.normal, for (final f in g.families) f.pole],
      nearJoint: (x, y, z) =>
          g.fractureAt(x, y, z).distance < PhreaticGallery.blockFracture,
    );
  }

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  GallerySurface surfaceAt(double px, double py, double pz) =>
      evaluate(px, py, pz).surface;

  /// Con facetas (§4.3). Un bloque y el suelo de afuera no se facetan.
  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz) {
    final b = evaluateBase(px, py, pz);
    if (b.surface == GallerySurface.block) return b;
    final f = facets.apply(px, py, pz, b.distance);
    if (!f.facet) return b;
    // Ninguna losa sobre el suelo llano de afuera: el borde de la dolina
    // y la meseta de la cornisa quedaban con losas blancas paradas sobre
    // el pasto. Cortar de nuevo con el plano del suelo (solo saca la
    // punta de arriba: nada queda suelto).
    final ground = switch (kind) {
      MouthKind.sinkhole => -_dot(
          (px - _groundP.$1, py - _groundP.$2, pz - _groundP.$3), up),
      MouthKind.ledge => plateau -
          _dot((px - origin.$1, py - origin.$2, pz - origin.$3), up),
      MouthKind.crack => double.infinity,
    };
    if (ground < f.distance) {
      return (distance: ground, surface: GallerySurface.ground);
    }
    return (distance: f.distance, surface: GallerySurface.wall);
  }

  /// Sin facetas: la galería (o la sala), el suelo y la boca.
  ({double distance, GallerySurface surface}) evaluateBase(
      double px, double py, double pz) {
    return switch (kind) {
      MouthKind.ledge => _ledge(px, py, pz),
      MouthKind.crack => _crack(px, py, pz),
      MouthKind.sinkhole => _sinkhole(px, py, pz),
    };
  }

  ({double distance, GallerySurface surface}) _ledge(
      double px, double py, double pz) {
    final at = gallery.coords(px, py, pz);
    final tube = gallery.evaluateBase(px, py, pz, at: at);
    final t = at.t;
    final q = (px - origin.$1, py - origin.$2, pz - origin.$3);
    final h = _dot(q, up), v = _dot(q, _cross(up, out));
    // La roca del acantilado (positiva adentro): detrás de la cara o bajo
    // el valle, y bajo la meseta.
    final face = -_dot(q, _face);
    final below = valley - h, top = plateau - h;
    var rock = math.min(math.max(face, below), top);
    var kindOut = rock == top
        ? GallerySurface.ground
        : (face >= below ? GallerySurface.wall : GallerySurface.ground);
    // La cornisa: el estrato duro sobresale 1–3 u (con ±25 % a lo largo).
    final out1 = ledgeOut * (1 + 0.25 * _ledgeNoise.getNoise2(v, 0));
    final ledge = math.min(math.min(t, ledgeThickness - t), face + out1);
    if (ledge > rock) {
      rock = ledge;
      kindOut = ledge == t ? GallerySurface.roof : GallerySurface.wall;
    }
    var d = rock;
    var kindD = kindOut;
    // Aire: el tubo y la capa blanda comida bajo la cornisa (en todo el
    // acantilado, y más hondo en la boca).
    final band = math.max(math.max(softBottom - t, t),
        math.max(face - bandRecess, valley + 0.5 - h));
    final mouth = math.max(math.max(exitFloor - t, t),
        math.max(v.abs() - mouthHalf, face - mouthRecess));
    for (final (air, k) in [
      (tube.distance, tube.surface),
      (band, band == t ? GallerySurface.roof : GallerySurface.wall),
      (
        mouth,
        mouth == t
            ? GallerySurface.roof
            : mouth == exitFloor - t
                ? GallerySurface.sediment
                : GallerySurface.wall
      ),
    ]) {
      if (air < d) {
        d = air;
        kindD = k;
      }
    }
    // El talud: roca de derrubios contra el pie, bajo la boca.
    final side = v;
    final du = _dot(q, out) - _talusApex;
    final r = math.sqrt(du * du + side * side);
    final cone = (talusTop - talusSlope * r - h) / _talusNorm;
    if (cone > d) {
      d = cone;
      // Derrubio solo delante de la cara: detrás es la roca del acantilado.
      kindD = face < 0.3 ? GallerySurface.sediment : kindOut;
    }
    for (final bl in talus) {
      final dx = px - bl.c.$1, dy = py - bl.c.$2, dz = pz - bl.c.$3;
      if (math.sqrt(dx * dx + dy * dy + dz * dz) - bl.reach > -d) continue;
      final e = -bl.distance(px, py, pz);
      if (e > d) {
        d = e;
        kindD = GallerySurface.block;
      }
    }
    return (distance: d, surface: kindD);
  }

  /// El aire de la ranura (negativo adentro). [t]: la altura estratigráfica
  /// desde el techo, si ya se sabe.
  double _slotAir(double px, double py, double pz, double? t) {
    final tt = t ?? gallery.local(px, py, pz).t;
    final q = (px - _slotP.$1, py - _slotP.$2, pz - _slotP.$3);
    final w = _dot(q, _slotN).abs();
    final s = _dot(q, _slotStrike);
    final half = 0.5 * slotWidth - _slotTaper * (tt - exitFloor);
    // Las paredes inclinadas: |∇| = √(1 + taper²) ≤ 1,01.
    final walls = (w - half) / math.sqrt(1 + _slotTaper * _slotTaper);
    return math.max(math.max(walls, exitFloor - tt),
        math.max(tt - slotTop, _slotStart - s));
  }

  ({double distance, GallerySurface surface}) _crack(
      double px, double py, double pz) {
    final at = gallery.coords(px, py, pz);
    final tube = gallery.evaluateBase(px, py, pz, at: at);
    // El tubo termina en el corte: un plano ⟂ al eje (exacto; la
    // coordenada a lo largo de la curva tiene |∇| de hasta 1,5 en las
    // curvas). Las facetas lo rompen.
    final cut = _dot((px - _cutP.$1, py - _cutP.$2, pz - _cutP.$3), _cutN);
    var d = tube.distance;
    var k = tube.surface;
    if (cut > d) {
      d = cut;
      k = GallerySurface.wall;
    }
    final t = at.t;
    final slot = _slotAir(px, py, pz, t);
    if (slot < d) {
      d = slot;
      k = slot == exitFloor - t
          ? GallerySurface.sediment
          : slot == t - slotTop
              ? GallerySurface.roof
              : GallerySurface.wall;
    }
    // La ladera con el resalte (roca positiva): bajo la ladera de arriba y
    // detrás del resalte, o bajo la ladera de abajo.
    final q = (px - _slopeP.$1, py - _slopeP.$2, pz - _slopeP.$3);
    final qt = (px - _scarpTop.$1, py - _scarpTop.$2, pz - _scarpTop.$3);
    final upper = -_dot(qt, _slopeN), scarp = -_dot(q, _scarpN);
    final lower = -_dot(q, _slopeN);
    final cliff = math.min(upper, scarp);
    final rock = math.max(cliff, lower);
    if (rock < d) {
      d = rock;
      k = rock == lower || cliff == upper
          ? GallerySurface.ground
          : GallerySurface.wall;
    }
    return (distance: d, surface: k);
  }

  ({double distance, GallerySurface surface}) _sinkhole(
      double px, double py, double pz) {
    final c = collapse!.evaluateBase(px, py, pz);
    var d = c.distance;
    var k = c.surface;
    final l = gallery.local(px, py, pz);
    final r = room!;
    final s1 = l.a * r.n1.$1 + l.b * r.n1.$2, s2 = l.a * r.n2.$1 + l.b * r.n2.$2;
    for (final p in [..._pit, ..._bridges]) {
      final wall = math.max(
          math.max(p.lo1 - s1, s1 - p.hi1), math.max(p.lo2 - s2, s2 - p.hi2));
      final air = math.max(wall, math.max(p.bottom - l.t, l.t - p.top));
      if (air < d) {
        d = air;
        k = GallerySurface.wall;
      }
    }
    final q = (px - _groundP.$1, py - _groundP.$2, pz - _groundP.$3);
    final sky = -_dot(q, up);
    if (sky < d) {
      d = sky;
      k = GallerySurface.ground;
    }
    return (distance: d, surface: k);
  }
}

double Function() _rng(int seed) {
  var h = seed & 0x7FFFFFFF;
  return () {
    h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
    return ((h >> 8) & 0xFFFFF) / 0x100000;
  };
}

double _dot(_V a, _V b) => a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;
_V _add(_V a, _V b) => (a.$1 + b.$1, a.$2 + b.$2, a.$3 + b.$3);
_V _sub(_V a, _V b) => (a.$1 - b.$1, a.$2 - b.$2, a.$3 - b.$3);
_V _scale(_V a, double k) => (a.$1 * k, a.$2 * k, a.$3 * k);
_V _cross(_V a, _V b) => (
      a.$2 * b.$3 - a.$3 * b.$2,
      a.$3 * b.$1 - a.$1 * b.$3,
      a.$1 * b.$2 - a.$2 * b.$1,
    );
_V _unit(_V a) {
  final l = math.sqrt(_dot(a, a));
  return (a.$1 / l, a.$2 / l, a.$3 / l);
}
