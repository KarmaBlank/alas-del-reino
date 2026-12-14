import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../creatures/data/creature_mesh.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_kinds.dart';
import '../domain/colossus_walker.dart';

/// La malla de la tortuga colosal (`colosales.md` §7.2), con *skinning*:
/// cada vértice pegado a una de las 12 articulaciones de
/// [ColossusWalker]. Se arma en el marco del cuerpo en reposo (suelo en
/// y = 0). [reduced]: la de lejos (~10 % de los triángulos, sin pasto ni
/// garras). Sin motor: corre en un isolate y se prueba.
class ColossusMesh {
  ColossusMesh({this.reduced = false, this.kind = ColossusKind.tortuga})
    : rest = ColossusWalker.restFrames(kind.dims) {
    _paint();
    _part('caparazón', _shell);
    if (kind.plaza > 0) _part('plaza', _plaza);
    _part('cuerpo', _body);
    _part('cabeza', _neckAndHead);
    _part('cola', _tail);
    for (var k = 0; k < 4; k++) {
      _part(kind.fins ? 'aleta' : 'pata', () => _leg(k));
    }
    if (!reduced) _shellLife();
  }

  /// Lo sólido de encima del lomo para el choque (`colosales.md`
  /// §12.6.2): cápsulas de [ColossusProps.stride] números cada una, en el
  /// marco de reposo de su articulación.
  final List<double> props = [];

  /// Qué triángulos son qué ([partNames] y tramos [inicio, fin) en
  /// [partRanges]), para la prueba del lomo.
  final List<String> partNames = [];
  final List<int> partRanges = [];

  void _part(String name, void Function() build) {
    final from = arrays.triangleCount;
    build();
    partNames.add(name);
    partRanges
      ..add(from)
      ..add(arrays.triangleCount);
  }

  /// Una cápsula sólida (centro, eje, radio, medio largo) pegada a [joint].
  void _prop(Vector3 c, Vector3 axis, double r, double half, [int joint = 0]) {
    if (reduced) return;
    final a = axis.normalized();
    props.addAll([
      joint.toDouble(), c.x, c.y, c.z, a.x, a.y, a.z, r, math.max(0, half),
    ]);
  }

  final bool reduced;

  /// La especie (`colosales.md` §9.4): caparazón, colores y lo de encima.
  final ColossusKind kind;

  /// Qué crece encima y la paleta base (`fauna_por_planeta.md` §7): la de
  /// la forma del planeta; en modo clásico, la misma especie.
  ColossusKind get _look => kind.form.look;
  final Float64List rest;
  final SkinnedArrays arrays = SkinnedArrays();
  final math.Random _rng = math.Random(151);

  // Medidas del caparazón: semiejes, borde y cima (de la especie).
  double get _rimY => kind.rimY;
  double get _topY => kind.topY;

  // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
  late Vector3 _plate, _groove, _moss, _skin, _belly, _bone, _eye, _rock;
  late Vector3 _grass;

