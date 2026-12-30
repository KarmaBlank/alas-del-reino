#nullable disable
using System.Text.RegularExpressions;
using System;
namespace Worldloom.Dart;

// ── Errores ──
public class DartError(string m = null) : System.Exception(m) { public override string ToString() => Message; }
public class DartException(object m = null) : System.Exception(D.S(m)) { public override string ToString() => $"Exception: {Message}"; }
public class DartStateError(string m) : DartError(m);
public class DartArgumentError(object m = null, string n = null) : DartError(D.S(m)) { public static DartArgumentError Value(object v, string n = null, object m = null) => new($"{n}: {D.S(v)} {D.S(m)}"); }
public class DartRangeError(object m) : DartArgumentError(m);
public class DartUnsupportedError(string m) : DartError(m);
public class DartUnimplementedError(string m = null) : DartError(m);
public class DartTypeError(string m) : DartError(m);
public class DartConcurrentModificationError() : DartError("Se cambió la colección al recorrerla");
public class DartFormatException(string m = "", object source = null, long? offset = null) : System.Exception(m) { public readonly object Source = source; public readonly long? Offset = offset; public override string ToString() => $"FormatException: {Message}"; }
public class DartTimeoutException(string m = null, DartDuration d = null) : System.Exception(m) { public readonly DartDuration Duration = d; }
public class DartStackTrace { public static DartStackTrace Current => new(); readonly string _s = System.Environment.StackTrace; public override string ToString() => _s; }

/// <summary>Adónde van los avisos y los errores sueltos.</summary>
public static class DartZone
{
    public static System.Action<string> Print = System.Console.WriteLine;
    public static System.Action<System.Exception> Report = e => System.Console.Error.WriteLine(e);
}

