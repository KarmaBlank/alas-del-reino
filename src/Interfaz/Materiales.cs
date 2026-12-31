namespace Worldloom.Interfaz;

// Botones, campos de texto, deslizadores y demás, con el aspecto de
// Material 3 que usa el juego.

public static class Colors
{
    public static readonly Color Black = new(0xFF000000), Black54 = new(0x8A000000), Black87 = new(0xDD000000),
        Transparent = new(0), White = new(0xFFFFFFFF), White38 = new(0x62FFFFFF), White70 = new(0xB3FFFFFF);
}

/// <summary>Un ícono hecho de trazos en un cuadro de 24 × 24.</summary>
public class IconData(System.Action<Canvas, Paint> draw) { internal readonly System.Action<Canvas, Paint> Draw = draw; }
public static class Icons
{
    static IconData Lines(double[][] all, double[][] circles = null, bool filled = false) => new((c, p) =>
    {
        if (!filled) { p.Style = PaintingStyle.Stroke; p.StrokeWidth = 2; p.StrokeCap = StrokeCap.Round; p.StrokeJoin = StrokeJoin.Round; }
        foreach (var l in all)
        {
            var path = new Path();
            path.MoveTo(l[0], l[1]);
            for (var i = 2; i + 1 < l.Length; i += 2) path.LineTo(l[i], l[i + 1]);
            if (filled || l.Length > 6 && l[0] == l[^2] && l[1] == l[^1]) path.Close();
            c.DrawPath(path, p);
        }
        foreach (var o in circles ?? [])
        {
            p.Style = o.Length > 3 ? PaintingStyle.Fill : PaintingStyle.Stroke;
            c.DrawCircle(new(o[0], o[1]), o[2], p);
        }
    });
    static double[] Star(double x, double y, double r) =>
        [x, y - r, x + r * .28, y - r * .28, x + r, y, x + r * .28, y + r * .28, x, y + r, x - r * .28, y + r * .28, x - r, y, x - r * .28, y - r * .28];
    public static readonly IconData
        AutoAwesome = Lines([Star(10, 13, 7), Star(19, 5, 3.4), Star(19, 19, 3)], filled: true),
        CasinoOutlined = Lines([[4, 4, 20, 4, 20, 20, 4, 20, 4, 4]], [[8, 8, 1.4, 1], [16, 8, 1.4, 1], [12, 12, 1.4, 1], [8, 16, 1.4, 1], [16, 16, 1.4, 1]]),
        Close = Lines([[6, 6, 18, 18], [18, 6, 6, 18]]),
        Copy = Lines([[8, 6, 20, 6, 20, 22, 8, 22, 8, 6], [4, 17, 4, 2, 16, 2]]),
        Navigation = Lines([[12, 2, 4.5, 20.3, 5.2, 21, 12, 18, 18.8, 21, 19.5, 20.3]], filled: true),
        Public = Lines([[3, 12, 21, 12], [12, 3, 8.5, 7.5, 8.5, 16.5, 12, 21, 15.5, 16.5, 15.5, 7.5, 12, 3]], [[12, 12, 9]]),
        Search = Lines([[14.6, 14.6, 20, 20]], [[9.5, 9.5, 5.6]]);
}
public class IconThemeData(double? size = null, Color color = null) { public readonly double? Size = size; public readonly Color Color = color; }
public class Icon(IconData icon, double? size = null, Color color = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) =>
        new CustomPaint(new P(icon, color ?? DefaultTextStyle.Of(context).Color ?? Colors.White), size: new Size(default(Size.CtorSquare), size ?? 24));
    sealed class P(IconData i, Color color) : CustomPainter
    {
        readonly IconData _i = i;
        readonly Color _c = color;
        public override void Paint(Canvas canvas, Size size) { canvas.Scale(size.Width / 24); _i.Draw(canvas, new Paint { Color = _c }); }
        public override bool ShouldRepaint(CustomPainter o) => ((P)o)._i != _i || ((P)o)._c != _c;
    }
}

// ── Tema ───────────────────────────────────────────────────────────────

public class ColorScheme(
    Brightness brightness, Color primary, Color onPrimary, Color secondaryContainer, Color onSecondaryContainer,
    Color surface, Color onSurface, Color onSurfaceVariant, Color outline, Color outlineVariant, Color surfaceContainerHighest)
{
    public readonly Brightness Brightness = brightness;
    public readonly Color Primary = primary, OnPrimary = onPrimary, SecondaryContainer = secondaryContainer, OnSecondaryContainer = onSecondaryContainer,
        Surface = surface, OnSurface = onSurface, OnSurfaceVariant = onSurfaceVariant, Outline = outline, OutlineVariant = outlineVariant,
        SurfaceContainerHighest = surfaceContainerHighest;

    /// <summary>
    /// Los colores que salen de un color base. Aproxima los tonos de Material
    /// mezclando la base con blanco y negro.
    /// </summary>
    public static ColorScheme FromSeed(Color seedColor, Brightness brightness = null)
    {
        Color T(double tone, double chroma)
        {
            var l = 0.2126 * seedColor.R + 0.7152 * seedColor.G + 0.0722 * seedColor.B;
            double C(double v) => System.Math.Clamp(tone + (v - l) * chroma, 0, 1);
            return new(1, C(seedColor.R), C(seedColor.G), C(seedColor.B));
        }
        return brightness == Brightness.Dark
            ? new(brightness, T(.78, .75), T(.2, .6), T(.29, .25), T(.88, .2), T(.075, .08), T(.88, .06), T(.76, .1), T(.55, .1), T(.27, .1), T(.21, .08))
            : new(Brightness.Light, T(.4, .8), Colors.White, T(.88, .25), T(.2, .3), T(.97, .05), T(.1, .06), T(.28, .1), T(.46, .1), T(.77, .1), T(.88, .06));
    }
    public ColorScheme CopyWith(
        Brightness brightness = null, Color primary = null, Color onPrimary = null, Color secondary = null, Color onSecondary = null,
        Color secondaryContainer = null, Color onSecondaryContainer = null, Color surface = null, Color onSurface = null, Color onSurfaceVariant = null,
        Color outline = null, Color outlineVariant = null, Color surfaceContainerHighest = null, Color surfaceTint = null, Color error = null,
        Color primaryContainer = null, Color onPrimaryContainer = null) =>
        new(brightness ?? Brightness, primary ?? Primary, onPrimary ?? OnPrimary, secondaryContainer ?? SecondaryContainer, onSecondaryContainer ?? OnSecondaryContainer,
            surface ?? Surface, onSurface ?? OnSurface, onSurfaceVariant ?? OnSurfaceVariant, outline ?? Outline, outlineVariant ?? OutlineVariant,
            surfaceContainerHighest ?? SurfaceContainerHighest);
}

