#nullable disable
namespace Worldloom.Features.Menu.Presentation;
using Worldloom.Features.Coop.Presentation;
using Worldloom.Features.Worlds.Presentation;
using Worldloom.Features.Update.Presentation;

/// <summary>El menú principal con aviso de cambios, para teclas y mando.</summary>
public sealed class MainMenuController : ChangeNotifier
{
    public readonly MainMenu State = new();
    public System.Action OnContinue, OnQuit;
    /// <summary>
    /// Recién abierto el juego: se ve el mundo, salen las notas del parche si hay
    /// nuevas, y al cerrarlas aparecen las opciones (`menu_principal.md` §1).
    /// </summary>
    public bool Opening;

    public void Opened() { if (Opening) Do(() => Opening = false); }

    public void Do(System.Action f) { f(); NotifyListeners(); }

    public void Choose(MainEntry e)
    {
        if (Opening) return;
        var mine = State.Choose(e); NotifyListeners();
        if (!mine) return;
        if (e == MainEntry.Continue) OnContinue?.Invoke(); else OnQuit?.Invoke();
    }

    public void Key(LogicalKeyboardKey key, PauseMenuController options)
    {
        if (Opening) return;
        if (key == LogicalKeyboardKey.Escape) Do(State.Back);
        else if (State.Screen == MainScreen.Options && (key == LogicalKeyboardKey.ArrowLeft || key == LogicalKeyboardKey.ArrowRight))
        {
            var n = OptionsTab.Values.Length; var by = key == LogicalKeyboardKey.ArrowLeft ? n - 1 : 1;
            options.PickTab(OptionsTab.Values[(options.State.Tab.Index + by) % n]);
        }
        else if (State.Screen != MainScreen.Main) return;
        else if (key == LogicalKeyboardKey.ArrowUp || key == LogicalKeyboardKey.KeyW) Do(() => State.Move(-1));
        else if (key == LogicalKeyboardKey.ArrowDown || key == LogicalKeyboardKey.KeyS) Do(() => State.Move(1));
        else if (key == LogicalKeyboardKey.Enter || key == LogicalKeyboardKey.NumpadEnter || key == LogicalKeyboardKey.Space) Choose(MainMenu.Entries[State.Selected].Entry);
    }
}

/// <summary>
/// El menú principal sobre el mundo que se pasea (`menu_principal.md` §1).
/// </summary>
public sealed class MainMenuView(MainMenuController menu, CoopController coop, PauseMenuController options, Widget optionsBody, UpdateController updates, System.Func<Task> beforeUpdate) : StatelessWidget
{
    static readonly Color Cream = new(0xFFF3E6C4L), Dark = new(0xB3101A26L), Clear = new(0x00101A26L);
    static readonly DartList<Shadow> Soft = DartList<Shadow>.Of(new[] { new Shadow(color: new Color(0xCC0E1722L), blurRadius: 14.0), new Shadow(color: new Color(0x990E1722L), blurRadius: 3.0, offset: new Offset(0.0, 1.0)) });

    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { menu, options })), builder: (c, _) =>
    {
        var k = UiScale.Of(c); var s = menu.State; var main = s.Screen == MainScreen.Main && !menu.Opening;
        return new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new DecoratedBox(decoration: new BoxDecoration(gradient: new LinearGradient(
                colors: DartList<Color>.Of(new[] { Dark, Clear }), stops: DartList<double>.Of(new[] { 0.0, 0.55 })))))),
            new Positioned(left: 96 * k, top: 0.0, bottom: 0.0, width: 520 * k, child: new IgnorePointer(ignoring: menu.Opening, child: new UiFade(visible: main, child: new Column(
                mainAxisAlignment: MainAxisAlignment.Center, crossAxisAlignment: CrossAxisAlignment.Start, children: Entries(k, s))))),
            new Positioned(default(Positioned.CtorFill), child: new AnimatedSwitcher(duration: UiMotion.Quick, child: s.Screen switch
            {
                MainScreen.Worlds => Panel("Mundos", 640, new WorldsPanel(onPlay: () => menu.OnContinue?.Invoke())),
                MainScreen.Friends => Panel("Jugar con amigos", 460, new FriendsPanel(coop: coop, onClose: () => menu.OnContinue?.Invoke())),
                MainScreen.Options => Panel("Opciones", 760, optionsBody),
                _ => new SizedBox(default(SizedBox.CtorShrink), key: new ValueKey<string>("nada")),
            })),
            new Positioned(right: 16.0, bottom: 16.0, child: new IgnorePointer(ignoring: menu.Opening, child: new UiFade(visible: !menu.Opening, child: new UpdateCorner(beforeExit: beforeUpdate, controller: updates,
                notesAfter: () => Worldloom.App.NativeLoading.Shown, onNotesDone: menu.Opened)))),
        }));
    });

    DartList<Widget> Entries(double k, MainMenu s)
    {
        var l = new DartList<Widget>();
        l.Add(new Text("Worldloom", style: new TextStyle(fontFamily: "Georgia", fontSize: 84 * k, color: Cream, shadows: Soft)));
        l.Add(new SizedBox(height: 28 * k));
        foreach (var (e, label) in MainMenu.Entries)
        {
            var on = s.Selected == (int)e;
            var children = new DartList<Widget>
            {
                new AnimatedContainer(duration: UiMotion.Quick, width: (on ? 22 : 0) * k, height: 2.5 * k, margin: new EdgeInsets(default(EdgeInsets.CtorOnly), right: (on ? 12 : 0) * k), color: UiColors.Gold),
                new Text(label, style: UiText.Title(k, color: on ? Cream : UiColors.OnWorld).CopyWith(fontSize: 30 * k, shadows: Soft)),
            };
            if (e == MainEntry.Continue)
            {
                children.Add(new SizedBox(width: 14 * k));
                children.Add(new Flexible(child: new Text(Worlds.Current.Name, maxLines: 1L, overflow: TextOverflow.Ellipsis, style: UiText.Body(k, color: UiColors.OnWorld).CopyWith(shadows: Soft))));
            }
            l.Add(new MouseRegion(cursor: SystemMouseCursors.Click, onEnter: _ => menu.Do(() => s.Mark(e)), child: new GestureDetector(behavior: HitTestBehavior.Opaque, onTap: () => menu.Choose(e),
                child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 9 * k), child: new Row(children: children)))));
        }
        return l;
    }

    Widget Panel(string title, double width, Widget child) => new UiPaperTheme(key: new ValueKey<string>(title), child:
        new UiPanel(open: true, title: title, closeHint: "Esc volver", onClose: () => menu.Do(menu.State.Back), maxWidth: width, maxHeight: 760.0, child: child));
}

/// <summary>Pregunta con dos salidas (`menu_principal.md` §6).</summary>
public sealed class AskPanel(bool open, string title, string text, string yes, string no, System.Action onYes, System.Action onNo) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        var k = UiScale.Of(context);
        return new UiPaperTheme(child: new UiPanel(open: open, title: title, closeHint: "Esc volver", onClose: onNo, maxWidth: 520.0, child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new Text(text, style: UiText.Body(k)),
            new SizedBox(height: UiSpace.Lg * k),
            new Wrap(spacing: UiSpace.Md * k, runSpacing: UiSpace.Sm * k, children: DartList<Widget>.Of(new Widget[] { new UiButton(label: no, primary: true, onTap: onNo), new UiButton(label: yes, onTap: onYes) })),
        }))));
    }
}
