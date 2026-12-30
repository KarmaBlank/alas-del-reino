// Traducido de features/player/domain/hang_pose.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// Lo que cuelga del puño por el asa (el balde, `combate.md` §18.28):
/// siempre con la boca arriba y nivelado con el mundo, mire uno adonde
/// mire; al echar el agua se inclina hacia adelante. Dart puro.
/// </summary>
public static partial class HangPose
{
    /// <summary>Lo que cuelga del asa.</summary>
    public static readonly DartSet<string> Ids = DartSet<string>.Of(new string[] { LiquidItems.Balde, LiquidItems.BaldeAgua });
    /// <summary>Cuánto dura la inclinación al echar el agua (s).</summary>
    public const double PourTime = 0.9;
    /// <summary>
    /// La inclinación más grande (rad): la boca pasa un poco del frente,
    /// hacia abajo, y el agua sale.
    /// </summary>
    public const double PourAngle = 1.75;

    public static bool Hangs(string id)
    {
        return Ids.Contains(id);
    }

    /// <summary>
    /// La inclinación a [t] s de empezar a echar (t &lt; 0: nada): sube en
    /// 0,25 s, se queda y vuelve en los últimos 0,3 s.
    /// </summary>
    public static double Tilt(double t)
    {
        if (t < 0L || t >= PourTime)
        {
            return 0.0;
        }
        const double up = 0.25;
        const double down = 0.3;
        double k = (t < up) ? t / up : (t > PourTime - down) ? (PourTime - t) / down : 1.0;
        double s = D.Clamp((double)k, 0.0, 1.0);
        return PourAngle * s * s * (3L - 2L * s);
    }

    /// <summary>
    /// El giro de lo que cuelga (en los mismos ejes que [up], [grip] y
    /// [forward]): su +Y (de la boca al asa) hacia [up], su +X (el asa) lo
    /// más parecido a [grip] sin dejar de estar nivelado, y la boca
    /// inclinada [tiltAngle] hacia [forward].
    /// </summary>
    public static Quaternion Level(Vector3 up, Vector3 grip, Vector3 forward, double tiltAngle = 0.0)
    {
        var y = up.Normalized();
        var x = grip - (y * grip.Dot(y));
        if (x.Length2 < 1e-8)
        {
            x = forward.Cross(y);
        }
        if (x.Length2 < 1e-8)
        {
            x = Vector3.Create(1.0, 0.0, 0.0) - (y * y.X);
        }
        x.Normalize();
        var z = x.Cross(y);
        z.Normalize();
        var @base = Quaternion.FromRotation(Matrix3.Columns(x, y, z));
        @base.Normalize();
        if (tiltAngle == 0)
        {
            return @base;
        }
        // Hacia adelante, sobre el suelo: de arriba al frente.
        var f = forward - (y * forward.Dot(y));
        if (f.Length2 < 1e-8)
        {
            f = z.Clone();
        }
        f.Normalize();
        var axis = y.Cross(f);
        axis.Normalize();
        var o1_ = (Quaternion.AxisAngle(axis, tiltAngle) * @base);
        o1_.Normalize();
        return o1_;
    }

    /// <summary>Hacia dónde mira la boca (el +Y de la malla) con el giro [q].</summary>
    public static Vector3 Mouth(Quaternion q)
    {
        return q.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0));
    }

    /// <summary>El ángulo (rad) entre la boca y [up]: 0 nivelado.</summary>
    public static double Lean(Quaternion q, Vector3 up)
    {
        return System.Math.Acos(D.Clamp((double)Mouth(q).Dot(up.Normalized()), -1.0, 1.0));
    }
}
