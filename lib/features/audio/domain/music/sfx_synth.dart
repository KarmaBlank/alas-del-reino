/// Los efectos sintetizados (`audio.md` §10): pasos según el suelo, roce
/// de hierbas, soplo de los hilos de viento, recoger y el ¡pum! de los
/// colosos. Ruido filtrado y senos, sin archivos. Dart puro: corre en el
/// isolate de la música y se prueba con `flutter test`.
library;

import 'dart:math' as math;
import 'dart:typed_data';

import '../sfx_rules.dart';
import 'synth.dart';

const _twoPi = 2 * math.pi;

/// Ruido blanco determinista (xorshift de 32 bits), en −1..1.
class _White {
  _White(int seed) : _s = (seed & 0xffffffff) | 1;
  int _s;

  double next() {
    var x = _s;
    x ^= (x << 13) & 0xffffffff;
    x ^= x >> 17;
    x ^= (x << 5) & 0xffffffff;
    _s = x == 0 ? 1 : x;
    return _s / 0x7fffffff - 1;
  }

  /// 0..1.
  double unit() => (next() + 1) / 2;
}

/// Pasabanda de estado variable (Chamberlin).
class _Band {
  _Band(double hz, {this.q = 1.2}) {
    tune(hz);
  }
  double _low = 0, _band = 0, _f = 0.1;
  final double q;

  void tune(double hz) =>
      _f = 2 * math.sin(math.pi * math.min(hz, musicRate / 6) / musicRate);

  double run(double x) {
    _low += _f * _band;
    final high = x - _low - q * _band;
    _band += _f * high;
    return _band;
  }
}

/// Pasabajos de un polo.
class _Low {
  _Low(double hz) {
    tune(hz);
  }
  double _y = 0, _k = 1;

  void tune(double hz) => _k = 1 - math.exp(-_twoPi * hz / musicRate);

  double run(double x) => _y += (x - _y) * _k;
}

