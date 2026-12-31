// Traducido de core/ui/ui_components.dart.
#nullable disable
namespace Worldloom.Core.Ui;


/// <summary>
/// Componentes base del sistema «Cuaderno de viaje» (`docs/specs/ui.md`).
/// Todos leen [UiScale.of] para crecer con la ventana.
/// Tarjeta de papel: la superficie de casi todo (avisos, guía, paneles).
/// Borde de tinta suave, esquinas redondeadas y sombra azulada.
/// </summary>
public partial class UiCard : StatelessWidget
{
    public readonly Widget Child;
    public readonly EdgeInsetsGeometry Padding;
    public readonly double Radius;
    public readonly double? Width;
    /// <summary>0 = borde de tinta suave; 1 = borde de oro (elegido o pulso).</summary>
    public readonly double Highlight;
    public readonly bool Shadow;

    public UiCard(Widget child, Key key = null, EdgeInsetsGeometry padding = null, double radius = 10.0, double? width = default, double highlight = 0.0, bool shadow = true) : base(key: key)
    {
        this.Child = child;
        this.Padding = padding;
        this.Radius = radius;
        this.Width = width;
        this.Highlight = highlight;
        this.Shadow = shadow;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        double h = D.Clamp((double)Highlight, 0.0, 1.0);
        return new Container(width: (Width is null) ? (double?)(null) : (double?)(Width.Value * k), padding: Padding ?? new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Sm * k), decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), Radius * k), border: Border.All(color: Color.Lerp(UiColors.InkSoft, UiColors.Gold, h), width: (1.6 + 1.2 * h) * k), boxShadow: Shadow ? (DartList<BoxShadow>)(UiShadows.Card(k)) : (DartList<BoxShadow>)(null)), child: Child);
    }
}

/// <summary>
/// Píldora de tecla: «E», «Tab», «Mantén clic». Papel sólido, borde de
/// tinta y texto en negrita; siempre al lado de la acción que hace.
/// </summary>
public partial class UiKey : StatelessWidget
{
    public readonly string Label;

    /// <summary>Tal cual, sin pasar por las teclas del jugador (las del mando).</summary>
    public readonly bool Raw;

    public UiKey(string label, Key key = null, bool raw = false) : base(key: key)
    {
        this.Raw = raw;
        this.Label = label;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        // Sin `alignment` en el Container: con él la píldora se estira a todo
        // el alto que le dé una fila (se veía como una columna).
        return new Container(constraints: new BoxConstraints(minWidth: 26L * k, minHeight: 26L * k), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 7L * k, vertical: 3L * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * k), border: Border.All(color: UiColors.Ink, width: 1.4 * k), boxShadow: DartList<BoxShadow>.Of(new BoxShadow[]
        {
            new BoxShadow(color: UiColors.InkSoft, offset: new Offset(0.0, 2L * k)),
        })), child: new Align(widthFactor: 1.0, heightFactor: 1.0, child: new Text(Raw ? Label : KeyMap.Label(Label), style: UiText.Key(k))));
    }
}

/// <summary>Una acción con su tecla: [UiKey] + texto en una línea.</summary>
public partial class UiKeyHint : StatelessWidget
{
    public readonly string KeyLabel;
    public readonly string Action;

    public UiKeyHint(string keyLabel, string action, Key key = null) : base(key: key)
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
            new SizedBox(width: UiSpace.Sm * k),
            new Text(Action, style: UiText.Body(k)),
        }));
    }
}

/// <summary>
/// Aviso de interacción bajo la mira (`recursos.md` §5.1): una tarjeta
/// chica con píldoras de tecla. Acepta el formato de [parseKeyHints].
/// </summary>
public partial class UiPrompt : StatelessWidget
{
    public readonly string Text;