  void _paint() {
    _bone = Vector3(0.78, 0.72, 0.6);
    _eye = Vector3(0.07, 0.06, 0.05);
    switch (_look) {
      case ColossusKind.tortuga:
        _plate = Vector3(0.44, 0.37, 0.24);
        _groove = Vector3(0.27, 0.22, 0.15);
        _moss = Vector3(0.36, 0.5, 0.22);
        _skin = Vector3(0.47, 0.49, 0.39);
        _belly = Vector3(0.66, 0.6, 0.45);
        _rock = Vector3(0.55, 0.53, 0.5);
        _grass = Vector3(0.45, 0.62, 0.25);
      case ColossusKind.escarcha:
        // Gris azulado con nieve arriba (la «musgo» es nieve).
        _plate = Vector3(0.5, 0.55, 0.62);
        _groove = Vector3(0.3, 0.34, 0.4);
        _moss = Vector3(0.9, 0.93, 0.97);
        // Piel azul profundo: patas, cuello y cabeza se leen contra el
        // caparazón nevado.
        _skin = Vector3(0.22, 0.32, 0.44);
        _belly = Vector3(0.58, 0.66, 0.74);
        _rock = Vector3(0.62, 0.86, 0.95); // cristal de hielo
        _grass = Vector3(0.85, 0.9, 0.95);
      case ColossusKind.arboleda:
        // Corteza con mucho musgo y pinos.
        _plate = Vector3(0.4, 0.3, 0.2);
        _groove = Vector3(0.24, 0.17, 0.11);
        _moss = Vector3(0.3, 0.46, 0.2);
        _skin = Vector3(0.36, 0.45, 0.28);
        _belly = Vector3(0.66, 0.6, 0.42);
        _rock = Vector3(0.22, 0.4, 0.22); // copa de pino
        _grass = Vector3(0.4, 0.58, 0.24);
      case ColossusKind.cresta:
        // Pizarra gris oscura con lajas claras.
        _plate = Vector3(0.38, 0.38, 0.4);
        _groove = Vector3(0.22, 0.22, 0.24);
        _moss = Vector3(0.42, 0.48, 0.3);
        _skin = Vector3(0.56, 0.38, 0.25);
        _belly = Vector3(0.76, 0.62, 0.46);
        _rock = Vector3(0.66, 0.63, 0.58); // lajas
        _grass = Vector3(0.5, 0.58, 0.32);
      case ColossusKind.duna:
        // Arena y ocre, matas secas.
        _plate = Vector3(0.76, 0.62, 0.42);
        _groove = Vector3(0.55, 0.42, 0.27);
        _moss = Vector3(0.82, 0.7, 0.48);
        _skin = Vector3(0.58, 0.35, 0.23);
        _belly = Vector3(0.84, 0.7, 0.52);
        _rock = Vector3(0.7, 0.55, 0.38);
        _grass = Vector3(0.7, 0.62, 0.35);
      case ColossusKind.isla:
        // Verde de isla, roca oscura y piel de tortuga marina.
        _plate = Vector3(0.36, 0.4, 0.3);
        _groove = Vector3(0.2, 0.24, 0.2);
        _moss = Vector3(0.34, 0.55, 0.26);
        _skin = Vector3(0.38, 0.5, 0.48);
        _belly = Vector3(0.7, 0.72, 0.6);
        _rock = Vector3(0.45, 0.43, 0.4);
        _grass = Vector3(0.42, 0.66, 0.28);
      case ColossusKind.caracola:
        // Nácar rosado y crema, con algas.
        _plate = Vector3(0.86, 0.72, 0.66);
        _groove = Vector3(0.66, 0.5, 0.46);
        _moss = Vector3(0.36, 0.5, 0.36);
        _skin = Vector3(0.55, 0.6, 0.58);
        _belly = Vector3(0.85, 0.8, 0.72);
        _rock = Vector3(0.72, 0.62, 0.58);
        _grass = Vector3(0.3, 0.5, 0.36);
      case ColossusKind.manta:
        // Azul de cielo arriba, panza clara.
        _plate = Vector3(0.44, 0.55, 0.7);
        _groove = Vector3(0.3, 0.38, 0.52);
        _moss = Vector3(0.82, 0.86, 0.92);
        _skin = Vector3(0.25, 0.3, 0.52);
        // Panza oscura: desde abajo se recorta contra el cielo.
        _belly = Vector3(0.3, 0.36, 0.5);
        _rock = Vector3(0.88, 0.9, 0.95);
        _grass = Vector3(0.78, 0.84, 0.9);
      case ColossusKind.ballena:
        // Gris pizarra con vetas blancas.
        _plate = Vector3(0.42, 0.45, 0.52);
        _groove = Vector3(0.26, 0.28, 0.34);
        _moss = Vector3(0.75, 0.78, 0.82);
        _skin = Vector3(0.2, 0.26, 0.38);
        _belly = Vector3(0.3, 0.33, 0.42);
        _rock = Vector3(0.8, 0.82, 0.86);
        _grass = Vector3(0.6, 0.7, 0.62);
    }
    // El tono del planeta (§7): toda la paleta gira junta y se satura un
    // poco más o menos; los ojos y el hueso no.
    final f = kind.form;
    if (f.hueShift != 0 || f.saturation != 1) {
      Vector3 g(Vector3 c) => _shiftHue(c, f.hueShift, f.saturation);
      _plate = g(_plate);
      _groove = g(_groove);
      _moss = g(_moss);
      _skin = g(_skin);
      _belly = g(_belly);
      _rock = g(_rock);
      _grass = g(_grass);
    }
  }

  /// [c] con el tono girado [dh] vueltas y la saturación por [k].
  static Vector3 _shiftHue(Vector3 c, double dh, double k) {
    final mx = math.max(c.x, math.max(c.y, c.z));
    final mn = math.min(c.x, math.min(c.y, c.z));
    final d = mx - mn;
    var h = 0.0;
    if (d > 1e-6) {
      if (mx == c.x) {
        h = ((c.y - c.z) / d) % 6;
      } else if (mx == c.y) {
        h = (c.z - c.x) / d + 2;
      } else {
        h = (c.x - c.y) / d + 4;
      }
      h /= 6;
    }
    final sat = mx <= 0 ? 0.0 : (d / mx * k).clamp(0.0, 0.85);
    h = (h + dh) % 1.0;
    final v = mx;
    final i = (h * 6).floor() % 6;
    final ff = h * 6 - (h * 6).floor();
    final p = v * (1 - sat), q = v * (1 - ff * sat), t = v * (1 - (1 - ff) * sat);
    return switch (i) {
      0 => Vector3(v, t, p),
      1 => Vector3(q, v, p),
      2 => Vector3(p, v, t),
      3 => Vector3(p, q, v),
      4 => Vector3(t, p, v),
      _ => Vector3(v, p, q),
    };
  }

  double _jit(double a) => (_rng.nextDouble() * 2 - 1) * a;

  Vector3 _tint(Vector3 c, double a) {
    final k = 1 + _jit(a);
    return Vector3(c.x * k, c.y * k, c.z * k);
  }

  /// Un triángulo con la cara hacia afuera de [inside].
  void _t(
    Vector3 inside,
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 col,
    int ja,
    int jb,
    int jc,
  ) {
    final n = (b - a).cross(c - a);
    if (n.dot((a + b + c) / 3 - inside) >= 0) {
      arrays.tri(a, b, c, col, col, col, ja, jb, jc);
    } else {
      arrays.tri(a, c, b, col, col, col, ja, jc, jb);
    }
  }

  /// Punto del marco de reposo de la articulación [j].
  Vector3 _on(int j, double x, double y, double z) {
    final o = j * 12;
    final f = rest;
    return Vector3(
      f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z,
      f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z,
      f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z,
    );
  }

  Vector3 _axis(int j, int a) {
    final o = j * 12 + 3 + a * 3;
    return Vector3(rest[o], rest[o + 1], rest[o + 2]);
  }

  // ── Caparazón ───────────────────────────────────────────────────────

