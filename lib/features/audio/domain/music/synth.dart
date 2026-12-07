/// Síntesis de la música en vivo (`audio.md` §8): voces, secuenciador de
/// frases con silencios al azar (§8.8), reverb y mezcla con fundidos. Dart puro: corre en
/// el isolate de audio y se prueba con `flutter test`.
library;

import 'dart:math' as math;
import 'dart:typed_data';

import 'ambient_synth.dart';
import 'sfx_synth.dart';
import 'score.dart';

/// Muestras por segundo de toda la música.
const musicRate = 44100;

const _tableSize = 4096;
final Float64List _sineTable = () {
  final t = Float64List(_tableSize + 1);
  for (var i = 0; i <= _tableSize; i++) {
    t[i] = math.sin(2 * math.pi * i / _tableSize);
  }
  return t;
}();

/// Seno de una fase en vueltas (1 = 2π), por tabla.
double _sin(double phase) {
  final x = (phase - phase.floorToDouble()) * _tableSize;
  final i = x.toInt();
  final a = _sineTable[i];
  return a + (_sineTable[i + 1] - a) * (x - i);
}

/// Ruido blanco determinista (xorshift), en −1..1.
class _Noise {
  _Noise(this._s);
  int _s;
  double next() {
    var x = _s;
    x ^= (x << 13) & 0xffffffff;
    x ^= x >> 17;
    x ^= (x << 5) & 0xffffffff;
    _s = x & 0xffffffff;
    return (_s / 0x7fffffff) - 1.0;
  }
}

/// Coeficiente de un pasabajos de un polo a [hz].
double _lpCoef(double hz) => 1 - math.exp(-2 * math.pi * hz / musicRate);

/// Una nota (o golpe) que suena.
class _Note {
  _Note({
    required this.ins,
    required this.freq,
    required this.amp,
    required this.pan,
    required this.delay,
    required this.gate,
    required int seed,
    this.drum,
    this.vel = 1,
  }) : _noise = _Noise(seed | 1) {
    final p = pan.clamp(0.0, 1.0) * math.pi / 2;
    _gl = math.cos(p);
    _gr = math.sin(p);
    if (ins.voice == Voice.harp) _initString();
    if (ins.voice == Voice.piano) _initPiano();
  }

  final Instrument ins;
  final double freq, amp, pan;

  /// Fuerza del golpe (toque humano, ~0,88..1,12): el piano suena más
  /// opaco cuanto más suave.
  final double vel;
  final String? drum;

  /// Muestras hasta que empieza y muestras que se sostiene.
  int delay;
  final int gate;
  final _Noise _noise;
  late final double _gl, _gr;

  int _age = 0;
  bool done = false;
  double _relFrom = -1;
  int _relAge = 0;
  double _ph1 = 0, _ph2 = 0, _lp = 0, _lp2 = 0, _env = 0;

  // Piano (§8.8.5): golpe que cae rápido, cola larga y brillo que se
  // apaga, como multiplicadores por muestra (sin `exp` por muestra).
  double _ph3 = 0, _fast = 1, _slow = 1, _bright = 1;
  double _kFast = 1, _kSlow = 1, _kBright = 1;

  void _initPiano() {
    // La cola: [Instrument.decay] s en una nota media; los graves duran
    // más (×1,4) y los agudos menos (×0,6).
    final pitch = ((1000 - freq) / 900).clamp(0.0, 1.0);
    final tail = math.max(0.3, ins.decay) * (0.6 + 0.8 * pitch);
    _kFast = math.exp(-1 / (0.3 * musicRate));
    _kSlow = math.exp(-1 / (tail * musicRate));
    _kBright = math.exp(-3 / musicRate);
  }

  // Cuerda pulsada (Karplus-Strong).
  Float64List? _ks;
  int _ksPos = 0;
  double _ksLoss = 1;

  void _initString() {
    final n = math.max(2, (musicRate / freq - 0.5).round());
    final buf = Float64List(n);
    // Ruido algo filtrado: el pulsado de una cuerda de tripa, no metálico.
    var lp = 0.0;
    for (var i = 0; i < n; i++) {
      lp += (_noise.next() - lp) * 0.5;
      buf[i] = lp;
    }
    _ks = buf;
    // Que se apague a 1/1000 en ~1,6 s (los graves un poco más).
    final t60 = 1.6 + 120 / freq;
    _ksLoss = math.exp(math.log(0.001) / (t60 * freq));
  }

