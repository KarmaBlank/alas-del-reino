/// Instrumentos de la música de piano sutil (`audio.md` §8.8.5): solo
/// piano y un colchón muy suave. Las piezas usan estos o un `copyWith`.
library;

import 'score.dart';

abstract final class Inst {
  /// Mano derecha: piano suave con cola larga (pedal puesto).
  static const piano = Instrument(
    voice: Voice.piano,
    volume: 0.3,
    decay: 4,
    release: 0.6,
  );

  /// Mano izquierda: notas graves que resuenan más y suenan menos.
  static const pianoLow = Instrument(
    voice: Voice.piano,
    volume: 0.2,
    decay: 5,
    release: 0.8,
  );

  /// Gotas (bosque): notas cortas y separadas, sin pedal.
  static const pianoDrop = Instrument(
    voice: Voice.piano,
    volume: 0.26,
    decay: 2.2,
    release: 0.35,
    gate: 0.9,
  );

  /// Piano con eco (santuario).
  static const pianoEcho = Instrument(
    voice: Voice.piano,
    volume: 0.24,
    decay: 4,
    release: 0.6,
    echoSteps: 3,
    echoGain: 0.35,
  );

  /// Colchón casi inaudible (~12 dB debajo del piano): cuerdas con
  /// ataque de 2,5 s, pasabajos a 900 Hz y salida de 3 s.
  static const pad = Instrument(
    voice: Voice.strings,
    volume: 0.045,
    attack: 2.5,
    decay: 1,
    sustain: 0.8,
    release: 3,
    gate: 1,
    lowpass: 900,
  );
}
