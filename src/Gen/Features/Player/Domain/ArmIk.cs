// Traducido de features/player/domain/arm_ik.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// Un brazo resuelto: el giro del hombro (en el espacio del tronco) y el
/// del codo (en el del hombro). Con ellos, la mano llega al blanco.
/// </summary>
public partial class ArmSolve
{
    public readonly Quaternion Shoulder;
    public readonly Quaternion Elbow;
    /// <summary>
    /// Dónde queda la mano (espacio del tronco) y el giro del antebrazo en
    /// el tronco (hombro × codo).
    /// </summary>
    public readonly Vector3 Hand;
    public readonly Quaternion Forearm;

    public ArmSolve(Quaternion shoulder, Quaternion elbow, Vector3 hand, Quaternion forearm)
    {
        this.Shoulder = shoulder;
        this.Elbow = elbow;
        this.Hand = hand;
        this.Forearm = forearm;
    }
}

/// <summary>
/// IK de dos huesos para los brazos del viajero (`combate.md` §17.9),
/// Dart puro. Convención del modelo (`TravelerModel`): +Z adelante, +Y
/// arriba, +X a la izquierda; el brazo cuelga a lo largo de −Y y el codo
/// dobla el antebrazo hacia +Z al girar −θ en X.
/// </summary>
public static partial class ArmIk
{
    /// <summary>Largo del brazo y del antebrazo hasta la mano (unidades del modelo).</summary>
    public const double Upper = 0.044;
    /// <summary>Largo del brazo y del antebrazo hasta la mano (unidades del modelo).</summary>
    public const double Lower = 0.044;

    /// <summary>
    /// Lleva la mano del hombro en [shoulder] a [target]. El codo sale
    /// hacia [pole] (abajo y afuera, para que no cruce el pecho). Si no
    /// llega, el brazo queda estirado hacia el blanco.
    /// </summary>
    public static ArmSolve Solve(Vector3 shoulder, Vector3 target, Vector3 pole)
    {
        var to = target - shoulder;
        double d = to.Length;
        Vector3 t = (d > 1e-6) ? to / d : Vector3.Create(0.0, -1.0, 0.0);
        d = D.Clamp((double)d, 0.012, Upper + Lower - 1e-4);
        // El codo hacia el polo, perpendicular al blanco.
        var n = pole - (t * pole.Dot(t));
        if (n.Length2 < 1e-10)
        {
            n = Vector3.Create(0.0, -1.0, 0.0) - (t * (-t.Y));
            if (n.Length2 < 1e-10)
            {
                n = Vector3.Create(0.0, 0.0, -1.0) - (t * (-t.Z));
            }
        }
        n.Normalize();
        double cosA = D.Clamp((double)((Upper * Upper + d * d - Lower * Lower) / (2L * Upper * d)), -1.0, 1.0);
        double a = System.Math.Acos(cosA);
        var u = (t * System.Math.Cos(a)) + (n * System.Math.Sin(a));
        var elbowAt = shoulder + (u * Upper);
        var hand = shoulder + (t * d);
        var f = (hand - elbowAt);
        f.Normalize();
        double cosE = D.Clamp((double)u.Dot(f), -1.0, 1.0);
        double bend = System.Math.Acos(cosE);
        // Ejes del hombro en el tronco: −Y por el brazo, +Z hacia donde dobla.
        var y = -u;
        var z = f - (u * f.Dot(u));
        if (z.Length2 < 1e-10)
        {
            z = -n;
        }
        z.Normalize();
        var x = y.Cross(z);
        x.Normalize();
        var sq = FromAxes(x, y, z);
        var eq = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -bend);
        return new ArmSolve(sq, eq, hand, sq * eq);
    }

    /// <summary>
    /// El giro cuyos ejes locales X, Y, Z quedan en [x], [y], [z]
    /// (ortonormales).
    /// </summary>
    public static Quaternion FromAxes(Vector3 x, Vector3 y, Vector3 z)
    {
        return Quaternion.FromRotation(Matrix3.Columns(x, y, z));
    }

    /// <summary>
    /// El giro de un objeto en la mano (en el espacio del antebrazo) para
    /// que su −Y vaya por [along] y su +X hacia [wide] (espacio del
    /// tronco). Así se apunta la hoja, el arco o el escudo.
    /// </summary>
    public static Quaternion Item(Quaternion forearm, Vector3 along, Vector3 wide)
    {
        var y = -along.Normalized();
        var x = wide - (y * wide.Dot(y));
        if (x.Length2 < 1e-10)
        {
            x = Vector3.Create(1.0, 0.0, 0.0) - (y * y.X);
            if (x.Length2 < 1e-10)
            {
                x = Vector3.Create(0.0, 0.0, 1.0) - (y * y.Z);
            }
        }
        x.Normalize();
        var z = x.Cross(y);
        z.Normalize();
        return forearm.Conjugated() * FromAxes(x, y, z);
    }
}
