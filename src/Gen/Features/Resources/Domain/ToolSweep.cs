// Traducido de features/resources/domain/tool_sweep.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// El golpe por física (`recursos.md` §5.13, pedido del dueño 2026-12-09:
/// «si yo estoy suficientemente cerca y el hacha pegó al árbol, pues
/// empiezo a talarlo… y el corte tiene que originarse desde donde le está
/// pegando el hacha»). El tajo es un **barrido horizontal** de la hoja
/// alrededor del cuerpo: un arco de ±[halfArc] hacia donde miras, del
/// cuerpo hasta [reach]. Lo que la hoja cruza recibe el golpe, salga o
/// no el aviso de la E. La **altura** del tajo la da la mira: donde la
/// línea de la vista pasa por el objeto, dentro de [minHeight]–
/// [maxHeight] sobre los pies (sin mira, la cintura). Dart puro.
/// </summary>
public partial class ToolSweep
{
    /// <summary>Del eje del cuerpo al filo de la hoja (u).</summary>
    public const double Reach = 0.7;
    /// <summary>Medio arco del barrido (rad): 75° a cada lado.</summary>
    public const double HalfArc = 1.3089969389957472;
    /// <summary>
    /// Altura del tajo sobre los pies: de un poco sobre la raíz a lo que
    /// alcanza el viajero con el hacha en alto (`ChopTuning.cutMin`/`cutMax`).
    /// </summary>
    public const double MinHeight = 0.05;
    /// <summary>
    /// Altura del tajo sobre los pies: de un poco sobre la raíz a lo que
    /// alcanza el viajero con el hacha en alto (`ChopTuning.cutMin`/`cutMax`).
    /// </summary>
    public const double MaxHeight = 0.5;
    /// <summary>Centro del cuerpo físico del viajero.</summary>
    public readonly Vector3 Center;
    public readonly Vector3 Up;
    /// <summary>Hacia dónde va el tajo, en el plano del suelo.</summary>
    public readonly Vector3 Forward;
    /// <summary>La vista (cámara y dirección), para la altura. Null: la cintura.</summary>
    public readonly Vector3 Eye;
    /// <summary>La vista (cámara y dirección), para la altura. Null: la cintura.</summary>
    public readonly Vector3 Look;

    public ToolSweep(Vector3 center, Vector3 up, Vector3 forward, Vector3 eye = null, Vector3 look = null)
    {
        this.Center = center;
        this.Eye = eye;
        this.Look = look;
        this.Up = up.Normalized();
        this.Forward = _flat(forward, up.Normalized());
    }

    public Vector3 Feet
    {
        get => Center - (Up * TravelerBody.FeetBelowCenter);
    }

    public static Vector3 _flat(Vector3 f, Vector3 up)
    {
        var v = f - (up * f.Dot(up));
        return (v.Length2 < 1e-10) ? _any(up) : v.Normalized();
    }

    public static Vector3 _any(Vector3 up)
    {
        var o1_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o1_.Normalize();
        return o1_;
    }

    /// <summary>
    /// Altura del tajo (sobre los pies) en algo a [p]: donde la vista lo
    /// cruza, acotada.
    /// </summary>
    public double HeightAt(Vector3 p)
    {
        var e = Eye;
        var l = Look;
        if ((e is null) || (l is null))
        {
            return TravelerBody.ChopHeight;
        }
        var lf = l - (Up * l.Dot(Up));
        var rel = p - e;
        double horiz = (rel - (Up * rel.Dot(Up))).Length;
        double lh = lf.Length;
        if (lh < 1e-4)
        {
            return TravelerBody.ChopHeight;
        }
        // A la distancia de [p], la línea de la vista sube l·up por cada lh.
        double s = horiz / lh;
        double y = (e + (l * s) - Feet).Dot(Up);
        return D.Clamp((double)y, MinHeight, MaxHeight);
    }

    /// <summary>
    /// Ángulo fuera del centro del arco de algo a [p] de radio [radius], y
    /// si el filo lo alcanza. Null si no lo toca.
    /// </summary>
    public double? _offArc(Vector3 p, double radius)
    {
        var rel = p - Center;
        var flat = rel - (Up * rel.Dot(Up));
        double d = flat.Length;
        if (d - radius > Reach)
        {
            return null;
        }
        if (d <= radius + 0.02)
        {
            return 0.0;
        }
        // pegado al cuerpo: siempre
        double cos = D.Clamp((double)(flat.Dot(Forward) / d), -1.0, 1.0);
        double ang = System.Math.Acos(cos);
        // Lo ancho del objeto también cuenta (su borde entra al arco).
        double widen = System.Math.Asin(D.Clamp((double)(radius / d), 0.0, 1.0));
        double off = ang - widen;
        if (off > HalfArc)
        {
            return null;
        }
        return System.Math.Max(0.0, off);
    }

    /// <summary>
    /// Un tronco en pie (cilindro de [base] hacia [axis], radio [radius],
    /// alto [height]). Devuelve la altura del golpe sobre su base, o null.
    /// </summary>
    public ToolHit Trunk(Vector3 @base, Vector3 axis, double radius, double height)
    {
        var a = axis.Normalized();
        double along = a.Dot(Up);
        if (along < 0.2)
        {
            return null;
        }
        // Donde el plano del tajo corta el eje del tronco.
        double h = HeightAt(@base + (a * TravelerBody.ChopHeight));
        double t = (h - (@base - Feet).Dot(Up)) / along;
        if (t < (-0.05) || t > height)
        {
            return null;
        }
        double at = D.Clamp((double)t, 0.0, height);
        var p = @base + (a * at);
        double? off = _offArc(p, radius);
        if (off is null)
        {
            return null;
        }
        return new ToolHit(off.Value, at, p);
    }

    /// <summary>
    /// Algo bajo y redondo (arbusto, mata) de [radius] apoyado en [base] y
    /// de alto [height]: lo toca si el tajo pasa por su alto (con margen).
    /// </summary>
    public ToolHit Round(Vector3 @base, double radius, double height)
    {
        double h = HeightAt(@base);
        double rel = (@base - Feet).Dot(Up);
        if (h < rel - 0.1 || h > rel + height + 0.15)
        {
            return null;
        }
        double? off = _offArc(@base, radius);
        if (off is null)
        {
            return null;
        }
        return new ToolHit(off.Value, D.Clamp((double)(h - rel), 0.0, height), @base);
    }

    /// <summary>
    /// Un tronco caído o un tocón: segmento [a]–[b] de radio [radius]. Lo
    /// bajo siempre se alcanza (el tajo baja a pegarle).
    /// </summary>
    public ToolHit Segment(Vector3 a, Vector3 b, double radius)
    {
        var ab = b - a;
        double l2 = ab.Length2;
        double t = (l2 < 1e-10) ? 0.0 : D.Clamp((double)((Center - a).Dot(ab) / l2), 0.0, 1.0);
        var p = a + (ab * t);
        double? off = _offArc(p, radius);
        if (off is null)
        {
            return null;
        }
        return new ToolHit(off.Value, 0.0, p);
    }
}

/// <summary>
/// Lo que tocó el tajo: qué tan fuera del centro del arco ([off], rad),
/// a qué altura sobre la base del objeto ([height]) y en qué punto.
/// </summary>
public partial class ToolHit
{
    public readonly double Off;
    public readonly double Height;
    public readonly Vector3 Point;

    public ToolHit(double off, double height, Vector3 point)
    {
        this.Off = off;
        this.Height = height;
        this.Point = point;
    }
}
