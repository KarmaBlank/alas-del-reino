#nullable disable
namespace Worldloom.Features.Building.Data;

public static partial class ObraLaps
{
    /// <summary>Lo mismo para lo que no devuelve nada.</summary>
    public static void Time(string name, System.Action fn) => Time(name, () => { fn(); return 0; });
}
