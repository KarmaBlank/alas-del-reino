#nullable disable
using System.Diagnostics;
namespace Worldloom.Pruebas;
using System.Linq;

/// <summary>
/// `Pruebas [filtro] [-j N]`: cada archivo en su proceso, como en Dart (nadie
/// comparte sus datos fijos). `Pruebas --uno Clase [texto]` corre uno.
/// </summary>
public static class Runner
{
    public static int Main(string[] a)
    {
        if (a.Length > 1 && a[0] == "--uno") return One(a[1], a.Length > 2 ? a[2] : null);
        if (a.Length > 0 && a[0] == "--rtc") { var r = 1; DartLoop.RunSync(async () => r = await Conexion.Run(a.Length > 1)); return r; }
        if (a.Length > 2 && a[0] == "--sala") { var r = 1; DartLoop.RunSync(async () => r = await Sala.Run(a)); return r; }
        if (a.Length > 0 && a[0] == "--hilos") return Hilos.Run();
        if (a.Length > 0 && a[0] == "--animales") return RevisionAnimales.Run();
        if (a.Length > 0 && a[0] == "--uniones") return RevisionUniones.Run();
        if (a.Length > 0 && a[0] == "--troncos") return RevisionTroncos.Run();
        if (a.Length > 0 && a[0] == "--titanes") return RevisionTitanes.Run();
        if (a.Length > 1 && a[0] == "--copas") return RevisionCopas.Run(a);
        if (a.Length > 1 && a[0] == "--cuevas") return RevisionCuevas.Correr(a);
        if (a.Length > 0 && a[0] == "--voxeles") return MedirVoxeles.Run(a.Length > 1 ? a[1] : "gruta");
        if (a.Length > 1 && a[0] == "--icono") return IconoPlaneta.Run(a);
        var jobs = 6; var filter = "";
        for (var i = 0; i < a.Length; i++) if (a[i] == "-j") jobs = int.Parse(a[++i]); else filter = a[i];
        var all = typeof(Runner).Assembly.GetTypes().Where(t => t.Name.EndsWith("TestLib") && t.GetMethod("MainOf") != null && t.FullName.Contains(filter, System.StringComparison.OrdinalIgnoreCase)).Select(t => t.FullName).ToList();
        int ok = 0, bad = 0, skip = 0, dead = 0; var sw = Stopwatch.StartNew(); var gate = new object(); var slow = new List<(double, string)>();
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(all, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = jobs }, name =>
        {
            var t = Stopwatch.StartNew();
            var i = new ProcessStartInfo(System.Environment.ProcessPath, new[] { "--uno", name }) { RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8, WorkingDirectory = System.Environment.CurrentDirectory };
            using var p = Process.Start(i);
            p.PriorityClass = ProcessPriorityClass.BelowNormal;
            var err = p.StandardError.ReadToEndAsync(); var read = p.StandardOutput.ReadToEndAsync();
            var late = !p.WaitForExit(900000);
            if (late) p.Kill(true);
            var text = read.Result; var last = text.TrimEnd().Split('\n').Last().Trim();
            lock (gate)
            {
                slow.Add((t.Elapsed.TotalSeconds, name));
                var n = last.StartsWith("=") ? last[1..].Split(' ').Select(int.Parse).ToArray() : null;
                if (n == null) { dead++; System.Console.WriteLine($"{name}: {(late ? "MÁS DE 900 s" : "SE CAYÓ")} {string.Join(" | ", err.Result.Split('\n').Take(4)).Trim()}"); System.Console.Write(string.Join("\n", text.Split('\n').TakeLast(3))); return; }
                ok += n[0]; bad += n[1]; skip += n[2];
                if (n[1] > 0) System.Console.WriteLine($"{name}: {n[1]} mal\n{text[..text.LastIndexOf('=')].TrimEnd()}");
            }
        });
        System.Console.WriteLine($"{all.Count} archivos: {ok} bien, {bad} mal, {skip} saltadas, {dead} archivos caídos, {sw.Elapsed.TotalSeconds:0} s");
        foreach (var (s, n) in slow.OrderByDescending(x => x.Item1).Take(5)) System.Console.WriteLine($"  {s:0.0} s {n}");
        return bad + dead > 0 ? 1 : 0;
    }

    static int One(string name, string only)
    {
        System.Console.OutputEncoding = System.Text.Encoding.UTF8;
        var r = (0, 0, 0);
        var th = new System.Threading.Thread(() => DartLoop.RunSync(async () =>
        {
            var m = typeof(Runner).Assembly.GetType(name).GetMethod("MainOf");
            if (m.Invoke(null, null) is Task t) await t;
            r = await Comprobar.Run(Comprobar.Now, only);
        }), 64 << 20);
        th.Start(); th.Join();
        System.Console.WriteLine($"={r.Item1} {r.Item2} {r.Item3}");
        System.Console.Out.Flush();
        System.Environment.Exit(r.Item2 > 0 ? 1 : 0);
        return 0;
    }
}
