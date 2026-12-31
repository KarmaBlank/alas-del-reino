#nullable disable
using Worldloom.Features.Cooking.Domain;
using Worldloom.Features.Mount.Data;
namespace Worldloom.Features.Resources.Data;

/// <summary>
/// La comida en la mano y en el suelo (`primera_persona.md` §13): lo asado va
/// en un palo y lo de olla en un cuenco, del color del plato. Antes todo plato
/// caía en el guijarro de respaldo: parecía que comías una piedra.
/// </summary>
public static class FoodMesh
{
    static Vector3 Rgb(long c) => Vector3.Create(Lin((c >> 16) & 255), Lin((c >> 8) & 255), Lin(c & 255));
    // De color de pantalla a luz, como piden las mallas.
    static double Lin(long v) => System.Math.Pow(v / 255.0, 2.2);

    /// <summary>
    /// El plato [id], o null si no es un plato. [up]: hacia dónde va la comida
    /// en Y (−1 en la mano, donde la punta de lo que se agarra es −Y).
    /// </summary>
    public static MeshArrays Dish(string id, int up)
    {
        if (Dishes.OfItem(id) is not { } d) return null;
        var c = Rgb(d.Item1.Color);
        if (d.Item2 == DishGrade.Burnt) c = c * 0.4 + Vector3.Create(0.16, 0.12, 0.09) * 0.6;
        var wood = Vector3.Create(0.62, 0.44, 0.26);
        var m = new MeshArrays();
        if (d.Item1.Method == CookMethod.Skewer)
        {
            // El palo y tres bocados, cada uno algo más chico y tostado en los bordes.
            Lathe(m, new[] { (0.0022, -0.014 * up), (0.0022, 0.066 * up), (0.0, 0.072 * up) }, wood, wood * 0.7, up);
            for (var k = 0; k < 3; k++)
            {
                double y = 0.024 + k * 0.0165, r = 0.0115 - k * 0.0012;
                Lathe(m, new[] { (0.0, y * up), (r * 0.8, (y + 0.002) * up), (r, (y + 0.0075) * up), (r * 0.75, (y + 0.013) * up), (0.0, (y + 0.015) * up) }, c, c * 0.62, up, k * 0.5);
            }
            return m;
        }
        // Un cuenco facetado, y la comida abombada adentro.
        Lathe(m, new[] { (0.0, 0.004 * up), (0.011, 0.004 * up), (0.021, 0.013 * up), (0.024, 0.024 * up), (0.0215, 0.024 * up), (0.019, 0.019 * up) }, wood, wood * 0.65, up);
        Lathe(m, new[] { (0.0205, 0.0205 * up), (0.013, 0.0245 * up), (0.0, 0.026 * up) }, c, c * 0.75, up, 0.4);
        return m;
    }

    /// <summary>Gira el perfil (radio, altura) alrededor de Y en 8 caras.</summary>
    static void Lathe(MeshArrays m, (double R, double Y)[] p, Vector3 light, Vector3 dark, int up, double turn = 0)
    {
        const int n = 8;
        Vector3 At((double R, double Y) q, int k)
        {
            var a = turn + k * 2 * System.Math.PI / n;
            return Vector3.Create(q.R * System.Math.Cos(a), q.Y, up * q.R * System.Math.Sin(a));
        }
        for (var i = 0; i + 1 < p.Length; i++)
            for (var k = 0; k < n; k++)
            {
                var shade = k % 2 == 0 ? light : light * 0.8 + dark * 0.2;
                Vector3 a = At(p[i], k), b = At(p[i + 1], k), c = At(p[i + 1], k + 1), d = At(p[i], k + 1);
                m.Tri(a, b, c, dark, shade, shade);
                m.Tri(a, c, d, dark, shade, dark);
            }
    }
}
