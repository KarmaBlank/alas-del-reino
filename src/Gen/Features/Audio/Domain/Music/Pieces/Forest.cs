// Traducido de features/audio/domain/music/pieces/forest.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class ForestLib
{

    /// <summary>
    /// Bosque (`audio.md` §8.8.3): gotas, notas cortas y separadas; pregunta
    /// arriba y respuesta abajo. Mi menor pentatónica (con Do# dórico), 72
    /// bpm, silencios de 16 a 34 s. Pieza propia.
    /// </summary>
    public static Piece ForestPiece()
    {
        const double bpm = 72.0;
        return new Piece(id: "forest", title: "Bosque", gapMin: 16.0, gapMax: 34.0, startMin: 4.0, startMax: 9.0, seed: 41L, phrases: DartList<Song>.Of(new Song[]
        {
            PhraseLib.Phrase("bosque-1", bpm: bpm, steps: 16L, rightHand: Inst.PianoDrop, right: "B5:1 . E6:1 . . . D6:1 B5:3 . . . . A5:1 .", left: ".:8 E3:1 . G3:1 . B2:4"),
            PhraseLib.Phrase("bosque-2", bpm: bpm, steps: 18L, rightHand: Inst.PianoDrop, right: "G5:1 . A5:1 . B5:2 . . D6:1 . . . E5:6", left: "E2:10 .:4 A2:4"),
            PhraseLib.Phrase("bosque-3", bpm: bpm, steps: 20L, rightHand: Inst.PianoDrop, right: ". . E5:1 . G5:1 . C#6:2 B5:6 .:6", left: "A2:2 .:6 E3:1 . D3:1 B2:9"),
            PhraseLib.Phrase("bosque-4", bpm: bpm, steps: 20L, rightHand: Inst.PianoDrop, right: "D6:1 B5:1 . . A5:1 G5:1 . . E5:4 .:8", left: ".:12 G2:1 . E2:6"),
            PhraseLib.Phrase("bosque-5", bpm: bpm, steps: 18L, rightHand: Inst.PianoDrop, right: "E6:1 .:3 B5:1 .:3 G5:1 .:3 A5:1 . B5:4", left: "E2+B2:18"),
        }));
    }
}
