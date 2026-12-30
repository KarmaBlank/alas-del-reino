// Traducido de features/digging/domain/rock_shape.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La forma de roca de las paredes de cueva (`cuevas_v2.md` §14): bloques
/// con repisas en lugar de un tubo liso. Cada capa de ~1 u entra o sale
/// un poco según un ruido suave en el plano; el cambio de una capa a la
/// otra es corto, así que se lee el canto. Solo **agrega** roca (nunca
/// abre): lo que una esfera no toca sigue sin tocarse, y los diques y los
/// lechos de los lagos quedan enteros. Pura: la misma en la malla, la
/// física y todas las máquinas. Dart puro.
/// </summary>
public static partial class RockShape
{
    /// <summary>Prendida. `ALAS_ROCA=0` la apaga para comparar (`caveFieldOf`).</summary>
    public static bool On = true;
    /// <summary>
    /// El ancho y el alto de un bloque (u), la junta entre dos (en bloques)
    /// y lo inclinado de sus caras.
    /// </summary>
    public const double Block = 2.3;
    /// <summary>
    /// El ancho y el alto de un bloque (u), la junta entre dos (en bloques)
    /// y lo inclinado de sus caras.
    /// </summary>
    public const double Layer = 1.3;
    /// <summary>
    /// El ancho y el alto de un bloque (u), la junta entre dos (en bloques)
    /// y lo inclinado de sus caras.
    /// </summary>
    public const double Joint = 0.14;
    /// <summary>
    /// El ancho y el alto de un bloque (u), la junta entre dos (en bloques)
    /// y lo inclinado de sus caras.
    /// </summary>
    public const double Tilt = 0.9;
    /// <summary>
    /// Cuánta roca agrega como mucho: en los túneles, esta parte del radio;
    /// en las cuevas de ruido, estas u.
    /// </summary>
    public const double Tunnel = 0.42;
    /// <summary>
    /// Cuánta roca agrega como mucho: en los túneles, esta parte del radio;
    /// en las cuevas de ruido, estas u.
    /// </summary>
    public const double Cavern = 0.75;
    [System.ThreadStatic] static double _xOwn; [System.ThreadStatic] static bool _xHas;
    public static double _x
    {
        get { if (!_xHas) { _xOwn = DartDouble.Nan; _xHas = true; } return _xOwn; }
        set { _xOwn = value; _xHas = true; }
    }
    [System.ThreadStatic] static double _yOwn; [System.ThreadStatic] static bool _yHas;
    public static double _y
    {
        get { if (!_yHas) { _yOwn = 0.0; _yHas = true; } return _yOwn; }
        set { _yOwn = value; _yHas = true; }
    }
    [System.ThreadStatic] static double _zOwn; [System.ThreadStatic] static bool _zHas;
    public static double _z
    {
        get { if (!_zHas) { _zOwn = 0.0; _zHas = true; } return _zOwn; }
        set { _zOwn = value; _zHas = true; }
    }
    [System.ThreadStatic] static double _vOwn; [System.ThreadStatic] static bool _vHas;
    public static double _v
    {
        get { if (!_vHas) { _vOwn = 0.0; _vHas = true; } return _vOwn; }
        set { _vOwn = value; _vHas = true; }
    }
    [System.ThreadStatic] static double _fineOwn; [System.ThreadStatic] static bool _fineHas;
    public static double _fine
    {
        get { if (!_fineHas) { _fineOwn = 1.0; _fineHas = true; } return _fineOwn; }
        set { _fineOwn = value; _fineHas = true; }
    }
    public const double _radius = 12500.0;
    /// <summary>
    /// Lo que se funden dos esferas seguidas de un túnel (sin sus anillos) y
    /// cuántas veces más chicos son sus bloques.
    /// </summary>
    public const double Blend = 0.45;
    /// <summary>
    /// Lo que se funden dos esferas seguidas de un túnel (sin sus anillos) y
    /// cuántas veces más chicos son sus bloques.
    /// </summary>
    public const double TunnelFine = 1.9;

