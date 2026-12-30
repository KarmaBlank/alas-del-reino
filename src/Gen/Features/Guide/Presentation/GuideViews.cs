// Traducido de features/guide/presentation/guide_views.dart.
#nullable disable
namespace Worldloom.Features.Guide.Presentation;


/// <summary>
/// La tarjeta de «Primeros pasos» (`guia.md` §1), en papel del cuaderno
/// (`ui.md`). Cambia de paso en dos tiempos: el paso viejo se desvanece
/// del todo y recién entonces aparece el nuevo (nunca se superponen).
/// </summary>
public partial class GuideCard : StatelessWidget
{
    /// <summary>Ancho a 1080 p (antes 340: tapaba el mundo, `ui.md` §13.5).</summary>
    public const double Width = 280.0;
    /// <summary>Cuánto se ve el texto largo de un paso antes de plegarse.</summary>
    public static readonly DartDuration ExpandedFor = new DartDuration(seconds: 10L);
    public readonly GuideController Guide;

    public GuideCard(GuideController guide, Key key = null) : base(key: key)
    {
        this.Guide = guide;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<(string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?>(valueListenable: Guide.View, builder: (BuildContext _1, (string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)? v, Widget _2) => new AnimatedSwitcher(duration: UiMotion.Change * 2L, switchInCurve: new Interval(0.5, 1.0, curve: Curves.EaseOut), switchOutCurve: new Interval(0.5, 1.0, curve: Curves.EaseIn), layoutBuilder: (Widget current, DartList<Widget> previous) => new Stack(alignment: Alignment.TopRight, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.AddAll(previous);
            if (current is { } t2_) l1_.Add(t2_);
        })), child: (v is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new GuideStepCard(key: new ValueKey<string>($"{v.Value.Number}-{D.S(v.Value.Done)}-{D.S(v.Value.Header)}-{v.Value.Title}"), view: v.Value))));
    }
}

/// <summary>
/// La tarjeta en sí (`ui.md` §13.5): 280 de ancho y textos de detalle.
/// Al llegar un paso muestra todo; a los [GuideCard.expandedFor] se pliega a
/// rótulo, título y teclas para no tapar el mundo. F2 la oculta.
/// Un paso o subpaso nuevo (otro título) la vuelve a abrir.
/// </summary>
public partial class GuideStepCard : StatefulWidget
{
    public readonly (string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total) View;

    public GuideStepCard((string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total) view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override State<GuideStepCard> CreateState()
    {
        return new GuideStepCardState();
    }
}

public partial class GuideStepCardState : State<GuideStepCard>
{
    public bool _folded = false;
    public DartTimer _timer;

    public override void InitState()
    {
        base.InitState();
        _timer = new DartTimer(GuideCard.ExpandedFor, () =>
        {
            if (Mounted)
            {
                SetState(() => { _folded = true; });
            }
        });
    }

    public override void Dispose()
    {
        if (_timer is { } t3_) t3_.Cancel();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        (string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total) v = ((GuideStepCard)(object)Widget).View;
        return new UiCard(width: GuideCard.Width, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Md * k, UiSpace.Sm * k, UiSpace.Md * k, UiSpace.Sm * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l4_ =>
        {
            l4_.Add(new Text(v.Header ?? (v.Done ? "Primeros pasos" : $"Primeros pasos · {v.Number} de {v.Total}"), style: UiText.Label(k)));
            l4_.Add(new SizedBox(height: UiSpace.Xs * k));
            l4_.Add(new Text(v.Title, style: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700)));
            if (v.Progress is not null)
            {
                l4_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new SizedBox(height: UiSpace.Xs * k),
                    new Text(v.Progress, style: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700, color: UiColors.Sky)),
                }));
            }
            l4_.Add(new AnimatedSize(duration: UiMotion.Change, curve: UiMotion.CurveIn, alignment: Alignment.TopLeft, child: _folded ? (SingleChildRenderObjectWidget)(new SizedBox(width: DartDouble.Infinity)) : (SingleChildRenderObjectWidget)(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Text(v.Body, style: UiText.Detail(k, color: UiColors.Ink))))));
            if (DartString.IsNotEmpty(v.Keys))
            {
                l4_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new SizedBox(height: UiSpace.Xs * k),
                    new Text(v.Keys, style: UiText.Detail(k, color: UiColors.Sky)),
                }));
            }
            l4_.Add(new SizedBox(height: UiSpace.Xs * k));
            l4_.Add(new SmallKeyHint("F2", "ocultar"));
        })));
    }
}

