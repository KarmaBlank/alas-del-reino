// Traducido de features/audio/domain/music/pieces/night.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class NightLib
{

    /// <summary>
    /// Noche (`audio.md` §8.8.3): más lenta, menos notas, más grave, con un
    /// colchón casi inaudible. La menor eólico, 54 bpm, silencios de 20 a
    /// 40 s. Pieza propia.
    /// </summary>
    public static Piece NightPiece()
    {
        const double bpm = 54.0;
        return new Piece(id: "night", title: "Noche", gapMin: 20.0, gapMax: 40.0, startMin: 4.0, startMax: 9.0, seed: 23L, phrases: DartList<Song>.Of(new Song[]
        {
            PhraseLib.Phrase("noche-1", bpm: bpm, steps: 20L, right: "E5:4 C5:4 B4:12", left: "A1+E2:20", pad: "A3+C4+E4:20"),
            PhraseLib.Phrase("noche-2", bpm: bpm, steps: 20L, right: ". . . . D5:2 E5:2 G5:4 E5:8", left: "F2:20", pad: "F3+A3+C4:20"),
            PhraseLib.Phrase("noche-3", bpm: bpm, steps: 20L, right: "A4:4 C5:2 B4:2 G4:12", left: "E2:20", pad: "E3+G3+B3:20"),
            PhraseLib.Phrase("noche-4", bpm: bpm, steps: 20L, right: "C5:4 . . E5:4 A5:10", left: "A1:20", pad: "A3+C4+E4:20"),
            PhraseLib.Phrase("noche-5", bpm: bpm, steps: 20L, right: "G4:2 A4:2 C5:4 D5:4 B4:8", left: "G2:20", pad: "G3+B3+D4:20"),
        }));
    }
}
