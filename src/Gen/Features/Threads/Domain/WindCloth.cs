// Traducido de features/threads/domain/wind_cloth.dart.
#nullable disable
namespace Worldloom.Features.Threads.Domain;


/// <summary>
/// La tela de luz del planeo (`santuarios_y_mazmorras.md` §3.1): un arco
/// de hilos cruzados sobre el viajero. Todo por fórmula: el arco es una
/// parábola, el aire la infla y una onda la recorre de adelante atrás.
/// Vive en el mundo, igual en 1.ª que en 3.ª persona.
/// </summary>
public partial class WindCloth
{
    /// <summary>
    /// Medio ancho, largo de adelante atrás, alto del arco (u) y a qué
    /// altura va sobre el centro del cuerpo.
    /// </summary>
    public const double Half = 0.42;
    /// <summary>
    /// Medio ancho, largo de adelante atrás, alto del arco (u) y a qué
    /// altura va sobre el centro del cuerpo.
    /// </summary>
    public const double Chord = 0.32;
    /// <summary>
    /// Medio ancho, largo de adelante atrás, alto del arco (u) y a qué
    /// altura va sobre el centro del cuerpo.
    /// </summary>
    public const double Arch = 0.12;
    /// <summary>
    /// Medio ancho, largo de adelante atrás, alto del arco (u) y a qué
    /// altura va sobre el centro del cuerpo.
    /// </summary>
    public const double Above = 0.32;
    /// <summary>
    /// Cuánto se adelanta el borde del frente (u): así asoma arriba de la
    /// vista en 1.ª persona.
    /// </summary>
    public const double Lead = 0.26;
    public const long Warps = 19;
    public const long Wefts = 8;
    public const long _chordSteps = 5;
    public const long _spanSteps = 16;
    /// <summary>Los hilos de adelante atrás y los de lado a lado.</summary>
    public readonly DartList<DartList<Vector3>> Warp = D.Build(new DartList<DartList<Vector3>>(), l1_ =>
    {
        for (long i = 0; i < Warps; i++)
        {
            l1_.Add(D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long j = 0; j <= _chordSteps; j++)
                {
                    l2_.Add(new Vector3(default(Vector3.CtorZero)));
                }
            }));
        }
    });
    public readonly DartList<DartList<Vector3>> Weft = D.Build(new DartList<DartList<Vector3>>(), l3_ =>
    {
        for (long i = 0; i < Wefts; i++)
        {
            l3_.Add(D.Build(new DartList<Vector3>(), l4_ =>
            {
                for (long j = 0; j <= _spanSteps; j++)
                {
                    l4_.Add(new Vector3(default(Vector3.CtorZero)));
                }
            }));
        }
    });
    /// <summary>Tramos de la urdimbre ya tejidos (los de atrás salen al final).</summary>
    public long WarpDrawn = _chordSteps;
    public Vector3 _at = new Vector3(default(Vector3.CtorZero));
    public Vector3 _r = new Vector3(default(Vector3.CtorZero));
    public Vector3 _u = new Vector3(default(Vector3.CtorZero));
    public Vector3 _f = new Vector3(default(Vector3.CtorZero));
    public double _open = 0.0;
    public double _time = 0.0;
    public double _speed = 0.0;
    public double _lift = 0.0;

    public static double _ease(double t)
    {
        return t * t * (3L - 2L * t);
    }

    public void Update(Vector3 at, Vector3 right, Vector3 up, Vector3 forward, double open, double time, double speed, double climb)
    {
        _at = at;
        _r = right;
        _u = up;
        _f = forward;
        _open = _ease(D.Clamp((double)open, 0.0, 1.0));
        _time = time;
        _speed = speed;
        _lift = D.Clamp((double)((-climb) * 0.012), -0.02, 0.05);
        WarpDrawn = System.Math.Max(1L, D.Ceil((_chordSteps * open)));
        for (long i = 0; i < Warps; i++)
        {
            double x = ((double)i / (Warps - 1)) * 2L - 1L;
            for (long j = 0; j <= _chordSteps; j++)
            {
                Point(x, (double)j / _chordSteps, Warp[i][j]);
            }
        }
        for (long i = 0; i < Wefts; i++)
        {
            for (long j = 0; j <= _spanSteps; j++)
            {
                Point(((double)j / _spanSteps) * 2L - 1L, (double)i / (Wefts - 1), Weft[i][j]);
            }
        }
    }

    /// <summary>
    /// El punto de la tela en [x] (−1 izquierda, 1 derecha) y [z] (0 el
    /// frente, 1 atrás).
    /// </summary>
    public Vector3 Point(double x, double z, Vector3 @out = null)
    {
        double k = _open;
        double bow = 1L - x * x;
        // Las puntas del frente se curvan hacia atrás.
        double ahead = Lead - 0.07 * x * x - Chord * z * k * (1L - 0.25 * x * x);
        double flap = (0.004 + 0.0011 * _speed) * z * System.Math.Sin(_time * 7L - z * 4.5 + x * 2.2);
        double high = Above + (Arch + _lift) * bow * k - 0.045 * z * z - 0.03 * (1L - k) + flap;
        double wide = Half * x * (0.25 + 0.75 * k);
        var o5_ = (@out ?? new Vector3(default(Vector3.CtorZero)));
        o5_.SetFrom(_at);
        o5_.AddScaled(_r, wide);
        o5_.AddScaled(_u, high);
        o5_.AddScaled(_f, ahead);
        return o5_;
    }

    /// <summary>Dónde se amarran los hilos de la mano del lado [side] (1 derecha).</summary>
    public DartList<Vector3> Ties(double side)
    {
        return DartList<Vector3>.Of(new Vector3[]
        {
            Point(side, 0.0),
            Point(side, 0.5),
            Point(side, 1.0),
            Point(side * 0.6, 0.0),
        });
    }
}