/// Un efecto sonando.
class _Voice {
  _Voice(this.e, int seed)
      : _n = _White(seed),
        _delay = (e.delay * musicRate).round() {
    final p = e.pan.clamp(0.0, 1.0) * math.pi / 2;
    _gl = math.cos(p);
    _gr = math.sin(p);
    // Variación de cada paso: ±15 % de tono y fuerza (§10.2). El agua
    // varía más (§10.11): tono 0,82–1,22 y fuerza 0,65–1,05, para que
    // ningún plip ni brazada se repita; el chapuzón, ±10 %.
    final wet = (e.kind == SfxKind.step && e.surface == Surface.water) ||
        e.kind == SfxKind.swim;
    final vary = e.kind == SfxKind.step || e.kind == SfxKind.brush;
    final (dp, dg) = wet
        ? (0.4, 0.4)
        : vary
            ? (0.3, 0.3)
            : e.kind == SfxKind.splash
                ? (0.2, 0.2)
                : (0.0, 0.0);
    _pitch = e.pitch * (1 - dp * (wet ? 0.45 : 0.5) + dp * _n.unit());
    _gain = e.gain * (1 - dg * (wet ? 0.875 : 0.5) + dg * _n.unit());
    _length = switch (e.kind) {
      SfxKind.step => switch (e.surface) {
          Surface.rock => 0.15,
          Surface.water => 0.3,
          _ => 0.35,
        },
      SfxKind.swim => 1.1 / _pitch.clamp(0.7, 1.4),
      SfxKind.brush => 0.3,
      SfxKind.whoosh => math.max(0.5, e.length),
      SfxKind.pickup => 0.8,
      SfxKind.colossus => 2.2,
      SfxKind.swish => 0.16 / _pitch.clamp(0.5, 2.0),
      SfxKind.hitFlesh => 0.18,
      SfxKind.hitHard => 0.15,
      SfxKind.hitWet => 0.25,
      SfxKind.clang => 0.4,
      SfxKind.parry => 0.8,
      SfxKind.cloth => 0.22,
      SfxKind.bowString => 0.3,
      SfxKind.spellFire => 0.6,
      SfxKind.spellIce => 0.6,
      SfxKind.spellZap => 0.45,
      SfxKind.spellEarth => 0.7,
      SfxKind.spellWater => 0.5,
      SfxKind.spellHeal => 0.9,
      SfxKind.spellWind => 0.5,
      SfxKind.hurt => 0.4,
      SfxKind.pant => 0.55,
      SfxKind.thump => 0.32,
      SfxKind.flap => 0.24 / _pitch.clamp(0.5, 2.0),
      SfxKind.glide => math.max(0.6, e.length),
      SfxKind.birdCall => 1.05,
      SfxKind.splash => 0.35 + 0.55 * e.bright,
      SfxKind.lineCast => 0.6,
      SfxKind.bobberPlop => 0.32,
      SfxKind.fishPlop => 0.2,
      SfxKind.heartUp => 1.0,
    };
    final p1 = _pitch;
    _b1 = switch (e.kind) {
      SfxKind.step => switch (e.surface) {
          Surface.grass => _Band(3000 * p1, q: 1.0),
          Surface.rock => _Band(1800 * p1, q: 0.8),
          Surface.water => _Band(600 * p1, q: 0.9),
          Surface.snow => _Band(2600 * p1, q: 1.1),
          _ => _Band(400 * p1),
        },
      SfxKind.brush => _Band(4200 * p1, q: 1.4),
      SfxKind.whoosh => _Band(400, q: 1.0),
      SfxKind.swish => _Band(600 * p1, q: 0.7),
      SfxKind.hitHard => _Band(2500 * p1, q: 0.9),
      SfxKind.hitWet => _Band(500 * p1, q: 0.8),
      SfxKind.clang || SfxKind.parry => _Band(5000, q: 0.8),
      SfxKind.cloth => _Band(900 * p1, q: 0.9),
      SfxKind.bowString => _Band(1400 * p1, q: 0.6),
      SfxKind.spellFire => _Band(900 * p1, q: 0.7),
      SfxKind.spellIce => _Band(6000 * p1, q: 1.2),
      SfxKind.spellZap => _Band(3500 * p1, q: 0.7),
      SfxKind.spellEarth => _Band(250 * p1, q: 0.8),
      SfxKind.spellWater || SfxKind.spellWind => _Band(500 * p1, q: 0.8),
      // El resoplido: aire en la banda de la voz.
      SfxKind.hurt => _Band(1100 * p1, q: 1.3),
      SfxKind.pant => _Band(900 * p1, q: 1.1),
      // El aire que empuja el ala, más grave cuanto más grande.
      SfxKind.flap => _Band(1300 * p1, q: 0.55),
      SfxKind.glide => _Band(900 * p1, q: 0.9),
      SfxKind.splash => _Band(600 * p1, q: 0.8),
      // El remolino de la brazada, grave.
      SfxKind.swim => _Band(420 * p1, q: 1.4),
      SfxKind.lineCast => _Band(2600 * p1, q: 1.6),
      SfxKind.bobberPlop => _Band(1100 * p1, q: 0.9),
      SfxKind.fishPlop => _Band(1400 * p1, q: 1.1),
      SfxKind.birdCall => _Band(3200 * p1, q: 1.0),
      _ => _Band(300),
    };
    _lp = switch (e.kind) {
      SfxKind.step => _Low(switch (e.surface) {
          Surface.sand => 900 * p1,
          Surface.snow => 450 * p1,
          Surface.water => 650 * p1,
          _ => 500 * p1,
        }),
      SfxKind.colossus => _Low(120 + 500 * e.bright),
      SfxKind.hitFlesh || SfxKind.hitWet || SfxKind.hurt => _Low(700 * p1),
      SfxKind.thump => _Low(220 * p1),
      SfxKind.spellFire => _Low(1200 * p1),
      SfxKind.spellEarth => _Low(260 * p1),
      SfxKind.splash => _Low(300 + 300 * e.bright),
      SfxKind.swim => _Low(240 * p1),
      _ => _Low(8000),
    };
    // Segundo polo del agua (§10.11): el golpecito del plip y el
    // murmullo de la brazada sin agudos; el chapuzón entero, apagado.
    _lp2 = switch (e.kind) {
      SfxKind.step => _Low(650 * p1),
      SfxKind.swim => _Low(240 * p1),
      SfxKind.splash => _Low((1500 + 700 * e.bright) * p1),
      _ => _Low(8000),
    };
    if (e.kind == SfxKind.splash) {
      // Burbujas: 3 a 6, a destiempo, más graves si es grande.
      final n = 3 + (_n.unit() * 3).floor();
      for (var k = 0; k < n; k++) {
        _bubbles.add((
          at: 0.04 + _n.unit() * (0.12 + 0.3 * e.bright),
          hz: (500 + 900 * _n.unit()) * p1 * (1.15 - 0.4 * e.bright),
          amp: 0.5 + 0.5 * _n.unit(),
        ));
      }
    }
    if (e.kind == SfxKind.step && e.surface == Surface.water) {
      // La gota del plip y, la mitad de las veces, una gotita después.
      _bubble = 300 + 220 * _n.unit();
      _dripAt = _n.unit() < 0.5 ? 0.07 + 0.05 * _n.unit() : -1;
    }
    if (e.kind == SfxKind.swim) {
      // Una o dos burbujas graves en medio de la brazada.
      final n = 1 + (_n.unit() * 2).floor();
      for (var k = 0; k < n; k++) {
        _bubbles.add((
          at: _length * (0.2 + 0.45 * _n.unit()),
          hz: (170 + 130 * _n.unit()) * p1,
          amp: 0.5 + 0.5 * _n.unit(),
        ));
      }
    }
  }

