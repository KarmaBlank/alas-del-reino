#nullable disable
using System.Collections.Concurrent;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
namespace Worldloom.Dart;

// ── Archivos ──
public class DartFileSystemEntity(string path) { public readonly string Path = path; public override string ToString() => $"{GetType().Name}: '{Path}'"; }
public sealed class DartFile(string path) : DartFileSystemEntity(path)
{
    static readonly System.Text.UTF8Encoding Utf8 = new(false);
    public DartFile Absolute => new(System.IO.Path.GetFullPath(Path));
    public DartDirectory Parent => new(System.IO.Path.GetDirectoryName(Path) is { Length: > 0 } d ? d : ".");
    public bool ExistsSync() => File.Exists(Path);
    public Task<bool> Exists() => Task.FromResult(File.Exists(Path));
    public void CreateSync(bool recursive = false, bool exclusive = false) { if (recursive) Parent.CreateSync(true); if (!File.Exists(Path)) File.Create(Path).Dispose(); }
    public string ReadAsStringSync() => File.ReadAllText(Path, Utf8);
    public Task<string> ReadAsString() => File.ReadAllTextAsync(Path, Utf8);
    public DartList<string> ReadAsLinesSync() => DartList<string>.Of(File.ReadAllLines(Path, Utf8));
    public byte[] ReadAsBytesSync() => File.ReadAllBytes(Path);
    public Task<byte[]> ReadAsBytes() => File.ReadAllBytesAsync(Path);
    public void WriteAsStringSync(string s, DartFileMode mode = null, bool flush = false) { using var f = Open(mode, flush); f.Write(Utf8.GetBytes(s)); f.Flush(flush); }
    public void WriteAsBytesSync(byte[] b, DartFileMode mode = null, bool flush = false) { using var f = Open(mode, flush); f.Write(b); f.Flush(flush); }
    public void WriteAsBytesSync(IEnumerable<long> b, DartFileMode mode = null, bool flush = false) => WriteAsBytesSync(DartTyped.Uint8ListFromList(b), mode, flush);
    public async Task<DartFile> WriteAsString(string s, DartFileMode mode = null, bool flush = false) => await WriteAsBytes(Utf8.GetBytes(s), mode, flush);
    public async Task<DartFile> WriteAsBytes(byte[] b, DartFileMode mode = null, bool flush = false) { await using var f = Open(mode, flush); await f.WriteAsync(b); f.Flush(flush); return this; }
    FileStream Open(DartFileMode m, bool _) => new(Path, m == DartFileMode.Append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read);
    public void DeleteSync(bool recursive = false) { if (!File.Exists(Path)) throw new FileNotFoundException(Path); File.Delete(Path); }
    public Task<DartFile> Delete(bool recursive = false) { DeleteSync(); return Task.FromResult(this); }
    public DartFile RenameSync(string to) { File.Move(Path, to, true); return new(to); }
    public Task<DartFile> Rename(string to) => Task.FromResult(RenameSync(to));
    public DartFile CopySync(string to) { File.Copy(Path, to, true); return new(to); }
    public Task<DartFile> Copy(string to) => Task.FromResult(CopySync(to));
    public long LengthSync() => new FileInfo(Path).Length;
    public Task<long> Length() => Task.FromResult(LengthSync());
    public DartDateTime LastModifiedSync() => DartDateTime.FromMillisecondsSinceEpoch(new System.DateTimeOffset(File.GetLastWriteTimeUtc(Path)).ToUnixTimeMilliseconds());
}
public sealed class DartFileMode { public static readonly DartFileMode Append = new(), Write = new(), Read = new(), WriteOnlyAppend = Append; }
public sealed class DartDirectory(string path) : DartFileSystemEntity(path)
{
    public static DartDirectory SystemTemp => new(System.IO.Path.GetTempPath().TrimEnd('\\', '/'));
    public static DartDirectory Current => new(Directory.GetCurrentDirectory());
    public DartDirectory Absolute => new(System.IO.Path.GetFullPath(Path));
    public DartDirectory Parent => new(System.IO.Path.GetDirectoryName(Path) ?? Path);
    public bool ExistsSync() => Directory.Exists(Path);
    public Task<bool> Exists() => Task.FromResult(Directory.Exists(Path));
    public void CreateSync(bool recursive = false) => Directory.CreateDirectory(Path);
    public Task<DartDirectory> Create(bool recursive = false) { CreateSync(); return Task.FromResult(this); }
    public DartDirectory CreateTempSync(string prefix = "") { var d = System.IO.Path.Combine(Path, prefix + System.Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(d); return new(d); }
    public Task<DartDirectory> CreateTemp(string prefix = "") => Task.FromResult(CreateTempSync(prefix));
    public void DeleteSync(bool recursive = false) => Directory.Delete(Path, recursive);
    public Task<DartDirectory> Delete(bool recursive = false) { DeleteSync(recursive); return Task.FromResult(this); }
    public DartDirectory RenameSync(string to) { Directory.Move(Path, to); return new(to); }
    public DartList<DartFileSystemEntity> ListSync(bool recursive = false, bool followLinks = true)
    {
        var o = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly; var r = new DartList<DartFileSystemEntity>();
        foreach (var d in Directory.GetDirectories(Path, "*", o)) r.Add(new DartDirectory(d));
        foreach (var f in Directory.GetFiles(Path, "*", o)) r.Add(new DartFile(f));
        return r;
    }
}
public static class DartPlatform
{
    public static string PathSeparator => System.IO.Path.DirectorySeparatorChar.ToString();
    public static readonly DartMap<string, string> Environment = Env();
    static DartMap<string, string> Env() { var m = new DartMap<string, string>(); foreach (System.Collections.DictionaryEntry e in System.Environment.GetEnvironmentVariables()) m[(string)e.Key] = (string)e.Value; return m; }
    public static bool IsWindows => System.OperatingSystem.IsWindows(); public static bool IsLinux => System.OperatingSystem.IsLinux(); public static bool IsMacOS => System.OperatingSystem.IsMacOS(); public static bool IsAndroid => false; public static bool IsIOS => false;
    public static long NumberOfProcessors => System.Environment.ProcessorCount;
    public static string ResolvedExecutable => System.Environment.ProcessPath; public static string OperatingSystem => "windows"; public static string LocaleName => System.Globalization.CultureInfo.CurrentUICulture.Name;
    public static DartList<string> ExecutableArguments => new();
}

// ── JSON ──
public static class DartJson
{
    public static object Decode(string s) { try { var r = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(s)); r.Read(); var v = Read(ref r); if (r.Read()) throw new DartFormatException("Unexpected character", s); return v; } catch (JsonException e) { throw new DartFormatException(e.Message, s); } }
    static object Read(ref Utf8JsonReader r)
    {
        switch (r.TokenType)
        {
            case JsonTokenType.StartObject: { var m = new DartMap<string, object>(); while (r.Read() && r.TokenType != JsonTokenType.EndObject) { var k = r.GetString(); r.Read(); m[k] = Read(ref r); } return m; }
            case JsonTokenType.StartArray: { var l = new DartList<object>(); while (r.Read() && r.TokenType != JsonTokenType.EndArray) l.Add(Read(ref r)); return l; }
            case JsonTokenType.String: return r.GetString();
            case JsonTokenType.True: return true;
            case JsonTokenType.False: return false;
            case JsonTokenType.Null: return null;
            // Con punto o exponente es decimal; si no, entero (como Dart).
            default: var t = r.ValueSpan; if (System.MemoryExtensions.IndexOfAny(t, (byte)'.', (byte)'e', (byte)'E') < 0 && r.TryGetInt64(out var n)) return n; return r.GetDouble();
        }
    }
    public static string Encode(object v, System.Func<object, object> toEncodable = null) { var b = new System.Text.StringBuilder(); Write(b, v, null, ""); return b.ToString(); }
    internal static void Write(System.Text.StringBuilder b, object v, string tab, string at)
    {
        switch (v)
        {
            case null: b.Append("null"); return;
            case string s: Str(b, s); return;
            case bool or long: b.Append(D.S(v)); return;
            case int i: b.Append(i); return;
            case double d: if (double.IsNaN(d) || double.IsInfinity(d)) throw new DartError($"Converting object to an encodable object failed: {D.S(d)}"); b.Append(D.S(d)); return;
            case float f: b.Append(D.S(f)); return;
            case IDartMap m: { var any = false; b.Append('{'); foreach (var (k, x) in m.Pairs()) { if (any) b.Append(','); any = true; if (tab != null) b.Append('\n').Append(at).Append(tab); Str(b, (string)k); b.Append(tab != null ? ": " : ":"); Write(b, x, tab, at + tab); } if (any && tab != null) b.Append('\n').Append(at); b.Append('}'); return; }
            case System.Collections.IEnumerable e: { var any = false; b.Append('['); foreach (var x in e) { if (any) b.Append(','); any = true; if (tab != null) b.Append('\n').Append(at).Append(tab); Write(b, x, tab, at + tab); } if (any && tab != null) b.Append('\n').Append(at); b.Append(']'); return; }
            default: var j = v.GetType().GetMethod("ToJson", System.Type.EmptyTypes) ?? throw new DartError($"Converting object to an encodable object failed: {v}"); Write(b, j.Invoke(v, null), tab, at); return;
        }
    }
    static void Str(System.Text.StringBuilder b, string s)
    {
        b.Append('"');
        foreach (var c in s) switch (c) { case '"': b.Append("\\\""); break; case '\\': b.Append("\\\\"); break; case '\n': b.Append("\\n"); break; case '\r': b.Append("\\r"); break; case '\t': b.Append("\\t"); break; case '\b': b.Append("\\b"); break; case '\f': b.Append("\\f"); break; default: if (c < 32) b.Append($"\\u{(int)c:x4}"); else b.Append(c); break; }
        b.Append('"');
    }
}
public sealed class DartJsonEncoder(object toEncodable = null) { string _tab; public static DartJsonEncoder WithIndent(string t) => new() { _tab = t }; public string Convert(object v) { var b = new System.Text.StringBuilder(); DartJson.Write(b, v, _tab, ""); return b.ToString(); } }
public sealed class DartUtf8 { public static readonly DartUtf8 It = new(); public byte[] Encode(string s) => System.Text.Encoding.UTF8.GetBytes(s); public string Decode(byte[] b, bool allowMalformed = false) => System.Text.Encoding.UTF8.GetString(b); }
public sealed class DartBase64 { public static readonly DartBase64 It = new(); public string Encode(byte[] b) => System.Convert.ToBase64String(b); public byte[] Decode(string s) { try { return System.Convert.FromBase64String(s); } catch (System.FormatException e) { throw new DartFormatException(e.Message, s); } } }

