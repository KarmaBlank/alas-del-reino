// Traducido de features/wildlife/domain/ambient_rig.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Las piezas y la animación de la fauna de ambiente (`pesca_y_cocina.md`
/// §13.5): gorrión, pato y mariposa. Mismo marco que [AnimalRig]: x
/// derecha, y arriba, z adelante, en u. Las piezas de detalle (patas,
/// pico) van al final para poder no dibujarlas lejos.
/// </summary>
public static partial class AmbientRig
{
    public const long SparrowParts = 9;
    public const long SparrowDetail = 3;
    public const long DuckParts = 9;
    public const long DuckDetail = 1;
    public const long ButterflyParts = 5;

    public static void _set(PartPose o, double x, double y, double z, double sx, double sy, double sz, double yaw = 0.0, double pitch = 0.0, double roll = 0.0, long slot = 0)
    {
        var o1_ = o;
        o1_.X = x;
        o1_.Y = y;
        o1_.Z = z;
        o1_.Yaw = yaw;
        o1_.Pitch = pitch;
        o1_.Roll = roll;
        o1_.Sx = sx;
        o1_.Sy = sy;
        o1_.Sz = sz;
        o1_.Slot = slot;
    }

    /// <summary>
    /// Un ala: pivote en el hombro ([side] +1 derecha, −1 izquierda), gira
    /// en Z [angle] (+ sube la punta) y se pliega hacia atrás con [fold]
    /// (0 abierta, 1 pegada al cuerpo).
    /// </summary>
    public static void _wing(PartPose o, double len, double side, double px, double py, double pz, double span, double angle, double fold, double rx, double ry, double rz, long slot = 0)
    {
        double a = angle * side;
        double reach = span * (1L - 0.85 * fold);
        double c = System.Math.Cos(a);
        double s = System.Math.Sin(a);
        // Plegada: corre hacia atrás a lo largo del cuerpo.
        double yaw = (-side) * fold * 1.25;
        double ox = reach * c * side;
        double oy = reach * s * side;
        _set(o, (px * side + ox) * len, (py + oy) * len, (pz - fold * 0.12) * len, yaw: yaw, roll: a, sx: rx * len * (1L - 0.3 * fold), sy: ry * len, sz: rz * len, slot: slot);
    }

