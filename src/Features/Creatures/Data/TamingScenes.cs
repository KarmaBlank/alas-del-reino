#nullable disable
using V = Worldloom.Engine.VectorMath.Vector3;
using M = System.Math;
namespace Worldloom.Features.Creatures.Data;

/// <summary>
/// Cómo se doma, en tres imágenes sin texto (`criaturas.md` §17.10.1): la
/// criatura que tienes delante, con su malla, y el viajero armado con cápsulas.
/// Acercarse agachado, darle su comida, quedarse con ella.
/// </summary>
public static class TamingScenes
{
    public const int Wide = 240, High = 153;

    static readonly double[] Skin = [0.93, 0.72, 0.56], Hair = [0.33, 0.20, 0.13], Cape = [0.93, 0.47, 0.26], Shirt = [0.24, 0.45, 0.78], Trousers = [0.36, 0.30, 0.34], Boots = [0.28, 0.19, 0.14];

    /// <summary>[step]: 0 agachado, 1 con la comida, 2 montado o con la mano encima ([rides]).</summary>
    public static byte[] Of(CreatureGenome g, int step, bool rides, double[] food)
    {
        var s = Portrait.SoupOf(g);
        double top = -1e9, low = 1e9, front = -1e9, back = 1e9;
        for (int i = 0; i < s.V.Count; i += 9)
        {
            top = M.Max(top, s.V[i + 1]); low = M.Min(low, s.V[i + 1]);
            front = M.Max(front, s.V[i + 2]); back = M.Min(back, s.V[i + 2]);
        }
        // Del tamaño de verdad, sin que ninguno de los dos se pierda.
        double tall = M.Clamp(0.47, (top - low) * 0.55, (top - low) * 1.5);
        if (step == 2 && rides)
        {
            // El lomo: lo más alto de la malla cerca del medio.
            double mid = back + (front - back) * 0.5, seat = low;
            for (int i = 0; i < s.V.Count; i += 9) if (M.Abs(s.V[i + 2] - mid) < (front - back) * 0.08 && M.Abs(s.V[i]) < (top - low) * 0.12) seat = M.Max(seat, s.V[i + 1]);
            Person(s, V.Create(0.0, seat - 0.44 * tall, mid), tall, 3, food);
        }
        else Person(s, V.Create(0.0, low, front + tall * (step == 0 ? 1.15 : step == 1 ? 0.62 : 0.42)), tall, step, food);
        return Portrait.Draw(s, Wide, High, 0.92, 0.2);
    }

    /// <summary>El viajero mirando hacia −Z, con los pies en [at].</summary>
    static void Person(Portrait.Soup s, V at, double h, int pose, double[] food)
    {
        V P(double x, double y, double z) => at + V.Create(x, y, pose == 3 ? z : -z) * h;
        void Limb(V a, V b, double ra, double rb, double[] c) => Capsule(s, a, b, ra * h, rb * h, c);
        bool crouch = pose == 0, sit = pose == 3;
        double hip = crouch ? 0.24 : sit ? 0.46 : 0.46, lean = crouch ? 0.17 : 0.02;
        var waist = P(0, hip, 0);
        var neck = P(0, hip + (crouch ? 0.24 : 0.31), lean);
        for (int e = -1; e <= 1; e += 2)
        {
            var thigh = P(e * 0.07, hip, 0);
            var knee = crouch ? P(e * 0.1, 0.25, 0.2) : sit ? P(e * 0.2, 0.36, 0.13) : P(e * 0.075, 0.24, 0.02);
            var foot = crouch ? P(e * 0.1, 0.03, 0.04) : sit ? P(e * 0.23, 0.14, 0.06) : P(e * 0.08, 0.03, 0);
            Limb(thigh, knee, 0.062, 0.05, Trousers);
            Limb(knee, foot, 0.05, 0.042, Trousers);
            Limb(foot, foot + (P(0, 0, 0.07) - P(0, 0, 0)), 0.045, 0.036, Boots);
            var shoulder = neck + (P(e * 0.1, -0.04, 0) - P(0, 0, 0));
            bool gives = e == 1 && pose is 1 or 2 && e == 1;
            var elbow = shoulder + (gives ? P(0.02, -0.07, 0.13) : crouch ? P(e * 0.03, -0.1, 0.1) : sit ? P(e * 0.03, -0.11, 0.1) : P(e * 0.05, -0.15, 0)) - P(0, 0, 0);
            var hand = elbow + (gives ? P(-0.02, 0.05, 0.17) : crouch ? P(-e * 0.02, -0.05, 0.12) : sit ? P(-e * 0.05, 0.02, 0.15) : P(0, -0.14, 0.03)) - P(0, 0, 0);
            Limb(shoulder, elbow, 0.042, 0.036, Shirt);
            Limb(elbow, hand, 0.036, 0.034, Skin);
            if (gives && pose == 1)
                foreach (var (x, y, z) in new[] { (0.0, 0.06, 0.03), (0.04, 0.05, 0.05), (-0.04, 0.05, 0.05), (0.0, 0.1, 0.05) })
                    Limb(hand + P(x, y, z) - P(0, 0, 0), hand + P(x, y + 0.01, z) - P(0, 0, 0), 0.042, 0.042, food);
        }
        Limb(waist, neck, 0.1, 0.105, Shirt);
        // La capa, por la espalda.
        Limb(neck + P(0, -0.02, -0.05) - P(0, 0, 0), waist + P(0, crouch ? -0.1 : -0.12, -0.13) - P(0, 0, 0), 0.1, 0.15, Cape);
        var head = neck + P(0, 0.13, 0.02) - P(0, 0, 0);
        Limb(head, head + P(0, 0.02, 0) - P(0, 0, 0), 0.098, 0.098, Skin);
        Limb(head + P(0, 0.045, -0.025) - P(0, 0, 0), head + P(0, 0.05, -0.03) - P(0, 0, 0), 0.102, 0.1, Hair);
    }

    /// <summary>Dos bolas y el cono que las une, con la normal suave.</summary>
    static void Capsule(Portrait.Soup s, V a, V b, double ra, double rb, double[] c)
    {
        var d = b - a;
        double len = d.Length;
        d = len < 1e-9 ? V.Create(0.0, 1.0, 0.0) : d / len;
        var x = d.Cross(M.Abs(d.Y) < 0.8 ? V.Create(0.0, 1.0, 0.0) : V.Create(1.0, 0.0, 0.0)).Normalized();
        var y = d.Cross(x);
        const int around = 14, cap = 5;
        (V P, V N) At(int ring, int k)
        {
            bool first = ring <= cap;
            double lat = first ? -M.PI / 2 + ring * (M.PI / 2) / cap : (ring - cap - 1) * (M.PI / 2) / cap, t = k * M.Tau / around;
            var n = x * (M.Cos(lat) * M.Cos(t)) + y * (M.Cos(lat) * M.Sin(t)) + d * M.Sin(lat);
            return ((first ? a : b) + n * (first ? ra : rb), n);
        }
        for (int r = 0; r < cap * 2 + 1; r++)
            for (int k = 0; k < around; k++)
            {
                var (p, q, u, w) = (At(r, k), At(r, k + 1), At(r + 1, k), At(r + 1, k + 1));
                foreach (var v in new[] { p, q, u, q, w, u }) s.Add(v.P, v.N, c[0], c[1], c[2]);
            }
    }
}