public class TextTheme(
    TextStyle headlineSmall = null, TextStyle titleLarge = null, TextStyle titleMedium = null, TextStyle titleSmall = null,
    TextStyle bodyLarge = null, TextStyle bodyMedium = null, TextStyle bodySmall = null,
    TextStyle labelLarge = null, TextStyle labelMedium = null, TextStyle labelSmall = null)
{
    public readonly TextStyle HeadlineSmall = headlineSmall, TitleLarge = titleLarge, TitleMedium = titleMedium, TitleSmall = titleSmall,
        BodyLarge = bodyLarge, BodyMedium = bodyMedium, BodySmall = bodySmall, LabelLarge = labelLarge, LabelMedium = labelMedium, LabelSmall = labelSmall;
    public TextTheme CopyWith(
        TextStyle headlineSmall = null, TextStyle titleLarge = null, TextStyle titleMedium = null, TextStyle titleSmall = null,
        TextStyle bodyLarge = null, TextStyle bodyMedium = null, TextStyle bodySmall = null,
        TextStyle labelLarge = null, TextStyle labelMedium = null, TextStyle labelSmall = null) =>
        new(headlineSmall ?? HeadlineSmall, titleLarge ?? TitleLarge, titleMedium ?? TitleMedium, titleSmall ?? TitleSmall,
            bodyLarge ?? BodyLarge, bodyMedium ?? BodyMedium, bodySmall ?? BodySmall, labelLarge ?? LabelLarge, labelMedium ?? LabelMedium, labelSmall ?? LabelSmall);
    public static TextTheme Of(ColorScheme c)
    {
        TextStyle S(double size, double height, FontWeight w, double space, Color color) => new(color: color, fontSize: size, height: height / size, fontWeight: w, letterSpacing: space);
        FontWeight n = FontWeight.W400, m = FontWeight.W500;
        return new(S(24, 32, n, 0, c.OnSurface), S(22, 28, n, 0, c.OnSurface), S(16, 24, m, .15, c.OnSurface), S(14, 20, m, .1, c.OnSurface),
            S(16, 24, n, .5, c.OnSurface), S(14, 20, n, .25, c.OnSurface), S(12, 16, n, .4, c.OnSurfaceVariant),
            S(14, 20, m, .1, c.OnSurface), S(12, 16, m, .5, c.OnSurface), S(11, 16, m, .5, c.OnSurface));
    }
}

public sealed class WidgetState(string n, long i) : DartEnum(n, i)
{ public static readonly WidgetState Hovered = new("hovered", 0), Pressed = new("pressed", 2), Selected = new("selected", 4), Disabled = new("disabled", 6); }
public class WidgetStateProperty<T>(System.Func<DartSet<WidgetState>, T> f) { public T Resolve(DartSet<WidgetState> s) => f(s); }
public static class WidgetStateProperty { public static WidgetStateProperty<T> ResolveWith<T>(System.Func<DartSet<WidgetState>, T> callback) => new(callback); }

public class ButtonStyle(
    Color backgroundColor = null, Color foregroundColor = null, TextStyle textStyle = null, OutlinedBorder shape = null, BorderSide side = null)
{
    public readonly Color Back = backgroundColor, Front = foregroundColor;
    public readonly TextStyle Words = textStyle;
    public readonly OutlinedBorder Shape = shape;
    public readonly BorderSide Side = side ?? (shape?.Side is { Width: > 0 } s ? s : null);
}
public class FilledButtonThemeData(ButtonStyle style = null) { public readonly ButtonStyle Style = style; }
public class OutlinedButtonThemeData(ButtonStyle style = null) { public readonly ButtonStyle Style = style; }
public class TextButtonThemeData(ButtonStyle style = null) { public readonly ButtonStyle Style = style; }
public class SliderThemeData(Color activeTrackColor = null, Color inactiveTrackColor = null, Color thumbColor = null)
{ public readonly Color Active = activeTrackColor, Inactive = inactiveTrackColor, Thumb = thumbColor; }
public class SwitchThemeData(WidgetStateProperty<Color> thumbColor = null, WidgetStateProperty<Color> trackColor = null)
{ public readonly WidgetStateProperty<Color> Thumb = thumbColor, Track = trackColor; }
public class ProgressIndicatorThemeData(Color color = null) { public readonly Color Color = color; }
public abstract class InputBorder(BorderSide side, BorderRadius radius) { public readonly BorderSide Side = side ?? new(); public readonly BorderRadius Radius = radius; }
public class OutlineInputBorder(BorderSide borderSide = null, BorderRadius borderRadius = null)
    : InputBorder(borderSide, borderRadius ?? new(default(BorderRadius.CtorCircular), 4));
public class InputDecorationTheme(
    bool filled = false, Color fillColor = null, TextStyle labelStyle = null, InputBorder border = null, InputBorder enabledBorder = null, InputBorder focusedBorder = null)
{
    public readonly bool Filled = filled;
    public readonly Color FillColor = fillColor;
    public readonly TextStyle LabelStyle = labelStyle;
    public readonly InputBorder Enabled = enabledBorder ?? border, Focused = focusedBorder ?? border;
}
public class DialogThemeData(Color backgroundColor = null);
public class VisualDensity(double d) { public readonly double D = d; public static readonly VisualDensity Compact = new(-2), Standard = new(0); }

public class ThemeData
{
    public readonly ColorScheme ColorScheme;
    public readonly TextTheme TextTheme;
    public readonly FilledButtonThemeData Filled;
    public readonly OutlinedButtonThemeData Outlined;
    public readonly TextButtonThemeData TextButton;
    public readonly SliderThemeData Slider;
    public readonly SwitchThemeData Switch;
    public readonly InputDecorationTheme Input;
    public readonly ProgressIndicatorThemeData Progress;
    public readonly IconThemeData Icons;
    public readonly Color DividerColor;
    public ThemeData(
        Color colorSchemeSeed = null, Brightness brightness = null, ColorScheme colorScheme = null, TextTheme textTheme = null,
        FilledButtonThemeData filledButtonTheme = null, OutlinedButtonThemeData outlinedButtonTheme = null, TextButtonThemeData textButtonTheme = null,
        SliderThemeData sliderTheme = null, SwitchThemeData switchTheme = null, InputDecorationTheme inputDecorationTheme = null,
        ProgressIndicatorThemeData progressIndicatorTheme = null, IconThemeData iconTheme = null, Color dividerColor = null)
    {
        ColorScheme = colorScheme ?? ColorScheme.FromSeed(colorSchemeSeed ?? new Color(0xFF6750A4), brightness);
        TextTheme = textTheme ?? TextTheme.Of(ColorScheme);
        (Filled, Outlined, TextButton, Slider, Switch) = (filledButtonTheme, outlinedButtonTheme, textButtonTheme, sliderTheme, switchTheme);
        (Input, Progress, Icons, DividerColor) = (inputDecorationTheme, progressIndicatorTheme, iconTheme, dividerColor);
    }
    public ThemeData CopyWith(
        ColorScheme colorScheme = null, TextTheme textTheme = null,
        FilledButtonThemeData filledButtonTheme = null, OutlinedButtonThemeData outlinedButtonTheme = null, TextButtonThemeData textButtonTheme = null,
        SliderThemeData sliderTheme = null, SwitchThemeData switchTheme = null, InputDecorationTheme inputDecorationTheme = null,
        ProgressIndicatorThemeData progressIndicatorTheme = null, IconThemeData iconTheme = null, Color dividerColor = null) =>
        new(null, null, colorScheme ?? ColorScheme, textTheme ?? TextTheme, filledButtonTheme ?? Filled, outlinedButtonTheme ?? Outlined,
            textButtonTheme ?? TextButton, sliderTheme ?? Slider, switchTheme ?? Switch, inputDecorationTheme ?? Input,
            progressIndicatorTheme ?? Progress, iconTheme ?? Icons, dividerColor ?? DividerColor);
}
public class Theme(ThemeData data, Widget child, Key key = null) : InheritedWidget(child, key)
{
    readonly ThemeData _data = data;
    static readonly ThemeData Plain = new(new Color(0xFF6750A4), Brightness.Light);
    public override bool UpdateShouldNotify(InheritedWidget old) => !ReferenceEquals(((Theme)old)._data, _data);
    public static ThemeData Of(BuildContext context) => context.DependOn<Theme>()?._data ?? Plain;
}

// ── La aplicación ──────────────────────────────────────────────────────