/// <summary>Pista de tecla al pie de una tarjeta: píldora y texto en detalle.</summary>
public partial class SmallKeyHint : StatelessWidget
{
    public readonly string KeyLabel;
    public readonly string Action;

    public SmallKeyHint(string keyLabel, string action)
    {
        this.KeyLabel = keyLabel;
        this.Action = action;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new UiKey(KeyLabel),
            new SizedBox(width: UiSpace.Xs * k),
            new Text(Action, style: UiText.Detail(k)),
        }));
    }
}

/// <summary>
/// El panel de controles (F1), con todas las teclas por secciones: cada
/// tecla en su píldora y la acción al lado (`ui.md` §7, panel modal).
/// </summary>
public partial class ControlsPanel : StatelessWidget
{
    public readonly GuideController Guide;

    public ControlsPanel(GuideController guide, Key key = null) : base(key: key)
    {
        this.Guide = guide;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<bool>(valueListenable: Guide.ControlsOpen, builder: (BuildContext _1, bool open, Widget _2) => new UiPanel(open: open, title: "Controles", closeHint: "F1 o Esc cerrar", onClose: () => Guide.CloseControls(), maxWidth: 1100.0, maxHeight: 760.0, child: new SingleChildScrollView(child: new Wrap(spacing: UiSpace.Xl * k, runSpacing: UiSpace.Lg * k, children: D.Build(new DartList<Widget>(), l5_ =>
        {
            foreach (var it6_ in ControlsLib.ControlSections)
            {
                var title = it6_.Item1;
                var rows = it6_.Item2;
                if (!(Paused.Races && (title == "Carreras")))
                {
                    l5_.Add(new SizedBox(width: 320L * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l7_ =>
                    {
                        l7_.Add(new UiSectionTitle(title));
                        foreach (var it8_ in rows)
                        {
                            var key = it8_.Item1;
                            var what = it8_.Item2;
                            l7_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(crossAxisAlignment: CrossAxisAlignment.Center, children: DartList<Widget>.Of(new Widget[]
                            {
                                new SizedBox(width: 128L * k, child: new Align(alignment: Alignment.CenterLeft, child: new UiKey(key))),
                                new SizedBox(width: UiSpace.Sm * k),
                                new Expanded(child: new Text(what, style: UiText.Detail(k, color: UiColors.Ink))),
                            }))));
                        }
                    }))));
                }
            }
        })))));
    }
}

/// <summary>
/// La tira del armero (`tutorial_combate.md` §5): los 4 estilos con su
/// número y su línea; el que llevas, marcado.
/// </summary>
public partial class RackStrip : StatelessWidget
{
    public readonly PracticeController Practice;

    public RackStrip(PracticeController practice, Key key = null) : base(key: key)
    {
        this.Practice = practice;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<bool>(valueListenable: Practice.Choosing, builder: (BuildContext _1, bool open, Widget _2) =>
        {
            if (!open)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            var course = Practice.Guide.Course;
            return new Center(child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Text("Armero · elige tu estilo", style: UiText.Label(k)),
                new SizedBox(height: UiSpace.Sm * k),
                new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l9_ =>
                {
                    foreach (var it10_ in CourseStyle.Values.Indexed)
                    {
                        long i = it10_.Item1;
                        var s = it10_.Item2;
                        l9_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Xs * k), child: new SizedBox(width: 132L * k, child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                        {
                            new UiKey($"{i + 1}"),
                            new SizedBox(height: UiSpace.Xs * k),
                            new Text(s.Label, style: UiText.Subtitle(k), textAlign: TextAlign.Center),
                            new Text((course.Style == s) ? "lo llevas" : s.Line, style: UiText.Detail(k, color: (course.Style == s) ? UiColors.Sky : UiColors.InkMuted), textAlign: TextAlign.Center),
                        })))));
                    }
                })),
                new SizedBox(height: UiSpace.Sm * k),
                new Text(course.Active ? "Durante el circuito puedes cambiar cuando quieras" : (course.Style is null) ? "Los otros estilos se fabrican después" : course.SwapUsed ? "Ya usaste tu cambio" : "Puedes cambiar una vez", style: UiText.Detail(k)),
            }))));
        });
    }
}
