// Traducido de features/loop/domain/beam_gate.dart.
#nullable disable
namespace Worldloom.Features.Loop.Domain;


/// <summary>
/// El rayo dorado de un santuario despierto es la puerta de su carrera
/// (`coop_loop.md` §3.1, desde 2026-12-07): cruzarlo volando la larga,
/// en vez de la C (que ahora agacha). Dart puro.
/// </summary>
public static partial class BeamGate
{
    /// <summary>Radio para cruzarlo (u): el rayo mide 2; se perdona un poco.</summary>
    public const double Radius = 4.0;
    /// <summary>Alto del rayo sobre el pedestal (u).</summary>
    public const double Top = 140.0;
    /// <summary>Por debajo de esto no cuenta (caminando junto al pedestal no larga).</summary>
    public const double Bottom = 3.0;
    /// <summary>Lejos del eje para volver a armarse tras usarlo (u).</summary>
    public const double Rearm = 30.0;

    /// <summary>Si el tramo de [from] a [to] cruza el rayo que sube desde [base].</summary>
    public static bool Crossed(Vector3 @base, Vector3 from, Vector3 to)
    {
        var up = @base.Normalized();
        // Muestras sobre el tramo (cuadro a cuadro es corto: 6 bastan).
        for (long i = 0; i <= 6; i++)
        {
            var p = from + ((to - from) * ((double)i / 6));
            var rel = p - @base;
            double h = rel.Dot(up);
            if (h < Bottom || h > Top)
            {
                continue;
            }
            var side = rel - (up * h);
            if (side.Length2 <= Radius * Radius)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Distancia horizontal de [p] al eje del rayo de [base].</summary>
    public static double OffAxis(Vector3 @base, Vector3 p)
    {
        var up = @base.Normalized();
        var rel = p - @base;
        return (rel - (up * rel.Dot(up))).Length;
    }
}
