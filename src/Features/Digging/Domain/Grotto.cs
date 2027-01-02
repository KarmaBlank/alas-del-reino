#nullable disable
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// Una cueva con boca (`cuevas_v2.md` §15): entrada chica en la ladera, una
/// garganta que baja serpenteando con una sala a medio camino, y una caverna
/// enorme al final, con dos galerías que siguen hacia las cuevas de ruido.
/// Es parte del campo (una distancia con signo, unida suave al resto), no
/// esferas picadas. Todo sale de la semilla y del suelo natural.
/// </summary>
public sealed class Grotto
{
    /// <summary>Pendiente de la garganta y de las galerías (se suben caminando).</summary>
    public const double Grade = 0.42;
    /// <summary>Radio de la boca y de lo más angosto (cabe una montura de tierra).</summary>
    public const double MouthRadius = 1.7, Neck = 1.35;
    /// <summary>Roca que queda sobre el techo de la caverna (u).</summary>
    public const double Roof = 16.5;
    /// <summary>Lo más que se unen dos partes (u) y lo que corre el ruido.</summary>
    const double SlabDepth = 4, Blend = 1.6, Sway = 2.6, Lobes = 1.5;

    readonly struct Leg(double x0, double y0, double h0, double r0, double x1, double y1, double h1, double r1)
    {
        public readonly double X0 = x0, Y0 = y0, H0 = h0, R0 = r0, X1 = x1, Y1 = y1, H1 = h1, R1 = r1;
        readonly double _dx = x1 - x0, _dy = y1 - y0, _dh = h1 - h0, _len2 = (x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) + (h1 - h0) * (h1 - h0);

        /// <summary>El aire (u, &gt; 0 hueco): un tubo de radio variable con el piso aplanado.</summary>
        public double Air(double x, double y, double h, double rough)
        {
            double t = System.Math.Clamp(((x - X0) * _dx + (y - Y0) * _dy + (h - H0) * _dh) / _len2, 0, 1);
            double r = R0 + (R1 - R0) * t;
            double ex = x - X0 - _dx * t, ey = y - Y0 - _dy * t, eh = h - H0 - _dh * t;
            double round = r - System.Math.Sqrt(ex * ex + ey * ey + eh * eh);
            // El piso: a 0,75 r bajo el eje.
            // Los bultos del ruido, en la pared y el techo: el piso queda parejo.
            return System.Math.Min(round + rough, eh + 0.75 * r + rough * 0.12);
        }

        /// <summary>En la columna (x, y): lo lejos del eje, el piso y el radio del tramo.</summary>
        public (double Away, double Floor, double R) Foot(double x, double y)
        {
            double c = System.Math.Clamp(((x - X0) * _dx + (y - Y0) * _dy) / (_dx * _dx + _dy * _dy), 0, 1), r = R0 + (R1 - R0) * c;
            double ex = x - X0 - _dx * c, ey = y - Y0 - _dy * c;
            return (System.Math.Sqrt(ex * ex + ey * ey), H0 + _dh * c - 0.75 * r, r);
        }
    }

    readonly Vector3 _up, _e, _n;
    readonly double _g;
    readonly Leg[] _legs;
    readonly int _throat;
    readonly double _cx, _cy, _floor, _a, _b, _top, _cos, _sin, _bx, _by, _br, _water, _deep;
    /// <summary>Los puntos del suelo sobre la parte de poca hondura: ahí se malla desde el pasto.</summary>
    public readonly Vector3[] Windows;
    /// <summary>El centro del piso de la caverna y sus medias medidas (u): largo, ancho y alto.</summary>
    public readonly Vector3 Cavern;
    public readonly double Length, Width, Height;
    /// <summary>Con lago.</summary>
    public bool Wet => !double.IsNegativeInfinity(_water);
    /// <summary>El eje de la garganta, de la boca a la caverna (para probar que se camina).</summary>
    public readonly Vector3[] Path;

