import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// El sedal como cuerda (`pesca_y_cocina.md` §4.2.14, TABLERO 15): una
/// cadena de puntos con peso (Verlet, a paso fijo) atada a la punta de la
/// caña y al corcho. Flojo cuelga con su curva y la punta que toca el agua
/// flota encima; tenso se pone recto y, cerca del tope, vibra.
///
/// Desde la pesca v3 (§4.2.15) la curva sale de la gravedad: una sola
/// parábola entre la punta y el corcho, cuya flecha da el hilo que sobra
/// (con tope). El carrete recoge el sobrante y el viento apenas la mece.
/// La cadena Verlet queda solo para `--sedal-viejo` (las fotos de antes).
class FishingLine {
  FishingLine({this.segments = 24});

  /// Tramos de la cuerda.
  final int segments;

  /// Paso fijo de la física (nunca atado al cuadro).
  static const step = 1 / 120;

  /// Gravedad en u/s²: la cuerda es liviana y el viento la frena.
  static const gravity = 2.6;

  /// Frenado por el aire (por paso) de la cadena de antes.
  static const drag = 0.04;

  /// Solo fotos (`--sedal-viejo`): el sedal de antes de la pesca v3 (la
  /// cadena Verlet que se columpiaba), para comparar.
  static bool legacy = false;

  /// Rapidez (1/s) con que lo que flota sigue a las olas: la mitad del
  /// vaivén de una ola de ~2 s.
  static const waveFollow = 2.0;

  /// Cuánto más larga que la distancia es la cuerda floja (tenso 0) y
  /// tensa (tenso 1).
  static const slackLoose = 0.1, slackTight = 0.002;

  /// Desde qué tensión vibra, y cuánto a tope (u).
  static const hum = 0.75, humAmp = 0.006;

  /// Vueltas del resolvedor de largos por paso.
  static const iterations = 8;

  final List<vm.Vector3> points = [];
  final List<vm.Vector3> _prev = [];
  final List<double> _floor = [];
  final List<double> _floorS = [];

  /// Lo que flota sobre el agua (u): se ve entera, sin hundirse a ratos.
  static const lift = 0.004;
  double _acc = 0;

  /// El largo de reposo de un tramo para [len] de punta a corcho.
  static double restOf(double len, double taut, int segments) {
    final t = taut.clamp(0.0, 1.0);
    final slack = slackTight + (slackLoose - slackTight) * (1 - t) * (1 - t);
    return len * (1 + slack) / segments;
  }

  /// Pone la cuerda recta de [from] a [to] (al lanzar o al empezar).
  void reset(vm.Vector3 from, vm.Vector3 to) {
    points.clear();
    _prev.clear();
    for (var i = 0; i <= segments; i++) {
      final t = i / segments;
      final p = from * (1 - t) + to * t;
      points.add(p);
      _prev.add(p.clone());
    }
    _floorS.clear();
    _slack = double.nan;
    _windNow = 0;
    _acc = 0;
  }

