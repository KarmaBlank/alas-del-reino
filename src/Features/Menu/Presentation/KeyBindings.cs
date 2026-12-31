#nullable disable
namespace Worldloom.Features.Menu.Presentation;

/// <summary>Esc › Opciones › Controles › «Cambiar teclas» (`ui.md` §13.10).</summary>
public sealed class KeyBindings(Key key = null) : StatefulWidget(key)
{
    /// <summary>Se recuerda mientras el juego esté abierto.</summary>
    public static bool Open;
    public override State CreateState() => new S();

    sealed class S : State<KeyBindings>
    {
        LogicalKeyboardKey _asked;
        string _note;

        public override void Dispose() { if (_asked is not null) KeyMap.Waiting = null; base.Dispose(); }

        void Ask(LogicalKeyboardKey action)
        {
            SetState(() => { _asked = action; _note = null; });
            KeyMap.Waiting = pressed =>
            {
                KeyMap.Waiting = null;
                SetState(() =>
                {
                    _asked = null;
                    if (pressed == LogicalKeyboardKey.Escape) return;
                    var had = KeyMap.To(pressed);
                    var other = System.Array.Find(KeyMap.Actions, a => a.Key == had).What;
                    if (!KeyMap.Bind(action, pressed)) _note = "Esa tecla no se puede usar.";
                    else if (other is not null && had != action) _note = $"«{other}» quedó en {KeyMap.Name(KeyMap.KeyOf(had))}.";
                });
            };
        }

        public override Widget Build(BuildContext context)
        {
            var k = UiScale.Of(context);
            var rows = new DartList<Widget>
            {
                new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Md * k, bottom: UiSpace.Xs * k), child: new UiChip(label: Open ? "Cambiar teclas ▴" : "Cambiar teclas ▾", selected: Open, onTap: () => SetState(() => Open = !Open))),
            };
            if (Open)
            {
                rows.Add(new Text(_asked is not null ? "Aprieta la tecla nueva · Esc: dejarla como está" : _note ?? "Clic en una y aprieta la nueva. Si ya la usa otra acción, se cambian entre ellas.", style: UiText.Detail(k)));
                rows.Add(new SizedBox(height: UiSpace.Xs * k));
                var cells = new DartList<Widget>();
                foreach (var (key, what) in KeyMap.Actions)
                {
                    bool now = _asked == key;
                    cells.Add(new GestureDetector(onTap: () => Ask(key), child: new MouseRegion(cursor: SystemMouseCursors.Click, child: new SizedBox(width: 320 * k, child: new Row(children: DartList<Widget>.Of(new Widget[]
                    {
                        new SizedBox(width: 84 * k, child: new Align(alignment: Alignment.CenterLeft, child: new UiKey(now ? "…" : KeyMap.Name(KeyMap.KeyOf(key)), raw: true))),
                        new Expanded(child: new Text(what, style: now ? UiText.Body(k, color: UiColors.GoldInk) : UiText.Body(k))),
                    }))))));
                }
                rows.Add(new Wrap(spacing: UiSpace.Md * k, runSpacing: UiSpace.Xs * k, children: cells));
                if (KeyMap.Changed) rows.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Sm * k), child: new UiButton(label: "Volver a las teclas de siempre", onTap: () => SetState(() => { KeyMap.Reset(); _note = null; }))));
            }
            return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: rows);
        }
    }
}
