#nullable disable
namespace Worldloom.Features.Planet.Domain;

/// <summary>
/// Una montaña grande con surcos de erosión y un grupo de columnas de roca al pie
/// (`worldgen.md` §22). Función pura de la semilla y el punto: sin simular agua ni
/// guardar nada. Trabaja en un plano tangente al centro, en unidades del mundo, y
/// lleva la pendiente junto con la altura, así que preguntar por ella no cuesta.
/// </summary>
public sealed class Massif
{
    /// <summary>Hasta dónde llega la falda.</summary>
    public const double Reach = 950;
    /// <summary>Hasta dónde toca el suelo: el valle ancho de alrededor.</summary>
    public const double Edge = 1350;
    /// <summary>Lo más alto que puede salir (límite para los parches).</summary>
    public const double Top = 520;
    const double Peak = 430;
    const int Towers = 7;

    public readonly long Seed;
    public readonly double X, Y, Z;
    readonly double _r, _cos, _ax, _ay, _az, _bx, _by, _bz;
    readonly uint _s;
    /// <summary>Terreno 4: las columnas terminan en agujas quebradas y no en una tapa (`worldgen.md` §23).</summary>
    readonly bool _broken;
    /// <summary>
    /// Terreno 5, una cordillera (`worldgen.md` §24): media espina, en u. En 0 es la montaña
    /// suelta de siempre. La espina corre por el eje U del plano.
    /// </summary>
    public readonly double Half;
    /// <summary>Lo más alto de una cordillera (límite para los parches).</summary>
    public const double RangeTop = 1600;
    /// <summary>Medio ancho de una cordillera: la falda y el valle.</summary>
    public const double RangeReach = 1500, RangeEdge = 3100;
    const double RangePeak = 1010;
    /// <summary>Hasta dónde llega la falda de esta, medido desde su espina.</summary>
    public double Foot => Half > 0 ? RangeReach * Scale : Reach;
    /// <summary>Hasta dónde toca el suelo, medido desde su espina.</summary>
    public double Skirt => Half > 0 ? RangeEdge * Scale : Edge;
    /// <summary>El tamaño de una cordillera: la misma forma, entera, más chica o más grande.</summary>
    public readonly double Scale = 1;
    readonly double[] _tx = new double[Towers], _ty = new double[Towers], _tr = new double[Towers], _th = new double[Towers];

    /// <summary>Lo que hay en un punto: altura propia, pendiente y cuánto manda sobre el suelo.</summary>
    public struct At
    {
        public double Height, SlopeU, SlopeV, Weight;
        /// <summary>En una cordillera, la pendiente sin los surcos chicos: de ella cuelga el manto de nieve.</summary>
        public double Broad;
        /// <summary>0–1: pared o corona de una columna.</summary>
        public double Column;
        /// <summary>Es de una cordillera: nieve solo arriba, también en laderas paradas.</summary>
        public bool Range;
    }

    /// <summary>Un grupo de columnas ocupa esto alrededor de su centro.</summary>
    public const double ColumnsReach = 420;

    public Massif(long seed, double radius, double x, double y, double z, double? columnsAt = null, bool broken = false, double half = 0, double along = 0, double scale = 1)
    {
        Half = half; Scale = scale;
        _broken = broken; Seed = seed; X = x; Y = y; Z = z; _r = radius;
        _s = Mix((uint)seed * 2654435761u + 977u);
        _cos = System.Math.Cos((Skirt + half + (half > 0 ? 700 * scale : 0)) / radius);
        double ux = 0, uy = 1, uz = 0;
        if (System.Math.Abs(y) > 0.9) (ux, uy) = (1, 0);
        (_ax, _ay, _az) = (uy * z - uz * y, uz * x - ux * z, ux * y - uy * x);
        double l = System.Math.Sqrt(_ax * _ax + _ay * _ay + _az * _az);
        _ax /= l; _ay /= l; _az /= l;
        (_bx, _by, _bz) = (y * _az - z * _ay, z * _ax - x * _az, x * _ay - y * _ax);
        if (half > 0)
        {
            // La espina, hacia [along].
            double c = System.Math.Cos(along), s = System.Math.Sin(along);
            (_ax, _ay, _az, _bx, _by, _bz) = (_ax * c + _bx * s, _ay * c + _by * s, _az * c + _bz * s, _bx * c - _ax * s, _by * c - _ay * s, _bz * c - _az * s);
            return;
        }
        // Las columnas: un grupo apretado en el borde de la falda.
        double way = columnsAt ?? Unit(0) * 2 * System.Math.PI;
        double cu = System.Math.Cos(way) * Reach * 1.1, cv = System.Math.Sin(way) * Reach * 1.1;
        for (int i = 0; i < Towers; i++)
        {
            // Espiral: la primera, la más alta, en el medio.
            double a = way + i * 2.4 + Unit(10 + i) * 0.7, d = i == 0 ? 0 : 92 * System.Math.Sqrt(i) + 22 * Unit(20 + i);
            _tx[i] = cu + System.Math.Cos(a) * d; _ty[i] = cv + System.Math.Sin(a) * d;
            _th[i] = (i == 0 ? 175 : 62 + 95 * Unit(30 + i)); _tr[i] = 20 + 0.11 * _th[i] + 8 * Unit(40 + i);
        }
    }