public class OverlayEntry(System.Func<BuildContext, Widget> builder)
{
    internal Overlay.S Home;
    internal readonly System.Func<BuildContext, Widget> Builder = builder;
    public void MarkNeedsBuild() => Home?.Again();
    public void Remove() => Home?.Take(this);
}
/// <summary>Lo que va encima de todo: avisos, diálogos, lo que se arrastra.</summary>
public class Overlay(Widget child) : StatefulWidget
{
    readonly Widget _child = child;
    internal static S Main;
    public override State CreateState() => new S();
    internal sealed class S : State<Overlay>
    {
        readonly List<OverlayEntry> _all = [];
        public override void InitState() => Main = this;
        public void Insert(OverlayEntry e) { e.Home = this; _all.Add(e); Again(); }
        public void Take(OverlayEntry e) { if (_all.Remove(e)) Again(); }
        public void Again() { if (Mounted) Owner.MarkNeedsBuild(); }
        public override Widget Build(BuildContext context)
        {
            var l = new DartList<Widget> { Widget._child };
            foreach (var e in _all) l.Add(e.Builder(context));
            return new Stack(fit: StackFit.Expand, children: l);
        }
    }
}

public abstract class Route { internal abstract Widget Page(BuildContext c); internal bool See; internal abstract void Done(object result); }
public class MaterialPageRoute<T>(System.Func<BuildContext, Widget> builder) : Route
{
    internal readonly TaskCompletionSource<T> Result = new();
    internal override Widget Page(BuildContext c) => builder(c);
    internal override void Done(object r) => Result.TrySetResult(r is T t ? t : default);
}
public class NavigatorState : State<Navigator>
{
    readonly List<Route> _all = [];
    public Task<T> Push<T>(MaterialPageRoute<T> route)
    {
        SetState(() => _all.Add(route));
        return route.Result.Task;
    }
    public bool CanPop() => _all.Count > 0;
    public void Pop(object result = null)
    {
        if (_all.Count == 0) return;
        var r = _all[^1];
        SetState(() => _all.RemoveAt(_all.Count - 1));
        r.Done(result);
    }
    public void Pop<T>(T result = default) => Pop((object)result);
    public override Widget Build(BuildContext context)
    {
        var l = new DartList<Widget> { new KeyedSubtree(Widget.Home) };
        foreach (var r in _all) l.Add(r.See ? r.Page(context) : new DecoratedBox(new BoxDecoration(Theme.Of(context).ColorScheme.Surface), r.Page(context)));
        return new Stack(fit: StackFit.Expand, children: l);
    }
}
public class Navigator(Widget home) : StatefulWidget
{
    internal readonly Widget Home = home;
    public override State CreateState() => new NavigatorState();
    public static NavigatorState Of(BuildContext context, bool rootNavigator = false) => context.FindAncestorState<NavigatorState>();
}

public class MaterialApp(Widget home, string title = "", bool debugShowCheckedModeBanner = true, ThemeData theme = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var t = theme ?? new ThemeData();
        return new Theme(t, new DefaultTextStyle(t.TextTheme.BodyMedium, new Overlay(new Navigator(home))));
    }
}
public class Scaffold(Widget body = null, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => new ColoredBox(Theme.Of(context).ColorScheme.Surface, new SizedBox(default(SizedBox.CtorExpand), body)); }

public sealed class MaterialType(string n, long i) : DartEnum(n, i)
{ public static readonly MaterialType Canvas = new("canvas", 0), Transparency = new("transparency", 4); }
/// <summary>`Material` de la interfaz: una hoja con color y estilo de texto.</summary>
public class MaterialSheet(Widget child = null, MaterialType type = null, Color color = null, BorderRadiusGeometry borderRadius = null, TextStyle textStyle = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var t = Theme.Of(context);
        Widget w = new DefaultTextStyle(textStyle ?? t.TextTheme.BodyMedium, child);
        return type == MaterialType.Transparency ? w : new DecoratedBox(new BoxDecoration(color ?? t.ColorScheme.Surface, borderRadius: borderRadius), w);
    }
}
public class Card(Widget child = null, EdgeInsetsGeometry margin = null, Color color = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new Container(margin: margin ?? new EdgeInsets(default(EdgeInsets.CtorAll), 4),
        decoration: new BoxDecoration(color ?? Color.Lerp(Theme.Of(context).ColorScheme.Surface, Theme.Of(context).ColorScheme.Primary, .05), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 12)), child: child);
}
public class Divider(double? height = null, double? thickness = null, Color color = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new SizedBox(height: height ?? 16, child:
        new Center(new Container(height: thickness ?? 1, color: color ?? Theme.Of(context).DividerColor ?? Theme.Of(context).ColorScheme.OutlineVariant)));
}

public class Dialog(Color backgroundColor = null, OutlinedBorder shape = null, Widget child = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new Center(new Padding(new EdgeInsets(40, 24, 40, 24), new ConstrainedBox(new(280),
        new DecoratedBox(new BoxDecoration(backgroundColor ?? Theme.Of(context).ColorScheme.Surface,
            shape?.Side is { Width: > 0 } s ? Border.All(s.Color, s.Width) : null, shape?.BorderRadius ?? new BorderRadiusGeometry(28)),
            new DefaultTextStyle(Theme.Of(context).TextTheme.BodyMedium, child)))));
}
public static class DialogLib
{
    public static Task<T> ShowDialog<T>(BuildContext context, System.Func<BuildContext, Widget> builder, bool barrierDismissible = true, Color barrierColor = null)
    {
        var nav = Navigator.Of(context);
        return nav.Push(new MaterialPageRoute<T>(c => new Stack(fit: StackFit.Expand, children: new DartList<Widget>
        {
            new GestureDetector(new ColoredBox(barrierColor ?? Colors.Black54), onTap: () => { if (barrierDismissible) nav.Pop(); }),
            new Center(new GestureDetector(builder(c), onTap: () => { })),
        })) { See = true });
    }
}

// ── Botones ────────────────────────────────────────────────────────────

/// <summary>Algo que se toca y se aclara cuando el ratón pasa encima.</summary>
sealed class Touch(System.Action onTap, System.Func<BuildContext, bool, bool, Widget> look, string tip = null) : StatefulWidget
{
    readonly System.Action _tap = onTap;
    readonly System.Func<BuildContext, bool, bool, Widget> _look = look;
    readonly string _tip = tip;
    public override State CreateState() => new S();
    sealed class S : State<Touch>
    {
        bool _over, _down;
        public override Widget Build(BuildContext context)
        {
            var w = Widget._look(context, _over, _down);
            if (Widget._tap != null) w = new MouseRegion(_ => SetState(() => _over = true), _ => SetState(() => _over = false), SystemMouseCursors.Click,
                new GestureDetector(w, _ => SetState(() => _down = true), _ => SetState(() => _down = false), () => Widget._tap?.Invoke(), () => SetState(() => _down = false)));
            return Widget._tip == null ? w : new Tooltip(w, Widget._tip);
        }
    }
}

