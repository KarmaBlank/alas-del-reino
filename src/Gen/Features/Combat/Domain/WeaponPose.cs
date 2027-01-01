// Traducido de features/combat/domain/weapon_pose.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// La pose de la mano del arma (`combate.md` §4.6), en el espacio de la
/// cámara de `HandSway` (x derecha, y arriba, z adelante; u y radianes).
/// Giro positivo lleva la punta a la izquierda, cabeceo positivo la baja
/// y alabeo positivo la inclina a la izquierda (`HandView.weapon`).
/// Sale de la fase y el progreso del golpe con curvas suaves: nada de
/// animaciones grabadas. La usan la vista de mano en 1.ª persona y el
/// brazo del viajero en 3.ª.
/// </summary>
public partial class WeaponPose
{
    public static readonly WeaponPose Rest = new WeaponPose();
    /// <summary>Cuánto se estira el brazo a mitad de un tajo.</summary>
    public const double SlashReach = 0.26;
    public static readonly WeaponPose _block = new WeaponPose(x: -0.04, y: 0.06, z: 0.02, roll: 1.25);
    /// <summary>Cuánto dura el tirón del arco al soltar (s).</summary>
    public const double BowReleaseTime = 0.25;
    public readonly double X;
    public readonly double Y;
    public readonly double Z;
    public readonly double Yaw;
    public readonly double Pitch;
    public readonly double Roll;
    /// <summary>
    /// Cuánto se tiende el arma (0 guardia, punta arriba; 1 golpe, mango
    /// adelante): sube en la preparación, es 1 en el golpe y vuelve con el
    /// resorte.
    /// </summary>
    public readonly double Extend;
    /// <summary>
    /// La mano izquierda (§17): cuánto sube el escudo, la tensión del arco
    /// o la carga del hechizo (0–1).
    /// </summary>
    public readonly double Off;

    public WeaponPose(double x = 0.0, double y = 0.0, double z = 0.0, double yaw = 0.0, double pitch = 0.0, double roll = 0.0, double extend = 0.0, double off = 0.0)
    {
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Yaw = yaw;
        this.Pitch = pitch;
        this.Roll = roll;
        this.Extend = extend;
        this.Off = off;
    }

    /// <summary>Esta pose con [off] y el barrido ×[sweep] (el mandoble, §17.2).</summary>
    public WeaponPose WithOff(double off, double sweep = 1.0)
    {
        return new WeaponPose(x: X * sweep, y: Y, z: Z, yaw: Yaw * sweep, pitch: Pitch, roll: Roll, extend: Extend, off: off);
    }

    /// <summary>
    /// Esta pose desplazada (el rebote del arma y el desacomodo al recibir,
    /// §4.6.1).
    /// </summary>
    public WeaponPose Nudged(double dy = 0.0, double dz = 0.0, double dPitch = 0.0)
    {
        return ((dy == 0) && (dz == 0) && (dPitch == 0)) ? this : new WeaponPose(x: X, y: Y + dy, z: Z + dz, yaw: Yaw, pitch: Pitch + dPitch, roll: Roll, extend: Extend, off: Off);
    }

    public WeaponPose Lerp(WeaponPose o, double k)
    {
        return new WeaponPose(x: X + (o.X - X) * k, y: Y + (o.Y - Y) * k, z: Z + (o.Z - Z) * k, yaw: Yaw + (o.Yaw - Yaw) * k, pitch: Pitch + (o.Pitch - Pitch) * k, roll: Roll + (o.Roll - Roll) * k, extend: Extend + (o.Extend - Extend) * k, off: Off + (o.Off - Off) * k);
    }

    public static double _smooth(double t)
    {
        double k = D.Clamp((double)t, 0.0, 1.0);
        return k * k * (3L - 2L * k);
    }

