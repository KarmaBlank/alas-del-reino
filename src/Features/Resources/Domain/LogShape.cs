#nullable disable
namespace Worldloom.Features.Resources.Domain;

/// <summary>
/// El tronco caído de cada especie (`recursos.md` §5.11.7): cuánto del radio
/// que dice el árbol se ve en el corte y en la punta del fuste. Medido sobre
/// las mallas en pie (`Pruebas.exe --troncos`); lo cuida `LogShapeTest.cs`.
/// </summary>
public static class LogShape
{
    /// <summary>[species]: la de `ResourceNode` (0 pino, 1 bosque alto, 2 roble, 4 abedul, 5 sauce).</summary>
    public static (double Foot, double Top) Of(long species) => species switch
    {
        0 => (0.76, 0.27),
        1 => (0.83, 0.83),
        2 => (0.90, 0.70),
        4 => (0.83, 0.82),
        5 => (0.93, 0.83),
        _ => (1.0, 1.0),
    };

    /// <summary>El color medio de su corteza; null si no se sabe la especie.</summary>
    public static Vector3 Bark(long species) => species switch
    {
        0 => Vector3.Create(0.35, 0.22, 0.14),
        1 => Vector3.Create(0.31, 0.12, 0.07),
        2 => Vector3.Create(0.21, 0.13, 0.09),
        4 => Vector3.Create(0.70, 0.68, 0.63),
        5 => Vector3.Create(0.30, 0.15, 0.08),
        _ => null,
    };
}