public abstract class ButtonStyleButton(System.Action onPressed, Widget child, ButtonStyle style, Key key) : StatelessWidget(key)
{
    protected abstract (Color Back, Color Front, BorderSide Side, ButtonStyle Themed) Looks(ThemeData t);
    protected virtual EdgeInsets Pad => new(24, 10, 24, 10);
    protected virtual double MinWidth => 64;
    public override Widget Build(BuildContext context)
    {
        var t = Theme.Of(context);
        var (back, front, side, themed) = Looks(t);
        Color Pick(Color a, Color b, Color c) => a ?? b ?? c;
        back = Pick(style?.Back, themed?.Back, back);
        front = Pick(style?.Front, themed?.Front, front);
        side = style?.Side ?? themed?.Side ?? side;
        var corner = (style?.Shape ?? themed?.Shape)?.BorderRadius.Corner;
        var words = t.TextTheme.LabelLarge.Merge(style?.Words ?? themed?.Words);
        if (onPressed == null)
        {
            if (back is not null) back = t.ColorScheme.OnSurface.WithValues(alpha: .12);
            front = t.ColorScheme.OnSurface.WithValues(alpha: .38);
            if (side != null) side = new BorderSide(side.Color.WithValues(alpha: .2), side.Width);
        }
        return new Touch(onPressed, (c, over, down) =>
        {
            var shade = down ? .12 : over ? .08 : 0;
            var b = shade == 0 ? back : back is null ? front.WithValues(alpha: shade) : Color.Lerp(back, front.WithValues(alpha: back.A), shade);
            return new ConstrainedBox(new(MinWidth, minHeight: 40), new DecoratedBox(
                new BoxDecoration(b, side == null ? null : Border.All(side.Color, side.Width), new BorderRadiusGeometry(corner ?? 1000)),
                new Padding(Pad, new Center(new DefaultTextStyle(words.CopyWith(color: front), child), 1, 1))));
        });
    }
    protected static Widget WithIcon(Widget icon, Widget label) => icon == null ? label : new Row(mainAxisSize: MainAxisSize.Min, children: new DartList<Widget> { icon, new SizedBox(8), label });
}
public class FilledButton : ButtonStyleButton
{
    public struct CtorTonal { }
    public struct CtorTonalIcon { }
    readonly bool _tonal;
    public FilledButton(System.Action onPressed, Widget child, ButtonStyle style = null, Key key = null) : base(onPressed, child, style, key) { }
    public FilledButton(CtorTonal _, System.Action onPressed, Widget child, ButtonStyle style = null, Key key = null) : base(onPressed, child, style, key) => _tonal = true;
    public FilledButton(CtorTonalIcon _, System.Action onPressed, Widget label, Widget icon = null, ButtonStyle style = null, Key key = null) : base(onPressed, WithIcon(icon, label), style, key) => _tonal = true;
    public static FilledButton TonalIcon(System.Action onPressed, Widget label, Widget icon = null, ButtonStyle style = null, Key key = null) => new(default(CtorTonalIcon), onPressed, label, icon, style, key);
    public static ButtonStyle StyleFrom(Color backgroundColor = null, Color foregroundColor = null, TextStyle textStyle = null, OutlinedBorder shape = null, BorderSide side = null) =>
        new(backgroundColor, foregroundColor, textStyle, shape, side);
    protected override (Color, Color, BorderSide, ButtonStyle) Looks(ThemeData t) => _tonal
        ? (t.ColorScheme.SecondaryContainer, t.ColorScheme.OnSecondaryContainer, null, t.Filled?.Style)
        : (t.ColorScheme.Primary, t.ColorScheme.OnPrimary, null, t.Filled?.Style);
}
public class OutlinedButton(System.Action onPressed, Widget child, ButtonStyle style = null, Key key = null) : ButtonStyleButton(onPressed, child, style, key)
{
    public static ButtonStyle StyleFrom(Color backgroundColor = null, Color foregroundColor = null, TextStyle textStyle = null, OutlinedBorder shape = null, BorderSide side = null) =>
        new(backgroundColor, foregroundColor, textStyle, shape, side);
    protected override (Color, Color, BorderSide, ButtonStyle) Looks(ThemeData t) => (null, t.ColorScheme.Primary, new BorderSide(t.ColorScheme.Outline), t.Outlined?.Style);
}
public class TextButton(System.Action onPressed, Widget child, ButtonStyle style = null, Key key = null) : ButtonStyleButton(onPressed, child, style, key)
{
    protected override EdgeInsets Pad => new(12, 8, 12, 8);
    public static ButtonStyle StyleFrom(Color backgroundColor = null, Color foregroundColor = null, TextStyle textStyle = null, OutlinedBorder shape = null, BorderSide side = null) =>
        new(backgroundColor, foregroundColor, textStyle, shape, side);
    protected override (Color, Color, BorderSide, ButtonStyle) Looks(ThemeData t) => (null, t.ColorScheme.Primary, null, t.TextButton?.Style);
}
public class IconButton(System.Action onPressed, Widget icon, string tooltip = null, double? iconSize = null, Color color = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var c = color ?? Theme.Of(context).ColorScheme.OnSurfaceVariant;
        if (onPressed == null) c = c.WithValues(alpha: .38);
        return new Touch(onPressed, (_, over, down) => new SizedBox(40, 40, new DecoratedBox(
            new BoxDecoration(c.WithValues(alpha: down ? .12 : over ? .08 : 0), shape: BoxShape.Circle),
            new Center(new DefaultTextStyle(new TextStyle(color: c), icon is Icon i && iconSize != null ? new SizedBox(iconSize, iconSize, new FittedBox(i)) : icon)))), tooltip);
    }
}
public class InkWell(Widget child = null, System.Action onTap = null, BorderRadius borderRadius = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new Touch(onTap, (c, over, down) => new DecoratedBox(new BoxDecoration(
        Theme.Of(c).ColorScheme.OnSurface.WithValues(alpha: down ? .1 : over ? .06 : 0), borderRadius: borderRadius), child));
}

/// <summary>Una ficha que se elige (o solo se toca).</summary>
sealed class Chip(Widget label, bool selected, bool tight, System.Action tap) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        var s = Theme.Of(context).ColorScheme;
        var front = selected ? s.OnSecondaryContainer : s.OnSurfaceVariant;
        return new Touch(tap, (c, over, down) => new DecoratedBox(new BoxDecoration(
                selected ? s.SecondaryContainer : front.WithValues(alpha: down ? .12 : over ? .08 : 0),
                selected ? null : Border.All(s.OutlineVariant), new BorderRadiusGeometry(8)),
            new Padding(new EdgeInsets(16, tight ? 4 : 7, 16, tight ? 4 : 7), new DefaultTextStyle(Theme.Of(c).TextTheme.LabelLarge.CopyWith(color: front), label))));
    }
}
public class ActionChip(Widget label, System.Action onPressed = null, VisualDensity visualDensity = null, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => new Chip(label, false, visualDensity != null, onPressed); }
public class ChoiceChip(Widget label, bool selected, System.Action<bool> onSelected = null, VisualDensity visualDensity = null, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => new Chip(label, selected, visualDensity != null, onSelected == null ? null : () => onSelected(!selected)); }
public class ButtonSegment<T>(T value, Widget icon = null, Widget label = null) { public readonly T Value = value; public readonly Widget Icon = icon, Label = label; }
public class SegmentedButton<T>(DartList<ButtonSegment<T>> segments, DartSet<T> selected, System.Action<DartSet<T>> onSelectionChanged = null, bool showSelectedIcon = true, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var l = new DartList<Widget>();
        foreach (var s in segments) l.Add(new Chip(s.Label ?? s.Icon, selected.Contains(s.Value), false, onSelectionChanged == null ? null : () => onSelectionChanged(new DartSet<T> { s.Value })));
        return new Row(mainAxisSize: MainAxisSize.Min, spacing: 2, children: l);
    }
}