    /// <summary>El centro del grupo de columnas, en el plano.</summary>
    public (double U, double V) Columns => (_tx[0], _ty[0]);

    /// <summary>La dirección del planeta de un punto del plano.</summary>
    public (double X, double Y, double Z) Direction(double u, double v)
    {
        u /= _r; v /= _r; double w = System.Math.Sqrt(System.Math.Max(0, 1 - u * u - v * v));
        return (X * w + _ax * u + _bx * v, Y * w + _ay * u + _by * v, Z * w + _az * u + _bz * v);
    }

    /// <summary>
    /// A cuánto está ese punto del planeta: del centro de una montaña, o de la espina de
    /// una cordillera, con su curva.
    /// </summary>
    public double Away(double x, double y, double z)
    {
        double arc = System.Math.Acos(System.Math.Clamp(x * X + y * Y + z * Z, -1, 1)) * _r;
        if (Half <= 0 || arc > Half + 6000) return System.Math.Max(0, arc - Half);
        double u = (x * _ax + y * _ay + z * _az) * _r, v = (x * _bx + y * _by + z * _bz) * _r;
        double end = System.Math.Max(0, System.Math.Abs(u) - Half);
        v -= Spine(u / Scale).V * Scale;
        return System.Math.Sqrt(end * end + v * v);
    }

    /// <summary>La cumbre que mejor se ve desde ahí: el centro, o la más alta del tramo de enfrente.</summary>
    public (double X, double Y, double Z) Summit(double x, double y, double z)
    {
        if (Half <= 0) return (X, Y, Z);
        double at = System.Math.Clamp((x * _ax + y * _ay + z * _az) * _r, -Half, Half), best = -1, bu = at, bv = 0;
        for (double u = System.Math.Max(-Half, at - 1100); u <= System.Math.Min(Half, at + 1100); u += 50)
            for (double w = -500 * Scale; w <= 500 * Scale; w += 50)
            {
                double v = w + Spine(u / Scale).V * Scale;
                Plane(u, v, out var p);
                if (p.Height > best) (best, bu, bv) = (p.Height, u, v);
            }
        return Direction(bu, bv);
    }

    /// <summary>Si ese punto del planeta está a su alcance, y qué hay.</summary>
    public bool Sample(double x, double y, double z, out At at)
    {
        at = default;
        if (x * X + y * Y + z * Z < _cos) return false;
        Plane((x * _ax + y * _ay + z * _az) * _r, (x * _bx + y * _by + z * _bz) * _r, out at);
        return at.Weight > 0;
    }