  /// Punto del caparazón; con plaza, lo de adentro queda plano a su
  /// altura ([flat] false: la cúpula sin aplanar, para las normales).
  Vector3 _shellAt(
    double theta,
    double phi, [
    double bump = 0,
    bool flat = true,
  ]) {
    final p = kind.domeAt(theta, phi, bump);
    // Bajo las losas (sin el relieve: la plaza queda pareja).
    if (flat && kind.plaza > 0) p.y = math.min(p.y, kind.plazaY - 0.4);
    return p;
  }

  /// La plaza de lo alto (§9.1): losas claras en anillos, con un borde de
  /// piedras más oscuras, apenas sobre el caparazón aplanado. Ahí nace el
  /// pueblo o la base.
  void _plaza() {
    final segs = reduced ? 12 : 48, rings = reduced ? 1 : 6;
    final y = kind.plazaY + 0.25;
    final inside = Vector3(0, y - 10, 0);
    // Losas claras; en la Guardaescarcha, azuladas (claro de nieve); en
    // la Arboleda, de tierra (claro del bosque) (§11.3).
    final stone = switch (_look) {
      ColossusKind.escarcha => Vector3(0.78, 0.82, 0.88),
      ColossusKind.arboleda => Vector3(0.56, 0.47, 0.34),
      ColossusKind.duna => Vector3(0.84, 0.74, 0.56),
      // La isla: un claro de pasto, no una plaza gris (prueba 2026-12-08).
      ColossusKind.isla => Vector3(0.42, 0.56, 0.3),
      // Losas del color del lomo (no una franja blanca).
      ColossusKind.manta => Vector3(0.34, 0.44, 0.62),
      ColossusKind.ballena => Vector3(0.36, 0.39, 0.46),
      _ => Vector3(0.7, 0.66, 0.58),
    };
    Vector3 at(double u, int k) {
      final a = k / segs * 2 * math.pi;
      return Vector3(
        kind.shellW * kind.plaza * u * math.sin(a),
        y,
        kind.shellL * kind.plaza * u * math.cos(a),
      );
    }

    for (var r = 0; r < rings; r++) {
      final u0 = r / rings, u1 = (r + 1) / rings;
      for (var k = 0; k < segs; k++) {
        final edge = r == rings - 1 && !reduced;
        var shade = edge ? 0.72 : 1.0;
        // Los del cielo: anillos claros y oscuros con rayos (el piso se
        // lee como dibujo del animal, no un plano liso).
        if (kind.realm == TitanRealm.cielo && !reduced && !edge) {
          if (r.isOdd) shade = 1.45;
          if (k % 8 == 0) shade *= 0.75;
        }
        final col = _tint(stone * shade, edge ? 0.06 : 0.1);
        if (r == 0) {
          _t(inside, Vector3(0, y, 0), at(u1, k), at(u1, k + 1), col, 0, 0, 0);
        } else {
          _t(inside, at(u0, k), at(u1, k), at(u1, k + 1), col, 0, 0, 0);
          _t(inside, at(u0, k), at(u1, k + 1), at(u0, k + 1), col, 0, 0, 0);
        }
      }
    }
  }

  void _shell() {
    final rings = reduced ? 5 : 16, segs = reduced ? 16 : 48;
    final inside = Vector3(0, _rimY, 0);
    // Vértices con un poco de relieve (placas facetadas).
    final grid = List.generate(
      rings + 1,
      (r) => List.generate(segs, (s) {
        final th = (r / rings) * math.pi / 2;
        final ph = s / segs * 2 * math.pi;
        // Sin relieve donde se camina (§9.1: el dibujo coincide con el
        // suelo del lomo; con placas más altas se caminaba por dentro).
        final walk = math.sin(th) <= ColossusCollider.walkable + 0.03;
        return _shellAt(th, ph, walk || reduced ? 0 : _jit(2.5));
      }),
    );
    for (var r = 0; r < rings; r++) {
      for (var s = 0; s < segs; s++) {
        final s1 = (s + 1) % segs;
        final a = grid[r][s], b = grid[r][s1];
        final c = grid[r + 1][s], d = grid[r + 1][s1];
        // Placas: grupos de 2 anillos × 3 segmentos, corridos en filas
        // alternas; el borde de cada placa, más oscuro (surco).
        final row = r ~/ 2;
        final shift = row.isOdd ? 1 : 0;
        final groove = !reduced && (r % 2 == 1 || (s + shift) % 3 == 2);
        final top = 1 - r / rings; // 1 en la cima
        var col = groove ? _groove : _plate;
        // Los del cielo: una franja oscura por el lomo y manchas claras (se
        // lee el dibujo del animal, no una llanura gris).
        if (kind.realm == TitanRealm.cielo && !reduced) {
          final ph = s / segs * 2 * math.pi;
          final spine = math.cos(ph).abs() > 0.97;
          final spot = (r * 7 + s * 13) % 11 == 0;
          if (spine) col = _groove * 0.9;
          if (spot) col = _rock;
        }
        // Musgo arriba (más en la cima, con manchas); los del cielo, sin
        // musgo: tapaba el dibujo y el lomo quedaba un plano gris claro.
        final moss = kind.realm == TitanRealm.cielo
            ? 0.0
            : (top - 0.45 + _jit(0.25)).clamp(0.0, 1.0);
        col = col * (1 - moss) + _moss * moss;
        col = _tint(col, 0.07);
        if (r == 0) {
          _t(inside, a, c, d, col, 0, 0, 0);
        } else {
          _t(inside, a, c, b, col, 0, 0, 0);
          _t(inside, b, c, d, col, 0, 0, 0);
        }
      }
    }
    // Borde dentado (escudos marginales) y la cara de abajo del borde.
    final rim = grid[rings];
    for (var s = 0; s < segs; s++) {
      final s1 = (s + 1) % segs;
      final a = rim[s], b = rim[s1];
      final mid = (a + b) * 0.5;
      final out = Vector3(mid.x, 0, mid.z)..normalize();
      final tip = mid + out * 9 + Vector3(0, -12, 0);
      final col = _tint(_groove * 1.25, 0.08);
      arrays.tri2(a, b, tip, col, 0, 0, 0);
      final inA = Vector3(a.x * 0.82, _rimY + 14, a.z * 0.82);
      final inB = Vector3(b.x * 0.82, _rimY + 14, b.z * 0.82);
      final under = _groove * 0.7;
      _t(Vector3(0, _topY, 0), a, inA, b, under, 0, 0, 0);
      _t(Vector3(0, _topY, 0), b, inA, inB, under, 0, 0, 0);
    }
  }

