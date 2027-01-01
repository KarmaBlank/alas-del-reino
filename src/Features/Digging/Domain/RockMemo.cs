#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// La roca para las criaturas que andan bajo tierra (`mazmorras_v2.md` §12.5):
/// recuerda la densidad en una rejilla de [Cell] u y entre medio interpola. Una
/// que pelea pregunta miles de veces por cuadro en los mismos pocos metros.
/// </summary>
public sealed class RockMemo
{
    public const double Cell = 0.25;
    /// <summary>Los puntos que guarda antes de empezar de nuevo (~2 cámaras).</summary>
    public const int Most = 260_000;
    readonly Dictionary<(int, int, int), float> _at = new();
    long _version = -1;
    public int Count => _at.Count;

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
