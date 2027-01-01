// Traducido de features/fishing/domain/cast_guide.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Apuntar el lance y leerlo (`pesca_y_cocina.md` §4.2.6): hacia dónde
/// sale, la marca de dónde caerá, el tamaño del corcho, los anillos de
/// agua y los avisos de cada final. Dart puro; la vista solo dibuja.
/// </summary>
public static partial class CastGuide
{
    /// <summary>Largo mínimo del adelante de la cámara aplanado para usarlo.</summary>
    public const double MinFlat = 0.05;
    /// <summary>Anillo de dónde caerá: radio base y cuánto crece con la carga (u).</summary>
    public const double RingBase = 0.25;
    /// <summary>Anillo de dónde caerá: radio base y cuánto crece con la carga (u).</summary>
    public const double RingGrow = 0.35;
    /// <summary>Puntos del anillo (el último repite el primero).</summary>
    public const long RingPoints = 24;
    /// <summary>Colores del anillo: agua y tierra.</summary>
    public const long RingWater = 13627132;
    /// <summary>Colores del anillo: agua y tierra.</summary>
    public const long RingLand = 14699066;
    /// <summary>Escala del corcho por u de distancia a la cámara (nunca &lt; 1).</summary>
    public const double BobberPerDist = 0.3;
    /// <summary>
    /// Anillo de agua al caer: de [splashFrom] a [splashTo] u en
    /// [splashSec] s. Esperando, uno chico cada [idleEvery] s hasta
    /// [idleTo] u.
    /// </summary>
    public const double SplashFrom = 0.05;
    /// <summary>
    /// Anillo de agua al caer: de [splashFrom] a [splashTo] u en
    /// [splashSec] s. Esperando, uno chico cada [idleEvery] s hasta
    /// [idleTo] u.
    /// </summary>
    public const double SplashTo = 0.6;
    /// <summary>
    /// Anillo de agua al caer: de [splashFrom] a [splashTo] u en
    /// [splashSec] s. Esperando, uno chico cada [idleEvery] s hasta
    /// [idleTo] u.
    /// </summary>
    public const double SplashSec = 0.8;
    public const double IdleEvery = 1.5;
    public const double IdleTo = 0.3;
    /// <summary>Lo que dura el cartel de un final (s).</summary>
    public const double NoticeSec = 2.5;
    public const string LandText = "Cayó en tierra: apunta al agua";
    public const string EscapedText = "Se escapó… prueba otra vez";
    public const string NothingText = "Nada picó… prueba otra vez";
    /// <summary>
    /// Alcance del lance (u en el suelo desde el viajero, §4.2.7): el
    /// mínimo y el tope con la carga llena.
    /// </summary>
    public const double MinReach = 1.5;
    /// <summary>
    /// Alcance del lance (u en el suelo desde el viajero, §4.2.7): el
    /// mínimo y el tope con la carga llena.
    /// </summary>
    public const double MaxReach = 14.0;
    /// <summary>
    /// Paso del rayo de la mira y bisecciones contra la superficie. Más
    /// allá del alcance sigue con pasos de [farStep] hasta [farLook] u
    /// (en el suelo), solo para saber qué mira (§4.2.9).
    /// </summary>
    public const double RayStep = 0.25;
    /// <summary>
    /// Paso del rayo de la mira y bisecciones contra la superficie. Más
    /// allá del alcance sigue con pasos de [farStep] hasta [farLook] u
    /// (en el suelo), solo para saber qué mira (§4.2.9).
    /// </summary>
    public const long RaySplits = 6;
    public const double FarStep = 1.0;
    public const double FarLook = 40.0;
    public const string MoreText = "Lanza más lejos para llegar al agua";
    /// <summary>Hondura máxima para pescar parado en el agua (u, la cintura).</summary>
    public const double WadeMaxDepth = 0.12;
    /// <summary>
    /// Pelea montada legible (`pesca_y_cocina.md` §4.2.13): la caña sube
    /// [mountedLift] rad más (sobre la cabeza), sedal y punta ×[mountedLine]
    /// y la cámara del todo sobre el hombro ([mountedShoulder]).
    /// </summary>
    public const double MountedLift = 0.6;
    /// <summary>
    /// Pelea montada legible (`pesca_y_cocina.md` §4.2.13): la caña sube
    /// [mountedLift] rad más (sobre la cabeza), sedal y punta ×[mountedLine]
    /// y la cámara del todo sobre el hombro ([mountedShoulder]).
    /// </summary>
    public const double MountedLine = 1.8;
    /// <summary>
    /// Pelea montada legible (`pesca_y_cocina.md` §4.2.13): la caña sube
    /// [mountedLift] rad más (sobre la cabeza), sedal y punta ×[mountedLine]
    /// y la cámara del todo sobre el hombro ([mountedShoulder]).
    /// </summary>
    public const double MountedShoulder = 1.0;
    /// <summary>
    /// Montado en una de agua (§4.2.11): se empieza a pescar con ella
    /// quieta o lenta (≤ [mountSlow] u/s) en la superficie; con la línea
    /// afuera se tolera hasta [mountKeep] (el vaivén), y más rápido o
    /// buceando se guarda la caña.
    /// </summary>
    public const double MountSlow = 0.6;
    /// <summary>
    /// Montado en una de agua (§4.2.11): se empieza a pescar con ella
    /// quieta o lenta (≤ [mountSlow] u/s) en la superficie; con la línea
    /// afuera se tolera hasta [mountKeep] (el vaivén), y más rápido o
    /// buceando se guarda la caña.
    /// </summary>
    public const double MountKeep = 0.9;
    /// <summary>El aviso al querer pescar montada sin poder.</summary>
    public const string MountText = "Quieta en la superficie para pescar";

