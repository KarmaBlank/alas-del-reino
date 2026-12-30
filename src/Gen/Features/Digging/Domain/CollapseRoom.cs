// Traducido de features/digging/domain/collapse_room.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La sala de colapso (`cuevas_v3.md` §4.4, etapa 4): donde una familia de
/// diaclasas que no es la principal cruza la galería, el techo se cayó por
/// losas hasta los estratos de arriba.
///
/// - Planta: un paralelogramo entre dos pares de planos de fractura (los
///   de la galería y los de la familia que cruza), verticales.
/// - Techo escalonado: 1–2 escalones, cada uno en un borde de estrato
///   (plano) y más angosto que el de abajo.
/// - Piso: un cono de derrubios sobre el piso del tubo (pendiente ≤ 0,45)
///   con bloques de colapso encima: poliedros angulosos de 1–5 u.
///
/// Todo son planos: el SDF es max y min de distancias a planos.
/// </summary>
public partial class CollapseRoom
{
    /// <summary>Margen desde las puntas de la galería (u).</summary>
    public const double Margin = 14.0;
    /// <summary>La pendiente máxima del cono de derrubios (para |∇| ≤ 1,1).</summary>
    public const double MaxConeSlope = 0.45;
    /// <summary>Los bloques de colapso: semilado de 0,5 a 2,5 u (1–5 u de lado).</summary>
    public const double BlockMin = 0.5;
    /// <summary>Los bloques de colapso: semilado de 0,5 a 2,5 u (1–5 u de lado).</summary>
    public const double BlockMax = 2.5;
    public readonly PhreaticGallery Gallery;
    /// <summary>Dónde cae a lo largo de la galería y su centro en el plano local (a, b).</summary>
    public double Along;
    public (double, double) Center;
    /// <summary>
    /// Las normales (en el plano local a, b) de los dos pares de planos de
    /// fractura: los de la galería y los de la familia que cruza.
    /// </summary>
    public (double, double) N1;
    /// <summary>
    /// Las normales (en el plano local a, b) de los dos pares de planos de
    /// fractura: los de la galería y los de la familia que cruza.
    /// </summary>
    public (double, double) N2;
    /// <summary>
    /// Los escalones: la planta (entre lo y hi sobre n1 y n2) y el techo
    /// (desde el techo del tubo, en altura estratigráfica).
    /// </summary>
    public readonly DartList<(double Hi1, double Hi2, double Lo1, double Lo2, double Roof)> Steps = new DartList<(double Hi1, double Hi2, double Lo1, double Lo2, double Roof)>();
    /// <summary>El piso (desde el techo del tubo) y el cono de derrubios.</summary>
    public double Floor;
    /// <summary>El piso (desde el techo del tubo) y el cono de derrubios.</summary>
    public double ConeRadius;
    /// <summary>El piso (desde el techo del tubo) y el cono de derrubios.</summary>
    public double ConeHeight;
    public (double, double) ConeCenter;
    public double _coneNorm;
    /// <summary>Los bloques de colapso.</summary>
    public readonly DartList<CollapseBlock> Blocks = new DartList<CollapseBlock>();

