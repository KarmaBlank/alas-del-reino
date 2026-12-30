// Traducido de features/wildlife/presentation/wild_hud.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// HUD de la fase 8 (`pesca_y_cocina.md` §4.2.3, §5.3, §6.1): guía de
/// la pelea de pesca, carga del lance, barra de oxígeno y efectos de
/// comida. Un solo
/// `CustomPainter` que se repinta con [WildController.hudTick]: no
/// reconstruye widgets por cuadro.
/// </summary>
public partial class WildHudView : StatelessWidget
{
    public readonly WildController Controller;

    public WildHudView(WildController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new IgnorePointer(child: new CustomPaint(size: Size.Infinite, painter: new HudPainter(Controller.Hud, Controller.HudTick)));
    }
}

public partial class HudPainter : CustomPainter
{
    public static readonly Color _ink = new Color(0xFF3D2E1FL);
    public static readonly Color _paper = new Color(0xF2F3EAD7L);
    public static readonly global::Worldloom.Interfaz.Paint _stroke = D.Also(new global::Worldloom.Interfaz.Paint(), o1_ =>
    {
        o1_.Color = _ink;
        o1_.Style = PaintingStyle.Stroke;
        o1_.StrokeWidth = 2.0;
    });
    public static readonly Color _green = new Color(0xFF7DAE55L);
    public static readonly Color _yellow = new Color(0xFFE7C23AL);
    public static readonly Color _orange = new Color(0xFFE79A2AL);
    public static readonly Color _red = new Color(0xFFD8503AL);
    public static readonly TextPainter _reelText = D.Also(new TextPainter(text: new TextSpan(text: "¡Recoge!", style: new TextStyle(color: _ink, fontSize: 22.0, fontWeight: FontWeight.W800)), textDirection: TextDirection.Ltr), o2_ => { o2_.Layout(); });
    public readonly WildHud Hud;

