// Traducido de core/input/key_latch.dart.
#nullable disable
namespace Worldloom.Core.Input;


/// <summary>
/// El teclado como estado, no como cola (`ui.md` §13.8; pedido del dueño,
/// 2026-12-17: con los FPS bajos quedaban teclas apretadas y se perdían
/// toques). Una sola instancia en el juego, la de [HeldKeys].
///
/// - Lo mantenido se lee cada cuadro del estado real
///   (`HardwareKeyboard.logicalKeysPressed`), sin las teclas viejas.
/// - Un toque corto, con la bajada y la subida en el mismo cuadro, queda
///   como «pulsado en este cuadro» ([tapped]) hasta [endFrame].
/// - Lo que se armó con eventos (C, H, V, E, F…) se marca con [hold]; si
///   la subida no llegó (otro foco), [lost] la devuelve para soltarla.
/// - Al perder el foco la ventana ([forgetAll]): Windows no manda el
///   «soltar» de lo que se suelta en otra ventana. Lo apretado pasa a
///   viejo y no cuenta hasta su próximo evento (soltar, apretar o
///   repetir); nada queda tocado ni mantenido.
///
/// Con [poll] (en Windows, `WinKeys`), las teclas de [polledKeys] se leen
/// del estado de ahora y no de los eventos, que con FPS bajos llegan
/// segundos tarde (`ui.md` §13.8.1). Sus toques salen de comparar una
/// lectura con la del cuadro anterior, y sus eventos atrasados no cuentan
/// como toques nuevos.
/// </summary>
public partial class KeyLatch
{
    public readonly System.Func<DartSet<LogicalKeyboardKey>> _events;
    public readonly System.Func<DartSet<LogicalKeyboardKey>> Poll;
    public readonly DartSet<LogicalKeyboardKey> PolledKeys;
    public DartSet<LogicalKeyboardKey> _frame;
    public DartSet<LogicalKeyboardKey> _lastPoll = new DartSet<LogicalKeyboardKey>();
    public readonly DartSet<LogicalKeyboardKey> _taps = new DartSet<LogicalKeyboardKey>();
    public readonly DartSet<LogicalKeyboardKey> _held = new DartSet<LogicalKeyboardKey>();
    public readonly DartSet<LogicalKeyboardKey> _stale = new DartSet<LogicalKeyboardKey>();

    public KeyLatch(System.Func<DartSet<LogicalKeyboardKey>> pressed = null, System.Func<DartSet<LogicalKeyboardKey>> poll = null, DartSet<LogicalKeyboardKey> polledKeys = null)
    {
        polledKeys ??= new DartSet<LogicalKeyboardKey>();
        this.Poll = poll;
        this.PolledKeys = polledKeys;
        this._events = pressed ?? (System.Func<DartSet<LogicalKeyboardKey>>)((() => HardwareKeyboard.Instance.LogicalKeysPressed));
    }

    /// <summary>
    /// El estado real: lo leído de Windows (una vez por cuadro) más lo que
    /// solo llega por eventos.
    /// </summary>
    public DartSet<LogicalKeyboardKey> _real()
    {
        System.Func<DartSet<LogicalKeyboardKey>> p = Poll;
        if (p is null)
        {
            return _events();
        }
        var f = (_frame ??= p());
        return D.Build(new DartSet<LogicalKeyboardKey>(), l1_ =>
        {
            foreach (var k in _events())
            {
                if (!PolledKeys.Contains(k))
                {
                    l1_.Add(k);
                }
            }
            l1_.AddAll(f);
        });
    }

    /// <summary>
    /// Para `HardwareKeyboard.addHandler`: ve todas las teclas, tenga quien
    /// tenga el foco. Nunca se queda con el evento.
    /// </summary>
    public bool OnEvent(KeyEvent e)
    {
        _stale.Remove(e.LogicalKey);
        if ((Poll is not null) && PolledKeys.Contains(e.LogicalKey))
        {
            return false;
        }
        if (e is KeyDownEvent)
        {
            _taps.Add(((KeyDownEvent)e).LogicalKey);
        }
        return false;
    }

    /// <summary>Lo apretado de verdad, sin lo viejo (para moverse y construir).</summary>
    public DartSet<LogicalKeyboardKey> Pressed
    {
        get
        {
            var keys = _real();
            return _stale.IsEmpty ? keys : keys.Difference(_stale);
        }
    }

    /// <summary>Si [key] está apretada (y no es vieja).</summary>
    public bool IsPressed(LogicalKeyboardKey key)
    {
        return (!_stale.Contains(key)) && _real().Contains(key);
    }

    /// <summary>Si [key] está apretada o se tocó desde el último [endFrame].</summary>
    public bool Down(LogicalKeyboardKey key)
    {
        return _taps.Contains(key) || IsPressed(key);
    }

    /// <summary>Si [key] se tocó desde el último [endFrame] (aunque ya se soltó).</summary>
    public bool Tapped(LogicalKeyboardKey key)
    {
        return _taps.Contains(key);
    }

    /// <summary>Lo que el juego tomó como mantenido con un evento de bajada.</summary>
    public void Hold(LogicalKeyboardKey key)
    {
        _held.Add(key);
    }

    /// <summary>La subida llegó por su evento.</summary>
    public void Release(LogicalKeyboardKey key)
    {
        _held.Remove(key);
    }

    /// <summary>
    /// Las mantenidas cuya subida se perdió: ya no están apretadas de
    /// verdad. Se sacan de la lista (se sueltan una vez).
    /// </summary>
    public DartList<LogicalKeyboardKey> Lost()
    {
        if (_held.IsEmpty)
        {
            return new DartList<LogicalKeyboardKey>();
        }
        var @out = D.Build(new DartList<LogicalKeyboardKey>(), l2_ =>
        {
            foreach (var k in _held)
            {
                if (!IsPressed(k))
                {
                    l2_.Add(k);
                }
            }
        });
        _held.RemoveAll(@out);
        return @out;
    }

    /// <summary>Fin del cuadro: los toques ya se leyeron.</summary>
    public void EndFrame()
    {
        _taps.Clear();
        _frame = null;
        System.Func<DartSet<LogicalKeyboardKey>> p = Poll;
        if (p is null)
        {
            return;
        }
        // Lo que se apretó desde la lectura anterior cuenta como toque del
        // cuadro que viene.
        var now = p();
        foreach (var k in now)
        {
            if (!_lastPoll.Contains(k))
            {
                _taps.Add(k);
            }
        }
        _lastPoll = now;
    }

    /// <summary>
    /// La ventana perdió el foco: lo apretado pasa a viejo y nada queda
    /// tocado ni mantenido. Devuelve lo mantenido, para soltarlo.
    /// </summary>
    public DartList<LogicalKeyboardKey> ForgetAll()
    {
        // Lo leído de Windows no necesita esto: GetAsyncKeyState ya sabe que
        // se soltó.
        _stale.AddAll((Poll is null) ? (IEnumerable<LogicalKeyboardKey>)(_events()) : (IEnumerable<LogicalKeyboardKey>)(_events().Where((LogicalKeyboardKey k) => !PolledKeys.Contains(k))));
        var @out = _held.ToList();
        _held.Clear();
        _taps.Clear();
        return @out;
    }
}
