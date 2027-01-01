#nullable disable
using System.Collections.Generic;
using Worldloom.Engine.VectorMath;
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Mount.Data;
using Worldloom.Features.Resources.Data;
using M = System.Math;
namespace Worldloom.Features.Combat.Data;

/// <summary>
/// La forma de lo que sale de la forja (`forja_y_hechizos.md` §2.5 y §2.6): la
/// misma cuenta da la malla de la mano, el ícono y el dibujo de la mesa.
/// </summary>
public static class ForgedMesh
{
    /// <summary>Un corte de la hoja a [Y] del puño: filo, línea del temple y lomo en X, y medio grosor.</summary>
    public readonly record struct Cut(double Y, double Edge, double Mid, double Spine, double Thick);

    const double Guard = 0.018;

    static Vector3 C(double r, double g, double b) => Vector3.Create(r, g, b);

    /// <summary>Cuerpo, sombra y filo de cada material.</summary>
    public static (Vector3 Body, Vector3 Dark, Vector3 Edge) Metal(ForgedBlade b) => b.Metal switch
    {
        0 => (C(0.74, 0.52, 0.3), C(0.56, 0.38, 0.2), C(0.9, 0.76, 0.56)),
        1 => (C(0.86, 0.81, 0.69), C(0.7, 0.64, 0.52), C(0.97, 0.94, 0.85)),
        2 => (C(0.76, 0.45, 0.27), C(0.54, 0.3, 0.17), C(0.98, 0.72, 0.5)),
        _ => (C(0.56, 0.6, 0.68), C(0.38, 0.42, 0.5), C(0.88, 0.93, 1.0)),
    };

    /// <summary>El color del forro y el de su sombra.</summary>
    public static (Vector3 Col, Vector3 Dark) Wrap(ForgedBlade b) => b.Wrap switch
    {
        0 => (C(0.36, 0.2, 0.1), C(0.27, 0.15, 0.07)),
        1 => (C(0.62, 0.44, 0.26), C(0.46, 0.31, 0.17)),
        _ => (C(0.2, 0.26, 0.4), C(0.86, 0.8, 0.64)),
    };

    /// <summary>
    /// El corte en [t] (0 en la guarda, 1 en la punta). La recta tiene filo a
    /// los dos lados y acaba al medio; la curva tiene uno solo, hacia −X, el
    /// lomo sigue un arco y la punta sube a buscarlo.
    /// </summary>
    public static Cut At(ForgedBlade b, double t)
    {
        double w = b.HalfWidth * (1 - 0.18 * t), y = Guard + b.BladeLength * t, thick = 0.0021 * (1 - 0.35 * t);
        double tip = M.Clamp((t - 0.86) / 0.14, 0, 1);
        if (b.Curve == 0)
        {
            w *= 1 - tip;
            return new(y, -w, 0, w, thick * (1 - 0.7 * tip));
        }
        double c = b.Bend * t * t, spine = c + w, edge = c - w;
        edge += (spine - edge) * tip * tip;
        return new(y, edge, edge + (spine - edge) * 0.36, spine, thick * (1 - 0.7 * tip));
    }

    public static MeshArrays Blade(ForgedBlade b)
    {
        var m = new MeshArrays();
        var (body, dark, edge) = Metal(b);
        // De tramo en tramo, un anillo de caras: filo, cuerpo y lomo.
        const int n = 14;
        List<Vector3> Ring(double t)
        {
            var c = At(b, t);
            Vector3 P(double x, double z) => Vector3.Create(x, -c.Y, z);
            return b.Curve == 0
                ? [P(c.Edge, 0), P(c.Edge * 0.66, c.Thick * 0.72), P(0, c.Thick), P(c.Spine * 0.66, c.Thick * 0.72), P(c.Spine, 0), P(c.Spine * 0.66, -c.Thick * 0.72), P(0, -c.Thick), P(c.Edge * 0.66, -c.Thick * 0.72)]
                : [P(c.Edge, 0), P(c.Mid, c.Thick * 0.8), P(c.Spine, c.Thick), P(c.Spine, -c.Thick), P(c.Mid, -c.Thick * 0.8)];
        }
        Vector3[] tones = b.Curve == 0 ? [edge, body, body * 0.9, edge, edge, body * 0.9, body, edge] : [edge, body, dark, body, edge];
        double Step(int i) => i <= 9 ? 0.86 * i / 9 : 0.86 + 0.14 * (i - 9) / (n - 9);
        var a = Ring(0);
        for (var i = 1; i <= n; i++)
        {
            var z = Ring(Step(i));
            var mid = At(b, (Step(i - 1) + Step(i)) / 2);
            var inside = Vector3.Create((mid.Edge + mid.Spine) / 2, -mid.Y, 0);
            for (var k = 0; k < a.Count; k++)
            {
                var q = (k + 1) % a.Count;
                Face(m, inside, a[k], a[q], z[q], z[k], tones[k]);
            }
            a = z;
        }
        Hilt(m, b, body, dark);
        return m;
    }