    public CollapseRoom(PhreaticGallery gallery, long id = 0)
    {
        this.Gallery = gallery;
        var g = Gallery.Geology;
        long h = g.Seed * 7349 + id * 211 + 17;
        double next()
        {
            h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
            return g.Unit(h);
        }
        // Dónde: el primer cruce (desde un punto por semilla) de una diaclasa
        // de otra familia con el techo, con un ángulo de ≥ 25° con el rumbo.
        double half = (Gallery.Length / 2L) - Margin;
        double start = (-half) + next() * 2L * half;
        double a0 = DartDouble.Nan;
        (double, double) n2 = (0.0, 0.0);
        for (double k = 0.0; k < 2L * half; k += 0.5)
        {
            double a = (-half) + (D.Mod((start + half + k), (2L * half)));
            (double, double, double) p = Gallery.OnCurve(a, 0.0, -0.1).P;
            (double Distance, long Family) f = g.FractureAt(p.Item1, p.Item2, p.Item3);
            if ((f.Family == 0) || f.Distance > 0.6)
            {
                continue;
            }
            (double, double) n = _inPlane(g.Families[f.Family].Pole);
            var (_, f12, _) = Gallery.Meander.Eval(a);
            double tl2 = System.Math.Sqrt(1L + f12 * f12);
            // Ángulo entre la diaclasa y el rumbo de la galería.
            double along = System.Math.Abs((n.Item1 + n.Item2 * f12)) / tl2;
            if (along < System.Math.Sin((25L * System.Math.PI) / 180L))
            {
                continue;
            }
            a0 = a;
            n2 = n;
            break;
        }
        if (double.IsNaN(a0))
        {
            // Sin cruce: una diagonal a 50° (no pasa con las familias de hoy).
            a0 = start;
            n2 = (System.Math.Cos(0.87), System.Math.Sin(0.87));
        }
        var (f0, f1, _) = Gallery.Meander.Eval(a0);
        double tl = System.Math.Sqrt(1L + f1 * f1);
        N1 = ((-f1) / tl, 1L / tl);
        this.N2 = n2;
        Along = a0;
        Center = (a0, f0);
        // Planta: el ancho del tubo más 2,5–5 u de cada lado, y 4–7 u de cada
        // lado a través de la diaclasa.
        double w0 = 0.5 * Gallery.WidthAt(a0 + (Gallery.Length / 2L));
        double c1 = CollapseRoomLib._dot2(Center, N1);
        double c2 = CollapseRoomLib._dot2(Center, n2);
        double w1 = w0 + 2.5 + 2.5 * next();
        double w2 = 4L + 3L * next();
        long steps = (next() < 0.6) ? 2L : 1L;
        double lo1 = c1 - w1 * (0.8 + 0.4 * next());
        double hi1 = c1 + w1 * (0.8 + 0.4 * next());
        double lo2 = c2 - w2 * (0.8 + 0.4 * next());
        double hi2 = c2 + w2 * (0.8 + 0.4 * next());
        for (long k = 0; k < steps; k++)
        {
            if (k > 0)
            {
                // Cada escalón, 1,2–2,5 u más adentro por lado.
                double inset()
                {
                    return 1.2 + 1.3 * next();
                }
                lo1 += inset();
                hi1 -= inset();
                lo2 += inset();
                hi2 -= inset();
            }
            // El techo: el borde inferior de un estrato más arriba (plano).
            double roof = g.LayerBottom(Gallery.CeilingLayer + 1 + k) - Gallery.Ceiling;
            this.Steps.Add((Hi1: hi1, Hi2: hi2, Lo1: lo1, Lo2: lo2, Roof: roof));
        }
        // El piso: el del tubo, con el cono de derrubios debajo de donde cayó
        // el techo (el escalón más alto).
        Floor = Gallery.FloorAt(a0);
        (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) top = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)this.Steps.Last);
        double m1 = 0.5 * (top.Lo1 + top.Hi1) + (next() - 0.5) * 0.3 * (top.Hi1 - top.Lo1);
        double m2 = 0.5 * (top.Lo2 + top.Hi2) + (next() - 0.5) * 0.3 * (top.Hi2 - top.Lo2);
        ConeCenter = _fromSlabs(m1, m2);
        ConeRadius = ((0.85 * System.Math.Min(hi1 - lo1, hi2 - lo2)) / 2L) + 1.5;
        ConeHeight = System.Math.Min(MaxConeSlope * ConeRadius, 1L + 1.5 * next());
        _coneNorm = System.Math.Sqrt(1L + D.Pow(ConeHeight / ConeRadius, 2L));
        _breakdown(next);
    }

    /// <summary>El radio en el plano que encierra la sala (para descartar rápido).</summary>
    public double Reach
    {
        get
        {
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)Steps.First);
            double a = (s.Hi1 - s.Lo1) / 2L;
            double b = (s.Hi2 - s.Lo2) / 2L;
            // Paralelogramo: la diagonal sobre el seno del ángulo entre normales.
            double sin = System.Math.Abs((N1.Item1 * N2.Item2 - N1.Item2 * N2.Item1));
            return ((a + b) / sin) + 1L;
        }
    }

    /// <summary>La altura del piso de derrubios a [r] u del centro del cono.</summary>
    public double FloorAt(double r)
    {
        return Floor + ConeHeight * System.Math.Max(0.0, 1L - (r / ConeRadius));
    }

    /// <summary>
    /// El SDF de la sala vacía (negativo en el aire) en coordenadas locales
    /// de la galería, y qué superficie es.
    /// </summary>
    public (double Distance, GallerySurface Surface) EvaluateLocal(double a, double b, double t)
    {
        double s1 = a * N1.Item1 + b * N1.Item2;
        double s2 = a * N2.Item1 + b * N2.Item2;
        // El piso: el plano del tubo y el cono (max: continuo en el borde).
        double ca = a - ConeCenter.Item1;
        double cb = b - ConeCenter.Item2;
        double r = System.Math.Sqrt(ca * ca + cb * cb);
        double cone = (Floor + ConeHeight * (1L - (r / ConeRadius)) - t) / _coneNorm;
        double fl = System.Math.Max(Floor - t, cone);
        double best = DartDouble.Infinity;
        var kind = GallerySurface.Wall;
        foreach ((double Hi1, double Hi2, double Lo1, double Lo2, double Roof) st in Steps)
        {
            double wall = System.Math.Max(System.Math.Max(st.Lo1 - s1, s1 - st.Hi1), System.Math.Max(st.Lo2 - s2, s2 - st.Hi2));
            double roof = t - st.Roof;
            double d = System.Math.Max(System.Math.Max(wall, roof), fl);
            if (d < best)
            {
                best = d;
                // Derrubios solo en la superficie del piso (más abajo es roca).
                kind = (d == fl) ? ((t > Floor - 0.5) ? GallerySurface.Sediment : GallerySurface.Wall) : (d == roof) ? GallerySurface.Roof : GallerySurface.Wall;
            }
        }
        return (Distance: best, Surface: kind);
    }

    /// <summary>
    /// El cono de derrubios como roca (positivo adentro), solo dentro de la
    /// planta: rellena también el tubo que pasa por debajo (con la unión
    /// sola, el tubo dejaba el cono hueco y los bloques quedaban flotando).
    /// </summary>
    public double ConeRock(double a, double b, double t)
    {
        double s1 = a * N1.Item1 + b * N1.Item2;
        double s2 = a * N2.Item1 + b * N2.Item2;
        (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) st = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)Steps.First);
        double inside = System.Math.Max(System.Math.Max(st.Lo1 - s1, s1 - st.Hi1), System.Math.Max(st.Lo2 - s2, s2 - st.Hi2));
        double ca = a - ConeCenter.Item1;
        double cb = b - ConeCenter.Item2;
        double r = System.Math.Sqrt(ca * ca + cb * cb);
        double cone = (Floor + ConeHeight * (1L - (r / ConeRadius)) - t) / _coneNorm;
        return System.Math.Min(cone, -inside);
    }

    /// <summary>El punto del plano local en (s1, s2) sobre las dos normales.</summary>
    public (double, double) _fromSlabs(double s1, double s2)
    {
        double det = N1.Item1 * N2.Item2 - N1.Item2 * N2.Item1;
        return ((s1 * N2.Item2 - s2 * N1.Item2) / det, (N1.Item1 * s2 - N2.Item1 * s1) / det);
    }

    /// <summary>
    /// Los bloques de colapso: losas del techo caídas (más anchas que altas,
    /// como el estrato del que salieron), apoyadas y medio hundidas en el
    /// cono, giradas y tumbadas, con tres esquinas cortadas
    /// ([CollapseBlock.tumbled]).
    /// </summary>
    public void _breakdown(System.Func<double> next)
    {
        (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) top = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)Steps.Last);
        (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) @base = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)Steps.First);
        double area = (@base.Hi1 - @base.Lo1) * (@base.Hi2 - @base.Lo2);
        long count = D.Clamp(D.Round((area / 9L)), 8L, 28L);
        var (ex, ey, ez) = Gallery.E1;
        var (fx, fy, fz) = Gallery.E2;
        var (dx, dy) = Gallery.Dir;
        (double, double, double) A = (ex * dx + fx * dy, ey * dx + fy * dy, ez * dx + fz * dy);
        (double, double, double) B = ((-ex) * dy + fx * dx, (-ey) * dy + fy * dx, (-ez) * dy + fz * dx);
        (double, double, double) N = Gallery.Normal;
        long tries = 0;
        while (Blocks.Length < count && tries++ < count * 8)
        {
            double u = next();
            double size = BlockMin + (BlockMax - BlockMin) * u * u * u;
            double hx = size;
            double hz = size * (0.6 + 0.4 * next());
            double hy = size * (0.35 + 0.35 * next());
            // Más bloques bajo el escalón alto (de ahí cayeron).
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) st = (next() < 0.6) ? top : @base;
            double pad = System.Math.Min(hx, 1.0);
            double s1 = st.Lo1 + pad + next() * System.Math.Max(0.1, st.Hi1 - st.Lo1 - 2L * pad);
            double s2 = st.Lo2 + pad + next() * System.Math.Max(0.1, st.Hi2 - st.Lo2 - 2L * pad);
            var (a, b) = _fromSlabs(s1, s2);
            double r = System.Math.Sqrt(D.Pow(a - ConeCenter.Item1, 2L) + D.Pow(b - ConeCenter.Item2, 2L));
            // Apoyado y hundido un 40 % en los derrubios.
            (double, double, double) c = Gallery.PointAt(a, b, FloorAt(r) + hy * 0.6);
            // No encima de otro (se apoyarían de canto): uno por lugar.
            bool clash = false;
            foreach (var o in Blocks)
            {
                double dd = System.Math.Sqrt(D.Pow(o.C.Item1 - c.Item1, 2L) + D.Pow(o.C.Item2 - c.Item2, 2L) + D.Pow(o.C.Item3 - c.Item3, 2L));
                if (dd < 0.7 * (o.Reach + System.Math.Sqrt(hx * hx + hy * hy + hz * hz)))
                {
                    clash = true;
                    break;
                }
            }
            if (clash)
            {
                continue;
            }
            Blocks.Add(CollapseBlock.Tumbled(c, (hx, hy, hz), next, A, B, N));
        }
    }

    /// <summary>La normal de una familia ([pole]) en el plano local (a, b).</summary>
    public (double, double) _inPlane((double, double, double) pole)
    {
        double lx = CollapseRoomLib._dot3(pole, Gallery.E1);
        double ly = CollapseRoomLib._dot3(pole, Gallery.E2);
        var (dx, dy) = Gallery.Dir;
        double pa = lx * dx + ly * dy;
        double pb = (-lx) * dy + ly * dx;
        double l = System.Math.Sqrt(pa * pa + pb * pb);
        return (pa / l, pb / l);
    }
}

