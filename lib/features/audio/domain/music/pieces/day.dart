import '../score.dart';
import 'phrase.dart';

/// Día (`audio.md` §8.8.3): abierto y tranquilo. Notas sueltas en el
/// agudo sobre una nota grave que resuena. Re mayor (con Sol# lidio a
/// veces), 66 bpm, silencios de 14 a 30 s. Pieza propia.
Piece dayPiece() {
  const bpm = 66.0;
  return Piece(
    id: 'day',
    title: 'Día',
    // Silencios más largos (§10.7).
    gapMin: 14,
    gapMax: 30,
    startMin: 4,
    startMax: 9,
    seed: 11,
    phrases: [
      phrase('día-1', bpm: bpm, steps: 18,
          right: 'A5:2 F#5:2 E5:4 . . D5:8',
          left: 'D2:2 A2:16'),
      phrase('día-2', bpm: bpm, steps: 18,
          right: '. . B5:2 A5:1 E5:3 F#5:6 .:4',
          left: 'G2:4 D3:14'),
      phrase('día-3', bpm: bpm, steps: 18,
          right: 'E5:2 A5:2 B5:2 C#6:4 A5:8',
          left: 'A2:18'),
      phrase('día-4', bpm: bpm, steps: 20,
          right: 'F#5:3 E5:1 D5:4 A4:4 B4:8',
          left: 'B1:2 F#2:18'),
      phrase('día-5', bpm: bpm, steps: 20,
          right: 'D6:4 A5:4 G#5:2 A5:2 E5:8',
          left: 'D2+A2:20'),
      phrase('día-6', bpm: bpm, steps: 20,
          right: '. . F#5:2 G5:2 A5:2 D5:4 E5:8',
          left: 'G2:6 E2:14'),
    ],
  );
}