    /// <summary>
    /// La guarida (`mazmorras_v2.md` §12.1): una cámara al costado de la sala
    /// de medio camino, con su pasillo y una despensa al fondo. Todo a un nivel.
    /// </summary>
    sealed record Den(double X, double Y, double Floor, double R, double Tall, double Dx, double Dy, Leg Door, Leg Store);
    Den _den;
    /// <summary>Con guarida.</summary>
    public bool HasDen => _den is not null;
    public double DenRadius => _den.R;
    /// <summary>El centro del piso de la guarida, su puerta (en la garganta), el nido y la despensa.</summary>
    public Vector3 DenFloor => At(_den.X, _den.Y, _den.Floor);
    public Vector3 DenDoor => At(_den.Door.X0, _den.Door.Y0, _den.Floor);
    public Vector3 DenNest => At(_den.X + _den.Dx * _den.R * 0.28, _den.Y + _den.Dy * _den.R * 0.28, _den.Floor);
    public Vector3 DenStore => At(_den.Store.X1, _den.Store.Y1, _den.Floor);
    /// <summary>Sin guarida: la pisa otra cueva.</summary>
    public void DropDen() => _den = null;

    /// <summary>Si la entrada en [site] puede tener guarida: una de cada cuantas, por la semilla.</summary>
    public static bool MayDen(Vector3 site, long seed) => Roll(site, seed) < DenOdds;
    public const double DenOdds = 0.11;
    static double Roll(Vector3 site, long seed)
    {
        ulong z = (ulong)(seed * 104729) ^ (ulong)System.BitConverter.DoubleToInt64Bits(site.X * 7 + site.Y * 11 + site.Z * 13);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; z ^= z >> 31;
        return (z >> 11) * (1.0 / (1UL << 53));
    }

    /// <summary>Lo que no puede quedar encima de la guarida: la garganta o la caverna de [o].</summary>
    public bool DenClashes(Grotto o)
    {
        static double Flat(Vector3 a, Vector3 b) => a.DistanceTo(b * (a.Length / b.Length));
        var c = DenFloor;
        if (Flat(c, o.Cavern) < o.Length + _den.R + 4) return true;
        foreach (var p in o.Path) if (Flat(p, c) < _den.R + 5) return true;
        return o.HasDen && Flat(c, o.DenFloor) < _den.R + o._den.R + 4;
    }

    /// <summary>El hueco de la guarida y la losa de su piso.</summary>
    (double Air, double Slab) DenAir(double px, double py, double h, double lobe, double rough)
    {
        var d = _den;
        double x = px - d.X, y = py - d.Y, z = h - d.Floor, flat = System.Math.Sqrt(x * x + y * y);
        double w = z > 0 ? z / d.Tall : -z, q = System.Math.Sqrt(flat * flat / (d.R * d.R) + w * w);
        double k = System.Math.Sqrt(flat * flat / (d.R * d.R * d.R * d.R) + (z > 0 ? w * w / (d.Tall * d.Tall) : w * w));
        double room = k < 1e-9 ? 5 : q * (1 - q) / k;
        // Los nichos y los bultos, del pecho para arriba.
        room += 0.8 * lobe * System.Math.Clamp(z / 3, 0, 1) + rough * System.Math.Clamp(z / 2, 0.1, 1);
        double air = Join(Join(room, d.Door.Air(px, py, h, rough)), d.Store.Air(px, py, h, rough));
        // Su piso manda: el ruido de abajo no le abre pozos.
        var (away, _, wide) = d.Door.Foot(px, py);
        double rim = System.Math.Min(flat - d.R * 0.97, away - wide);
        (away, _, wide) = d.Store.Foot(px, py);
        rim = System.Math.Min(rim, away - wide);
        return (air, System.Math.Max(System.Math.Max(z - 0.1 * lobe * System.Math.Clamp(flat / 3, 0, 1), -SlabDepth - z), rim));
    }