  /// Envolvente ADSR (lineal, como Ecos) en el segundo [t].
  double _adsr(double t) {
    final a = math.max(ins.attack, 0.001);
    if (t < a) return t / a;
    final d = math.max(ins.decay, 0.001);
    if (t < a + d) return 1 - (1 - ins.sustain) * (t - a) / d;
    return ins.sustain;
  }

  /// Suma [frames] muestras en [l] y [r] desde [offset], × [gain].
  void render(Float64List l, Float64List r, int offset, int frames,
      double gain) {
    var i = offset;
    final end = offset + frames;
    if (delay > 0) {
      final skip = math.min(delay, frames);
      delay -= skip;
      i += skip;
    }
    final g = amp * gain;
    for (; i < end; i++) {
      final s = _sample();
      if (done) return;
      l[i] += s * g * _gl;
      r[i] += s * g * _gr;
    }
  }

  double _sample() {
    final t = _age / musicRate;
    _age++;
    if (drum != null) return _drum(t);
    // Envolvente con su suelta al pasar la compuerta.
    double env;
    if (_age <= gate) {
      if (ins.voice == Voice.piano) {
        env = (t < 0.003 ? t / 0.003 : 1) * (0.5 * _fast + 0.5 * _slow);
        _fast *= _kFast;
        _slow *= _kSlow;
      } else {
        env = _adsr(t);
      }
      _env = env;
    } else {
      if (_relFrom < 0) _relFrom = _env;
      final rel = math.max(ins.release, 0.02) +
          (ins.voice == Voice.harp || ins.voice == Voice.piano ? 0.25 : 0);
      final k = 1 - _relAge / (rel * musicRate);
      _relAge++;
      if (k <= 0) {
        done = true;
        return 0;
      }
      env = _relFrom * k;
    }
    switch (ins.voice) {
      case Voice.harp:
        final b = _ks!;
        final n = b.length;
        final y = b[_ksPos];
        final next = b[_ksPos + 1 == n ? 0 : _ksPos + 1];
        b[_ksPos] = (y + next) * 0.5 * _ksLoss;
        _ksPos = _ksPos + 1 == n ? 0 : _ksPos + 1;
        // La cuerda tiene su propia caída: la envolvente solo la apaga.
        final hold = _age <= gate ? 1.0 : env / math.max(_relFrom, 1e-6);
        if (_age > musicRate * 4) done = true;
        // (Niveles medidos por pista contra la ocarina: `audio.md` §8.3.)
        return y * 4.0 * hold;
      case Voice.ocarina:
      case Voice.flute:
        final f = _pitch(t);
        _ph1 += f / musicRate;
        final flute = ins.voice == Voice.flute;
        final tone = flute
            ? _sin(_ph1) + 0.05 * _sin(2 * _ph1) + 0.14 * _sin(3 * _ph1)
            : _sin(_ph1) + 0.08 * _sin(2 * _ph1) + 0.03 * _sin(3 * _ph1);
        // Soplo: ruido filtrado, más al empezar la nota.
        _lp += (_noise.next() - _lp) * (flute ? 0.22 : 0.15);
        final puff = 1 + 2 * math.max(0.0, 1 - t / 0.08);
        return (tone + _lp * ins.breath * (flute ? 4 : 3) * puff) * env;
      case Voice.strings:
        final f = _pitch(t);
        _ph1 += f * 1.0015 / musicRate;
        _ph2 += f * 0.9985 / musicRate;
        var s = 0.0, w = 1.0;
        for (var k = 1; k <= 6; k++) {
          s += (_sin(k * _ph1) + _sin(k * _ph2)) * w / k;
          w *= 0.82;
        }
        final cut = ins.lowpass > 0 ? ins.lowpass : 3000.0;
        _lp += (s * 0.6 - _lp) * _lpCoef(cut);
        return _lp * env;
      case Voice.horn:
        final f = _pitch(t);
        _ph1 += f / musicRate;
        // El brillo se abre con la nota.
        final bright = 0.3 + 0.35 * math.min(1.0, t / 0.08) * env;
        var s = 0.0, w = 1.0;
        for (var k = 1; k <= 8; k++) {
          s += _sin(k * _ph1) * w / k;
          w *= bright;
        }
        return s * 0.8 * env;
      case Voice.piano:
        // Dos cuerdas apenas desafinadas (±0,1 %: el batido lento) y un
        // 2.º parcial algo inarmónico, como una cuerda de verdad.
        _ph1 += freq * 1.001 / musicRate;
        _ph2 += freq * 0.999 / musicRate;
        _ph3 += freq * 2.003 / musicRate;
        // FM (relación 1): el índice baja con la nota y con un golpe suave.
        final index = 0.06 + 0.16 * vel * _bright;
        _bright *= _kBright;
        final s = _sin(_ph1 + index * _sin(_ph1)) +
            _sin(_ph2 + index * _sin(_ph2)) +
            0.22 * _bright * _sin(_ph3);
        // Martillo: un soplo de ruido grave en los primeros 12 ms.
        var hammer = 0.0;
        if (t < 0.012) {
          _lp += (_noise.next() - _lp) * 0.2;
          hammer = _lp * 0.5 * vel * (1 - t / 0.012);
        }
        return s * 0.5 * env + hammer;
      case Voice.bass:
        _ph1 += _pitch(t) / musicRate;
        return (_sin(_ph1) + 0.25 * _sin(2 * _ph1) + 0.08 * _sin(3 * _ph1)) *
            env *
            0.6;
      case Voice.drums:
        return 0;
    }
  }