  /// Rocas y matas de pasto sobre el lomo (lo que más adelante será el
  /// suelo del pueblo, §8).
  void _shellLife() {
    _part('borde', _deckEdge);
    if (kind.realm == TitanRealm.cielo) _part('cresta', _dorsal);
    // Cresta de piedra: una fila de lajas a lo largo del lomo (§12.2).
    if (_look == ColossusKind.cresta) {
      for (var i = 0; i < 16; i++) {
        final u = kind.plaza + 0.08 + (i ~/ 2) / 8 * (0.85 - kind.plaza);
        final th = math.asin(u.clamp(0.0, 1.0));
        final ph = i.isEven ? 0.0 : math.pi;
        final base = _shellAt(th, ph, -1);
        final up =
            (_shellAt(th, ph, 10, false) - _shellAt(th, ph, -1, false))
              ..normalize();
        _part('aguja', () => _spire(base, up));
        _part('aguja', () => _spire(base, up));
      }
    }
    // Los del cielo, nubecitas pegadas al lomo (blancas, redondas); la
    // duna, pocas rocas.
    final rocks = switch (kind.realm) {
      TitanRealm.cielo => 22,
      _ => _look == ColossusKind.duna ? 10 : 34,
    };
    for (var i = 0; i < rocks; i++) {
      final th = math.sqrt(_rng.nextDouble()) * 0.75;
      final ph = _rng.nextDouble() * 2 * math.pi;
      if (_onPlaza(th)) continue;
      final base = _shellAt(th, ph, -1);
      final up = (_shellAt(th, ph, 10, false) - _shellAt(th, ph, -1, false))
        ..normalize();
      if (_look == ColossusKind.escarcha) {
        _part('aguja', () => _spire(base, up));
        continue;
      }
      // La isla, uno de cada tres es un árbol (asoma como una isla).
      if (_look == ColossusKind.arboleda ||
          (_look == ColossusKind.isla && i % 3 == 0)) {
        _part('pino', () => _pine(base, up));
        continue;
      }
      if (kind.realm == TitanRealm.cielo) {
        _part('nube', () => _puff(base, up));
        continue;
      }
      final size = 4 + _rng.nextDouble() * 9;
      final t = up.cross(Vector3(0, 0, 1))..normalize();
      final b = up.cross(t)..normalize();
      final pts = [
        for (var k = 0; k < 5; k++)
          base +
              t * (math.cos(k * 1.2566) * size * (0.8 + _jit(0.3))) +
              b * (math.sin(k * 1.2566) * size * (0.8 + _jit(0.3))),
      ];
      final tall = size * (0.8 + _rng.nextDouble() * 0.6);
      final peak = base + up * tall;
      final col = _tint(_rock, 0.12);
      _part('roca', () {
        for (var k = 0; k < 5; k++) {
          _t(base, pts[k], pts[(k + 1) % 5], peak, col, 0, 0, 0);
        }
      });
      // Cono bajo: la cápsula hasta media altura, del ancho de la base.
      final r = size * 0.95;
      _prop(base + up * (tall * 0.3), up, r, tall * 0.3 - r * 0.5);
    }
    final tufts = switch (_look) {
      ColossusKind.isla => 160,
      _ => kind.realm == TitanRealm.cielo ? 30 : 90,
    };
    _part('pasto', () => _tufts(tufts));
  }

  void _tufts(int tufts) {
    for (var i = 0; i < tufts; i++) {
      final th = math.sqrt(_rng.nextDouble()) * 0.95;
      final ph = _rng.nextDouble() * 2 * math.pi;
      // En la isla también hay pasto en la plaza (va sobre sus losas).
      final plazaGrass = _look == ColossusKind.isla && _onPlaza(th);
      if (_onPlaza(th) && !plazaGrass) continue;
      // Hundida 1,5 u: nada queda en el aire sobre una cara del lomo.
      final base = plazaGrass
          ? Vector3(
              kind.shellW * math.sin(th) * math.sin(ph),
              kind.plazaY - 0.5,
              kind.shellL * math.sin(th) * math.cos(ph),
            )
          : _shellAt(th, ph, -1.5);
      final up = (_shellAt(th, ph, 10, false) - _shellAt(th, ph, -1.5, false))
        ..normalize();
      final h = 5 + _rng.nextDouble() * 7;
      for (var k = 0; k < 3; k++) {
        final a = k * 2.094 + _jit(0.4);
        final side = Vector3(math.cos(a), 0, math.sin(a)) * 2.2;
        final lean = Vector3(math.cos(a), 0, math.sin(a)) * (h * 0.35);
        arrays.tri2(
          base - side,
          base + side,
          base + up * h + lean,
          _tint(_grass, 0.15),
          0,
          0,
          0,
        );
      }
    }
  }

