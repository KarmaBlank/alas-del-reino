// Traducido de features/colossi/domain/colossus_steer.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// El rumbo del colosal (§9.2): cada [every] s mira [lookAhead] u de su
/// ruta; si va a pasar a menos de (radio + [halfWidth] + [margin]) de
/// algo que hay que cuidar, arma un **desvío** hacia el lado contrario y
/// vuelve a su ruta después. Determinista (lo mismo con la misma ruta, el
/// mismo recorrido y las mismas zonas) y con estado serializable: cuándo
/// mira de nuevo y cuántos desvíos lleva.
/// </summary>
public partial class ColossusSteer
{
    /// <summary>Cada cuánto mira (s de juego) y hasta dónde (u de ruta).</summary>
    public const double Every = 6.0;
    /// <summary>Cada cuánto mira (s de juego) y hasta dónde (u de ruta).</summary>
    public const double LookAhead = 700.0;
    /// <summary>Aire libre entre el pie más afuera y lo cuidado (u).</summary>
    public const double Margin = 40.0;
    /// <summary>Cada cuánto se mira la ruta (u).</summary>
    public const double SampleStep = 20.0;
    /// <summary>Medio ancho del colosal (u, hasta el pie más afuera).</summary>
    public readonly double HalfWidth;
    /// <summary>Tiempo de juego de la próxima mirada.</summary>
    public double NextCheck;
    public long Detours;

    public ColossusSteer(double halfWidth, double nextCheck = 0.0, long detours = 0)
    {
        this.HalfWidth = halfWidth;
        this.NextCheck = nextCheck;
        this.Detours = detours;
    }