public class Switch(bool value, System.Action<bool> onChanged, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var t = Theme.Of(context);
        var s = new DartSet<WidgetState>();
        if (value) s.Add(WidgetState.Selected);
        if (onChanged == null) s.Add(WidgetState.Disabled);
        var thumb = t.Switch?.Thumb?.Resolve(s) ?? (value ? t.ColorScheme.OnPrimary : t.ColorScheme.Outline);
        var track = t.Switch?.Track?.Resolve(s) ?? (value ? t.ColorScheme.Primary : t.ColorScheme.SurfaceContainerHighest);
        return new Touch(onChanged == null ? null : () => onChanged(!value), (_, _, _) => new Padding(new EdgeInsets(4, 8, 4, 8), new AnimatedContainer(new DartDuration(milliseconds: 150),
            width: 52, height: 32, decoration: new BoxDecoration(track, value ? null : Border.All(t.ColorScheme.Outline, 2), new BorderRadiusGeometry(16)),
            child: new AnimatedAlign(value ? Alignment.CenterRight : Alignment.CenterLeft, new DartDuration(milliseconds: 150), new Padding(new EdgeInsets(value ? 4 : 6, 0, value ? 4 : 6, 0),
                new SizedBox(value ? 24 : 16, value ? 24 : 16, new DecoratedBox(new BoxDecoration(thumb, shape: BoxShape.Circle))))))));
    }
}
public class ListTile(Widget title = null, Widget subtitle = null, Widget trailing = null, Widget leading = null, System.Action onTap = null, bool? dense = null, EdgeInsetsGeometry contentPadding = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var t = Theme.Of(context);
        var words = new DartList<Widget>();
        if (title != null) words.Add(new DefaultTextStyle(dense == true ? t.TextTheme.BodyMedium.CopyWith(fontSize: 13) : t.TextTheme.BodyLarge, title));
        if (subtitle != null) words.Add(new DefaultTextStyle(dense == true ? t.TextTheme.BodySmall : t.TextTheme.BodyMedium.CopyWith(color: t.ColorScheme.OnSurfaceVariant), subtitle));
        var row = new DartList<Widget>();
        if (leading != null) { row.Add(leading); row.Add(new SizedBox(16)); }
        row.Add(new Expanded(new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: words)));
        if (trailing != null) { row.Add(new SizedBox(16)); row.Add(trailing); }
        return new InkWell(new ConstrainedBox(new(minHeight: dense == true ? 48 : 56), new Padding(contentPadding ?? new EdgeInsets(16, 8, 24, 8), new Row(children: row))), onTap);
    }
}
public class SwitchListTile(bool value, System.Action<bool> onChanged, Widget title = null, Widget subtitle = null, bool? dense = null, EdgeInsetsGeometry contentPadding = null, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => new ListTile(title, subtitle, new Switch(value, onChanged), null, onChanged == null ? null : () => onChanged(!value), dense, contentPadding); }

public class Slider(double value, System.Action<double> onChanged, double min = 0, double max = 1, long? divisions = null, string label = null, System.Action<double> onChangeEnd = null, Key key = null) : StatefulWidget(key)
{
    readonly double _v = value, _min = min, _max = max;
    readonly long? _div = divisions;
    readonly System.Action<double> _on = onChanged, _end = onChangeEnd;
    public override State CreateState() => new S();
    sealed class S : State<Slider>
    {
        double _last;
        double At(double x)
        {
            var w = Context.Size.Width - 48;
            var t = System.Math.Clamp((x - 24) / w, 0, 1);
            if (Widget._div is { } d) t = System.Math.Round(t * d, System.MidpointRounding.AwayFromZero) / d;
            return Widget._min + t * (Widget._max - Widget._min);
        }
        void Go(PointerEvent e)
        {
            if (!Mounted) return;
            var v = At(Owner.Render.GlobalToLocal(e.Position).Dx);
            if (v != Widget._v) Widget._on?.Invoke(v);
            _last = v;
            if (e is PointerUpEvent) Widget._end?.Invoke(_last);
        }
        public override Widget Build(BuildContext context)
        {
            var t = Theme.Of(context);
            var k = Widget._max > Widget._min ? (Widget._v - Widget._min) / (Widget._max - Widget._min) : 0;
            Color a = t.Slider?.Active ?? t.ColorScheme.Primary, b = t.Slider?.Inactive ?? t.ColorScheme.SurfaceContainerHighest, c = t.Slider?.Thumb ?? a;
            if (Widget._on == null) a = c = t.ColorScheme.OnSurface.WithValues(alpha: .38);
            return new MouseRegion(cursor: SystemMouseCursors.Click, child: new Listener(e => { if (Widget._on == null) return; Mouse.TapOwner = this; Mouse.Drag = Go; Go(e); },
                child: new SizedBox(height: 48, child: new CustomPaint(new P(System.Math.Clamp(k, 0, 1), a, b, c), child: new SizedBox(double.PositiveInfinity)))));
        }
    }
    sealed class P(double k, Color a, Color b, Color c) : CustomPainter
    {
        public override void Paint(Canvas v, Size s)
        {
            double y = s.Height / 2, x = 24 + (s.Width - 48) * k;
            v.DrawRRect(new RRect(new Rect(24, y - 2, s.Width - 24, y + 2), 2), new Paint { Color = b });
            v.DrawRRect(new RRect(new Rect(24, y - 3, x, y + 3), 3), new Paint { Color = a });
            v.DrawCircle(new(x, y), 10, new Paint { Color = c });
        }
        public override bool ShouldRepaint(CustomPainter o) => true;
    }
}

public class LinearProgressIndicator(double? value = null, Color backgroundColor = null, Animation<Color> valueColor = null, double? minHeight = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var t = Theme.Of(context);
        Color front = valueColor?.Value ?? t.Progress?.Color ?? t.ColorScheme.Primary, back = backgroundColor ?? t.ColorScheme.SecondaryContainer;
        return new Spin(value != null, now => new CustomPaint(new P(value, now, front, back), size: new Size(double.PositiveInfinity, minHeight ?? 4)));
    }
    sealed class P(double? k, double now, Color a, Color b) : CustomPainter
    {
        public override void Paint(Canvas c, Size s)
        {
            c.DrawRect(new Rect(0, 0, s.Width, s.Height), new Paint { Color = b });
            double x0 = k == null ? System.Math.Max(0, now * 1.4 - .4) : 0, x1 = k ?? System.Math.Min(1, now * 1.4);
            c.DrawRect(new Rect(x0 * s.Width, 0, System.Math.Clamp(x1, 0, 1) * s.Width, s.Height), new Paint { Color = a });
        }
        public override bool ShouldRepaint(CustomPainter o) => true;
    }
}
public class CircularProgressIndicator(double? strokeWidth = null, Color color = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var a = color ?? Theme.Of(context).Progress?.Color ?? Theme.Of(context).ColorScheme.Primary;
        return new Spin(false, now => new CustomPaint(new P(now, strokeWidth ?? 4, a), size: new Size(36, 36)));
    }
    sealed class P(double now, double w, Color a) : CustomPainter
    {
        public override void Paint(Canvas c, Size s) => c.DrawArc(new Rect(0, 0, s.Width, s.Height).Inflate(-w / 2), now * 2 * System.Math.PI * 2,
            System.Math.PI * (.3 + 1.1 * System.Math.Abs(System.Math.Sin(now * System.Math.PI))), false, new Paint { Color = a, Style = PaintingStyle.Stroke, StrokeWidth = w });
        public override bool ShouldRepaint(CustomPainter o) => true;
    }
}
/// <summary>Da vueltas de 0 a 1 mientras se ve.</summary>
sealed class Spin(bool still, System.Func<double, Widget> look) : StatefulWidget
{
    readonly bool _still = still;
    readonly System.Func<double, Widget> _look = look;
    public override State CreateState() => new S();
    sealed class S : TickerState<Spin>
    {
        AnimationController _c;
        public override void InitState() { _c = new(this, duration: new DartDuration(milliseconds: 1800)); _c.AddListener(() => { if (Mounted) Owner.MarkNeedsBuild(); }); Go(); }
        public override void DidUpdateWidget(Spin old) => Go();
        void Go() { if (Widget._still) _c.Stop(); else if (!_c.IsAnimating) _c.Repeat(); }
        public override Widget Build(BuildContext context) => Widget._look(_c.Value);
    }
}

