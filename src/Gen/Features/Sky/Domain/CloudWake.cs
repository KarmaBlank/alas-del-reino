// Traducido de features/sky/domain/cloud_wake.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// Las estelas de todo lo que vuela por la capa de nubes (`clouds.md`
/// §4.1). Es la misma cuenta que `Carve()` en `shaders/clouds_raymarch.frag`: si cambias
/// una, cambia la otra.
///
/// Cada PC la arma con las posiciones que ve (las suyas y las que le
/// llegan de los demás): en el online todos ven los mismos huecos sin
/// mandar nada nuevo por la red.
/// </summary>
public partial class CloudWakes
{
    /// <summary>Tubos que recibe el shader.</summary>
    public const long MaxSegments = 12;
    /// <summary>Radio del hueco de un empujador de tamaño 1, recién abierto.</summary>
    public const double BaseRadius = 6.5;
    /// <summary>Cuánto tarda en cerrarse un hueco.</summary>
    public readonly double Heal;
    /// <summary>Puntos fijos por estela (más la cabeza, pegada al cuerpo).</summary>
    public readonly long Points;
    public readonly DartMap<object, Wake> _wakes = new DartMap<object, Wake>();

    public CloudWakes(double heal = 8.0, long points = 6)
    {
        this.Heal = heal;
        this.Points = points;
    }

    /// <summary>
    /// Cada cuánto se fija un punto: así el más viejo ya se cerró cuando
    /// sale de la lista (nada reaparece de golpe).
    /// </summary>
    public double Interval
    {
        get => Heal / (Points - 1);
    }

    /// <summary>Cuántas estelas hay abiertas (para los tests).</summary>
    public long Count
    {
        get => _wakes.Length;
    }

    /// <summary>
    /// Anota dónde está cada empujador en [time]. Los que no están en la
    /// capa no dejan puntos nuevos; una estela sin nada abierto se olvida.
    /// </summary>
    public void Update(IEnumerable<(object Id, Vector3 Position, double Size)> movers, double time, CloudField @field)
    {
        var drift = CloudField.Wind * time;
        var seen = new DartSet<object>();
        foreach ((object Id, Vector3 Position, double Size) m in movers)
        {
            double h = m.Position.Length - @field.SeaRadius;
            double margin = BaseRadius * m.Size;
            bool inside = h > @field.Bottom - margin && h < @field.Top + margin;
            var wake = _wakes[m.Id];
            if (!inside)
            {
                continue;
            }
            seen.Add(m.Id);
            // En el espacio del viento: el hueco viaja con la nube.
            var q = m.Position + drift;
            var w = wake ?? (_wakes[m.Id] = new Wake(m.Size));
            w.Size = m.Size;
            w.Head = (Q: q, Time: time);
            if (w.Fixed.IsEmpty || time - (((Vector3 Q, double Time))(object)w.Fixed.Last).Time >= Interval)
            {
                w.Fixed.Add((Q: q, Time: time));
                if (w.Fixed.Length > Points)
                {
                    w.Fixed.RemoveAt(0L);
                }
            }
        }
        foreach (var e in _wakes.Entries)
        {
            if (!seen.Contains(e.Key))
            {
                ((Wake)(object)e.Value).Head = null;
            }
        }
        _wakes.RemoveWhere((object _1, Wake w) => w.Fixed.Every(((Vector3 Q, double Time) p) => time - p.Time >= Heal));
    }

    public double _strength(double born, double time)
    {
        return 1L - D.Clamp((double)((time - born) / Heal), 0.0, 1.0);
    }

    /// <summary>
    /// Los tubos abiertos, de los más cercanos a [camera] a los más lejos
    /// (como mucho [maxSegments]).
    /// </summary>
    public DartList<(Vector4 A, Vector4 B, double Size)> Segments(Vector3 camera, double time)
    {
        var drift = CloudField.Wind * time;
        DartList<(double, (Vector4 A, Vector4 B, double Size))> all = new DartList<(double, (Vector4 A, Vector4 B, double Size))>();
        foreach (var w in _wakes.Values)
        {
            var pts = D.Build(new DartList<(Vector3 Q, double Time)>(), l1_ =>
            {
                l1_.AddAll(w.Fixed);
                if (w.Head is { } t2_) l1_.Add(t2_);
            });
            Vector4 at((Vector3 Q, double Time) p)
            {
                var x = p.Q - drift;
                return Vector4.Create(x.X, x.Y, x.Z, _strength(p.Time, time));
            }
            for (long i = 0; i + 1 < pts.Length; i++)
            {
                var a = at(pts[i]);
                var b = at(pts[i + 1]);
                if (a.W <= 0L && b.W <= 0L)
                {
                    continue;
                }
                (Vector4 A, Vector4 B, double Size) seg = (A: a, B: b, Size: w.Size);
                all.Add((_distance(camera, seg), seg));
            }
            if (pts.Length == 1)
            {
                var a = at((((Vector3 Q, double Time))(object)pts.First));
                if (a.W > 0L)
                {
                    (Vector4 A, Vector4 B, double Size) seg = (A: a, B: a, Size: w.Size);
                    all.Add((_distance(camera, seg), seg));
                }
            }
        }
        all.Sort(((double, (Vector4 A, Vector4 B, double Size)) x, (double, (Vector4 A, Vector4 B, double Size)) y) => D.Compare(x.Item1, y.Item1));
        return D.Build(new DartList<(Vector4 A, Vector4 B, double Size)>(), l3_ =>
        {
            foreach ((double, (Vector4 A, Vector4 B, double Size)) s in all.Take(MaxSegments))
            {
                l3_.Add(s.Item2);
            }
        });
    }