    public UiPrompt(string text, Key key = null) : base(key: key)
    {
        this.Text = text;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var parts = UiComponentsLib.ParseKeyHints(Text);
        DartList<Widget> children = new DartList<Widget>();
        for (long i = 0; i < parts.Length; i++)
        {
            if (i > 0)
            {
                children.Add(new SizedBox(width: UiSpace.Lg * k));
            }
            (string Key, string Text) p = parts[i];
            children.Add((p.Key is null) ? (StatelessWidget)(new global::Worldloom.Interfaz.Text(KeyMap.InText(p.Text), style: UiText.Body(k))) : (StatelessWidget)(new UiKeyHint(keyLabel: p.Key, action: p.Text)));
        }
        return new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Xs * k + 1L), child: new Row(mainAxisSize: MainAxisSize.Min, children: children));
    }
}

/// <summary>
/// Aviso corto de una línea (arriba al centro): franja de color a la
/// izquierda según el tipo y el texto. Lo decide quien lo muestra; el
/// tipo nunca va solo por color (el texto lo dice).
/// </summary>
public partial class UiToast : StatelessWidget
{
    public readonly string Text;
    public readonly Color Accent;

    public UiToast(string text, Key key = null, Color accent = null) : base(key: key)
    {
        accent ??= UiColors.Gold;
        this.Text = text;
        this.Accent = accent;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiCard(padding: EdgeInsets.Zero, child: new IntrinsicHeight(child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Container(width: 4L * k, margin: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: UiSpace.Xs * k), decoration: new BoxDecoration(color: Accent, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 2L * k))),
            new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Sm * k, UiSpace.Xs * k, UiSpace.Md * k, UiSpace.Xs * k), child: new global::Worldloom.Interfaz.Text(KeyMap.InText(Text), style: UiText.Body(k))),
        }))));
    }
}

/// <summary>
/// Panel modal (F1, Códice, inventario): velo azul noche, tarjeta grande,
/// título, pista de cierre y contenido. Entra y sale con fundido.
/// </summary>
public partial class UiPanel : StatelessWidget
{
    public readonly bool Open;
    public readonly string Title;
    public readonly string CloseHint;
    public readonly Widget Child;
    public readonly System.Action OnClose;
    public readonly double MaxWidth;
    public readonly double MaxHeight;

    public UiPanel(bool open, string title, Widget child, Key key = null, string closeHint = "Esc cerrar", System.Action onClose = null, double maxWidth = 980.0, double maxHeight = 680.0) : base(key: key)
    {
        this.Open = open;
        this.Title = title;
        this.Child = child;
        this.CloseHint = closeHint;
        this.OnClose = onClose;
        this.MaxWidth = maxWidth;
        this.MaxHeight = maxHeight;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new AnimatedOpacity(opacity: Open ? 1.0 : 0.0, duration: Open ? UiMotion.Enter : UiMotion.Quick, curve: Open ? UiMotion.CurveIn : UiMotion.CurveOut, child: new IgnorePointer(ignoring: !Open, child: new GestureDetector(onTap: OnClose, child: new Container(color: UiColors.Scrim, alignment: Alignment.Center, child: new GestureDetector(onTap: () =>
        {
        }, child: new Container(constraints: new BoxConstraints(maxWidth: MaxWidth * k, maxHeight: MaxHeight * k), margin: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Row(crossAxisAlignment: CrossAxisAlignment.Baseline, textBaseline: TextBaseline.Alphabetic, children: DartList<Widget>.Of(new Widget[]
            {
                new Expanded(child: new Text(Title, style: UiText.Title(k))),
                new Text(CloseHint, style: UiText.Detail(k)),
            })),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: Child),
        }))))))));
    }
}

/// <summary>
/// Título de sección dentro de un panel: subtítulo en oro oscuro y una
/// línea fina de tinta tenue debajo.
/// </summary>
public partial class UiSectionTitle : StatelessWidget
{
    public readonly string Text;