public class Tooltip(Widget child = null, string message = null, DartDuration waitDuration = null, Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child;
    readonly string _text = message;
    readonly DartDuration _wait = waitDuration ?? DartDuration.Zero;
    public override State CreateState() => new S();
    sealed class S : TickerState<Tooltip>
    {
        OverlayEntry _shown;
        Ticker _clock;
        public override void InitState() => _clock = CreateTicker(t => { if (t.InMicroseconds < Widget._wait.InMicroseconds) return; _clock.Stop(); Show(); });
        void Show()
        {
            if (_shown != null || !Mounted || string.IsNullOrEmpty(Widget._text)) return;
            var at = Owner.Render.LocalToGlobal(new(Context.Size.Width / 2, Context.Size.Height + 6));
            _shown = new OverlayEntry(c => new Positioned(new IgnorePointer(child: new Center(new Container(
                padding: new EdgeInsets(8, 4, 8, 4), decoration: new BoxDecoration(new Color(0xE6E6E6E6), borderRadius: new BorderRadiusGeometry(4)),
                child: new Text(Widget._text, new TextStyle(color: Colors.Black, fontSize: 12))), 1, 1)), left: at.Dx - 200, top: at.Dy, width: 400));
            Overlay.Main?.Insert(_shown);
        }
        void Hide() { _clock.Stop(); _shown?.Remove(); _shown = null; }
        public override void Dispose() { Hide(); base.Dispose(); }
        public override Widget Build(BuildContext context) => new MouseRegion(_ => _clock.Start(), _ => Hide(), child: Widget._child);
    }
}

// ── Escribir ───────────────────────────────────────────────────────────

public class TextEditingValue(string text) { public readonly string Text = text; }
public class TextEditingController(string text = null) : ValueNotifier<TextEditingValue>(new TextEditingValue(text ?? ""))
{
    internal int Caret = (text ?? "").Length;
    public string Text { get => Value.Text; set { Caret = value.Length; Value = new TextEditingValue(value); } }
    internal void Put(string s, int caret) { Caret = caret; Value = new TextEditingValue(s); }
    public void Clear() => Text = "";
}
public sealed class TextCapitalization(string n, long i) : DartEnum(n, i)
{ public static readonly TextCapitalization None = new("none", 0), Characters = new("characters", 3); }
public class TextInputType { public static readonly TextInputType Number = new(), Text = new(); }
public abstract class TextInputFormatter { internal abstract string Pass(string s); }
public sealed class FilteringTextInputFormatter(System.Func<char, bool> keep) : TextInputFormatter
{
    public static readonly TextInputFormatter DigitsOnly = new FilteringTextInputFormatter(char.IsDigit);
    internal override string Pass(string s) => string.Concat(System.Linq.Enumerable.Where(s, keep));
}
public class InputDecoration(
    string labelText = null, string hintText = null, TextStyle hintStyle = null, string counterText = null, Widget prefixIcon = null, Widget suffixIcon = null,
    bool? isDense = null, EdgeInsetsGeometry contentPadding = null)
{
    public readonly string Label = labelText, Hint = hintText;
    public readonly TextStyle HintStyle = hintStyle;
    public readonly Widget Prefix = prefixIcon, Suffix = suffixIcon;
    public readonly EdgeInsetsGeometry Pad = contentPadding ?? (isDense == true ? new EdgeInsets(12, 12, 12, 12) : new EdgeInsets(12, 16, 12, 16));
}

/// <summary>La marca de que se está escribiendo (`typing_guard.dart`).</summary>
public class EditableText(Widget child) : JustChild(child, null);

public class TextField(
    TextEditingController controller = null, FocusNode focusNode = null, InputDecoration decoration = null, TextInputType keyboardType = null,
    TextCapitalization textCapitalization = null, TextStyle style = null, long? maxLength = null, System.Action<string> onChanged = null,
    System.Action<string> onSubmitted = null, DartList<TextInputFormatter> inputFormatters = null, bool? enabled = null, bool autofocus = false, Key key = null) : StatefulWidget(key)
{
    readonly TextEditingController _c = controller;
    readonly FocusNode _f = focusNode;
    readonly InputDecoration _d = decoration ?? new();
    readonly bool _upper = textCapitalization == TextCapitalization.Characters, _on = enabled ?? true, _auto = autofocus;
    readonly TextStyle _style = style;
    readonly long? _max = maxLength;
    readonly System.Action<string> _changed = onChanged, _done = onSubmitted;
    readonly DartList<TextInputFormatter> _filters = inputFormatters;
    public override State CreateState() => new S();
    static readonly HashSet<S> Typing = [];
    /// <summary>Si se está escribiendo en algún cuadro.</summary>
    public static bool AnyWriting { get { foreach (var s in Typing) if (s.Writing) return true; return false; } }
    sealed class S : TickerState<TextField>
    {
        TextEditingController _own;
        FocusNode _node;
        bool _all;
        Ticker _blink;
        bool _lit = true;
        TextEditingController C => Widget._c ?? (_own ??= new());
        FocusNode F => Widget._f ?? (_node ??= new());
        void Again() { if (Mounted) Owner.MarkNeedsBuild(); }
        public override void InitState()
        {
            C.AddListener(Again);
            F.AddListener(Focused);
            Typing.Add(this);
            _blink = CreateTicker(t => { var l = t.InMilliseconds / 500 % 2 == 0; if (l != _lit) { _lit = l; Again(); } });
            if (Widget._auto) F.RequestFocus();
        }
        void Focused() { if (F.HasFocus) _blink.Start(); else _blink.Stop(); _all = false; Again(); }
        public override void Dispose() { Typing.Remove(this); C.RemoveListener(Again); F.RemoveListener(Focused); base.Dispose(); }
        internal bool Writing => F.HasFocus;

        void Type(string add)
        {
            var (s, at) = _all ? ("", 0) : (C.Text, System.Math.Min(C.Caret, C.Text.Length));
            _all = false;
            if (Widget._upper) add = add.ToUpperInvariant();
            if (Widget._filters != null) foreach (var f in Widget._filters) add = f.Pass(add);
            if (Widget._max is { } m && s.Length + add.Length > m) add = add[..(int)System.Math.Max(0, m - s.Length)];
            C.Put(s[..at] + add + s[at..], at + add.Length);
            Widget._changed?.Invoke(C.Text);
        }
        void Cut(int from, int to)
        {
            if (_all) (from, to) = (0, C.Text.Length);
            _all = false;
            if (from < 0 || to > C.Text.Length || from == to) return;
            C.Put(C.Text[..from] + C.Text[to..], from);
            Widget._changed?.Invoke(C.Text);
        }
        void Caret(int to) { _all = false; C.Caret = System.Math.Clamp(to, 0, C.Text.Length); Again(); }

        KeyEventResult Key(FocusNode n, KeyEvent e)
        {
            if (e is KeyUpEvent) return KeyEventResult.Ignored;
            var k = e.LogicalKey;
            if (k.Equals(LogicalKeyboardKey.Escape) || k.Equals(LogicalKeyboardKey.Tab)) { F.Unfocus(); return KeyEventResult.Ignored; }
            if (HardwareKeyboard.Instance.IsControlPressed && !HardwareKeyboard.Instance.IsAltPressed)
            {
                if (k.Equals(LogicalKeyboardKey.KeyA)) { _all = C.Text.Length > 0; Again(); }
                else if (k.Equals(LogicalKeyboardKey.KeyC) || k.Equals(LogicalKeyboardKey.KeyX)) { Clipboard.Put(C.Text); if (k.Equals(LogicalKeyboardKey.KeyX)) Cut(0, C.Text.Length); }
                else if (k.Equals(LogicalKeyboardKey.KeyV)) Type(Clipboard.Take().Replace("\n", " ").Replace("\r", ""));
                return KeyEventResult.Handled;
            }
            if (k.Equals(LogicalKeyboardKey.Enter) || k.Equals(LogicalKeyboardKey.NumpadEnter)) { F.Unfocus(); Widget._done?.Invoke(C.Text); }
            else if (k.Equals(LogicalKeyboardKey.Backspace)) Cut(C.Caret - 1, C.Caret);
            else if (k.Equals(LogicalKeyboardKey.Delete)) Cut(C.Caret, C.Caret + 1);
            else if (k.Equals(LogicalKeyboardKey.ArrowLeft)) Caret(C.Caret - 1);
            else if (k.Equals(LogicalKeyboardKey.ArrowRight)) Caret(C.Caret + 1);
            else if (k.Equals(LogicalKeyboardKey.Home)) Caret(0);
            else if (k.Equals(LogicalKeyboardKey.End)) Caret(C.Text.Length);
            else if (!string.IsNullOrEmpty(e.Character) && e.Character[0] >= ' ') Type(e.Character);
            return KeyEventResult.Handled;
        }

        public override Widget Build(BuildContext context)
        {
            var t = Theme.Of(context);
            var d = Widget._d;
            var on = F.HasFocus;
            var style = t.TextTheme.BodyLarge.Merge(Widget._style);
            if (!Widget._on) style = style.CopyWith(color: style.Color.WithValues(alpha: .38));
            var empty = C.Text.Length == 0;
            var border = on ? t.Input?.Focused : t.Input?.Enabled;
            var words = new CustomPaint(foregroundPainter: new Mark(C.Text, C.Caret, _all, on && _lit, style, t.ColorScheme.Primary),
                child: new Text(empty && !on ? d.Hint ?? d.Label ?? " " : empty ? d.Hint ?? " " : C.Text,
                    empty ? style.CopyWith(color: t.ColorScheme.OnSurfaceVariant.WithValues(alpha: .7)).Merge(d.HintStyle) : style, maxLines: 1, softWrap: false));
            var row = new DartList<Widget>();
            if (d.Prefix != null) { row.Add(d.Prefix); row.Add(new SizedBox(8)); }
            var body = new DartList<Widget>();
            if (d.Label != null && (on || !empty)) body.Add(new Text(d.Label, t.TextTheme.BodySmall.Merge(t.Input?.LabelStyle)));
            body.Add(words);
            row.Add(new Expanded(new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: body)));
            if (d.Suffix != null) row.Add(d.Suffix);
            Widget w = new DecoratedBox(new BoxDecoration(t.Input?.Filled == true ? t.Input.FillColor : null,
                border != null ? Border.All(border.Side.Color, border.Side.Width) : new Border(bottom: new BorderSide(on ? t.ColorScheme.Primary : t.ColorScheme.OnSurfaceVariant, on ? 2 : 1)),
                border?.Radius), new Padding(d.Pad, new Row(children: row)));
            if (!Widget._on) return w;
            return new TextFocus(new EditableText(new MouseRegion(cursor: SystemMouseCursors.Text, child: new Listener(e =>
            {
                Mouse.TapOwner = this;
                F.RequestFocus();
                Caret(Nearest(e.Position, style));
            }, child: w))), F, Key);
        }

        int Nearest(Offset p, TextStyle style)
        {
            RenderText r = null;
            void Find(RenderBox b) { if (b is RenderText x) r = x; foreach (var k in b.Kids) Find(k); }
            Find(Owner.Render);
            if (r == null || C.Text.Length == 0) return 0;
            var l = PaintEngine.Active.Layout([(C.Text, style)], double.PositiveInfinity, 1, TextAlign.Start, false);
            var x = r.GlobalToLocal(p).Dx;
            var best = 0;
            for (var i = 1; i <= C.Text.Length; i++) if (System.Math.Abs(l.XOf(i) - x) < System.Math.Abs(l.XOf(best) - x)) best = i;
            return best;
        }
    }
    sealed class Mark(string s, int caret, bool all, bool lit, TextStyle style, Color color) : CustomPainter
    {
        public override void Paint(Canvas c, Size size)
        {
            var l = s.Length == 0 ? null : PaintEngine.Active.Layout([(s, style)], double.PositiveInfinity, 1, TextAlign.Start, false);
            if (all && l != null) c.DrawRect(new Rect(0, 0, l.Width, size.Height), new Paint { Color = color.WithValues(alpha: .35) });
            else if (lit)
            {
                var x = l?.XOf(System.Math.Min(caret, s.Length)) ?? 0;
                c.DrawRect(new Rect(x, 1, x + 1.6, size.Height - 1), new Paint { Color = color });
            }
        }
        public override bool ShouldRepaint(CustomPainter o) => true;
    }
}
public class SelectableText(string data, TextStyle style = null, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => new Text(data, style); }