    public static double _distance(Vector3 p, (Vector4 A, Vector4 B, double Size) s)
    {
        var (d, _) = SegmentDistance(p, s.A.Xyz, s.B.Xyz);
        return d;
    }

    /// <summary>
    /// Distancia de [p] al tramo [a]–[b] y en qué parte del tramo cae (0 en
    /// [a], 1 en [b]).
    /// </summary>
    public static (double, double) SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        double len2 = ab.Length2;
        double t = (len2 < 1e-6) ? 0.0 : D.Clamp((double)((p - a).Dot(ab) / len2), 0.0, 1.0);
        return ((a + (ab * t)).DistanceTo(p), t);
    }

    /// <summary>
    /// Radio del hueco con fuerza [s]: el primer 1,6 s se abre de golpe
    /// (hasta 1,5 veces) y luego se cierra despacio.
    /// </summary>
    public static double Radius(double s, double size)
    {
        return BaseRadius * size * System.Math.Sqrt(s) * (1L + 0.5 * _smoothstep(0.8, 1.0, s));
    }

    /// <summary>Cuánto sube el centro del hueco en el ¡pum! (fracción del radio).</summary>
    public static double Lift(double s)
    {
        return 0.3 * _smoothstep(0.8, 1.0, s);
    }

    /// <summary>
    /// Cuánta nube queda en [p] (1 intacta, 0 hueco) y cuánto se amontona
    /// en el borde ([rim], 0..1). [up] es la vertical local.
    /// </summary>
    public static (double, double) Carve(Vector3 p, Vector3 up, DartList<(Vector4 A, Vector4 B, double Size)> segments)
    {
        double keep = 1.0;
        double rim = 0.0;
        foreach ((Vector4 A, Vector4 B, double Size) s in segments)
        {
            var (_, t) = SegmentDistance(p, s.A.Xyz, s.B.Xyz);
            double w = s.A.W + (s.B.W - s.A.W) * t;
            if (w <= 0L)
            {
                continue;
            }
            double r = Radius(w, s.Size);
            // El ¡pum! empuja hacia arriba: el hueco se corre a la vertical.
            var c = s.A.Xyz + ((s.B.Xyz - s.A.Xyz) * t) + (up * (r * Lift(w)));
            double d = c.DistanceTo(p);
            keep *= _smoothstep(r * 0.45, r, d);
            rim = System.Math.Max(rim, w * _smoothstep(r * 0.7, r, d) * _smoothstep(r * 1.5, r, d));
        }
        return (keep, rim);
    }

    /// <summary>
    /// Una esfera que envuelve todos los tubos (xyz centro, w radio; 0 si no
    /// hay): los pasos del rayo fuera de ella no miran los tubos.
    /// </summary>
    public static Vector4 Bounds(DartList<(Vector4 A, Vector4 B, double Size)> segments)
    {
        if (segments.IsEmpty)
        {
            return new Vector4(default(Vector4.CtorZero));
        }
        var lo = Vector3.All(DartDouble.Infinity);
        var hi = -lo;
        double pad = 0.0;
        foreach ((Vector4 A, Vector4 B, double Size) s in segments)
        {
            foreach (var v in DartList<Vector3>.Of(new Vector3[] { s.A.Xyz, s.B.Xyz }))
            {
                Vector3.Min(lo, v, lo);
                Vector3.Max(hi, v, hi);
            }
            pad = System.Math.Max(pad, Radius(1.0, s.Size) * 1.6);
        }
        var c = (lo + hi) * 0.5;
        return Vector4.Create(c.X, c.Y, c.Z, lo.DistanceTo(hi) * 0.5 + pad);
    }

    public static double _smoothstep(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}

public partial class Wake
{
    public double Size;
    public readonly DartList<(Vector3 Q, double Time)> Fixed = new DartList<(Vector3 Q, double Time)>();
    public (Vector3 Q, double Time)? Head;

    public Wake(double size)
    {
        this.Size = size;
    }
}
