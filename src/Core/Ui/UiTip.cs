#nullable disable
namespace Worldloom.Core.Ui;

/// <summary>
/// La ventanita que sale al pasar el mouse (`ui.md` §14): una sola para todos
/// los menús. Va al lado de lo que explica, hacia el centro de la pantalla, y
/// no recibe el mouse. [Pinned] la deja puesta (el foco del teclado o del mando).
/// </summary>
public class UiTip(System.Func<Widget> card, Widget child, bool pinned = false, Key key = null) : StatefulWidget(key)
{
    /// <summary>Ancho a 1080p.</summary>
    public const double Width = 270;

    readonly System.Func<Widget> _card = card;
    readonly Widget _child = child;
    readonly bool _pinned = pinned;

    public override State CreateState() => new S();

    /// <summary>
    /// Dónde va una de ancho [w] junto a una casilla en [at] de [size], en una
    /// pantalla [screen]: `Left` o `Right`, `Top` o `Bottom` (los otros, null).
    /// </summary>
    public static (double? Left, double? Right, double? Top, double? Bottom) Place(Offset at, Size size, Size screen, double gap)
    {
        bool right = at.Dx + size.Width / 2 < screen.Width / 2, down = at.Dy + size.Height / 2 < screen.Height / 2;
        return (right ? at.Dx + size.Width + gap : null, right ? null : screen.Width - at.Dx + gap,
            down ? at.Dy : null, down ? null : screen.Height - at.Dy - size.Height);
    }

    sealed class S : State<UiTip>
    {
        // Solo una a la vez: la del mouse le gana a la del foco.
        static S _on;
        OverlayEntry _shown;
        bool _hover;

        public override void InitState() => Later();
        public override void DidUpdateWidget(UiTip old) => Later();
        public override void Dispose() => Hide();

        // El tamaño y el lugar recién se saben después de acomodar.
        void Later() => WidgetsBinding.Instance.AddPostFrameCallback(_ => { if (Mounted) Put(); });

        void Put()
        {
            if (Widget._card == null || !(_hover || (Widget._pinned && _on is not { _hover: true }))) { Hide(); return; }
            if (_on != this) _on?.Hide();
            _on = this;
            if (_shown != null) { _shown.MarkNeedsBuild(); return; }
            _shown = new OverlayEntry(c =>
            {
                double k = UiScale.Of(c);
                var (left, rightSide, top, bottom) = Place(Owner.Render.LocalToGlobal(Offset.Zero), Context.Size, MediaQuery.SizeOf(c), 8 * k);
                return new Positioned(left: left, right: rightSide, top: top, bottom: bottom, width: Width * k,
                    child: new IgnorePointer(child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k),
                        decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k),
                            border: Border.All(color: UiColors.InkSoft, width: 1.4 * k), boxShadow: UiShadows.Card(k)), child: Widget._card())));
            });
            Overlay.Main?.Insert(_shown);
        }

        void Hide()
        {
            _shown?.Remove();
            _shown = null;
            if (_on == this) _on = null;
        }

        public override Widget Build(BuildContext context) =>
            new MouseRegion(_ => { _hover = true; Put(); }, _ => { _hover = false; Put(); }, child: Widget._child);
    }
}