    /// <summary>Dos cordilleras que se tocan: se funden en lo alto, y el valle es el de las dos (§24).</summary>
    public static void Join(ref At a, in At b)
    {
        if (b.Weight <= 0) return;
        if (a.Weight <= 0) { a = b; return; }
        // Un filo redondeado donde se cruzan; donde una no llega, la otra queda igual.
        double k = System.Math.Min(80, 2 * System.Math.Min(a.Height, b.Height)) + 1e-6;
        double t = System.Math.Clamp(0.5 + 0.5 * (a.Height - b.Height) / k, 0, 1);
        a.Height = b.Height + (a.Height - b.Height) * t + k * t * (1 - t);
        a.SlopeU = System.Math.Sqrt(a.SlopeU * a.SlopeU + a.SlopeV * a.SlopeV) * t + System.Math.Sqrt(b.SlopeU * b.SlopeU + b.SlopeV * b.SlopeV) * (1 - t); a.SlopeV = 0;
        a.Broad = a.Broad * t + b.Broad * (1 - t); a.Weight = System.Math.Max(a.Weight, b.Weight);
        a.Column = System.Math.Max(a.Column, b.Column); a.Range |= b.Range;
    }

    /// <summary>Hacia dónde queda ese punto, en los ejes de esta.</summary>
    public double Angle(Vector3 p) => System.Math.Atan2(p.X * _bx + p.Y * _by + p.Z * _bz, p.X * _ax + p.Y * _ay + p.Z * _az);

    /// <summary>La altura final del suelo con la montaña encima de [ground].</summary>
    public static double Over(in At at, double ground)
    {
        // El relieve viejo queda en lomas suaves: es el valle ancho.
        // Delante de una cordillera quedan algo más altas: el valle es largo y no puede ser una mesa.
        double keep = at.Range ? 0.26 - 0.14 * System.Math.Min(1, at.Height / 100) : 0.12;
        // En su valle siguen los ríos, los lagos y la costa: el fondo solo sube bajo la falda.
        double dry = at.Range ? 2.5 * at.Weight * System.Math.Min(1, at.Height / 30) : 2.5 * at.Weight;
        double calm = ground > 6 ? 6 + (ground - 6) * keep : at.Range && at.Height <= 0 ? ground : System.Math.Max(ground, at.Range ? System.Math.Min(ground, 0) * (1 - System.Math.Min(1, at.Height / 30)) + dry : dry);
        return ground + (calm - ground) * at.Weight + at.Height;
    }

    public void Plane(double u, double v, out At at)
    {
        at = default;
        if (Half > 0) { Chain(u / Scale, v / Scale, Half / Scale, ref at); at.Height *= Scale; return; }
        double r = System.Math.Sqrt(u * u + v * v);
        if (r >= Edge) return;
        at.Weight = 1 - Smooth(Reach * 0.95, Edge, r);
        var x = new J(u, 1, 0); var y = new J(v, 0, 1);
        // La forma grande: una falda cóncava torcida, con crestas que bajan de la cumbre.
        var bend = Noise(u, v, 1 / 560.0, 1); var bend2 = Noise(u, v, 1 / 260.0, 2);
        var far = J.Sqrt(x * x + y * y + 900) * (1 / Reach) + bend * 0.30 + bend2 * 0.10;
        var rise = J.Max0(1.0 - far);
        if (rise.V > 0)
        {
            var n1 = Noise(u, v, 1 / 430.0, 3); var n2 = Noise(u, v, 1 / 190.0, 4);
            var ridge = (1.0 - J.Sqrt(n1 * n1 + 0.0016) * 1.9) * 0.34 + (1.0 - J.Sqrt(n2 * n2 + 0.0016) * 1.7) * 0.16;
            var h = rise * J.Sqrt(rise + 0.02) * Peak * (0.56 + ridge);
            // Los surcos: cada tamaño baja por la pendiente que dejó el anterior, y por eso
            // los chicos desembocan en los grandes.
            double foot = 0.25 * Smooth(0, 0.12, rise.V) + 0.75 * Smooth(0.08, 0.5, rise.V);
            double amp = 24 * foot, wave = 165;
            // En las crestas y en la cumbre la caída cambia de lado de golpe: un surco grande
            // ahí dejaba aletas de roca.
            double mask = (0.3 + 0.7 * Smooth(0.01, 0.10, System.Math.Abs(n1.V))) * (0.55 + 0.45 * Smooth(0.01, 0.10, System.Math.Abs(n2.V))) * (0.35 + 0.65 * Smooth(0.02, 0.16, far.V));
            for (int i = 0; i < 3; i++)
            {
                Gully(u, v, wave, h.U, h.V2, i, out double val, out double du, out double dv);
                double a = amp * mask;
                h = new J(h.V + a * val, h.U + a * du, h.V2 + a * dv);
                // En el filo y en el fondo la pendiente gira de golpe: ahí no hay surcos chicos.
                mask *= Smooth(0, 0.55, 1 - System.Math.Abs(val));
                amp *= 0.36; wave *= 0.45;
            }
            // De cerca, la roca quebrada: dos tamaños de filo, solo en lo empinado.
            double bare = Smooth(0.5, 1.1, System.Math.Sqrt(h.U * h.U + h.V2 * h.V2));
            if (bare > 0)
            {
                var c1 = Noise(u, v, 1 / 19.0, 5); var c2 = Noise(u, v, 1 / 7.0, 6);
                h = h + (1.0 - J.Sqrt(c1 * c1 + 0.003) * 2.4) * (2.1 * bare) + (1.0 - J.Sqrt(c2 * c2 + 0.004) * 2.4) * (0.7 * bare);
            }
            at.Height = h.V; at.SlopeU = h.U; at.SlopeV = h.V2;
        }
        // Las columnas.
        double top = at.Height;
        for (int i = 0; i < Towers; i++)
        {
            double dx = u - _tx[i], dy = v - _ty[i], d2 = dx * dx + dy * dy, lim = _tr[i] * 3;
            if (d2 > lim * lim) continue;
            double t = Tower(i, dx, dy, out double wall);
            if (t <= 0) continue;
            double tu = (Tower(i, dx + 0.7, dy, out _) - t) / 0.7, tv = (Tower(i, dx, dy + 0.7, out _) - t) / 0.7;
            // Cada una sale del suelo: se queda la más alta.
            if (at.Height + t > top) { top = at.Height + t; at.Column = wall; at.SlopeU += tu; at.SlopeV += tv; if (wall > 0.01) { at.SlopeU += 2 * wall * System.Math.Sign(tu); } }
        }
        at.Height = top;
    }

