#nullable disable
using V = System.Numerics.Vector3;
using Q = System.Numerics.Quaternion;
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// Las nubes del planeta (`clouds.md` §19): dónde está cada una, de qué tamaño y cómo
/// de cargada. No hay otras: la que se ve a lo lejos está ahí, y volando se llega a
/// ella. Todo sale de la semilla, la hora y el clima del lugar: en coop son las mismas.
/// </summary>
public sealed class SkyClouds
{
    /// <summary>Lugares donde puede crecer una, en todo el planeta (uno cada ~840 u).</summary>
    const int Spots = 2800;
    /// <summary>Hasta dónde se dibujan (u); desde [Full], enteras.</summary>
    public const double Last = 4900, Full = 4000;
    /// <summary>Lo más que se dibuja a la vez.</summary>
    public const int Most = 96;
    /// <summary>A qué velocidad las lleva el viento (u/s).</summary>
    public const double Pace = 3.4;

    /// <summary>Una nube: dónde nace (sin el viento), altura de la panza sobre el mar, tamaño, forma, cuánto creció (0–1) y cuán cargada está.</summary>
    public readonly record struct One(int Spot, V Home, V Side, float Base, float Size, int Shape, float Grown, float Charge);
    /// <summary>La misma, ya puesta: su pie y hacia dónde va su ancho.</summary>
    public readonly record struct Put(V At, V Side, One Cloud);

    readonly V[] _spots = new V[Spots];
    readonly long _seed;
    readonly double _sea;
    // El viento sopla siempre igual (`CloudField.Wind`): el cielo entero gira muy despacio.
    static readonly V Axis = V.Normalize(new V(-1.1f, 0, 3.2f));

    public SkyClouds(long seed, double sea)
    {
        (_seed, _sea) = (seed, sea);
        for (var i = 0; i < Spots; i++)
        {
            double y = 1 - (i + 0.5) * 2 / Spots, a = i * 2.399963229728653 + Hash(seed, 7), r = System.Math.Sqrt(1 - y * y);
            _spots[i] = V.Normalize(new V((float)(r * System.Math.Cos(a)), (float)y, (float)(r * System.Math.Sin(a)))
                + new V((float)Hash(seed + i, 1) - .5f, (float)Hash(seed + i, 2) - .5f, (float)Hash(seed + i, 3) - .5f) * 0.07f);
        }
    }

    static double Hash(long a, long b)
    {
        var h = unchecked((ulong)a * 0x9E3779B97F4A7C15UL ^ (ulong)b * 0xC2B2AE3D27D4EB4FUL);
        h = unchecked((h ^ (h >> 31)) * 0xD6E8FEB86659FD93UL);
        return ((h ^ (h >> 32)) & 0xffffffff) / 4294967296.0;
    }