    public UiSectionTitle(string text, Key key = null) : base(key: key)
    {
        this.Text = text;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new Container(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Sm * k), decoration: new BoxDecoration(border: new Border(bottom: new BorderSide(color: UiColors.InkFaint, width: 1L * k))), child: new global::Worldloom.Interfaz.Text(KeyMap.InText(Text), style: UiText.Subtitle(k, color: UiColors.GoldInk)));
    }
}

/// <summary>
/// Muestra u oculta con fundido (nada aparece de golpe). Con `visible`
/// en falso y el fundido terminado, no dibuja nada.
/// </summary>
public partial class UiFade : StatelessWidget
{
    public readonly bool Visible;
    public readonly Widget Child;

    public UiFade(bool visible, Widget child, Key key = null) : base(key: key)
    {
        this.Visible = visible;
        this.Child = child;
    }

    public override Widget Build(BuildContext context)
    {
        return new AnimatedOpacity(opacity: Visible ? 1.0 : 0.0, duration: Visible ? UiMotion.Enter : UiMotion.Exit, curve: Visible ? UiMotion.CurveIn : UiMotion.CurveOut, child: Child);
    }
}

/// <summary>
/// Botón de papel. `primary`: relleno de oro (la acción principal del
/// panel, una sola); si no, papel con borde de tinta. Desactivado: tinta
/// de `missing` y sin relleno (el motivo va en texto al lado, R5).
/// </summary>
public partial class UiButton : StatelessWidget
{
    public readonly string Label;
    public readonly bool Primary;
    public readonly bool Enabled;
    public readonly System.Action<TapDownDetails> OnTapDown;
    public readonly System.Action<TapUpDetails> OnTapUp;
    public readonly System.Action OnTapCancel;
    public readonly System.Action OnTap;

    public UiButton(string label, Key key = null, bool primary = false, bool enabled = true, System.Action<TapDownDetails> onTapDown = null, System.Action<TapUpDetails> onTapUp = null, System.Action onTapCancel = null, System.Action onTap = null) : base(key: key)
    {
        this.Label = label;
        this.Primary = primary;
        this.Enabled = enabled;
        this.OnTapDown = onTapDown;
        this.OnTapUp = onTapUp;
        this.OnTapCancel = onTapCancel;
        this.OnTap = onTap;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        Color fill = (!Enabled) ? Colors.Transparent : Primary ? UiColors.Gold.WithValues(alpha: 0.85) : UiColors.PaperSolid;
        return new MouseRegion(cursor: Enabled ? (MouseCursor)(SystemMouseCursors.Click) : (MouseCursor)(MouseCursor.Defer), child: new GestureDetector(onTapDown: Enabled ? (System.Action<TapDownDetails>)(OnTapDown) : (System.Action<TapDownDetails>)(null), onTapUp: Enabled ? (System.Action<TapUpDetails>)(OnTapUp) : (System.Action<TapUpDetails>)(null), onTapCancel: Enabled ? (System.Action)(OnTapCancel) : (System.Action)(null), onTap: Enabled ? (System.Action)(OnTap) : (System.Action)(null), child: new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Lg * k, vertical: UiSpace.Sm * k), decoration: new BoxDecoration(color: fill, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: Enabled ? UiColors.Ink : UiColors.Missing, width: 1.4 * k), boxShadow: Enabled ? (DartList<BoxShadow>)(DartList<BoxShadow>.Of(new BoxShadow[]
        {
            new BoxShadow(color: UiColors.InkSoft, offset: new Offset(0.0, 2L * k)),
        })) : (DartList<BoxShadow>)(null)), child: new Text(Label, style: UiText.Body(k, color: Enabled ? UiColors.Ink : UiColors.Missing).CopyWith(fontWeight: FontWeight.W700)))));
    }
}

/// <summary>
/// Pestaña o filtro en forma de píldora; la elegida con fondo de oro
/// suave y borde de oro.
/// </summary>
public partial class UiChip : StatelessWidget
{
    public readonly string Label;
    public readonly bool Selected;
    public readonly System.Action OnTap;