  /// La altura con scoop (entra desde abajo) y vibrato retrasado.
  double _pitch(double t) {
    var f = freq;
    if (ins.scoop > 0 && t < 0.05) {
      f *= math.pow(2, -ins.scoop * (1 - t / 0.05) / 12).toDouble();
    }
    if (ins.vibratoDepth > 0 && t > ins.vibratoDelay) {
      final ramp = math.min(1.0, (t - ins.vibratoDelay) / 0.2);
      f *= 1 + ins.vibratoDepth * ramp * _sin(ins.vibratoRate * t);
    }
    return f;
  }

  /// Percusión suave: bombos y toms de seno que cae, el resto ruido
  /// filtrado.
  double _drum(double t) {
    if (t > 2.5) {
      done = true;
      return 0;
    }
    final n = _noise.next();
    _lp += (n - _lp) * 0.3;
    _lp2 += (_lp - _lp2) * 0.08;
    final hp = n - _lp;
    final band = _lp - _lp2;
    double tone(double f0, double f1, double fall) {
      final f = f1 + (f0 - f1) * math.exp(-t * fall);
      _ph1 += f / musicRate;
      return _sin(_ph1);
    }
    final double v = switch (drum) {
      'k' => tone(110, 48, 25) * math.exp(-t * 9) * 0.9 +
          band * math.exp(-t * 120) * 0.3,
      'b' => tone(75, 45, 14) * math.exp(-t * 5) * 0.9,
      's' => band * math.exp(-t * 18) * 1.2 +
          tone(190, 170, 30) * math.exp(-t * 30) * 0.25,
      'h' => hp * math.exp(-t * 60) * 0.3,
      'o' => hp * math.exp(-t * 10) * 0.22,
      't' => tone(170, 120, 12) * math.exp(-t * 8) * 0.7,
      'T' => tone(125, 85, 12) * math.exp(-t * 7) * 0.75,
      'c' => hp * math.exp(-t * 2.5) * 0.16,
      'r' => tone(2900, 2900, 1) * math.exp(-t * 4) * 0.06 +
          hp * math.exp(-t * 6) * 0.06,
      'q' => hp * math.min(1.0, t / 0.01) * math.exp(-t * 25) * 0.25,
      'a' => band * math.exp(-t * 80) * 0.6 +
          tone(1700, 1700, 1) * math.exp(-t * 60) * 0.15,
      _ => 0.0,
    };
    if (t > 0.05 && v.abs() < 1e-5 && drum != 'c') done = true;
    return v * 0.6;
  }
}