// ── Trabajadores ──
/// <summary>Una fila de tareas en un hilo: lo que en Dart es el bucle de un isolate.</summary>
public sealed class DartLoop : System.Threading.SynchronizationContext
{
    readonly BlockingCollection<(System.Threading.SendOrPostCallback, object)> _q = [];
    public override void Post(System.Threading.SendOrPostCallback d, object s) { if (!_q.IsAddingCompleted) _q.Add((d, s)); }
    public override void Send(System.Threading.SendOrPostCallback d, object s) => d(s);
    public void Stop() => _q.CompleteAdding();
    public void Run() { foreach (var (d, s) in _q.GetConsumingEnumerable()) try { d(s); } catch (System.Exception e) { DartZone.Report(e); } }
    /// <summary>Corre una tarea con su fila hasta que termina (pruebas y herramientas).</summary>
    public static void RunSync(System.Func<Task> f)
    {
        var old = Current; var l = new DartLoop(); SetSynchronizationContext(l);
        try { var t = f(); t.ContinueWith(_ => l.Stop(), TaskScheduler.Default); l.Run(); t.GetAwaiter().GetResult(); }
        finally { SetSynchronizationContext(old); }
    }
}
public sealed class DartSendPort { internal System.Action<object> To; internal System.Threading.SynchronizationContext Loop; public void Send(object m) { if (Loop == null) System.Threading.ThreadPool.QueueUserWorkItem(_ => To?.Invoke(m)); else Loop.Post(_ => To?.Invoke(m), null); } }
public sealed class DartReceivePort : DartStream<object>
{
    public readonly DartSendPort SendPort;
    public DartReceivePort(string name = "") { SendPort = new() { Loop = System.Threading.SynchronizationContext.Current }; SendPort.To = m => { if (Subs.Count == 0) Waiting.Enqueue(m); else foreach (var s in Subs.ToArray()) s.F?.Invoke(m); }; }
    public void Close() { SendPort.To = null; foreach (var s in Subs.ToArray()) s.Done?.Invoke(); }
}
public sealed class DartRawReceivePort { public readonly DartSendPort SendPort; public System.Action<object> Handler; public DartRawReceivePort() => SendPort = new() { Loop = System.Threading.SynchronizationContext.Current, To = m => Handler?.Invoke(m) }; public void Close() => SendPort.To = null; }
public sealed class DartIsolate
{
    public static readonly long Immediate = 0, BeforeNextEvent = 1;
    DartLoop _l; public string DebugName;
    public static Task<DartIsolate> Spawn<T>(System.Action<T> f, T arg, bool paused = false, bool errorsAreFatal = true, DartSendPort onExit = null, DartSendPort onError = null, string debugName = null)
    {
        var i = new DartIsolate { _l = new(), DebugName = debugName };
        i._l.Post(_ => f(arg), null);
        var t = new System.Threading.Thread(() => { System.Threading.SynchronizationContext.SetSynchronizationContext(i._l); i._l.Run(); onExit?.Send(null); }, 16 << 20) { IsBackground = true, Name = debugName, Priority = System.Threading.ThreadPriority.BelowNormal };
        t.Start(); return Task.FromResult(i);
    }
    public static Task<DartIsolate> Spawn<T>(System.Func<T, Task> f, T arg, bool paused = false, bool errorsAreFatal = true, DartSendPort onExit = null, DartSendPort onError = null, string debugName = null) => Spawn<T>(x => { _ = f(x); }, arg, paused, errorsAreFatal, onExit, onError, debugName);
    public static Task<T> Run<T>(System.Func<T> f, string debugName = null) => Task.Run(f);
    public static Task<T> Run<T>(System.Func<Task<T>> f, string debugName = null) => Task.Run(f);
    public void Kill(long priority = 1) => _l.Stop();
}
/// <summary>Los hilos comparten memoria: "transferir" es pasar el arreglo.</summary>
public sealed class DartTransferableTypedData { System.Array _a; public static DartTransferableTypedData FromList(IEnumerable<object> l) { byte[] all = null; foreach (var x in l) { var b = x as byte[] ?? DartTyped.Bytes((System.Array)x); all = all == null ? b : [.. all, .. b]; } return new() { _a = all }; } public DartBuffer Materialize() => new((byte[])_a); }
public sealed class DartProcess { public static Task<DartProcess> Start(string exe, IEnumerable<string> args, string workingDirectory = null, DartMap<string, string> environment = null, DartProcessStartMode mode = null, bool runInShell = false) { var i = new System.Diagnostics.ProcessStartInfo(exe) { WorkingDirectory = workingDirectory ?? "", UseShellExecute = false }; if (exe == DartPlatform.ResolvedExecutable) i.ArgumentList.Add("--"); /* Godot separa con esto lo suyo de lo del juego */ foreach (var a in args) i.ArgumentList.Add(a); if (environment != null) foreach (var e in environment) i.Environment[e.Key] = e.Value; System.Diagnostics.Process.Start(i); return Task.FromResult(new DartProcess()); } }
public sealed class DartProcessStartMode { public static readonly DartProcessStartMode Detached = new(), Normal = new(); }