    public UiChip(string label, bool selected, Key key = null, System.Action onTap = null) : base(key: key)
    {
        this.Label = label;
        this.Selected = selected;
        this.OnTap = onTap;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(onTap: OnTap, child: new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Xs * k), decoration: new BoxDecoration(color: Selected ? UiColors.Gold.WithValues(alpha: 0.3) : Colors.Transparent, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: Selected ? UiColors.Gold : UiColors.InkSoft, width: (Selected ? (double)(2L) : (double)(1.2)) * k)), child: new Text(Label, style: UiText.Detail(k, color: UiColors.Ink)))));
    }
}

/// <summary>
/// Fila de pistas de teclas al pie de un panel:
/// `[Clic] tomar  [Q] tirar …` en Detalle. Reemplaza las líneas largas
/// de texto con teclas (R8).
/// </summary>
public partial class UiKeyLegend : StatelessWidget
{
    /// <summary>(tecla, acción).</summary>
    public readonly DartList<(string, string)> Items;

    public UiKeyLegend(DartList<(string, string)> items, Key key = null) : base(key: key)
    {
        this.Items = items;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new Wrap(spacing: UiSpace.Md * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            foreach (var it2_ in Items)
            {
                var key = it2_.Item1;
                var what = it2_.Item2;
                l1_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new UiKey(key),
                    new SizedBox(width: UiSpace.Xs * k),
                    new Text(what, style: UiText.Detail(k)),
                })));
            }
        }));
    }
}

/// <summary>
/// Entra con fundido y un deslizamiento corto al montarse (para piezas
/// que el padre agrega y quita; la salida la hace un `AnimatedSwitcher`
/// del padre).
/// </summary>
public partial class UiEnter : StatelessWidget
{
    public readonly Widget Child;
    /// <summary>Píxeles a 1080p que se desliza hacia arriba al entrar.</summary>
    public readonly double Offset;

    public UiEnter(Widget child, Key key = null, double offset = 14.0) : base(key: key)
    {
        this.Child = child;
        this.Offset = offset;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new TweenAnimationBuilder<double>(tween: new Tween<double>(begin: 0.0, end: 1.0), duration: UiMotion.Enter, curve: UiMotion.CurveIn, child: Child, builder: (BuildContext context2, double t, Widget child) => new Opacity(opacity: t, child: new Transform(default(Transform.CtorTranslate), offset: new global::Worldloom.Interfaz.Offset(0.0, Offset * k * (1L - t)), child: child)));
    }
}

/// <summary>
/// Tema de Material sobre papel: campos, botones, deslizadores e
/// interruptores toman la tinta, el oro y los tamaños del sistema. Va
/// alrededor de los paneles que usan widgets de Material (inicio, sala,
/// ajustes) para que no salgan con el tema oscuro de la app.
/// </summary>
public partial class UiPaperTheme : StatelessWidget
{
    public readonly Widget Child;

    public UiPaperTheme(Widget child, Key key = null) : base(key: key)
    {
        this.Child = child;
    }