// ── Listas que se deslizan ─────────────────────────────────────────────

public class ScrollMetrics { public double Pixels, MinScrollExtent, MaxScrollExtent; }
public abstract class Notification(ScrollMetrics m) { public readonly ScrollMetrics Metrics = m; }
public class ScrollNotification(ScrollMetrics m) : Notification(m);
public class ScrollMetricsNotification(ScrollMetrics m) : Notification(m);
interface IHears { bool Hear(Notification n); }
public class NotificationListener<T>(Widget child, System.Func<T, bool> onNotification = null, Key key = null) : JustChild(child, key), IHears where T : Notification
{ public bool Hear(Notification n) => n is T t && (onNotification?.Invoke(t) ?? false); }

public class ScrollBehavior { public ScrollBehavior CopyWith(bool? scrollbars = null, bool? overscroll = null, DartSet<PointerDeviceKind> dragDevices = null) => this; }
public class ScrollConfiguration(ScrollBehavior behavior, Widget child, Key key = null) : JustChild(child, key)
{ public static ScrollBehavior Of(BuildContext context) => new(); }

public class ScrollController(double initialScrollOffset = 0) : ChangeNotifier
{
    internal double Offset_ = initialScrollOffset;
    internal readonly ScrollMetrics M = new();
}
public class RawScrollbar(
    Widget child, ScrollController controller = null, bool? thumbVisibility = null, bool? trackVisibility = null, bool? interactive = null,
    Radius radius = null, double? thickness = null, Color thumbColor = null, Color trackColor = null, Color trackBorderColor = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new Stack(children: new DartList<Widget>
    {
        child,
        new Positioned(new Bar(controller, thickness ?? 6, radius?.X ?? 0, thumbColor ?? new Color(0x66BCBCBC), trackColor, trackBorderColor), right: 0, top: 0, bottom: 0, width: thickness ?? 6),
    });
    sealed class Bar(ScrollController c, double w, double r, Color thumb, Color track, Color edge) : StatelessWidget
    {
        public override Widget Build(BuildContext context) => new Listener(e =>
        {
            Mouse.TapOwner = c;
            double from = e.Position.Dy, was = c.M.Pixels, room = context.Size.Height;
            Mouse.Drag = m =>
            {
                c.Offset_ = System.Math.Clamp(was + (m.Position.Dy - from) / System.Math.Max(1, room - Thumb(room)) * c.M.MaxScrollExtent, 0, c.M.MaxScrollExtent);
                c.NotifyListeners();
            };
        }, child: new CustomPaint(new P(this, c, r, thumb, track, edge), size: new Size(w, double.PositiveInfinity)));
        internal double Thumb(double h) => System.Math.Max(18, h * h / (h + c.M.MaxScrollExtent));
    }
    sealed class P(Bar b, ScrollController c, double r, Color thumb, Color track, Color edge) : CustomPainter(c)
    {
        public override void Paint(Canvas v, Size s)
        {
            var all = new Rect(0, 0, s.Width, s.Height);
            if (track is not null) v.DrawRRect(new RRect(all, r), new Paint { Color = track });
            if (edge is not null) v.DrawRRect(new RRect(all.Inflate(-.5), r), new Paint { Color = edge, Style = PaintingStyle.Stroke, StrokeWidth = 1 });
            if (c.M.MaxScrollExtent <= 0) return;
            double h = b.Thumb(s.Height), y = (s.Height - h) * c.M.Pixels / c.M.MaxScrollExtent;
            v.DrawRRect(new RRect(new Rect(0, y, s.Width, y + h), r), new Paint { Color = thumb });
        }
        public override bool ShouldRepaint(CustomPainter o) => true;
    }
}

