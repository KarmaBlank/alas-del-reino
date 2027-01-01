#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Mount.Data;
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Data;

/// <summary>
/// El almacén, los puestos, lo que se guarda y las herramientas
/// (`vida_y_economia.md` §13.3): todo con fórmulas, en medidas de modelo (persona de
/// 0,2), con x a la derecha, y arriba y +z al frente.
/// </summary>
public sealed class TownMeshes
{
    public readonly MeshArrays Store = new(), Embers = new();
    public readonly MeshArrays[] Spots = new MeshArrays[7], Units = new MeshArrays[TownState.Goods], Tools = new MeshArrays[7];
    /// <summary>Dónde va cada unidad de cada bien en el almacén: lugar y giro.</summary>
    public static readonly (double X, double Y, double Z, double Turn)[][] Piles = [Food(), Logs(), Stones(), Ores(), Rolls(), Rack()];
    /// <summary>La brasa de la fragua, en el marco del puesto.</summary>
    public static readonly Vector3 Fire = Vector3.Create(-0.1, 0.15, -0.08);

    static readonly Vector3 Wood = Rgb(0.30, 0.185, 0.095), Dark = Rgb(0.17, 0.105, 0.06), Cut = Rgb(0.56, 0.40, 0.22), Thatch = Rgb(0.46, 0.35, 0.15), Rock = Rgb(0.33, 0.325, 0.31),
        Pale = Rgb(0.50, 0.485, 0.45), Iron = Rgb(0.10, 0.105, 0.12), Ore = Rgb(0.52, 0.24, 0.11), Sack = Rgb(0.50, 0.38, 0.22), Grain = Rgb(0.66, 0.47, 0.14), Cloth = Rgb(0.42, 0.10, 0.08),
        Cream = Rgb(0.68, 0.60, 0.46), Blue = Rgb(0.10, 0.20, 0.34), Fish = Rgb(0.36, 0.43, 0.47), Green = Rgb(0.16, 0.30, 0.07), Soil = Rgb(0.13, 0.08, 0.045), Hot = Rgb(3.2, 0.9, 0.18);
    static Vector3 Rgb(double r, double g, double b) => Vector3.Create(r, g, b);
    static Vector3 P(double x, double y, double z) => Vector3.Create(x, y, z);

    public static double DeckY => 0.1;