  /// El borde del lomo (§12.6.1): un anillo de piedras bajas donde ya no
  /// se puede seguir caminando ([ColossusCollider.edge]): avisa antes de
  /// la caída.
  void _deckEdge() {
    const n = 72;
    final th = math.asin(ColossusCollider.edge + 0.01);
    final col = _tint(_groove * 1.1, 0.05);
    for (var i = 0; i < n; i++) {
      final ph = (i + _jit(0.2)) / n * 2 * math.pi;
      final base = _shellAt(th, ph, -0.5, false);
      final up = (_shellAt(th, ph, 10, false) - _shellAt(th, ph, -1, false))
        ..normalize();
      final t = up.cross(Vector3(0, 1, 0));
      if (t.length2 < 1e-6) continue;
      t.normalize();
      final b = up.cross(t)..normalize();
      final w = 1.6 + _rng.nextDouble() * 0.8, h = 2.2 + _rng.nextDouble() * 1.4;
      final pts = [
        for (var k = 0; k < 4; k++)
          base +
              t * (math.cos(k * math.pi / 2 + 0.6) * w * 1.6) +
              b * (math.sin(k * math.pi / 2 + 0.6) * w),
      ];
      final tip = base + up * h;
      final under = base - up * 3;
      for (var k = 0; k < 4; k++) {
        _t(under, pts[k], pts[(k + 1) % 4], tip, _tint(col, 0.06), 0, 0, 0);
      }
      _prop(base + up * (h * 0.4), up, w * 1.6, h * 0.4);
    }
  }

  /// Cresta dorsal de los del cielo (§12.2): aletas altas en fila por el
  /// lomo, adelante y atrás de la plaza, más altas que el piso de la
  /// plaza (se ven desde ahí sobre el horizonte del lomo: se lee el
  /// animal).
  void _dorsal() {
    const n = 7;
    final col = _tint(_groove * 0.85, 0.03);
    for (final ph in [0.0, math.pi]) {
      for (var i = 0; i < n; i++) {
        final u = kind.plaza + 0.1 + i / (n - 1) * (0.78 - kind.plaza - 0.1);
        final th = math.asin(u);
        final base = _shellAt(th, ph, -1, false);
        final up = (_shellAt(th, ph, 10, false) - _shellAt(th, ph, -1, false))
          ..normalize();
        // Hasta unos 25 u sobre la plaza, más bajas hacia la punta.
        final above = kind.plazaY - base.y;
        final h = math.max(8.0, above + 16 - i * 2.0);
        final along = Vector3(0, 0, ph == 0 ? 1 : -1);
        final side = up.cross(along)..normalize();
        final len = 26 - i * 2.0;
        // Hoja fina, inclinada hacia atrás (afuera).
        final a = base + along * len, b = base - along * len;
        final tip = base + up * h - along * (len * 0.6);
        for (final sg in [1.0, -1.0]) {
          final o = side * (1.2 * sg);
          _t(base - side * (4 * sg), a + o, tip + o * 0.3, b + o, col, 0, 0, 0);
        }
        final under = base - up * 5;
        _t(under, a + side * 1.2, a - side * 1.2, tip, col * 0.9, 0, 0, 0);
        _t(under, b + side * 1.2, b - side * 1.2, tip, col * 0.9, 0, 0, 0);
        // La hoja, a lo largo de su pie (también lo que sube del lomo).
        _prop(base + up * 3, along, 5, len);
      }
    }
  }

  /// Si el ángulo [theta] (desde la cima) cae en la plaza.
  /// Nubecita pegada al lomo de los del cielo (§12.2): tres bolas
  /// facetadas, chatas y blancas.
  void _puff(Vector3 base, Vector3 up) {
    final t = up.cross(Vector3(0, 0, 1))..normalize();
    final b = up.cross(t)..normalize();
    final r0 = 6 + _rng.nextDouble() * 7;
    for (var k = 0; k < 3; k++) {
      final a = _rng.nextDouble() * 2 * math.pi;
      final c = base + (t * math.cos(a) + b * math.sin(a)) * (r0 * 0.7 * k / 2);
      final r = r0 * (1 - 0.2 * k);
      const n = 6;
      final ring = [
        for (var q = 0; q < n; q++)
          c +
              t * (math.cos(q * 2 * math.pi / n) * r) +
              b * (math.sin(q * 2 * math.pi / n) * r) +
              up * (r * 0.25),
      ];
      final top = c + up * (r * 0.8);
      final col = _tint(_rock, 0.04);
      for (var q = 0; q < n; q++) {
        _t(c, ring[q], ring[(q + 1) % n], top, col, 0, 0, 0);
        _t(top, ring[q], ring[(q + 1) % n], c - up * 2, col * 0.92, 0, 0, 0);
      }
    }
  }

  bool _onPlaza(double theta) =>
      kind.plaza > 0 && math.sin(theta) < kind.plaza + 0.04;

