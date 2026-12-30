namespace Worldloom.Dart;

/// <summary>Cuánta memoria usa el juego.</summary>
public static class DartProcessInfo
{
    public static long CurrentRss => System.Environment.WorkingSet;
    public static long MaxRss { get { using var p = System.Diagnostics.Process.GetCurrentProcess(); return p.PeakWorkingSet64; } }
}

/// <summary>Avisa cuando el recolector se lleva algo.</summary>
public sealed class DartFinalizer<T>(System.Action<T> f)
{
    sealed class Witness(System.Action<T> f, T token) { ~Witness() => f(token); }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Witness> _all = [];
    public void Attach(object value, T token, object detach = null) => _all.AddOrUpdate(value, new Witness(f, token));
}