// ── Tiempo ──
public sealed class DartDuration : DartComparable<DartDuration>
{
    public static readonly DartDuration Zero = new();
    public readonly long InMicroseconds;
    public DartDuration(long days = 0, long hours = 0, long minutes = 0, long seconds = 0, long milliseconds = 0, long microseconds = 0) =>
        InMicroseconds = ((((days * 24 + hours) * 60 + minutes) * 60 + seconds) * 1000 + milliseconds) * 1000 + microseconds;
    public long InMilliseconds => InMicroseconds / 1000;
    public long InSeconds => InMicroseconds / 1000000;
    public long InMinutes => InSeconds / 60;
    public long InHours => InMinutes / 60;
    public long InDays => InHours / 24;
    public bool IsNegative => InMicroseconds < 0;
    public System.TimeSpan Span => System.TimeSpan.FromMicroseconds(InMicroseconds);
    public long CompareTo(DartDuration o) => InMicroseconds.CompareTo(o.InMicroseconds);
    public override bool Equals(object o) => o is DartDuration d && d.InMicroseconds == InMicroseconds;
    public static bool operator ==(DartDuration a, DartDuration b) => object.Equals(a, b);
    public static bool operator !=(DartDuration a, DartDuration b) => !object.Equals(a, b);
    public override int GetHashCode() => InMicroseconds.GetHashCode();
    static DartDuration Us(long u) => new(microseconds: u);
    public static DartDuration operator +(DartDuration a, DartDuration b) => Us(a.InMicroseconds + b.InMicroseconds);
    public static DartDuration operator -(DartDuration a, DartDuration b) => Us(a.InMicroseconds - b.InMicroseconds);
    public static DartDuration operator *(DartDuration a, double b) => Us(D.Round(a.InMicroseconds * b));
    public static bool operator <(DartDuration a, DartDuration b) => a.InMicroseconds < b.InMicroseconds;
    public static bool operator >(DartDuration a, DartDuration b) => a.InMicroseconds > b.InMicroseconds;
    public static bool operator <=(DartDuration a, DartDuration b) => a.InMicroseconds <= b.InMicroseconds;
    public static bool operator >=(DartDuration a, DartDuration b) => a.InMicroseconds >= b.InMicroseconds;
    public override string ToString() => $"{InHours}:{InMinutes % 60:00}:{InSeconds % 60:00}.{InMicroseconds % 1000000:000000}";
}
public sealed class DartDateTime : DartComparable<DartDateTime>
{
    readonly System.DateTime _t;
    DartDateTime(System.DateTime t) => _t = t;
    public DartDateTime(long year, long month = 1, long day = 1, long hour = 0, long minute = 0, long second = 0, long millisecond = 0, long microsecond = 0) => _t = Make(year, month, day, hour, minute, second, millisecond, System.DateTimeKind.Local);
    static System.DateTime Make(long y, long mo, long d, long h, long mi, long s, long ms, System.DateTimeKind k) => new System.DateTime((int)y, 1, 1, 0, 0, 0, k).AddMonths((int)mo - 1).AddDays(d - 1).AddHours(h).AddMinutes(mi).AddSeconds(s).AddMilliseconds(ms);
    public static DartDateTime Utc(long y, long mo = 1, long d = 1, long h = 0, long mi = 0, long s = 0, long ms = 0) => new(Make(y, mo, d, h, mi, s, ms, System.DateTimeKind.Utc));
    public static DartDateTime Now() => new(System.DateTime.Now);
    public static DartDateTime Timestamp() => new(System.DateTime.UtcNow);
    public static DartDateTime FromMillisecondsSinceEpoch(long ms, bool isUtc = false) { var u = System.DateTime.UnixEpoch.AddMilliseconds(ms); return new(isUtc ? u : u.ToLocalTime()); }
    public static DartDateTime Parse(string s) => TryParse(s) ?? throw new DartFormatException("Invalid date format", s);
    public static DartDateTime TryParse(string s) => System.DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? new(t.Kind == System.DateTimeKind.Unspecified ? System.DateTime.SpecifyKind(t, System.DateTimeKind.Local) : t) : null;
    public long Year => _t.Year; public long Month => _t.Month; public long Day => _t.Day; public long Hour => _t.Hour; public long Minute => _t.Minute; public long Second => _t.Second; public long Millisecond => _t.Millisecond;
    public long Weekday => _t.DayOfWeek == System.DayOfWeek.Sunday ? 7 : (long)_t.DayOfWeek;
    public bool IsUtc => _t.Kind == System.DateTimeKind.Utc;
    public long MillisecondsSinceEpoch => MicrosecondsSinceEpoch / 1000;
    public long MicrosecondsSinceEpoch => (_t.ToUniversalTime() - System.DateTime.UnixEpoch).Ticks / 10;
    public DartDateTime ToUtc() => new(_t.ToUniversalTime());
    public DartDateTime ToLocal() => new(_t.ToLocalTime());
    public DartDateTime Add(DartDuration d) => new(_t + d.Span);
    public DartDateTime Subtract(DartDuration d) => new(_t - d.Span);
    public DartDuration Difference(DartDateTime o) => new(microseconds: MicrosecondsSinceEpoch - o.MicrosecondsSinceEpoch);
    public bool IsBefore(DartDateTime o) => MicrosecondsSinceEpoch < o.MicrosecondsSinceEpoch;
    public bool IsAfter(DartDateTime o) => MicrosecondsSinceEpoch > o.MicrosecondsSinceEpoch;
    public bool IsAtSameMomentAs(DartDateTime o) => MicrosecondsSinceEpoch == o.MicrosecondsSinceEpoch;
    public long CompareTo(DartDateTime o) => MicrosecondsSinceEpoch.CompareTo(o.MicrosecondsSinceEpoch);
    public override bool Equals(object o) => o is DartDateTime d && d.MicrosecondsSinceEpoch == MicrosecondsSinceEpoch && d.IsUtc == IsUtc;
    public static bool operator ==(DartDateTime a, DartDateTime b) => object.Equals(a, b);
    public static bool operator !=(DartDateTime a, DartDateTime b) => !object.Equals(a, b);
    public override int GetHashCode() => MicrosecondsSinceEpoch.GetHashCode();
    public string ToIso8601String() { var us = _t.Ticks / 10 % 1000; return _t.ToString("yyyy-MM-ddTHH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture) + (us > 0 ? us.ToString("000") : "") + (IsUtc ? "Z" : ""); }
    public override string ToString() => ToIso8601String().Replace('T', ' ');
}
public sealed class DartStopwatch
{
    readonly System.Diagnostics.Stopwatch _s = new();
    public static readonly long FrequencyOf = System.Diagnostics.Stopwatch.Frequency;
    public void Start() => _s.Start(); public void Stop() => _s.Stop();
    public void Reset() { if (_s.IsRunning) _s.Restart(); else _s.Reset(); }
    public bool IsRunning => _s.IsRunning; public long ElapsedMicroseconds => _s.Elapsed.Ticks / 10; public long ElapsedMilliseconds => _s.ElapsedMilliseconds; public long ElapsedTicks => _s.ElapsedTicks;
    public long Frequency => FrequencyOf;
    public DartDuration Elapsed => new(microseconds: ElapsedMicroseconds);
}

// ── Asíncrono ──
public static class DartFuture
{
    public static async Task Delayed(DartDuration d, System.Action f = null) { await Task.Delay(d.Span); f?.Invoke(); }
    public static async Task<T> Delayed<T>(DartDuration d, System.Func<T> f = null) { await Task.Delay(d.Span); return f == null ? default : f(); }
    public static Task Value() => Task.CompletedTask;
    public static Task<T> Value<T>(T v = default) => Task.FromResult(v);
    public static Task Error(object e) => Task.FromException(e as System.Exception ?? new DartError(D.S(e)));
    public static Task<T> Error<T>(object e) => Task.FromException<T>(e as System.Exception ?? new DartError(D.S(e)));
    public static async Task<DartList<T>> Wait<T>(IEnumerable<Task<T>> ts) => DartList<T>.Of(await Task.WhenAll(ts));
    public static Task Wait(IEnumerable<Task> ts) => Task.WhenAll(ts);
    public static async Task<T> Timeout<T>(this Task<T> t, DartDuration d, System.Func<T> onTimeout = null) { if (await Task.WhenAny(t, Task.Delay(d.Span)) == t) return await t; return onTimeout != null ? onTimeout() : throw new DartTimeoutException("Future not completed", d); }
    public static async Task Timeout(this Task t, DartDuration d, System.Action onTimeout = null) { if (await Task.WhenAny(t, Task.Delay(d.Span)) == t) { await t; return; } if (onTimeout != null) onTimeout(); else throw new DartTimeoutException("Future not completed", d); }
    public static async Task WhenComplete(this Task t, System.Action f) { try { await t; } finally { f(); } }
    public static async Task<T> WhenComplete<T>(this Task<T> t, System.Action f) { try { return await t; } finally { f(); } }
    public static async void Ignore(this Task t) { try { await t; } catch { } }
    public static async Task Then(this Task t, System.Action<object> f) { await t; f(null); }
    public static async Task Then(this Task t, System.Func<object, Task> f) { await t; await f(null); }
    public static async Task Then<T>(this Task<T> t, System.Action<T> f, System.Action<object> onError = null) { T v; try { v = await t; } catch (System.Exception e) when (onError != null) { onError(e); return; } f(v); }
    public static async Task<R> Then<T, R>(this Task<T> t, System.Func<T, Task<R>> f) => await f(await t);
    public static async Task<R> Then<T, R>(this Task<T> t, System.Func<T, R> f) => f(await t);
    public static async Task CatchError(this Task t, System.Action<object> f) { try { await t; } catch (System.Exception e) { f(e); } }
    public static async Task<T> CatchError<T>(this Task<T> t, System.Func<object, T> f) { try { return await t; } catch (System.Exception e) { return f(e); } }
}
public sealed class DartCompleter<T>
{
    readonly TaskCompletionSource<T> _s = new();
    public Task<T> Future => _s.Task; public bool IsCompleted => _s.Task.IsCompleted;
    public void Complete(T v = default) { if (!_s.TrySetResult(v)) throw new DartStateError("Future already completed"); }
    public void CompleteError(object e, DartStackTrace s = null) => _s.TrySetException(e as System.Exception ?? new DartError(D.S(e)));
}
public sealed class DartTimer
{
    readonly System.Threading.CancellationTokenSource _c = new(); bool _done;
    public DartTimer(DartDuration d, System.Action f) => _ = Wait(d, f);
    /// <summary>En cuanto el hilo quede libre.</summary>
    public static void Run(System.Action f) => _ = new DartTimer(new DartDuration(), f);
    DartTimer() { }
    async Task Wait(DartDuration d, System.Action f) { try { await Task.Delay(d.Span, _c.Token); } catch (TaskCanceledException) { return; } if (_c.IsCancellationRequested) return; _done = true; f(); }
    public static DartTimer Periodic(DartDuration d, System.Action<DartTimer> f) { var t = new DartTimer(); _ = t.Loop(d, f); return t; }
    async Task Loop(DartDuration d, System.Action<DartTimer> f) { while (true) { try { await Task.Delay(d.Span, _c.Token); } catch (TaskCanceledException) { return; } if (_c.IsCancellationRequested) return; f(this); } }
    public void Cancel() => _c.Cancel();
    public bool IsActive => !_done && !_c.IsCancellationRequested;
}
/// <summary>Un `Stream` de Dart con un solo sentido: lo que hace falta aquí.</summary>
public class DartStream<T>
{
    internal readonly List<DartStreamSubscription<T>> Subs = [];
    internal readonly Queue<T> Waiting = new(); internal bool Closed;
    public DartStreamSubscription<T> Listen(System.Action<T> onData, System.Delegate onError = null, System.Action onDone = null, bool cancelOnError = false)
    { var s = new DartStreamSubscription<T>(this, onData, onDone, onError); Subs.Add(s); if (Subs.Count == 1) OnFirst?.Invoke(); while (Waiting.TryDequeue(out var v)) { var x = v; Later(() => s.Send(x)); } if (Closed) Later(() => s.Finish()); return s; }
    /// <summary>Como en Dart: el aviso llega cuando termina lo que se está haciendo.</summary>
    internal bool Sync, Many;
    /// <summary>Al llegar el primero que escucha y al irse el último.</summary>
    internal System.Action OnFirst, OnLast;
    internal void Later(System.Action f) { if (!Sync && System.Threading.SynchronizationContext.Current is { } c) c.Post(_ => f(), null); else f(); }
    public async IAsyncEnumerator<T> GetAsyncEnumerator(System.Threading.CancellationToken c = default)
    { var ch = System.Threading.Channels.Channel.CreateUnbounded<T>(); Listen(v => ch.Writer.TryWrite(v), null, () => ch.Writer.TryComplete()); await foreach (var v in ch.Reader.ReadAllAsync(c)) yield return v; }
    public Task<T> First { get { var c = new TaskCompletionSource<T>(); DartStreamSubscription<T> s = null; s = Listen(v => { if (c.TrySetResult(v)) s?.Cancel(); }); return c.Task; } }
}
public abstract class DartStreamSubscription { public abstract Task Cancel(); }
public sealed class DartStreamSubscription<T>(DartStream<T> s, System.Action<T> f, System.Action done, System.Delegate err) : DartStreamSubscription { internal readonly System.Action<T> F = f; internal readonly System.Action Done = done; internal readonly System.Delegate Err = err; internal void Send(T v) { if (s.Subs.Contains(this)) F?.Invoke(v); } internal void Finish() { if (s.Subs.Contains(this)) Done?.Invoke(); } public override Task Cancel() { if (s.Subs.Remove(this) && s.Subs.Count == 0) s.OnLast?.Invoke(); return Task.CompletedTask; } }
public sealed class DartStreamController<T>(System.Action onListen = null, System.Action onCancel = null, bool sync = false)
{
    public DartStream<T> Stream { get; } = new() { Sync = sync, OnFirst = onListen, OnLast = onCancel };
    public static DartStreamController<T> Broadcast(System.Action onListen = null, System.Action onCancel = null, bool sync = false) { var c = new DartStreamController<T>(onListen, onCancel, sync); c.Stream.Many = true; return c; }
    public bool HasListener => Stream.Subs.Count > 0; public bool IsClosed => Stream.Closed;
    public void Add(T v) { if (Stream.Subs.Count == 0) { if (!Stream.Many) Stream.Waiting.Enqueue(v); return; } foreach (var s in Stream.Subs.ToArray()) Stream.Later(() => s.Send(v)); }
    public void AddError(object e, DartStackTrace t = null) { foreach (var s in Stream.Subs.ToArray()) if (s.Err is System.Action<object> f) Stream.Later(() => { if (Stream.Subs.Contains(s)) f(e); }); }
    public Task Close() { Stream.Closed = true; foreach (var s in Stream.Subs.ToArray()) Stream.Later(s.Finish); return Task.CompletedTask; }
}

// ── Texto ──
public sealed class DartRegExp(string p, bool multiLine = false, bool caseSensitive = true, bool unicode = false, bool dotAll = false)
{
    internal readonly Regex R = new(p, (multiLine ? RegexOptions.Multiline : 0) | (caseSensitive ? 0 : RegexOptions.IgnoreCase) | (dotAll ? RegexOptions.Singleline : 0) | RegexOptions.CultureInvariant);
    public string Pattern => p;
    public bool HasMatch(string s) => R.IsMatch(s);
    public DartMatch FirstMatch(string s) => R.Match(s) is { Success: true } m ? new(m) : null;
    public DartMatch MatchAsPrefix(string s, long i = 0) => R.Match(s, (int)i) is { Success: true } m && m.Index == i ? new(m) : null;
    public IEnumerable<DartMatch> AllMatches(string s, long i = 0) { foreach (Match m in R.Matches(s, (int)i)) yield return new(m); }
    public string StringMatch(string s) => FirstMatch(s)?.Group(0);
    public static string Escape(string s) => Regex.Escape(s);
}
public sealed class DartMatch(Match m)
{
    public string Group(long i) => m.Groups[(int)i] is { Success: true } g ? g.Value : null;
    public string this[long i] => Group(i);
    public string NamedGroup(string n) => m.Groups[n] is { Success: true } g ? g.Value : null;
    public long GroupCount => m.Groups.Count - 1; public long Start => m.Index; public long End => m.Index + m.Length;
}
public sealed class DartStringBuffer(object o = null)
{
    readonly System.Text.StringBuilder _b = new(o == null ? "" : D.S(o));
    public void Write(object v) => _b.Append(D.S(v)); public void Writeln(object v = null) => _b.Append(v == null ? "" : D.S(v)).Append('\n');
    public void WriteAll(System.Collections.IEnumerable e, string sep = "") { var f = true; foreach (var x in e) { if (!f) _b.Append(sep); f = false; _b.Append(D.S(x)); } }
    public void WriteCharCode(long c) => _b.Append(char.ConvertFromUtf32((int)c));
    public void Clear() => _b.Clear(); public long Length => _b.Length; public bool IsEmpty => _b.Length == 0; public bool IsNotEmpty => _b.Length != 0;
    public override string ToString() => _b.ToString();
}

// ── Bytes ──
public sealed class DartEndian { public static readonly DartEndian Little = new(), Big = new(), Host = Little; }
public sealed class DartBuffer(byte[] b)
{
    public readonly byte[] Bytes = b;
    public long LengthInBytes => Bytes.Length;
    public byte[] AsUint8List(long o = 0, long? n = null) => o == 0 && (n ?? Bytes.Length) == Bytes.Length ? Bytes : Bytes[(int)o..(int)(o + (n ?? Bytes.Length - o))];
    public float[] AsFloat32List(long o = 0, long? n = null) => DartTyped.Float32ListView(this, o, n);
    public double[] AsFloat64List(long o = 0, long? n = null) => DartTyped.Float64ListView(this, o, n);
    public int[] AsInt32List(long o = 0, long? n = null) => DartTyped.Int32ListView(this, o, n);
    public uint[] AsUint32List(long o = 0, long? n = null) => DartTyped.Uint32ListView(this, o, n);
    public ushort[] AsUint16List(long o = 0, long? n = null) => DartTyped.Uint16ListView(this, o, n);
    public short[] AsInt16List(long o = 0, long? n = null) => DartTyped.Int16ListView(this, o, n);
    public long[] AsInt64List(long o = 0, long? n = null) => DartTyped.Int64ListView(this, o, n);
    public DartByteData AsByteData(long o = 0, long? n = null) => new(Bytes, (int)o, (int)(n ?? Bytes.Length - o));
}
public sealed class DartByteData
{
    readonly byte[] _b; readonly int _o, _n;
    public DartByteData(long n) { _b = new byte[n]; _n = (int)n; }
    internal DartByteData(byte[] b, int o, int n) { _b = b; _o = o; _n = n; }
    public static DartByteData View(DartBuffer b, long o = 0, long? n = null) => b.AsByteData(o, n);
    public static DartByteData SublistView(byte[] b, long s = 0, long? e = null) => new(b, (int)s, (int)((e ?? b.Length) - s));
    public DartBuffer Buffer => new(_b); public long LengthInBytes => _n; public long OffsetInBytes => _o;
    public byte[] ToBytes() => _b.AsSpan(_o, _n).ToArray();
    System.Span<byte> At(long i, int n, DartEndian e, bool write) { if (i < 0 || i + n > _n) throw new DartRangeError(i); return new(_b, _o + (int)i, n); }
    T Get<T>(long i, DartEndian e) where T : struct { var n = System.Runtime.CompilerServices.Unsafe.SizeOf<T>(); System.Span<byte> t = stackalloc byte[n]; At(i, n, e, false).CopyTo(t); if (e != DartEndian.Little) System.MemoryExtensions.Reverse(t); return System.Runtime.InteropServices.MemoryMarshal.Read<T>(t); }
    void Set<T>(long i, T v, DartEndian e) where T : struct { var n = System.Runtime.CompilerServices.Unsafe.SizeOf<T>(); var s = At(i, n, e, true); System.Runtime.InteropServices.MemoryMarshal.Write(s, in v); if (e != DartEndian.Little) System.MemoryExtensions.Reverse(s); }
    public long GetUint8(long i) => Get<byte>(i, DartEndian.Little); public long GetInt8(long i) => Get<sbyte>(i, DartEndian.Little);
    public long GetUint16(long i, DartEndian e = null) => Get<ushort>(i, e); public long GetInt16(long i, DartEndian e = null) => Get<short>(i, e);
    public long GetUint32(long i, DartEndian e = null) => Get<uint>(i, e); public long GetInt32(long i, DartEndian e = null) => Get<int>(i, e);
    public long GetInt64(long i, DartEndian e = null) => Get<long>(i, e); public long GetUint64(long i, DartEndian e = null) => Get<long>(i, e);
    public double GetFloat32(long i, DartEndian e = null) => Get<float>(i, e); public double GetFloat64(long i, DartEndian e = null) => Get<double>(i, e);
    public void SetUint8(long i, long v) => Set(i, (byte)v, DartEndian.Little); public void SetInt8(long i, long v) => Set(i, (sbyte)v, DartEndian.Little);
    public void SetUint16(long i, long v, DartEndian e = null) => Set(i, (ushort)v, e); public void SetInt16(long i, long v, DartEndian e = null) => Set(i, (short)v, e);
    public void SetUint32(long i, long v, DartEndian e = null) => Set(i, (uint)v, e); public void SetInt32(long i, long v, DartEndian e = null) => Set(i, (int)v, e);
    public void SetInt64(long i, long v, DartEndian e = null) => Set(i, v, e); public void SetUint64(long i, long v, DartEndian e = null) => Set(i, v, e);
    public void SetFloat32(long i, double v, DartEndian e = null) => Set(i, (float)v, e); public void SetFloat64(long i, double v, DartEndian e = null) => Set(i, v, e);
}
public sealed class DartBytesBuilder(bool copy = true) { readonly System.IO.MemoryStream _m = new(); public void Add(byte[] b) => _m.Write(b); public void Add(IEnumerable<long> b) { foreach (var x in b) _m.WriteByte((byte)x); } public void AddByte(long b) => _m.WriteByte((byte)b); public byte[] TakeBytes() { var r = _m.ToArray(); _m.SetLength(0); return r; } public byte[] ToBytes() => _m.ToArray(); public long Length => _m.Length; }

/// <summary>Datos pegados a un objeto sin tocarlo (con números, `Get`/null si falta).</summary>
public sealed class DartExpando<T>(string name = null) { readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> _t = new(); public T this[object o] { get => _t.TryGetValue(o, out var v) ? (T)v : default; set { if (value == null) _t.Remove(o); else _t.AddOrUpdate(o, value); } } public bool TryGet(object o, out T v) { if (_t.TryGetValue(o, out var x)) { v = (T)x; return true; } v = default; return false; } }
public sealed class DartWeakReference<T>(T v) where T : class { readonly System.WeakReference<T> _w = new(v); public T Target => _w.TryGetTarget(out var t) ? t : null; }

public sealed class DartUri
{
    readonly System.Uri _u; DartUri(System.Uri u) => _u = u;
    public static DartUri Parse(string s) => TryParse(s) ?? throw new DartFormatException("Invalid URI", s);
    public static DartUri TryParse(string s) => System.Uri.TryCreate(s, System.UriKind.RelativeOrAbsolute, out var u) ? new(u) : null;
    public string Scheme => _u.IsAbsoluteUri ? _u.Scheme : ""; public string Host => _u.IsAbsoluteUri ? _u.Host : ""; public string Path => _u.IsAbsoluteUri ? _u.AbsolutePath : _u.OriginalString; public long Port => _u.Port; public bool HasScheme => _u.IsAbsoluteUri;
    public bool IsAbsolute => _u.IsAbsoluteUri; public bool HasAuthority => Host != ""; public string Query => _u.IsAbsoluteUri ? _u.Query.TrimStart('?') : ""; public string UserInfo => _u.IsAbsoluteUri ? _u.UserInfo : "";
    public DartList<string> PathSegments => DartList<string>.Of(System.Array.ConvertAll(Path.Trim('/').Split('/'), System.Uri.UnescapeDataString));
    public System.Uri Uri => _u;
    public static string EncodeComponent(string s) => System.Uri.EscapeDataString(s);
    public static string DecodeComponent(string s) => System.Uri.UnescapeDataString(s);
    public override string ToString() => _u.OriginalString; public override bool Equals(object o) => o is DartUri d && d._u.Equals(_u); public override int GetHashCode() => _u.GetHashCode();
    public static bool operator ==(DartUri a, DartUri b) => object.Equals(a, b);
    public static bool operator !=(DartUri a, DartUri b) => !object.Equals(a, b);
}
