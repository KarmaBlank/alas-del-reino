// Traducido de features/audio/domain/music/pieces/flight.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class FlightLib
{

    /// <summary>
    /// Vuelo alto (`audio.md` §8.8.3): arpegios lentos que suben y quedan
    /// flotando sobre un colchón abierto. Mi mayor (sus2 / add9), 60 bpm,
    /// silencios de 8 a 18 s. Pieza propia.
    /// </summary>
    public static Piece FlightPiece()
    {
        const double bpm = 60.0;
        return new Piece(id: "flight", title: "Vuelo alto", gapMin: 8.0, gapMax: 18.0, startMin: 4.0, startMax: 9.0, seed: 37L, phrases: DartList<Song>.Of(new Song[]
        {
            PhraseLib.Phrase("vuelo-1", bpm: bpm, steps: 16L, right: "E4:1 B4:1 F#5:1 G#5:1 B5:12", left: "E2:16", pad: "E3+B3+F#4:16"),
            PhraseLib.Phrase("vuelo-2", bpm: bpm, steps: 16L, right: "A4:1 E5:1 B5:1 C#6:1 E6:4 B5:8", left: "A2:16", pad: "A3+E4+B4:16"),
            PhraseLib.Phrase("vuelo-3", bpm: bpm, steps: 16L, right: "C#5:1 G#5:1 B5:2 F#5:4 E5:8", left: "C#2:16", pad: "C#3+G#3+B3:16"),
            PhraseLib.Phrase("vuelo-4", bpm: bpm, steps: 16L, right: "B4:1 F#5:1 A5:1 B5:1 E6:2 D#6:2 B5:8", left: "B1:16", pad: "B2+F#3+A3:16"),
            PhraseLib.Phrase("vuelo-5", bpm: bpm, steps: 16L, right: "E5:2 F#5:2 G#5:2 B5:2 G#5:8", left: "E2+B2:16", pad: "E3+G#3+B3:16"),
            PhraseLib.Phrase("vuelo-6", bpm: bpm, steps: 16L, right: "F#4:1 C#5:1 G#5:1 A5:5 E5:8", left: "A1:16", pad: "A2+E3+B3:16"),
        }));
    }
}
