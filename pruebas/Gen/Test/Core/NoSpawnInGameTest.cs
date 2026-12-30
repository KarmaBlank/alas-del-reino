// Traducido de test/core/no_spawn_in_game_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class NoSpawnInGameTestLib
{
    /// <summary>
    /// Regla de `rendimiento.md` §9.6.2: en pleno juego no se crea ningún
    /// isolate (`compute`, `Isolate.run`); el trabajo va a `WorkerPool`.
    /// Crear uno congela la UI ~100 ms en Windows.
    ///
    /// Solo se permiten donde corren una vez, en la pantalla de carga o en
    /// herramientas aparte. Cada excepción dice por qué.
    /// </summary>
    public static readonly DartSet<string> _allowed = DartSet<string>.Of(new string[] { "lib/features/planet/data/atlas_loader.dart", "lib/features/planet/presentation/planet_renderer.dart:load", "lib/features/race/presentation/track_controller.dart:load", "lib/features/villages/presentation/arena_controller.dart", "lib/features/villages/presentation/village_controller.dart:plan", "lib/features/scenery/presentation/scenery_renderer.dart", "lib/features/voxels/presentation/voxel_lab_page.dart", "lib/features/voxels/presentation/voxel_renderer.dart" });
    public static readonly DartRegExp _spawn = new DartRegExp("\\bcompute\\(|Isolate\\.run\\(");

    public static void MainOf()
    {
        Comprobar.Test("nada de compute ni Isolate.run en pleno juego", () =>
        {
            DartList<string> offenders = new DartList<string>();
            foreach (var f in new DartDirectory("lib").ListSync(recursive: true))
            {
                if ((!(f is DartFile)) || (!DartString.EndsWith(((DartFile)f).Path, ".dart")))
                {
                    continue;
                }
                var path = DartString.ReplaceAll(((DartFile)f).Path, "\\", "/");
                if (DartString.EndsWith(path, "core/workers/worker_pool.dart"))
                {
                    continue;
                }
                var lines = ((DartFile)f).ReadAsLinesSync();
                for (long i = 0; i < lines.Length; i++)
                {
                    var l = lines[i];
                    if (DartString.StartsWith(DartString.TrimLeft(l), "//") || (!NoSpawnInGameTestLib._spawn.HasMatch(l)))
                    {
                        continue;
                    }
                    if (NoSpawnInGameTestLib._allowed.Contains(path) || NoSpawnInGameTestLib._allowed.Contains($"{path}:{NoSpawnInGameTestLib._site(lines, i)}"))
                    {
                        continue;
                    }
                    offenders.Add($"{path}:{i + 1}: {DartString.Trim(l)}");
                }
            }
            Comprobar.Expect(offenders, Comprobar.IsEmpty, reason: "Usá WorkerPool.shared (trozos) o WorkerPool.heavy (lento).");
        });
    }

    /// <summary>
    /// Nombre de la función que contiene la línea [i] (la última
    /// declaración que empieza en la columna 0 o 2), para permitir solo el
    /// sitio de carga de un archivo que también trabaja en pleno juego.
    /// </summary>
    public static string _site(DartList<string> lines, long i)
    {
        var decl = new DartRegExp("^ {0,2}(?:static )?(?:Future<[^>]*>|void|\\w[\\w<>?, ]*) (_?\\w+)\\(");
        for (long j = i; j >= 0; j--)
        {
            var m = decl.FirstMatch(lines[j]);
            if (m is not null)
            {
                var name = m.Group(1L);
                return DartString.StartsWith(name, "_") ? DartString.Substring(name, 1L) : name;
            }
        }
        return "";
    }
}
