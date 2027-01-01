// Traducido de features/interaction/domain/interact_target.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Domain;


/// <summary>
/// Algo que la E puede usar: un nodo, un objeto suelto, un mueble, un
/// aldeano, la compañera o el ave.
/// </summary>
public partial class InteractOffer
{
    /// <summary>
    /// Tímida (el ave, `mount.md` §15): si no es null, cede ante cualquier
    /// otro objetivo en el cono, salvo que la mires de frente (su centro
    /// en el cono, sin descontar su tamaño) y el viajero esté a ≤ esto de
    /// su punto. Así recoger y accionar le ganan a «Montar».
    /// </summary>
    public readonly double? ShyNear;
    /// <summary>
    /// Identidad estable entre cuadros (para no parpadear y para el
    /// contorno). Dos ofertas con la misma clave son el mismo objetivo.
    /// </summary>
    public readonly object Key;
    /// <summary>Centro de lo que se mira (y del contorno).</summary>
    public readonly Vector3 Point;
    /// <summary>Tamaño (u): se descuenta del ángulo y da el ancho del contorno.</summary>
    public readonly double Radius;
    /// <summary>
    /// Hasta dónde llega su acción: distancia del viajero al borde
    /// (distancia al punto menos [radius]).
    /// </summary>
    public readonly double Reach;
    /// <summary>El aviso con la acción («E  Recoger rama»).</summary>
    public readonly string Label;
    /// <summary>Hasta dónde se puede mirar (u), si no es lo de siempre ([InteractPicker.MaxRange]).</summary>
    public double Range = InteractPicker.MaxRange;
    /// <summary>El nombre a secas, para cuando está lejos («Rama»).</summary>
    public readonly string Name;
    /// <summary>Hace la acción. true si la atendió.</summary>
    public readonly System.Func<bool> Act;

    public InteractOffer(object key, Vector3 point, double radius, double reach, string label, string name, System.Func<bool> act, double? shyNear = default)
    {
        this.Key = key;
        this.Point = point;
        this.Radius = radius;
        this.Reach = reach;
        this.Label = label;
        this.Name = name;
        this.Act = act;
        this.ShyNear = shyNear;
    }

    /// <summary>Si el viajero (en [traveler]) llega a usarlo.</summary>
    public bool InReach(Vector3 traveler)
    {
        return traveler.DistanceTo(Point) - Radius <= Reach;
    }
}

/// <summary>Elige el objetivo único (§5.1).</summary>
public static partial class InteractPicker
{
    /// <summary>Medio ángulo del cono desde el centro de la vista (15° en total).</summary>
    public const double HalfAngle = 0.1308996938995747;
    /// <summary>Más lejos que esto del viajero no entra.</summary>
    public const double MaxRange = 3.5;
    /// <summary>El de antes sigue mientras esté a menos de esto del mejor.</summary>
    public const double KeepMargin = 0.017453292519943295;

    /// <summary>
    /// Cuándo se busca objetivo (§5.1): a pie en el suelo, todo; a pie
    /// nadando, solo lo de los otros sistemas (montar a la compañera
    /// acuática, `criaturas.md` §7.3.6), sin recoger ni sentarse.
    /// Montado, cayendo o en el aire: nada.
    /// </summary>
    public static (bool Any, bool Own) Gate(bool onFoot, bool grounded, bool inWater)
    {
        if (!onFoot)
        {
            return (Any: false, Own: false);
        }
        if (inWater)
        {
            return (Any: true, Own: false);
        }
        return (Any: grounded, Own: grounded);
    }

    /// <summary>
    /// Cuánto se aparta [o] del centro de la vista (radianes, ya
    /// descontado su tamaño), o null si no entra en el cono o el alcance.
    /// </summary>
    public static double? OffCenter(InteractOffer o, Vector3 eye, Vector3 forward, Vector3 traveler)
    {
        return OffCenterAt(o.Point, o.Radius, eye: eye, forward: forward, traveler: traveler, range: o.Range);
    }