  final SfxEvent e;
  final _White _n;
  int _delay;
  int _age = 0;
  bool done = false;
  late final double _gl, _gr, _pitch, _gain, _length;
  late final _Band _b1;
  late final _Low _lp, _lp2;
  double _ph = 0, _ph2 = 0, _bubble = 0, _gate = 1, _dripAt = -1;
  final List<({double at, double hz, double amp})> _bubbles = [];

  /// Nivel de cada tipo frente al ambiente (~−30 dBFS) y a la música
  /// (−27): los pasos y el roce, sutiles (pico ≈ −22 dBFS al 100 %).
  double get _level => switch (e.kind) {
        // El plip del agua (§10.11) ≈ −38 dBFS de pico, 12 dB bajo el
        // chapoteo de antes.
        SfxKind.step when e.surface == Surface.water => 0.2 * _plipLevel,
        SfxKind.step => 0.2,
        SfxKind.brush => 0.2,
        SfxKind.whoosh => 0.5,
        SfxKind.pickup => 1,
        SfxKind.colossus => 0.7,
        SfxKind.swish => 0.7,
        SfxKind.hitFlesh || SfxKind.hitHard || SfxKind.hitWet => 1,
        SfxKind.clang => 0.8,
        SfxKind.parry => 0.8,
        SfxKind.cloth => 0.6,
        SfxKind.bowString => 0.8,
        SfxKind.spellFire ||
        SfxKind.spellIce ||
        SfxKind.spellZap ||
        SfxKind.spellEarth ||
        SfxKind.spellWater ||
        SfxKind.spellHeal ||
        SfxKind.spellWind =>
          0.7,
        SfxKind.hurt => 0.9,
        SfxKind.pant => 0.5,
        SfxKind.thump => 1,
        // Medidos contra los pasos (pico ≈ −23 dBFS): el ala ≈ −30 (solo
        // al despegar, `world_sounds.dart`), el viento en las plumas ≈
        // −33, el grito ≈ −18, el chapuzón grande ≈ −12 y el chico ≈ −25,
        // el sedal ≈ −23, el corcho ≈ −20.
        SfxKind.flap => 0.085,
        SfxKind.glide => 0.093,
        SfxKind.birdCall => 0.75,
        // El agua, más sutil (§10.11, pedido del dueño): el chapuzón
        // −12 a −14 dB (antes 0,6), el corcho −6 (antes 0,4) y el pez −9 (antes
        // 0,26), que sigue asomando sobre la orilla (también −11 dB).
        SfxKind.splash => 0.18,
        SfxKind.lineCast => 0.8,
        SfxKind.bobberPlop => 0.2,
        SfxKind.fishPlop => 0.1,
        SfxKind.heartUp => 0.55,
        SfxKind.swim => _swimLevel,
      };

  /// Calibración del plip y de la brazada (§10.11; ver `sfx_test`).
  static const _plipLevel = 0.37, _swimLevel = 0.018;

  void render(Float64List l, Float64List r, int frames, double volume) {
    var i = 0;
    if (_delay > 0) {
      final skip = math.min(_delay, frames);
      _delay -= skip;
      i = skip;
    }
    final total = (_length * musicRate).round();
    for (; i < frames; i++) {
      if (_age >= total) {
        done = true;
        return;
      }
      final t = _age / musicRate;
      // Ajustes lentos cada 32 muestras (barrido del soplo).
      if (_age & 31 == 0) _tune(t);
      _age++;
      final s = _sample(t) * _gain * volume * _level;
      if (e.kind == SfxKind.whoosh) {
        // El soplo cruza el estéreo de un lado al otro (§10.4).
        final k = t / _length;
        final p = (e.pan + (1 - 2 * e.pan) * k).clamp(0.0, 1.0) * math.pi / 2;
        l[i] += s * math.cos(p);
        r[i] += s * math.sin(p);
      } else {
        l[i] += s * _gl;
        r[i] += s * _gr;
      }
    }
  }

