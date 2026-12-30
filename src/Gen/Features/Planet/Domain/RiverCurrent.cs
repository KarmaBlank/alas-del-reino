// Traducido de features/planet/domain/river_current.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// La corriente de los ríos de la semilla (`water.md` §12.13,
/// `worldgen.md` §14): los cauces van por el cero de la rareza
/// (`TerrainSampler._height`), así que el río corre a lo largo de esa
/// línea (perpendicular a la pendiente de la rareza) y hacia donde baja la
/// continentalidad (al mar). Rápido al centro del cauce, quieto en la
/// orilla; cero fuera de los ríos (mar, lagos). Solo lee
/// [TerrainSampler.climate]: no cambia el terreno. Dart puro.
/// </summary>
public partial class RiverCurrent
{
    /// <summary>Rapidez al centro del cauce (u/s).</summary>
    public const double Speed = 0.9;
    /// <summary>Paso para medir las pendientes (u del mundo).</summary>
    public const double Step = 6.0;
    /// <summary>
    /// Más allá de esto, la orilla del cauce (`_height`: el fondo queda
    /// bajo el nivel del mar mientras |rareza| − ancho &lt; 2 / 22).
    /// </summary>
    public const double BankMargin = 0.09090909090909091;
    /// <summary>Tierra adentro (el mar y su plataforma no tienen corriente).</summary>
    public const double Inland = 0.02;
    public const double Cell = 1.5;
    public const long CacheMax = 8192;
    public readonly TerrainSampler Sampler;
    /// <summary>
    /// Lo ya medido, por cuadrito de [cell] u (cada medida nueva cuesta
    /// cinco `climate`: ~0,1 ms). Se vacía al llegar a [cacheMax].
    /// </summary>
    public readonly DartMap<(long, long, long), Vector3> _cache = new DartMap<(long, long, long), Vector3>();

    public RiverCurrent(TerrainSampler sampler)
    {
        this.Sampler = sampler;
    }

    /// <summary>
    /// El ancho del cauce en la rareza con la continentalidad [c] (igual que
    /// `_height`).
    /// </summary>
    public static double Width(double c)
    {
        return 0.024 + 0.024 * (1L - _smoothstep(0.0, 0.5, c));
    }

    /// <summary>
    /// La velocidad del agua del río en [p] (u/s, en el mundo y tangente a
    /// la esfera), o cero si ahí no hay río.
    /// </summary>
    public Vector3 At(Vector3 p)
    {
        (long, long, long) key = (D.Round((p.X / Cell)), D.Round((p.Y / Cell)), D.Round((p.Z / Cell)));
        var hit = _cache[key];
        if (hit is not null)
        {
            return hit.Clone();
        }
        if (_cache.Length >= CacheMax)
        {
            _cache.Clear();
        }
        var v = _measure(p);
        _cache[key] = v;
        return v.Clone();
    }

    public Vector3 _measure(Vector3 p)
    {
        double len = p.Length;
        if (len < 1e-9)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        var d = p / len;
        var c0 = Sampler.Climate(d.X, d.Y, d.Z, shapeOnly: true);
        if (c0.Continentalness < Inland)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        double reach = Width(c0.Continentalness) + BankMargin;
        double w = System.Math.Abs(c0.Weirdness) / reach;
        if (w >= 1L)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        // Ejes tangentes y pendientes por diferencias centradas.
        Vector3 helper = (System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = d.Cross(helper);
        e1.Normalize();
        var e2 = d.Cross(e1);
        e2.Normalize();
        double h = Step / Sampler.Config.Radius;
        (double, double) sample(Vector3 dir)
        {
            var q = dir.Normalized();
            var c = Sampler.Climate(q.X, q.Y, q.Z, shapeOnly: true);
            return (c.Weirdness, c.Continentalness);
        }
        var (w1p, c1p) = sample(d + (e1 * h));
        var (w1m, c1m) = sample(d - (e1 * h));
        var (w2p, c2p) = sample(d + (e2 * h));
        var (w2m, c2m) = sample(d - (e2 * h));
        var gw = (e1 * (w1p - w1m)) + (e2 * (w2p - w2m));
        var gc = (e1 * (c1p - c1m)) + (e2 * (c2p - c2m));
        return Flow(d, gw, gc, w);
    }

    /// <summary>
    /// La velocidad con el arriba [up], las pendientes de la rareza [gw] y
    /// de la continentalidad [gc] (tangentes) y lo lejos del centro del
    /// cauce [bank] (0 centro, 1 orilla).
    /// </summary>
    public static Vector3 Flow(Vector3 up, Vector3 gw, Vector3 gc, double bank)
    {
        if (gw.Length2 < 1e-24)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        var along = up.Cross(gw);
        along.Normalize();
        // Hacia el mar: donde baja la continentalidad.
        if (along.Dot(gc) > 0L)
        {
            along.Negate();
        }
        double k = 1L - _smoothstep(0.35, 1.0, bank);
        return along * (Speed * k);
    }

    public static double _smoothstep(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
