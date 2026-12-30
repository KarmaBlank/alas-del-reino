#nullable disable
namespace Worldloom.Features.Flight.Domain;

/// <summary>
/// El lugar que necesitan los ojos junto a la roca (`picar.md` §6): con la
/// vista de 1.ª persona a 100° y pantalla ancha, las esquinas del plano
/// cercano llegan a ~0,1 u; más cerca que eso cortan la pared y se ve a
/// través de ella.
/// </summary>
public static class EyeRoom
{
    public const double Room = 0.13;
    static readonly Vector3[] _ways = Ways();

    static Vector3[] Ways()
    {
        var to = new List<Vector3>();
        for (var x = -1; x <= 1; x++)
            for (var y = -1; y <= 1; y++)
                for (var z = -1; z <= 1; z++)
                    if (x != 0 || y != 0 || z != 0) to.Add(Vector3.Create(x, y, z).Normalized());
        return to.ToArray();
    }

    /// <summary>
    /// Cuánto correr el ojo que está en [eye] para que la roca ([rock]) quede
    /// a [Room]. Si ya está adentro, primero sale hacia atrás ([back], unitario).
    /// Entre dos paredes juntas queda al medio.
    /// </summary>
    public static Vector3 Push(Vector3 eye, Vector3 back, System.Func<Vector3, bool> rock)
    {
        var at = eye.Clone();
        for (var i = 1; i <= 12 && rock(at); i++) at = eye + back * (i * 0.04);
        if (rock(at)) return new Vector3(default(Vector3.CtorZero));
        for (var turn = 0; turn < 3; turn++)
        {
            var low = new Vector3(default(Vector3.CtorZero)); var high = new Vector3(default(Vector3.CtorZero));
            foreach (var w in _ways)
            {
                if (!rock(at + w * Room)) continue;
                double free = 0, full = Room;
                for (var i = 0; i < 5; i++) { var mid = (free + full) / 2; if (rock(at + w * mid)) full = mid; else free = mid; }
                var p = w * (free - Room);
                // Por eje, lo que más empuja a cada lado: varias direcciones
                // hacia la misma pared no suman de más.
                low = Vector3.Create(System.Math.Min(low.X, p.X), System.Math.Min(low.Y, p.Y), System.Math.Min(low.Z, p.Z));
                high = Vector3.Create(System.Math.Max(high.X, p.X), System.Math.Max(high.Y, p.Y), System.Math.Max(high.Z, p.Z));
            }
            var step = low + high;
            if (step.Length < 1e-4) break;
            var next = at + step;
            for (var i = 0; i < 4 && rock(next); i++) { step = step * 0.5; next = at + step; }
            if (rock(next)) break;
            at = next;
        }
        return at - eye;
    }
}