/// Toca una pieza en bucle, con exactitud de muestra.
class SongPlayer {
  SongPlayer(this.song, {int seed = 1})
      : _human = (seed * 2654435761 + 12345) & 0x7fffffff | 1,
        _sps = song.samplesPerStep(musicRate),
        _next = List.filled(song.tracks.length, 0),
        _strumFlip = List.filled(song.tracks.length, false);

  final Song song;
  final int _sps;
  final List<int> _next;
  final List<bool> _strumFlip;
  final List<_Note> _notes = [];
  int _pos = 0;
  int _seed = 1;

  /// Azar del toque humano del piano (determinista por [seed]).
  int _human;

  double _rand() {
    var x = _human;
    x ^= (x << 13) & 0x7fffffff;
    x ^= x >> 17;
    x ^= (x << 5) & 0x7fffffff;
    _human = x == 0 ? 1 : x;
    return _human / 0x7fffffff;
  }

  /// Tope de voces a la vez (`audio.md` §8.5).
  static const maxVoices = 48;

  /// Muestras de una vuelta.
  int get loopLength => song.steps * _sps;

  /// Muestra dentro de la vuelta.
  int get position => _pos;

  int get voices => _notes.length;

  /// Una pieza sin bucle que ya llegó al final (sus notas pueden seguir
  /// sonando).
  bool get finished => !song.loop && _pos >= loopLength;

  /// Terminada y sin nada sonando.
  bool get silent => finished && _notes.isEmpty;

  /// Desde el principio y sin nada sonando.
  void restart() {
    _pos = 0;
    _notes.clear();
    _next.fillRange(0, _next.length, 0);
  }

  /// Suma [frames] muestras de la pieza en [l] y [r] desde [offset].
  void render(Float64List l, Float64List r, int offset, int frames,
      double gain) {
    var done = 0;
    while (done < frames) {
      if (finished) {
        // Sin bucle: después del final solo resuenan las colas.
        for (final note in _notes) {
          note.render(l, r, offset + done, frames - done, gain);
        }
        _notes.removeWhere((x) => x.done);
        return;
      }
      final room = loopLength - _pos;
      final n = math.min(frames - done, room);
      _spawn(_pos, _pos + n);
      for (final note in _notes) {
        note.render(l, r, offset + done, n, gain);
      }
      _notes.removeWhere((x) => x.done);
      _pos += n;
      done += n;
      if (_pos >= loopLength && song.loop) {
        _pos = 0;
        _next.fillRange(0, _next.length, 0);
      }
    }
  }

  /// Arranca las notas que empiezan en [from, to) de la vuelta.
  void _spawn(int from, int to) {
    final tracks = song.tracks;
    for (var ti = 0; ti < tracks.length; ti++) {
      final track = tracks[ti];
      final ev = track.events;
      final ins = track.instrument;
      // Paneo: la melodía al centro, el resto un poco a cada lado (el
      // piano va por altura, abajo).
      final trackPan = ti == 0 ? 0.5 : 0.5 + (ti.isOdd ? -1 : 1) * (0.12 + 0.04 * (ti % 3));
      final piano = ins.voice == Voice.piano;
      var lastStart = -1, chordIndex = 0;
      while (_next[ti] < ev.length) {
        final e = ev[_next[ti]];
        final at = e.start * _sps;
        if (at >= to) break;
        _next[ti]++;
        if (at < from) continue;
        if (e.start != lastStart) {
          lastStart = e.start;
          chordIndex = 0;
          _strumFlip[ti] = !_strumFlip[ti];
        } else {
          chordIndex++;
        }
        final strum = ins.strum > 0
            ? (ins.strum * musicRate * (_strumFlip[ti] ? chordIndex : 6 - chordIndex))
                .round()
            : 0;
        final midi = e.midi;
        final freq = midi == null ? 0.0 : midiToHz(midi + ins.transpose);
        final gate = math.max(1, (e.length * _sps * ins.gate).round());
        // Piano: graves a la izquierda, agudos a la derecha (±0,25), y
        // toque humano: fuerza ±12 % y entrada 0–16 ms (§8.8.5).
        final pan = piano && midi != null
            ? 0.5 + ((midi + ins.transpose - 60) / 36).clamp(-1.0, 1.0) * 0.25
            : trackPan;
        final vel = piano ? 1 + (_rand() * 2 - 1) * 0.12 : 1.0;
        final lag = piano ? (_rand() * 0.016 * musicRate).round() : 0;
        // Muestras desde el principio de este tramo.
        final delay = at - from + strum + lag;
        _add(_Note(
          ins: ins,
          freq: freq,
          amp: ins.volume * track.gain * vel,
          pan: pan,
          delay: delay,
          gate: gate,
          seed: _seed++ * 2654435761,
          drum: e.drum,
          vel: vel,
        ));
        // Eco: tres repeticiones que se apagan.
        if (ins.echoSteps > 0 && ins.echoGain > 0) {
          var g = 1.0;
          for (var k = 1; k <= 3; k++) {
            g *= ins.echoGain;
            _add(_Note(
              ins: ins,
              freq: freq,
              amp: ins.volume * track.gain * vel * g,
              pan: pan + (k.isOdd ? 0.15 : -0.15),
              delay: delay + k * ins.echoSteps * _sps,
              gate: gate,
              seed: _seed++ * 2654435761,
              drum: e.drum,
              vel: vel,
            ));
          }
        }
      }
    }
  }