    static double Smooth(double a, double b, double x)
    {
        var t = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    Q Turn(double time) => Q.CreateFromAxisAngle(Axis, (float)System.Math.IEEERemainder(time * Pace / _sea, 2 * System.Math.PI));

    /// <summary>Qué parte de los lugares tiene nube con el aire así de cargado (bajo cero: el cielo abierto sobre las montañas grandes).</summary>
    public static double Share(double charge) => charge < 0 ? 0.64 + 0.56 * charge : 0.64 + 0.48 * Smooth(0.1, 0.72, charge);

    /// <summary>Las que hay alrededor de [eye] a la hora [time], de la más cercana a la más lejana. [charge]: cuán cargado está el aire ahí.</summary>
    public List<One> Around(V eye, double time, System.Func<V, double> charge)
    {
        var turn = Turn(time);
        var up = V.Normalize(eye);
        var home = V.Transform(up, Q.Conjugate(turn));
        double near = System.Math.Cos(Last / _sea);
        // Los lugares van en orden de alto: se miran solo los de esta franja.
        double span = Last / _sea + 0.05;
        int from = System.Math.Max(0, (int)((1 - System.Math.Min(1, home.Y + span)) * Spots / 2)), to = System.Math.Min(Spots - 1, (int)((1 - System.Math.Max(-1, home.Y - span)) * Spots / 2) + 1);
        var list = new List<(double Far, One One)>();
        for (var i = from; i <= to; i++)
        {
            var d = _spots[i];
            if (V.Dot(d, home) < near) continue;
            // Cada lugar vive a su ritmo: crece, dura y se deshace (18 a 30 min). Cuando vuelve, es otra.
            double period = 1080 + 720 * Hash(_seed + i, 4), turns = time / period + Hash(_seed + i, 5);
            var life = (long)System.Math.Floor(turns);
            var age = turns - life;
            var rank = Hash(_seed + i, 100 + life);
            if (rank > 1.13) continue;
            var load = charge(V.Transform(d, turn) * (float)_sea);
            var grown = Smooth(0, 0.14, age) * Smooth(1, 0.86, age) * Smooth(0, 0.13, Share(load) - rank);
            if (grown < 0.01) continue;
            var big = Hash(_seed + i, 200 + life);
            var high = Hash(_seed + i, 600 + life) < 0.2;
            double storm = Smooth(0.45, 0.8, load);
            var size = high ? 130 + 170 * big : 200 + 790 * big * big;
            size += (System.Math.Max(size, 900 + 300 * big) - size) * storm;
            double foot = high ? 400 + 190 * Hash(_seed + i, 700 + life) : 190 + 110 * Hash(_seed + i, 700 + life) + 0.08 * size;
            foot += (130 + 60 * Hash(_seed + i, 700 + life) - foot) * storm;
            // Las chicas son bajas y anchas; las torres, de las grandes para arriba.
            var pick = Hash(_seed + i, 400 + life);
            var shape = size < 300 ? pick < 0.6 ? 3 : 2 : pick < 0.34 ? 0 : pick < 0.7 ? 1 : 2;
            var a = Hash(_seed + i, 500 + life) * 2 * System.Math.PI;
            var side = V.Normalize(V.Cross(d, System.Math.Abs(d.Y) < 0.9f ? V.UnitY : V.UnitX));
            side = side * (float)System.Math.Cos(a) + V.Cross(d, side) * (float)System.Math.Sin(a);
            double far = System.Math.Acos(System.Math.Clamp(V.Dot(d, home), -1, 1)) * _sea;
            grown *= Smooth(Last, Full, far);
            if (grown < 0.01) continue;
            list.Add((far, new(i, d, side, (float)foot, (float)size, shape, (float)grown, (float)load)));
        }
        list.Sort(static (p, q) => p.Far.CompareTo(q.Far));
        if (list.Count > Most) list.RemoveRange(Most, list.Count - Most);
        return list.ConvertAll(static p => p.One);
    }

    /// <summary>Dónde está [c] a la hora [time].</summary>
    public Put At(in One c, double time) => At(c, Turn(time));
    Put At(in One c, Q turn) => new(V.Transform(c.Home, turn) * (float)(_sea + c.Base), V.Transform(c.Side, turn), c);
    public void Place(List<One> clouds, double time, List<Put> to)
    {
        var turn = Turn(time);
        to.Clear();
        foreach (var c in clouds) to.Add(At(c, turn));
    }

    /// <summary>Lo que se encoge una nube que todavía no creció (en su espacio).</summary>
    public const float Shrink = 0.1f;

    /// <summary>A cuánto (u) de la orilla de la nube más cercana está [p]: negativo, adentro.</summary>
    public static double Edge(CloudShapes.Baked shapes, List<Put> clouds, V p)
    {
        double best = 1e9;
        if (shapes is null) return best;
        foreach (var c in clouds)
        {
            var o = p - c.At;
            var s = c.Cloud.Size;
            if (o.LengthSquared() > s * s * 3.6f) continue;
            var up = V.Normalize(c.At);
            var q = new V(V.Dot(o, c.Side), V.Dot(o, up), V.Dot(o, V.Cross(c.Side, up))) / s;
            best = System.Math.Min(best, (CloudShapes.At(shapes, c.Cloud.Shape, q) + (1 - c.Cloud.Grown) * Shrink) * s);
        }
        return best;
    }
}
