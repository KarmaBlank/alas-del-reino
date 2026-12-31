// Traducido de core/display/draw_distance.dart.
#nullable disable
namespace Worldloom.Core.Display;


/// <summary>
/// Distancia de dibujado (`rendimiento.md` §9.7, punto 2): una opción de
/// Esc → Gráficos que multiplica los radios de dibujo de cada tipo.
/// Más allá, solo montañas y titanes con niebla.
/// </summary>
public sealed partial class DrawDistance : DartEnum
{
    public static readonly DrawDistance Short = new("short", 0, "Corta", 0.7);
    public static readonly DrawDistance Medium = new("medium", 1, "Media", 1.0);
    public static readonly DrawDistance Long = new("long", 2, "Larga", 1.4);
    /// <summary>Para PC justas. Va al final para no correr los números ya guardados.</summary>
    public static readonly DrawDistance Shortest = new("shortest", 3, "Mínima", 0.45);

    public static readonly DartList<DrawDistance> Values = DartList<DrawDistance>.Unmodifiable(new DrawDistance[] { Short, Medium, Long, Shortest });
    /// <summary>De la más corta a la más larga, para mostrarlas.</summary>
    public static readonly DrawDistance[] Ordered = [Shortest, Short, Medium, Long];
    /// <summary>La elegida (la carga el mundo al arrancar; Media si no hay).</summary>
    public static DrawDistance Current = DrawDistance.Medium;
    public readonly string Label;
    /// <summary>Por cuánto se multiplican los radios de dibujo.</summary>
    public readonly double Factor;

    public DrawDistance(string enumName, long enumIndex, string label, double factor) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Factor = factor;
    }

    /// <summary>Atajo: el factor de la elegida.</summary>
    public static double Scale
    {
        get => Current.Factor;
    }

    public static DrawDistance Parse(string name)
    {
        return DrawDistance.Values.FirstWhere((DrawDistance d) => d.EnumName == name, orElse: () => DrawDistance.Medium);
    }
}
