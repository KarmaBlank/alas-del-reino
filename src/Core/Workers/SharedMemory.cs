#nullable disable
using System.Collections.Concurrent;
namespace Worldloom.Core.Workers;

/// <summary>
/// Listas que dos hilos leen sin copiarlas. En C# los hilos ya comparten la
/// memoria: la "dirección" es un número con el que el otro hilo la pide.
/// </summary>
public static class SharedMemory
{
    public const bool Available = true;

    static readonly ConcurrentDictionary<long, System.WeakReference<System.Array>> Lists = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Array, object> Addresses = new();
    static long _next;

    static T[] Take<T>(long n)
    {
        var list = new T[n];
        var at = System.Threading.Interlocked.Increment(ref _next);
        Lists[at] = new(list);
        Addresses.Add(list, at);
        // Las que ya nadie usa.
        if (at % 256 == 0)
            foreach (var (k, w) in Lists)
                if (!w.TryGetTarget(out _)) Lists.TryRemove(k, out _);
        return list;
    }

    public static float[] Floats(long n) => Take<float>(n);
    public static byte[] Bytes(long n) => Take<byte>(n);
    public static long[] Words(long n) => Take<long>(n);
    public static int[] Ints(long n) => Take<int>(n);
    public static double[] Doubles(long n) => Take<double>(n);

    /// <summary>El número de una lista hecha aquí, para el otro hilo.</summary>
    public static long AddressOf(System.Array list) =>
        Addresses.TryGetValue(list, out var at) ? (long)at : throw new DartArgumentError("lista no compartida");

    static T[] At<T>(long at) => Lists[at].TryGetTarget(out var a) ? (T[])a : throw new DartStateError("lista soltada");

    /// <summary>Lo mismo, visto desde el otro hilo. Vale mientras quien la hizo la tenga a mano.</summary>
    public static float[] FloatsAt(long at, long n) => At<float>(at);
    public static byte[] BytesAt(long at, long n) => At<byte>(at);
    public static long[] WordsAt(long at, long n) => At<long>(at);
    public static int[] IntsAt(long at, long n) => At<int>(at);
    public static double[] DoublesAt(long at, long n) => At<double>(at);
}