/// <summary>
/// Un bloque de colapso: una caja ([half] sobre [axes]) con tres esquinas
/// cortadas por planos. Max de planos: exacto adentro, 1-Lipschitz afuera.
/// </summary>
public partial class CollapseBlock
{
    public readonly (double, double, double) C;
    public readonly DartList<(double, double, double)> Axes;
    public readonly (double, double, double) Half;
    public readonly DartList<((double, double, double), double)> Cuts;
    public readonly double Reach;

    public CollapseBlock((double, double, double) c, DartList<(double, double, double)> axes, (double, double, double) half, DartList<((double, double, double), double)> cuts)
    {
        this.C = c;
        this.Axes = axes;
        this.Half = half;
        this.Cuts = cuts;
        this.Reach = System.Math.Sqrt(half.Item1 * half.Item1 + half.Item2 * half.Item2 + half.Item3 * half.Item3);
    }

    /// <summary>
    /// Un bloque caído en [c] con semilados [half] (x, alto, z): girado al
    /// azar alrededor de [up], tumbado hasta ±17° y con tres esquinas de
    /// arriba cortadas por planos al 55–80 % del semidiagonal. Nunca una de
    /// abajo: le sacaba la parte hundida y quedaba flotando. [a] y [b]: dos
    /// direcciones ⟂ a [up] y entre sí.
    /// </summary>
    public static CollapseBlock Tumbled((double, double, double) c, (double, double, double) half, System.Func<double> next, (double, double, double) a, (double, double, double) b, (double, double, double) up)
    {
        var (hx, hy, hz) = half;
        double yaw = next() * System.Math.PI;
        double tilt = (next() - 0.5) * 0.6;
        double cy = System.Math.Cos(yaw);
        double sy = System.Math.Sin(yaw);
        (double, double, double) ax = CollapseRoomLib._add(CollapseRoomLib._scale(a, cy), CollapseRoomLib._scale(b, sy));
        (double, double, double) bx0 = CollapseRoomLib._add(CollapseRoomLib._scale(a, -sy), CollapseRoomLib._scale(b, cy));
        double ct = System.Math.Cos(tilt);
        double st = System.Math.Sin(tilt);
        (double, double, double) bx = CollapseRoomLib._add(CollapseRoomLib._scale(bx0, ct), CollapseRoomLib._scale(up, st));
        (double, double, double) u = CollapseRoomLib._add(CollapseRoomLib._scale(bx0, -st), CollapseRoomLib._scale(up, ct));
        DartList<((double, double, double), double)> cuts = new DartList<((double, double, double), double)>();
        for (long i = 0; i < 3; i++)
        {
            (double, double, double) v = CollapseRoomLib._unit((((next() < 0.5) ? -1L : 1L) * (0.3 + next()), ((i == 0) ? 1L : ((next() < 0.5) ? 1L : 1L)) * (0.3 + next()), ((next() < 0.5) ? -1L : 1L) * (0.3 + next())));
            double reachOf = System.Math.Abs(v.Item1) * hx + System.Math.Abs(v.Item2) * hy + System.Math.Abs(v.Item3) * hz;
            cuts.Add((v, reachOf * (0.55 + 0.25 * next())));
        }
        return new CollapseBlock(c, DartList<(double, double, double)>.Of(new (double, double, double)[] { ax, u, bx }), half, cuts);
    }

