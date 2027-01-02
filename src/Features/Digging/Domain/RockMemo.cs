#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// La roca para las criaturas que andan bajo tierra (`mazmorras_v2.md` §12.5):
/// recuerda la densidad en una rejilla de [Cell] u y entre medio interpola. Una
/// que pelea pregunta miles de veces por cuadro en los mismos pocos metros, y veinte
/// animales junto a un hoyo, unas 25 000 por segundo (`rendimiento.md` §12.4).
/// </summary>
public sealed class RockMemo
{
    public const double Cell = 0.25;
    /// <summary>Los puntos que guarda antes de empezar de nuevo (~2 cámaras).</summary>
    public const int Most = 260_000;
    readonly Dictionary<(int, int, int), float> _at = new();
    long _version = -1;
    public int Count => _at.Count;

    /// <summary>
    /// El suelo bajo [from] en [dir], como [DigOps.SurfaceBelow] pero con un tercio de las
    /// preguntas: entre puntos de la rejilla la roca cambia parejo, así que se baja de a 0,1 u
    /// y el cruce sale por regla de tres, sin partir el tramo doce veces.
    /// </summary>
    public double? Below(Vector3 dir, double from, double floor, long version, System.Func<Vector3, double> exact)
    {
        double at(double r) => At(dir * r, version, exact);
        double high = from, air = at(from);
        if (air > 0) return DigOps.SurfaceBelow(at, from, floor);
        while (high > floor)
        {
            double low = high - System.Math.Max(0.1, -air * 0.4), rock = at(low);
            if (rock <= 0) { high = low; air = rock; continue; }
            for (int k = 0; k < 5; k++)
            {
                // Regla de tres, sin pegarse a una punta.
                double t = System.Math.Clamp(rock / (rock - air), 0.05, 0.95), mid = low + (high - low) * t, m = at(mid);
                if (System.Math.Abs(m) < 0.002) return mid;
                if (m > 0) { low = mid; rock = m; } else { high = mid; air = m; }
            }
            return (low + high) / 2;
        }
        return null;
    }

    /// <summary>La densidad en [p]; [exact] la da en un punto de la rejilla. Con otra [version] (se picó algo) olvida todo.</summary>
    public double At(Vector3 p, long version, System.Func<Vector3, double> exact)
    {
        if (version != _version || _at.Count > Most) { _at.Clear(); _version = version; }
        double x = p.X / Cell, y = p.Y / Cell, z = p.Z / Cell;
        int i = (int)System.Math.Floor(x), j = (int)System.Math.Floor(y), k = (int)System.Math.Floor(z);
        double u = x - i, v = y - j, w = z - k;
        double P(int a, int b, int c)
        {
            if (_at.TryGetValue((a, b, c), out float f)) return f;
            double d = exact(Vector3.Create(a * Cell, b * Cell, c * Cell));
            _at[(a, b, c)] = (float)d;
            return d;
        }
        double L(double a, double b, double t) => a + (b - a) * t;
        return L(L(L(P(i, j, k), P(i + 1, j, k), u), L(P(i, j + 1, k), P(i + 1, j + 1, k), u), v),
                 L(L(P(i, j, k + 1), P(i + 1, j, k + 1), u), L(P(i, j + 1, k + 1), P(i + 1, j + 1, k + 1), u), v), w);
    }
}
