#nullable disable
namespace Worldloom.Features.Resources.Domain;

/// <summary>
/// Lo que uno mismo soltó (`recursos.md` §6.2): el imán no lo toca hasta que
/// el viajero se aleja de ahí. Sin esto volvía a la mochila apenas caía y no
/// se podía soltar nada.
/// </summary>
public class OwnDrops
{
    /// <summary>A esta distancia del cuerpo se da por dejado: al volver, se recoge.</summary>
    public const double Away = 1.0;
    /// <summary>Cuánto se espera a que el anfitrión lo ponga en el mundo (s).</summary>
    const double Wait = 5;

    readonly List<(string Item, Vector3 At, double Until)> _asked = new();
    readonly HashSet<long> _mine = new();

    /// <summary>Se pidió soltar [item] en [at], a la hora [now].</summary>
    public void Shed(string item, Vector3 at, double now) => _asked.Add((item, at, now + Wait));

    /// <summary>
    /// Si el imán tiene que dejar quieto el suelto [id], que salió en [born] y
    /// está a [distance] del cuerpo.
    /// </summary>
    public bool Holds(long id, string item, Vector3 born, double distance, double now)
    {
        _asked.RemoveAll(a => a.Until < now);
        var i = _mine.Contains(id) ? -1 : _asked.FindIndex(a => a.Item == item && a.At.DistanceTo(born) < 0.01);
        if (i >= 0)
        {
            _asked.RemoveAt(i);
            _mine.Add(id);
        }
        if (!_mine.Contains(id)) return false;
        if (distance <= Away) return true;
        _mine.Remove(id);
        return false;
    }
}