  /// Aguja de cristal de hielo (Guardaescarcha): un prisma de 4 caras en
  /// punta, un poco inclinado.
  void _spire(Vector3 base, Vector3 up) {
    final h = 14 + _rng.nextDouble() * 22, w = 2.5 + _rng.nextDouble() * 2.5;
    final lean = Vector3(_jit(0.3), 0, _jit(0.3));
    final axis = (up + lean)..normalize();
    final t = axis.cross(Vector3(0, 0, 1))..normalize();
    final b = axis.cross(t)..normalize();
    final ring = [
      for (var k = 0; k < 4; k++) base + (k.isEven ? t : b) * (k < 2 ? w : -w),
    ];
    final tip = base + axis * h;
    final col = _tint(_rock, 0.08);
    for (var k = 0; k < 4; k++) {
      _t(base, ring[k], ring[(k + 1) % 4], tip, col, 0, 0, 0);
    }
    _prop(base + axis * (h * 0.4), axis, w * 1.2, h * 0.4);
  }

  /// Pino chico (Arboleda andante): tronco y dos conos de copa.
  void _pine(Vector3 base, Vector3 up) {
    final h = 16 + _rng.nextDouble() * 16;
    final t = up.cross(Vector3(0, 0, 1))..normalize();
    final b = up.cross(t)..normalize();
    final trunk = Vector3(0.36, 0.26, 0.17);
    void cone(Vector3 at, double r, double tall, Vector3 col, int n) {
      final tip = at + up * tall;
      final pts = [
        for (var k = 0; k < n; k++)
          at +
              t * (math.cos(k * 2 * math.pi / n) * r) +
              b * (math.sin(k * 2 * math.pi / n) * r),
      ];
      for (var k = 0; k < n; k++) {
        _t(at, pts[k], pts[(k + 1) % n], tip, _tint(col, 0.06), 0, 0, 0);
      }
    }

    cone(base, 1.4, h * 0.45, trunk, 4);
    // El tronco (la copa empieza alta: se pasa por debajo).
    _prop(base + up * (h * 0.2), up, 1.6, h * 0.2);
    cone(base + up * (h * 0.25), h * 0.3, h * 0.5, _rock, 6);
    cone(base + up * (h * 0.55), h * 0.22, h * 0.45, _rock * 1.1, 6);
  }

  // ── Cuerpo, cuello, cabeza y cola ───────────────────────────────────

  void _body() {
    // La piel que asoma entre el caparazón y el peto.
    final rings = reduced ? 4 : 10, segs = reduced ? 10 : 28;
    final c = Vector3(0, 70, 0);
    const rx = 112.0, ry = 32.0, rz = 152.0;
    final grid = List.generate(
      rings + 1,
      (r) => List.generate(segs, (s) {
        final th = r / rings * math.pi;
        final ph = s / segs * 2 * math.pi;
        return Vector3(
          c.x + rx * math.sin(th) * math.sin(ph),
          c.y + ry * math.cos(th),
          c.z + rz * math.sin(th) * math.cos(ph),
        );
      }),
    );
    for (var r = 0; r < rings; r++) {
      for (var s = 0; s < segs; s++) {
        final s1 = (s + 1) % segs;
        final col = _tint(r > rings / 2 ? _belly : _skin, 0.06);
        final a = grid[r][s], b = grid[r][s1];
        final cc = grid[r + 1][s], d = grid[r + 1][s1];
        _t(c, a, cc, b, col, 0, 0, 0);
        _t(c, b, cc, d, col, 0, 0, 0);
      }
    }
  }

  /// Un tubo por [centers] (anillos perpendiculares), con su articulación
  /// por anillo. Arrugas: los anillos alternan un poco el radio.
  void _tube(
    List<Vector3> centers,
    List<double> radii,
    List<int> joints,
    Vector3 color, {
    int? sides,
    bool wrinkles = true,
  }) {
    final n = sides ?? (reduced ? 6 : 12);
    final rings = <List<Vector3>>[];
    for (var q = 0; q < centers.length; q++) {
      final along = q + 1 < centers.length
          ? centers[q + 1] - centers[q]
          : centers[q] - centers[q - 1];
      along.normalize();
      var ref = Vector3(0, 1, 0);
      if (along.dot(ref).abs() > 0.9) ref = Vector3(0, 0, 1);
      final u = along.cross(ref)..normalize();
      final v = u.cross(along)..normalize();
      final r =
          radii[q] *
          (wrinkles && !reduced && q > 0 && q < centers.length - 1
              ? (q.isEven ? 1.06 : 0.95)
              : 1);
      rings.add([
        for (var k = 0; k < n; k++)
          centers[q] +
              u * (math.cos(k / n * 2 * math.pi) * r) +
              v * (math.sin(k / n * 2 * math.pi) * r),
      ]);
    }
    for (var q = 0; q + 1 < rings.length; q++) {
      final mid = (centers[q] + centers[q + 1]) * 0.5;
      for (var k = 0; k < n; k++) {
        final k1 = (k + 1) % n;
        final col = _tint(color, 0.05);
        _t(
          mid,
          rings[q][k],
          rings[q + 1][k],
          rings[q][k1],
          col,
          joints[q],
          joints[q + 1],
          joints[q],
        );
        _t(
          mid,
          rings[q][k1],
          rings[q + 1][k],
          rings[q + 1][k1],
          col,
          joints[q],
          joints[q + 1],
          joints[q + 1],
        );
      }
    }
  }