    /// <summary>
    /// Cuánto sobresale la roca, de 0 a 1, en (x, y, z).
    ///
    /// La piedra se parte en bloques: puntos al azar, uno por casilla
    /// (Voronoi), más anchos que altos. Cada bloque sale o se mete lo suyo y
    /// tiene la cara un poco inclinada; en la junta se pasa de uno al otro
    /// en [joint] casillas, así que se lee el canto. [fine]: cuántas veces
    /// más chicos.
    /// </summary>
    public static double At(double x, double y, double z, double fine = 1.0)
    {
        if ((x == _x) && (y == _y) && (z == _z) && (fine == _fine))
        {
            return _v;
        }
        _fine = fine;
        _x = x;
        _y = y;
        _z = z;
        // Aplastado en lo vertical: sobre la esfera de 12 500 u, la altura
        // escalada.
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double k = (((_radius + (len - _radius) * (Block / Layer)) / len) / Block) * fine;
        double px = x * k;
        double py = y * k;
        double pz = z * k;
        // Con el punto a menos de 0,25 del centro de su casilla, los 8 más
        // cercanos alcanzan.
        long i = D.Floor((px - 0.5));
        long j = D.Floor((py - 0.5));
        long l = D.Floor((pz - 0.5));
        double d1 = 1e9;
        double d2 = 1e9;
        double v1 = 0.0;
        double v2 = 0.0;
        for (long c = 0; c < 8; c++)
        {
            long a = i + (c & 1);
            long b = j + ((D.Shr(c, 1)) & 1);
            long e = l + (D.Shr(c, 2));
            long h = _bits(a, b, e, 7L);
            double dx = px - a - 0.25 - 0.5 * ((double)(h & 255) / 255);
            double dy = py - b - 0.25 - 0.5 * ((double)((D.Shr(h, 8)) & 255) / 255);
            double dz = pz - e - 0.25 - 0.5 * ((double)((D.Shr(h, 16)) & 255) / 255);
            double d = dx * dx + dy * dy + dz * dz;
            if (d >= d2)
            {
                continue;
            }
            long q = _bits(a, b, e, 8L);
            double v = ((double)(q & 255) / 255) + Tilt * (dx * ((((D.Shr(q, 8)) & 255) / 127.5) - 1L) + dy * ((((D.Shr(q, 16)) & 255) / 127.5) - 1L) + dz * ((((D.Shr(q, 4)) & 255) / 127.5) - 1L));
            if (d < d1)
            {
                d2 = d1;
                v2 = v1;
                d1 = d;
                v1 = v;
            }
            else
            {
                d2 = d;
                v2 = v;
            }
        }
        double s = _unit((System.Math.Sqrt(d2) - System.Math.Sqrt(d1)) / Joint);
        return _v = _unit(v1 * (0.5 + 0.5 * s) + v2 * (0.5 - 0.5 * s));
    }

    /// <summary>Entre 0 y 1, sin `clamp` (deja basura, `rendimiento.md` §10.21).</summary>
    public static double _unit(double x)
    {
        return (x <= 0L) ? 0.0 : ((x > 1L) ? 1.0 : x);
    }

    /// <summary>
    /// Cuánto queda de [cavern] en un punto de una cueva de ruido con [air]
    /// de hueco si 0,6 u más arriba hay [up]: entero en paredes y techo, casi
    /// nada en el piso (se camina).
    /// </summary>
    public static double Wall(double air, double up)
    {
        double f = (((up - air) / 0.6) - 0.25) / 0.45;
        return 1L - 0.9 * _unit(f);
    }

    /// <summary>
    /// La densidad [f] con un túnel de centro (cx, cy, cz) y esfera
    /// [radius] en (x, y, z). El piso queda como lo dejó la esfera (las
    /// bajadas se suben caminando, `salida_caminable_test`): los bloques
    /// empiezan a media pared y van enteros arriba.
    /// </summary>
    public static double Carve(double f, double x, double y, double z, double cx, double cy, double cz, double radius)
    {
        double dx = x - cx;
        double dy = y - cy;
        double dz = z - cz;
        double d = System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - radius;
        if (d >= f + Blend)
        {
            return f;
        }
        double v = (dx * cx + dy * cy + dz * cz) / System.Math.Sqrt(cx * cx + cy * cy + cz * cz);
        double w = _unit(((v / radius) + 0.4) / 0.5);
        // El piso, ni fundido: no se adelgaza sobre una caverna de abajo.
        if (w <= 0.01)
        {
            return System.Math.Min(f, d);
        }
        if (d > (-Tunnel) * radius)
        {
            d += Tunnel * radius * w * At(x, y, z, TunnelFine);
        }
        return -_smax(-f, -d, Blend * w);
    }

    /// <summary>
    /// La distancia [d] a la pared de una sala aplanada con bloques en las
    /// paredes altas y el techo: de un cuarto de su alto [rise] para abajo
    /// queda como está (ahí van el piso, las flores y la poza).
    /// </summary>
    public static double Hall(double d, double x, double y, double z, double len, double cx, double cy, double cz, double rise)
    {
        if (d >= 0L || d < (-Cavern))
        {
            return d;
        }
        double v = ((x * cx + y * cy + z * cz) / System.Math.Sqrt(cx * cx + cy * cy + cz * cz)) - System.Math.Sqrt(cx * cx + cy * cy + cz * cz);
        double w = _unit((v / rise) * 2.5);
        return (w == 0) ? d : d + Cavern * 0.8 * w * At(x, y, z);
    }

    public static double _smax(double a, double b, double k)
    {
        double h = System.Math.Max(k - System.Math.Abs((a - b)), 0.0) / k;
        return System.Math.Max(a, b) + h * h * k * 0.25;
    }

    public static long _bits(long a, long b, long c, long d)
    {
        long h = (((a * 0x1F1F1F1F) ^ (b * 0x27D4EB2D)) ^ (c * 0x165667B1)) ^ (d * 0x1E3779B1);
        h &= 0x7FFFFFFFL;
        h = ((h ^ (D.Shr(h, 15))) * 0x2C1B3C6D) & 0x7FFFFFFF;
        h = ((h ^ (D.Shr(h, 12))) * 0x297A2D39) & 0x7FFFFFFF;
        return h ^ (D.Shr(h, 15));
    }
}