    /// <summary>
    /// Lo mismo que [offCenter] para un punto [point] de tamaño [radius]
    /// (sin armar la oferta: para filtrar muchos candidatos sin basura).
    /// </summary>
    public static double? OffCenterAt(Vector3 point, double radius, Vector3 eye, Vector3 forward, Vector3 traveler, double range = MaxRange)
    {
        double tx = point.X - traveler.X;
        double ty = point.Y - traveler.Y;
        double tz = point.Z - traveler.Z;
        double reach = range + radius;
        if (tx * tx + ty * ty + tz * tz > reach * reach)
        {
            return null;
        }
        double rx = point.X - eye.X;
        double ry = point.Y - eye.Y;
        double rz = point.Z - eye.Z;
        double dist = System.Math.Sqrt(rx * rx + ry * ry + rz * rz);
        if (!double.IsFinite(dist))
        {
            return null;
        }
        if (dist <= radius)
        {
            return 0.0;
        }
        // la cámara está dentro: de frente.
        double along = (rx * forward.X + ry * forward.Y + rz * forward.Z) / dist;
        if (along <= 0L)
        {
            return null;
        }
        // detrás de la cámara
        double angle = System.Math.Acos(D.Clamp((double)along, -1.0, 1.0));
        double size = System.Math.Asin(D.Clamp((double)(radius / dist), 0.0, 1.0));
        double off = System.Math.Max(0.0, angle - size);
        return (off <= HalfAngle) ? (double?)(off) : (double?)(null);
    }

    /// <summary>
    /// El más centrado de [offers]; si empatan en el centro, el más cercano
    /// a la cámara. [previous]: la clave del objetivo de antes.
    /// </summary>
    public static InteractOffer Pick(IEnumerable<InteractOffer> offers, Vector3 eye, Vector3 forward, Vector3 traveler, object previous = null)
    {
        // Primero sin las tímidas que no se miran de frente; si no queda
        // nada, con ellas (§15: «si no hay nada más que hacer»).
        return _pick(offers, eye, forward, traveler, previous, shy: false) ?? _pick(offers, eye, forward, traveler, previous, shy: true);
    }

    /// <summary>Si [o] cuenta como de frente y cerca (o no es tímida).</summary>
    public static bool _bold(InteractOffer o, Vector3 eye, Vector3 forward, Vector3 traveler)
    {
        double? near = o.ShyNear;
        if (near is null)
        {
            return true;
        }
        if (traveler.DistanceTo(o.Point) > near.Value)
        {
            return false;
        }
        return OffCenterAt(o.Point, 0.0, eye: eye, forward: forward, traveler: traveler) is not null;
    }

    public static InteractOffer _pick(IEnumerable<InteractOffer> offers, Vector3 eye, Vector3 forward, Vector3 traveler, object previous, bool shy)
    {
        InteractOffer best = default;
        InteractOffer kept = default;
        double bestOff = DartDouble.Infinity;
        double bestDist = DartDouble.Infinity;
        double keptOff = DartDouble.Infinity;
        foreach (var o in offers)
        {
            if ((!shy) && (!_bold(o, eye, forward, traveler)))
            {
                continue;
            }
            double? off = OffCenter(o, eye: eye, forward: forward, traveler: traveler);
            if (off is null)
            {
                continue;
            }
            double d = eye.DistanceTo(o.Point);
            if ((previous is not null) && (D.Eq(o.Key, previous)))
            {
                kept = o;
                keptOff = off.Value;
            }
            if (off.Value < bestOff - 1e-9 || (off.Value <= bestOff + 1e-9 && d < bestDist))
            {
                best = o;
                bestOff = off.Value;
                bestDist = d;
            }
        }
        if ((kept is not null) && keptOff <= bestOff + KeepMargin)
        {
            return kept;
        }
        return best;
    }
}
