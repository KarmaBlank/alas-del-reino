import '../instruments.dart';
import '../score.dart';
import 'phrase.dart';

/// Bosque (`audio.md` §8.8.3): gotas, notas cortas y separadas; pregunta
/// arriba y respuesta abajo. Mi menor pentatónica (con Do# dórico), 72
/// bpm, silencios de 16 a 34 s. Pieza propia.
Piece forestPiece() {
  const bpm = 72.0;
  return Piece(
    id: 'forest',
    title: 'Bosque',
    // Silencios más largos (§10.7).
    gapMin: 16,
    gapMax: 34,
    startMin: 4,
    startMax: 9,
    seed: 41,
    phrases: [
      phrase('bosque-1', bpm: bpm, steps: 16, rightHand: Inst.pianoDrop,
          right: 'B5:1 . E6:1 . . . D6:1 B5:3 . . . . A5:1 .',
          left: '.:8 E3:1 . G3:1 . B2:4'),
      phrase('bosque-2', bpm: bpm, steps: 18, rightHand: Inst.pianoDrop,
          right: 'G5:1 . A5:1 . B5:2 . . D6:1 . . . E5:6',
          left: 'E2:10 .:4 A2:4'),
      phrase('bosque-3', bpm: bpm, steps: 20, rightHand: Inst.pianoDrop,
          right: '. . E5:1 . G5:1 . C#6:2 B5:6 .:6',
          left: 'A2:2 .:6 E3:1 . D3:1 B2:9'),
      phrase('bosque-4', bpm: bpm, steps: 20, rightHand: Inst.pianoDrop,
          right: 'D6:1 B5:1 . . A5:1 G5:1 . . E5:4 .:8',
          left: '.:12 G2:1 . E2:6'),
      phrase('bosque-5', bpm: bpm, steps: 18, rightHand: Inst.pianoDrop,
          right: 'E6:1 .:3 B5:1 .:3 G5:1 .:3 A5:1 . B5:4',
          left: 'E2+B2:18'),
    ],
  );
}
