// Traducido de features/farm/domain/farm_solids.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Lo que choca en la granja (`granja.md` §6.1). Dart puro.
///
/// La cerca del corral, sus comederos y el establo son piezas de la obra
/// (`PieceRecords.solids`); aquí van los comederos en el marco del corral
/// (para que el ganado los rodee), la gente y las criaturas que ayudan y
/// el alto del bancal de la huerta.
/// </summary>
public static partial class FarmSolids
{
    public const double _s = 0.77;
    public const double _k = 1.75;
    /// <summary>
    /// Comedero y bebedero al fondo del corral (la malla de `PieceMeshes`):
    /// rectángulos en coordenadas locales del corral, en u.
    /// </summary>
    public static readonly DartList<(double X0, double X1, double Z0, double Z1)> Troughs = DartList<(double X0, double X1, double Z0, double Z1)>.Unmodifiable(new (double X0, double X1, double Z0, double Z1)[]
    {
        (X0: ((-_s) + 0.06) * _k, X1: ((-_s) + 0.4) * _k, Z0: ((-_s) + 0.05) * _k, Z1: ((-_s) + 0.18) * _k),
        (X0: (_s - 0.36) * _k, X1: (_s - 0.06) * _k, Z0: ((-_s) + 0.05) * _k, Z1: ((-_s) + 0.16) * _k),
    });
    /// <summary>
    /// Cápsula de una persona contratada (de pie, ~0,5 u como el viajero y
    /// la gente de las aldeas, `VillageScale.k`) y de una
    /// criatura que ayuda, según su tamaño.
    /// </summary>
    public const double PersonRadius = 0.1;
    /// <summary>
    /// Cápsula de una persona contratada (de pie, ~0,5 u como el viajero y
    /// la gente de las aldeas, `VillageScale.k`) y de una
    /// criatura que ayuda, según su tamaño.
    /// </summary>
    public const double PersonHalf = 0.15;

    /// <summary>
    /// Saca el punto (x, z) del corral de los comederos, con [r] de margen
    /// (el ancho del animal): sale por el lado más cercano.
    /// </summary>
    public static (double, double) OutOfTroughs(double x, double z, double r)
    {
        foreach ((double X0, double X1, double Z0, double Z1) t in Troughs)
        {
            double x0 = t.X0 - r;
            double x1 = t.X1 + r;
            double z0 = t.Z0 - r;
            double z1 = t.Z1 + r;
            if (x <= x0 || x >= x1 || z <= z0 || z >= z1)
            {
                continue;
            }
            double dl = x - x0;
            double dr = x1 - x;
            double dn = z - z0;
            double df = z1 - z;
            double m = System.Math.Min(System.Math.Min(dl, dr), System.Math.Min(dn, df));
            if (m == dl)
            {
                x = x0;
            }
            else if (m == dr)
            {
                x = x1;
            }
            else if (m == dn)
            {
                z = z0;
            }
            else
            {
                z = z1;
            }
        }
        return (x, z);
    }

    public static double CreatureRadius(double size)
    {
        return 0.18 * D.Clamp((double)size, 0.5, 3.0);
    }

    /// <summary>
    /// Cápsulas paradas (`Obstacle`) sobre los puntos del suelo [feet], cada
    /// una con su radio.
    /// </summary>
    public static float[] Standing(IEnumerable<(Vector3 At, double Radius)> feet)
    {
        DartList<double> @out = new DartList<double>();
        foreach ((Vector3 At, double Radius) f in feet)
        {
            var up = f.At.Normalized();
            double half = (f.Radius < PersonRadius + 0.01) ? PersonHalf : 0.0;
            new Obstacle(f.At + (up * (f.Radius + half)), up, f.Radius, halfLength: half).WriteTo(@out);
        }
        return DartTyped.Float32ListFromList(@out);
    }
}