  void _neckAndHead() {
    const nj = ColossusShape.neckJ, hj = ColossusShape.headJ;
    final steps = reduced ? 2 : 6;
    final pts = <Vector3>[], radii = <double>[], joints = <int>[];
    // Empieza dentro del cuerpo (no se ve la unión al girar).
    pts.add(_on(nj, 0, -4, -30));
    radii.add(32);
    joints.add(ColossusShape.body);
    for (var q = 0; q <= steps; q++) {
      final t = q / steps;
      pts.add(_on(nj, 0, 0, t * kind.dims.neck));
      radii.add(31 - 8 * t);
      joints.add(q == steps ? hj : nj);
    }
    _tube(pts, radii, joints, _skin);
    // Cabeza: un bloque facetado, más ancho atrás, con pico y ojos.
    final segs = reduced ? 6 : 10;
    final len = kind.dims.head;
    final sections = reduced ? [0.0, 0.6, 1.0] : [0.0, 0.25, 0.55, 0.8, 1.0];
    final widths = reduced ? [21.0, 18.0, 8.0] : [21.0, 22.0, 18.0, 13.0, 6.0];
    final heights = reduced ? [19.0, 15.0, 6.0] : [19.0, 19.0, 15.0, 11.0, 5.0];
    final rings = <List<Vector3>>[];
    for (var q = 0; q < sections.length; q++) {
      rings.add([
        for (var k = 0; k < segs; k++)
          _on(
            hj,
            math.cos(k / segs * 2 * math.pi) * widths[q],
            math.sin(k / segs * 2 * math.pi) * heights[q] + 2,
            sections[q] * len,
          ),
      ]);
    }
    final hc = _on(hj, 0, 2, len * 0.45);
    for (var q = 0; q + 1 < rings.length; q++) {
      for (var k = 0; k < segs; k++) {
        final k1 = (k + 1) % segs;
        // Pico (último tramo) del color del hueso; arriba más oscuro.
        final lower = k > segs / 2;
        final col = q == rings.length - 2
            ? _bone
            : _tint(lower ? _belly : _skin * 0.92, 0.05);
        _t(hc, rings[q][k], rings[q + 1][k], rings[q][k1], col, hj, hj, hj);
        _t(
          hc,
          rings[q][k1],
          rings[q + 1][k],
          rings[q + 1][k1],
          col,
          hj,
          hj,
          hj,
        );
      }
    }
    // Punta del pico.
    final tip = _on(hj, 0, -2, len + 8);
    final last = rings.last;
    for (var k = 0; k < segs; k++) {
      _t(hc, last[k], last[(k + 1) % segs], tip, _bone, hj, hj, hj);
    }
    // Ojos: un rombo oscuro sobre un aro claro a cada lado, grandes para
    // que la cara se lea de lejos (pedido 2026-12-08).
    for (final side in [-1.0, 1.0]) {
      final c = _on(hj, side * 20.5, 8, len * 0.42);
      final out = _axis(hj, 0) * side;
      final up = _axis(hj, 1), fwd = _axis(hj, 2);
      for (final (lift, h, w, col) in [
        (1.2, 7.0, 9.0, _bone * 1.15),
        (1.9, 4.6, 6.0, _eye),
      ]) {
        final e = c + out * lift;
        final pts = [e + up * h, e + fwd * w, e - up * h, e - fwd * w];
        for (var k = 0; k < 4; k++) {
          _t(c, pts[k], pts[(k + 1) % 4], e + out * 0.6, col, hj, hj, hj);
        }
      }
    }
  }

  void _tail() {
    const tj = ColossusShape.tailJ;
    final steps = reduced ? 2 : 4;
    _tube(
      [
        _on(tj, 0, 0, -20),
        for (var q = 0; q <= steps; q++)
          _on(tj, 0, 0, q / steps * kind.dims.tail),
      ],
      [20, for (var q = 0; q <= steps; q++) 19 * (1 - q / steps) + 0.5],
      [ColossusShape.body, for (var q = 0; q <= steps; q++) tj],
      _skin,
      sides: reduced ? 5 : 9,
      wrinkles: false,
    );
  }

  /// Aleta (mar y cielo, §12.2): muslo fino y una paleta chata y ancha
  /// desde la rodilla, que sigue más allá del pie. Sin pie ni garras.
  void _fin(int leg) {
    final th = ColossusShape.thigh(leg), sh = th + 1;
    final hip = _on(th, 0, 0, 0);
    final knee = _on(sh, 0, 0, 0);
    final foot = _on(sh, 0, kind.dims.lower, 0);
    _tube(
      [hip + (hip - knee).normalized() * 14, hip, knee],
      [20, 19, 16],
      [th, th, sh],
      _skin,
    );
    final along = (foot - knee)..normalize();
    // Ancho hacia adelante (en reposo la pata baja y la paleta mira al
    // costado); la manta, enorme.
    final wide = _look == ColossusKind.manta ? 1.9 : 1.0;
    final fwd = Vector3(0, 0, 1);
    final side = along.cross(fwd)..normalize();
    final len =
        kind.dims.lower * (_look == ColossusKind.manta ? 2.4 : 1.7);
    final stations = [
      (0.0, 22.0),
      (0.35, 55.0 * wide),
      (0.75, 48.0 * wide),
      (1.0, 12.0),
    ];
    final top = <Vector3>[], bot = <Vector3>[];
    for (final (t, w) in stations) {
      final c = knee + along * (len * t);
      // Barrida hacia atrás al ir hacia la punta.
      final back = fwd * (-w * 0.35 * t);
      top.add(c + fwd * (w * 0.5) + back);
      bot.add(c - fwd * (w * 0.5) + back);
    }
    // Sólida (§12.6.2): cápsulas a lo ancho de la paleta, de un tramo al
    // siguiente, tan juntas que nada pasa entre ellas.
    const lines = 9;
    for (var q = 0; q < stations.length - 1; q++) {
      for (var i = 0; i < lines; i++) {
        final f = i / (lines - 1);
        final p0 = bot[q] + (top[q] - bot[q]) * f;
        final p1 = bot[q + 1] + (top[q + 1] - bot[q + 1]) * f;
        final d = p1 - p0;
        final gap = math.max(
          (top[q] - bot[q]).length,
          (top[q + 1] - bot[q + 1]).length,
        ) / (lines - 1);
        final r = math.max(4.0, gap * 0.6);
        if (d.length < 1e-3) continue;
        _prop((p0 + p1) * 0.5, d, r, d.length / 2, sh);
      }
    }
    const thick = 3.0;
    for (var q = 0; q < stations.length - 1; q++) {
      final a = top[q], b = top[q + 1], c = bot[q + 1], d = bot[q];
      final mid = (a + b + c + d) * 0.25;
      for (final sgn in [1.0, -1.0]) {
        final o = side * (thick * sgn);
        // Cada cara mira hacia su lado (el «adentro» queda del otro).
        final inner = mid - side * (10 * sgn);
        final col = _tint(sgn > 0 ? _skin : _belly * 0.9, 0.05);
        _t(inner, a + o, b + o, c + o, col, sh, sh, sh);
        _t(inner, a + o, c + o, d + o, col, sh, sh, sh);
      }
      // Bordes de adelante y de atrás.
      final rim = _skin * 0.8;
      final t = side * thick;
      _t(mid, a + t, a - t, b - t, rim, sh, sh, sh);
      _t(mid, a + t, b - t, b + t, rim, sh, sh, sh);
      _t(mid, d + t, c - t, d - t, rim, sh, sh, sh);
      _t(mid, d + t, c + t, c - t, rim, sh, sh, sh);
    }
  }

