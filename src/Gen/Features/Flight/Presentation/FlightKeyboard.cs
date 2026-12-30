// Traducido de features/flight/presentation/flight_keyboard.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// Traduce el teclado a [FlightInput].
///
/// A/D o ←/→ girar · W/S o ↑/↓ adelante/atrás (suelo) o subir/bajar (aire)
/// Espacio saltar/aletear · Shift correr/impulso.
/// </summary>
public static partial class FlightKeyboard
{

    public static FlightInput Read()
    {
        // Apretada o tocada en este cuadro, sin las viejas (`HeldKeys`).
        bool any(DartList<LogicalKeyboardKey> k)
        {
            return k.Any(HeldKeys.Down);
        }
        double axis(DartList<LogicalKeyboardKey> neg, DartList<LogicalKeyboardKey> pos)
        {
            return (any(pos) ? 1.0 : 0.0) - (any(neg) ? 1.0 : 0.0);
        }
        return new FlightInput(turn: axis(DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.KeyA,
            LogicalKeyboardKey.ArrowLeft,
        }), DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.KeyD,
            LogicalKeyboardKey.ArrowRight,
        })), pitch: axis(DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.KeyS,
            LogicalKeyboardKey.ArrowDown,
        }), DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.KeyW,
            LogicalKeyboardKey.ArrowUp,
        })), action: any(DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[] { LogicalKeyboardKey.Space })), boost: any(DartList<LogicalKeyboardKey>.Of(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.ShiftLeft,
            LogicalKeyboardKey.ShiftRight,
        })));
    }
}
