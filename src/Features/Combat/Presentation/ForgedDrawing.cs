#nullable disable
using Worldloom.Features.Combat.Data;
using Worldloom.Features.Combat.Domain;
using Worldloom.Interfaz;
using V = Worldloom.Engine.VectorMath.Vector3;
using M = System.Math;
namespace Worldloom.Features.Combat.Presentation;

/// <summary>
/// El dibujo plano de una hoja de la forja y su escudo, con la misma cuenta de
/// la malla (`ForgedMesh`): el ícono y la mesa (`forja_y_hechizos.md` §2.5).
/// </summary>
public static class ForgedDrawing
{
    static readonly Color Ink = new(0xFF3D2E1FL);
    static Color Of(V c) => new(0xFF000000L | (long)(M.Clamp(c.X, 0, 1) * 255) << 16 | (long)(M.Clamp(c.Y, 0, 1) * 255) << 8 | (long)(M.Clamp(c.Z, 0, 1) * 255));
    static Paint Fill(Color c) => new() { Color = c };
    static Paint Line(Color c, double w) => new() { Color = c, Style = PaintingStyle.Stroke, StrokeWidth = w, StrokeJoin = StrokeJoin.Round, StrokeCap = StrokeCap.Round };

    static Path Closed(System.Collections.Generic.IReadOnlyList<Offset> p)
    {
        var path = new Path();
        path.MoveTo(p[0].Dx, p[0].Dy);
        for (var i = 1; i < p.Count; i++) path.LineTo(p[i].Dx, p[i].Dy);
        path.Close();
        return path;
    }

    /// <summary>Pinta [b]: [at] lleva (a lo ancho, a lo largo desde el puño) al lienzo; [k]: píxeles por unidad.</summary>
    public static void Blade(Canvas c, ForgedBlade b, System.Func<double, double, Offset> at, double k, double ink)
    {
        var (body, dark, edge) = ForgedMesh.Metal(b);
        var (wrap, wrapDark) = ForgedMesh.Wrap(b);
        const int n = 24;
        var rim = new System.Collections.Generic.List<Offset>();
        var mid = new System.Collections.Generic.List<Offset>();
        var back = new System.Collections.Generic.List<Offset>();
        for (var i = 0; i <= n; i++)
        {
            var s = ForgedMesh.At(b, i / (double)n);
            rim.Add(at(s.Edge, s.Y));
            mid.Add(at(b.Curve == 0 ? s.Edge * 0.62 : s.Mid, s.Y));
            back.Add(at(s.Spine, s.Y));
        }
        var whole = new System.Collections.Generic.List<Offset>(rim);
        for (var i = n; i >= 0; i--) whole.Add(back[i]);
        var strip = new System.Collections.Generic.List<Offset>(rim);
        for (var i = n; i >= 0; i--) strip.Add(mid[i]);
        c.DrawPath(Closed(whole), Line(Ink, ink * 2));
        c.DrawPath(Closed(whole), Fill(Of(body)));
        c.DrawPath(Closed(strip), Fill(Of(edge)));
        // El mango, con su forro en vueltas.
        double top = b.TwoHanded ? 0.038 : 0.013, h = 0.0043;
        void Box(double x0, double y0, double x1, double y1, V col)
        {
            var p = Closed([at(x0, y0), at(x1, y0), at(x1, y1), at(x0, y1)]);
            c.DrawPath(p, Line(Ink, ink * 2));
            c.DrawPath(p, Fill(Of(col)));
        }
        Box(-h, -top, h, 0.012, wrap);
        var turns = b.TwoHanded ? 9 : 5;
        for (var i = 0; i < turns; i++)
        {
            double y0 = -top + (top + 0.012) * (i + 0.1) / turns, y1 = -top + (top + 0.012) * (i + 0.9) / turns;
            if (b.Wrap != 1) c.DrawLine(at(-h, y0), at(h, y1), Line(Of(wrapDark), M.Max(0.6, 0.0016 * k)));
        }
        Box(-0.0056, -top - 0.0045, 0.0056, -top, dark);
        var w = b.Guard switch { 0 => M.Max(0.015, b.HalfWidth + 0.01), 1 => M.Max(0.0135, b.HalfWidth + 0.006), _ => 0.0055 };
        Box(-w, 0.0125, w, b.Guard == 1 ? 0.0165 : 0.018, b.Guard == 2 ? dark : body * 0.8);
    }

    /// <summary>El escudo de frente, con el centro en [o].</summary>
    public static void Shield(Canvas c, ShieldShape s, Offset o, double k, double ink)
    {
        if (s == ShieldShape.None) return;
        System.Collections.Generic.List<Offset> Outline(double grow)
        {
            var p = new System.Collections.Generic.List<Offset>();
            const int n = 28;
            for (var side = 0; side < 2; side++)
                for (var i = 0; i <= n; i++)
                {
                    var x = M.Sin(((side == 0 ? i : n - i) / (double)n - 0.5) * M.PI);
                    var r = ForgedMesh.Rim(s, x);
                    p.Add(new Offset(o.Dx + x * r.Half * grow * k, o.Dy - (side == 0 ? r.High : r.Low) * grow * k));
                }
            return p;
        }
        var rim = Closed(Outline(1.1));
        c.DrawPath(rim, Line(Ink, ink * 2));
        c.DrawPath(rim, Fill(new Color(0xFF9AA2AEL)));
        c.DrawPath(Closed(Outline(0.97)), Fill(new Color(0xFFB88B58L)));
        foreach (var x in new[] { -0.5, 0.0, 0.5 })
        {
            var r = ForgedMesh.Rim(s, x);
            c.DrawLine(new Offset(o.Dx + x * r.Half * k, o.Dy - r.High * 0.94 * k), new Offset(o.Dx + x * r.Half * k, o.Dy - r.Low * 0.94 * k), Line(new Color(0xFF6E4426L), M.Max(0.6, 0.0018 * k)));
        }
        c.DrawCircle(o, 0.0125 * k + ink, Fill(Ink));
        c.DrawCircle(o, 0.0125 * k, Fill(new Color(0xFFC3C9D2L)));
    }

    /// <summary>El ícono: en diagonal como las otras armas, con el escudo detrás.</summary>
    public static void Icon(Canvas c, ForgedBlade b, Size size)
    {
        double u = size.Width / 64, ink = 1.1 * u, whole = b.BladeLength + 0.018 + (b.TwoHanded ? 0.043 : 0.018);
        // Todas llenan el ícono, pero la corta se ve más corta.
        double span = (46 + 26 * M.Clamp((whole - 0.09) / 0.14, 0, 1)) * u, k = span / whole;
        if (b.Shield != ShieldShape.None)
        {
            Shield(c, b.Shield, new Offset(25 * u, 34 * u), 21 * u / 0.06, ink);
            k *= 0.82;
        }
        double s = M.Sqrt(0.5), butt = b.TwoHanded ? 0.043 : 0.018, half = whole * k * s / 2, cx = (b.Shield == ShieldShape.None ? 32 : 36) * u, cy = (b.Shield == ShieldShape.None ? 32 : 29) * u;
        Offset At(double x, double y)
        {
            double along = (y + butt) * k, wide = x * k * 1.35;
            return new Offset(cx - half + (along + wide) * s, cy + half + (-along + wide) * s);
        }
        Blade(c, b, At, k, ink);
    }
}