    /// <summary>Alcance con la carga [power] (0..1).</summary>
    public static double Reach(double power)
    {
        return MinReach + (MaxReach - MinReach) * D.Clamp((double)power, 0.0, 1.0);
    }

    /// <summary>
    /// Se puede pescar: a pie, tocando suelo y, si estás en el agua, con
    /// hondura ≤ [wadeMaxDepth] (§4.2.7).
    /// </summary>
    public static bool CanFish(bool onFoot, bool grounded, bool inWater, double depth)
    {
        return onFoot && grounded && ((!inWater) || depth <= WadeMaxDepth);
    }

    public static bool CanFishMounted(bool inWater, bool diving, double speed, bool lineOut)
    {
        return inWater && (!diving) && System.Math.Abs(speed) <= (lineOut ? MountKeep : MountSlow);
    }

    /// <summary>
    /// El aviso junto al anillo mientras cargas y al caer en tierra
    /// (§4.2.9): null si cae en agua. [aimWater] y [aimDist] son lo que
    /// mira la mira (agua o no y su distancia en el suelo; &lt; 0 si no pega).
    /// </summary>
    public static string AimHint(bool landingWater, bool aimWater, double aimDist)
    {
        if (landingWater)
        {
            return null;
        }
        // El agua más allá del alcance: sin aviso (`ui.md` §12, nada de
        // «acércate»); el anillo en tierra ya lo dice.
        if (aimWater && aimDist > MaxReach)
        {
            return null;
        }
        if (aimWater && aimDist >= 0L)
        {
            return MoreText;
        }
        return LandText;
    }

    /// <summary>
    /// Dónde cae el corcho (§4.2.7), en [out] (un punto; la vista lo baja
    /// a la superficie). Rayo desde [eye] por [look] (unitario) contra
    /// [surface] (radio de la superficie por dirección unitaria); [from]
    /// es el viajero, [bodyFwd] su adelante y [up] su arriba. Devuelve la
    /// distancia en el suelo a lo que mira la mira (&lt; 0 si no pega antes
    /// de [farLook]) y deja ese punto en [aimHit].
    /// </summary>
    public static double Target(Vector3 eye, Vector3 look, Vector3 from, Vector3 bodyFwd, Vector3 up, double power, System.Func<Vector3, double> surface, Vector3 @out, Vector3 aimHit = null)
    {
        double r = Reach(power);
        var flat = new Vector3(default(Vector3.CtorZero));
        Direction(look, bodyFwd, up, flat);
        var hit = aimHit ?? new Vector3(default(Vector3.CtorZero));
        double d = _ray(eye, look, from, up, r, surface, hit);
        if (d >= 0L && d <= r)
        {
            if (d >= MinReach)
            {
                @out.SetFrom(hit);
                return d;
            }
            // Muy cerca (mirando a los pies): a 1,5 u hacia donde pegó.
            var dir = (hit - from);
            dir.AddScaled(up, -(hit - from).Dot(up));
            if (dir.Length2 > 1e-12)
            {
                flat.SetFrom(dir.Normalized());
            }
            var o1_ = @out;
            o1_.SetFrom(from);
            o1_.AddScaled(flat, MinReach);
            return d;
        }
        var o2_ = @out;
        o2_.SetFrom(from);
        o2_.AddScaled(flat, r);
        return d;
    }

