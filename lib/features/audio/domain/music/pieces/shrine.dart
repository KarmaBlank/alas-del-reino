import '../instruments.dart';
import '../score.dart';
import 'phrase.dart';

/// Santuario (`audio.md` §8.8.3): misterioso y quieto. Acordes de 4.ª,
/// notas con eco y un colchón grave sostenido. Do lidio y tonos enteros,
/// 50 bpm, silencios de 7 a 16 s. Pieza propia.
Piece shrinePiece() {
  const bpm = 50.0;
  return Piece(
    id: 'shrine',
    title: 'Santuario',
    // Silencios más largos (§10.7).
    gapMin: 7,
    gapMax: 16,
    startMin: 4,
    startMax: 9,
    seed: 53,
    phrases: [
      phrase('santuario-1', bpm: bpm, steps: 16, rightHand: Inst.pianoEcho,
          right: 'F#5+B5:4 E5:4 D5:8',
          left: 'C2:16',
          pad: 'C3+G3:16'),
      phrase('santuario-2', bpm: bpm, steps: 16, rightHand: Inst.pianoEcho,
          right: 'G5+C6:4 . . A5:2 F#5:8',
          left: 'C2:16',
          pad: 'C3+G3+D4:16'),
      phrase('santuario-3', bpm: bpm, steps: 16, rightHand: Inst.pianoEcho,
          right: 'E5+A5+D6:6 . . B4:8',
          left: 'D2:16',
          pad: 'D3+A3:16'),
      phrase('santuario-4', bpm: bpm, steps: 16, rightHand: Inst.pianoEcho,
          right: 'C5:2 D5:2 E5:2 F#5:2 G#5:8',
          left: 'C2:16',
          pad: 'C3+E3+G#3:16'),
      phrase('santuario-5', bpm: bpm, steps: 16, rightHand: Inst.pianoEcho,
          right: 'B5:2 F#5:2 E6:4 D6:8',
          left: 'G1+D2:16',
          pad: 'G2+D3+A3:16'),
    ],
  );
}
