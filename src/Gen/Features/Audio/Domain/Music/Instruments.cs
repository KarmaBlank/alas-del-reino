// Traducido de features/audio/domain/music/instruments.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


public static partial class Inst
{
    /// <summary>Mano derecha: piano suave con cola larga (pedal puesto).</summary>
    public static readonly Instrument Piano = new Instrument(voice: Voice.Piano, volume: 0.3, decay: 4.0, release: 0.6);
    /// <summary>Mano izquierda: notas graves que resuenan más y suenan menos.</summary>
    public static readonly Instrument PianoLow = new Instrument(voice: Voice.Piano, volume: 0.2, decay: 5.0, release: 0.8);
    /// <summary>Gotas (bosque): notas cortas y separadas, sin pedal.</summary>
    public static readonly Instrument PianoDrop = new Instrument(voice: Voice.Piano, volume: 0.26, decay: 2.2, release: 0.35, gate: 0.9);
    /// <summary>Piano con eco (santuario).</summary>
    public static readonly Instrument PianoEcho = new Instrument(voice: Voice.Piano, volume: 0.24, decay: 4.0, release: 0.6, echoSteps: 3L, echoGain: 0.35);
    /// <summary>
    /// Colchón casi inaudible (~12 dB debajo del piano): cuerdas con
    /// ataque de 2,5 s, pasabajos a 900 Hz y salida de 3 s.
    /// </summary>
    public static readonly Instrument Pad = new Instrument(voice: Voice.Strings, volume: 0.045, attack: 2.5, decay: 1.0, sustain: 0.8, release: 3.0, gate: 1.0, lowpass: 900.0);
}