    /// <summary>
    /// El barrido (§18.8): curva pareja (suavizado cúbico) con un leve
    /// adelanto, así el arco se ve cruzar en vez de saltar en un cuadro.
    /// </summary>
    public static double _sweep(double t)
    {
        double k = D.Clamp((double)t, 0.0, 1.0);
        return k * k * (3L - 2L * k) + 0.06 * System.Math.Sin(k * System.Math.PI);
    }

    /// <summary>Resorte amortiguado de vuelta a reposo (1 → 0).</summary>
    public static double _spring(double t)
    {
        double k = D.Clamp((double)t, 0.0, 1.0);
        return System.Math.Exp((-5L) * k) * System.Math.Cos(6L * k);
    }

    /// <summary>Dónde empieza (preparado) y termina (barrido) cada golpe.</summary>
    public static (WeaponPose, WeaponPose) _arc(SwingKind k, bool nimble = false)
    {
        // La hoja liviana (`forja_y_hechizos.md` §2.5): de abajo hacia arriba,
        // revés y corte de arriba.
        if (nimble && k == SwingKind.Light1) return (new WeaponPose(x: 0.02, y: -0.03, z: -0.05, yaw: -0.3, pitch: 0.42, roll: 0.5, extend: 0.6), new WeaponPose(x: -0.12, y: 0.08, z: -0.04, yaw: 0.55, pitch: -0.55, roll: 0.75, extend: 0.4));
        if (nimble && k == SwingKind.Light2) return (new WeaponPose(x: -0.2, y: 0.03, z: -0.05, yaw: 0.7, pitch: -0.1, roll: -0.7, extend: 0.5), new WeaponPose(x: 0.06, y: 0.02, z: -0.03, yaw: -0.5, pitch: 0.02, roll: -0.85, extend: 0.5));
        if (nimble && k == SwingKind.Light3) return (new WeaponPose(x: -0.05, y: 0.12, z: -0.05, yaw: 0.05, pitch: -0.95, extend: 0.3), new WeaponPose(x: -0.07, y: -0.02, z: 0.02, yaw: 0.1, pitch: 0.42, extend: 0.75));
        return (((WeaponPose, WeaponPose))(k switch
        {
            var c1_ when c1_ == SwingKind.Light1 => (new WeaponPose(x: -0.01, y: 0.09, z: -0.05, yaw: -0.14, pitch: -0.51, roll: -0.02, extend: 0.45), new WeaponPose(x: -0.13, y: 0.04, z: -0.06, yaw: 0.83, pitch: 0.05, roll: 0.8, extend: 0.36)),
            var c2_ when c2_ == SwingKind.Light2 => (new WeaponPose(x: -0.23, y: 0.06, z: -0.03, yaw: -0.05, pitch: -0.7, roll: 0.21, extend: 0.39), new WeaponPose(x: 0.05, y: 0.01, z: -0.01, yaw: 0.11, pitch: -0.62, roll: 0.98, extend: 0.2)),
            var c3_ when c3_ == SwingKind.Light3 => (new WeaponPose(x: 0.02, y: 0.02, z: -0.09, pitch: -0.12, extend: 1.0), new WeaponPose(x: -0.05, y: 0.01, z: 0.17, pitch: 0.06, extend: 1.0)),
            var c4_ when c4_ == SwingKind.Heavy => (new WeaponPose(x: -0.04, y: 0.11, z: -0.06, yaw: -0.55, pitch: -0.88, roll: 0.52, extend: 0.35), new WeaponPose(x: -0.09, y: 0.04, z: -0.06, yaw: 0.41, pitch: 0.02, roll: 0.9, extend: 0.01)),
        }));
    }

    /// <summary>
    /// El golpe [k] a [p] (0–1) de su pasada (la fase activa), para las
    /// fotos (`combate.md` §18.23).
    /// </summary>
    public static WeaponPose SwingFrame(SwingKind k, double p, bool nimble = false)
    {
        return _active(k, p, nimble);
    }