    /// <summary>Cuánto se corre la espina a un lado, a lo largo de ella: dos vueltas, una larga y una corta.</summary>
    J Spine(double u)
    {
        var a = Noise(u, 173, 1 / 3300.0, 14); var b = Noise(u, 555, 1 / 1400.0, 11);
        a.V2 = 0; b.V2 = 0;
        return a * 900 + b * 300;
    }

    /// <summary>
    /// Una cordillera: una espina que serpentea, con cumbres y portezuelos; a los lados, los
    /// contrafuertes que bajan y, al pie, cerros más bajos. Un muro y no un cono.
    /// </summary>
    void Chain(double u, double v, double half, ref At at)
    {
        var s1 = Spine(u);
        double over = System.Math.Max(0, System.Math.Abs(u) - half);
        double aside = v - s1.V, off = System.Math.Sqrt(over * over + aside * aside);
        if (off >= RangeEdge) return;
        at.Weight = 1 - Smooth(2300, RangeEdge, off);
        at.Range = true;
        var x = new J(over * System.Math.Sign(u), over > 0 ? 1 : 0, 0);
        var y = new J(v, 0, 1) + s1 * -1;
        // Se afina hacia las puntas y cambia de ancho en el camino: vista de arriba, una sierra
        // y no una franja.
        double q = System.Math.Min(1, System.Math.Abs(u) / (half + 300)), slim = 1 - 0.58 * q * q * q;
        var wide = Noise(u, 411, 1 / 1100.0, 13); wide.V2 = 0;
        var size = new J(slim, -0.58 * 3 * q * q * System.Math.Sign(u) / (half + 300) * (q < 1 ? 1 : 0), 0) * (wide * 0.30 + 0.92);
        var bend = Noise(u, v, 1 / 700.0, 1); var bend2 = Noise(u, v, 1 / 300.0, 2);
        var far = J.Sqrt(x * x + y * y + 3600) * (1 / RangeReach) * J.Inv(size) + bend * 0.27 + bend2 * 0.08;
        var rise = J.Max0(1.0 - far);
        if (rise.V <= 0) return;
        // Cumbres y portezuelos a lo largo de la espina.
        var c1 = Noise(u, v * 0.5, 1 / 620.0, 12); c1.V2 *= 0.5;
        var n1 = Noise(u, v, 1 / 520.0, 3); var n2 = Noise(u, v, 1 / 230.0, 4);
        var ridge = (1.0 - J.Sqrt(n1 * n1 + 0.0012) * 1.9) * 0.27 + (1.0 - J.Sqrt(n2 * n2 + 0.0016) * 1.7) * 0.12;
        // Cerros bajos al pie y, adentro, la pared que sube de golpe.
        var h = rise * J.Sqrt(rise + 0.02) * (size * 0.55 + 0.47) * RangePeak * (c1 * 0.26 + 0.68 + ridge);
        // La precordillera: una fila de cerros más bajos delante de la pared, a cada lado.
        var row = far + -0.66; var band = J.Max0(1.0 - row * row * 42);
        var n3 = Noise(u, v, 1 / 340.0, 8);
        h = h + band * band * (1.0 - J.Sqrt(n3 * n3 + 0.0016) * 1.5) * 105;
        // Cada surco baja por una ladera lisa a su tamaño: el grande, por la forma sin crestas.
        // Con la ladera entera su rumbo giraba de golpe y salían aletas de 50 u.
        var way = rise * J.Sqrt(rise + 0.02) * (RangePeak * 0.8);
        double foot = 0.2 * Smooth(0, 0.10, rise.V) + 0.8 * Smooth(0.06, 0.45, rise.V);
        double amp = 78 * foot, wave = 400;
        double mask = (0.35 + 0.65 * Smooth(0.01, 0.10, System.Math.Abs(n1.V))) * (0.6 + 0.4 * Smooth(0.01, 0.10, System.Math.Abs(n2.V)));
        for (int i = 0; i < 4; i++)
        {
            // Donde la ladera casi no cae el rumbo no se sabe: ahí no hay surco.
            Gully(u, v, wave, way.U, way.V2, i, out double val, out double du, out double dv);
            double a = amp * mask;
            h = new J(h.V + a * val, h.U + a * du, h.V2 + a * dv);
            way = new J(0, way.U + a * 0.45 * du, way.V2 + a * 0.45 * dv);
            mask *= Smooth(0, 0.55, 1 - System.Math.Abs(val));
            if (i == 1) at.Broad = System.Math.Sqrt(h.U * h.U + h.V2 * h.V2);
            amp *= 0.42; wave *= 0.44;
        }
        double bare = Smooth(0.5, 1.1, System.Math.Sqrt(h.U * h.U + h.V2 * h.V2));
        if (bare > 0)
        {
            var k1 = Noise(u, v, 1 / 19.0, 5); var k2 = Noise(u, v, 1 / 7.0, 6);
            h = h + (1.0 - J.Sqrt(k1 * k1 + 0.003) * 2.4) * (2.1 * bare) + (1.0 - J.Sqrt(k2 * k2 + 0.004) * 2.4) * (0.7 * bare);
        }
        at.Height = h.V; at.SlopeU = h.U; at.SlopeV = h.V2;
    }