    /// <summary>Un cuadrado que mira hacia afuera de [inside].</summary>
    static void Face(MeshArrays m, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 col)
    {
        void T(Vector3 p, Vector3 q, Vector3 r)
        {
            var normal = (q - p).Cross(r - p);
            if (normal.Dot((p + q + r) * (1 / 3.0) - inside) >= 0) m.Tri(p, q, r, col, col, col);
            else m.Tri(p, r, q, col, col, col);
        }
        T(a, b, c);
        T(a, c, d);
    }

    static void Hilt(MeshArrays m, ForgedBlade b, Vector3 body, Vector3 dark)
    {
        double top = b.TwoHanded ? 0.038 : 0.013;
        var (col, colDark) = Wrap(b);
        Vector3 Y(double y) => Vector3.Create(0, y, 0);
        if (b.Wrap == 2)
        {
            // Tela trenzada: vueltas de un color y del otro.
            var turns = b.TwoHanded ? 9 : 5;
            for (var i = 0; i < turns; i++)
            {
                double y0 = top + (-0.012 - top) * i / turns, y1 = top + (-0.012 - top) * (i + 1) / turns;
                ResourceMeshes._prism(m, Y(y0), Y(y1), i % 2 == 0 ? 0.0045 : 0.0039, 6L, i % 2 == 0 ? col : colDark, i % 2 == 0 ? col * 0.8 : colDark * 0.85);
            }
        }
        else ResourceMeshes._prism(m, Y(top), Y(-0.012), 0.0043, 6L, col, colDark);
        ResourceMeshes._prism(m, Y(top), Y(top + 0.0045), 0.0056, 6L, dark, dark * 0.8);
        switch (b.Guard)
        {
            case 0:
                var w = M.Max(0.015, b.HalfWidth + 0.01);
                ResourceMeshes._box(m, Vector3.Create(-w, -Guard, -0.0046), Vector3.Create(w, -0.012, 0.0046), dark, dark: dark * 0.8, face: body * 0.85);
                break;
            case 1:
                ResourceMeshes._prism(m, Y(-0.0135), Y(-0.0168), M.Max(0.0135, b.HalfWidth + 0.006), 10L, dark, dark * 0.85, caps: body * 0.8);
                ResourceMeshes._prism(m, Y(-0.012), Y(-Guard), 0.0062, 6L, body, dark);
                break;
            default:
                ResourceMeshes._prism(m, Y(-0.012), Y(-Guard), 0.0052, 6L, dark, dark * 0.8);
                break;
        }
    }

    // ── Escudos ────────────────────────────────────────────────────────

    /// <summary>El borde del escudo en [x] (−1 a 1 de medio ancho): de dónde a dónde va, y el medio ancho.</summary>
    public static (double Low, double High, double Half) Rim(ShieldShape s, double x)
    {
        double a = M.Abs(x), round = M.Sqrt(M.Max(0, 1 - x * x));
        return s switch
        {
            ShieldShape.Buckler => (-0.034 * round, 0.034 * round, 0.034),
            // Arriba, un arco; abajo, los dos lados bajan hasta la punta.
            ShieldShape.Kite => (-0.088 * M.Pow(1 - a, 0.62), 0.03 + 0.024 * round, 0.043),
            ShieldShape.Tower => (-0.076 + 0.012 * M.Pow(a, 6), 0.068 + 0.008 * round - 0.004 * M.Pow(a, 6), 0.046),
            _ => (-0.05 * round, 0.05 * round, 0.05),
        };
    }

    /// <summary>Cuánto se comba hacia atrás en [x]: la torre abraza, los demás apenas.</summary>
    static double Bow(ShieldShape s, double x) => -(s switch { ShieldShape.Tower => 0.02, ShieldShape.Kite => 0.011, _ => 0.004 }) * x * x;