    public static ThemeData Of(BuildContext context)
    {
        double k = UiScale.Of(context);
        var scheme = ColorScheme.FromSeed(seedColor: UiColors.Gold, brightness: Brightness.Light).CopyWith(primary: UiColors.GoldInk, onPrimary: UiColors.PaperSolid, primaryContainer: UiColors.Gold, onPrimaryContainer: UiColors.Ink, secondaryContainer: UiColors.PaperDeep, onSecondaryContainer: UiColors.Ink, surface: UiColors.PaperSolid, onSurface: UiColors.Ink, onSurfaceVariant: UiColors.InkMuted, outline: UiColors.InkSoft, outlineVariant: UiColors.InkFaint, error: UiColors.Ember);
        var @base = new ThemeData(colorScheme: scheme, brightness: Brightness.Light);
        var body = UiText.Body(k);
        var detail = UiText.Detail(k);
        return @base.CopyWith(textTheme: @base.TextTheme.CopyWith(headlineSmall: UiText.Title(k), titleLarge: UiText.Title(k), titleMedium: UiText.Subtitle(k), titleSmall: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700), bodyLarge: body, bodyMedium: body, bodySmall: detail, labelLarge: body.CopyWith(fontWeight: FontWeight.W700)), inputDecorationTheme: new InputDecorationTheme(filled: true, fillColor: UiColors.PaperSolid, labelStyle: detail, border: new OutlineInputBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), borderSide: new BorderSide(color: UiColors.InkSoft)), enabledBorder: new OutlineInputBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), borderSide: new BorderSide(color: UiColors.InkSoft)), focusedBorder: new OutlineInputBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), borderSide: new BorderSide(color: UiColors.Gold, width: 2.0))), filledButtonTheme: new FilledButtonThemeData(style: FilledButton.StyleFrom(backgroundColor: UiColors.Gold, foregroundColor: UiColors.Ink, textStyle: body.CopyWith(fontWeight: FontWeight.W700), shape: new RoundedRectangleBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), side: new BorderSide(color: UiColors.Ink, width: 1.4)))), outlinedButtonTheme: new OutlinedButtonThemeData(style: OutlinedButton.StyleFrom(foregroundColor: UiColors.Ink, textStyle: body.CopyWith(fontWeight: FontWeight.W700), side: new BorderSide(color: UiColors.Ink, width: 1.4), shape: new RoundedRectangleBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k)))), textButtonTheme: new TextButtonThemeData(style: TextButton.StyleFrom(foregroundColor: UiColors.GoldInk, textStyle: body.CopyWith(fontWeight: FontWeight.W700))), sliderTheme: new SliderThemeData(activeTrackColor: UiColors.GoldInk, inactiveTrackColor: UiColors.PaperDeep, thumbColor: UiColors.Gold), switchTheme: new SwitchThemeData(thumbColor: WidgetStateProperty.ResolveWith<Color>((DartSet<WidgetState> s) => s.Contains(WidgetState.Selected) ? UiColors.Gold : UiColors.PaperSolid), trackColor: WidgetStateProperty.ResolveWith<Color>((DartSet<WidgetState> s) => s.Contains(WidgetState.Selected) ? UiColors.GoldInk : UiColors.PaperDeep)), progressIndicatorTheme: new ProgressIndicatorThemeData(color: UiColors.GoldInk), iconTheme: new IconThemeData(color: UiColors.Ink));
    }

    public override Widget Build(BuildContext context)
    {
        return new Theme(data: Of(context), child: Child);
    }
}
public static partial class UiComponentsLib
{

    /// <summary>
    /// Partes de un aviso con teclas, escrito como en los specs:
    /// `'E  Recoger piedra  ·  Clic  Cortar'` (dos espacios entre la tecla y
    /// la acción; `  ·  ` entre acciones). Una parte sin dos espacios, o con
    /// una «tecla» de más de 14 letras, es texto suelto (`key == null`).
    /// </summary>
    public static DartList<(string Key, string Text)> ParseKeyHints(string text)
    {
        return D.Build(new DartList<(string Key, string Text)>(), l3_ =>
        {
            foreach (var part in DartString.Split(text, "  ·  "))
            {
                if (DartString.IsNotEmpty(DartString.Trim(part)))
                {
                    l3_.Add(((System.Func<(string Key, string Text)>)(() =>
                    {
                        long i = DartString.IndexOf(part, "  ");
                        if (i <= 0 || i > 14)
                        {
                            return (Key: (string)(null), Text: DartString.Trim(part));
                        }
                        var rest = DartString.Trim(DartString.Substring(part, i));
                        if (DartString.IsEmpty(rest))
                        {
                            return (Key: (string)(null), Text: DartString.Trim(part));
                        }
                        return (Key: DartString.Trim(DartString.Substring(part, 0L, i)), Text: rest);
                    }))());
                }
            }
        });
    }
}
