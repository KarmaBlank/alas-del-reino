// Traducido de core/ui/hud_icon_sdf.dart.
#nullable disable
namespace Worldloom.Core.Ui;


/// <summary>
/// Íconos del HUD por fórmulas (`docs/specs/iconografia.md`): cada uno
/// es un campo de distancia con signo (SDF) 2D armado con primitivas y
/// operaciones (unión, resta, intersección, redondeo). El contorno, el
/// halo y el brillo salen del mismo campo. Dart puro: se prueba y se
/// rasteriza sin motor.
///
/// Coordenadas: grilla de 24 × 24 con el origen en el centro, x a la
/// derecha e y **hacia arriba** (como en las fórmulas).
/// </summary>
public sealed partial class HudIcon : DartEnum
{
    public static readonly HudIcon Vida = new("vida", 0);
    public static readonly HudIcon Estamina = new("estamina", 1);
    public static readonly HudIcon Hambre = new("hambre", 2);
    public static readonly HudIcon Armadura = new("armadura", 3);
    public static readonly HudIcon Complemento = new("complemento", 4);
    public static readonly HudIcon Mana = new("mana", 5);

    public static readonly DartList<HudIcon> Values = DartList<HudIcon>.Unmodifiable(new HudIcon[] { Vida, Estamina, Hambre, Armadura, Complemento, Mana });