    /// <summary>
    /// La pasada [p] (0–1) del golpe [k]. Los tajos (§18.24) barren todo
    /// junto con la curva; la estocada se tiende en el primer tercio.
    /// </summary>
    public static WeaponPose _active(SwingKind k, double p, bool nimble = false)
    {
        var (from, to) = _arc(k, nimble);
        var pose = from.Lerp(to, _sweep(p));
        // El brazo se estira a mitad del tajo (`golpes_reales.md` §3.2): sin
        // esto la hoja que se ve no pasaba de 0,34 u del ojo y no llegaba a
        // ningún cuerpo.
        if (nimble || k != SwingKind.Light3)
        {
            return pose.Nudged(dz: SlashReach * System.Math.Sin(System.Math.PI * D.Clamp((double)p, 0.0, 1.0)));
        }
        double e = _smooth(p * 3L);
        return new WeaponPose(x: pose.X, y: pose.Y, z: pose.Z, yaw: pose.Yaw, pitch: pose.Pitch, roll: pose.Roll, extend: from.Extend + (to.Extend - from.Extend) * e);
    }

    /// <summary>
    /// La pose de [m] ahora. [time]: reloj para el temblor de la carga.
    /// [blockKick] 0–1: el empujón de un golpe bloqueado (se apaga solo).
    /// </summary>
    public static WeaponPose Of(Melee m, double time = 0.0, double blockKick = 0.0)
    {
        double p = m.Progress;
        switch (m.Phase)
        {
            case var c5_ when c5_ == MeleePhase.Idle:
            case var c6_ when c6_ == MeleePhase.Staggered:
                double s = (m.Phase == MeleePhase.Staggered) ? 0.4 : 0.0;
                return new WeaponPose(y: (-0.03) * s, z: (-0.04) * s, pitch: 0.3 * s);
            case var c7_ when c7_ == MeleePhase.Windup:
                var (from, _) = _arc(m.Swing, m.Weapon.Nimble);
                return Rest.Lerp(from, _smooth(p));
            case var c8_ when c8_ == MeleePhase.Active:
                return _active(m.Swing, p, m.Weapon.Nimble);
            case var c9_ when c9_ == MeleePhase.Recover:
                var (_, to) = _arc(m.Swing, m.Weapon.Nimble);
                return Rest.Lerp(to, _spring(p));
            case var c10_ when c10_ == MeleePhase.Charging:
                var (from2, _) = _arc(SwingKind.Heavy);
                double c = m.ChargeNow;
                double shake = 0.004 * c * System.Math.Sin(time * 70L);
                var pose = Rest.Lerp(from2, _smooth(0.4 + 0.6 * c));
                return new WeaponPose(x: pose.X + shake, y: pose.Y + shake * 0.7, z: pose.Z, yaw: pose.Yaw, pitch: pose.Pitch, roll: pose.Roll, extend: pose.Extend);
            case var c11_ when c11_ == MeleePhase.Blocking:
                var up = Rest.Lerp(_block, _smooth(m.T / 0.08));
                return new WeaponPose(x: up.X, y: up.Y, z: up.Z - 0.04 * blockKick, yaw: up.Yaw, pitch: up.Pitch - 0.2 * blockKick, roll: up.Roll);
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// El arco: con la tensión (0–1) la mano va al centro, sube y se aleja
    /// hacia atrás; [release] (1 → 0 en [bowReleaseTime] tras soltar) es el
    /// tirón hacia adelante del tiro. Con el arco, [extend] lleva [release]
    /// tal cual: la vista arma con él el seguimiento de la mano al soltar
    /// (`combate.md` §18.17; en [z] llegaba ×0,05 y no se veía).
    /// </summary>
    public static WeaponPose Bow(double draw, double release = 0.0)
    {
        return new WeaponPose(x: (-0.05) * draw, y: 0.02 * draw, z: (-0.08) * draw + 0.05 * release, pitch: (-0.25) * release, roll: 0.15 * draw, extend: release, off: draw);
    }
}