    static (double, double, double, double)[] Logs()
    {
        var o = new List<(double, double, double, double)>();
        for (int r = 0; r < 4; r++) for (int n = 0; n < 5 - r; n++) o.Add((-0.235, DeckY + 0.023 + r * 0.039, -0.19 + (n + r * 0.5) * 0.046, 0.04 * M.Sin(n * 7 + r * 3)));
        return [.. o];
    }
    static (double, double, double, double)[] Stones()
    {
        var o = new List<(double, double, double, double)>();
        for (int y = 0; y < 3; y++) for (int z = 0; z < 2; z++) for (int x = 0; x < (y == 2 ? 1 : 2); x++) o.Add((0.0 + x * 0.075 + (y == 2 ? 0.037 : 0), DeckY + y * 0.045, -0.17 + z * 0.072, 0.16 * M.Sin(x * 5 + y * 3 + z * 9)));
        return [.. o];
    }
    static (double, double, double, double)[] Rolls()
    {
        var o = new List<(double, double, double, double)>();
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) o.Add((0.215 + x * 0.05, DeckY + 0.024 + y * 0.046, -0.14, 0));
        return [.. o];
    }
    static (double, double, double, double)[] Food()
    {
        var o = new List<(double, double, double, double)>();
        for (int n = 0; n < 9; n++) o.Add((-0.325 + n % 5 * 0.066 + (n > 4 ? 0.033 : 0), DeckY + (n > 4 ? 0.062 : 0), 0.13 + 0.012 * M.Sin(n * 4), n * 1.3));
        return [.. o];
    }
    static (double, double, double, double)[] Ores()
    {
        var o = new List<(double, double, double, double)>();
        for (int n = 0; n < 8; n++) o.Add((0.05 + n % 4 % 2 * 0.055 + (n > 3 ? 0.02 : 0), DeckY + n / 4 * 0.036, 0.07 + n % 4 / 2 * 0.055, n * 1.9));
        return [.. o];
    }
    static (double, double, double, double)[] Rack()
    {
        var o = new List<(double, double, double, double)>();
        for (int n = 0; n < 6; n++) o.Add((0.215 + n * 0.031, DeckY, 0.17, 0.1 * M.Sin(n * 5)));
        return [.. o];
    }

    // ── Formas ─────────────────────────────────────────────────────────
    static void Face(MeshArrays m, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 col)
    {
        if ((b - a).Cross(c - a).Dot((a + b + c) * (1 / 3.0) - inside) >= 0) m.Tri(a, b, c, col, col, col);
        else m.Tri(a, c, b, col, col, col);
    }

    static void Rod(MeshArrays m, Vector3 a, Vector3 b, double ra, double rb, Vector3 col, int n = 6, Vector3 end = null)
    {
        var d = (b - a).Normalized();
        var x = d.Cross(M.Abs(d.Y) < 0.8 ? P(0, 1, 0) : P(1, 0, 0)).Normalized();
        var y = d.Cross(x);
        var mid = (a + b) * 0.5;
        end ??= col;
        Vector3 At(Vector3 c, double r, int k) => c + x * (r * M.Cos((k + 0.5) * M.Tau / n)) + y * (r * M.Sin((k + 0.5) * M.Tau / n));
        for (int k = 0; k < n; k++)
        {
            Vector3 p = At(a, ra, k), q = At(a, ra, k + 1), r = At(b, rb, k), s = At(b, rb, k + 1);
            Face(m, mid, p, q, r, col); Face(m, mid, q, s, r, col);
            Face(m, mid, a, p, q, end); Face(m, mid, b, r, s, end);
        }
    }

    /// <summary>Una caja de centro [c]; [taper] achica la tapa.</summary>
    static void Box(MeshArrays m, Vector3 c, double w, double h, double d, Vector3 col, double taper = 1, double turn = 0)
    {
        double cs = M.Cos(turn), sn = M.Sin(turn);
        Vector3 V(int x, int y, int z) { double k = y > 0 ? taper : 1, a = x * w / 2 * k, b = z * d / 2 * k; return c + P(a * cs + b * sn, y * h / 2, b * cs - a * sn); }
        void Quad(Vector3 a, Vector3 b, Vector3 e, Vector3 f, Vector3 q) { Face(m, c, a, b, e, q); Face(m, c, a, e, f, q); }
        Quad(V(-1, 1, -1), V(1, 1, -1), V(1, 1, 1), V(-1, 1, 1), col * 1.08);
        Quad(V(-1, -1, -1), V(1, -1, -1), V(1, -1, 1), V(-1, -1, 1), col * 0.7);
        for (int s = -1; s <= 1; s += 2)
        {
            Quad(V(s, -1, -1), V(s, 1, -1), V(s, 1, 1), V(s, -1, 1), col * 0.95);
            Quad(V(-1, -1, s), V(-1, 1, s), V(1, 1, s), V(1, -1, s), col);
        }
    }

    /// <summary>Una piedra tosca: una esfera de pocas caras con bultos.</summary>
    static void Lump(MeshArrays m, Vector3 c, double rx, double ry, double rz, Vector3 col, int seed, double rough = 0.2)
    {
        const int U = 7, W = 4;
        Vector3 At(int i, int j)
        {
            i %= U;
            double a = i * M.Tau / U + j * 0.4, b = -M.PI / 2 + j * M.PI / W, q = 1 + rough * M.Sin(seed * 12.9 + (j is 0 or W ? 0 : i * 4.7) + j * 7.1);
            return c + P(M.Cos(a) * M.Cos(b) * rx * q, M.Sin(b) * ry * q, M.Sin(a) * M.Cos(b) * rz * q);
        }
        for (int j = 0; j < W; j++) for (int i = 0; i < U; i++)
        {
            var q = col * (0.9 + 0.16 * M.Sin(i * 2.3 + j * 5 + seed));
            Face(m, c, At(i, j), At(i + 1, j), At(i + 1, j + 1), q); Face(m, c, At(i, j), At(i + 1, j + 1), At(i, j + 1), q);
        }
    }

    public static TownMeshes Build()
    {
        var o = new TownMeshes();
        for (int n = 0; n < 7; n++) { o.Spots[n] = new(); o.Tools[n] = new(); }
        for (int n = 0; n < TownState.Goods; n++) o.Units[n] = new();
        o.Shed(); o.Things(); o.Stations(); o.Hands();
        return o;
    }

    // ── El almacén ─────────────────────────────────────────────────────
    void Shed()
    {
        var m = Store;
        // Tarima de tablas sobre patas que bajan hasta el suelo en ladera.
        for (int n = 0; n < 9; n++) Box(m, P(-0.36 + n * 0.09, 0.09, 0), 0.085, 0.02, 0.5, Wood * 1.35 * (0.92 + 0.12 * M.Sin(n * 3.7)));
        for (int z = -1; z <= 1; z += 2) Rod(m, P(-0.4, 0.066, z * 0.2), P(0.4, 0.066, z * 0.2), 0.018, 0.018, Dark);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) Rod(m, P(x * 0.37, -0.22, z * 0.21), P(x * 0.37, z < 0 ? 0.42 : 0.50, z * 0.21), 0.017, 0.014, Dark);
        for (int x = -1; x <= 1; x += 2) Rod(m, P(x * 0.37, 0.41, -0.27), P(x * 0.37, 0.505, 0.29), 0.012, 0.012, Dark);
        for (int z = -1; z <= 1; z += 2) Rod(m, P(-0.42, z < 0 ? 0.42 : 0.495, z * 0.21), P(0.42, z < 0 ? 0.42 : 0.495, z * 0.21), 0.012, 0.012, Dark);
        // Techo de paja a un agua, en hiladas que se montan.
        // Debajo, tablas enteras: no se ve el cielo entre la paja.
        for (int n = 0; n < 6; n++) Box(m, P(0, 0.424 + n * 0.0169, -0.25 + n * 0.1), 0.88, 0.012, 0.106, Wood * (0.9 + 0.05 * (n % 2)));
        for (int r = 0; r < 5; r++)
        {
            double z = -0.27 + r * 0.118, y = 0.428 + r * 0.02;
            for (int n = 0; n < 10; n++)
            {
                double x = -0.414 + n * 0.092, j = 0.008 * M.Sin(n * 5.3 + r * 2.9);
                Box(m, P(x, y + j + 0.018, z + j), 0.098, 0.03, 0.15, Thatch * (0.86 + 0.15 * M.Sin(n * 2.1 + r * 4.4)), 0.94);
            }
        }
        // El fondo de tablas y la repisa de las herramientas.
        for (int n = 0; n < 3; n++) Box(m, P(0, 0.17 + n * 0.09, -0.225), 0.74, 0.04, 0.012, Wood * (0.9 + 0.1 * n));
        Rod(m, P(0.19, DeckY + 0.1, 0.155), P(0.39, DeckY + 0.1, 0.155), 0.006, 0.006, Dark);
        Rod(m, P(0.19, DeckY, 0.155), P(0.19, DeckY + 0.11, 0.155), 0.007, 0.007, Dark); Rod(m, P(0.39, DeckY, 0.155), P(0.39, DeckY + 0.11, 0.155), 0.007, 0.007, Dark);
    }

    // ── Una unidad de cada cosa ────────────────────────────────────────
    void Things()
    {
        var food = Units[(int)Good.Food];
        Lump(food, P(0, 0.03, 0), 0.032, 0.036, 0.03, Sack, 3, 0.08);
        Rod(food, P(0, 0.055, 0), P(0, 0.07, 0), 0.012, 0.022, Sack * 1.1); Lump(food, P(0, 0.07, 0), 0.019, 0.009, 0.019, Grain, 5, 0.15);
        Rod(Units[(int)Good.Wood], P(-0.115, 0, 0), P(0.115, 0, 0), 0.022, 0.02, Dark * 1.25, 7, Cut);
        Box(Units[(int)Good.Stone], P(0, 0.022, 0), 0.07, 0.044, 0.064, Pale, 0.94);
        var ore = Units[(int)Good.Metal];
        Lump(ore, P(0, 0.018, 0), 0.03, 0.022, 0.027, Rock, 2); Lump(ore, P(0.011, 0.027, 0.008), 0.014, 0.012, 0.014, Ore, 4); Lump(ore, P(-0.014, 0.022, 0.014), 0.011, 0.01, 0.01, Ore * 1.15, 6);
        var roll = Units[(int)Good.Cloth];
        Rod(roll, P(0, 0, -0.06), P(0, 0, 0.06), 0.022, 0.022, Cream, 9, Cloth); Rod(roll, P(0, 0, -0.02), P(0, 0, 0.02), 0.0228, 0.0228, Cloth, 9);
        var tool = Units[(int)Good.Tools];
        Rod(tool, P(0, 0, 0.02), P(0, 0.15, -0.012), 0.0045, 0.0045, Wood); Box(tool, P(0, 0.148, -0.004), 0.012, 0.022, 0.05, Iron * 1.6, 0.8);
    }

    // ── Los puestos ────────────────────────────────────────────────────
    void Stations()
    {
        // Siembra (sin huerta cerca): surcos con brotes.
        var m = Spots[(int)Craft.Farmer];
        for (int r = 0; r < 4; r++)
        {
            double z = -0.18 + r * 0.115;
            Rod(m, P(-0.23, -0.03, z), P(0.23, -0.03, z), 0.05, 0.05, Soil, 6);
            for (int n = 0; n < 6; n++) { double x = -0.19 + n * 0.076; for (int l = -1; l <= 1; l++) Rod(m, P(x, 0.01, z), P(x + l * 0.02, 0.055 + 0.01 * M.Sin(n * 3 + r), z + 0.008 * l), 0.006, 0.001, Green * (1 + 0.2 * l), 3); }
        }
        // Pesca: secadero con peces y un canasto.
        m = Spots[(int)Craft.Fisher];
        for (int x = -1; x <= 1; x += 2) { Rod(m, P(x * 0.22, -0.15, -0.11), P(x * 0.2, 0.3, -0.03), 0.011, 0.009, Dark); Rod(m, P(x * 0.22, -0.15, 0.05), P(x * 0.2, 0.3, -0.03), 0.011, 0.009, Dark); }
        for (int y = 0; y < 2; y++)
        {
            double h = 0.28 - y * 0.12, z = -0.03 - y * 0.035;
            Rod(m, P(-0.24, h, z), P(0.24, h, z), 0.007, 0.007, Wood);
            for (int n = 0; n < 6; n++)
            {
                double x = -0.16 + n * 0.064 + y * 0.02;
                Rod(m, P(x, h - 0.005, z), P(x, h - 0.045, z), 0.005, 0.014, Fish, 5); Rod(m, P(x, h - 0.045, z), P(x, h - 0.082, z), 0.014, 0.003, Fish * 1.15, 5); Rod(m, P(x, h, z), P(x, h - 0.008, z), 0.011, 0.004, Fish * 0.8, 4);
            }
        }
        Rod(m, P(0.17, -0.03, 0.15), P(0.17, 0.075, 0.15), 0.045, 0.06, Cut * 0.75, 8, Dark);
        for (int n = 0; n < 4; n++) Lump(m, P(0.15 + n % 2 * 0.04, 0.075, 0.135 + n / 2 * 0.032), 0.024, 0.012, 0.012, Fish, n, 0.05);
        // Tala: el tajo, leña partida y troncos.
        m = Spots[(int)Craft.Logger];
        Rod(m, P(0, -0.1, 0.1), P(0, 0.085, 0.1), 0.066, 0.06, Dark * 1.2, 9, Cut);
        Rod(m, P(0, 0.085, 0.1), P(0, 0.15, 0.1), 0.026, 0.025, Dark * 1.3, 7, Cut * 1.1);
        for (int r = 0; r < 3; r++) for (int n = 0; n < 4 - r; n++) Rod(m, P(-0.2, 0.027 + r * 0.05, -0.24 + (n + r * 0.5) * 0.06), P(0.2, 0.027 + r * 0.05, -0.24 + (n + r * 0.5) * 0.06), 0.03, 0.028, Dark * (1.1 + 0.1 * n), 7, Cut);
        for (int n = 0; n < 5; n++) Box(m, P(0.17 + 0.04 * M.Sin(n * 2.4), 0.012, 0.08 + n * 0.03), 0.08, 0.026, 0.024, n % 2 == 0 ? Cut : Cut * 0.8, 1, n * 1.1);
        // Piedra: un bloque a medio labrar sobre durmientes.
        m = Spots[(int)Craft.Mason];
        for (int x = -1; x <= 1; x += 2) Rod(m, P(x * 0.09, 0.0, -0.05), P(x * 0.09, 0.0, 0.16), 0.022, 0.022, Dark);
        Box(m, P(0.03, 0.085, 0.05), 0.2, 0.13, 0.15, Pale, 0.98); Lump(m, P(-0.09, 0.082, 0.05), 0.075, 0.065, 0.075, Rock, 3, 0.12);
        for (int n = 0; n < 3; n++) Box(m, P(-0.17 + n * 0.13, 0.04 + (n == 1 ? 0.01 : 0), -0.2), 0.11, 0.08, 0.1, Pale * (0.9 + n * 0.05), 0.97, n * 0.3);
        for (int n = 0; n < 9; n++) Lump(m, P(0.16 * M.Sin(n * 2.4), 0.004, 0.16 + 0.05 * M.Cos(n * 1.7)), 0.014, 0.009, 0.012, Pale, n);
        // Metal: peñasco con vetas y una carretilla de mena.
        m = Spots[(int)Craft.Miner];
        Lump(m, P(-0.08, 0.05, -0.04), 0.17, 0.17, 0.15, Rock, 1, 0.16); Lump(m, P(0.05, 0.0, -0.14), 0.12, 0.11, 0.11, Rock * 0.9, 4, 0.18);
        for (int n = 0; n < 7; n++) { double a = n * 0.62 - 0.9; Lump(m, P(-0.08 + 0.15 * M.Sin(a), 0.03 + 0.03 * (n % 4), -0.04 + 0.135 * M.Cos(a)), 0.024, 0.017, 0.018, Ore * (1 + 0.1 * (n % 3)), n); }
        Box(m, P(0.18, 0.085, 0.1), 0.1, 0.07, 0.15, Wood, 1.3); Rod(m, P(0.165, 0.035, 0.05), P(0.195, 0.035, 0.05), 0.035, 0.035, Dark, 9);
        for (int x = -1; x <= 1; x += 2) { Rod(m, P(0.18 + x * 0.045, 0.06, 0.1), P(0.18 + x * 0.05, 0.085, 0.27), 0.007, 0.007, Dark); Rod(m, P(0.18 + x * 0.045, 0.07, 0.17), P(0.18 + x * 0.045, -0.06, 0.18), 0.007, 0.007, Dark); }
        for (int n = 0; n < 6; n++) Lump(m, P(0.15 + n % 2 * 0.055, 0.128, 0.05 + n / 2 * 0.048), 0.026, 0.02, 0.024, n % 2 == 0 ? Ore : Rock, n + 9);
        // Tejer: telar en pie con la tela a medias.
        m = Spots[(int)Craft.Weaver];
        for (int x = -1; x <= 1; x += 2) { Rod(m, P(x * 0.17, -0.12, 0.02), P(x * 0.17, 0.33, -0.03), 0.013, 0.011, Dark); Rod(m, P(x * 0.17, 0.0, -0.13), P(x * 0.17, 0.2, -0.016), 0.01, 0.009, Dark); }
        Rod(m, P(-0.2, 0.31, -0.028), P(0.2, 0.31, -0.028), 0.014, 0.014, Wood, 7); Rod(m, P(-0.2, 0.06, 0.0), P(0.2, 0.06, 0.0), 0.016, 0.016, Wood, 7);
        for (int r = 0; r < 7; r++) Box(m, P(0, 0.085 + r * 0.017, -0.003 - r * 0.0019), 0.27, 0.0168, 0.007, r % 3 == 0 ? Cloth : r % 3 == 1 ? Cream : Blue);
        for (int n = 0; n < 14; n++) { double x = -0.13 + n * 0.02; Rod(m, P(x, 0.2, -0.015), P(x, 0.305, -0.028), 0.0016, 0.0016, Cream, 3); }
        Rod(m, P(0.2, -0.03, 0.14), P(0.2, 0.05, 0.14), 0.045, 0.055, Cut * 0.8, 8, Dark);
        for (int n = 0; n < 3; n++) Lump(m, P(0.18 + n % 2 * 0.045, 0.062, 0.125 + n / 2 * 0.035), 0.024, 0.022, 0.024, n == 0 ? Cloth : n == 1 ? Cream : Blue, n, 0.03);
        // Forja: hogar de piedra con su campana, yunque y balde.
        m = Spots[(int)Craft.Smith];
        for (int r = 0; r < 3; r++) for (int n = 0; n < 4; n++) Box(m, P(-0.205 + n * 0.07 + (r % 2) * 0.01, 0.0 + r * 0.045, 0.02), 0.068, 0.043, 0.05, Rock * (0.9 + 0.15 * M.Sin(n * 3 + r * 5)));
        Box(m, P(-0.1, 0.04, -0.09), 0.28, 0.13, 0.18, Rock * 0.85); Box(m, P(-0.1, 0.108, -0.08), 0.2, 0.02, 0.14, Iron * 0.7);
        for (int x = -1; x <= 1; x += 2) Box(m, P(-0.1 + x * 0.125, 0.19, -0.11), 0.035, 0.18, 0.13, Rock * 0.95);
        Box(m, P(-0.1, 0.19, -0.175), 0.28, 0.18, 0.03, Rock * 0.8); Box(m, P(-0.1, 0.32, -0.11), 0.3, 0.09, 0.17, Rock, 0.55); Box(m, P(-0.1, 0.44, -0.11), 0.13, 0.17, 0.09, Rock * 0.92, 0.9);
        Rod(m, P(0.16, -0.1, 0.1), P(0.16, 0.075, 0.1), 0.05, 0.045, Dark * 1.2, 8, Cut * 0.8);
        Box(m, P(0.16, 0.088, 0.1), 0.05, 0.026, 0.04, Iron, 0.8); Box(m, P(0.16, 0.115, 0.1), 0.085, 0.03, 0.042, Iron * 1.5); Rod(m, P(0.2, 0.117, 0.1), P(0.25, 0.12, 0.1), 0.014, 0.002, Iron * 1.5, 6);
        Rod(m, P(0.13, -0.03, -0.12), P(0.13, 0.06, -0.12), 0.04, 0.046, Wood, 8, Blue);
        for (int n = 0; n < 12; n++) Lump(Embers, P(-0.1 + 0.07 * M.Sin(n * 2.4), 0.122 + 0.006 * (n % 3), -0.08 + 0.045 * M.Cos(n * 1.9)), 0.02, 0.013, 0.018, Hot * (0.6 + 0.4 * (n % 3)), n);
    }

    // ── En la mano ─────────────────────────────────────────────────────
    void Hands()
    {
        void Grip(MeshArrays m, double up, double down = -0.03) => Rod(m, P(0, down, 0), P(0, up, 0), 0.0042, 0.0042, Wood, 5);
        var hoe = Tools[(int)Craft.Farmer]; Grip(hoe, 0.13, -0.05); Box(hoe, P(0, 0.118, 0.026), 0.032, 0.006, 0.045, Iron * 1.7);
        var rod = Tools[(int)Craft.Fisher]; Rod(rod, P(0, -0.03, 0), P(0, 0.24, 0), 0.0045, 0.0015, Wood * 1.2, 5); Rod(rod, P(0, 0.235, 0), P(0, 0.12, 0.05), 0.0008, 0.0008, Cream, 3);
        var axe = Tools[(int)Craft.Logger]; Grip(axe, 0.085); Box(axe, P(0, 0.07, 0.02), 0.01, 0.03, 0.036, Iron * 1.8, 1); Box(axe, P(0, 0.07, 0.042), 0.005, 0.042, 0.012, Pale);
        var mallet = Tools[(int)Craft.Mason]; Grip(mallet, 0.06, -0.015); Rod(mallet, P(0, 0.06, -0.022), P(0, 0.06, 0.026), 0.016, 0.016, Cut, 8);
        var pick = Tools[(int)Craft.Miner]; Grip(pick, 0.095); Rod(pick, P(0, 0.09, 0), P(0, 0.078, 0.055), 0.008, 0.001, Iron * 1.8, 5); Rod(pick, P(0, 0.09, 0), P(0, 0.078, -0.055), 0.008, 0.001, Iron * 1.8, 5);
        var spool = Tools[(int)Craft.Weaver]; Rod(spool, P(0, -0.022, 0), P(0, 0.022, 0), 0.008, 0.008, Cloth, 7); Rod(spool, P(0, -0.03, 0), P(0, 0.03, 0), 0.004, 0.004, Wood, 5);
        var hammer = Tools[(int)Craft.Smith]; Grip(hammer, 0.07, -0.02); Box(hammer, P(0, 0.07, 0.006), 0.018, 0.02, 0.05, Iron * 1.6);
    }
}
