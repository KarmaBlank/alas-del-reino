#nullable disable
namespace Worldloom.Dibujo;

using Godot;

/// <summary>
/// Las imágenes que ya se mandaron a la placa. Las sube el hilo que dibuja,
/// unos cuadros después: soltarlas al momento chocaba con él
/// (`rendimiento.md` §10.23).
/// </summary>
static class Sueltas
{
    const int Wait = 8;
    static readonly System.Collections.Concurrent.ConcurrentQueue<(int At, Image What)> _sent = new();

    /// <summary>La imagen [i], que se suelta sola cuando ya se usó.</summary>
    public static Image Sent(Image i)
    {
        _sent.Enqueue((Engine.GetFramesDrawn(), i));
        return i;
    }

    /// <summary>Una vez por cuadro, desde el hilo del juego.</summary>
    public static void Sweep()
    {
        while (_sent.TryPeek(out var s) && Engine.GetFramesDrawn() - s.At > Wait && _sent.TryDequeue(out s)) s.What.Dispose();
    }
}
