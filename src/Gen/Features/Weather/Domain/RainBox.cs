// Traducido de features/weather/domain/rain_box.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// La caja de gotas que sigue a la cámara (`clima.md` §10.3). Las gotas
/// viven en una malla fija; aquí solo se lleva, en doble precisión, cuánto
/// se movió el aire, y se le dice al shader el corrimiento ya envuelto en
/// la caja. Así la gota queda quieta en el mundo (cae y la arrastra el
/// viento) aunque la cámara vuele a 40 u/s, sin perder precisión con
/// horas de juego.
/// </summary>
public partial class RainBox
{
    /// <summary>
    /// Rapidez de caída de la lluvia y de la nieve (u/s). El viajero mide
    /// ~0,36 u: una gota real (~9 m/s) caería ~1,8 u/s; un poco más rápida
    /// se lee mejor como lluvia.
    /// </summary>
    public const double RainFall = 3.2;
    /// <summary>
    /// Rapidez de caída de la lluvia y de la nieve (u/s). El viajero mide
    /// ~0,36 u: una gota real (~9 m/s) caería ~1,8 u/s; un poco más rápida
    /// se lee mejor como lluvia.
    /// </summary>
    public const double SnowFall = 0.35;
    /// <summary>Lado de la caja (u).</summary>
    public readonly double Size;
    /// <summary>Cuánto se movió el aire desde el inicio, envuelto en [size].</summary>
    public readonly Vector3OfVector3 _motion = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    /// <summary>Velocidad del aire con las gotas ahora (u/s, mundo).</summary>
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));

    public RainBox(double size = 7.0)
    {
        this.Size = size;
    }

    /// <summary>
    /// Avanza [dt] s: las gotas caen hacia el centro del planeta (abajo de
    /// [up]) a [fall] u/s y el viento [wind] las arrastra.
    /// </summary>
    public void Update(double dt, Vector3 up, Vector3 wind, double fall)
    {
        var o1_ = Velocity;
        o1_.SetFrom(up);
        o1_.Scale(-fall);
        o1_.Add(wind);
        var o2_ = _motion;
        o2_.X = _wrap(_motion.X + Velocity.X * dt);
        o2_.Y = _wrap(_motion.Y + Velocity.Y * dt);
        o2_.Z = _wrap(_motion.Z + Velocity.Z * dt);
    }

    /// <summary>
    /// El corrimiento para el shader con la cámara en [camera]: la gota de
    /// la caja `base` (0..[size]) se dibuja en
    /// `camera + mod(base - shift, size) - size / 2`.
    /// </summary>
    public Vector3 Shift(Vector3 camera)
    {
        return Vector3.Create(_wrap(camera.X - _motion.X), _wrap(camera.Y - _motion.Y), _wrap(camera.Z - _motion.Z));
    }

    /// <summary>
    /// Dónde se dibuja la gota [base] con la cámara en [camera] (lo mismo
    /// que hace el shader; para las pruebas).
    /// </summary>
    public Vector3 DropAt(Vector3 @base, Vector3 camera)
    {
        var s = Shift(camera);
        return Vector3.Create(camera.X + _wrap(@base.X - s.X) - (Size / 2L), camera.Y + _wrap(@base.Y - s.Y) - (Size / 2L), camera.Z + _wrap(@base.Z - s.Z) - (Size / 2L));
    }

    public double _wrap(double x)
    {
        return x - Size * System.Math.Floor((double)(x / Size));
    }

    /// <summary>
    /// El largo del trazo para una rapidez relativa a la cámara [speed]:
    /// con la cámara quieta, una raya corta; volando, rayas largas.
    /// </summary>
    public static double Streak(double speed)
    {
        return System.Math.Min(0.5, System.Math.Max(0.1, 0.035 * speed));
    }
}
