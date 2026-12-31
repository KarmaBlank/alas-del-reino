#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Audio.Domain;

public enum TitanSay { Step, Call, Creak, Breath }

/// <summary>
/// Un sonido de un titán (`audio.md` §13): qué hace, a cuántas u, de qué lado,
/// su tamaño, su voz (0..1, de su nombre) y dónde vive (0 tierra, 1 mar, 2 cielo).
/// </summary>
public readonly record struct TitanNote(TitanSay Say, double Distance, double Pan, double Size, double Voice, int Realm)
{
    public DartList<double> ToList() => DartList<double>.Of(new[] { (double)Say, Distance, Pan, Size, Voice, Realm });

    /// <summary>Lee un mensaje; null si no es uno.</summary>
    public static TitanNote? FromList(DartList<object> v)
    {
        if (v.Length != 6 || v.Any((object x) => !D.IsNum(x))) return null;
        var n = new double[6];
        for (var i = 0; i < 6; i++) if (!double.IsFinite(n[i] = D.Num(v[i]))) return null;
        if (n[0] is < 0 or > 3) return null;
        return new((TitanSay)(int)n[0], System.Math.Max(0, n[1]), System.Math.Clamp(n[2], 0, 1), System.Math.Clamp(n[3], 0.2, 5), System.Math.Clamp(n[4], 0, 1), System.Math.Clamp((int)n[5], 0, 2));
    }

    static double Half(TitanSay s) => s switch { TitanSay.Step => 170, TitanSay.Call => 650, TitanSay.Creak => 110, _ => 90 };
    /// <summary>Hasta dónde se oye (u), por tamaño.</summary>
    public static double Reach(TitanSay s) => s switch { TitanSay.Step => 1600, TitanSay.Call => 3200, TitanSay.Creak => 260, _ => 200 };
    public bool Heard => Distance < Reach(Say) * Size;
    /// <summary>Cuánto llega (0..1). Se va del todo, sin escalón, al final de su alcance.</summary>
    public double Loud
    {
        get
        {
            double k = Distance / (Half(Say) * Size), end = System.Math.Clamp((1 - Distance / (Reach(Say) * Size)) * 5, 0, 1);
            return end / (1 + k * k);
        }
    }
    /// <summary>Lo más agudo que deja pasar el aire (Hz).</summary>
    public double AirHz => 180 + 3500 * System.Math.Exp(-Distance / 450);
    /// <summary>La misma llamada, muy a lo lejos (el menú, §13.5).</summary>
    public const double Afar = 2200;
    public TitanNote FromAfar() => this with { Distance = System.Math.Max(Distance, Afar * Size) };
    /// <summary>Cuánto tarda en llegar (s).</summary>
    public double Delay => System.Math.Min(3, Distance / 200);
    /// <summary>Cuánto va al eco del valle (0..1): de lejos se oye más el eco que el golpe.</summary>
    public double Wet => 0.3 + 0.6 * (1 - System.Math.Exp(-Distance / 350));
    /// <summary>Cuánto tiembla lo que está junto al jugador (0..1).</summary>
    public double Around => Say == TitanSay.Step ? System.Math.Pow(System.Math.Clamp(1 - Distance / (320 * Size), 0, 1), 1.3) : 0;
}

/// <summary>Un titán para el oído: dónde están su centro y su cabeza.</summary>
public readonly record struct TitanNear(string Name, double Distance, double HeadDistance, double Pan, double Size, int Realm);

/// <summary>
/// Cuándo habla cada titán (§13.1): una llamada, a veces una respuesta de otro
/// al alcance, y después un silencio largo de todos; crujidos y respiración de cerca. Las pisadas las avisa él.
/// </summary>
public sealed class TitanVoices(int seed = 5)
{
    /// <summary>Segundos de silencio de todos después de una llamada, y hasta la primera desde que está al alcance.</summary>
    public const double CallMin = 150, CallMax = 300, FirstMin = 8, FirstMax = 25;

    sealed class Clock { public double Call, Creak, Breath; public bool Heard, Reply; }
    readonly Dictionary<string, Clock> _clocks = [];
    readonly System.Random _rng = new(seed);
    double _calm;

    double Between(double a, double b) => a + (b - a) * _rng.NextDouble();

    /// <summary>La voz de un nombre: siempre la misma.</summary>
    public static double VoiceOf(string name)
    {
        uint h = 2166136261;
        foreach (var c in name) h = (h ^ c) * 16777619;
        h ^= h >> 15; h *= 0x85ebca6b; h ^= h >> 13; h *= 0xc2b2ae35; h ^= h >> 16;
        return h / 4294967296.0;
    }

    /// <summary>Cuánto pesa su presencia (0..1): retira la música y trae el aire bajo.</summary>
    public static double Presence(IReadOnlyList<TitanNear> all)
    {
        double most = 0;
        foreach (var t in all) most = System.Math.Max(most, System.Math.Clamp((700 * t.Size - t.Distance) / (450 * t.Size), 0, 1));
        return most * most * (3 - 2 * most);
    }

    public List<TitanNote> Advance(double dt, IReadOnlyList<TitanNear> all)
    {
        var said = new List<TitanNote>();
        _calm -= dt;
        foreach (var t in all)
        {
            if (!_clocks.TryGetValue(t.Name, out var c)) _clocks[t.Name] = c = new();
            TitanNote Note(TitanSay s, double d) => new(s, d, t.Pan, t.Size, VoiceOf(t.Name), t.Realm);
            if (!Note(TitanSay.Call, t.Distance).Heard) { c.Heard = c.Reply = false; continue; }
            if (!c.Heard)
            {
                c.Heard = true;
                c.Call = Between(FirstMin, FirstMax); c.Creak = Between(2, 8); c.Breath = Between(2, 8);
            }
            if ((c.Call -= dt) <= 0)
            {
                // El silencio es de todos: solo lo rompe quien contesta.
                if (_calm > 0 && !c.Reply) c.Call = _calm + Between(0, 30);
                else
                {
                    said.Add(Note(TitanSay.Call, t.HeadDistance));
                    var reply = c.Reply;
                    c.Reply = false;
                    c.Call = Between(CallMin, CallMax);
                    // Una respuesta no pide otra, y no siempre contestan.
                    if (reply) continue;
                    _calm = Between(CallMin, CallMax);
                    if (_rng.NextDouble() > 0.6) continue;
                    Clock other = null;
                    foreach (var o in all)
                        if (o.Name != t.Name && _clocks.TryGetValue(o.Name, out var k) && k.Heard && (other is null || k.Call < other.Call)) other = k;
                    if (other is not null) { other.Call = Between(7, 11); other.Reply = true; }
                }
            }
            if (Note(TitanSay.Creak, t.Distance) is { Heard: true } creak && (c.Creak -= dt) <= 0) { said.Add(creak); c.Creak = Between(12, 30); }
            if (Note(TitanSay.Breath, t.HeadDistance) is { Heard: true } breath && (c.Breath -= dt) <= 0) { said.Add(breath); c.Breath = Between(10, 18); }
        }
        return said;
    }
}