  /// Avanza [dt] segundos con los extremos en [from] (punta) y [to]
  /// (corcho). [up] es el arriba local; [surfaceAt] da el radio del agua
  /// (o del suelo) en una dirección: la cuerda no se hunde, flota sobre
  /// las olas de verdad (con el radio del corcho para todo, el agua que
  /// sube la tapaba a pedazos y se veía quebrada). Se mira una vez por
  /// punto y cuadro. [taut] 0..1, [clock] para la vibración.
  ///
  /// [wind]: hacia dónde sopla × su fuerza 0..1 (null: calma). Corre de
  /// lado el medio, a lo sumo [windMax] × (1 − tenso)², lento.
  /// [strain]: la tensión del minijuego 0..1, de la que sale la vibración
  /// (null: la da [taut], como antes).
  void update(double dt, vm.Vector3 from, vm.Vector3 to, vm.Vector3 up,
      double Function(vm.Vector3 unitDirection) surfaceAt, double taut,
      double clock, {vm.Vector3? wind, double? strain}) {
    if (points.length != segments + 1) reset(from, to);
    while (_floor.length < points.length) {
      _floor.add(0);
    }
    for (var i = 1; i < segments; i++) {
      _floor[i] = surfaceAt(points[i].normalized());
    }
    _floor[0] = _floor[1];
    _floor[segments] = _floor[segments - 1];
    // El suelo facetado de la orilla, alisado (2 pasadas de 1-2-1): si no,
    // la cuerda tirada encima copiaba cada faceta y salía en zigzag.
    for (var pass = 0; pass < 2; pass++) {
      var before = _floor[0];
      for (var i = 1; i < segments; i++) {
        final here = _floor[i];
        _floor[i] = (before + 2 * here + _floor[i + 1]) / 4;
        before = here;
      }
    }
    // Las olas, con retraso ([waveFollow]): lo que flota se mece menos que
    // el agua (§4.2.15). Si no, el sedal copiaba cada ola de la bahía
    // mientras el corcho seguía quieto, y se veía demasiado vaivén.
    final kf = legacy ? 1.0 : 1 - math.exp(-waveFollow * dt);
    while (_floorS.length < points.length) {
      _floorS.add(double.nan);
    }
    for (var i = 1; i < segments; i++) {
      final s = _floorS[i];
      _floorS[i] = s.isNaN ? _floor[i] : s + (_floor[i] - s) * kf;
      _floor[i] = _floorS[i] + lift;
    }
    if (!legacy) {
      _updateCurve(dt, from, to, up, taut, wind);
    } else {
      _updateVerlet(dt, from, to, up, taut);
    }
    final s = strain ?? taut;
    _hum = s > hum ? humAmp * (s - hum) / (1 - hum) : 0;
    _clock = clock;
  }

  double _hum = 0, _clock = 0;

  /// La cadena de antes (0.5.4), solo con `--sedal-viejo`.
  void _updateVerlet(
      double dt, vm.Vector3 from, vm.Vector3 to, vm.Vector3 up, double taut) {
    final rest = restOf(from.distanceTo(to), taut, segments);
    _acc = math.min(_acc + dt, 0.1);
    final g = up * (-gravity * step * step);
    final tmp = vm.Vector3.zero();
    while (_acc >= step) {
      _acc -= step;
      for (var i = 1; i < segments; i++) {
        final p = points[i], q = _prev[i];
        tmp
          ..setFrom(p)
          ..sub(q)
          ..scale(1 - drag);
        q.setFrom(p);
        p
          ..add(tmp)
          ..add(g);
      }
      points.first.setFrom(from);
      points.last.setFrom(to);
      for (var k = 0; k < iterations; k++) {
        for (var i = 0; i < segments; i++) {
          final a = points[i], b = points[i + 1];
          tmp
            ..setFrom(b)
            ..sub(a);
          final d = tmp.length;
          if (d < 1e-9) continue;
          final diff = (d - rest) / d;
          final wa = i == 0 ? 0.0 : 0.5, wb = i + 1 == segments ? 0.0 : 0.5;
          final s = wa + wb;
          if (s == 0) continue;
          a.addScaled(tmp, diff * wa / s);
          b.addScaled(tmp, -diff * wb / s);
        }
        if (taut > 0.9) {
          final k2 = (taut - 0.9) * 2;
          for (var i = 1; i < segments; i++) {
            final t = i / segments;
            tmp
              ..setFrom(from)
              ..scale(1 - t)
              ..addScaled(to, t)
              ..sub(points[i]);
            points[i].addScaled(tmp, k2);
          }
        }
      }
      for (var i = 1; i < segments; i++) {
        final p = points[i];
        final r = p.length;
        if (r < _floor[i]) p.scale(_floor[i] / r);
      }
    }
  }

  // ── La curva (pesca v3, §4.2.15) ──────────────────────────────────────

  /// La flecha (cuánto baja el medio bajo la recta) tiene tope: 8 % de la
  /// distancia y nunca más de 0,6 u. En reposo, el carrete la deja en
  /// [sagRest] de ese tope.
  static const sagFrac = 0.08, sagMax = 0.6, sagRest = 0.6;

  /// Lo más que sobra de hilo: 10 % de la distancia.
  static const slackMaxFrac = 0.10;

  /// El carrete recoge lo que sobra de más con algo de freno (1/s).
  static const reel = 1.2;

