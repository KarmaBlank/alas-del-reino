// Traducido de test/features/coop/memory_transport.dart.
#nullable disable
namespace Worldloom.Test.Features.Coop;


/// <summary>Salas en memoria para las pruebas: sin red, mismo comportamiento.</summary>
public partial class MemoryHub
{
    public readonly DartMap<string, System.Action<CoopLink>> _rooms = new DartMap<string, System.Action<CoopLink>>();
    public long _next = 0;

    public CoopTransport Transport()
    {
        return new MemoryTransport(this);
    }
}

public partial class MemoryTransport : CoopTransport
{
    public readonly MemoryHub Hub;
    public string _code;

    public MemoryTransport(MemoryHub hub)
    {
        this.Hub = hub;
    }

    public async Task<string> Host(System.Action<CoopLink> onPeer)
    {
        var code = $"SALA{Hub._next++}";
        Hub._rooms[code] = onPeer;
        _code = code;
        return code;
    }

    public async Task<CoopLink> Join(string code)
    {
        System.Action<CoopLink> onPeer = Hub._rooms[code];
        if (onPeer is null)
        {
            throw new CoopException($"Sala {code} no encontrada.");
        }
        var (a, b) = MemoryLink.Pair();
        onPeer(b);
        return a;
    }

    public async Task Close()
    {
        var code = _code;
        if (code is not null)
        {
            Hub._rooms.Remove(code);
        }
    }
}

public partial class MemoryLink : CoopLink
{
    public MemoryLink _other;
    public readonly DartStreamController<byte[]> _states = new DartStreamController<byte[]>();
    public readonly DartStreamController<string> _events = new DartStreamController<string>();
    public readonly DartCompleter<object> _closed = new DartCompleter<object>();

    public struct CtorPrivate { }
    public MemoryLink(CtorPrivate _)
    {
    }

    public static (MemoryLink, MemoryLink) Pair()
    {
        var a = new MemoryLink(default(MemoryLink.CtorPrivate));
        var b = new MemoryLink(default(MemoryLink.CtorPrivate));
        a._other = b;
        b._other = a;
        return (a, b);
    }

    public DartStream<byte[]> States
    {
        get => _states.Stream;
    }

    public DartStream<string> Events
    {
        get => _events.Stream;
    }

    public Task Closed
    {
        get => _closed.Future;
    }

    public void SendState(byte[] bytes)
    {
        if (_closed.IsCompleted || _other._closed.IsCompleted)
        {
            return;
        }
        _other._states.Add(DartTyped.Uint8ListFromList(bytes));
    }

    public void SendEvent(string text)
    {
        if (_closed.IsCompleted || _other._closed.IsCompleted)
        {
            return;
        }
        _other._events.Add(text);
    }

    public async Task Close()
    {
        foreach (var l in DartList<MemoryLink>.Of(new MemoryLink[] { this, _other }))
        {
            if (!l._closed.IsCompleted)
            {
                l._closed.Complete();
            }
        }
    }
}
