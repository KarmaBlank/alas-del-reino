#nullable disable
using System.Linq;
using System.Text.RegularExpressions;
namespace Worldloom.Core.Input;

/// <summary>
/// Las teclas que el jugador cambió (`ui.md` §13.10). Todo el juego pregunta por
/// la tecla de siempre; aquí, y solo aquí, la que se aprieta se vuelve esa.
/// Es un intercambio: dar a una acción la tecla de otra les cambia las dos,
/// así nunca queda una acción sin tecla ni dos con la misma.
/// </summary>
public static class KeyMap
{
    /// <summary>Las que se pueden cambiar: la de siempre y para qué es.</summary>
    public static readonly (LogicalKeyboardKey Key, string What)[] Actions =
    [
        (LogicalKeyboardKey.KeyW, "Adelante"), (LogicalKeyboardKey.KeyS, "Atrás"), (LogicalKeyboardKey.KeyA, "Izquierda"), (LogicalKeyboardKey.KeyD, "Derecha"),
        (LogicalKeyboardKey.Space, "Saltar · aletear"), (LogicalKeyboardKey.ShiftLeft, "Correr · impulso"), (LogicalKeyboardKey.ControlLeft, "Esquivar"), (LogicalKeyboardKey.KeyC, "Agacharte"),
        (LogicalKeyboardKey.KeyE, "Recoger · usar · montar"), (LogicalKeyboardKey.KeyQ, "Gancho · catálogo de piezas"), (LogicalKeyboardKey.Tab, "Inventario"), (LogicalKeyboardKey.KeyT, "Antorcha"),
        (LogicalKeyboardKey.KeyV, "Llamar a tu criatura"), (LogicalKeyboardKey.KeyX, "Silbar"), (LogicalKeyboardKey.KeyZ, "Orden a tu criatura"), (LogicalKeyboardKey.KeyH, "Apoyar la mano"),
        (LogicalKeyboardKey.KeyR, "Girar pieza"), (LogicalKeyboardKey.KeyG, "Grilla"), (LogicalKeyboardKey.KeyF, "Copiar pieza"), (LogicalKeyboardKey.KeyB, "Vista de obra"),
        (LogicalKeyboardKey.KeyJ, "Códice y diario"), (LogicalKeyboardKey.KeyM, "Mapa"), (LogicalKeyboardKey.KeyY, "Viaje rápido"), (LogicalKeyboardKey.KeyK, "Guardar en cofres cercanos"),
        (LogicalKeyboardKey.KeyP, "Volver a la fogata"), (LogicalKeyboardKey.F3, "Cambiar la vista"), (LogicalKeyboardKey.F10, "Ocultar la interfaz"),
    ];

    // La apretada → la que entiende el juego. Lo que no está, se queda igual.
    static readonly Dictionary<LogicalKeyboardKey, LogicalKeyboardKey> _to = [];
    // Lo que se mandó al bajar cada tecla: al subir va lo mismo, aunque el mapa cambie.
    static readonly Dictionary<LogicalKeyboardKey, LogicalKeyboardKey> _sent = [];

    /// <summary>Guardar (lo pone `Main`); en las pruebas, nada.</summary>
    public static System.Action<string> Save;
    /// <summary>Si se está escribiendo en un cuadro: ahí las letras son letras.</summary>
    public static System.Func<bool> Typing = () => false;
    /// <summary>Espera una tecla para reasignar: la recibe a ella, y el juego no.</summary>
    public static System.Action<LogicalKeyboardKey> Waiting;
    public static bool Changed => _to.Count > 0;

    public static LogicalKeyboardKey To(LogicalKeyboardKey pressed) => _to.GetValueOrDefault(pressed, pressed);

    /// <summary>La que hay que apretar para la acción de [action].</summary>
    public static LogicalKeyboardKey KeyOf(LogicalKeyboardKey action)
    {
        foreach (var (from, to) in _to) if (to == action) return from;
        return action;
    }

    /// <summary>Se puede usar: Escape es la salida de todo y los números son la barra.</summary>
    public static bool Allowed(LogicalKeyboardKey k) => k is not null && k != LogicalKeyboardKey.Escape && k != LogicalKeyboardKey.Enter
        && (k.KeyId < '0' || k.KeyId > '9') && WinKeys.Table.ContainsKey(k);

    /// <summary>[action] pasa a [pressed]; lo que hacía esa tecla pasa a la que queda libre.</summary>
    public static bool Bind(LogicalKeyboardKey action, LogicalKeyboardKey pressed)
    {
        if (!Allowed(pressed)) return false;
        LogicalKeyboardKey old = KeyOf(action), other = To(pressed);
        Put(pressed, action);
        Put(old, other);
        Save?.Invoke(Text);
        return true;
    }