    private HudIcon(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Colores (ARGB) de la UI (`ui_tokens.dart`) y de los estados (§2 I5).</summary>
public static partial class HudIconPalette
{
    public const long Ink = 4282199583;
    public const long Paper = 4294306769;
    public const long Vida = 4292429631;
    public const long Estamina = 4286300762;
    public const long Hambre = 4292453441;
    public const long Armadura = 4287603637;
    public const long Complemento = 4292912698;
    public const long Gema = 4282360730;
    public const long Mana = 4283079664;
}

/// <summary>
/// Una capa: su campo, su relleno (y el de la mitad x &gt; 0, si es de dos
/// tonos) y si lleva brillo.
/// </summary>
public partial class HudIconLayer
{
    public readonly System.Func<double, double, double> Sdf;
    public readonly long Fill;
    public readonly long? FillRight;
    public readonly bool Glint;

    public HudIconLayer(System.Func<double, double, double> sdf, long fill, long? fillRight = default, bool glint = false)
    {
        this.Sdf = sdf;
        this.Fill = fill;
        this.FillRight = fillRight;
        this.Glint = glint;
    }
}
public static partial class HudIconSdfLib
{
    /// <summary>Grosor del contorno y del halo (§2 I3), en unidades de la grilla.</summary>
    public const double HudIconStroke = 1.7;
    /// <summary>Grosor del contorno y del halo (§2 I3), en unidades de la grilla.</summary>
    public const double HudIconHalo = 1.2;
    /// <summary>Redondeo de la punta de la gota.</summary>
    public const double HudDropRound = 0.4;
    /// <summary>Redondeo de las esquinas del rayo: apenas (0,5).</summary>
    public const double HudBoltRound = 0.5;

    // --- Primitivas (Inigo Quilez, «2D distance functions») ---------------
    public static double _len(double x, double y)
    {
        return System.Math.Sqrt(x * x + y * y);
    }

    /// <summary>Círculo de radio [r] con centro en ([cx], [cy]).</summary>
    public static double SdCircle(double x, double y, double cx, double cy, double r)
    {
        return HudIconSdfLib._len(x - cx, y - cy) - r;
    }

    /// <summary>
    /// Elipse de semiejes [a] (a lo largo de [angle]) y [b], centro (cx, cy).
    /// Aproximada: (|p/ab| − 1)·min(a, b); exacta en el borde.
    /// </summary>
    public static double SdEllipse(double x, double y, double cx, double cy, double a, double b, double angle)
    {
        double c = System.Math.Cos(angle);
        double s = System.Math.Sin(angle);
        double u = (x - cx) * c + (y - cy) * s;
        double v = (-(x - cx)) * s + (y - cy) * c;
        return (HudIconSdfLib._len(u / a, v / b) - 1L) * System.Math.Min(a, b);
    }

    /// <summary>
    /// Cápsula de radios distintos: de (ax, ay) con radio [ra] a (bx, by)
    /// con radio [rb] (`sdUnevenCapsule`, en cualquier dirección).
    /// </summary>
    public static double SdTaperedSegment(double x, double y, double ax, double ay, double bx, double by, double ra, double rb)
    {
        double dx = bx - ax;
        double dy = by - ay;
        double h = HudIconSdfLib._len(dx, dy);
        double ux = dx / h;
        double uy = dy / h;
        // Al eje del tramo: q.x de costado, q.y a lo largo.
        double px = x - ax;
        double py = y - ay;
        double qy = px * ux + py * uy;
        double qx = System.Math.Abs((px * uy - py * ux));
        double b = (ra - rb) / h;
        double a = System.Math.Sqrt(1L - b * b);
        double k = qx * (-b) + qy * a;
        // cruz con (−b, a)
        if (k < 0L)
        {
            return HudIconSdfLib._len(qx, qy) - ra;
        }
        if (k > a * h)
        {
            return HudIconSdfLib._len(qx, qy - h) - rb;
        }
        return qx * a + qy * b - ra;
    }

    /// <summary>
    /// Polígono cerrado (`sdPolygon`, exacto): distancia al borde más
    /// cercano, con signo por la regla del número de vueltas.
    /// </summary>
    public static double SdPolygon(double x, double y, DartList<(double, double)> v)
    {
        double d = DartDouble.Infinity;
        bool inside = false;
        for (long i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            var (ax, ay) = v[j];
            var (bx, by) = v[i];
            double ex = bx - ax;
            double ey = by - ay;
            double wx = x - ax;
            double wy = y - ay;
            double h = D.Clamp((double)((wx * ex + wy * ey) / (ex * ex + ey * ey)), 0.0, 1.0);
            d = System.Math.Min(d, HudIconSdfLib._len(wx - ex * h, wy - ey * h));
            if (((ay > y) != (by > y)) && x < ax + (((y - ay) * ex) / ey))
            {
                inside = !inside;
            }
        }
        return inside ? -d : d;
    }

    /// <summary>
    /// Corazón (`sdHeart`): dos círculos de radio √2/4 en (±¼, ¾) y la cuña
    /// hasta la punta (0, 0); alto ≈ 1,1.
    /// </summary>
    public static double SdHeart(double x, double y)
    {
        x = System.Math.Abs(x);
        double dot2(double a, double b)
        {
            return a * a + b * b;
        }
        if (y + x > 1L)
        {
            return System.Math.Sqrt(dot2(x - 0.25, y - 0.75)) - (D.Sqrt2 / 4L);
        }
        double m = 0.5 * System.Math.Max(x + y, 0.0);
        return System.Math.Sqrt(System.Math.Min(dot2(x, y - 1L), dot2(x - m, y - m))) * D.Sign((x - y));
    }

    /// <summary>
    /// Arco de circunferencia de (ax, ay) a (bx, by) que se comba [bulge]
    /// hacia la derecha del avance; grosor 0 (el contorno le da el ancho).
    /// </summary>
    public static double SdArc(double x, double y, double ax, double ay, double bx, double by, double bulge)
    {
        double mx = (ax + bx) / 2L;
        double my = (ay + by) / 2L;
        double dx = bx - ax;
        double dy = by - ay;
        double l = HudIconSdfLib._len(dx, dy);
        // La comba va a la derecha del avance; el centro, del otro lado.
        double ux = dy / l;
        double uy = (-dx) / l;
        double half = l / 2L;
        double r = (half * half + bulge * bulge) / (2L * bulge);
        double cx = mx - ux * (r - bulge);
        double cy = my - uy * (r - bulge);
        // Del lado de la comba (más allá de la cuerda), la circunferencia; del
        // otro, la punta más cercana.
        if ((x - mx) * ux + (y - my) * uy >= 0L)
        {
            return System.Math.Abs((HudIconSdfLib._len(x - cx, y - cy) - r));
        }
        return System.Math.Min(HudIconSdfLib._len(x - ax, y - ay), HudIconSdfLib._len(x - bx, y - by));
    }

    // --- Operaciones ------------------------------------------------------
    public static double OpUnion(double a, double b)
    {
        return System.Math.Min(a, b);
    }

    public static double OpSubtract(double a, double b)
    {
        return System.Math.Max(a, -b);
    }

    public static double OpIntersect(double a, double b)
    {
        return System.Math.Max(a, b);
    }

    public static double OpRound(double d, double r)
    {
        return d - r;
    }

    /// <summary>Las capas de [icon], de abajo arriba (§3 de la spec: las fórmulas).</summary>
    public static DartList<HudIconLayer> HudIconLayers(HudIcon icon, bool mono = false)
    {
        const long p = 4294306769;
        long fill(long c)
        {
            return mono ? p : c;
        }
        switch (icon)
        {
            case var c1_ when c1_ == HudIcon.Vida:
                // Corazón de 15,3 de escala con la punta en y = −8,6.
                const double k = 15.3;
                const double tip = -8.6;
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdHeart(x / k, (y - tip) / k) * k, fill(HudIconPalette.Vida), glint: true),
                });
            case var c2_ when c2_ == HudIcon.Estamina:
                // Rayo clásico de bordes rectos: polígono de 7 vértices que salen
                // de 8 parámetros (§3.3). Corte recto arriba (como el escudo),
                // flancos con pendiente k, escalón y punta aguda abajo.
                var verts = HudIconSdfLib.HudBoltVertices();
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(HudIconSdfLib.SdPolygon(x, y, verts), HudIconSdfLib.HudBoltRound), fill(HudIconPalette.Estamina), glint: true),
                });
            case var c3_ when c3_ == HudIcon.Hambre:
                // Hueso: cápsula de (1,2; −1,2) a (5,2; −5,2), radio 1,8, y dos
                // cóndilos de radio 2,1 en su punta, a 1,7 de costado (⊥ al hueso).
                const double ex = 5.2;
                const double ey = -5.2;
                const double off = 1.2020815280171306;
                double bone(double x, double y)
                {
                    return HudIconSdfLib.OpUnion(HudIconSdfLib.SdTaperedSegment(x, y, 1.2, -1.2, ex, ey, 1.8, 1.8), HudIconSdfLib.OpUnion(HudIconSdfLib.SdCircle(x, y, ex + off, ey + off, 2.1), HudIconSdfLib.SdCircle(x, y, ex - off, ey - off, 2.1)));
                }
                // Carne: elipse de semiejes 7 × 5,2 a −45° (hacia el hueso), con
                // centro en (−2,8; 2,8); deja ver 3 unidades de hueso.
                double meat(double x, double y)
                {
                    return HudIconSdfLib.SdEllipse(x, y, -2.8, 2.8, 7.0, 5.2, (-System.Math.PI) / 4L);
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(bone, p),
                    new HudIconLayer(meat, fill(HudIconPalette.Hambre), glint: true),
                });
            case var c4_ when c4_ == HudIcon.Armadura:
                // Ojiva: dos círculos de radio R = 22,43 con centro en (±14,63;
                // 8,4) (lados verticales arriba en x = ±7,8 y punta en (0; −8,6)),
                // cortados por el semiplano y < 8,4; redondeo 1 (la intersección
                // deja una punta y el halo saldría en cuña).
                const double r = 22.43;
                const double c = 14.63;
                const double top = 8.4;
                const double round = 1.0;
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(HudIconSdfLib.OpIntersect(HudIconSdfLib.OpIntersect(HudIconSdfLib.SdCircle(x, y, c, top, r - round), HudIconSdfLib.SdCircle(x, y, -c, top, r - round)), y - (top - round)), round), fill(HudIconPalette.Armadura), fillRight: mono ? 0xFFC9BFAEL : HudIconSdfLib._shade(HudIconPalette.Armadura, 0.78), glint: true),
                });
            case var c5_ when c5_ == HudIcon.Complemento:
                // Medallón: anillo = círculo(6,6) − círculo(3,4) en (0; −2,8);
                // gema: círculo(2,6); cordón: dos arcos de (∓6; 9,4) a (0; 3,4)
                // que se comban 1,2 hacia afuera y abajo, como un cordón que cuelga.
                const double cy = -2.8;
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdArc(-System.Math.Abs(x), y, -6.0, 9.4, 0.0, 3.4, 1.2), HudIconPalette.Ink),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpSubtract(HudIconSdfLib.SdCircle(x, y, 0.0, cy, 6.6), HudIconSdfLib.SdCircle(x, y, 0.0, cy, 3.4)), fill(HudIconPalette.Complemento), glint: true),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 0.0, cy, 2.6), mono ? HudIconPalette.Ink : HudIconPalette.Gema, glint: true),
                });
            case var c6_ when c6_ == HudIcon.Mana:
                // Gota: círculo ∪ cuña tangente hasta la punta (§3.3).
                (double Cy, double R, DartList<(double, double)> Wedge) drop = HudIconSdfLib.HudDropShape();
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(HudIconSdfLib.OpUnion(HudIconSdfLib.SdCircle(x, y, 0.0, drop.Cy, drop.R), HudIconSdfLib.SdPolygon(x, y, drop.Wedge)), HudIconSdfLib.HudDropRound), fill(HudIconPalette.Mana), glint: true),
                });
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// La gota (§3.3): círculo de radio [r] con centro en (0, [cy]) y la cuña
    /// desde la punta (0, [tipY]) hasta los dos puntos de tangencia, que
    /// salen de sen α = r / (tipY − cy). La cuña cierra en el centro.
    /// </summary>
    public static (double Cy, double R, DartList<(double, double)> Wedge) HudDropShape(double cy = -2.6, double r = 6.4, double tipY = 8.6)
    {
        double l = tipY - cy;
        double sinA = r / l;
        double cosA = System.Math.Sqrt(1L - sinA * sinA);
        // Tangencia: a distancia l·cos α de la punta, girada α del eje.
        double tl = l * cosA;
        double px = tl * sinA;
        double py = tipY - tl * cosA;
        return (Cy: cy, R: r, Wedge: DartList<(double, double)>.Of(new (double, double)[] { (0.0, tipY), (px, py), (0.0, cy), (-px, py) }));
    }

    public static long _shade(long argb, double k)
    {
        long ch(long s)
        {
            return D.Clamp(D.Round((((D.Shr(argb, s)) & 0xFF) * k)), 0L, 255L);
        }
        return ((0xFF000000L | (D.Shl(ch(16L), 16))) | (D.Shl(ch(8L), 8))) | ch(0L);
    }

    /// <summary>
    /// Color de un punto (ARGB; alfa 0 si no hay nada), en la grilla con y
    /// hacia arriba.
    /// </summary>
    public static long HudIconSample(DartList<HudIconLayer> layers, double x, double y, double halo = 1.2)
    {
        const double half = 0.85;
        double d = DartDouble.Infinity;
        foreach (var l in layers)
        {
            d = System.Math.Min(d, l.Sdf(x, y));
        }
        if (d >= half + halo)
        {
            return 0;
        }
        long color = HudIconPalette.Paper;
        // el halo
        foreach (var l in layers)
        {
            double ld = l.Sdf(x, y);
            if (ld >= half)
            {
                continue;
            }
            if (ld > (-half))
            {
                color = HudIconPalette.Ink;
                continue;
            }
            color = ((l.FillRight is not null) && x > 0L) ? l.FillRight.Value : l.Fill;
            if (l.Glint)
            {
                // Brillo: una franja adentro del borde (−3,6 < d < −1,4) donde el
                // gradiente mira a la luz (arriba a la izquierda).
                const double e = 0.05;
                double gx = l.Sdf(x + e, y) - l.Sdf(x - e, y);
                double gy = l.Sdf(x, y + e) - l.Sdf(x, y - e);
                double g = HudIconSdfLib._len(gx, gy);
                if (g > 1e-9 && ld > (-3.6) && ld < (-1.4))
                {
                    double facing = ((-gx) * 0.7071 + gy * 0.7071) / g;
                    if (facing > 0.75)
                    {
                        color = HudIconSdfLib._mix(color, HudIconPalette.Paper, 0.85);
                    }
                }
            }
        }
        return color;
    }

    public static long _mix(long a, long b, double t)
    {
        long ch(long s)
        {
            return D.Round(((((D.Shr(a, s)) & 0xFF) * (1L - t)) + (((D.Shr(b, s)) & 0xFF) * t)));
        }
        return ((0xFF000000L | (D.Shl(ch(16L), 16))) | (D.Shl(ch(8L), 8))) | ch(0L);
    }

    /// <summary>
    /// Rasteriza [icon] a [size] × [size] px, RGBA con alfa **premultiplicado**
    /// (el formato de `decodeImageFromPixels`), con [ss] × [ss] muestras por
    /// píxel para el borde.
    /// </summary>
    public static byte[] RasterHudIcon(HudIcon icon, long size, bool mono = false, long ss = 4)
    {
        return HudIconSdfLib.RasterIconLayers(HudIconSdfLib.HudIconLayers(icon, mono: mono), size, ss: ss);
    }

    /// <summary>Lo mismo para cualquier lista de capas (los íconos de equipo).</summary>
    public static byte[] RasterIconLayers(DartList<HudIconLayer> layers, long size, long ss = 4, double halo = 1.2)
    {
        byte[] @out = new byte[size * size * 4];
        double k = (double)24 / size;
        for (long py = 0; py < size; py++)
        {
            for (long px = 0; px < size; px++)
            {
                double r = 0.0;
                double g = 0.0;
                double b = 0.0;
                double a = 0.0;
                for (long j = 0; j < ss; j++)
                {
                    for (long i = 0; i < ss; i++)
                    {
                        double gx = (px + ((i + 0.5) / ss)) * k - 12L;
                        double gy = 12L - (py + ((j + 0.5) / ss)) * k;
                        long c = HudIconSdfLib.HudIconSample(layers, gx, gy, halo: halo);
                        if (c == 0)
                        {
                            continue;
                        }
                        r += (D.Shr(c, 16)) & 0xFF;
                        g += (D.Shr(c, 8)) & 0xFF;
                        b += c & 0xFF;
                        a += 255L;
                    }
                }
                double n = (double)(ss * ss);
                long o = (py * size + px) * 4;
                @out[o] = (byte)(D.Round((r / n)));
                @out[o + 1] = (byte)(D.Round((g / n)));
                @out[o + 2] = (byte)(D.Round((b / n)));
                @out[o + 3] = (byte)(D.Round((a / n)));
            }
        }
        return @out;
    }

    /// <summary>
    /// Vértices del rayo (§3.3), en orden horario desde arriba a la izquierda:
    /// - arriba, un corte horizontal en y = [top] de ancho [width] desde
    ///   x = [left];
    /// - los flancos del bloque de arriba bajan con pendiente [k] (x que se
    ///   corre a la izquierda por unidad que baja: cot 63°);
    /// - el escalón: a la derecha en y = [stepRight] sale [jog] hacia afuera;
    ///   a la izquierda en y = [stepLeft] entra [jog];
    /// - la punta en ([tipX], [tipY]).
    /// </summary>
    public static DartList<(double, double)> HudBoltVertices(double top = 9.0, double width = 8.0, double left = -2.2, double k = 0.51, double stepRight = 1.2, double stepLeft = -0.6, double jog = 5.2, double tipX = -4.0, double tipY = -8.8)
    {
        (double, double) p1 = (left, top);
        (double, double) p2 = (left + width, top);
        (double, double) p3 = (left + width - k * (top - stepRight), stepRight);
        (double, double) p4 = (p3.Item1 + jog, stepRight);
        (double, double) p5 = (tipX, tipY);
        (double, double) p7 = (left - k * (top - stepLeft), stepLeft);
        (double, double) p6 = (p7.Item1 + jog, stepLeft);
        return DartList<(double, double)>.Of(new (double, double)[] { p1, p2, p3, p4, p5, p6, p7 });
    }
}
