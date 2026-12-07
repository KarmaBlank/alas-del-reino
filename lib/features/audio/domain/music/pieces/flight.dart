import '../score.dart';
import 'phrase.dart';

/// Vuelo alto (`audio.md` §8.8.3): arpegios lentos que suben y quedan
/// flotando sobre un colchón abierto. Mi mayor (sus2 / add9), 60 bpm,
/// silencios de 8 a 18 s. Pieza propia.
Piece flightPiece() {
  const bpm = 60.0;
  return Piece(
    id: 'flight',
    title: 'Vuelo alto',
    // Silencios más largos (§10.7).
    gapMin: 8,
    gapMax: 18,
    startMin: 4,
    startMax: 9,
    seed: 37,
    phrases: [
      phrase('vuelo-1', bpm: bpm, steps: 16,
          right: 'E4:1 B4:1 F#5:1 G#5:1 B5:12',
          left: 'E2:16',
          pad: 'E3+B3+F#4:16'),
      phrase('vuelo-2', bpm: bpm, steps: 16,
          right: 'A4:1 E5:1 B5:1 C#6:1 E6:4 B5:8',
          left: 'A2:16',
          pad: 'A3+E4+B4:16'),
      phrase('vuelo-3', bpm: bpm, steps: 16,
          right: 'C#5:1 G#5:1 B5:2 F#5:4 E5:8',
          left: 'C#2:16',
          pad: 'C#3+G#3+B3:16'),
      phrase('vuelo-4', bpm: bpm, steps: 16,
          right: 'B4:1 F#5:1 A5:1 B5:1 E6:2 D#6:2 B5:8',
          left: 'B1:16',
          pad: 'B2+F#3+A3:16'),
      phrase('vuelo-5', bpm: bpm, steps: 16,
          right: 'E5:2 F#5:2 G#5:2 B5:2 G#5:8',
          left: 'E2+B2:16',
          pad: 'E3+G#3+B3:16'),
      phrase('vuelo-6', bpm: bpm, steps: 16,
          right: 'F#4:1 C#5:1 G#5:1 A5:5 E5:8',
          left: 'A1:16',
          pad: 'A2+E3+B3:16'),
    ],
  );
}
