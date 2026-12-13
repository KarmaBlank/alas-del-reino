/// El ambiente sintetizado (`audio.md` §9): viento de ruido rosado por un
/// pasabanda que se mueve con las ráfagas, susurro de hojas y el apagado
/// de la nube. Todo con fundidos por muestra: nunca corta. Dart puro.
library;

import 'dart:math' as math;
import 'dart:typed_data';

import '../ambient_director.dart';
import 'synth.dart';

/// Ruido blanco determinista (xorshift), en −1..1.
class _White {
  _White(int seed) : _s = seed | 1;
  int _s;

  double next() {
    var x = _s;
    x ^= (x << 13) & 0xffffffff;
    x ^= x >> 17;
    x ^= (x << 5) & 0xffffffff;
    _s = x & 0xffffffff;
    if (_s == 0) _s = 1;
    return _s / 0x7fffffff - 1;
  }
}

/// Ruido rosado (filtro de Paul Kellet, versión económica).
class _Pink {
  _Pink(int seed) : _w = _White(seed);
  final _White _w;
  double _b0 = 0, _b1 = 0, _b2 = 0;

  double next() {
    final w = _w.next();
    _b0 = 0.99765 * _b0 + w * 0.0990460;
    _b1 = 0.96300 * _b1 + w * 0.2965164;
    _b2 = 0.57000 * _b2 + w * 1.0526913;
    return (_b0 + _b1 + _b2 + w * 0.1848) * 0.25;
  }
}

/// Filtro de estado variable (Chamberlin): pasabanda y pasabajos.
class _Svf {
  double _low = 0, _band = 0;
  double f = 0.1, q = 1.2;

  void tune(double hz) {
    f = 2 * math.sin(math.pi * math.min(hz, musicRate / 6) / musicRate);
  }

  double band(double x) {
    _low += f * _band;
    final high = x - _low - q * _band;
    _band += f * high;
    return _band;
  }
}

/// Una curva lenta al azar en 0..1: va de un valor a otro en [minS] a
/// [maxS] segundos con un coseno (las ráfagas, el temblor de las hojas).
class _Drift {
  _Drift(int seed, this.minS, this.maxS) : _w = _White(seed) {
    _to = _rand();
    _plan();
  }

  final _White _w;
  final double minS, maxS;
  double _from = 0.5, _to = 0.5;
  int _len = 1, _at = 0;

  double _rand() => (_w.next() + 1) / 2;

  void _plan() {
    _from = _to;
    _to = _rand();
    _len = math.max(1, ((minS + (maxS - minS) * _rand()) * musicRate).round());
    _at = 0;
  }

  /// Avanza [n] muestras y da el valor.
  double step(int n) {
    _at += n;
    if (_at >= _len) _plan();
    final t = _at / _len;
    return _from + (_to - _from) * (0.5 - 0.5 * math.cos(math.pi * t));
  }
}

/// Una ola que lame la orilla (§9.6): sube, se queda y se va, cada
/// tanto, de un lado distinto.
class _Lap {
  _Lap(int seed) : _w = _White(seed);

  final _White _w;
  double t = 1e9, next = 0, attack = 0.3, decay = 1, peak = 0, pan = 0.5;

  double _rand() => (_w.next() + 1) / 2;

  /// Avanza [n] muestras; [surf] 0 lago, 1 mar. Devuelve la envolvente.
  double step(int n, double surf) {
    final dt = n / musicRate;
    t += dt;
    next -= dt;
    if (next <= 0) {
      // Lago: golpecitos cada 1,4–3 s; mar: olas cada 5–8 s.
      next = (1.4 + 1.6 * _rand()) * (1 - surf) + (5 + 3 * _rand()) * surf;
      attack = 0.18 + 0.15 * _rand() + surf * (0.9 + 0.6 * _rand());
      decay = 0.5 + 0.4 * _rand() + surf * (1.6 + 1.2 * _rand());
      peak = 0.55 + 0.45 * _rand();
      pan = 0.2 + 0.6 * _rand();
      t = 0;
    }
    if (t < attack) {
      final s = math.sin(math.pi / 2 * t / attack);
      return peak * s * s;
    }
    return peak * math.exp(-(t - attack) / decay);
  }
}

class AmbientSynth {
  AmbientSynth({int seed = 7})
      : _pinkL = _Pink(seed * 3 + 1),
        _pinkR = _Pink(seed * 5 + 2),
        _whiteL = _White(seed * 7 + 3),
        _whiteR = _White(seed * 11 + 4),
        _gusts = _Drift(seed * 13 + 5, 4, 10),
        _flutter = _Drift(seed * 17 + 6, 0.06, 0.16),
        _lapA = _Lap(seed * 19 + 7),
        _lapB = _Lap(seed * 23 + 8)..next = 0.9;

  /// Muestras entre recálculos de filtros (≈ 1,5 ms).
  static const _block = 64;

  /// Ganancias de calibración: a pleno viento ronda −33 dBFS (§9.5).
  static const windGain = 0.14;
  static const leavesGain = 0.065;

  /// El agua (§9.6, §10.11): un lamido suave, muy por debajo de la música
  /// y de las hojas (rms ≈ −62 dBFS el lago, −57 el mar; picos ≈ −43).
  /// Antes 0,075 (−51 y −45): al dueño le sonaba fuerte y feo.
  static const waterGain = 0.021;

  /// Pasabajos de un polo del agua (Hz): sin agudos (§10.11).
  static const waterLowpass = 1100.0;

  /// Fundidos (s) de los niveles (§9.2).
  static const fade = 1.5;
  static const cloudFade = 0.8;