    public HudPainter(WildHud hud, Listenable tick) : base(repaint: tick)
    {
        this.Hud = hud;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double k = D.Clamp((double)(size.ShortestSide / 900L), 0.6, 1.6);
        var center = size.Center(Offset.Zero);
        // Dónde caerá el corcho (§4.2.7): el anillo proyectado, encima de
        // todo.
        if (Hud.AimOn)
        {
            _paintAim(canvas, size, center, k);
        }
        // Carga del lance: barrita bajo la mira.
        if (Hud.Charge >= 0L)
        {
            var r = new Rect(default(Rect.CtorFromCenter), center: center + new Offset(0.0, 46L * k), width: 120L * k, height: 10L * k);
            var rr = new RRect(default(RRect.CtorFromRectAndRadius), r, new Radius(default(Radius.CtorCircular), 5L * k));
            canvas.DrawRRect(rr, D.Also(new global::Worldloom.Interfaz.Paint(), o3_ => { o3_.Color = _paper; }));
            canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromLTWH), r.Left, r.Top, r.Width * Hud.Charge, r.Height), new Radius(default(Radius.CtorCircular), 5L * k)), D.Also(new global::Worldloom.Interfaz.Paint(), o4_ => { o4_.Color = new Color(0xFF6FA0C8L); }));
            canvas.DrawRRect(rr, _stroke);
        }
        // Pelea de pesca (§4.2.3): flechas al lado al que jalar, tensión,
        // distancia del pez y «¡Recoge!» con el pez cansado.
        if (Hud.Fight)
        {
            _paintFight(canvas, size, center, k);
        }
        // Picada (§4.2.5): «¡Pica!» grande que parpadea sobre la mira.
        if (Hud.Bite)
        {
            bool on = System.Math.Sin(Hud.Time * 2L * System.Math.PI * 4L) > (-0.3);
            _bubble(canvas, center + new Offset(0.0, (-70L) * k), k * (on ? 1.15 : 1.0), "¡Pica!  ¡Clic!", on ? new Color(0xF2FFE3A0L) : _paper);
        }
        // Final del lance (§4.2.6): «Cayó en tierra: apunta al agua» (rojo),
        // «Se escapó… prueba otra vez», etc., grande sobre la mira.
        var notice = Hud.Notice;
        if ((notice is not null) && Hud.NoticeAlpha > 0.01)
        {
            canvas.SaveLayer(null, D.Also(new global::Worldloom.Interfaz.Paint(), o5_ =>
            {
                o5_.Color = new Color(default(Color.CtorFromRGBO), 0L, 0L, 0L, D.Clamp((double)Hud.NoticeAlpha, 0.0, 1.0));
            }));
            _bubble(canvas, center + new Offset(0.0, (-70L) * k), k, notice, Hud.NoticeRed ? new Color(0xF2F4B3A6L) : _paper);
            canvas.Restore();
        }
        // El pez sacado: su nombre bajo la mira mientras se ve.
        var caught = Hud.Caught;
        if ((caught is not null) && Hud.CaughtAlpha > 0.01)
        {
            canvas.SaveLayer(null, D.Also(new global::Worldloom.Interfaz.Paint(), o6_ =>
            {
                o6_.Color = new Color(default(Color.CtorFromRGBO), 0L, 0L, 0L, D.Clamp((double)Hud.CaughtAlpha, 0.0, 1.0));
            }));
            _bubble(canvas, center + new Offset(0.0, 120L * k), k, caught, _paper);
            canvas.Restore();
        }
        // Oxígeno (§5.3): barra como las de vida, sobre la mira.
        if (Hud.BreathAlpha > 0.01)
        {
            _paintBreath(canvas, center, k);
        }
        // Efectos de comida: abajo a la izquierda, sobre la barra.
        if (Hud.Meals.IsNotEmpty)
        {
            double y = size.Height - 120L * k;
            foreach (var t in Hud.Meals.Reversed)
            {
                var tp = new TextPainter(text: new TextSpan(text: t, style: new TextStyle(color: _ink, fontSize: 14L * k, fontWeight: FontWeight.W600)), textDirection: TextDirection.Ltr);
                tp.Layout();
                var box = new Rect(default(Rect.CtorFromLTWH), 16L * k, y - tp.Height - 6L * k, tp.Width + 16L * k, tp.Height + 8L * k);
                canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), box, new Radius(default(Radius.CtorCircular), 6L * k)), D.Also(new global::Worldloom.Interfaz.Paint(), o7_ => { o7_.Color = _paper; }));
                tp.Paint(canvas, new Offset(box.Left + 8L * k, box.Top + 4L * k));
                y = box.Top - 4L * k;
            }
        }
    }

    public void _paintFight(Canvas canvas, Size size, Offset center, double k)
    {
        // El aviso de abajo (`PromptView`) va a 0,08 del alto bajo el centro
        // (0,15 con la caña, §4.2.9): la barra y el riel van debajo de él, sin
        // encimarse (§4.2.8).
        double below = size.Height * (Hud.LowPrompt ? 0.15 : 0.08) + 44L * k;
        double t = Hud.Time;
        var fill = new global::Worldloom.Interfaz.Paint();
        var ink = new global::Worldloom.Interfaz.Paint();
        ink.Color = _ink;
        ink.Style = PaintingStyle.Stroke;
        ink.StrokeWidth = 2L * k;
        ink.StrokeJoin = StrokeJoin.Round;
        if (!Hud.Tired)
        {
            // Flechas («« o »») al lado al que hay que jalar: verdes si ya
            // contrarresta; si no, naranjas que laten. En el aviso parpadean.
            double side = (double)Hud.PullHint;
            bool ok = Hud.Countering && (!Hud.Warning);
            double pulse = Hud.Warning ? ((System.Math.Sin(t * 2L * System.Math.PI * 5L) > 0L) ? 1.0 : 0.35) : (ok ? 1.0 : 0.6 + 0.4 * System.Math.Abs(System.Math.Sin(t * 2L * System.Math.PI * 3L)));
            Color @base = ok ? _green : _orange;
            fill.Color = @base.WithValues(alpha: pulse);
            for (long i = 0; i < 2; i++)
            {
                double x = center.Dx + side * (70 + 26 * i) * k;
                double h = 22L * k;
                double w = 16L * k;
                var arrow = new Path();
                arrow.MoveTo(x + side * w, center.Dy);
                arrow.LineTo(x, center.Dy - h);
                arrow.LineTo(x + side * 0.35 * w, center.Dy);
                arrow.LineTo(x, center.Dy + h);
                arrow.Close();
                canvas.DrawPath(arrow, fill);
                canvas.DrawPath(arrow, ink);
            }
            // La tecla que toca (A o D) junto a las flechas.
            _keyCap(canvas, center + new Offset(side * 150L * k, 0.0), k, (side < 0L) ? "A" : "D", @base.WithValues(alpha: 0.35 + 0.65 * pulse));
            // Del otro lado, el pez chiquito que tira hacia allá.
            double fishSide = -side;
            _fishGlyph(canvas, center + new Offset(fishSide * 80L * k, 0.0), fishSide, k);
            _label(canvas, center + new Offset(fishSide * 80L * k, 18L * k), k, "tira");
        }
        else
        {
            // Cansado: «¡Recoge!» latiendo, con el clic izquierdo.
            double s = Hud.Reeling ? 1.0 : 1L + 0.08 * System.Math.Sin(t * 2L * System.Math.PI * 2.5);
            canvas.Save();
            canvas.Translate(center.Dx, center.Dy - 64L * k);
            canvas.Scale(s * k);
            double w = _reelText.Width;
            var box = new Rect(default(Rect.CtorFromLTWH), ((-w) / 2L) - 34L, -16.0, w + 46L, 32.0);
            canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), box, new Radius(default(Radius.CtorCircular), 8.0)), D.Also(new global::Worldloom.Interfaz.Paint(), o8_ => { o8_.Color = Hud.Reeling ? new Color(0xF2D9ECC8L) : _paper; }));
            // Ratón con el botón izquierdo pintado.
            var m = new Rect(default(Rect.CtorFromLTWH), box.Left + 8L, -11.0, 16.0, 22.0);
            var mr = new RRect(default(RRect.CtorFromRectAndRadius), m, new Radius(default(Radius.CtorCircular), 7.0));
            canvas.DrawRRect(mr, D.Also(new global::Worldloom.Interfaz.Paint(), o9_ => { o9_.Color = new Color(0xFFFFFFFFL); }));
            canvas.Save();
            canvas.ClipRRect(mr);
            canvas.DrawRect(new Rect(default(Rect.CtorFromLTWH), m.Left, m.Top, m.Width / 2L, m.Height * 0.45), D.Also(new global::Worldloom.Interfaz.Paint(), o10_ => { o10_.Color = _green; }));
            canvas.Restore();
            canvas.DrawRRect(mr, D.Also(_stroke, o11_ => { o11_.StrokeWidth = 1.5; }));
            _reelText.Paint(canvas, new Offset(m.Right + 6L, (-_reelText.Height) / 2L));
            canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), box, new Radius(default(Radius.CtorCircular), 8.0)), D.Also(_stroke, o12_ => { o12_.StrokeWidth = 2.0; }));
            canvas.Restore();
        }
        // Tensión: barra bajo la mira; en rojo tiembla.
        double tn = Hud.Tension;
        Color color = (tn < 0.6) ? _green : ((tn < 0.85) ? _yellow : _red);
        double shake = (tn >= 0.85) ? System.Math.Sin(t * 70L) * 2.5 * k : 0.0;
        var bar = new Rect(default(Rect.CtorFromCenter), center: center + new Offset(shake, below), width: 170L * k, height: 12L * k);
        var rr = new RRect(default(RRect.CtorFromRectAndRadius), bar, new Radius(default(Radius.CtorCircular), 6L * k));
        canvas.DrawRRect(rr, D.Also(new global::Worldloom.Interfaz.Paint(), o13_ => { o13_.Color = _paper; }));
        canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromLTWH), bar.Left, bar.Top, bar.Width * tn, bar.Height), new Radius(default(Radius.CtorCircular), 6L * k)), D.Also(new global::Worldloom.Interfaz.Paint(), o14_ => { o14_.Color = color; }));
        // Marcas de 0,6 y 0,85.
        foreach (double m in DartList<double>.Unmodifiable(new double[] { 0.6, 0.85 }))
        {
            double x = bar.Left + bar.Width * m;
            canvas.DrawLine(new Offset(x, bar.Top), new Offset(x, bar.Bottom), D.Also(_stroke, o15_ => { o15_.StrokeWidth = 1.0; }));
        }
        canvas.DrawRRect(rr, D.Also(_stroke, o16_ => { o16_.StrokeWidth = 2.0; }));
        // Distancia: línea fina del jugador (izquierda) al tope del sedal.
        double ly = center.Dy + below + 22L * k;
        double l0 = center.Dx - 85L * k;
        double l1 = center.Dx + 85L * k;
        canvas.DrawLine(new Offset(l0, ly), new Offset(l1, ly), D.Also(_stroke, o17_ => { o17_.StrokeWidth = 1.5; }));
        canvas.DrawCircle(new Offset(l0, ly), 4L * k, D.Also(new global::Worldloom.Interfaz.Paint(), o18_ => { o18_.Color = _ink; }));
        canvas.DrawLine(new Offset(l1, ly - 5L * k), new Offset(l1, ly + 5L * k), D.Also(new global::Worldloom.Interfaz.Paint(), o19_ =>
        {
            o19_.Color = (Hud.Line > 0.8) ? _red : _ink;
            o19_.StrokeWidth = 2L * k;
        }));
        _fishGlyph(canvas, new Offset(l0 + (l1 - l0) * Hud.Line, ly), 1.0, k * 0.8);
    }

    public void _paintAim(Canvas canvas, Size size, Offset center, double k)
    {
        double focal = (size.Height / 2L) / System.Math.Tan(Hud.FovY / 2L);
        Offset at(DartList<double> p, long i)
        {
            double z = p[i + 2];
            if (z < 0.05)
            {
                return null;
            }
            return center + new Offset((p[i] / z) * focal, ((-p[i + 1]) / z) * focal);
        }
        var path = new Path();
        bool open = true;
        for (long i = 0; i < Hud.AimRing.Length; i += 3L)
        {
            var o = at(Hud.AimRing, i);
            if (o is null)
            {
                open = true;
                continue;
            }
            if (open)
            {
                path.MoveTo(o.Dx, o.Dy);
                open = false;
            }
            else
            {
                path.LineTo(o.Dx, o.Dy);
            }
        }
        Color color = Hud.AimWater ? new Color(0xFFCFEEFCL) : new Color(0xFFE04A3AL);
        canvas.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o20_ =>
        {
            o20_.Color = new Color(0xCC1B2630L);
            o20_.Style = PaintingStyle.Stroke;
            o20_.StrokeWidth = 7L * k;
        }));
        canvas.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o21_ =>
        {
            o21_.Color = color;
            o21_.Style = PaintingStyle.Stroke;
            o21_.StrokeWidth = 4L * k;
        }));
        var c = at(Hud.AimCenter, 0L);
        if (c is not null)
        {
            canvas.DrawCircle(c, 5L * k, D.Also(new global::Worldloom.Interfaz.Paint(), o22_ => { o22_.Color = new Color(0xCC1B2630L); }));
            canvas.DrawCircle(c, 3.5 * k, D.Also(new global::Worldloom.Interfaz.Paint(), o23_ => { o23_.Color = color; }));
        }
        // Por qué no llega al agua, mientras cargas (§4.2.9): sobre la mira.
        var hint = Hud.AimHint;
        if (hint is not null)
        {
            _bubble(canvas, center + new Offset(0.0, (-70L) * k), k * 0.85, hint, new Color(0xF2F4B3A6L));
        }
    }

    /// <summary>Un cartel de papel con [text] centrado en [at].</summary>
    public void _bubble(Canvas canvas, Offset at, double k, string text, Color bg)
    {
        var tp = new TextPainter(text: new TextSpan(text: text, style: new TextStyle(color: _ink, fontSize: 24L * k, fontWeight: FontWeight.W800)), textDirection: TextDirection.Ltr);
        tp.Layout();
        var box = new Rect(default(Rect.CtorFromCenter), center: at, width: tp.Width + 28L * k, height: tp.Height + 12L * k);
        var rr = new RRect(default(RRect.CtorFromRectAndRadius), box, new Radius(default(Radius.CtorCircular), 9L * k));
        canvas.DrawRRect(rr, D.Also(new global::Worldloom.Interfaz.Paint(), o24_ => { o24_.Color = bg; }));
        canvas.DrawRRect(rr, D.Also(_stroke, o25_ => { o25_.StrokeWidth = 2L * k; }));
        tp.Paint(canvas, new Offset(box.Left + 14L * k, box.Top + 6L * k));
    }

    /// <summary>Texto chico centrado (sin fondo).</summary>
    public void _label(Canvas canvas, Offset at, double k, string text)
    {
        var tp = new TextPainter(text: new TextSpan(text: text, style: new TextStyle(color: new Color(0xFFF3EAD7L), fontSize: 13L * k, fontWeight: FontWeight.W700, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(color: _ink, blurRadius: 3.0) }))), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, at - new Offset(tp.Width / 2L, 0.0));
    }

    /// <summary>Una tecla dibujada con su letra.</summary>
    public void _keyCap(Canvas canvas, Offset at, double k, string key, Color fill)
    {
        var box = new Rect(default(Rect.CtorFromCenter), center: at, width: 34L * k, height: 34L * k);
        var rr = new RRect(default(RRect.CtorFromRectAndRadius), box, new Radius(default(Radius.CtorCircular), 6L * k));
        canvas.DrawRRect(rr.Shift(new Offset(0.0, 3L * k)), D.Also(new global::Worldloom.Interfaz.Paint(), o26_ => { o26_.Color = _ink; }));
        canvas.DrawRRect(rr, D.Also(new global::Worldloom.Interfaz.Paint(), o27_ => { o27_.Color = new Color(0xFFFFFFFFL); }));
        canvas.DrawRRect(rr, D.Also(new global::Worldloom.Interfaz.Paint(), o28_ => { o28_.Color = fill; }));
        canvas.DrawRRect(rr, D.Also(_stroke, o29_ => { o29_.StrokeWidth = 2L * k; }));
        var tp = new TextPainter(text: new TextSpan(text: key, style: new TextStyle(color: _ink, fontSize: 20L * k, fontWeight: FontWeight.W900)), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, at - new Offset(tp.Width / 2L, tp.Height / 2L));
    }

    /// <summary>Un pez de perfil mirando a [dir] (−1 izquierda, +1 derecha).</summary>
    public void _fishGlyph(Canvas canvas, Offset at, double dir, double k)
    {
        double d = (dir == 0) ? 1.0 : dir;
        var p = new Path();
        p.MoveTo(at.Dx + d * 10L * k, at.Dy);
        p.QuadraticBezierTo(at.Dx, at.Dy - 7L * k, at.Dx - d * 8L * k, at.Dy);
        p.QuadraticBezierTo(at.Dx, at.Dy + 7L * k, at.Dx + d * 10L * k, at.Dy);
        p.MoveTo(at.Dx - d * 8L * k, at.Dy);
        p.LineTo(at.Dx - d * 14L * k, at.Dy - 5L * k);
        p.LineTo(at.Dx - d * 14L * k, at.Dy + 5L * k);
        p.Close();
        canvas.DrawPath(p, D.Also(new global::Worldloom.Interfaz.Paint(), o30_ => { o30_.Color = new Color(0xFF4F7F8FL); }));
        canvas.DrawPath(p, D.Also(_stroke, o31_ => { o31_.StrokeWidth = 1.5; }));
    }

    /// <summary>
    /// Barra de oxígeno (`pesca_y_cocina.md` §5.3): 160 × 8, 46 px sobre
    /// la mira, con el estilo de las barras de vida (`combate.md` §4.1.1)
    /// y una burbujita a la izquierda. Bajo 25 % late a teja.
    /// </summary>
    public void _paintBreath(Canvas canvas, Offset center, double k)
    {
        double a = D.Clamp((double)Hud.BreathAlpha, 0.0, 1.0);
        double w = 160L * k;
        double h = 8L * k;
        var rect = new Rect(default(Rect.CtorFromCenter), center: center + new Offset(0.0, (-46L) * k), width: w, height: h);
        var r = new RRect(default(RRect.CtorFromRectAndRadius), rect, new Radius(default(Radius.CtorCircular), h / 2L));
        var c = new Color(0xFF7FD3F0L);
        if (Hud.Breath < 0.25)
        {
            double t = 0.5 + 0.5 * System.Math.Sin(Hud.Time * 2L * System.Math.PI * 1.5);
            c = Color.Lerp(new Color(0xFFE07A3AL), c, t);
        }
        canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o32_ => { o32_.Color = new Color(default(Color.CtorFromRGBO), 10L, 8L, 6L, 0.45 * a); }));
        canvas.Save();
        canvas.ClipRRect(r);
        canvas.DrawRect(new Rect(default(Rect.CtorFromLTWH), rect.Left, rect.Top, w * D.Clamp((double)Hud.Breath, 0.0, 1.0), h), D.Also(new global::Worldloom.Interfaz.Paint(), o33_ => { o33_.Color = c.WithValues(alpha: a); }));
        canvas.Restore();
        canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o34_ =>
        {
            o34_.Style = PaintingStyle.Stroke;
            o34_.StrokeWidth = 1.2 * k;
            o34_.Color = new Color(default(Color.CtorFromRGBO), 26L, 20L, 16L, 0.85 * a);
        }));
        // La burbujita: círculo celeste con borde y un brillo.
        var b = new Offset(rect.Left - 12L * k, rect.Center.Dy);
        canvas.DrawCircle(b, 6L * k, D.Also(new global::Worldloom.Interfaz.Paint(), o35_ => { o35_.Color = c.WithValues(alpha: 0.9 * a); }));
        canvas.DrawCircle(b, 6L * k, D.Also(new global::Worldloom.Interfaz.Paint(), o36_ =>
        {
            o36_.Style = PaintingStyle.Stroke;
            o36_.StrokeWidth = 1.2 * k;
            o36_.Color = new Color(default(Color.CtorFromRGBO), 26L, 20L, 16L, 0.85 * a);
        }));
        canvas.DrawCircle(b + new Offset((-2L) * k, (-2L) * k), 1.6 * k, D.Also(new global::Worldloom.Interfaz.Paint(), o37_ => { o37_.Color = new Color(default(Color.CtorFromRGBO), 255L, 255L, 255L, 0.9 * a); }));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        HudPainter old = (HudPainter)old_;
        return old.Hud != Hud;
    }
}
