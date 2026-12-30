#nullable disable
namespace Worldloom.Features.Flight.Presentation;

/// <summary>
/// El ratón mientras se juega: se lee cuánto se movió y se vuelve a poner en
/// el centro de la ventana, así nunca llega al borde.
/// </summary>
public sealed class MouseCapture
{
    public bool Captured = false;
    bool _centered;

    public bool Available => DartPlatform.IsWindows;

    public void Capture()
    {
        if (!Available) return;
        Captured = true;
        _centered = false;
    }

    public void Release()
    {
        Captured = false;
        if (Available) WinInput.Unclip();
    }

    bool Ours => Captured && Available && WinInput.OwnWindowCenter() != null;

    /// <summary>Los botones izquierdo y derecho ahora.</summary>
    public (bool Left, bool Right) Buttons() => Ours ? (WinInput.Down(0x01), WinInput.Down(0x02)) : (false, false);

    /// <summary>Alguno de los botones del costado.</summary>
    public bool SideButton => Ours && (WinInput.Down(0x05) || WinInput.Down(0x06));

    /// <summary>Lo que se movió desde la última vez, en píxeles.</summary>
    public (double, double) Take()
    {
        if (!Available || !Captured) return (0, 0);
        if (WinInput.OwnWindowCenter() is not { } c)
        {
            // Otra ventana al frente: soltar.
            Release();
            return (0, 0);
        }
        var p = WinInput.Cursor();
        WinInput.SetCursorPos(c.X, c.Y);
        if (!_centered)
        {
            _centered = true;
            return (0, 0);
        }
        return (p.X - c.X, p.Y - c.Y);
    }
}
