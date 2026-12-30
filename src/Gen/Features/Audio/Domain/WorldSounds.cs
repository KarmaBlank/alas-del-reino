// Traducido de features/audio/domain/world_sounds.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain;


/// <summary>
/// Las alas de un ave (§10.9.1). Un golpe de aire solo en el despegue
/// (los primeros [takeoffBeats] golpes) y al empezar a subir tras un rato
/// sin aletear ([climbBeats]); aleteando seguido (sostenerse sobre el
/// agua, crucero) no se repite cada golpe: queda un viento suave, como al
/// planear rápido. Cada golpe varía un poco de tono y volumen.
/// </summary>
public partial class WingSounds
{
    /// <summary>Fuerza del aleteo (0..1) desde la que cuenta como golpe.</summary>
    public const double MinFlap = 0.3;
    /// <summary>Golpes que suenan al despegar (del suelo o del agua).</summary>
    public const long TakeoffBeats = 3;
    /// <summary>
    /// Golpes que suenan al volver a subir en el aire, tras [restSec] s sin
    /// aletear fuerte.
    /// </summary>
    public const long ClimbBeats = 2;
    public const double RestSec = 2.5;
    /// <summary>Rapidez (u/s) desde la que se oye el viento en las plumas.</summary>
    public const double GlideSpeed = 6.0;
    /// <summary>Cada cuánto (s) el viento en las plumas, con algo de azar.</summary>
    public const double GlideEvery = 3.2;
    /// <summary>Volumen del viento aleteando seguido (sobre el de planear).</summary>
    public const double SustainGain = 0.6;
    public long _seed;
    public double? _lastPhase;
    public bool _wasAir = false;
    public double _glideWait = 1.0;
    public long _beatsLeft = 0;
    public double _rest = 99.0;

    public WingSounds(long seed = 1)
    {
        this._seed = (seed == 0) ? 1L : seed;
    }

    /// <summary>0..1, determinista por semilla (las pruebas y el video se repiten).</summary>
    public double _rand()
    {
        _seed ^= D.Shl(_seed, 13);
        _seed &= 0xffffffffL;
        _seed ^= D.Shr(_seed, 17);
        _seed ^= D.Shl(_seed, 5);
        _seed &= 0xffffffffL;
        return (double)_seed / 0x100000000L;
    }

    /// <summary>
    /// Avanza [dt] s. [wingPhase]: la fase del aleteo (rad, la del dibujo:
    /// el ala arriba en π/2 de cada vuelta); [strength] 0..1 cuánto empuja
    /// (`lift / 3,5`); [airborne] si vuela; [speed] u/s; [distance] a la
    /// cámara; [pan] 0..1; [size] 1 el ave de montar (más grande, más
    /// grave). Devuelve los efectos que tocan este cuadro.
    /// </summary>
    public DartList<SfxEvent> Step(double dt, double wingPhase, double strength, bool airborne, double speed, double distance, double pan = 0.5, double size = 1.0)
    {
        DartList<SfxEvent> @out = new DartList<SfxEvent>();
        double? last = _lastPhase;
        _lastPhase = wingPhase;
        bool wasAir = _wasAir;
        _wasAir = airborne;
        if ((!airborne) || (last is null))
        {
            _glideWait = 1.0;
            _beatsLeft = 0L;
            _rest = 99.0;
            return @out;
        }
        // Recién despegado: el despegue suena.
        if (!wasAir)
        {
            _beatsLeft = TakeoffBeats;
        }
        bool flapping = strength >= MinFlap;
        if (flapping)
        {
            // Empieza a subir tras un rato sin aletear: unos golpes.
            if (_rest >= RestSec)
            {
                _beatsLeft = System.Math.Max(_beatsLeft, ClimbBeats);
            }
            _rest = 0.0;
        }
        else
        {
            _rest += dt;
        }
        double hear = WorldSoundsLib.HearAt(distance);
        double pitch = 1L / D.Pow(D.Clamp((double)size, 0.4, 3.0), 0.35);
        // Una bajada del ala: la fase pasa por π/2 (arriba) de alguna vuelta.
        if (flapping && _beatsLeft > 0 && wingPhase > last.Value)
        {
            double top = (last.Value - (System.Math.PI / 2L)) / (2L * System.Math.PI);
            double now = (wingPhase - (System.Math.PI / 2L)) / (2L * System.Math.PI);
            if (D.Floor(now) > D.Floor(top))
            {
                _beatsLeft--;
                // Al azar: tono ±7 % y volumen 0 a −3 dB.
                double g = (0.45 + 0.55 * strength) * (0.7 + 0.3 * _rand()) * hear;
                if (g > 0.02)
                {
                    @out.Add(new SfxEvent(SfxKind.Flap, gain: g, pan: pan, pitch: pitch * (0.93 + 0.14 * _rand())));
                }
            }
        }
        // Viento en las plumas: planeando rápido o aleteando seguido.
        bool sustained = flapping && (_beatsLeft == 0);
        if (speed > GlideSpeed && ((!flapping) || sustained))
        {
            _glideWait -= dt;
            if (_glideWait <= 0L)
            {
                _glideWait = GlideEvery * (0.8 + 0.4 * _rand());
                double g = System.Math.Min(1.0, speed / 25L) * (sustained ? (double)(SustainGain) : (double)(1L)) * (0.8 + 0.2 * _rand()) * hear;
                if (g > 0.02)
                {
                    @out.Add(new SfxEvent(SfxKind.Glide, gain: g, pan: pan, pitch: pitch * (0.9 + 0.2 * _rand()), length: 1.8));
                }
            }
        }
        else
        {
            _glideWait = System.Math.Min(_glideWait, 0.6);
        }
        return @out;
    }
}

