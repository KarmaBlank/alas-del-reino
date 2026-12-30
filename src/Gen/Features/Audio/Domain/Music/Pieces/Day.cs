// Traducido de features/audio/domain/music/pieces/day.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class DayLib
{

    /// <summary>
    /// Día (`audio.md` §8.8.3): abierto y tranquilo. Notas sueltas en el
    /// agudo sobre una nota grave que resuena. Re mayor (con Sol# lidio a
    /// veces), 66 bpm, silencios de 14 a 30 s. Pieza propia.
    /// </summary>
    public static Piece DayPiece()
    {
        const double bpm = 66.0;
        return new Piece(id: "day", title: "Día", gapMin: 14.0, gapMax: 30.0, startMin: 4.0, startMax: 9.0, seed: 11L, phrases: DartList<Song>.Of(new Song[]
        {
            PhraseLib.Phrase("día-1", bpm: bpm, steps: 18L, right: "A5:2 F#5:2 E5:4 . . D5:8", left: "D2:2 A2:16"),
            PhraseLib.Phrase("día-2", bpm: bpm, steps: 18L, right: ". . B5:2 A5:1 E5:3 F#5:6 .:4", left: "G2:4 D3:14"),
            PhraseLib.Phrase("día-3", bpm: bpm, steps: 18L, right: "E5:2 A5:2 B5:2 C#6:4 A5:8", left: "A2:18"),
            PhraseLib.Phrase("día-4", bpm: bpm, steps: 20L, right: "F#5:3 E5:1 D5:4 A4:4 B4:8", left: "B1:2 F#2:18"),
            PhraseLib.Phrase("día-5", bpm: bpm, steps: 20L, right: "D6:4 A5:4 G#5:2 A5:2 E5:8", left: "D2+A2:20"),
            PhraseLib.Phrase("día-6", bpm: bpm, steps: 20L, right: ". . F#5:2 G5:2 A5:2 D5:4 E5:8", left: "G2:6 E2:14"),
        }));
    }
}