  void _leg(int leg) {
    if (kind.fins) {
      _fin(leg);
      return;
    }
    final th = ColossusShape.thigh(leg), sh = th + 1;
    final hip = _on(th, 0, 0, 0);
    final knee = _on(sh, 0, 0, 0);
    final foot = _on(sh, 0, kind.dims.lower, 0);
    final steps = reduced ? 1 : 3;
    final pts = <Vector3>[], radii = <double>[], joints = <int>[];
    // Desde dentro del cuerpo: la unión no se ve al mover la pata.
    pts.add(hip + (hip - knee).normalized() * 18);
    radii.add(30);
    joints.add(th);
    for (var q = 0; q <= steps; q++) {
      pts.add(hip + (knee - hip) * (q / steps));
      radii.add(29 - 3 * q / steps);
      joints.add(q == steps ? sh : th);
    }
    for (var q = 1; q <= steps; q++) {
      // Termina dentro del pie (la columna), sin bajar del suelo.
      pts.add(knee + (foot - knee) * (0.78 * q / steps));
      radii.add(26 + 3 * q / steps);
      joints.add(sh);
    }
    _tube(pts, radii, joints, _skin);
    // Pie: una columna ancha y baja (como de elefante) con garras.
    final n = reduced ? 6 : 12;
    final top = foot + Vector3(0, 15, 0);
    final ringTop = <Vector3>[], ringBot = <Vector3>[];
    for (var k = 0; k < n; k++) {
      final a = k / n * 2 * math.pi;
      final d = Vector3(math.cos(a), 0, math.sin(a));
      ringTop.add(top + d * 30);
      ringBot.add(foot + d * 33);
    }
    final mid = (top + foot) * 0.5;
    for (var k = 0; k < n; k++) {
      final k1 = (k + 1) % n;
      final col = _tint(_skin * 0.85, 0.05);
      _t(mid, ringTop[k], ringBot[k], ringTop[k1], col, sh, sh, sh);
      _t(mid, ringTop[k1], ringBot[k], ringBot[k1], col, sh, sh, sh);
      _t(mid, ringTop[k], ringTop[k1], top, col, sh, sh, sh);
      _t(mid, ringBot[k1], ringBot[k], foot, _skin * 0.6, sh, sh, sh);
    }
    if (reduced) return;
    // Garras hacia adelante y afuera.
    final side = ColossusShape.side(leg);
    for (var c = 0; c < 4; c++) {
      // De adelante (0) hacia afuera (~1 rad).
      final a = c * 0.33;
      final d = Vector3(side * math.sin(a), 0, math.cos(a));
      final base = foot + d * 31 + Vector3(0, 3, 0);
      final t = d.cross(Vector3(0, 1, 0))..normalize();
      final tip = base + d * 10 + Vector3(0, -2.5, 0);
      final p = [base + t * 4, base + Vector3(0, 6, 0), base - t * 4];
      for (var k = 0; k < 3; k++) {
        _t(base - d * 3, p[k], p[(k + 1) % 3], tip, _bone, sh, sh, sh);
      }
    }
  }
}

/// Lo que sale del isolate: las dos mallas intercaladas y los marcos de
/// reposo.
class ColossusMeshData {
  ColossusMeshData(
    this.near,
    this.nearIdx,
    this.far,
    this.farIdx,
    this.rest,
    this.props,
  );
  final Float32List near, far;
  final TypedData nearIdx, farIdx;
  final Float64List rest;

  /// Lo sólido de encima ([ColossusMesh.props]).
  final Float32List props;

  static ColossusMeshData build([ColossusKind kind = ColossusKind.tortuga]) {
    final n = ColossusMesh(kind: kind);
    final f = ColossusMesh(reduced: true, kind: kind);
    return ColossusMeshData(
      n.arrays.interleaved(),
      n.arrays.indices(),
      f.arrays.interleaved(),
      f.arrays.indices(),
      n.rest,
      Float32List.fromList(n.props),
    );
  }
}
