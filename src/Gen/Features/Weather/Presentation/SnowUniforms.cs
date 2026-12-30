// Traducido de features/weather/presentation/snow_uniforms.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// Los uniformes de la nieve de `terrain.fmat` (`clima.md` §10.8): la
/// nieve fresca y los tramos de huellas, relativos al origen del moteado
/// (`pattern_origin`, la cámara redondeada a 64 u: números chicos en el
/// shader). Se arman una vez por cuadro y se copian a cada material que
/// usa `terrain.fmat` solo si cambiaron.
/// </summary>
public partial class SnowUniforms
{
    public readonly Vector4 Snow = Vector4.Create(0.0, WeatherField.NoSnowLine, 12500.0, 0.0);
    public readonly Vector4 Box = new Vector4(default(Vector4.CtorZero));
    public readonly DartList<Vector4> A = DartList<Vector4>.Generate(SnowTrails.Capacity, (long _1) => new Vector4(default(Vector4.CtorZero)));
    public readonly DartList<Vector4> B = DartList<Vector4>.Generate(SnowTrails.Capacity, (long _1) => new Vector4(default(Vector4.CtorZero)));
    /// <summary>Sube cada vez que algo cambia.</summary>
    public long Version = 0;
    public readonly DartExpando<long> _applied = new DartExpando<long>();

    /// <summary>
    /// Arma los uniformes: nieve [cover] sobre la cota [line] (u sobre el mar
    /// de radio [sea]), [falling] nieve que cae, y los tramos de [trails]
    /// con su frescura al tiempo [time], relativos a [origin].
    /// </summary>
    public void Pack(double cover, double line, double sea, double falling, SnowTrails trails, double time, Vector3 origin)
    {
        bool changed = System.Math.Abs((Snow.X - cover)) > 0.002 || System.Math.Abs((Snow.Y - line)) > 0.5 || (Snow.Z != sea) || System.Math.Abs((Snow.W - falling)) > 0.01;
        if (changed)
        {
            Snow.SetValues(cover, line, sea, falling);
        }
        // Sin nieve no hace falta mandar huellas (el shader no las mira).
        DartList<SnowTrail> list = (cover > 0.001 || trails.Trails.IsNotEmpty) ? trails.Trails : new DartList<SnowTrail>();
        var lo = Vector3.All(DartDouble.Infinity);
        var hi = Vector3.All(-DartDouble.Infinity);
        for (long i = 0; i < SnowTrails.Capacity; i++)
        {
            var na = A[i];
            var nb = B[i];
            if (i < list.Length)
            {
                var t = list[i];
                double fresh = SnowTrails.Freshness(t, time, snowing: falling);
                double ax = t.A.X - origin.X;
                double ay = t.A.Y - origin.Y;
                double az = t.A.Z - origin.Z;
                double bx = t.B.X - origin.X;
                double by = t.B.Y - origin.Y;
                double bz = t.B.Z - origin.Z;
                if ((na.X != ax) || (na.Y != ay) || (na.Z != az) || (na.W != t.Width) || (nb.X != bx) || (nb.Y != by) || (nb.Z != bz) || System.Math.Abs((nb.W - fresh)) > 0.004)
                {
                    na.SetValues(ax, ay, az, t.Width);
                    nb.SetValues(bx, by, bz, fresh);
                    changed = true;
                }
                lo = Vector3.Create(_min(lo.X, ax, bx), _min(lo.Y, ay, by), _min(lo.Z, az, bz));
                hi = Vector3.Create(_max(hi.X, ax, bx), _max(hi.Y, ay, by), _max(hi.Z, az, bz));
            }
            else if (nb.W != 0)
            {
                nb.W = 0.0;
                changed = true;
            }
        }
        if (list.IsEmpty)
        {
            if (Box.W != 0)
            {
                Box.SetZero();
                changed = true;
            }
        }
        else
        {
            var c = (lo + hi) * 0.5;
            double r = (hi - lo).Length * 0.5 + 0.3;
            if (System.Math.Abs((Box.X - c.X)) > 1e-4 || System.Math.Abs((Box.Y - c.Y)) > 1e-4 || System.Math.Abs((Box.Z - c.Z)) > 1e-4 || System.Math.Abs((Box.W - r)) > 1e-4)
            {
                Box.SetValues(c.X, c.Y, c.Z, r);
                changed = true;
            }
        }
        if (changed)
        {
            Version++;
        }
    }

    /// <summary>
    /// Copia los uniformes a [m] (un material de `terrain.fmat`) si cambiaron
    /// desde la última vez.
    /// </summary>
    public void ApplyTo(PreprocessedMaterial m)
    {
        if (_applied.Get(m) == Version)
        {
            return;
        }
        _applied[m] = Version;
        // Solo `terrain.fmat` tiene la nieve: la granja y la obra usan
        // `scenery.fmat`, y escribirle un parámetro que no tiene lanza en
        // cada cuadro y congela el mundo (prueba del 2026-12-08).
        if (!m.Parameters.HasParameter("weather_snow"))
        {
            return;
        }
        var p = m.Parameters;
        p.SetVec4("weather_snow", Snow);
        p.SetVec4("trail_box", Box);
        for (long i = 0; i < SnowTrails.Capacity; i++)
        {
            p.SetVec4($"trail_a{i}", A[i]);
            p.SetVec4($"trail_b{i}", B[i]);
        }
    }

    public static double _min(double x, double y, double z)
    {
        return (x < y) ? ((x < z) ? x : z) : ((y < z) ? y : z);
    }

    public static double _max(double x, double y, double z)
    {
        return (x > y) ? ((x > z) ? x : z) : ((y > z) ? y : z);
    }
}
