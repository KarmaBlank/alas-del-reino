// Traducido de features/flight/domain/spawn_point.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;

public static partial class SpawnPointLib
{

    /// <summary>
    /// Busca dónde aparecer: tierra firme baja (prados, no montaña ni agua),
    /// cerca de [preferred] para empezar de día. Determinista por [seed], así
    /// todos los amigos aparecen en el mismo lugar. [accept] puede pedir más
    /// (p. ej., que sea el continente de inicio, `worldgen.md` §11).
    /// </summary>
    public static Vector3 FindSpawnDirection(System.Func<Vector3, double> elevationAt, Vector3 preferred, long seed, double coneRadians = 0.9, System.Func<Vector3, bool> accept = null)
    {
        var rng = new DartRandom(seed);
        var @base = preferred.Normalized();
        // Dos ejes perpendiculares a la dirección preferida.
        Vector3 helper = (System.Math.Abs(@base.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var a = @base.Cross(helper);
        a.Normalize();
        var b = @base.Cross(a);
        b.Normalize();
        for (long i = 0; i < 2000; i++)
        {
            // Cono que se abre a medida que se intenta (primero lo más cercano).
            double spread = coneRadians * System.Math.Min(1.0, ((double)i / 300) + 0.05);
            double angle = rng.NextDouble() * 2L * System.Math.PI;
            double dist = rng.NextDouble() * spread;
            var d = ((@base * System.Math.Cos(dist)) + (((a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle))) * System.Math.Sin(dist))).Normalized();
            double e = elevationAt(d);
            if (e > 0.04 && e < 0.3 && ((accept is null) || accept(d)))
            {
                return d;
            }
        }
        return @base;
    }
}