/// <summary>
/// Que dos chapuzones del mismo cuerpo no se pisen (§10.9.2): uno cada
/// [gap] s como mucho (un ave que roza o se mece en la orilla).
/// </summary>
public partial class SplashGate
{
    public const double Gap = 0.6;
    public double _since = Gap;

    /// <summary>Avanza [dt]; true si este chapuzón [want] puede sonar.</summary>
    public bool Step(double dt, bool want)
    {
        _since += dt;
        if ((!want) || _since < Gap)
        {
            return false;
        }
        _since = 0.0;
        return true;
    }
}

/// <summary>
/// Las brazadas al nadar (§10.11): el viajero, el ave o la montura en el
/// agua y moviéndose. Una cada [interval] s (± 15 % al azar), más
/// seguido cuanto más rápido y más espaciado si el cuerpo es grande.
/// </summary>
public partial class SwimStrokes
{
    /// <summary>Rapidez mínima para bracear (u/s): quieto en el agua no suena.</summary>
    public const double MinSpeed = 0.25;
    /// <summary>La primera brazada al empezar a nadar llega a los [firstAt] s.</summary>
    public const double FirstAt = 0.35;
    public readonly DartRandom _rng;
    public double _wait = FirstAt;

    public SwimStrokes(long seed = 3)
    {
        this._rng = new DartRandom(seed);
    }

    /// <summary>
    /// Segundos entre brazadas a [speed] u/s; [size] 0 el viajero, si no
    /// el tamaño del ave o la montura.
    /// </summary>
    public static double Interval(double speed, double size)
    {
        double @base = D.Clamp((double)(1.7 - 0.3 * speed), 0.95, 1.7);
        return @base * ((size > 0L) ? D.Clamp((double)System.Math.Sqrt(size), 1.0, 1.6) : 1.0);
    }

    /// <summary>El tono de la brazada: 1 el viajero; más grave cuanto más grande.</summary>
    public static double PitchFor(double size)
    {
        return (size > 0L) ? D.Clamp((double)(1L / D.Pow(size, 0.35)), 0.6, 1.0) : 1.0;
    }

    /// <summary>
    /// Avanza [dt]; la brazada si toca, si no null. [swimming]: en el agua
    /// (no buceando); [speed] en u/s.
    /// </summary>
    public SfxEvent Step(double dt, bool swimming, double speed, double size = 0.0, double pan = 0.5)
    {
        if ((!swimming) || speed < MinSpeed)
        {
            _wait = FirstAt;
            return null;
        }
        _wait -= dt;
        if (_wait > 0L)
        {
            return null;
        }
        _wait = Interval(speed, size) * (0.85 + 0.3 * _rng.NextDouble());
        // La fuerza depende de la rapidez, nunca del tamaño.
        return new SfxEvent(SfxKind.Swim, gain: 0.7 + 0.3 * D.Clamp((double)(speed / 3L), 0.0, 1.0), pitch: PitchFor(size), pan: pan);
    }
}
public static partial class WorldSoundsLib
{

