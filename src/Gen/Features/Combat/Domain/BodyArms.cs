// Traducido de features/combat/domain/body_arms.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Los brazos del viajero en 3.ª persona con el arma (`combate.md` §17.9),
/// Dart puro: la derecha sigue la pose del golpe de la vista de 1.ª
/// persona; la izquierda, el escudo, el pomo del mandoble, el arco o la
/// mano de hechizos. El tronco gira con el golpe y de lado al tensar.
/// </summary>
public static partial class BodyArms
{
    /// <summary>Los hombros (derecho e izquierdo) en el tronco.</summary>
    public static readonly Vector3 RightShoulder = Vector3.Create(-0.04, 0.072, 0.0);
    /// <summary>Los hombros (derecho e izquierdo) en el tronco.</summary>
    public static readonly Vector3 LeftShoulder = Vector3.Create(0.04, 0.072, 0.0);
    /// <summary>La mano del arma en guardia: delante del pecho, a la derecha.</summary>
    public static readonly Vector3 Guard = Vector3.Create(-0.034, 0.058, 0.06);
    /// <summary>
    /// Cuánto se mueve la mano del cuerpo por cada u que se mueve en la
    /// vista (la vista es más grande y está más cerca de la cámara).
    /// </summary>
    public const double ViewToBody = 0.35;
    /// <summary>Hacia dónde sale el codo (abajo, afuera y un poco atrás).</summary>
    public static readonly Vector3 RightPole = Vector3.Create(-1.0, -1.0, -0.5);
    /// <summary>Hacia dónde sale el codo (abajo, afuera y un poco atrás).</summary>
    public static readonly Vector3 LeftPole = Vector3.Create(1.0, -1.0, -0.5);
    /// <summary>La mejilla (a donde llega la cuerda a tope).</summary>
    public static readonly Vector3 Cheek = Vector3.Create(-0.012, 0.118, 0.035);
    /// <summary>
    /// Cuánto queda la cuerda detrás del agarre (el hondo de la curva de la
    /// malla del arco, `ResourceMeshes.bowDepth`).
    /// </summary>
    public const double BowBrace = 0.022;

    /// <summary>
    /// Pasa de los ejes de la cámara (x derecha) a los del modelo (+X
    /// izquierda).
    /// </summary>
    public static Vector3 FromView(Vector3 v)
    {
        return Vector3.Create(-v.X, v.Y, v.Z);
    }

    /// <summary>Giro del tronco (rad, en Y): con el tajo; tensando, de lado.</summary>
    public static double Twist(WeaponKind kind, double yaw = 0.0, double off = 0.0)
    {
        return ((double)(kind switch
        {
            var c1_ when c1_ == WeaponKind.Bow => (-0.45) * D.Clamp((double)off, 0.0, 1.0),
            var c2_ when c2_ == WeaponKind.Caster => 0.0,
            _ => D.Clamp((double)(0.3 * yaw), -0.5, 0.5),
        }));
    }

    /// <summary>
    /// La mano derecha con el arma: [viewHand] es el corrimiento de la mano
    /// en la vista desde su guardia y [viewBlade], la dirección de la hoja
    /// (ejes de la cámara).
    /// </summary>
    public static (Vector3 Along, Vector3 Hand, Vector3 Wide) Right(Vector3 viewHand, Vector3 viewBlade)
    {
        var along = FromView(viewBlade);
        along.Normalize();
        var hand = Guard + (FromView(viewHand) * ViewToBody);
        return (Along: along, Hand: hand, Wide: _wide(along));
    }

    /// <summary>El lado ancho de la hoja: horizontal, de canto al golpe.</summary>
    public static Vector3 _wide(Vector3 along)
    {
        var w = Vector3.Create(0.0, 1.0, 0.0).Cross(along);
        return (w.Length2 > 1e-8) ? (D.Also(w, o4_ => { o4_.Normalize(); })) : Vector3.Create(1.0, 0.0, 0.0);
    }