    public static double _flat(Vector3 p, Vector3 from, Vector3 up)
    {
        var v = p - from;
        return (D.Also(v, o3_ => { o3_.AddScaled(up, -v.Dot(up)); })).Length;
    }

    /// <summary>
    /// Marcha el rayo: hasta el alcance [r] con pasos de [rayStep] y
    /// después con [farStep] hasta [farLook]. Si pega en la superficie
    /// deja el punto en [out] y devuelve su distancia en el suelo; si no,
    /// −1.
    /// </summary>
    public static double _ray(Vector3 eye, Vector3 look, Vector3 from, Vector3 up, double r, System.Func<Vector3, double> surface, Vector3 @out)
    {
        bool below(Vector3 p2)
        {
            return p2.Length <= surface(p2.Normalized());
        }
        var p = new Vector3(default(Vector3.CtorZero));
        double lo = 0.0;
        double nearT = eye.DistanceTo(from) + r + 2L;
        double maxT = eye.DistanceTo(from) + FarLook + 2L;
        for (double t = RayStep; t <= maxT; t += (t < nearT) ? RayStep : FarStep)
        {
            p.SetFrom(eye);
            p.AddScaled(look, t);
            if (below(p))
            {
                double hi = t;
                for (long i = 0; i < RaySplits + ((t < nearT) ? 0L : 2L); i++)
                {
                    double mid = (lo + hi) / 2L;
                    p.SetFrom(eye);
                    p.AddScaled(look, mid);
                    if (below(p))
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                var o4_ = @out;
                o4_.SetFrom(eye);
                o4_.AddScaled(look, hi);
                return _flat(@out, from, up);
            }
            if (_flat(p, from, up) > FarLook)
            {
                return -1.0;
            }
            lo = t;
        }
        return -1.0;
    }

    /// <summary>
    /// Dirección del lance en [out]: el adelante de la cámara [camFwd]
    /// aplanado contra [up]; si queda muy corto (mira recto abajo o
    /// arriba), [bodyFwd] aplanado.
    /// </summary>
    public static void Direction(Vector3 camFwd, Vector3 bodyFwd, Vector3 up, Vector3 @out)
    {
        var o5_ = @out;
        o5_.SetFrom(camFwd);
        o5_.AddScaled(up, -camFwd.Dot(up));
        if (@out.Length < MinFlat)
        {
            var o6_ = @out;
            o6_.SetFrom(bodyFwd);
            o6_.AddScaled(up, -bodyFwd.Dot(up));
        }
        if (@out.Length2 < 1e-12)
        {
            @out.SetFrom(bodyFwd);
        }
        @out.Normalize();
    }

    /// <summary>Radio del anillo de dónde caerá con la carga [power] (0..1).</summary>
    public static double RingRadius(double power)
    {
        return RingBase + RingGrow * D.Clamp((double)power, 0.0, 1.0);
    }

    /// <summary>Escala del corcho visto a [dist] u de la cámara.</summary>
    public static double BobberScale(double dist)
    {
        return System.Math.Max(1.0, BobberPerDist * dist);
    }

    /// <summary>Anillo de agua [t] s después de caer: (radio, opacidad 0..1).</summary>
    public static (double, double) SplashRing(double t)
    {
        double x = D.Clamp((double)(t / SplashSec), 0.0, 1.0);
        double ease = 1L - (1L - x) * (1L - x);
        return (SplashFrom + (SplashTo - SplashFrom) * ease, 1L - x);
    }

    /// <summary>
    /// Anillo chico de la espera, [t] s después de caer (después del de
    /// caída): (radio, opacidad).
    /// </summary>
    public static (double, double) IdleRing(double t)
    {
        if (t < SplashSec)
        {
            return (0.0, 0.0);
        }
        double x = (D.Mod((t - SplashSec), IdleEvery)) / IdleEvery;
        return (SplashFrom + (IdleTo - SplashFrom) * x, 1L - x);
    }

    /// <summary>
    /// Texto del cartel para un final perdido por [reason] (la del
    /// minijuego).
    /// </summary>
    public static string LostNotice(string reason)
    {
        return ((string)(reason switch
        {
            "Se fue sin picar" => EscapedText,
            "Cayó en tierra" => LandText,
            _ => reason,
        }));
    }
}
