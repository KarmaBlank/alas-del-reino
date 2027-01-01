#nullable disable
namespace Worldloom.Features.Planet.Domain;

/// <summary>
/// Los surcos de agua de las montañas de siempre (`worldgen.md` §22.1): rayas que bajan
/// por la ladera, en dos tamaños. Función pura de la semilla y el punto, en el espacio
/// (sin plano ni costuras): la dirección de la ladera la da el ruido que hace las crestas.
/// </summary>
public sealed class Gullies
{
    /// <summary>Hondura del surco más grande, en unidades del mundo.</summary>
    const double Deep = 15;
    const double Wide = 74;
    readonly uint _s;

    public Gullies(long seed) => _s = Mix((uint)seed * 2246822519u + 3266489917u);

    /// <summary>
    /// Lo que suman en (x, y, z) —unidades del mundo— con la ladera subiendo hacia
    /// [gx, gy, gz] (tangente, de cualquier largo) y fuerza [force] de 0 a 1. Deja en
    /// [sx, sy, sz] la pendiente que agregan.
    /// </summary>
    public double At(double x, double y, double z, double nx, double ny, double nz, double gx, double gy, double gz, double force,
        out double sx, out double sy, out double sz)
    {
        sx = sy = sz = 0;
        double g = System.Math.Sqrt(gx * gx + gy * gy + gz * gz);
        if (g < 1e-9 || force <= 0) return 0;
        // De costado a la ladera: la normal por la subida.
        double kx = (ny * gz - nz * gy) / g, ky = (nz * gx - nx * gz) / g, kz = (nx * gy - ny * gx) / g;
        double sum = 0, amp = Deep * force, wave = Wide, mask = 1;
        for (int o = 0; o < 2; o++)
        {
            Wave(x, y, z, kx, ky, kz, wave, o, out double val, out double slope);
            double a = amp * mask;
            sum += a * val; sx += a * slope * kx; sy += a * slope * ky; sz += a * slope * kz;
            mask = Smooth(0, 0.55, 1 - System.Math.Abs(val));
            amp *= 0.38; wave *= 0.45;
        }
        return sum;
    }

    void Wave(double x, double y, double z, double kx, double ky, double kz, double wave, int octave, out double val, out double slope)
    {
        double cell = wave * 0.9, qx = x / cell, qy = y / cell, qz = z / cell;
        int fx = (int)System.Math.Floor(qx), fy = (int)System.Math.Floor(qy), fz = (int)System.Math.Floor(qz);
        double c = 0, s = 0, sum = 0, w0 = 2 * System.Math.PI / wave;
        for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
        {
            uint h = Mix(_s + (uint)(fx + i) * 0x9E3779B1u + (uint)(fy + j) * 0x85EBCA77u + (uint)(fz + k) * 0xC2B2AE3Du + (uint)octave * 77777u);
            double px = qx - fx - i - 0.5 - ((h & 1023) / 1023.0 - 0.5) * 0.8;
            double py = qy - fy - j - 0.5 - (((h >> 10) & 1023) / 1023.0 - 0.5) * 0.8;
            double pz = qz - fz - k - 0.5 - (((h >> 20) & 1023) / 1023.0 - 0.5) * 0.8;
            double w = 1 - (px * px + py * py + pz * pz) / 1.2;
            if (w <= 0) continue;
            w *= w;
            double ph = (px * kx + py * ky + pz * kz) * cell * w0;
            c += System.Math.Cos(ph) * w; s += System.Math.Sin(ph) * w; sum += w;
        }
        double len = System.Math.Sqrt(c * c + s * s) + 1e-9, trust = System.Math.Min(1, len / (0.35 * sum + 1e-9));
        c /= len; s /= len;
        double half = System.Math.Sqrt(System.Math.Max(0, (1 - c) * 0.5) + 0.01);
        val = (1 - 2 * half) * trust;
        slope = -(s * 0.5 / half) * w0 * trust;
    }

    static uint Mix(uint h) { h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15; return h; }

    static double Smooth(double a, double b, double x)
    {
        double t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t;
        return t * t * (3 - 2 * t);
    }
}
