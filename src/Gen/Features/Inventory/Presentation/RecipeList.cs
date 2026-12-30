// Traducido de features/inventory/presentation/recipe_list.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Presentation;


/// <summary>
/// El buscador de arriba de una lista de recetas (`inventario.md` §2.1):
/// filtra mientras escribes; la X o Esc lo limpian (Esc con el campo ya
/// vacío lo suelta). Mientras tiene el foco, las teclas no llegan al
/// juego (`world_page` las ignora con un campo de texto enfocado).
/// </summary>
public partial class RecipeSearchField : StatefulWidget
{
    public readonly TextEditingController Controller;
    public readonly global::Worldloom.Interfaz.FocusNode FocusNode;
    public readonly string Hint;

    public RecipeSearchField(TextEditingController controller, Key key = null, global::Worldloom.Interfaz.FocusNode focusNode = null, string hint = "Buscar receta o ingrediente…") : base(key: key)
    {
        this.Controller = controller;
        this.FocusNode = focusNode;
        this.Hint = hint;
    }

    public override State<RecipeSearchField> CreateState()
    {
        return new RecipeSearchFieldState();
    }
}

public partial class RecipeSearchFieldState : State<RecipeSearchField>
{
    public FocusNode _own;

    public FocusNode _focus
    {
        get => ((RecipeSearchField)(object)Widget).FocusNode ?? (_own ??= new FocusNode());
    }

    public override void Dispose()
    {
        if (_own is { } t1_) t1_.Dispose();
        base.Dispose();
    }

    public KeyEventResult _onKey(FocusNode node, KeyEvent e)
    {
        // Tab no saca el foco del campo: si no, lo que sigue escribiéndose
        // movería al viajero.
        if (e.LogicalKey == LogicalKeyboardKey.Tab)
        {
            return KeyEventResult.Handled;
        }
        if ((!(e is KeyDownEvent)) || (((KeyDownEvent)e).LogicalKey != LogicalKeyboardKey.Escape))
        {
            return KeyEventResult.Ignored;
        }
        if (DartString.IsNotEmpty(((RecipeSearchField)(object)Widget).Controller.Text))
        {
            ((RecipeSearchField)(object)Widget).Controller.Clear();
        }
        else
        {
            _focus.Unfocus();
        }
        return KeyEventResult.Handled;
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        // Papel y Material propios: el campo sirve en cualquier panel.
        return new UiPaperTheme(child: new MaterialSheet(type: MaterialType.Transparency, child: new Focus(onKeyEvent: _onKey, skipTraversal: true, child: new SizedBox(height: 38L * k, child: new ValueListenableBuilder<TextEditingValue>(valueListenable: ((RecipeSearchField)(object)Widget).Controller, builder: (BuildContext context2, TextEditingValue value, global::Worldloom.Interfaz.Widget _1) => new TextField(controller: ((RecipeSearchField)(object)Widget).Controller, focusNode: _focus, style: UiText.Body(k), decoration: new InputDecoration(isDense: true, hintText: ((RecipeSearchField)(object)Widget).Hint, hintStyle: UiText.Detail(k), prefixIcon: new Icon(Icons.Search, size: 18L * k, color: UiColors.InkMuted), suffixIcon: DartString.IsEmpty(value.Text) ? (IconButton)(null) : (IconButton)(new IconButton(tooltip: "Limpiar (Esc)", iconSize: 18L * k, color: UiColors.InkMuted, onPressed: ((RecipeSearchField)(object)Widget).Controller.Clear, icon: new Icon(Icons.Close))), contentPadding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Sm * k, vertical: UiSpace.Xs * k))))))));
    }
}

/// <summary>
/// Una lista que se nota que sigue (`inventario.md` §2.1): barra de
/// desplazamiento siempre a la vista, un fundido arriba o abajo cuando hay
/// más, y se mueve con la rueda, arrastrando la lista o la barra.
/// </summary>
public partial class HintedScrollList : StatefulWidget
{
    public readonly long ItemCount;
    public readonly System.Func<BuildContext, long, Widget> ItemBuilder;
    /// <summary>Lo que se ve sin nada (p. ej. «Nada coincide»).</summary>
    public readonly Widget Empty;