  void _tune(double t) {
    switch (e.kind) {
      case SfxKind.whoosh:
        _b1.tune(350 + 900 * math.sin(math.pi * (t / _length).clamp(0.0, 1.0)));
      case SfxKind.swish:
        // Sube de 600 a 2 400 Hz: el filo cortando el aire.
        _b1.tune((600 + 1800 * (t / _length).clamp(0.0, 1.0)) * _pitch);
      case SfxKind.hitWet:
        _b1.tune((500 + 1500 * math.min(1.0, t / 0.2)) * _pitch);
      case SfxKind.spellWater:
        // El chapoteo sube de 500 a 2 000 Hz.
        _b1.tune((500 + 1500 * (t / _length).clamp(0.0, 1.0)) * _pitch);
      case SfxKind.spellWind:
        // Soplo que sube y baja (los de movimiento).
        _b1.tune((400 + 1400 * math.sin(math.pi * (t / _length).clamp(0.0, 1.0))) *
            _pitch);
      case SfxKind.flap:
        // El ala baja: el aire empujado cae de ~600 a ~300 Hz.
        // El ala baja: el aire que pasa entre las plumas cae de ~1600 a
        // ~900 Hz (sin graves: aire, no tela).
        _b1.tune((1600 - 700 * (t / _length).clamp(0.0, 1.0)) * _pitch);
      case SfxKind.glide:
        // El viento en las plumas sube y baja con la ráfaga.
        _b1.tune((800 + 700 * math.sin(math.pi * (t / _length).clamp(0.0, 1.0))) *
            _pitch);
        _gate = 0.75 + 0.25 * math.sin(_twoPi * 11 * t + 1.3 * math.sin(_twoPi * 3 * t));
      case SfxKind.splash:
        // El agua que salta: el ruido sube de grave a ~1,3 kHz (antes
        // a 2,6: siseaba, §10.11).
        _b1.tune((450 + 850 * math.min(1.0, t / (0.12 + 0.1 * e.bright))) *
            _pitch);
      case SfxKind.lineCast:
        // El carrete suelta sedal cada vez más despacio: el zumbido se
        // corta a ~60 → 20 golpes por segundo.
        _gate = math.sin(_twoPi * (60 * t - 33 * t * t)) > -0.2 ? 1 : 0.35;
      case SfxKind.spellZap:
        // El chisporroteo del rayo: el ruido se corta a saltos.
        _gate = _n.unit() < 0.5 ? 1 : 0.1;
      case SfxKind.step when e.surface == Surface.snow:
        // Crujido granulado: el ruido se abre y se cierra a saltos.
        _gate = _n.unit() < 0.55 ? 1 : 0.15;
      default:
    }
  }

  double _sin(double hz) {
    _ph += hz / musicRate;
    if (_ph > 1) _ph -= 1;
    return math.sin(_twoPi * _ph);
  }

  /// Sube suave de 0 a 1 en [a] s (medio coseno): ningún ataque pica.
  static double _rise(double t, double a) {
    if (t >= a) return 1;
    final s = math.sin(math.pi / 2 * t / a);
    return s * s;
  }

  /// El pie en el agua (§10.11): «plip», una gota redonda que sube de
  /// tono (la burbuja que se cierra), un golpecito de agua muy apagado
  /// (ruido por dos polos de ~650 Hz) y, a veces, una gotita después.
  /// Sin siseo: nada pasa de ~2 kHz.
  double _plip(double t, double w) {
    _ph += _bubble * _pitch * (1 + 3.5 * t) / musicRate;
    final drop = math.sin(_twoPi * _ph) * _rise(t, 0.005) * math.exp(-t / 0.045);
    final body =
        _lp2.run(_lp.run(w)) * _rise(t, 0.008) * math.exp(-t / 0.035) * 3;
    var drip = 0.0;
    final t2 = t - _dripAt;
    if (_dripAt > 0 && t2 > 0) {
      _ph2 += _bubble * 1.45 * _pitch * (1 + 3 * t2) / musicRate;
      drip = math.sin(_twoPi * _ph2) * _rise(t2, 0.004) * math.exp(-t2 / 0.025) *
          0.3;
    }
    // Se apaga del todo al final (sin corte).
    final tail = _rise(_length - t, 0.04);
    return (drop * 0.55 + body * 0.5 + drip) * tail * 0.6;
  }

  /// Una brazada (§10.11): el agua que se empuja, un murmullo grave
  /// (ruido por dos polos de ~240 Hz y un remolino de ~420 Hz) que sube
  /// en un tercio y se va despacio, con una o dos burbujas graves.
  double _stroke(double t, double w) {
    final k = (t / _length).clamp(0.0, 1.0);
    final double env;
    if (k < 0.3) {
      final s = math.sin(math.pi / 2 * k / 0.3);
      env = s * s;
    } else {
      final c = math.cos(math.pi / 2 * (k - 0.3) / 0.7);
      env = c * c;
    }
    final rumble = _lp2.run(_lp.run(w)) * 6;
    final swirl = _b1.run(w) * 0.35;
    var bubbles = 0.0;
    for (final b in _bubbles) {
      final bt = t - b.at;
      if (bt < 0 || bt > 0.2) continue;
      bubbles += math.sin(_twoPi * b.hz * (1 + 2.5 * bt) * bt) *
          _rise(bt, 0.006) *
          math.exp(-bt / 0.045) *
          b.amp;
    }
    return ((rumble + swirl) * env + bubbles * 0.35) * _rise(_length - t, 0.05);
  }

