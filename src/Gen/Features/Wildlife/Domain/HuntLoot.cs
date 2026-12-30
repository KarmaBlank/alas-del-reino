// Traducido de features/wildlife/domain/hunt_loot.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Dónde cae el botín de un animal cazado (dueño, 2026-12-13: «el loot
/// del animal no queda donde murió»). Antes iba directo a la mochila y lo
/// que no cabía caía a los pies del jugador. Ahora cae donde estaba el
/// cuerpo al morir, apoyado en el suelo de ahí (si murió en el aire, cae
/// al suelo de abajo; en el agua, a su superficie, donde flota).
/// </summary>
public static partial class HuntLoot
{
    /// <summary>
    /// Las piezas se reparten en un círculo de este radio (u) alrededor del
    /// cuerpo, para no apilarse.
    /// </summary>
    public const double Spread = 0.15;

    /// <summary>
    /// [count] lugares para el botín del cuerpo en [body]: sobre el suelo de
    /// cada dirección ([ground]: radio del suelo o del agua), en el plano
    /// del suelo y a ≤ [spread] u del cuerpo. El primero, justo debajo.
    /// </summary>
    public static DartList<Vector3> Spots(Vector3 body, long count, System.Func<Vector3, double> ground, long seed = 0)
    {
        var up = body.Normalized();
        var side = up.Cross(Vector3.Create(up.Y, -up.X, 0.3)).Normalized();
        var other = up.Cross(side);
        other.Normalize();
        DartList<Vector3> @out = new DartList<Vector3>();
        for (long i = 0; i < count; i++)
        {
            double a = (seed * 0.61803 + (i / System.Math.Max((double)1L, (double)count))) * 2L * System.Math.PI;
            double r = (i == 0) ? 0.0 : Spread;
            var p = body + (((side * System.Math.Cos(a)) + (other * System.Math.Sin(a))) * r);
            var d = p.Normalized();
            @out.Add(d * ground(d));
        }
        return @out;
    }
}