  void _add(_Note n) {
    if (_notes.length >= maxVoices) _notes.removeAt(0);
    _notes.add(n);
  }
}

/// Reverb de sala grande (Freeverb chico: 4 peines + 2 pasatodo por lado).
class Reverb {
  Reverb({this.wet = 0.28, double room = 0.84, this.damp = 0.25})
      : _feedback = room {
    for (final side in [0, 23]) {
      for (final len in const [1116, 1188, 1277, 1356]) {
        _combs.add(Float64List(len + side));
      }
      for (final len in const [556, 441]) {
        _alls.add(Float64List(len + side));
      }
    }
    _combPos = List.filled(_combs.length, 0);
    _combStore = Float64List(_combs.length);
    _allPos = List.filled(_alls.length, 0);
  }

  final double wet;
  final double _feedback;

  /// Cuánto apaga los agudos de la cola.
  final double damp;
  final _combs = <Float64List>[], _alls = <Float64List>[];
  late final List<int> _combPos, _allPos;
  late final Float64List _combStore;

  /// Pasa [l] y [r] (en el lugar) por la sala.
  void process(Float64List l, Float64List r, int frames) {
    for (var i = 0; i < frames; i++) {
      final input = (l[i] + r[i]) * 0.03;
      l[i] += _side(0, input) * wet;
      r[i] += _side(1, input) * wet;
    }
  }

  double _side(int side, double input) {
    var out = 0.0;
    for (var c = side * 4; c < side * 4 + 4; c++) {
      final buf = _combs[c];
      final p = _combPos[c];
      final y = buf[p];
      _combStore[c] = y * (1 - damp) + _combStore[c] * damp;
      buf[p] = input + _combStore[c] * _feedback;
      _combPos[c] = p + 1 == buf.length ? 0 : p + 1;
      out += y;
    }
    for (var a = side * 2; a < side * 2 + 2; a++) {
      final buf = _alls[a];
      final p = _allPos[a];
      final b = buf[p];
      buf[p] = out + b * 0.5;
      _allPos[a] = p + 1 == buf.length ? 0 : p + 1;
      out = b - out;
    }
    return out;
  }
}

/// Valor eficaz que busca la normalización (−27 dBFS: más sutil frente
/// al ambiente, §10.7).
const musicTargetRms = 0.0447;

/// Ganancia que lleva [piece] a [musicTargetRms], midiendo sus primeras
/// frases seguidas, **sin** los silencios de entre ellas, hasta juntar
/// [seconds] s de sonido (`audio.md` §8.8.6).
double measureGain(Piece piece, {double seconds = 8}) {
  final target = (seconds * musicRate).round();
  const block = 1024;
  final l = Float64List(block), r = Float64List(block);
  var sum = 0.0;
  var frames = 0;
  for (var k = 0; frames < target; k++) {
    final p = SongPlayer(piece.phrases[k % piece.phrases.length], seed: k + 1);
    var left = p.loopLength;
    while (left > 0 && frames < target) {
      final n = math.min(block, left);
      l.fillRange(0, n, 0);
      r.fillRange(0, n, 0);
      p.render(l, r, 0, n, 1);
      for (var i = 0; i < n; i++) {
        sum += l[i] * l[i] + r[i] * r[i];
      }
      frames += n;
      left -= n;
    }
  }
  final rms = math.sqrt(sum / math.max(1, 2 * frames));
  return rms < 1e-6 ? 1 : (musicTargetRms / rms).clamp(0.05, 40.0);
}