  final _Pink _pinkL, _pinkR;
  final _White _whiteL, _whiteR;
  final _Drift _gusts, _flutter;
  final _bandL = _Svf(), _bandR = _Svf();
  final _leafL = _Svf()..q = 1.6, _leafR = _Svf()..q = 1.6;
  final _Lap _lapA, _lapB;
  final _washA = _Svf()..q = 0.8, _washB = _Svf()..q = 0.8;
  final _fizz = _Svf()..q = 1.2;
  double _hpL = 0, _hpR = 0, _lpL = 0, _lpR = 0, _lpCoef = 1;
  double _wlL = 0, _wlR = 0;
  static final double _waterK =
      1 - math.exp(-2 * math.pi * waterLowpass / musicRate);

  /// Niveles actuales (siguen a los buscados).
  double wind = 0, gust = 0, leaves = 0, muffle = 0, water = 0, surf = 0;

  /// Volumen del ambiente en Ajustes (0..1).
  double volume = 0.6;

  /// Niveles buscados; se llega a ellos con fundidos.
  AmbientLevels target = const AmbientLevels();

  final double _k = 1 - math.exp(-1 / (fade * musicRate));
  final double _kCloud = 1 - math.exp(-1 / (cloudFade * musicRate));

  /// Nada suena ni va a sonar.
  bool get silent =>
      wind < 1e-4 &&
      leaves < 1e-4 &&
      water < 1e-4 &&
      target.wind <= 0 &&
      target.leaves <= 0 &&
      target.water <= 0;

  /// Suma [frames] muestras del ambiente en [l] y [r] (× [volume]).
  void render(Float64List l, Float64List r, int frames) {
    if (silent || volume <= 0) {
      // Igual sigue a los buscados para no saltar al volver.
      _follow(frames);
      return;
    }
    final v = volume.clamp(0.0, 1.0);
    for (var i0 = 0; i0 < frames; i0 += _block) {
      final n = math.min(_block, frames - i0);
      final g = _gusts.step(n);
      final fl = _flutter.step(n);
      // La ráfaga sube volumen y brillo (media ≈ 1).
      final swell = 1 - 0.5 * gust + gust * 1.0 * g;
      _bandL.tune(260 + 520 * g * (0.4 + gust) + 260 * wind);
      _bandR.tune(280 + 500 * g * (0.4 + gust) + 250 * wind);
      _leafL.tune(3200 + 900 * fl);
      _leafR.tune(3600 + 800 * (1 - fl));
      // Nube: pasabajos de ~8 kHz a ~600 Hz.
      final cut = 8000 * math.pow(600 / 8000, muffle);
      _lpCoef = 1 - math.exp(-2 * math.pi * cut / musicRate);
      final rustle = (0.3 + 0.7 * fl) * (0.5 + 0.5 * g);
      // El agua: dos olas que se cruzan. Lago: más aguda y corta (~900
      // Hz); mar: más grave y larga (~380 Hz) con el siseo de la espuma.
      final ea = _lapA.step(n, surf), eb = _lapB.step(n, surf);
      _washA.tune((620 - 320 * surf) * (0.85 + 0.3 * ea));
      _washB.tune((680 - 360 * surf) * (0.85 + 0.3 * eb));
      _fizz.tune(1500 + 400 * ea);
      final wa = water * waterGain * ea, wb = water * waterGain * eb;
      final la = 1 - _lapA.pan, ra = _lapA.pan;
      final lb = 1 - _lapB.pan, rb = _lapB.pan;
      for (var i = i0; i < i0 + n; i++) {
        _step();
        final w = wind * swell * windGain;
        final lf = leaves * rustle * leavesGain;
        // Hojas: ruido blanco sin graves por un pasabanda agudo.
        final wl = _whiteL.next(), wr = _whiteR.next();
        _hpL += (wl - _hpL) * 0.2;
        _hpR += (wr - _hpR) * 0.2;
        final pl = _pinkL.next(), pr = _pinkR.next();
        var sl = _bandL.band(pl) * w + _leafL.band(wl - _hpL) * lf;
        var sr = _bandR.band(pr) * w + _leafR.band(wr - _hpR) * lf;
        if (water > 1e-4) {
          final a = _washA.band(pl) * wa, b = _washB.band(pr) * wb;
          final f = _fizz.band(wl - _hpL) * (wa + wb) * 0.12 * surf;
          _wlL += (a * la + b * lb + f - _wlL) * _waterK;
          _wlR += (a * ra + b * rb + f - _wlR) * _waterK;
          sl += _wlL;
          sr += _wlR;
        }
        _lpL += (sl - _lpL) * _lpCoef;
        _lpR += (sr - _lpR) * _lpCoef;
        l[i] += _lpL * v;
        r[i] += _lpR * v;
      }
    }
  }

  void _step() {
    final t = target;
    wind += (t.wind - wind) * _k;
    gust += (t.gust - gust) * _k;
    leaves += (t.leaves - leaves) * _k;
    muffle += (t.muffle - muffle) * _kCloud;
    water += (t.water - water) * _k;
    surf += (t.surf - surf) * _k;
  }

  void _follow(int frames) {
    final a = math.pow(1 - _k, frames).toDouble();
    final b = math.pow(1 - _kCloud, frames).toDouble();
    final t = target;
    wind = t.wind + (wind - t.wind) * a;
    gust = t.gust + (gust - t.gust) * a;
    leaves = t.leaves + (leaves - t.leaves) * a;
    muffle = t.muffle + (muffle - t.muffle) * b;
    water = t.water + (water - t.water) * a;
    surf = t.surf + (surf - t.surf) * a;
  }
}