    /// <summary>La distancia (positiva afuera).</summary>
    public double Distance(double px, double py, double pz)
    {
        (double, double, double) q = (px - C.Item1, py - C.Item2, pz - C.Item3);
        double x = CollapseRoomLib._dot3(q, Axes[0]);
        double y = CollapseRoomLib._dot3(q, Axes[1]);
        double z = CollapseRoomLib._dot3(q, Axes[2]);
        double d = System.Math.Max(System.Math.Max(System.Math.Abs(x) - Half.Item1, System.Math.Abs(y) - Half.Item2), System.Math.Abs(z) - Half.Item3);
        foreach (var it1_ in Cuts)
        {
            (double, double, double) n = it1_.Item1;
            double off = it1_.Item2;
            d = System.Math.Max(d, x * n.Item1 + y * n.Item2 + z * n.Item3 - off);
        }
        return d;
    }
}

/// <summary>La galería con su sala de colapso, facetada (§4.3 y §4.4).</summary>
public partial class CollapseCave
{
    public readonly PhreaticGallery Gallery;
    public readonly CollapseRoom Room;
    public DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> _tubeBlocks;
    public FacetRock Facets;

    public CollapseCave(PhreaticGallery gallery, CollapseRoom room)
    {
        this.Gallery = gallery;
        this.Room = room;
        // Los bloques caídos del tubo que quedarían dentro de la sala se
        // sacan: los tapa el cono.
        _tubeBlocks = D.Build(new DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)>(), l2_ =>
        {
            foreach ((double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half) b in Gallery.Blocks)
            {
                if (_roomDistance(b.C.Item1, b.C.Item2, b.C.Item3) > 0L)
                {
                    l2_.Add(b);
                }
            }
        });
        var g = Gallery.Geology;
        Facets = new FacetRock(seed: g.Seed * 977 + 53, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) => PhreaticGallery.FacetKindOf(EvaluateBase(x, y, z).Surface), bias: D.Build(new DartList<(double, double, double)>(), l3_ =>
        {
            l3_.Add(Gallery.Normal);
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in g.Families)
            {
                l3_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => g.FractureAt(x, y, z).Distance < PhreaticGallery.BlockFracture);
    }