/// Toca un [Piece] (§8.8.2): silencio inicial, una frase al azar (nunca
/// la última ni la anterior), un silencio al azar de su rango y otra
/// frase. Las colas de una frase siguen sonando en el silencio.
class PiecePlayer {
  PiecePlayer(this.piece) : _rng = (piece.seed * 2246822519 + 7) & 0x7fffffff | 1 {
    restart();
  }

  final Piece piece;
  int _rng;

  /// Frases que todavía suenan (la actual y colas de las anteriores).
  final List<SongPlayer> _active = [];
  SongPlayer? _current;

  /// Muestras de silencio hasta la próxima frase.
  int _wait = 0;
  int _last = -1, _prev = -1, _count = 0;

  /// Muestras tocadas desde [restart].
  int _clock = 0;

  /// Las últimas frases que empezaron: (índice, muestra de inicio, muestra
  /// de final de partitura o -1 si sigue). Para las pruebas.
  final List<({int phrase, int start, int end})> log = [];

  /// Frase que suena ahora (null: silencio entre frases).
  int? get phrase => _current == null ? null : _last;

  int get voices => _active.fold(0, (a, p) => a + p.voices);

  double _rand() {
    var x = _rng;
    x ^= (x << 13) & 0x7fffffff;
    x ^= x >> 17;
    x ^= (x << 5) & 0x7fffffff;
    _rng = x == 0 ? 1 : x;
    return _rng / 0x7fffffff;
  }

  int _seconds(double a, double b) =>
      ((a + (b - a) * _rand()) * musicRate).round();

  /// Desde el silencio inicial y sin nada sonando.
  void restart() {
    _active.clear();
    _current = null;
    _clock = 0;
    log.clear();
    _wait = _seconds(piece.startMin, piece.startMax);
  }

  void _next() {
    final n = piece.phrases.length;
    int k;
    var tries = 0;
    do {
      k = (_rand() * n).floor().clamp(0, n - 1);
    } while ((k == _last || (k == _prev && n > 2)) && n > 1 && ++tries < 50);
    _prev = _last;
    _last = k;
    final p = SongPlayer(piece.phrases[k], seed: piece.seed * 977 + ++_count);
    _current = p;
    _active.add(p);
    if (log.length >= 64) log.removeAt(0);
    log.add((phrase: k, start: _clock, end: -1));
  }

  /// Suma [frames] muestras en [l] y [r] desde [offset], × [gain].
  void render(Float64List l, Float64List r, int offset, int frames,
      double gain) {
    var done = 0;
    while (done < frames) {
      if (_current == null && _wait <= 0) _next();
      final cur = _current;
      final n = cur == null
          ? math.min(frames - done, _wait)
          : math.min(frames - done, cur.loopLength - cur.position);
      for (final p in _active) {
        p.render(l, r, offset + done, n, gain);
      }
      _clock += n;
      done += n;
      if (cur == null) {
        _wait -= n;
      } else if (cur.finished) {
        _current = null;
        _wait = _seconds(piece.gapMin, piece.gapMax);
        final e = log.last;
        log[log.length - 1] = (phrase: e.phrase, start: e.start, end: _clock);
      }
      _active.removeWhere((p) => p.silent);
    }
  }
}

/// La mezcla de todos los temas con sus fundidos (`audio.md` §8.4).
class MusicMixer {
  MusicMixer(Map<String, Piece Function()> themes, {this.extraGain = const {}})
      : _themes = themes;

  final Map<String, Piece Function()> _themes;

  /// Ganancia extra por tema (ninguno la usa hoy).
  final Map<String, double> extraGain;

  final _players = <String, PiecePlayer>{};
  final _gains = <String, double>{};
  final _level = <String, double>{};
  final _target = <String, double>{};

  /// Cambio de nivel por muestra de cada tema mientras se funde.
  final _step = <String, double>{};
  final Reverb _reverb = Reverb();

