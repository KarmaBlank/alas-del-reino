// Traducido de features/dungeons/domain/temple_state.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Domain;


/// <summary>
/// Qué se resolvió de un templo (`mazmorras.md` §2, §4). Puro; los mismos
/// eventos en cualquier orden dan lo mismo (coop).
/// </summary>
public partial class TempleState
{
    /// <summary>Ya se había resuelto antes: todo abierto y sin guardia.</summary>
    public bool Cleared;
    public bool GuardsDown = false;
    public bool Opened = false;
    public readonly DartSet<long> Fires = new DartSet<long>();

    public TempleState(bool cleared = false)
    {
        this.Cleared = cleared;
    }

    public bool FiresLit
    {
        get => Fires.Length >= TemplePlan.Braziers.Length;
    }

    /// <summary>Prende el brasero [i]; true si recién ahora.</summary>
    public bool Light(long i)
    {
        return i >= 0 && i < TemplePlan.Braziers.Length && Fires.Add(i);
    }

    /// <summary>Si la losa del fondo de [r] ya bajó.</summary>
    public bool Open(TempleRoom r)
    {
        return Cleared || ((bool)(r switch
        {
            var c1_ when c1_ == TempleRoom.Guardia => GuardsDown,
            var c2_ when c2_ == TempleRoom.Fuego => FiresLit,
            var c3_ when c3_ == TempleRoom.Tesoro => Opened,
            _ => true,
        }));
    }
}