    public double _roomDistance(double x, double y, double z)
    {
        (double A, double B, double T) l = Gallery.Local(x, y, z);
        return Room.EvaluateLocal(l.A, l.B, l.T).Distance;
    }

    public double Distance(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Distance;
    }

    public GallerySurface SurfaceAt(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Surface;
    }

    public (double Distance, GallerySurface Surface) Evaluate(double px, double py, double pz)
    {
        (double Distance, GallerySurface Surface) b = EvaluateBase(px, py, pz);
        if (b.Surface == GallerySurface.Block)
        {
            return b;
        }
        (double Distance, bool Facet) f = Facets.Apply(px, py, pz, b.Distance);
        return f.Facet ? (Distance: f.Distance, Surface: GallerySurface.Wall) : b;
    }

    /// <summary>Sin facetas: el tubo, la sala (unión exacta) y los bloques de colapso.</summary>
    public (double Distance, GallerySurface Surface) EvaluateBase(double px, double py, double pz)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) at = Gallery.Coords(px, py, pz);
        (double Distance, GallerySurface Surface) t = Gallery.EvaluateBase(px, py, pz, only: _tubeBlocks, at: at);
        double d = t.Distance;
        var kind = t.Surface;
        double da = at.A - Room.Center.Item1;
        double db = at.B - Room.Center.Item2;
        // Lejos de la sala no hace falta mirarla.
        double far = System.Math.Sqrt(da * da + db * db) - Room.Reach;
        if (far < System.Math.Abs(d) + 1L)
        {
            (double Distance, GallerySurface Surface) r = Room.EvaluateLocal(at.A, at.B, at.T);
            if (r.Distance < d)
            {
                d = r.Distance;
                kind = r.Surface;
            }
            // El cono es roca también donde pasa el tubo.
            double cone = Room.ConeRock(at.A, at.B, at.T);
            if (cone > d)
            {
                d = cone;
                // Debajo del piso es roca común, no derrubio.
                kind = (at.T > Room.Floor - 0.5) ? GallerySurface.Sediment : GallerySurface.Wall;
            }
            // Los bloques de colapso son roca dentro del aire.
            foreach (var bl in Room.Blocks)
            {
                double dx = px - bl.C.Item1;
                double dy = py - bl.C.Item2;
                double dz = pz - bl.C.Item3;
                double @out = System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - bl.Reach;
                if (@out > (-d))
                {
                    continue;
                }
                double e = -bl.Distance(px, py, pz);
                if (e > d)
                {
                    d = e;
                    kind = GallerySurface.Block;
                }
            }
        }
        return (Distance: d, Surface: kind);
    }
}
public static partial class CollapseRoomLib
{

    public static double _dot2((double, double) a, (double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2;
    }

    public static double _dot3((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static (double, double, double) _add((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 + b.Item1, a.Item2 + b.Item2, a.Item3 + b.Item3);
    }

    public static (double, double, double) _scale((double, double, double) a, double k)
    {
        return (a.Item1 * k, a.Item2 * k, a.Item3 * k);
    }

    public static (double, double, double) _unit((double, double, double) a)
    {
        double l = System.Math.Sqrt(CollapseRoomLib._dot3(a, a));
        return (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }
}