    Grotto(Vector3 up, Vector3 e, Vector3 n, double g, System.Collections.Generic.List<Leg> legs, int throat, double cx, double cy, double floor, double a, double b, double top, double turn, bool wet, Den den)
    {
        _den = den;
        _throat = throat;
        (_up, _e, _n, _g) = (up, e, n, g);
        _legs = legs.ToArray();
        (_cx, _cy, _floor, _a, _b, _top) = (cx, cy, floor, a, b, top);
        (_cos, _sin) = (System.Math.Cos(turn), System.Math.Sin(turn));
        _water = wet ? g + floor - 1.45 : double.NegativeInfinity;
        double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
        void grow(double x, double y, double r) { x0 = System.Math.Min(x0, x - r); x1 = System.Math.Max(x1, x + r); y0 = System.Math.Min(y0, y - r); y1 = System.Math.Max(y1, y + r); }
        foreach (var l in _legs) { grow(l.X0, l.Y0, l.R0); grow(l.X1, l.Y1, l.R1); }
        grow(cx, cy, System.Math.Max(a, b));
        if (den is not null) { grow(den.X, den.Y, den.R); grow(den.Store.X1, den.Store.Y1, 3); }
        (_bx, _by) = ((x0 + x1) / 2, (y0 + y1) / 2);
        _br = System.Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / 2 + 6;
        (Length, Width, Height) = (a, b, top);
        _deep = System.Math.Clamp(0.17 * b, 1.7, 3.2);
        Cavern = At(cx, cy, floor);
        var path = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < throat; i++)
        {
            var l = _legs[i];
            for (int k = 0; k < 6; k++) { double t = k / 6.0; path.Add(At(l.X0 + (l.X1 - l.X0) * t, l.Y0 + (l.Y1 - l.Y0) * t, l.H0 + (l.H1 - l.H0) * t)); }
        }
        path.Add(Cavern);
        Path = path.ToArray();
        var w = new System.Collections.Generic.List<Vector3>();
        foreach (var p in path)
            if (_shallow(p) && (w.Count == 0 || w[^1].DistanceTo(p) > 7)) w.Add(p);
        if (den is not null)
            for (int i = 0; i < 7; i++)
            {
                double t = i * System.Math.Tau / 6, r = i < 6 ? den.R * 0.8 : 0;
                w.Add(At(den.X + r * System.Math.Cos(t), den.Y + r * System.Math.Sin(t), den.Floor));
            }
        if (den is not null) w.Add(DenStore);
        Windows = w.ToArray();
    }

    /// <summary>La boca, en el suelo, y hacia dónde entra (`cuevas_v2.md` §15.11).</summary>
    public Vector3 Mouth => _up * _g;
    public Vector3 Inward => _e;

    bool _shallow(Vector3 p) => _g - p.Length < Roof + 2;

    Vector3 At(double x, double y, double h) => (_up + (_e * (x / _g)) + (_n * (y / _g))).Normalized() * (_g + h);

    /// <summary>
    /// La de la entrada en [site] (sobre la esfera del mar), o null si ahí no
    /// cabe. [ground]: el suelo natural (0 donde hay agua).
    /// </summary>
    public static Grotto Of(Vector3 site, long seed, double sea, System.Func<double, double, double, double> ground, bool crag = false)
    {
        var up = site.Normalized();
        double g = ground(up.X, up.Y, up.Z);
        if (g < sea + CaveField.EntranceGround) return null;
        ulong h = (ulong)(seed * 7919) ^ (ulong)System.BitConverter.DoubleToInt64Bits(site.X * 3 + site.Y * 5 + site.Z * 7);
        double next()
        {
            h += 0x9E3779B97F4A7C15UL;
            ulong z = h; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; z ^= z >> 31;
            return (z >> 11) * (1.0 / (1UL << 53));
        }
        var axis = System.Math.Abs(up.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e0 = up.Cross(axis).Normalized();
        var n0 = up.Cross(e0);
        double G(Vector3 e, Vector3 n, double x, double y)
        {
            var d = (up + (e * (x / g)) + (n * (y / g))).Normalized();
            return ground(d.X, d.Y, d.Z) - g;
        }
        double gx = G(e0, n0, 4, 0) - G(e0, n0, -4, 0), gy = G(e0, n0, 0, 4) - G(e0, n0, 0, -4);
        // Hacia adentro de la loma; en lo llano, para cualquier lado.
        double ang = gx * gx + gy * gy > 0.25 ? System.Math.Atan2(gy, gx) : next() * System.Math.Tau;
        double a = 17 + 14 * next(), b = a * (0.62 + 0.28 * next()), top = 10 + 6 * next(), bend = (next() < 0.5 ? -1 : 1) * (0.45 + 0.5 * next());
        for (int k = 0; k < 8; k++)
        {
            double q = ang + new[] { 0, 0.6, -0.6, 1.2, -1.2, 1.9, -1.9, 3.14 }[k];
            var e = (e0 * System.Math.Cos(q)) + (n0 * System.Math.Sin(q));
            var n = up.Cross(e);
            // Ladera arriba de la boca no puede haber un despeñadero que la tape.
            if (G(e, n, -3, 0) > 1.2) continue;
            // Con peñasco, se llega caminando de frente: ni por un despeñadero ni desde atrás de una loma (§15.11).
            if (crag)
            {
                double last = 0; bool walk = true;
                for (double x = 1; x <= 8 && walk; x += 1) { double at = G(e, n, -x, 0); walk = last - at < 0.75 && at - last < 0.3 && at < 0.5; last = at; }
                if (!walk || System.Math.Abs(G(e, n, -3, 3) - G(e, n, -3, -3)) > 3.6) continue;
            }
            for (double run = 34; run <= 78; run += 8)
            {
                // Tres tramos: baja derecho, dobla y vuelve a doblar.
                double l = run / 3, q1 = bend, q2 = bend * 0.25;
                double x1 = l, y1 = 0, x2 = x1 + l * System.Math.Cos(q1), y2 = l * System.Math.Sin(q1), x3 = x2 + l * System.Math.Cos(q2), y3 = y2 + l * System.Math.Sin(q2);
                double h0 = MouthRadius * 0.55, h1 = h0 - l * Grade, h2 = h1 - l * Grade, h3 = h2 - l * Grade;
                double floor = h3 - 1.6, cx = x3 + a * 0.72 * System.Math.Cos(q2), cy = y3 + a * 0.72 * System.Math.Sin(q2);
                double cover = 1e9, over = G(e, n, cx, cy); bool dry = true;
                for (int i = 0; i < 12; i++)
                {
                    double t = i * System.Math.Tau / 12, r = i % 2 == 0 ? 0.95 : 0.5, gi = G(e, n, cx + a * r * System.Math.Cos(t), cy + a * r * System.Math.Sin(t));
                    cover = System.Math.Min(cover, gi); over = System.Math.Max(over, gi); dry &= gi + g > sea + 4;
                }
                if (!dry || floor + g < sea - 60) break;
                // Bajo un cerro alto quedaría en la roca dura.
                if (over - floor > CaveField.BottomFull - 4) break;
                if (cover - (floor + top) < Roof) continue;
                // La garganta, con techo: solo la boca ve el cielo.
                if (G(e, n, x1, y1) - h1 < 3.2 || G(e, n, x2, y2) - h2 < 5) continue;
                var legs = new System.Collections.Generic.List<Leg>
                {
                    new(-3.5, 0, h0 + 0.3, MouthRadius, 0, 0, h0, MouthRadius),
                    new(0, 0, h0, MouthRadius, x1, y1, h1, Neck),
                    new(x1, y1, h1, Neck, x2, y2, h2, 2.9),
                    new(x2, y2, h2, 2.9, x3, y3, h3, 2.1),
                    // Ya adentro: la rampa que baja al piso, que ahí es un cuenco.
                    new(x3, y3, h3, 2.1, x3 + 5.4 * System.Math.Cos(q2), y3 + 5.4 * System.Math.Sin(q2), h3 - 5.4 * Grade, 2.1),
                };
                int throat = legs.Count;
                for (int side = -1; side <= 1; side += 2)
                {
                    double t = q2 + side * (0.8 + 0.9 * next()), far = 20 + 14 * next();
                    double sx = cx + a * 0.6 * System.Math.Cos(t), sy = cy + b * 0.6 * System.Math.Sin(t), hx = floor;
                    legs.Add(new(sx, sy, hx, 2.2, sx + far * System.Math.Cos(t), sy + far * System.Math.Sin(t), hx - far * Grade * 0.8, 1.8));
                }
                return new Grotto(up, e, n, g, legs, throat, cx, cy, floor, a, b, top, q2, next() < 0.65, MayDen(site, seed) ? Dig() : null);

                // La guarida, del lado de afuera del codo de la sala de medio camino;
                // si ahí no le queda roca encima, del otro.
                Den Dig()
                {
                    double r = 6.6 + 1.4 * Roll(site, seed + 1), tall = 5.0 + 0.8 * Roll(site, seed + 2), low = h2 - 0.75 * 2.9;
                    foreach (var side in new[] { System.Math.Sign(bend), -System.Math.Sign(bend) })
                    {
                        double t = (q1 + q2) / 2 + side * System.Math.PI / 2, dx = System.Math.Cos(t), dy = System.Math.Sin(t);
                        double away = 2.4 + 4 + r - 1.2, x = x2 + dx * away, y = y2 + dy * away;
                        // Que no se meta en la caverna ni en sus galerías.
                        double ux = x - cx, uy = y - cy, u = (ux * System.Math.Cos(q2) + uy * System.Math.Sin(q2)) / (a + r + 3), v = (uy * System.Math.Cos(q2) - ux * System.Math.Sin(q2)) / (b + r + 3);
                        if (u * u + v * v < 1) continue;
                        bool free = true;
                        for (int i = 0; i < 9 && free; i++)
                        {
                            double w = i * System.Math.Tau / 8, q0 = i < 8 ? r + 1.5 : 0;
                            double roof = G(e, n, x + q0 * System.Math.Cos(w), y + q0 * System.Math.Sin(w));
                            free = roof - (low + tall * (i < 8 ? 0.5 : 1)) > 4 && roof - low < 28 && roof + g > sea + 3;
                        }
                        double st = t - side * 0.75, sx = System.Math.Cos(st), sy = System.Math.Sin(st), lx = x + sx * (r + 3.4), ly = y + sy * (r + 3.4);
                        if (!free || G(e, n, lx, ly) - low < 6.5) continue;
                        return new Den(x, y, low, r, tall, dx, dy,
                            new(x2 + dx * 2.4, y2 + dy * 2.4, low + 0.75 * 1.9, 1.9, x - dx * (r - 1.6), y - dy * (r - 1.6), low + 0.75 * 1.9, 1.9),
                            new(x + sx * (r - 1.2), y + sy * (r - 1.2), low + 0.75 * 1.7, 1.7, lx, ly, low + 0.75 * 2.1, 2.1));
                    }
                    return null;
                }
            }
        }
        return null;
    }

    /// <summary>Si el punto a [len] del centro en la dirección (ux, uy, uz) puede tocarla.</summary>
    public bool Near(double ux, double uy, double uz, double pad = 0)
    {
        if (ux * _up.X + uy * _up.Y + uz * _up.Z < 0.9) return false;
        double x = (ux * _e.X + uy * _e.Y + uz * _e.Z) * _g - _bx, y = (ux * _n.X + uy * _n.Y + uz * _n.Z) * _g - _by, r = _br + pad;
        return x * x + y * y < r * r;
    }

    /// <summary>Si [p] está en la caverna o a menos de [pad] u de ella.</summary>
    public bool InHall(Vector3 p, double pad)
    {
        double len = p.Length, x = p.Dot(_e) / len * _g - _cx, y = p.Dot(_n) / len * _g - _cy, h = len - _g - _floor;
        if (h < -2.2 - _deep - pad || h > _top + pad) return false;
        double u = (x * _cos + y * _sin) / (_a + pad), v = (y * _cos - x * _sin) / (_b + pad);
        return u * u + v * v < 1;
    }

    /// <summary>
    /// Si se pisa con [o]: el piso de una taparía la garganta de la otra y
    /// sus lagos se cortarían entre sí.
    /// </summary>
    public bool Clashes(Grotto o)
    {
        static double Flat(Vector3 a, Vector3 b) => a.DistanceTo(b * (a.Length / b.Length));
        if (Flat(Cavern, o.Cavern) < Length + o.Length + 6) return true;
        foreach (var p in Path) if (Flat(p, o.Cavern) < o.Length + 5) return true;
        foreach (var p in o.Path)
        {
            if (Flat(p, Cavern) < Length + 5) return true;
            foreach (var q in Path) if (Flat(p, q) < 7) return true;
        }
        return false;
    }

    /// <summary>Cuánto queda libre delante de la boca (u), ladera abajo: por ahí se la ve y se entra.</summary>
    public const double Approach = 14;

    /// <summary>Si algo de [radius] u en [p] queda en la llegada: un abanico que se abre hacia afuera.</summary>
    public bool Blocks(Vector3 p, double radius)
    {
        double len = p.Length, x = -p.Dot(_e) / len * _g, y = p.Dot(_n) / len * _g;
        // Ni dentro del peñasco.
        double cx = x + Crag.Inside, away = Crag.Reach - 1.5 + radius;
        if (cx * cx + y * y < away * away) return true;
        return x > -3 && x < Approach + radius && System.Math.Abs(y) < MouthRadius + 0.4 + 0.3 * System.Math.Max(0, x) + radius;
    }

    /// <summary>Si [p] está junto al peñasco de la boca, sobre el suelo o no.</summary>
    public bool ByCrag(Vector3 p)
    {
        double len = p.Length, x = p.Dot(_e) / len * _g - Crag.Inside, y = p.Dot(_n) / len * _g;
        return x * x + y * y < (Crag.Reach - 0.6) * (Crag.Reach - 0.6);
    }

    /// <summary>Si en esa columna pasa la parte de poca hondura: el campo se lee hasta el pasto.</summary>
    public bool Opens(double ux, double uy, double uz)
    {
        double x = (ux * _e.X + uy * _e.Y + uz * _e.Z) * _g, y = (ux * _n.X + uy * _n.Y + uz * _n.Z) * _g;
        foreach (var l in _legs)
        {
            if (l.H1 < -Roof - 6 && l.H0 < -Roof - 6) continue;
            double dx = l.X1 - l.X0, dy = l.Y1 - l.Y0, t = System.Math.Clamp(((x - l.X0) * dx + (y - l.Y0) * dy) / (dx * dx + dy * dy), 0, 1);
            double ex = x - l.X0 - dx * t, ey = y - l.Y0 - dy * t;
            if (ex * ex + ey * ey < 49) return true;
        }
        if (_den is { } den)
        {
            double ex = x - den.X, ey = y - den.Y, r = den.R + 4;
            if (ex * ex + ey * ey < r * r) return true;
            if (den.Door.Foot(x, y).Away < 6 || den.Store.Foot(x, y).Away < 6.5) return true;
        }
        return false;
    }

    /// <summary>
    /// El hueco (u, &gt; 0 hueco) en la dirección (ux, uy, uz) a [len] del
    /// centro. [wx], [wy]: ruidos lentos que la hacen serpentear; [lobe], el
    /// que le da nichos y salientes a la caverna.
    /// También la losa del piso (&lt; 0 adentro), que manda sobre todo hueco.
    /// </summary>
    public (double Air, double Slab) Air(double ux, double uy, double uz, double len, double wx, double wy, double lobe, double rough)
    {
        double x = (ux * _e.X + uy * _e.Y + uz * _e.Z) * _g, y = (ux * _n.X + uy * _n.Y + uz * _n.Z) * _g, h = len - _g;
        // La boca queda donde está: el ruido crece hacia adentro.
        double s = System.Math.Clamp((System.Math.Sqrt(x * x + y * y) - 4) / 14, 0, 1);
        double px = x + Sway * s * wx, py = y + Sway * s * wy;
        double air = -1e9, slab = 1e9;
        foreach (var l in _legs) air = Join(air, l.Air(px, py, h, rough));
        // La losa bajo el piso (< 0 adentro): por donde se camina, las cuevas de
        // ruido de abajo no abren pozos, y dentro de la caverna es la rampa que
        // baja. La altura es la de los tramos pesada por cercanía: con la del más
        // cercano, por dentro de cada codo quedaba un escalón de 0,5 u.
        double away = 1e9, sum = 0, tall = 0, wide = 0;
        for (int i = 0; i < _throat; i++)
        {
            var f = _legs[i].Foot(px, py);
            if (f.Away < away) (away, wide) = (f.Away, f.R);
            double near = f.Away * f.Away + 0.2, weight = 1 / (near * near);
            sum += weight; tall += weight * f.Floor;
        }
        tall /= sum;
        slab = System.Math.Max(System.Math.Max(h - tall, tall - SlabDepth - h), away - wide);
        // La misma rampa con taludes, para donde entra al lago.
        double ramp = System.Math.Max(System.Math.Max(h - tall, tall - SlabDepth - h), (away - wide - System.Math.Max(0, tall - h)) * 0.7);
        if (_den is not null)
        {
            var (den, low) = DenAir(px, py, h, lobe, rough);
            air = Join(air, den);
            slab = System.Math.Min(slab, low);
        }
        // La caverna: una bóveda ancha de piso casi plano.
        double qx = px - _cx, qy = py - _cy, u = (qx * _cos + qy * _sin) / _a, v = (qy * _cos - qx * _sin) / _b;
        double z = h - _floor, w = z > 0 ? z / _top : -z / 2.2, q = System.Math.Sqrt(u * u + v * v + w * w);
        if (q < 1.8)
        {
            double wz = z > 0 ? w / _top : w / 2.2, k = System.Math.Sqrt(u * u / (_a * _a) + v * v / (_b * _b) + wz * wz);
            double room = k < 1e-9 ? 6 : q * (1 - q) / k;
            // En el piso, los nichos se apagan: queda caminable.
            air = Join(air, room + Lobes * lobe * System.Math.Clamp(z / 4, 0.05, 1) + rough * System.Math.Clamp(z / 2, 0.12, 1));
            double rim = (System.Math.Sqrt(u * u + v * v) - 0.95) * _b;
            slab = System.Math.Min(slab, System.Math.Max(System.Math.Max(room, z), System.Math.Max(-2.2 - SlabDepth - z, rim)));
        }
        // La hoya del lago: agua honda, para nadar (`water.md` §20).
        if (Wet && len < _water + 1 && len > _water - _deep - 1)
        {
            var (level, bed) = Lake(ux, uy, uz);
            if (level > 0)
            {
                double basin = System.Math.Min(len - bed, _water + 0.8 - len);
                (air, slab) = (System.Math.Max(air, basin), System.Math.Min(System.Math.Max(slab, basin), ramp));
            }
        }
        return (air, slab);
    }

    /// <summary>
    /// Dónde quedó de verdad el punto [p] del eje cuando los ruidos ([wx],
    /// [wy], leídos en [at]) hacen serpentear la cueva.
    /// </summary>
    public Vector3 Swayed(Vector3 p, Vector3 at, double wx, double wy)
    {
        double k = _g / at.Length, x = at.Dot(_e) * k, y = at.Dot(_n) * k, s = System.Math.Clamp((System.Math.Sqrt(x * x + y * y) - 4) / 14, 0, 1);
        double h = p.Length - _g; k = _g / p.Length;
        return At(p.Dot(_e) * k - Sway * s * wx, p.Dot(_n) * k - Sway * s * wy, h);
    }

    /// <summary>Hasta dónde llega el lago (parte de la caverna) y dónde termina su orilla.</summary>
    const double Shelf = 0.1, Bank = 0.66;

    /// <summary>
    /// El lago del piso (§15.2): su nivel (un radio) en esa columna y el tope
    /// de su lecho de roca, o −∞ si ahí no hay. El lecho sube hasta pasar el
    /// agua en la orilla: el agua nunca termina en el aire.
    /// </summary>
    public (double Level, double Bed) Lake(double ux, double uy, double uz)
    {
        if (!Wet) return (double.NegativeInfinity, double.NegativeInfinity);
        double qx = (ux * _e.X + uy * _e.Y + uz * _e.Z) * _g - _cx, qy = (ux * _n.X + uy * _n.Y + uz * _n.Z) * _g - _cy;
        double t = System.Math.Atan2(qy, qx);
        // La orilla, con entradas y puntas.
        double wave = 1 + 0.10 * System.Math.Sin(2 * t + _cx) + 0.06 * System.Math.Sin(3 * t + _cy) + 0.03 * System.Math.Sin(7 * t);
        double u = (qx * _cos + qy * _sin) / _a, v = (qy * _cos - qx * _sin) / _b, r = System.Math.Sqrt(u * u + v * v) * wave;
        if (r > Bank + 0.12) return (double.NegativeInfinity, double.NegativeInfinity);
        double k = System.Math.Clamp((r - Shelf) / (Bank - Shelf), 0, 1);
        // De [_deep] en el medio a 0,3 u sobre el agua; afuera se hunde.
        double bed = _water - _deep + (_deep + 0.3) * k * k * (3 - 2 * k) - 30 * System.Math.Max(0, r - Bank);
        return (r < Bank ? _water : double.NegativeInfinity, bed);
    }

    /// <summary>La unión suave de dos huecos.</summary>
    public static double Join(double a, double b)
    {
        double h = System.Math.Max(Blend - System.Math.Abs(a - b), 0) / Blend;
        return System.Math.Max(a, b) + h * h * Blend * 0.25;
    }
}