    /// <summary>
    /// Una columna: contorno con grietas verticales, pared casi recta con un par de
    /// repisas, corona redondeada y un pie de derrumbe.
    /// </summary>
    double Tower(int i, double dx, double dy, out double wall)
    {
        double d = System.Math.Sqrt(dx * dx + dy * dy), a = System.Math.Atan2(dy, dx), k = i * 1.7;
        double edge = _tr[i] * (1 + 0.16 * System.Math.Sin(2 * a + k) + 0.09 * System.Math.Sin(5 * a + 2.3 * k));
        // Grietas: entran en la pared en ángulos fijos.
        double crack = System.Math.Abs(System.Math.Sin(4.5 * a + k)); crack = 1 - Smooth(0, 0.42, crack);
        edge *= 1 - 0.13 * crack;
        double q = d / edge, h = _th[i] * (_broken ? Crown(i, dx, dy, edge) : 1);
        wall = Smooth(0.72, 0.82, q) * (1 - Smooth(1.08, 1.2, q));
        // Pared: de la corona (q 0,72) al pie (q 1,14); dos repisas la quiebran.
        double t = (1.14 - q) / 0.42, body = t <= 0 ? 0 : t >= 1 ? 1 : t;
        // El hombro se redondea: en filo, la malla lo dibujaba como un peine.
        if (body > 0.72) { double k2 = (1 - body) / 0.28; body = 1 - 0.14 * k2 * k2 - 0.14 * k2 * k2 * k2; }
        double ledge = body <= 0 || body >= 1 ? 0 : 0.055 * System.Math.Sin(body * 3 * 2 * System.Math.PI);
        double crown = 0.018 * (1 - System.Math.Min(1, q * q * 1.5));
        double rubble = System.Math.Max(0, 1 - System.Math.Max(0, q - 0.9) / 1.3);
        return h * (body + ledge + crown) * 0.92 + h * 0.13 * rubble * rubble * (1 - body);
    }