public class SingleChildScrollView(Widget child = null, EdgeInsetsGeometry padding = null, ScrollController controller = null, Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child;
    readonly EdgeInsetsGeometry _pad = padding;
    readonly ScrollController _c = controller;
    public override State CreateState() => new S();
    internal sealed class S : State<SingleChildScrollView>
    {
        ScrollController _own;
        public ScrollController C => Widget._c ?? (_own ??= new());
        public void Tell(Notification n) { for (var e = Owner.Parent; e != null; e = e.Parent) if (e.Widget is IHears h && h.Hear(n)) return; }
        public override Widget Build(BuildContext context) => new View(this, C, Widget._pad == null ? Widget._child : new Padding(Widget._pad, Widget._child));
    }
    sealed class View(S s, ScrollController c, Widget child) : SingleChildWidget(child)
    {
        public override RenderBox CreateRender(BuildContext context) { var r = new R { Of = s, C = c }; c.AddListener(r.Moved); return r; }
    }
    sealed class R : RenderBox
    {
        public S Of;
        public ScrollController C;
        public override bool OwnLayer => true;
        double Max => System.Math.Max(0, (Kid?.Size.Height ?? 0) - Size.Height);
        public void Moved() { if (!Attached) return; Place_(); MarkNeedsPaint(); }
        void Place_()
        {
            C.Offset_ = System.Math.Clamp(C.Offset_, 0, Max);
            (C.M.Pixels, C.M.MaxScrollExtent) = (C.Offset_, Max);
            if (Kid != null) Kid.At = new(0, -C.Offset_);
        }
        protected override void PerformLayout()
        {
            Kid?.Layout(new(Given.MinWidth, Given.MaxWidth));
            Size = Given.Constrain(Kid?.Size ?? Size.Zero);
            var was = C.M.MaxScrollExtent;
            Place_();
            if (was != Max) SchedulerBinding.Instance.AddPostFrameCallback(_ => { if (Of.Mounted) { C.NotifyListeners(); Of.Tell(new ScrollMetricsNotification(C.M)); } });
        }
        public override void Paint(Canvas c)
        {
            // Si todo cabe no se recorta: las sombras y bordes pueden salirse un poco.
            if (Max <= 0) { PaintKids(c); return; }
            c.Save();
            c.ClipRect(new Rect(0, 0, Size.Width, Size.Height));
            PaintKids(c);
            c.Restore();
        }
        protected override bool HitSelf(Offset p) => true;
        public override void Pointer(PointerEvent e)
        {
            if (e is not PointerScrollEvent s || Mouse.ScrollTaken || Max <= 0) return;
            Mouse.ScrollTaken = true;
            C.Offset_ = System.Math.Clamp(C.Offset_ + s.ScrollDelta.Dy, 0, Max);
            C.NotifyListeners();
            Of.Tell(new ScrollNotification(C.M));
        }
    }
}

public class ListView : StatelessWidget
{
    public struct CtorBuilder { }
    readonly ScrollController _c;
    readonly EdgeInsetsGeometry _pad;
    readonly System.Func<BuildContext, DartList<Widget>> _all;
    public ListView(ScrollController controller = null, bool shrinkWrap = false, EdgeInsetsGeometry padding = null, DartList<Widget> children = null, Key key = null) : base(key) =>
        (_c, _pad, _all) = (controller, padding, _ => children);
    public ListView(CtorBuilder _, System.Func<BuildContext, long, Widget> itemBuilder, long? itemCount = null, ScrollController controller = null, bool shrinkWrap = false, EdgeInsetsGeometry padding = null, Key key = null) : base(key) =>
        (_c, _pad, _all) = (controller, padding, c =>
        {
            var l = new DartList<Widget>();
            for (long i = 0; i < itemCount; i++) l.Add(itemBuilder(c, i));
            return l;
        });
    public override Widget Build(BuildContext context) => new SingleChildScrollView(new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, mainAxisSize: MainAxisSize.Min, children: _all(context)), _pad, _c);
}

public abstract class SliverGridDelegate;
public class SliverGridDelegateWithMaxCrossAxisExtent(double maxCrossAxisExtent, double mainAxisSpacing = 0, double crossAxisSpacing = 0, double childAspectRatio = 1) : SliverGridDelegate
{ public readonly double Max = maxCrossAxisExtent, Main = mainAxisSpacing, Cross = crossAxisSpacing, Aspect = childAspectRatio; }
public class GridView : StatelessWidget
{
    public struct CtorBuilder { }
    readonly System.Func<BuildContext, long, Widget> _item;
    readonly SliverGridDelegateWithMaxCrossAxisExtent _d;
    readonly long _n;
    public GridView(CtorBuilder _, SliverGridDelegate gridDelegate, System.Func<BuildContext, long, Widget> itemBuilder, long? itemCount = null, Key key = null) : base(key) =>
        (_d, _item, _n) = ((SliverGridDelegateWithMaxCrossAxisExtent)gridDelegate, itemBuilder, itemCount ?? 0);
    public override Widget Build(BuildContext context) => new LayoutBuilder((c, b) =>
    {
        var cols = System.Math.Max(1, (long)System.Math.Ceiling(b.MaxWidth / (_d.Max + _d.Cross)));
        var w = (b.MaxWidth - _d.Cross * (cols - 1)) / cols;
        var rows = new DartList<Widget>();
        for (long i = 0; i < _n; i += cols)
        {
            var row = new DartList<Widget>();
            for (var j = i; j < i + cols && j < _n; j++) row.Add(new SizedBox(w, w / _d.Aspect, _item(c, j)));
            rows.Add(new Row(spacing: _d.Cross, children: row));
        }
        return new SingleChildScrollView(new Column(spacing: _d.Main, mainAxisSize: MainAxisSize.Min, children: rows));
    });
}

// ── El mundo dentro de la interfaz ─────────────────────────────────────

/// <summary>
/// Donde se ve la escena. El mundo se dibuja detrás de toda la interfaz;
/// esta pieza avisa cuál es y le da su paso de cada cuadro.
/// </summary>
public class SceneView(
    Motor.Scene scene, System.Action<DartDuration, double> onTick = null, double? pixelRatio = null, double? maxFrameRate = null, Key key = null) : StatefulWidget(key)
{
    internal readonly Motor.Scene Scene = scene;
    internal readonly System.Action<DartDuration, double> OnTick = onTick;
    internal readonly double? Ratio = pixelRatio, Max = maxFrameRate;
    /// <summary>La que se está mostrando.</summary>
    public static Motor.Scene Shown { get; private set; }
    public static double? PixelRatio { get; private set; }
    public static double? MaxFrameRate { get; private set; }
    static State<SceneView> _now;
    static double _clock;
    /// <summary>El paso del juego, antes de dibujar.</summary>
    public static void Tick(double dt)
    {
        _clock += dt;
        _now?.Widget.OnTick?.Invoke(new DartDuration(microseconds: (long)(_clock * 1e6)), dt);
    }
    public override State CreateState() => new S();
    sealed class S : State<SceneView>
    {
        void Take() { _now = this; (Shown, PixelRatio, MaxFrameRate) = (Widget.Scene, Widget.Ratio, Widget.Max); }
        public override void InitState() => Take();
        public override void DidUpdateWidget(SceneView old) => Take();
        public override void Dispose() { if (_now == this) { _now = null; Shown = null; } }
        public override Widget Build(BuildContext context) => new CustomPaint(new Hole(), child: new SizedBox(default(SizedBox.CtorExpand)));
    }
    sealed class Hole : CustomPainter
    {
        public override void Paint(Canvas canvas, Size size) => canvas.ShowWorld();
        public override bool ShouldRepaint(CustomPainter old) => false;
    }
}