  /// El ambiente (`audio.md` §9): sin reverb y con su propio volumen.
  final AmbientSynth ambient = AmbientSynth();

  /// Los efectos (`audio.md` §10): sin reverb, con el volumen de Ambiente.
  final SfxSynth sfx = SfxSynth();
  Float64List _l = Float64List(0), _r = Float64List(0);
  Float64List _tl = Float64List(0), _tr = Float64List(0);

  /// Volumen general (0..1).
  double volume = 0.6;

  /// El tema que sube ahora (null: silencio).
  String? current;

  Iterable<String> get themes => _themes.keys;

  /// Nivel actual de [theme] (0..1).
  double level(String theme) => _level[theme] ?? 0;

  /// El reproductor de [theme] (lo arma si hace falta).
  PiecePlayer player(String theme) => _player(theme);

  PiecePlayer _player(String id) => _players[id] ??= () {
        final piece = _themes[id]!();
        _gains[id] = measureGain(piece) * (extraGain[id] ?? 1);
        return PiecePlayer(piece);
      }();

  /// Arma ya los temas (o solo [only]) y mide su ganancia, para no
  /// hacerlo al cambiar.
  void warmUp({String? only}) {
    for (final id in _themes.keys) {
      if (only == null || id == only) _player(id);
    }
  }

  /// Hace sonar [theme] (null: silencio): sube en [fadeIn] s y lo demás
  /// baja en [fadeOut] s. Si venía apagado, empieza desde el principio.
  void play(String? theme, {double fadeIn = 3, double fadeOut = 3}) {
    current = theme;
    for (final id in _themes.keys) {
      final on = id == theme;
      _target[id] = on ? 1 : 0;
      _step[id] = 1 / (math.max(on ? fadeIn : fadeOut, 0.01) * musicRate);
      if (on && level(id) <= 0) _player(id).restart();
    }
  }

  /// Llena [out] (estéreo intercalado, 16 bits) con [frames] muestras.
  void render(Int16List out, int frames) {
    if (_l.length < frames) {
      _l = Float64List(frames);
      _r = Float64List(frames);
      _tl = Float64List(frames);
      _tr = Float64List(frames);
    }
    final l = _l, r = _r;
    l.fillRange(0, frames, 0);
    r.fillRange(0, frames, 0);
    for (final id in _themes.keys) {
      var lv = level(id);
      final tg = _target[id] ?? 0;
      if (lv <= 0 && tg <= 0) continue;
      // Rampa lineal dentro del bloque (sin escalones audibles).
      final step = _step[id] ?? 1;
      final end = tg > lv ? math.min(tg, lv + step * frames) : math.max(tg, lv - step * frames);
      final p = _player(id);
      final g = _gains[id] ?? 1;
      // El tema se renderiza aparte y se suma con la rampa.
      final tl = _tl, tr = _tr;
      tl.fillRange(0, frames, 0);
      tr.fillRange(0, frames, 0);
      p.render(tl, tr, 0, frames, g);
      for (var i = 0; i < frames; i++) {
        final k = lv + (end - lv) * (i / frames);
        l[i] += tl[i] * k;
        r[i] += tr[i] * k;
      }
      lv = end;
      _level[id] = lv;
      if (lv <= 0 && tg <= 0) p.restart();
    }
    _reverb.process(l, r, frames);
    final v = volume.clamp(0.0, 1.0);
    for (var i = 0; i < frames; i++) {
      l[i] *= v;
      r[i] *= v;
    }
    ambient.render(l, r, frames);
    sfx.render(l, r, frames);
    for (var i = 0; i < frames; i++) {
      out[2 * i] = (_limit(l[i]) * 32767).round();
      out[2 * i + 1] = (_limit(r[i]) * 32767).round();
    }
  }

  /// Limitador suave: lineal hasta 0,6 y luego se curva hacia 1.
  static double _limit(double x) {
    final a = x.abs();
    if (a <= 0.6) return x;
    final y = 0.6 + 0.4 * _tanh(math.min((a - 0.6) / 0.4, 10.0));
    return x < 0 ? -y : y;
  }

  static double _tanh(double x) {
    final e = math.exp(2 * x);
    return (e - 1) / (e + 1);
  }
}