    /// <summary>
    /// Cuánto de la altura llega cada bloque de la columna: el pilar del medio casi entero
    /// y los del borde más bajos, a distinta altura. De uno a otro se baja por un escalón.
    /// </summary>
    double Crown(int i, double dx, double dy, double edge)
    {
        double cell = _tr[i] * 0.62, x = dx / cell, y = dy / cell, fx = System.Math.Floor(x), fy = System.Math.Floor(y);
        double b1 = 9, b2 = 9, h1 = 0, h2 = 0;
        for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++)
        {
            uint n = Hash((int)fx + k, (int)fy + j, 70 + i);
            double cx = fx + k + 0.2 + 0.6 * ((n & 0xff) / 255.0), cy = fy + j + 0.2 + 0.6 * ((n >> 8 & 0xff) / 255.0);
            double d = System.Math.Sqrt((cx - x) * (cx - x) + (cy - y) * (cy - y));
            double away = System.Math.Sqrt(cx * cx + cy * cy) * cell / edge;
            double own = 1 - 0.13 * ((n >> 16 & 0xff) / 255.0) - 0.42 * Smooth(0.25, 1.0, away) * (0.35 + 0.65 * ((n >> 24) / 255.0));
            if (d < b1) { b2 = b1; h2 = h1; b1 = d; h1 = own; }
            else if (d < b2) { b2 = d; h2 = own; }
        }
        // En la raya entre dos bloques, la mitad de cada uno: un escalón corto y no un corte.
        return h1 + (h2 - h1) * 0.5 * (1 - Smooth(0, 0.16, b2 - b1));
    }

    /// <summary>
    /// Rayas que bajan por la pendiente [gu], [gv]: en cada celda, una onda de costado a
    /// la pendiente; las de celdas vecinas se funden y se juntan como arroyos. De −1
    /// (fondo del surco) a 1 (filo), con su pendiente.
    /// </summary>
    void Gully(double u, double v, double wave, double gu, double gv, int octave, out double val, out double du, out double dv)
    {
        double g = System.Math.Sqrt(gu * gu + gv * gv);
        double ku = -gv / (g + 1e-6), kv = gu / (g + 1e-6);
        // En lo plano no corre el agua con fuerza.
        double force = Smooth(0.10, 0.65, g);
        double cell = wave * 0.9, x = u / cell, y = v / cell;
        double fx = System.Math.Floor(x), fy = System.Math.Floor(y);
        double c = 0, s = 0, sum = 0, w0 = 2 * System.Math.PI / wave;
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
        {
            double cx = fx + i, cy = fy + j;
            uint h = Hash((int)cx, (int)cy, 50 + octave);
            double px = (x - cx - 0.5 - ((h & 0xffff) / 65535.0 - 0.5) * 0.8) * cell, py = (y - cy - 0.5 - ((h >> 16) / 65535.0 - 0.5) * 0.8) * cell;
            double d2 = (px * px + py * py) / (cell * cell);
            double w = 1 - d2 / 1.2; if (w <= 0) continue; // A 1,1 celdas ya es cero: más allá no se mira.
            w *= w;
            double ph = (px * ku + py * kv) * w0;
            c += System.Math.Cos(ph) * w; s += System.Math.Sin(ph) * w; sum += w;
        }
        double len = System.Math.Sqrt(c * c + s * s) + 1e-9, trust = System.Math.Min(1, len / (0.35 * sum + 1e-9));
        c /= len; s /= len;
        // Fondo redondo y filo agudo: 1 − |sen(fase/2)| dobla el filo de la onda.
        double half = System.Math.Sqrt(System.Math.Max(0, (1 - c) * 0.5) + 0.01);
        val = (1 - 2 * half) * force * trust;
        double slope = -(s * 0.5 / half) * w0 * force * trust;
        du = slope * ku; dv = slope * kv;
    }

    // ---- ruido con su derivada ----

    struct J
    {
        public double V, U, V2;
        public J(double v, double u, double w) { V = v; U = u; V2 = w; }
        public static J operator +(J a, J b) => new(a.V + b.V, a.U + b.U, a.V2 + b.V2);
        public static J operator +(J a, double b) => new(a.V + b, a.U, a.V2);
        public static J operator +(double b, J a) => new(a.V + b, a.U, a.V2);
        public static J operator -(double b, J a) => new(b - a.V, -a.U, -a.V2);
        public static J operator *(J a, J b) => new(a.V * b.V, a.U * b.V + a.V * b.U, a.V2 * b.V + a.V * b.V2);
        public static J operator *(J a, double b) => new(a.V * b, a.U * b, a.V2 * b);
        public static J Sqrt(J a) { double s = System.Math.Sqrt(a.V), k = 0.5 / s; return new(s, a.U * k, a.V2 * k); }
        public static J Inv(J a) => new(1 / a.V, -a.U / (a.V * a.V), -a.V2 / (a.V * a.V));
        public static J Max0(J a) => a.V > 0 ? a : default;
    }

    /// <summary>Ruido de gradiente 2D, de −1 a 1, con su derivada.</summary>
    J Noise(double u, double v, double f, int salt)
    {
        double x = u * f, y = v * f, fx = System.Math.Floor(x), fy = System.Math.Floor(y);
        x -= fx; y -= fy; int ix = (int)fx, iy = (int)fy;
        Grad(ix, iy, salt, out double ax, out double ay); Grad(ix + 1, iy, salt, out double bx, out double by);
        Grad(ix, iy + 1, salt, out double cx, out double cy); Grad(ix + 1, iy + 1, salt, out double dx, out double dy);
        double va = ax * x + ay * y, vb = bx * (x - 1) + by * y, vc = cx * x + cy * (y - 1), vd = dx * (x - 1) + dy * (y - 1);
        double sx = x * x * x * (x * (x * 6 - 15) + 10), sy = y * y * y * (y * (y * 6 - 15) + 10);
        double tx = 30 * x * x * (x * (x - 2) + 1), ty = 30 * y * y * (y * (y - 2) + 1);
        double k = va - vb - vc + vd;
        double n = va + sx * (vb - va) + sy * (vc - va) + sx * sy * k;
        double nu = ax + sx * (bx - ax) + sy * (cx - ax) + sx * sy * (ax - bx - cx + dx) + tx * (vb - va + sy * k);
        double nv = ay + sx * (by - ay) + sy * (cy - ay) + sx * sy * (ay - by - cy + dy) + ty * (vc - va + sx * k);
        return new J(n * 1.5, nu * 1.5 * f, nv * 1.5 * f);
    }

    void Grad(int x, int y, int salt, out double gx, out double gy)
    {
        uint h = Hash(x, y, salt) & 15;
        gx = Gx[h]; gy = Gy[h];
    }

    static readonly double[] Gx = new double[16], Gy = new double[16];
    static Massif() { for (int i = 0; i < 16; i++) { Gx[i] = System.Math.Cos(i * System.Math.PI / 8); Gy[i] = System.Math.Sin(i * System.Math.PI / 8); } }

    uint Hash(int x, int y, int salt) => Mix(_s + (uint)x * 0x9E3779B1u + (uint)y * 0x85EBCA77u + (uint)salt * 0xC2B2AE3Du);
    double Unit(int i) => Hash(i, 7, 99) / 4294967295.0;

    static uint Mix(uint h)
    {
        h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
        return h;
    }

    static double Smooth(double a, double b, double x)
    {
        double t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t;
        return t * t * (3 - 2 * t);
    }
}