    /// <summary>
    /// Cuánto se oye algo a [distance] u de la cámara (1 encima, ½ a
    /// [half] u).
    /// </summary>
    public static double HearAt(double distance, double half = 12.0)
    {
        double k = System.Math.Abs(distance) / half;
        return 1L / (1L + k * k);
    }

    /// <summary>
    /// El grito del ave cuando la llamas (§10.9.1): contesta a los 0,3 s;
    /// de lejos se oye apagado, pero se oye (viene de la niebla).
    /// </summary>
    public static SfxEvent BirdCall(double distance, double pan = 0.5)
    {
        return new SfxEvent(SfxKind.BirdCall, gain: System.Math.Max(0.35, WorldSoundsLib.HearAt(distance, half: 40.0)), pan: pan, bright: D.Clamp((double)(1L - (distance / 400L)), 0.3, 1.0), delay: 0.3 + System.Math.Min(1.2, distance / 340L));
    }

    /// <summary>
    /// Un chapuzón (§10.9.2). [entering]: entra al agua (si no, sale a la
    /// orilla); [down] la rapidez hacia abajo al entrar (u/s); [size] 1 el
    /// viajero, ~2 el ave. null si no suena.
    /// </summary>
    public static SfxEvent SplashOf(bool entering, double down, double distance, double size = 1.0, double pan = 0.5)
    {
        double s = D.Clamp((double)size, 0.3, 3.0);
        // Tamaño: caer de alto es 1; entrar nadando ~0,4; salir ~0,2.
        double big = entering ? D.Clamp((double)(0.3 + (System.Math.Abs(down) / 12L)), 0.3, 1.0) : 0.18;
        // Un cuerpo grande suena más grave, no más fuerte (§10.11).
        double gain = (entering ? 0.55 + 0.5 * big : 0.4) * WorldSoundsLib.HearAt(distance, half: 15.0);
        if (gain < 0.02)
        {
            return null;
        }
        return new SfxEvent(SfxKind.Splash, gain: gain, pan: pan, pitch: 1L / D.Pow(s, 0.25), bright: big);
    }

    /// <summary>
    /// El «plop» de un pez (§10.9.5): [size] 0,3 la sombra que sube, ~0,8
    /// el pez que sale, 1 el que cae. Se oye a la mitad a 12 u (los saltos
    /// que se ven van de 6 a 25 u) y nada a más de ~60 u; [pitch] lo varía cada vez. null si no suena.
    /// </summary>
    public static SfxEvent FishPlop(double size, double distance, double pan = 0.5, double pitch = 1.0)
    {
        double s = D.Clamp((double)size, 0.1, 1.0);
        double gain = (0.35 + 0.65 * s) * WorldSoundsLib.HearAt(distance, half: 12.0);
        // Las sombras que suben (chicas) solo cerca: lejos eran un goteo
        // constante (41 plops en 33 s), poco chill.
        if (gain < 0.04 || (s < 0.5 && gain < 0.2))
        {
            return null;
        }
        return new SfxEvent(SfxKind.FishPlop, gain: gain, pan: pan, pitch: pitch, bright: s);
    }

    /// <summary>
    /// De qué lado suena algo en [toSource] (dirección desde la cámara)
    /// con la cámara mirando a [look] y [up] arriba: 0 izquierda, 1 derecha.
    /// Todos son (x, y, z).
    /// </summary>
    public static double PanFor((double X, double Y, double Z) toSource, (double X, double Y, double Z) look, (double X, double Y, double Z) up)
    {
        // Derecha = mirada × arriba.
        double rx = look.Y * up.Z - look.Z * up.Y;
        double ry = look.Z * up.X - look.X * up.Z;
        double rz = look.X * up.Y - look.Y * up.X;
        double rl = System.Math.Sqrt(rx * rx + ry * ry + rz * rz);
        double sl = System.Math.Sqrt(toSource.X * toSource.X + toSource.Y * toSource.Y + toSource.Z * toSource.Z);
        if (rl < 1e-9 || sl < 1e-9)
        {
            return 0.5;
        }
        double side = (rx * toSource.X + ry * toSource.Y + rz * toSource.Z) / (rl * sl);
        return D.Clamp((double)(0.5 + 0.4 * side), 0.0, 1.0);
    }
}