  double _sample(double t) {
    final w = _n.next();
    switch (e.kind) {
      case SfxKind.step when e.surface == Surface.water:
        return _plip(t, w);
      case SfxKind.step:
        // Golpe del pie: seno grave que cae.
        final thump = _sin(80 * _pitch * (1 + 0.6 * math.exp(-t * 60))) *
            math.exp(-t / 0.035);
        switch (e.surface) {
          case Surface.dirt:
            return thump * 0.55 + _lp.run(w) * math.exp(-t / 0.05) * 0.9;
          case Surface.grass:
            return thump * 0.35 +
                _b1.run(w) * math.exp(-t / 0.06) * 0.35 +
                _lp.run(w) * math.exp(-t / 0.04) * 0.4;
          case Surface.rock:
            return thump * 0.3 + _b1.run(w) * math.exp(-t / 0.012) * 0.9;
          case Surface.sand:
            final env = t < 0.02 ? t / 0.02 : math.exp(-(t - 0.02) / 0.07);
            return _lp.run(w) * env * 1.1 + thump * 0.15;
          case Surface.water:
            return 0; // El plip, arriba.
          case Surface.snow:
            final env = (t < 0.015 ? t / 0.015 : 1) * math.exp(-t / 0.1);
            return _b1.run(w) * _gate * env * 0.6 +
                _lp.run(w) * env * 0.5 +
                thump * 0.2;
        }
      case SfxKind.brush:
        final env = math.sin(math.pi * math.min(1.0, t / 0.28));
        return _b1.run(w) * env * env * 0.5;
      case SfxKind.whoosh:
        final k = math.sin(math.pi * (t / _length).clamp(0.0, 1.0));
        return _b1.run(w) * k * k * 0.12;
      case SfxKind.pickup:
        // Dos notas de campanita, la 2.ª una 5.ª arriba a los 70 ms.
        double note(double ph, double t0) {
          if (t0 < 0) return 0;
          final env = (t0 < 0.003 ? t0 / 0.003 : 1) * math.exp(-t0 / 0.18);
          return (math.sin(_twoPi * ph) + 0.2 * math.sin(2 * _twoPi * ph)) * env;
        }
        _ph += 1318.5 / musicRate;
        if (t >= 0.07) _ph2 += 1975.5 / musicRate;
        return (note(_ph, t) + 0.8 * note(_ph2, t - 0.07)) * 0.08;
      case SfxKind.swish:
        final k = math.sin(math.pi * (t / _length).clamp(0.0, 1.0));
        return _b1.run(w) * k * k * 0.9;
      case SfxKind.hitFlesh:
        // Golpe sordo: seno grave que cae y ruido apagado.
        final body = _sin(60 * _pitch * (1 + 0.85 * math.exp(-t * 40))) *
            math.exp(-t / 0.06);
        return (body * 0.7 + _lp.run(w) * math.exp(-t / 0.03) * 1.4) * 0.5;
      case SfxKind.hitHard:
        // Seco y brillante: clic de ruido y dos parciales inarmónicos.
        final click = _b1.run(w) * math.exp(-t / 0.012) * 1.6;
        _ph2 += 1730 * _pitch / musicRate;
        final ring = (_sin(1170 * _pitch) + 0.6 * math.sin(_twoPi * _ph2)) *
            math.exp(-t / 0.045) *
            0.25;
        return (click + ring) * 0.45;
      case SfxKind.hitWet:
        final body = _sin(70 * _pitch * (1 + 0.7 * math.exp(-t * 35))) *
            math.exp(-t / 0.06);
        final splash = _b1.run(w) *
            (t < 0.03 ? t / 0.03 : math.exp(-(t - 0.03) / 0.07));
        return (body * 0.6 + _lp.run(w) * math.exp(-t / 0.03) + splash * 0.8) *
            0.45;
      case SfxKind.clang:
        // Metal: parciales que se apagan, con clic al chocar.
        double p(double hz, double decay) =>
            math.sin(_twoPi * hz * _pitch * t) * math.exp(-t / decay);
        final metal = p(1200, 0.12) + 0.7 * p(1870, 0.09) + 0.5 * p(2650, 0.06);
        return (metal * 0.22 + _b1.run(w) * math.exp(-t / 0.008) * 0.8) * 0.5;
      case SfxKind.parry:
        // Campanada brillante con cola larga.
        double p(double hz, double decay) =>
            math.sin(_twoPi * hz * _pitch * t) * math.exp(-t / decay);
        final bell = p(2637, 0.25) + 0.6 * p(3951, 0.18) + 0.3 * p(1318.5, 0.3);
        return (bell * 0.25 + _b1.run(w) * math.exp(-t / 0.006) * 0.7) * 0.5;
      case SfxKind.cloth:
        final env = math.sin(math.pi * (t / _length).clamp(0.0, 1.0));
        return _b1.run(w) * env * env * 0.7;
      case SfxKind.bowString:
        // Chasquido de cuerda: un golpe seco y un zumbido grave que cae.
        final snap = _b1.run(w) * math.exp(-t / 0.01) * 1.2;
        final hum = _sin(180 * _pitch * (1 + 0.3 * math.exp(-t * 20))) *
            math.exp(-t / 0.09);
        return (snap + hum * 0.5) * 0.45;
      case SfxKind.spellFire:
        // Llamarada: ruido grave que sopla y chasquidos sueltos.
        final env = (t < 0.04 ? t / 0.04 : 1) * math.exp(-t / 0.22);
        final crackle = _n.unit() < 0.02 ? w * math.exp(-t / 0.3) : 0.0;
        return (_lp.run(w) * env * 1.3 + _b1.run(w) * env * 0.5 + crackle * 0.6) *
            0.4;
      case SfxKind.spellIce:
        // Cristal: parciales altos que titilan y un siseo.
        double p(double hz, double decay) =>
            math.sin(_twoPi * hz * _pitch * t) * math.exp(-t / decay);
        final shimmer = 0.6 + 0.4 * math.sin(_twoPi * 18 * t);
        final glass =
            (p(2093, 0.25) + 0.7 * p(3136, 0.18) + 0.5 * p(4186, 0.12)) *
                shimmer;
        return (glass * 0.18 + _b1.run(w) * math.exp(-t / 0.08) * 0.4) * 0.5;
      case SfxKind.spellZap:
        // Rayo: zumbido áspero de 110 Hz y chispazos agudos.
        final buzz = (_sin(110 * _pitch) > 0 ? 1.0 : -1.0) * math.exp(-t / 0.12);
        final sparks = _b1.run(w) * _gate * math.exp(-t / 0.15);
        return (buzz * 0.25 + sparks * 1.2) * 0.4;
      case SfxKind.spellEarth:
        // Tierra: golpe muy grave y retumbo.
        final body = _sin(45 * _pitch * (1 + 0.8 * math.exp(-t * 25))) *
            math.exp(-t / 0.18);
        final rumble = _lp.run(w) * (t < 0.03 ? t / 0.03 : 1) * math.exp(-t / 0.3);
        return (body * 0.8 + rumble * 2) * 0.45;
      case SfxKind.spellWater:
        final env = (t < 0.03 ? t / 0.03 : 1) * math.exp(-t / 0.15);
        final bubble = math.sin(_twoPi * 700 * _pitch * (1 + 3 * t) * t) *
            math.exp(-t / 0.1);
        return (_b1.run(w) * env * 0.9 + bubble * 0.2) * 0.45;
      case SfxKind.spellHeal:
        // Tres notas que suben (sol, si, re), suaves y largas.
        double note(double hz, double t0) {
          if (t0 < 0) return 0;
          final env = (t0 < 0.01 ? t0 / 0.01 : 1) * math.exp(-t0 / 0.3);
          return math.sin(_twoPi * hz * _pitch * t0) * env;
        }
        return (note(784, t) + note(988, t - 0.08) + note(1175, t - 0.16)) *
            0.09;
      case SfxKind.spellWind:
        final k = math.sin(math.pi * (t / _length).clamp(0.0, 1.0));
        return _b1.run(w) * k * k * 0.6;
      case SfxKind.pant:
        // Inspira corto y exhala más largo: aire en la banda de la voz.
        final inhale = t < 0.15
            ? math.sin(math.pi * t / 0.15) * 0.45
            : 0.0;
        final et = t - 0.2;
        final exhale = et <= 0
            ? 0.0
            : (et < 0.05 ? et / 0.05 : math.exp(-(et - 0.05) / 0.12));
        return _b1.run(w) * (inhale + exhale) * 0.5;
      case SfxKind.hurt:
        // Golpe sordo en el pecho y, apenas después, un resoplido corto
        // (aire filtrado en la banda de la voz que sube y se apaga).
        final thump = _sin(55 * _pitch * (1 + 0.9 * math.exp(-t * 45))) *
            math.exp(-t / 0.07);
        final muffle = _lp.run(w) * math.exp(-t / 0.025);
        final bt = t - 0.05;
        final breath = bt <= 0
            ? 0.0
            : _b1.run(w) *
                (bt < 0.04 ? bt / 0.04 : math.exp(-(bt - 0.04) / 0.08)) *
                0.7;
        return (thump * 0.7 + muffle * 1.2 + breath) * 0.5;
      case SfxKind.thump:
        // La capa grave: un seno que cae de ~95 a 48 Hz en 0,3 s y un
        // golpe de ruido muy apagado (se siente más que se oye).
        final sub = _sin(48 * _pitch * (1 + 1.0 * math.exp(-t * 30))) *
            (t < 0.004 ? t / 0.004 : 1) *
            math.exp(-t / 0.11);
        final knock = _lp.run(w) * math.exp(-t / 0.02);
        return (sub * 0.85 + knock * 1.5) * 0.5;
      case SfxKind.flap:
        // «Fsss»: aire y plumas, con entrada suave (sin golpe) y un poco
        // de roce arriba.
        final rise = t < 0.035 ? math.sin(math.pi / 2 * t / 0.035) : 1.0;
        final env = rise * rise * math.exp(-math.max(0.0, t - 0.035) / 0.07);
        final air = _b1.run(w) * env;
        final feather = w * env * 0.12;
        return (air + feather) * 0.5;
      case SfxKind.glide:
        final k = math.sin(math.pi * (t / _length).clamp(0.0, 1.0));
        return _b1.run(w) * _gate * k * k * 0.5;
      case SfxKind.birdCall:
        // Un grito de ave grande, propio: «kii» corto que sube y un
        // «iiiar» largo que cae, con vibrato, armónicos y un eco.
        // La envolvente: el «kii» (0–0,14 s) y el «iiiar» (desde 0,2 s).
        double cry(double t0) {
          if (t0 < 0) return 0;
          if (t0 < 0.14) return math.sin(math.pi * t0 / 0.14);
          final u = t0 - 0.2;
          if (u < 0) return 0;
          return (u < 0.03 ? u / 0.03 : 1) * math.exp(-u / 0.28);
        }
        // Fases acumuladas (la del grito y la de su eco).
        final env1 = cry(t), env2 = cry(t - 0.19);
        double hzAt(double t0) {
          if (t0 < 0.14) return 1500 + 500 * (t0 / 0.14);
          return 2000 - 700 * math.min(1.0, math.max(0.0, t0 - 0.2) / 0.5);
        }
        final vib = 1 + 0.025 * math.sin(_twoPi * 7 * t);
        _ph += hzAt(t) * vib * _pitch / musicRate;
        if (t >= 0.19) _ph2 += hzAt(t - 0.19) * vib * _pitch / musicRate;
        // De lejos ([SfxEvent.bright] bajo) los armónicos se apagan.
        final h = e.bright;
        double voice(double ph) =>
            math.sin(_twoPi * ph) +
            0.45 * h * math.sin(2 * _twoPi * ph) +
            0.2 * h * math.sin(3 * _twoPi * ph);
        final rasp = _b1.run(w) * 0.12;
        return (voice(_ph) * env1 * (1 + rasp) + voice(_ph2) * env2 * 0.22) *
            0.16;
      case SfxKind.splash:
        // Golpe en el agua, el rocío que sube y burbujas.
        final big = e.bright;
        final hit = (t < 0.006 ? t / 0.006 : 1) *
            math.exp(-t / (0.05 + 0.1 * big));
        final spray = _b1.run(w) *
            (t < 0.02 ? t / 0.02 : math.exp(-(t - 0.02) / (0.08 + 0.18 * big)));
        final body = _lp.run(w) * hit * (0.5 + 0.6 * big);
        final thud = _sin(70 * _pitch * (1 + math.exp(-t * 30))) *
            math.exp(-t / 0.08) *
            big;
        var bubbles = 0.0;
        for (final b in _bubbles) {
          final bt = t - b.at;
          if (bt < 0 || bt > 0.12) continue;
          // Una burbuja: un seno que sube rápido y se apaga.
          bubbles += math.sin(_twoPi * b.hz * (1 + 4 * bt) * bt) *
              math.exp(-bt / 0.03) *
              b.amp;
        }
        // Todo por un pasabajos de ~1,5–2,2 kHz: agua, no siseo.
        return _lp2.run((spray * 0.9 + body + thud * 0.5 + bubbles * 0.18) *
            0.5);
      case SfxKind.swim:
        return _stroke(t, w);
      case SfxKind.lineCast:
        // El silbido de la caña al principio y el zumbido del sedal que
        // sale del carrete.
        final swish = t < 0.14
            ? math.sin(math.pi * t / 0.14) * math.sin(math.pi * t / 0.14)
            : 0.0;
        final k = (t / _length).clamp(0.0, 1.0);
        final zip = (t < 0.08 ? 0.0 : math.min(1.0, (t - 0.08) / 0.05)) *
            (1 - k) *
            (1 - k);
        return (_b1.run(w) * (_gate * zip * 0.7) + w * swish * 0.08) * 0.5;
      case SfxKind.bobberPlop:
        // «Plop»: una gota grave que sube de tono, y su salpicadura.
        final plop = math.sin(_twoPi * 260 * _pitch * (1 + 6 * t) * t) *
            (t < 0.004 ? t / 0.004 : 1) *
            math.exp(-t / 0.05);
        final drip = _b1.run(w) * math.exp(-t / 0.025);
        final ring = math.sin(_twoPi * 900 * _pitch * (1 + 3 * t) * t) *
            math.exp(-math.pow((t - 0.08) / 0.02, 2).toDouble()) *
            0.25;
        return (plop * 0.9 + drip * 0.5 + ring) * 0.45;
      case SfxKind.fishPlop:
        // Una gota que entra: un seno que sube de tono (la cavidad que se
        // cierra), un rocío finito y, en los grandes, una gotita que
        // vuelve a caer a los 70 ms. Ataque de 3 ms: nada pica.
        final size = e.bright.clamp(0.0, 1.0);
        final base = (520 - 220 * size) * _pitch;
        final drop = math.sin(_twoPi * base * (1 + 9 * t) * t) *
            (t < 0.003 ? t / 0.003 : 1) *
            math.exp(-t / (0.025 + 0.03 * size));
        final mist = _b1.run(w) * math.exp(-t / (0.02 + 0.05 * size)) * size;
        final t2 = t - 0.07;
        final drip = t2 > 0
            ? math.sin(_twoPi * base * 1.8 * (1 + 6 * t2) * t2) *
                (t2 < 0.003 ? t2 / 0.003 : 1) *
                math.exp(-t2 / 0.02) *
                0.35 *
                size
            : 0.0;
        return (drop * 0.8 + mist * 0.4 + drip) * 0.5;
      case SfxKind.heartUp:
        // Dos notas de campanita, sol y re, suaves y largas: la 2.ª a los
        // 0,12 s; ataque de 12 ms para que no piquen.
        double note(double hz, double t0) {
          if (t0 < 0) return 0;
          final env = (t0 < 0.012 ? t0 / 0.012 : 1) * math.exp(-t0 / 0.22);
          final p = _twoPi * hz * _pitch * t0;
          return (math.sin(p) + 0.15 * math.sin(2 * p)) * env;
        }
        return (note(784, t) + 0.85 * note(1175, t - 0.12)) * 0.07;
      case SfxKind.colossus:
        // Seno que cae de 55 a 32 Hz (más grave si es más grande) y
        // retumbo de ruido grave; de lejos, apagado.
        final f = (32 + 23 * math.exp(-t * 3)) * _pitch;
        final body = _sin(f) * math.exp(-t / 0.35);
        final env = (t < 0.05 ? t / 0.05 : 1) * math.exp(-t / 0.6);
        final rumble = _lp.run(w) * env * 2.2;
        final knock = _b1.run(w) * math.exp(-t / 0.04) * 0.6 * e.bright;
        return (body * 0.8 + rumble + knock) * 0.5;
    }
  }
}

/// Los efectos que suenan, con su volumen (el de Ambiente, §10.8).
class SfxSynth {
  /// Tope de efectos a la vez (se roba el más viejo).
  static const maxVoices = 24;

  final List<_Voice> _voices = [];
  int _seed = 1;

  /// Volumen (0..1).
  double volume = 0.6;

  int get voices => _voices.length;

  void play(SfxEvent e) {
    if (e.gain <= 0) return;
    if (_voices.length >= maxVoices) _voices.removeAt(0);
    _voices.add(_Voice(e, (_seed++ * 2654435761) & 0x7fffffff));
  }

  /// Suma [frames] muestras en [l] y [r].
  void render(Float64List l, Float64List r, int frames) {
    if (_voices.isEmpty) return;
    final v = volume.clamp(0.0, 1.0);
    if (v <= 0) {
      _voices.clear();
      return;
    }
    for (final voice in _voices) {
      voice.render(l, r, frames, v);
    }
    _voices.removeWhere((x) => x.done);
  }
}
