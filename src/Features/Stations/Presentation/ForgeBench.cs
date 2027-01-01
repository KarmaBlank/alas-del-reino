#nullable disable
using Worldloom.Core.Ui;
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Combat.Presentation;
using Worldloom.Features.Inventory.Domain;
using Worldloom.Features.Inventory.Presentation;
using Worldloom.Interfaz;
using M = System.Math;
namespace Worldloom.Features.Stations.Presentation;

/// <summary>
/// «A tu medida» en el yunque (`forja_y_hechizos.md` §2.5): la hoja se estira
/// de la punta, se ensancha del filo y se curva del lomo, con la mano; lo demás
/// se elige. Al lado se ve qué cambia contra una espada común.
/// </summary>
public class ForgeBench(StationController c, double k, Key key = null) : StatefulWidget(key)
{
    public readonly StationController C = c;
    public readonly double K = k;
    public override State CreateState() => new ForgeBenchState();
}

/// <summary>Dónde cae la hoja en el lienzo, y qué paso toca cada lugar.</summary>
public static class BenchPlace
{
    public const double Width = 600, Height = 196, Hand = 118, Mid = 130;
    /// <summary>Píxeles por unidad de la malla: la más larga entra entera.</summary>
    public const double Scale = 2550;

    public static Offset At(double wide, double along, double k) => new((Hand + along * Scale) * k, (Mid - wide * Scale) * k);

    /// <summary>Los tres agarres: 0 la punta (largo), 1 el filo (ancho), 2 el lomo (curva).</summary>
    public static Offset Grip(ForgedBlade b, int which, double k)
    {
        var tip = Combat.Data.ForgedMesh.At(b, 1);
        var half = Combat.Data.ForgedMesh.At(b, 0.45);
        var far = Combat.Data.ForgedMesh.At(b, 0.84);
        return which switch
        {
            0 => At(tip.Spine, tip.Y + 0.006, k),
            1 => At(half.Edge - 0.004, half.Y, k),
            _ => At(far.Spine + 0.005, far.Y, k),
        };
    }

    /// <summary>El agarre más cerca de [p]; −1 si no hay ninguno a mano.</summary>
    public static int Near(ForgedBlade b, Offset p, double k)
    {
        var (best, far) = (-1, 34 * k);
        for (var i = 0; i < 3; i++)
        {
            var g = Grip(b, i, k);
            var d = M.Sqrt((g.Dx - p.Dx) * (g.Dx - p.Dx) + (g.Dy - p.Dy) * (g.Dy - p.Dy));
            if (d < far) (best, far) = (i, d);
        }
        return best;
    }

    /// <summary>La hoja con el agarre [which] llevado lo más cerca posible de [p].</summary>
    public static ForgedBlade Drag(ForgedBlade b, int which, Offset p, double k)
    {
        var (best, far) = (b, double.MaxValue);
        for (var i = 0; i < ForgedBlade.Steps[which]; i++)
        {
            var next = b.With(which, i);
            var g = Grip(next, which, k);
            var d = which == 0 ? M.Abs(g.Dx - p.Dx) : M.Abs(g.Dy - p.Dy);
            if (d < far) (best, far) = (next, d);
        }
        return best;
    }
}

class ForgeBenchState : State<ForgeBench>
{
    /// <summary>Se acuerda de lo último que dibujaste mientras dure la partida.</summary>
    static ForgedBlade _blade = ForgedBlade.Plain;
    int _drag = -1, _over = -1;

    static readonly (string Title, int What, string[] Names)[] Choices =
    [
        ("Material", 6, ["Madera", "Hueso", "Cobre", "Hierro"]),
        ("Mango", 3, ["Una mano", "Dos manos"]),
        ("Guarda", 4, ["Cruz", "Redonda", "Sin guarda"]),
        ("Agarre", 5, ["Cuero", "Madera", "Tela"]),
        ("Escudo", 7, ["Sin escudo", "Broquel", "Redondo", "Cometa", "Torre"]),
    ];

