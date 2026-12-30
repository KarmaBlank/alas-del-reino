namespace Worldloom.Interfaz;

/// <summary>Algo que avisa cuando cambia.</summary>
public interface Listenable
{
    void AddListener(System.Action listener);
    void RemoveListener(System.Action listener);
    static Listenable Merge(IEnumerable<Listenable> listenables) => new Merged([.. listenables]);

    sealed class Merged(List<Listenable> all) : Listenable
    {
        public void AddListener(System.Action l) { foreach (var x in all) x?.AddListener(l); }
        public void RemoveListener(System.Action l) { foreach (var x in all) x?.RemoveListener(l); }
    }
}

public interface ValueListenable<T> : Listenable { T Value { get; } }

public class ChangeNotifier : Listenable
{
    readonly List<System.Action> _all = [];
    public void AddListener(System.Action listener) => _all.Add(listener);
    public void RemoveListener(System.Action listener) => _all.Remove(listener);
    public bool HasListeners => _all.Count > 0;
    public virtual void Dispose() => _all.Clear();
    public void NotifyListeners()
    {
        if (_all.Count == 0) return;
        // Se puede quitar uno mientras se avisa.
        foreach (var l in _all.ToArray()) if (_all.Contains(l)) l();
    }
}

public class ValueNotifier<T>(T value) : ChangeNotifier, ValueListenable<T>
{
    T _value = value;
    public virtual T Value
    {
        get => _value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(_value, value)) return;
            _value = value;
            NotifyListeners();
        }
    }
}

public static class CollectionsLib
{
    public static bool ListEquals<T>(DartList<T> a, DartList<T> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null || a.Length != b.Length) return false;
        for (long i = 0; i < a.Length; i++) if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
        return true;
    }
    public static bool SetEquals<T>(DartSet<T> a, DartSet<T> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null || a.Length != b.Length) return false;
        foreach (var x in a) if (!b.Contains(x)) return false;
        return true;
    }
}

public static class ConstantsLib
{
#if DEBUG
    public const bool KReleaseMode = false;
#else
    public const bool KReleaseMode = true;
#endif
}

public static class PrintLib { public static void DebugPrint(string s, long? wrapWidth = null) => D.Print(s); }

public static class IsolatesLib
{
    public static Task<R> Compute<M, R>(System.Func<M, R> callback, M message, string debugLabel = null) => Task.Run(() => callback(message));
}
