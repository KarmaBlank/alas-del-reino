// Traducido de features/creatures/presentation/companion_wheel_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La rueda de compañeras (`criaturas.md` §7.4), mientras se mantiene V:
/// el ave arriba y el grupo alrededor, cada una con su icono de color y su
/// nombre. Aparece y se va con un fundido corto.
/// </summary>
public partial class CompanionWheelView : StatelessWidget
{
    public const double _radius = 120.0;
    public const double _icon = 46.0;
    public readonly ValueNotifier<WheelView> View;

    public CompanionWheelView(ValueNotifier<WheelView> view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<WheelView>(valueListenable: View, builder: (BuildContext context2, WheelView v, Widget _1) => new AnimatedOpacity(opacity: (v is null) ? 0.0 : 1.0, duration: new DartDuration(milliseconds: 140L), child: (v is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(_wheel(v))));
    }

    public Widget _wheel(WheelView v)
    {
        long n = v.Slots.Length;
        const double box = 380.0;
        return new SizedBox(width: box, height: box, child: new Stack(children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Positioned(default(Positioned.CtorFill), child: new DecoratedBox(decoration: new BoxDecoration(shape: BoxShape.Circle, color: Colors.Black.WithValues(alpha: 0.28)))));
            for (long i = 0; i < n; i++)
            {
                l1_.Add(_slot(v.Slots[i], i, n, v.Selected == i));
            }
            l1_.Add(new Center(child: new Text("Suelta V", style: new TextStyle(color: Colors.White70, fontSize: 12.0))));
        })));
    }

    public Widget _slot(WheelSlot s, long i, long n, bool selected)
    {
        double a = CompanionWheel.AngleOf(i, n);
        const double c = 190.0;
        double x = c + _radius * System.Math.Sin(a);
        double y = c - _radius * System.Math.Cos(a);
        var color = new Color(0xff000000L | s.Color);
        bool dim = !s.Available;
        return new Positioned(left: x - 60L, top: y - (_icon / 2L) - 4L, width: 120.0, child: new Opacity(opacity: dim ? 0.4 : 1.0, child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new AnimatedScale(scale: selected ? 1.18 : 1.0, duration: new DartDuration(milliseconds: 90L), child: new Container(width: _icon, height: _icon, decoration: new BoxDecoration(shape: BoxShape.Circle, gradient: new RadialGradient(center: new Alignment(-0.35, -0.4), colors: DartList<Color>.Of(new Color[]
            {
                Color.Lerp(color, Colors.White, 0.35),
                color,
                Color.Lerp(color, Colors.Black, 0.35),
            }), stops: DartList<double>.Unmodifiable(new double[] { 0.0, 0.6, 1.0 })), border: Border.All(color: selected ? Colors.White : (s.Out ? new Color(0xffffe08aL) : Colors.White38), width: (selected || s.Out) ? 3.0 : 1.5)), alignment: Alignment.Center, child: new Text((s.Kind == WheelSlotKind.Bird) ? "▲" : (s.Rideable ? "◆" : ""), style: new TextStyle(color: Colors.White, fontSize: 16.0)))));
            l2_.Add(new SizedBox(height: 4.0));
            l2_.Add(new Text($"{i + 1}  {s.Name}", maxLines: 1L, overflow: TextOverflow.Ellipsis, style: new TextStyle(color: Colors.White, fontSize: 13.0, fontWeight: selected ? FontWeight.Bold : FontWeight.Normal, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0) }))));
            if (dim)
            {
                l2_.Add(new Text("no puede aquí", style: new TextStyle(color: Colors.White70, fontSize: 10.0)));
            }
        }))));
    }
}

/// <summary>
/// Quién está afuera (abajo a la izquierda): icono de color y nombre, y
/// «V» para recordar la rueda (`criaturas.md` §7.4).
/// </summary>
public partial class CompanionOutView : StatelessWidget
{
    public readonly ValueNotifier<WheelSlot> Out;

    public CompanionOutView(ValueNotifier<WheelSlot> @out, Key key = null) : base(key: key)
    {
        this.Out = @out;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<WheelSlot>(valueListenable: Out, builder: (BuildContext context2, WheelSlot s, Widget _1) =>
        {
            if (s is null)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            var color = new Color(0xff000000L | s.Color);
            // Igual para el ave que para cualquier criatura
            // (`fauna_por_planeta.md` §5).
            string what = s.Available ? $"Afuera: {s.Name}" : s.Name;
            // Qué hace, debajo y más chico (`loop_criaturas.md` §5.1): en una
            // línea no cabía junto a la barra a 720p.
            string role = (!s.Available) ? (string)(null) : (string)((s.Rideable ? "se monta" : "te acompaña"));
            double k = UiScale.Of(context2);
            // Píldora de papel con la tecla de la rueda (`ui.md`).
            return new AnimatedSwitcher(duration: UiMotion.Enter, child: new UiCard(key: new ValueKey<string>($"{what}{D.S(role)}"), radius: UiRadius.Lg, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Sm * k, UiSpace.Xs * k, UiSpace.Md * k, UiSpace.Xs * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Container(width: 20L * k, height: 20L * k, decoration: new BoxDecoration(shape: BoxShape.Circle, color: color, border: Border.All(color: UiColors.Ink, width: 1.5 * k))),
                new SizedBox(width: UiSpace.Sm * k),
                new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l3_ =>
                {
                    l3_.Add(new Text(what, style: UiText.Body(k)));
                    if (role is not null)
                    {
                        l3_.Add(new Text(role, style: UiText.Detail(k, color: UiColors.Moss)));
                    }
                })),
                new SizedBox(width: UiSpace.Md * k),
                new UiKey("V"),
                new SizedBox(width: UiSpace.Xs * k),
                new Text("cambiar", style: UiText.Detail(k)),
            }))));
        });
    }
}
