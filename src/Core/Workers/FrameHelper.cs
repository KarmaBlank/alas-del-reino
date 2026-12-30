#nullable disable
using System.Threading;
namespace Worldloom.Core.Workers;

/// <summary>
/// Un hilo que adelanta cuentas del cuadro que se está armando. El que dibuja
/// recoge el resultado cuando le toca; si no está, hace la cuenta él: nunca
/// se dibuja algo distinto por usar el ayudante.
/// </summary>
public sealed class FrameHelper
{
    FrameHelper() { }

    public static readonly FrameHelper Shared = new();

    /// <summary><c>ALAS_AYUDANTE=0</c>: todo en el hilo que dibuja (para comparar).</summary>
    public static bool Enabled = System.Environment.GetEnvironmentVariable("ALAS_AYUDANTE") != "0";

    readonly System.Collections.Concurrent.BlockingCollection<(FrameLane, int)> _inbox = [];
    bool _started;

    public bool Ready => _started && Enabled;

    public Task Start()
    {
        if (_started || !Enabled) return Task.CompletedTask;
        _started = true;
        new Thread(() =>
        {
            foreach (var (lane, turn) in _inbox.GetConsumingEnumerable()) lane.Work(turn);
        })
        { IsBackground = true, Name = "ayudante" }.Start();
        return Task.CompletedTask;
    }

    internal void Send(FrameLane lane, int turn) => _inbox.Add((lane, turn));
}

/// <summary>Un trabajo que se repite cada cuadro, de a uno a la vez.</summary>
public sealed class FrameLane
{
    public FrameLane(System.Action<long[]> job, long argCount)
    {
        Job = job;
        Args = new long[argCount];
    }

    public readonly System.Action<long[]> Job;
    public readonly long[] Args;

    /// <summary>El último turno hecho, y si salió bien.</summary>
    volatile int _done;
    volatile bool _ok;
    int _turn;

    /// <summary>Lo que el ayudante lee ahora: no se suelta hasta que termina.</summary>
    DartList<object> _held;

    /// <summary>Cuántas se recogieron hechas, cuántas hubo que esperar y cuántas no llegaron.</summary>
    public static long Taken, Waited, Missed, WaitedUs;

    /// <summary>Hasta cuánto se espera una cuenta en camino (µs).</summary>
    public static long PatienceUs = 300;

    public bool Idle => _done == _turn;

    /// <summary>Manda la cuenta con los <see cref="Args"/> ya puestos. Solo con <see cref="Idle"/>.</summary>
    public void Post(DartList<object> @using)
    {
        _held = @using;
        _turn++;
        FrameHelper.Shared.Send(this, _turn);
    }

    internal void Work(int turn)
    {
        try
        {
            Job(Args);
            _ok = true;
        }
        catch
        {
            _ok = false;
        }
        _done = turn;
    }

    /// <summary>Si la última cuenta está lista. Si falta, la espera a lo sumo <see cref="PatienceUs"/>.</summary>
    public bool Finish()
    {
        if (_turn == 0) return false;
        if (!Idle)
        {
            Waited++;
            var from = System.Diagnostics.Stopwatch.GetTimestamp();
            long Us() => (long)System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMicroseconds;
            while (!Idle)
            {
                if (Us() > PatienceUs)
                {
                    Missed++;
                    WaitedUs += Us();
                    return false;
                }
                Thread.SpinWait(20);
            }
            WaitedUs += Us();
        }
        Taken++;
        return _ok;
    }
}
