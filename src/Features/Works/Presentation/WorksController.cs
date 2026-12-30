#nullable disable
namespace Worldloom.Features.Works.Presentation;

public partial class WorksController
{
    /// <summary>Lo mismo para lo que no devuelve nada.</summary>
    public void _lap(string name, System.Action run) => _lap(name, () => { run(); return 0; });
}
