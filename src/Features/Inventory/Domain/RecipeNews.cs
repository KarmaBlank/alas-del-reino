#nullable disable
namespace Worldloom.Features.Inventory.Domain;

/// <summary>
/// Las recetas que acabas de aprender, todas en un solo aviso chico (`ui.md` §12.7).
/// Espera a que dejes de aprender y no vuelve a salir hasta pasado un rato.
/// </summary>
public sealed class RecipeNews
{
    public const double Wait = 1.0, Shown = 3.5, Gap = 20.0, Fade = 0.35;
    public const int MaxIcons = 4;

    readonly List<string> _next = new();
    double _last = -1e9, _from = -1e9;

    /// <summary>Lo que se ve ahora.</summary>
    public IReadOnlyList<string> Now { get; private set; } = System.Array.Empty<string>();
    public int Waiting => _next.Count;

    public void Learn(string item, double now)
    {
        if (!_next.Contains(item)) _next.Add(item);
        _last = now;
    }

    /// <summary>Avanza; true si cambió lo que se ve.</summary>
    public bool Step(double now)
    {
        if (Now.Count > 0)
        {
            if (now - _from >= Shown) Now = System.Array.Empty<string>();
            return true;
        }
        if (_next.Count == 0 || now - _last < Wait || now - _from < Gap) return false;
        Now = _next.ToArray();
        _next.Clear();
        _from = now;
        return true;
    }

    public double Alpha(double now)
    {
        if (Now.Count == 0) return 0;
        double t = now - _from, a = System.Math.Clamp(System.Math.Min(t, Shown - t) / Fade, 0, 1);
        return a * a * (3 - 2 * a);
    }

    public string Title => Now.Count == 1 ? "Receta nueva" : $"{Now.Count} recetas nuevas";
}