    public static void Reset() { _to.Clear(); Save?.Invoke(Text); }

    static void Put(LogicalKeyboardKey from, LogicalKeyboardKey to) { if (from == to) _to.Remove(from); else _to[from] = to; }

    /// <summary>Un evento de la ventana. Devuelve la que oye el juego, o null si no le toca a él.</summary>
    public static LogicalKeyboardKey Event(LogicalKeyboardKey k, bool down)
    {
        if (!down) return _sent.Remove(k, out var was) ? was : Waiting is null ? To(k) : null;
        if (Waiting is { } w) { w(k); return null; }
        if (_sent.TryGetValue(k, out var again)) return again;
        // Con Ctrl, las letras son las de siempre: Ctrl+C copia aunque C sea otra cosa.
        return _sent[k] = Typing() || HardwareKeyboard.Instance.IsControlPressed && k.KeyId is >= 'a' and <= 'z' ? k : To(k);
    }

    /// <summary>«de:a» separados por espacios, con el número de cada tecla.</summary>
    public static string Text => string.Join(' ', _to.Select(e => $"{e.Key.KeyId}:{e.Value.KeyId}"));

    /// <summary>Lo guardado. Si no es un intercambio completo (archivo tocado), quedan las de siempre.</summary>
    public static void Load(string text)
    {
        _to.Clear();
        foreach (var p in (text ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            if (p.Split(':') is [var a, var b] && long.TryParse(a, out var x) && long.TryParse(b, out var y) && Allowed(new(x)) && Allowed(new(y))) _to[new(x)] = new(y);
        if (!_to.Keys.ToHashSet().SetEquals(_to.Values)) _to.Clear();
    }

    // ── Los nombres en pantalla ────────────────────────────────────────

    static readonly Dictionary<string, LogicalKeyboardKey> _named = new()
    {
        ["Espacio"] = LogicalKeyboardKey.Space, ["Shift"] = LogicalKeyboardKey.ShiftLeft, ["Mayús"] = LogicalKeyboardKey.ShiftLeft,
        ["Ctrl"] = LogicalKeyboardKey.ControlLeft, ["Tab"] = LogicalKeyboardKey.Tab, ["F3"] = LogicalKeyboardKey.F3, ["F10"] = LogicalKeyboardKey.F10,
    };

    public static string Name(LogicalKeyboardKey k) =>
        k == LogicalKeyboardKey.Space ? "Espacio" : k == LogicalKeyboardKey.ShiftLeft ? "Shift" : k == LogicalKeyboardKey.ShiftRight ? "Shift der."
        : k == LogicalKeyboardKey.ControlLeft ? "Ctrl" : k == LogicalKeyboardKey.ControlRight ? "Ctrl der." : k == LogicalKeyboardKey.AltLeft ? "Alt" : k == LogicalKeyboardKey.AltRight ? "Alt der."
        : k == LogicalKeyboardKey.ArrowUp ? "↑" : k == LogicalKeyboardKey.ArrowDown ? "↓" : k == LogicalKeyboardKey.ArrowLeft ? "←" : k == LogicalKeyboardKey.ArrowRight ? "→" : k.KeyLabel;

    static string Now(string s) => _named.TryGetValue(s, out var k) ? Name(KeyOf(k)) : s.Length == 1 && s[0] is >= 'A' and <= 'Z' ? Name(KeyOf(new(char.ToLowerInvariant(s[0])))) : s;

    static readonly Regex _token = new(@"(?<!\p{L}|Ctrl\+)(WASD|Espacio|Shift|Mayús|Ctrl|Tab|F3|F10|[A-Z])(?![\p{L}\d.])");
    static readonly Regex _inText = new(@"(?<=\((?:mantén |mantener |con )?)(Espacio|Shift|Ctrl|Tab|F3|F10|[A-Z])(?=[\),])");

    /// <summary>Una etiqueta de tecla («Mantener Q», «W / S») con las teclas de ahora.</summary>
    public static string Label(string label) => _to.Count == 0 || label is null ? label
        : _token.Replace(label, m => m.Value == "WASD" ? string.Join("WASD".Max(c => Now($"{c}").Length) > 1 ? " " : "", "WASD".Select(c => Now($"{c}"))) : Now(m.Value));

    /// <summary>Un texto que nombra teclas entre paréntesis: «viaje rápido gratis (Y)».</summary>
    public static string InText(string text) => _to.Count == 0 || text is null ? text : _inText.Replace(text, m => Now(m.Value));
}
