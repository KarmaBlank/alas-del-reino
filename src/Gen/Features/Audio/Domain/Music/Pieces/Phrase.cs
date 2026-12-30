// Traducido de features/audio/domain/music/pieces/phrase.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music.Pieces;

public static partial class PhraseLib
{

    /// <summary>
    /// Una frase de §8.8.2: mano derecha, mano izquierda y colchón opcional,
    /// en corcheas (2 pasos por pulso). Comprueba que todo mida [steps].
    /// </summary>
    public static Song Phrase(string id, double bpm, long steps, string right, string left = null, string pad = null, Instrument rightHand = null)
    {
        rightHand ??= Inst.Piano;
        string b(string s)
        {
            return DslLib.Bar(s, steps: steps);
        }
        return new Song(id: id, title: id, bpm: bpm, stepsPerBeat: 2L, beatsPerBar: 4L, loop: false, tracks: D.Build(new DartList<Track>(), l1_ =>
        {
            l1_.Add(new Track("derecha", rightHand, b(right)));
            if (left is not null)
            {
                l1_.Add(new Track("izquierda", Inst.PianoLow, b(left)));
            }
            if (pad is not null)
            {
                l1_.Add(new Track("colchón", Inst.Pad, b(pad)));
            }
        }));
    }
}