    public static ColossusSteer FromJson(DartMap<string, object> j, double halfWidth)
    {
        return new ColossusSteer(halfWidth: halfWidth, nextCheck: ((D.NumOrNull(j["mira"])) is { } t1_ ? t1_ : default(double?)) ?? 0.0, detours: ((D.NumOrNull(j["desvios"])) is { } t2_ ? D.ToInt(t2_) : default(long?)) ?? 0);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "mira", NextCheck }, { "desvios", Detours } };
    }

    /// <summary>
    /// Al tiempo [time], con el colosal a [distance] de [route]: si toca
    /// mirar, mira; devuelve la ruta desviada si hace falta (null: sigue).
    /// [walkable] dice si una dirección se puede pisar (null: todo).
    /// </summary>
    public ColossusRoute Update(double time, ColossusRoute route, double distance, DartList<ProtectedZone> zones, System.Func<Vector3, bool> walkable = null)
    {
        if (time < NextCheck)
        {
            return null;
        }
        NextCheck = time + Every;
        var @out = Detour(route, distance, zones, HalfWidth, walkable: walkable);
        if (@out is not null)
        {
            Detours++;
        }
        return @out;
    }

    /// <summary>
    /// La primera zona que la ruta pisa en los próximos [lookAhead] u
    /// desde [distance], con dónde pasa más cerca (s de la ruta), o null.
    /// </summary>
    public static (double At, ProtectedZone Zone)? Conflict(ColossusRoute route, double distance, DartList<ProtectedZone> zones, double halfWidth)
    {
        double r = route.PlanetRadius;
        double end = System.Math.Min(route.Length, distance + LookAhead);
        (double At, double Gap, ProtectedZone Zone)? best = default;
        foreach (var z in zones)
        {
            var c = Vector3.Create(z.X, z.Y, z.Z);
            double need = z.Radius + halfWidth + Margin;
            // Lejos del tramo entero: ni mirarla.
            var mid = route.At((distance + end) / 2L);
            if (_arc(mid, c, r) > need + ((end - distance) / 2L) + SampleStep)
            {
                continue;
            }
            for (double s = distance; s <= end; s += SampleStep)
            {
                double gap = _arc(route.At(s), c, r) - need;
                if (gap >= 0L)
                {
                    continue;
                }
                if ((best is null) || s < best.Value.At)
                {
                    best = (At: s, Gap: gap, Zone: z);
                }
                break;
            }
        }
        return (best is null) ? ((double At, ProtectedZone Zone)?)(null) : ((double At, ProtectedZone Zone)?)((At: best.Value.At, Zone: best.Value.Zone));
    }

    /// <summary>
    /// Arma el desvío: sale de donde está, se corre de costado lo justo
    /// (con rampas suaves) mientras pasa junto a la zona y vuelve a la
    /// ruta. Prueba primero el lado contrario a la zona, después el otro, y
    /// más lejos si hace falta; descarta lo que no se puede pisar o choca
    /// con otra zona. null si no hay conflicto o no hay por dónde.
    /// </summary>
    public static ColossusRoute Detour(ColossusRoute route, double distance, DartList<ProtectedZone> zones, double halfWidth, System.Func<Vector3, bool> walkable = null)
    {
        (double At, ProtectedZone Zone)? hit = Conflict(route, distance, zones, halfWidth);
        if (hit is null)
        {
            return null;
        }
        double r = route.PlanetRadius;
        var z = hit.Value.Zone;
        var c = Vector3.Create(z.X, z.Y, z.Z);
        double need = z.Radius + halfWidth + Margin;
        // Dónde pasa más cerca (de a pasos, en la ventana del conflicto).
        double closest = hit.Value.At;
        double closestGap = DartDouble.Infinity;
        for (double s = hit.Value.At; s <= System.Math.Min(route.Length, hit.Value.At + 2L * need); s += SampleStep / 2L)
        {
            double g = _arc(route.At(s), c, r);
            if (g < closestGap)
            {
                closestGap = g;
                closest = s;
            }
        }
        // Lado de la zona respecto de la ruta (+1: a la derecha).
        var p = route.At(closest);
        var t = _tangent(route, closest);
        var right = p.Cross(t);
        right.Normalize();
        double zoneSide = ((c - p).Dot(right) >= 0L) ? 1.0 : -1.0;
        double ramp = System.Math.Max(200.0, need);
        double from = System.Math.Max(distance, closest - need - ramp);
        double to = System.Math.Min(route.Length, closest + need + ramp);
        foreach (double side in DartList<double>.Of(new double[] { -zoneSide, zoneSide }))
        {
            foreach (double extra in DartList<double>.Of(new double[] { 1.0, 1.4 }))
            {
                // Cuánto correrse: que el punto más cercano quede a [need].
                // El centro queda a [need] (× [extra]) del costado de la ruta.
                double lateral = (c - p).Dot(right) * r;
                double push = lateral + side * need * extra;
                var pts = DartList<Vector3>.Of(new Vector3[] { route.At(distance) });
                bool ok = true;
                for (double s = System.Math.Max(distance + SampleStep, from); s <= to; s += SampleStep)
                {
                    double k = _bump((s - from) / (to - from), ramp / (to - from));
                    var q = route.At(s);
                    var dir = _tangent(route, s);
                    var side0 = q.Cross(dir);
                    side0.Normalize();
                    var moved = (q + (side0 * ((push * k) / r)));
                    moved.Normalize();
                    if ((walkable is not null) && (!walkable(moved)))
                    {
                        ok = false;
                        break;
                    }
                    foreach (var o in zones)
                    {
                        var oc = Vector3.Create(o.X, o.Y, o.Z);
                        if (_arc(moved, oc, r) < o.Radius + halfWidth + Margin * 0.5)
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok)
                    {
                        break;
                    }
                    pts.Add(moved);
                }
                if (!ok)
                {
                    continue;
                }
                // Y sigue por la ruta de antes.
                for (double s = to + SampleStep; s < route.Length; s += SampleStep * 2L)
                {
                    pts.Add(route.At(s));
                }
                pts.Add(route.At(route.Length));
                return new ColossusRoute(pts, r);
            }
        }
        return null;
    }

    /// <summary>
    /// 0 → 1 en la primera [ramp] fracción, 1 en el medio y 1 → 0 al final,
    /// con curva suave.
    /// </summary>
    public static double _bump(double t, double ramp)
    {
        double a = D.Clamp((double)(t / ramp), 0.0, 1.0);
        double b = D.Clamp((double)((1L - t) / ramp), 0.0, 1.0);
        double x = System.Math.Min(a, b);
        return x * x * (3L - 2L * x);
    }

    public static Vector3 _tangent(ColossusRoute route, double s)
    {
        var p = route.At(s);
        var a = route.At(System.Math.Min(route.Length, s + 20L)) - route.At(System.Math.Max(0.0, s - 20L));
        a.Sub(p * a.Dot(p));
        if (a.Length2 < 1e-14)
        {
            var any = p.Cross(Vector3.Create(0.0, 1.0, 0.0));
            var o3_ = ((any.Length2 < 1e-8) ? p.Cross(Vector3.Create(1.0, 0.0, 0.0)) : any);
            o3_.Normalize();
            return o3_;
        }
        a.Normalize();
        return a;
    }

    public static double _arc(Vector3 a, Vector3 b, double r)
    {
        return System.Math.Acos(D.Clamp((double)a.Dot(b), -1.0, 1.0)) * r;
    }
}