    public HintedScrollList(long itemCount, System.Func<BuildContext, long, Widget> itemBuilder, Key key = null, Widget empty = null) : base(key: key)
    {
        this.ItemCount = itemCount;
        this.ItemBuilder = itemBuilder;
        this.Empty = empty;
    }

    public override State<HintedScrollList> CreateState()
    {
        return new HintedScrollListState();
    }
}

public partial class HintedScrollListState : State<HintedScrollList>
{
    public readonly ScrollController _scroll = new ScrollController();
    public bool _above = false;
    public bool _below = false;

    public override void Dispose()
    {
        _scroll.Dispose();
        base.Dispose();
    }

    public bool _onMetrics(ScrollMetrics m)
    {
        bool above = m.Pixels > m.MinScrollExtent + 1L;
        bool below = m.Pixels < m.MaxScrollExtent - 1L;
        if ((above != _above) || (below != _below))
        {
            // Durante el layout no se puede reconstruir: al cuadro siguiente.
            WidgetsBinding.Instance.AddPostFrameCallback((DartDuration _1) =>
            {
                if (Mounted)
                {
                    SetState(() =>
                    {
                        _above = above;
                        _below = below;
                    });
                }
            });
        }
        return false;
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        if ((((HintedScrollList)(object)Widget).ItemCount == 0) && (((HintedScrollList)(object)Widget).Empty is not null))
        {
            return ((HintedScrollList)(object)Widget).Empty;
        }
        double fade = 22L * k;
        global::Worldloom.Interfaz.Widget edge(bool top, bool on)
        {
            return new Positioned(left: 0.0, right: 12L * k, top: top ? (double?)(0.0) : (double?)(null), bottom: top ? (double?)(null) : (double?)(0.0), height: fade, child: new IgnorePointer(child: new AnimatedOpacity(opacity: on ? 1.0 : 0.0, duration: UiMotion.Quick, child: new DecoratedBox(decoration: new BoxDecoration(gradient: new LinearGradient(begin: top ? Alignment.TopCenter : Alignment.BottomCenter, end: top ? Alignment.BottomCenter : Alignment.TopCenter, colors: DartList<Color>.Of(new Color[] { UiColors.PaperSolid, UiColors.PaperSolid.WithValues(alpha: 0.0) })))))));
        }
        return new NotificationListener<ScrollMetricsNotification>(onNotification: (ScrollMetricsNotification n) => _onMetrics(n.Metrics), child: new NotificationListener<ScrollNotification>(onNotification: (ScrollNotification n) => _onMetrics(n.Metrics), child: new ScrollConfiguration(behavior: ScrollConfiguration.Of(context).CopyWith(scrollbars: false, dragDevices: DartSet<PointerDeviceKind>.Of(new PointerDeviceKind[] { PointerDeviceKind.Mouse, PointerDeviceKind.Touch, PointerDeviceKind.Trackpad, PointerDeviceKind.Stylus })), child: new RawScrollbar(controller: _scroll, thumbVisibility: true, trackVisibility: true, interactive: true, thickness: 8L * k, radius: new Radius(default(Radius.CtorCircular), 4L * k), thumbColor: UiColors.InkSoft, trackColor: UiColors.PaperDeep, trackBorderColor: UiColors.InkFaint, child: new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new ListView(default(ListView.CtorBuilder), controller: _scroll, padding: new EdgeInsets(default(EdgeInsets.CtorOnly), right: 14L * k), itemCount: ((HintedScrollList)(object)Widget).ItemCount, itemBuilder: ((HintedScrollList)(object)Widget).ItemBuilder),
            edge(top: true, on: _above),
            edge(top: false, on: _below),
        }))))));
    }
}