  /// El viento: lo más que corre de lado el medio del sedal (u, a fuerza 1
  /// y flojo del todo), con qué rapidez lo sigue (1/s) y el vaivén lento
  /// (s por vaivén, y cuánto de la corrida va y viene).
  static const windMax = 0.08, windFollow = 0.8, windPeriod = 2.4,
      windSway = 0.3;

  double _slack = double.nan, _lastD = 0, _windNow = 0, _t = 0;
  final vm.Vector3 _c = vm.Vector3.zero(), _down = vm.Vector3.zero(),
      _sideV = vm.Vector3.zero();

  /// El hilo que sobra ahora (u): la distancia más esto es lo que hay
  /// afuera.
  double get slack => _slack.isNaN ? 0 : _slack;

  /// La flecha de [len] con [slack] de sobra (parábola: L ≈ d + 8f²/3d),
  /// con su tope.
  static double sagOf(double len, double slack) => math.min(
      math.sqrt(math.max(0.0, 3 * len * slack / 8)),
      math.min(sagFrac * len, sagMax));

  void _updateCurve(double dt, vm.Vector3 from, vm.Vector3 to, vm.Vector3 up,
      double taut, vm.Vector3? wind) {
    final d = from.distanceTo(to);
    final loose = (1 - taut.clamp(0.0, 1.0)) * (1 - taut.clamp(0.0, 1.0));
    // Lo que el carrete quiere dejar: la flecha de reposo.
    final fRest = sagRest * math.min(sagFrac * d, sagMax);
    final want = d < 1e-6 ? 0.0 : 8 * fRest * fRest / (3 * d);
    if (_slack.isNaN) {
      _slack = want;
      _lastD = d;
    }
    // Si el corcho se acerca, sobra hilo; si se aleja, se gasta lo que
    // sobraba. Y el carrete recoge el sobrante con freno.
    _slack = (_slack + _lastD - d).clamp(0.0, slackMaxFrac * d);
    _lastD = d;
    _slack += (want - _slack) * (1 - math.exp(-reel * dt));
    // Tenso, la curva se endereza por más hilo que sobre (el pez que
    // tira lo estira): × (1 − tenso)².
    final f = sagOf(d, _slack) * loose;
    // Abajo, de través a la recta.
    _c
      ..setFrom(to)
      ..sub(from);
    if (d > 1e-6) _c.scale(1 / d);
    _down
      ..setFrom(up)
      ..scale(-1)
      ..addScaled(_c, up.dot(_c));
    if (_down.length2 > 1e-9) _down.normalize();
    // El viento: de lado a la recta, lento y poco.
    _sideV
      ..setFrom(_c)
      ..crossInto(up, _sideV);
    if (_sideV.length2 > 1e-9) _sideV.normalize();
    final target = wind == null ? 0.0 : wind.dot(_sideV) * windMax * loose;
    _windNow += (target - _windNow) * (1 - math.exp(-windFollow * dt));
    _t += dt;
    final lean = _windNow *
        (1 - windSway + windSway * math.sin(_t * 2 * math.pi / windPeriod));
    for (var i = 1; i < segments; i++) {
      final s = i / segments;
      final bow = 4 * s * (1 - s);
      points[i]
        ..setFrom(from)
        ..scale(1 - s)
        ..addScaled(to, s)
        ..addScaled(_down, f * bow)
        ..addScaled(_sideV, lean * bow);
      // Lo que toca el agua (o el suelo), encima.
      final r = points[i].length;
      if (r < _floor[i]) points[i].scale(_floor[i] / r);
    }
    points.first.setFrom(from);
    points.last.setFrom(to);
  }

  /// La vibración (u) del punto [i] cerca del tope: una onda que corre por
  /// la cuerda; 0 en los extremos.
  double humAt(int i) {
    if (_hum == 0) return 0;
    final t = i / segments;
    return _hum * math.sin(math.pi * t) * math.sin(_clock * 55 + t * 9);
  }

  /// Cuánto cuelga el punto más bajo bajo la recta (u), para pruebas y
  /// fotos.
  double sagBelow(vm.Vector3 up) {
    if (points.length < 3) return 0;
    final a = points.first, b = points.last;
    var most = 0.0;
    for (var i = 1; i < points.length - 1; i++) {
      final t = i / segments;
      final line = a * (1 - t) + b * t;
      most = math.max(most, (line - points[i]).dot(up));
    }
    return most;
  }
}
