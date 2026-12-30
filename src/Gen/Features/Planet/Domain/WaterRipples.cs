// Traducido de features/planet/domain/water_ripples.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>Un toque en el agua: anillos que nacen en [center] y se abren.</summary>
public partial class WaterRipple
{
    public readonly Vector3 Center;
    /// <summary>Cuándo nació (reloj del mundo).</summary>
    public readonly double Born;
    /// <summary>0..1: un dedo en el agua … un ave que cae en picada.</summary>
    public readonly double Strength;
    /// <summary>Si levanta gotas (entrar o salir del agua, rozarla volando rápido).</summary>
    public readonly bool Splash;

    public WaterRipple(Vector3 center, double born, double strength, bool splash)
    {
        this.Center = center;
        this.Born = born;
        this.Strength = strength;
        this.Splash = splash;
    }
}

/// <summary>
/// El agua que reacciona (`water.md` §11, `clima.md` §10.7): un puñado de
/// anillos de ondas analíticos, sin simular el fluido. Cualquiera llama a
/// [touch] donde toca el agua; el shader del mar dibuja los anillos (y sus
/// gotas) y [height] los suma a la superficie para que lo que flota se
/// meza. Una estela es una fila de toques: los anillos de un punto que
/// avanza más rápido que ellos arman solos la V.
///
/// Es local de cada PC (como los pasos o el polvo): no viaja por red; cada
/// uno toca el agua con lo que ve moverse (los demás jugadores incluidos).
/// </summary>
public partial class WaterRipples
{
    /// <summary>Cuántos anillos vivos a la vez (el shader espera exactamente estos).</summary>
    public const long Capacity = 24;
    /// <summary>Cuánto vive un anillo (s).</summary>
    public const double Life = 2.6;
    /// <summary>Rapidez con la que se abre el anillo (u/s).</summary>
    public const double Speed = 1.1;
    /// <summary>Largo de onda de los anillos (u).</summary>
    public const double Wavelength = 0.3;
    /// <summary>
    /// Altura de la onda con fuerza 1 al nacer (u): se nota al flotar, sin
    /// despegarse del dibujo (el shader solo tuerce la normal).
    /// </summary>
    public const double Amplitude = 0.05;
    public readonly DartList<WaterRipple> _ripples = new DartList<WaterRipple>();
    /// <summary>El reloj del mundo ahora (lo avanza el mar con [advance]).</summary>
    public double Now = 0.0;

    /// <summary>Los anillos vivos.</summary>
    public DartList<WaterRipple> Active
    {
        get => _ripples;
    }

    /// <summary>Avanza el reloj a [t] y olvida los anillos que ya se apagaron.</summary>
    public void Advance(double t)
    {
        Now = t;
        _ripples.RemoveWhere((WaterRipple r) => t - r.Born > Life || t < r.Born - 1L);
    }

    /// <summary>
    /// Toca el agua en [position] (un punto del mundo en la superficie) con
    /// fuerza [strength] (0..1). [splash] levanta gotas. Si ya se tocó casi
    /// en el mismo lugar hace un instante, no suma otro (se puede llamar en
    /// cada cuadro). Si no cabe, reemplaza al más apagado.
    /// </summary>
    public void Touch(Vector3 position, double strength, bool splash = false)
    {
        double s = D.Clamp((double)strength, 0.0, 1.0);
        if (s < 0.02)
        {
            return;
        }
        foreach (var r in _ripples)
        {
            if (Now - r.Born < 0.08 && (r.Center - position).Length2 < 0.3 * 0.3 && r.Strength >= s)
            {
                return;
            }
        }
        var ripple = new WaterRipple(position.Clone(), Now, s, splash);
        if (_ripples.Length < Capacity)
        {
            _ripples.Add(ripple);
            return;
        }
        long weakest = 0;
        double low = DartDouble.Infinity;
        for (long i = 0; i < _ripples.Length; i++)
        {
            double e = Energy(_ripples[i], Now);
            if (e < low)
            {
                low = e;
                weakest = i;
            }
        }
        if (low <= s)
        {
            _ripples[weakest] = ripple;
        }
    }

    /// <summary>Lo que le queda a un anillo (0..1) a su edad.</summary>
    public static double Energy(WaterRipple r, double t)
    {
        double k = D.Clamp((double)((t - r.Born) / Life), 0.0, 1.0);
        return r.Strength * (1L - k) * (1L - k);
    }

    /// <summary>
    /// Cuánto suben las ondas el agua en [p] al tiempo [t] (u). Es la misma
    /// forma que dibuja `water.fmat`.
    /// </summary>
    public double Height(Vector3 p, double t)
    {
        double h = 0.0;
        foreach (var r in _ripples)
        {
            double age = t - r.Born;
            if (age < 0L || age > Life)
            {
                continue;
            }
            double d = (p - r.Center).Length;
            double x = d - Speed * age;
            if (System.Math.Abs(x) > 0.6)
            {
                continue;
            }
            h += Amplitude * Energy(r, t) * System.Math.Exp(((-x) * x) / (0.35 * 0.35)) * System.Math.Cos((x * 2L * System.Math.PI) / Wavelength);
        }
        return h;
    }