    /// <summary>El escudo [s], plano en XY con la cara hacia +Z y el agarre en el origen, como el redondo de siempre.</summary>
    public static MeshArrays Shield(ShieldShape s)
    {
        if (s is ShieldShape.None or ShieldShape.Round) return ResourceMeshes.Shield();
        var m = new MeshArrays();
        Vector3 metal = C(0.74, 0.76, 0.8), metalDark = C(0.52, 0.54, 0.6), wood = C(0.78, 0.6, 0.38), leather = C(0.36, 0.2, 0.1);
        // El borde de metal, apenas más grande y más delgado que las tablas.
        Slab(m, s, 1.09, 0.0032, _ => metalDark, metal);
        var planks = s == ShieldShape.Buckler ? 3 : 4;
        Slab(m, s, 1, 0.0042, x => wood * ((int)M.Floor((x + 1) / 2 * planks * 0.9999) % 2 == 0 ? 1.0 : 0.86), wood * 0.7);
        if (s == ShieldShape.Tower)
        {
            foreach (var y in new[] { 0.045, -0.05 })
                for (var i = 0; i < 6; i++) Band(m, s, -1 + i / 3.0, -1 + (i + 1) / 3.0, y, 0.0045, metal, metalDark);
        }
        if (s == ShieldShape.Kite)
            ResourceMeshes._box(m, Vector3.Create(-0.0035, -0.08, 0.0036), Vector3.Create(0.0035, 0.052, 0.0062), metal, dark: metalDark, face: metal);
        var boss = s == ShieldShape.Buckler ? 0.0145 : 0.0125;
        ResourceMeshes._prism(m, Vector3.Create(0, 0, 0.003), Vector3.Create(0, 0, 0.0095), boss, 8L, metal, metalDark, caps: metal);
        ResourceMeshes._prism(m, Vector3.Create(0, 0, 0.0095), Vector3.Create(0, 0, 0.014), boss * 0.55, 8L, metal, metalDark, caps: metal);
        ResourceMeshes._box(m, Vector3.Create(-0.014, -0.0045, -0.0075), Vector3.Create(0.014, 0.0045, -0.004), leather, face: leather);
        return m;
    }

    static void Band(MeshArrays m, ShieldShape s, double x0, double x1, double y, double half, Vector3 col, Vector3 dark)
    {
        var w = Rim(s, 0).Half;
        Vector3 P(double x, double yy, double z) => Vector3.Create(x * w, yy, Bow(s, x) + z);
        var inside = P((x0 + x1) / 2, y, 0);
        Face(m, inside, P(x0, y - half, 0.0062), P(x1, y - half, 0.0062), P(x1, y + half, 0.0062), P(x0, y + half, 0.0062), col);
        Face(m, inside, P(x0, y + half, 0.0062), P(x1, y + half, 0.0062), P(x1, y + half, 0.003), P(x0, y + half, 0.003), dark);
        Face(m, inside, P(x0, y - half, 0.0062), P(x1, y - half, 0.0062), P(x1, y - half, 0.003), P(x0, y - half, 0.003), dark);
    }

    /// <summary>Una tabla con la forma del escudo por [grow], de grosor 2·[half]: frente, espalda y canto.</summary>
    static void Slab(MeshArrays m, ShieldShape s, double grow, double half, System.Func<double, Vector3> face, Vector3 side)
    {
        const int n = 16;
        Vector3 P(double x, bool high, double z)
        {
            var r = Rim(s, x);
            return Vector3.Create(x * r.Half * grow, (high ? r.High : r.Low) * grow, Bow(s, x) + z);
        }
        // Más juntos hacia los costados, donde el borde dobla.
        double X(int i) => M.Sin((i / (double)n - 0.5) * M.PI);
        for (var i = 0; i < n; i++)
        {
            double x0 = X(i), x1 = X(i + 1), xm = (x0 + x1) / 2;
            var r = Rim(s, xm);
            var inside = Vector3.Create(xm * r.Half * grow, (r.High + r.Low) / 2 * grow, Bow(s, xm));
            foreach (var z in new[] { half, -half })
                Face(m, inside, P(x0, false, z), P(x1, false, z), P(x1, true, z), P(x0, true, z), z > 0 ? face(xm) : face(xm) * 0.8);
            foreach (var high in new[] { false, true })
                Face(m, inside, P(x0, high, -half), P(x1, high, -half), P(x1, high, half), P(x0, high, half), side);
        }
        foreach (var x in new[] { -1.0, 1.0 })
            Face(m, Vector3.Create(0, 0, 0), P(x, false, -half), P(x, true, -half), P(x, true, half), P(x, false, half), side);
    }

    /// <summary>Lo que está tirado en el suelo: acostado, con el escudo al lado.</summary>
    public static MeshArrays Lying(ForgedBlade b)
    {
        var m = new MeshArrays();
        var flat = Matrix4.Translation(Vector3.Create(0, 0.006, -(b.BladeLength + 0.018) / 2));
        flat.RotateX(-M.PI / 2);
        m.AddAll(Blade(b), flat);
        if (b.Shield != ShieldShape.None)
        {
            var by = Matrix4.Translation(Vector3.Create(0.055, 0.012, 0));
            by.RotateX(-M.PI / 2);
            m.AddAll(Shield(b.Shield), by);
        }
        return m;
    }
}
