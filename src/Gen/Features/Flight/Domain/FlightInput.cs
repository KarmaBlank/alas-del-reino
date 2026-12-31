// Traducido de features/flight/domain/flight_input.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Lo que el jugador pide en este cuadro, ya normalizado.
/// No sabe de teclados ni pantallas táctiles: eso lo traduce la UI.
/// </summary>
public partial class FlightInput
{
    public static readonly FlightInput None = new FlightInput();
    /// <summary>-1 izquierda … +1 derecha.</summary>
    public readonly double Turn;
    /// <summary>
    /// En el aire: -1 picar … +1 subir. En el suelo: -1 atrás … +1 adelante.
    /// Cayendo: +1 (W) es picada, -1 (S) frena abriéndose.
    /// </summary>
    public readonly double Pitch;
    /// <summary>En el suelo: saltar. En el aire (ave): aletear. Bajo el agua: brazada.</summary>
    public readonly bool Action;
    /// <summary>En el suelo: correr. En el aire: impulso (si la habilidad lo permite).</summary>
    public readonly bool Boost;
    /// <summary>
    /// En el suelo, hacia dónde caminar en el mundo (tangente, largo 0..1),
    /// ya en relación a la cámara (`mount.md` §3). Null: A/D giran y W/S
    /// avanzan como antes.
    /// </summary>
    public readonly Vector3 Walk;
    /// <summary>E: montar, desmontar o llamar al ave (cuenta al presionar).</summary>
    public readonly bool Interact;
    /// <summary>
    /// Ctrl: esquivar (`loop_criaturas.md` §14). Cuenta al presionar: la
    /// vista lo retiene hasta el siguiente paso de la física, como [interact].
    /// </summary>
    public readonly bool Dodge;
    /// <summary>
    /// C mantenida: en el agua, montado en una de agua, bucea (`mount.md`
    /// §18.4). A pie es agacharse (no llega aquí).
    /// </summary>
    public readonly bool Descend;
    /// <summary>
    /// Picada mirando: hasta qué ángulo bajo el horizonte va la nariz (rad;
    /// 0: no). Manda sobre [Pitch] (`mount.md` §23).
    /// </summary>
    public readonly double Dive;

    public FlightInput(double turn = 0.0, double pitch = 0.0, bool action = false, bool boost = false, Vector3 walk = null, bool interact = false, bool dodge = false, bool descend = false, double dive = 0.0)
    {
        this.Dive = dive;
        this.Turn = turn;
        this.Pitch = pitch;
        this.Action = action;
        this.Boost = boost;
        this.Walk = walk;
        this.Interact = interact;
        this.Dodge = dodge;
        this.Descend = descend;
    }

    /// <summary>La misma entrada con otra [walk], [interact], [action] o [dodge].</summary>
    public FlightInput CopyWith(Vector3 walk = null, bool? interact = default, bool? action = default, bool? dodge = default, bool? descend = default, bool? boost = default)
    {
        return new FlightInput(turn: Turn, pitch: Pitch, action: action ?? this.Action, boost: boost ?? this.Boost, walk: walk ?? this.Walk, interact: interact ?? this.Interact, dodge: dodge ?? this.Dodge, descend: descend ?? this.Descend, dive: Dive);
    }
}
