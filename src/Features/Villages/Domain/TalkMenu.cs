#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Villages.Domain;

/// <summary>Un cambio: lo que das, lo que recibes y cómo está hoy.</summary>
/// <param name="Market">1: lo que pide escasea; −1: abunda; 0: precio de siempre.</param>
/// <param name="Why">Por qué no se puede, o null.</param>
public sealed record TalkDeal(string Give, long GiveCount, long Have, string Get, long GetCount, long Left, int Market, string Why);

/// <summary>Una opción al hablar (`ui.md` §12.6).</summary>
/// <param name="Item">El objeto de su ícono, o null.</param>
public sealed record TalkChoice(string Label, string Detail = null, string Item = null, bool Ready = true, TalkDeal Deal = null);

/// <summary>Lo elegido al hablar con alguien: reglas sin pantalla.</summary>
public sealed class TalkMenu
{
    public const double LettersPerSecond = 60, FriendPerHeart = 20;
    public const int Hearts = 5;

    public IReadOnlyList<TalkChoice> Choices { get; private set; } = [];
    public int Selected { get; private set; }
    string _page;

    /// <summary>
    /// Pone las opciones de la página [page]. La misma página sigue en la misma opción
    /// (se puede repetir un cambio); otra empieza por la primera.
    /// </summary>
    public void Show(string page, IReadOnlyList<TalkChoice> choices)
    {
        bool same = page == _page;
        string was = same && Selected < Choices.Count ? Choices[Selected].Label : null;
        (_page, Choices) = (page, choices);
        // La primera que se pueda.
        int at = was is null ? System.Math.Max(0, FirstReady()) : System.Math.Max(0, IndexOf(was));
        // Si lo elegido ya no está, el que quedó en su lugar.
        Selected = was is not null && IndexOf(was) < 0 ? System.Math.Clamp(Selected, 0, System.Math.Max(0, choices.Count - 1)) : at;
    }

    int IndexOf(string label) { for (int i = 0; i < Choices.Count; i++) if (Choices[i].Label == label) return i; return -1; }

    /// <summary>Terminó la charla: la próxima empieza desde el principio.</summary>
    public void Forget() => _page = null;

    int FirstReady() { for (int i = 0; i < Choices.Count; i++) if (Choices[i].Ready) return i; return 0; }

    public void Move(int by) { if (Choices.Count > 0) Selected = ((Selected + by) % Choices.Count + Choices.Count) % Choices.Count; }
    public void Mark(int i) { if (i >= 0 && i < Choices.Count) Selected = i; }

    public static double Filled(long friend) => System.Math.Clamp(friend / FriendPerHeart, 0, Hearts);

    /// <summary>
    /// El punto de alguien de [tall] de alto, parado en [feet], que queda más a la altura de
    /// la mirada: se le habla mirándolo a la cara o a los pies.
    /// </summary>
    public static Vector3 Aimed(Vector3 feet, double tall, Vector3 eye, Vector3 look)
    {
        var up = feet.Normalized();
        var to = eye - feet;
        double high = to.Dot(up), down = look.Dot(up);
        to.AddScaled(up, -high);
        double flat = System.Math.Sqrt(System.Math.Max(1e-9, 1 - down * down));
        return feet + up * System.Math.Clamp(high + down / flat * to.Length, 0.15 * tall, 0.9 * tall);
    }

    /// <summary>Cuántas letras de [line] se ven a los [t] s.</summary>
    public static int Letters(string line, double t) => (int)System.Math.Clamp(t * LettersPerSecond, 0, line?.Length ?? 0);
}

/// <summary>Dónde se pone la cámara al hablar con alguien (`ui.md` §12.6).</summary>
public static class TalkCamera
{
    /// <summary>Siempre la misma lente (rad), elijas el campo de visión que elijas: una ancha deforma la cara.</summary>
    public const double Fov = 0.75;

    /// <summary>
    /// [feet] y [tall]: la persona; [me]: tus ojos; [aspect]: ancho/alto.
    /// La deja en el tercio izquierdo, de la cintura para arriba.
    /// </summary>
    public static (Vector3 Eye, Vector3 View) Frame(Vector3 feet, double tall, Vector3 me, double aspect, double side = 0.28)
    {
        var up = feet.Normalized();
        var to = me - feet;
        to.AddScaled(up, -to.Dot(up));
        if (to.Length2 < 1e-8) { to = up.Cross(Vector3.Create(0.3, 0.5, 0.8)); }
        to.Normalize();
        double half = System.Math.Tan(Fov / 2);
        // 0,75 de su alto ocupa el 62 % de la pantalla.
        double away = tall * 0.75 / (0.62 * 2 * half);
        // Un poco de lado, para que no quede de carnet. El mundo es espejado: la derecha
        // de la cámara es «hacia ella» × arriba.
        var at = to * System.Math.Cos(side) + to.Cross(up) * System.Math.Sin(side);
        var right = at.Cross(up);
        var aim = feet + up * (tall * 0.62) + right * (away * half * aspect * 0.36);
        var eye = feet + up * (tall * 0.74) + at * away;
        return (eye, (aim - eye).Normalized());
    }
}
