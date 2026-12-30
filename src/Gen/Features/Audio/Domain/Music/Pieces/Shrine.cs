// Traducido de features/audio/domain/music/pieces/shrine.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class ShrineLib
{

    /// <summary>
    /// Santuario (`audio.md` §8.8.3): misterioso y quieto. Acordes de 4.ª,
    /// notas con eco y un colchón grave sostenido. Do lidio y tonos enteros,
    /// 50 bpm, silencios de 7 a 16 s. Pieza propia.
    /// </summary>
    public static Piece ShrinePiece()
    {
        const double bpm = 50.0;
        return new Piece(id: "shrine", title: "Santuario", gapMin: 7.0, gapMax: 16.0, startMin: 4.0, startMax: 9.0, seed: 53L, phrases: DartList<Song>.Of(new Song[]
        {
            PhraseLib.Phrase("santuario-1", bpm: bpm, steps: 16L, rightHand: Inst.PianoEcho, right: "F#5+B5:4 E5:4 D5:8", left: "C2:16", pad: "C3+G3:16"),
            PhraseLib.Phrase("santuario-2", bpm: bpm, steps: 16L, rightHand: Inst.PianoEcho, right: "G5+C6:4 . . A5:2 F#5:8", left: "C2:16", pad: "C3+G3+D4:16"),
            PhraseLib.Phrase("santuario-3", bpm: bpm, steps: 16L, rightHand: Inst.PianoEcho, right: "E5+A5+D6:6 . . B4:8", left: "D2:16", pad: "D3+A3:16"),
            PhraseLib.Phrase("santuario-4", bpm: bpm, steps: 16L, rightHand: Inst.PianoEcho, right: "C5:2 D5:2 E5:2 F#5:2 G#5:8", left: "C2:16", pad: "C3+E3+G#3:16"),
            PhraseLib.Phrase("santuario-5", bpm: bpm, steps: 16L, rightHand: Inst.PianoEcho, right: "B5:2 F#5:2 E6:4 D6:8", left: "G1+D2:16", pad: "G2+D3+A3:16"),
        }));
    }
}