    /// <summary>
    /// Gorrión: [wing] valor del resorte del ala (0–1, con rebote), [flyK]
    /// 0 posado – 1 en el aire, [peck] picoteo (0–1), [hop] salto (0–1,
    /// −1 quieto), [t] reloj. Colores: 0 lomo, 1 pecho, 2 pico y patas,
    /// 3 cabeza.
    /// </summary>
    public static void SparrowPose(double len, double wing, double flyK, double peck, double hop, double t, DartList<PartPose> @out)
    {
        double breath = 1L + 0.03 * System.Math.Sin(t * 6L);
        // Al saltar se agacha antes y estira al caer.
        double squash = (hop >= 0L) ? 1L - 0.12 * System.Math.Sin(hop * System.Math.PI * 2L) : 1.0;
        double look = (1L - flyK) * 0.6 * System.Math.Sin(t * 1.3) * ((System.Math.Sin(t * 0.47) > 0L) ? 1L : 0L);
        _set(@out[0], 0.0, 0.28 * len * squash, 0.0, pitch: (-0.15) * (1L - flyK), sx: 0.18 * len * breath, sy: 0.17 * len * breath * squash, sz: 0.3 * len);
        _set(@out[1], 0.0, 0.24 * len * squash, 0.04 * len, sx: 0.14 * len * breath, sy: 0.13 * len, sz: 0.22 * len, slot: 1L);
        // Cabeza: pivote en el cuello; picotea y mira a los lados.
        double hp = peck * 1.1 - flyK * 0.25;
        double hc = System.Math.Cos(hp);
        double hs = System.Math.Sin(hp);
        double cy = System.Math.Cos(look);
        double sy = System.Math.Sin(look);
        double hx(double ox, double oz)
        {
            return ox * cy + oz * sy;
        }
        double hz(double ox, double oz)
        {
            return (-ox) * sy + oz * cy;
        }
        // Desplazamientos de la cabeza y el pico desde el cuello.
        double headY = 0.04 * hc - 0.08 * hs;
        double headZ = 0.04 * hs + 0.08 * hc;
        double beakY = 0.02 * hc - 0.22 * hs;
        double beakZ = 0.02 * hs + 0.22 * hc;
        const double ny = 0.38;
        const double nz = 0.18;
        _set(@out[2], hx(0.0, headZ) * len, (ny * squash + headY) * len, (nz + hz(0.0, headZ)) * len, yaw: look, pitch: hp, sx: 0.13 * len, sy: 0.13 * len, sz: 0.14 * len, slot: 3L);
        // Cola: se mueve sola y se abre al frenar.
        double tp = (-0.35) + 0.15 * System.Math.Sin(t * 2.3) - flyK * 0.25;
        _set(@out[3], 0.0, (0.3 + 0.15 * System.Math.Sin(-tp)) * len, ((-0.25) - 0.15 * System.Math.Cos(tp)) * len, pitch: tp, sx: 0.07 * len * (1L + flyK * 0.6), sy: 0.02 * len, sz: 0.18 * len);
        double angle = (wing - 0.55) * 1.9;
        double fold = 1L - flyK;
        double wa = angle * flyK + (-1.2) * fold;
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? 1.0 : -1.0;
            _wing(@out[4 + i], len, side, 0.1, 0.34, 0.02, 0.2, wa, fold, rx: 0.22, ry: 0.025, rz: 0.13);
        }
        // Detalle: pico y patas (recogidas al volar).
        _set(@out[6], hx(0.0, beakZ) * len, (ny * squash + beakY) * len, (nz + hz(0.0, beakZ)) * len, yaw: look, pitch: hp, sx: 0.03 * len, sy: 0.03 * len, sz: 0.07 * len, slot: 2L);
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? 1.0 : -1.0;
            double tuck = flyK;
            _set(@out[7 + i], side * 0.05 * len, (0.14 * squash - 0.07 * (1L - 0.5 * tuck)) * len, (-0.03) * tuck * len, pitch: 1.2 * tuck, sx: 0.015 * len, sy: 0.08 * len * (1L - 0.4 * tuck), sz: 0.015 * len, slot: 2L);
        }
    }

    /// <summary>
    /// Pato sobre el agua (origen en la línea del agua): [wing] resorte del
    /// ala, [flyK] 0 nadando – 1 volando, [sleepK] cabeza bajo el ala,
    /// [paddle] fase del paleo, [t] reloj. Colores: 0 cuerpo, 1 pecho,
    /// 2 cabeza y cuello, 3 pico.
    /// </summary>
    public static void DuckPose(double len, double wing, double flyK, double sleepK, double paddle, double t, DartList<PartPose> @out)
    {
        double breath = 1L + 0.02 * System.Math.Sin(t * ((sleepK > 0.5) ? 1.5 : 2.5));
        double sway = System.Math.Sin(paddle) * 0.04 * (1L - flyK);
        _set(@out[0], 0.0, 0.12 * len, 0.0, roll: sway, sx: 0.2 * len * breath, sy: 0.15 * len * breath, sz: 0.36 * len);
        _set(@out[1], 0.0, 0.14 * len, 0.2 * len, sx: 0.15 * len, sy: 0.14 * len, sz: 0.15 * len, slot: 1L);
        // Cola arriba, que se menea.
        double wag = System.Math.Sin(t * 3.1) * 0.25 * ((System.Math.Sin(t * 0.37) > 0.6) ? 1L : 0L) * (1L - sleepK);
        _set(@out[2], 0.0, 0.18 * len, (-0.36) * len, yaw: wag, pitch: -0.35, sx: 0.08 * len, sy: 0.035 * len, sz: 0.12 * len);
        // Cuello y cabeza: cabecean al nadar, miran alrededor, y al dormir la
        // cabeza se va atrás, sobre el lomo, bajo el ala.
        double nod = System.Math.Sin(paddle * 0.5) * 0.08 * (1L - flyK) * (1L - sleepK);
        double look = 0.5 * System.Math.Sin(t * 0.6 + 1.3) * (1L - sleepK) * (1L - flyK) + sleepK * 2.6;
        double stretch = flyK * 0.6;
        // volando, cuello estirado adelante
        double hp = nod + stretch + sleepK * 0.5;
        double cy = System.Math.Cos(look);
        double sy = System.Math.Sin(look);
        double hc = System.Math.Cos(hp);
        double hs = System.Math.Sin(hp);
        const double px = 0.0;
        const double py = 0.2;
        const double pz = 0.25;
        void neckPart(PartPose o, double oy, double oz, double rx, double ry, double rz, long slot)
        {
            double y = oy * hc - oz * hs;
            double z = oy * hs + oz * hc;
            double scaleY = 1L - 0.45 * sleepK;
            var o2_ = o;
            o2_.X = (px + z * sy) * len;
            o2_.Y = (py + y * scaleY - sleepK * 0.03) * len;
            o2_.Z = (pz + z * cy - sleepK * 0.12) * len;
            o2_.Yaw = look;
            o2_.Pitch = hp;
            o2_.Roll = 0.0;
            o2_.Sx = rx * len;
            o2_.Sy = ry * len;
            o2_.Sz = rz * len;
            o2_.Slot = slot;
        }
        neckPart(@out[3], 0.1, 0.02, 0.06, 0.12, 0.06, 2L);
        neckPart(@out[4], 0.24, 0.06, 0.09, 0.085, 0.11, 2L);
        double angle = (wing - 0.55) * 1.8;
        double fold = 1L - flyK;
        double wa = angle * flyK + 0.25 * fold;
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? 1.0 : -1.0;
            // Dormido, un ala se abre un poco para tapar la cabeza.
            double cover = sleepK * ((side > 0L) ? (double)(0.15) : (double)(0L));
            _wing(@out[5 + i], len, side, 0.12, 0.2 + cover, 0.0, 0.24, wa, fold, rx: 0.26, ry: 0.025, rz: 0.15);
        }
        // Patas: solo se ven al volar, recogidas atrás.
        _set(@out[7], 0.0, (0.06 - 0.2 * (1L - flyK)) * len, (-0.15) * len, pitch: 1.3, sx: 0.05 * len * flyK, sy: 0.1 * len * flyK, sz: 0.02 * len * flyK, slot: 3L);
        // Detalle: el pico.
        neckPart(@out[8], 0.22, 0.2, 0.05, 0.02, 0.08, 3L);
    }

    /// <summary>
    /// Mariposa: [flap] fase del aleteo, [resting] posada (abre y cierra
    /// despacio). Colores: 0 alas, 1 cuerpo.
    /// </summary>
    public static void ButterflyPose(double len, double flap, bool resting, DartList<PartPose> @out)
    {
        double a = resting ? 0.75 + 0.65 * System.Math.Sin(flap * 2L * System.Math.PI) : 0.3 + 1.1 * System.Math.Sin(flap * 2L * System.Math.PI);
        // Al batir, el cuerpo sube cuando bajan las alas.
        double lift = resting ? 0.0 : (-System.Math.Sin(flap * 2L * System.Math.PI)) * 0.08;
        _set(@out[0], 0.0, lift * len, 0.0, sx: 0.03 * len, sy: 0.03 * len, sz: 0.25 * len, slot: 1L);
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? 1.0 : -1.0;
            double r = a * side;
            double c = System.Math.Cos(r);
            double s = System.Math.Sin(r);
            // Ala de delante (grande) y de atrás (chica), del mismo color.
            for (long k = 0; k < 2; k++)
            {
                double reach = (k == 0) ? 0.24 : 0.17;
                _set(@out[1 + i * 2 + k], reach * c * side * len, (lift + reach * s * side) * len, ((k == 0) ? 0.06 : -0.12) * len, roll: r, yaw: side * ((k == 0) ? -0.25 : 0.35), sx: reach * len, sy: 0.008 * len, sz: ((k == 0) ? 0.2 : 0.14) * len);
            }
        }
    }
}