    /// <summary>
    /// La dirección de la mira en el tronco: al frente, bajando [pitch]
    /// (+ abajo) y sin el giro [twist] del tronco.
    /// </summary>
    public static Vector3 Aim(double pitch, double twist)
    {
        double p = D.Clamp((double)pitch, -0.8, 0.8);
        var a = Vector3.Create(0.0, -System.Math.Sin(p), System.Math.Cos(p));
        // El tronco giró [twist]: la mira, en su espacio, gira al revés.
        double c = System.Math.Cos(-twist);
        double s = System.Math.Sin(-twist);
        var o5_ = Vector3.Create(a.X * c + a.Z * s, a.Y, (-a.X) * s + a.Z * c);
        o5_.Normalize();
        return o5_;
    }

    /// <summary>
    /// El arco (§17.3): la izquierda tendida hacia la mira con el arco de
    /// pie (la curva hacia afuera) y la derecha de la cuerda a la mejilla
    /// según la tensión [draw].
    /// </summary>
    public static ((Vector3 Along, Vector3 Hand, Vector3 Wide), (Vector3 Along, Vector3 Hand, Vector3 Wide)) Bow(Vector3 aim, double draw)
    {
        var left = LeftShoulder + (aim * 0.086) + Vector3.Create(-0.012, 0.0, 0.0);
        // La cuerda en reposo, detrás del agarre (§18.17).
        var nock = left - (aim * BowBrace);
        double k = D.Clamp((double)draw, 0.0, 1.0);
        var right = nock + ((Cheek - nock) * k);
        // El arco casi vertical, un poco inclinado hacia la derecha.
        var down = Vector3.Create(0.18, -1.0, 0.0);
        down.Normalize();
        return ((Along: (Vector3)(null), Hand: right, Wide: (Vector3)(null)), (Along: down, Hand: left, Wide: aim.Clone()));
    }

    /// <summary>
    /// La izquierda según la clase del arma. [right]: la mano del arma (el
    /// mandoble se toma debajo de ella); [off]: el escudo arriba o la carga
    /// del hechizo (0–1). Null: la izquierda queda como la anima el paso.
    /// </summary>
    public static (Vector3 Along, Vector3 Hand, Vector3 Wide)? Left(WeaponKind kind, (Vector3 Along, Vector3 Hand, Vector3 Wide) right, double off)
    {
        double k = D.Clamp((double)off, 0.0, 1.0);
        switch (kind)
        {
            case var c6_ when c6_ == WeaponKind.Shield:
                // El escudo de frente, más alto y adelante al cubrirse.
                var hand = Vector3.Create(0.03, 0.045, 0.05) + ((Vector3.Create(0.008, 0.095, 0.068) - Vector3.Create(0.03, 0.045, 0.05)) * k);
                return (Along: Vector3.Create(0.0, -1.0, 0.0), Hand: hand, Wide: Vector3.Create(1.0, 0.0, 0.0));
            case var c7_ when c7_ == WeaponKind.TwoHand:
                // Las dos manos en el mango: la izquierda, del lado del pomo.
                var along = right.Along ?? Vector3.Create(0.0, 1.0, 0.0);
                return (Along: (Vector3)(null), Hand: right.Hand - (along * 0.022), Wide: (Vector3)(null));
            case var c8_ when c8_ == WeaponKind.Caster:
                // La palma al frente con la luz al cargar.
                var hand2 = Vector3.Create(0.035, 0.03, 0.03) + ((Vector3.Create(0.012, 0.085, 0.075) - Vector3.Create(0.035, 0.03, 0.03)) * k);
                return (Along: (Vector3)(null), Hand: hand2, Wide: (Vector3)(null));
            case var c9_ when c9_ == WeaponKind.OneHand:
            case var c10_ when c10_ == WeaponKind.Bow:
                return null;
            default: throw new DartStateError("switch");
        }
    }
}