    public override Widget Build(BuildContext context)
    {
        StationController c = Widget.C;
        double k = Widget.K;
        var b = _blade;
        var recipe = Recipes.ById(b.Id);
        var l = new DartList<Widget>
        {
            new Text(b.Name, style: UiText.Subtitle(k)),
            new Text(ItemUse.Of(b.Id), style: UiText.Body(k)),
            new SizedBox(height: UiSpace.Xs * k),
            new MouseRegion(cursor: SystemMouseCursors.Click, child: new Listener(
                behavior: HitTestBehavior.Opaque,
                onPointerDown: e => SetState(() => _over = _drag = BenchPlace.Near(_blade, e.LocalPosition, k)),
                onPointerMove: e =>
                {
                    if (_drag < 0) return;
                    var next = BenchPlace.Drag(_blade, _drag, e.LocalPosition, k);
                    if (next != _blade) SetState(() => _blade = next);
                },
                onPointerUp: _ => SetState(() => _drag = -1),
                child: new CustomPaint(size: new Size(BenchPlace.Width * k, BenchPlace.Height * k), painter: new BenchPainter(b, _drag, k)))),
            new SizedBox(height: UiSpace.Xs * k),
        };
        foreach (var (title, what, names) in Choices)
        {
            var chips = new DartList<Widget>();
            for (var i = 0; i < names.Length; i++)
            {
                var step = i;
                chips.Add(new UiChip(names[i], b[what] == i, onTap: () => SetState(() => _blade = _blade.With(what, step))));
            }
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 5 * k), child: new Row(children: new DartList<Widget>
            {
                new SizedBox(width: 74 * k, child: new Text(title, style: UiText.Detail(k))),
                new Expanded(child: new Wrap(spacing: 5 * k, runSpacing: 5 * k, children: chips)),
            })));
        }
        l.Add(new SizedBox(height: UiSpace.Xs * k));
        l.Add(Compare(b, k));
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        var need = new DartList<Widget>();
        var enough = true;
        foreach (var e in recipe.Ingredients.Entries)
        {
            var id = (string)(object)e.Key;
            long have = c.Available(id), want = D.L(e.Value);
            enough &= have >= want;
            need.Add(new Row(mainAxisSize: MainAxisSize.Min, children: new DartList<Widget>
            {
                new ItemIcon(id, size: 24 * k),
                new SizedBox(width: 4 * k),
                new Text($"{Items.Of(id).Name}  {have} / {want}", style: UiText.Detail(k, color: have >= want ? UiColors.Ink : UiColors.Ember)),
            }));
        }
        l.Add(new Row(children: new DartList<Widget>
        {
            new Expanded(child: new Wrap(spacing: 14 * k, runSpacing: 4 * k, children: need)),
            new UiButton(label: "Forjar", primary: enough, onTap: () => c.Order(Recipes.ById(_blade.Id), 1L)),
        }));
        return new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), decoration: new BoxDecoration(color: UiColors.PaperDeep.WithValues(alpha: 0.5), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)),
            child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l));
    }

    /// <summary>Cuatro barras contra la espada común (la raya del medio).</summary>
    static Widget Compare(ForgedBlade b, double k)
    {
        WeaponProfile p = b.Profile, q = ForgedBlade.Plain.Profile;
        var row = new DartList<Widget>();
        // Bloqueo: lo que NO pasa, y lo que cansa aguantar.
        foreach (var (name, v) in new[]
        {
            ("Velocidad", p.Speed / q.Speed), ("Daño", p.Damage / q.Damage), ("Alcance", p.Reach / q.Reach), ("Parry", p.ParryWindow / q.ParryWindow),
            ("Bloqueo", (1 - p.BlockPass) / (1 - q.BlockPass) * M.Pow(q.BlockStamina / p.BlockStamina, 0.5)),
        })
        {
            var at = M.Clamp(0.5 + 0.5 * M.Log2(v) / 1.0, 0.04, 1);
            row.Add(new Expanded(child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), right: 10 * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: new DartList<Widget>
            {
                new Text(name, style: UiText.Detail(k)),
                new SizedBox(height: 3 * k),
                new CustomPaint(size: new Size(96 * k, 9 * k), painter: new BarPainter(at)),
            }))));
        }
        return new Row(children: row);
    }
}

sealed class BarPainter(double at) : CustomPainter
{
    readonly double _at = at;
    public override void Paint(Canvas c, Size s)
    {
        void Bar(double w, Color col) => c.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), Offset.Zero & new Size(w, s.Height), new Radius(default(Radius.CtorCircular), s.Height / 2)), new Paint { Color = col });
        Bar(s.Width, UiColors.PaperDeep);
        Bar(s.Width * _at, _at >= 0.5 ? UiColors.Moss : UiColors.Gold);
        c.DrawLine(new Offset(s.Width / 2, -2), new Offset(s.Width / 2, s.Height + 2), new Paint { Color = UiColors.Ink, StrokeWidth = 1.5 });
    }
    public override bool ShouldRepaint(CustomPainter old) => ((BarPainter)old)._at != _at;
}

sealed class BenchPainter(ForgedBlade blade, int drag, double k) : CustomPainter
{
    readonly ForgedBlade _b = blade;
    readonly int _drag = drag;
    static readonly string[] Names = ["largo", "ancho", "curva"];

    public override void Paint(Canvas c, Size size)
    {
        c.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), Offset.Zero & size, new Radius(default(Radius.CtorCircular), 10 * k)), new Paint { Color = UiColors.PaperSolid });
        // La espada común, detrás, para comparar.
        var ghost = new Paint { Color = UiColors.InkFaint, Style = PaintingStyle.Stroke, StrokeWidth = 1.2 * k };
        for (var side = -1; side <= 1; side += 2)
            for (var i = 0; i < 20; i += 2)
            {
                Offset P(int j) { var s = Combat.Data.ForgedMesh.At(ForgedBlade.Plain, j / 20.0); return BenchPlace.At(side < 0 ? s.Edge : s.Spine, s.Y, k); }
                c.DrawLine(P(i), P(i + 1), ghost);
            }
        ForgedDrawing.Shield(c, _b.Shield, new Offset(56 * k, size.Height / 2), 640 * k, 1.6 * k);
        ForgedDrawing.Blade(c, _b, (x, y) => BenchPlace.At(x, y, k), BenchPlace.Scale * k, 1.6 * k);
        for (var i = 0; i < 3; i++)
        {
            var at = BenchPlace.Grip(_b, i, k);
            var r = (_drag == i ? 9 : 7) * k;
            c.DrawCircle(at, r + 1.6 * k, new Paint { Color = UiColors.Ink });
            c.DrawCircle(at, r, new Paint { Color = _drag == i ? UiColors.Gold : UiColors.PaperSolid });
            var t = new TextPainter(text: new TextSpan(text: Names[i], style: UiText.Detail(k)), textDirection: TextDirection.Ltr);
            t.Layout();
            t.Paint(c, i == 1 ? new Offset(at.Dx - t.Width / 2, at.Dy + 11 * k) : new Offset(at.Dx - (i == 0 ? 0 : t.Width / 2), at.Dy - 27 * k));
        }
    }
    public override bool ShouldRepaint(CustomPainter old) => ((BenchPainter)old)._b != _b || ((BenchPainter)old)._drag != _drag;
}
