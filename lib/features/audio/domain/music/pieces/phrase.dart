import '../dsl.dart';
import '../instruments.dart';
import '../score.dart';

/// Una frase de §8.8.2: mano derecha, mano izquierda y colchón opcional,
/// en corcheas (2 pasos por pulso). Comprueba que todo mida [steps].
Song phrase(
  String id, {
  required double bpm,
  required int steps,
  required String right,
  String? left,
  String? pad,
  Instrument rightHand = Inst.piano,
}) {
  String b(String s) => bar(s, steps: steps);
  return Song(
    id: id,
    title: id,
    bpm: bpm,
    stepsPerBeat: 2,
    beatsPerBar: 4,
    loop: false,
    tracks: [
      Track('derecha', rightHand, b(right)),
      if (left != null) Track('izquierda', Inst.pianoLow, b(left)),
      if (pad != null) Track('colchón', Inst.pad, b(pad)),
    ],
  );
}