    /// <summary>
    /// Lo que se pasa al shader: por anillo (x, y, z, edad) y su fuerza (+2
    /// si levanta gotas). Edad −1: vacío.
    /// </summary>
    public void Pack(double t, DartList<Vector4> rings, DartList<double> strengths)
    {
        for (long i = 0; i < Capacity; i++)
        {
            if (i < _ripples.Length)
            {
                var r = _ripples[i];
                rings[i].SetValues(r.Center.X, r.Center.Y, r.Center.Z, t - r.Born);
                strengths[i] = r.Strength + (r.Splash ? 2L : 0L);
            }
            else
            {
                rings[i].SetValues(0.0, 0.0, 0.0, -1.0);
                strengths[i] = 0.0;
            }
        }
    }
}

/// <summary>
/// Quién toca el agua al moverse (`water.md` §11.2): un ave que pasa
/// rozando, el viajero que nada, una montura que cruza un río. Decide
/// cuándo y con qué fuerza tocar [WaterRipples] para que salga una estela.
/// </summary>
public partial class WakeEmitter
{
    /// <summary>Hasta este alto sobre el agua el vuelo levanta rocío (u).</summary>
    public const double SprayHeight = 2.5;
    /// <summary>Cada cuánto se toca el agua al avanzar (u recorridas).</summary>
    public const double Spacing = 0.45;
    public readonly Vector3 _last = new Vector3(default(Vector3.CtorZero));
    public bool _has = false;
    public bool _wasIn = false;
    public double _travel = 0.0;
    public double _since = 0.0;
    /// <summary>
    /// El chapuzón del último [step] (para su sonido, `audio.md` §10.9.2):
    /// si entró o salió del agua y su rapidez hacia abajo (u/s); null si no
    /// hubo.
    /// </summary>
    public (double Down, bool Entering)? Splash;

    /// <summary>Olvida el estado (lejos del agua, teletransporte).</summary>
    public void Reset()
    {
        _has = false;
        _wasIn = false;
        _travel = 0.0;
    }

    /// <summary>
    /// Avanza [dt] s con el cuerpo en [position], a [height] u sobre la
    /// superficie del agua (negativo: debajo) y [inWater] si nada o flota.
    /// [size] escala la fuerza (1 el viajero, ~2 un ave grande o una
    /// montura). [surface] lleva un punto a la superficie del agua.
    /// </summary>
    public void Step(double dt, Vector3 position, double height, bool inWater, WaterRipples ripples, System.Func<Vector3, Vector3> surface, double size = 1.0)
    {
        Splash = null;
        if (!_has)
        {
            _last.SetFrom(position);
            _has = true;
            _wasIn = inWater;
            return;
        }
        double moved = (position - _last).Length;
        double speed = (dt > 0L) ? moved / dt : 0.0;
        // Hacia abajo (para el chapuzón): lo que se acercó al centro.
        double down = (dt > 0L) ? (_last.Length - position.Length) / dt : 0.0;
        _last.SetFrom(position);
        if (moved > 20L)
        {
            // Un salto (teletransporte): sin estela.
            Reset();
            return;
        }
        _since += dt;
        double s = D.Clamp((double)size, 0.3, 3.0);
        // Entrar y salir: chapuzón con gotas.
        if (inWater != _wasIn)
        {
            double hit = inWater ? 0.35 + System.Math.Min(0.65, System.Math.Abs(down) / 6L) : 0.3 + System.Math.Min(0.4, speed / 8L);
            ripples.Touch(surface(position), (hit * s) / 1.5, splash: true);
            Splash = (Down: down, Entering: inWater);
            _travel = 0.0;
            _since = 0.0;
        }
        _wasIn = inWater;
        bool low = (!inWater) && height >= 0L && height < SprayHeight;
        if ((!inWater) && (!low))
        {
            _travel = 0.0;
            return;
        }
        _travel += moved;
        // Quieto en el agua: una onda suave de vez en cuando (se mece).
        if (inWater && speed < 0.2)
        {
            if (_since > 1.4)
            {
                ripples.Touch(surface(position), 0.12 * s);
                _since = 0.0;
            }
            return;
        }
        // Más rápido, toques más separados (si no, los anillos no alcanzan).
        if (_travel < System.Math.Max(Spacing, speed * 0.18))
        {
            return;
        }
        _travel = 0.0;
        _since = 0.0;
        if (inWater)
        {
            // Nadar: la V de estela, más fuerte cuanto más rápido.
            ripples.Touch(surface(position), (0.15 + System.Math.Min(0.45, speed / 6L)) * s);
        }
        else
        {
            // Volando bajo: rocío bajo el cuerpo, más cerca y rápido = más.
            double near = 1L - (height / SprayHeight);
            double f = near * System.Math.Min(1.0, speed / 14L) * s;
            ripples.Touch(surface(position), 0.08 + 0.7 * f, splash: f > 0.35);
        }
    }
}
