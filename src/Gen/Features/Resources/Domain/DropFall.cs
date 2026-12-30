// Traducido de features/resources/domain/drop_fall.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Un objeto suelto que **cae** (`recursos.md` §6.1, pedido del dueño
/// 2026-12-09: «el loot… queda flotando: siempre debe caer, con
/// físicas»). Sale con un impulso, cae con la gravedad del planeta, rebota
/// en el suelo (terreno, agua, el lomo de un titán o una obra: lo que diga
/// [step]), roza, rueda un poco y se apoya. Paso fijo, Dart puro; cada PC
/// lo simula para dibujarlo (la posición del objeto sigue siendo la que
/// manda el anfitrión, a la que este termina pegado).
/// </summary>
public partial class DropFall
{
    public const double Gravity = 7.0;
    /// <summary>Radio para tocar el suelo (los objetos sueltos miden ~0,05 u).</summary>
    public const double Radius = 0.03;
    public const double Restitution = 0.35;
    public const double Friction = 0.55;
    /// <summary>Quieto por debajo de esto (u/s) durante [_sleepAfter] s: se duerme.</summary>
    public const double _sleepSpeed = 0.06;
    /// <summary>Quieto por debajo de esto (u/s) durante [_sleepAfter] s: se duerme.</summary>
    public const double _sleepAfter = 0.25;
    public Vector3 Position;
    public Vector3 Velocity;
    /// <summary>Giro en el aire (rad/s).</summary>
    public double Spin;
    /// <summary>Vueltas que dio (rad): el objeto gira en el aire y se queda quieto.</summary>
    public double Angle = 0.0;
    public bool Asleep = false;
    public double _still = 0.0;
    /// <summary>Tocó el suelo en este paso con fuerza (para un poco de polvo).</summary>
    public bool BouncedNow = false;

    public DropFall(Vector3 position, Vector3 velocity, double spin = 0.0)
    {
        this.Position = position;
        this.Velocity = velocity;
        this.Spin = spin;
    }

    /// <summary>
    /// Uno que se acaba de soltar en [at]: hacia afuera de un lado al azar
    /// (según [seed], el mismo en todas las PCs) y hacia arriba.
    /// </summary>
    public static DropFall Thrown(Vector3 at, long seed)
    {
        var up = at.Normalized();
        var rng = new DartRandom(seed);
        double a = rng.NextDouble() * 2L * System.Math.PI;
        var t1 = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        t1.Normalize();
        var t2 = up.Cross(t1);
        var side = ((t1 * System.Math.Cos(a)) + (t2 * System.Math.Sin(a))) * (0.5 + 0.5 * rng.NextDouble());
        return new DropFall(at + (up * 0.05), side + (up * (1.1 + 0.5 * rng.NextDouble())), spin: (rng.NextDouble() - 0.5) * 14L);
    }

    /// <summary>Uno que ya estaba (al cargar o al llegar de lejos): solo cae.</summary>
    public static DropFall Resting(Vector3 at)
    {
        return new DropFall(at.Clone(), new Vector3(default(Vector3.CtorZero)));
    }

    /// <summary>Un paso de [dt] con el suelo a [floor] (radio en una dirección).</summary>
    public void Step(double dt, System.Func<Vector3, double> floor)
    {
        BouncedNow = false;
        if (Asleep)
        {
            return;
        }
        var up = Position.Normalized();
        Velocity.AddScaled(up, (-Gravity) * dt);
        Position.AddScaled(Velocity, dt);
        Angle += Spin * dt;
        var dir = Position.Normalized();
        double ground = floor(dir) + Radius;
        double len = Position.Length;
        bool touching = false;
        if (len <= ground)
        {
            touching = true;
            Position.SetFrom(dir * ground);
            double vn = Velocity.Dot(dir);
            if (vn < 0L)
            {
                var tangent = Velocity - (dir * vn);
                // Rebota lo de abajo; lo de lado roza.
                Velocity = (tangent * (1L - Friction)) - (dir * (vn * Restitution));
                if ((-vn) > 0.6)
                {
                    BouncedNow = true;
                }
                Spin *= 0.5;
                // Un rebote chico ya no despega: se queda apoyado.
                if ((-vn) * Restitution < 0.25)
                {
                    Velocity = tangent * (1L - Friction);
                }
            }
            // Roce mientras se arrastra (en pendiente igual se va quedando).
            double k = System.Math.Exp((-6L) * dt);
            Velocity.Scale(k);
            Spin *= k;
        }
        if (touching && Velocity.Length < _sleepSpeed)
        {
            _still += dt;
            if (_still >= _sleepAfter)
            {
                Asleep = true;
                Velocity.SetZero();
                Spin = 0.0;
            }
        }
        else
        {
            _still = 0.0;
        }
    }
}
