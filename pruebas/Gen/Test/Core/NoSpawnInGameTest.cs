#nullable disable
namespace Worldloom.Test.Core;

/// <summary>
/// Regla de `rendimiento.md` §9.6.2: el trabajo de fondo va a `WorkerPool`, que no
/// le quita núcleos al dibujo. Tareas sueltas, solo en los archivos de la lista.
/// </summary>
public static partial class NoSpawnInGameTestLib
{
    static readonly System.Collections.Generic.HashSet<string> _allowed =
    [
        // La capa que las define.
        "src/Dart/Io.cs", "src/Interfaz/Avisos.cs",
        // Una vez, en la carga.
        "src/Gen/Features/Planet/Data/AtlasLoader.cs", "src/Gen/Features/Villages/Presentation/VillageController.cs", "src/Features/Sky/Domain/CloudPuffs.cs",
        // Al conectarse o salir; y las fotos de prueba.
        "src/Features/Coop/Data/WebrtcNative.cs", "src/Godot/Juego.cs", "src/Godot/Sonda.cs",
        // El laboratorio de voxels, que no es el juego.
        "src/Gen/Features/Voxels/Presentation/VoxelLabPage.cs",
        // Una sola a la vez: el tallo del árbol que se tala y la hierba al cambiar su densidad.
        "src/Gen/Features/Scenery/Presentation/TreeCutView.cs", "src/Gen/Features/Vegetation/Presentation/GrassTilesRenderer.cs",
    ];

    public static void MainOf()
    {
        Comprobar.Test("nada de tareas sueltas en pleno juego", () =>
        {
            var spawn = new System.Text.RegularExpressions.Regex(@"\bTask\.Run\(|\bDartIsolate\.Run\(|\bCompute(<[^>]*>)?\(");
            var files = System.IO.Directory.GetFiles("src", "*.cs", System.IO.SearchOption.AllDirectories);
            Comprobar.Expect((long)files.Length, Comprobar.GreaterThan(500L));
            DartList<string> offenders = new DartList<string>();
            foreach (var f in files)
            {
                var path = f.Replace('\\', '/');
                if (_allowed.Contains(path)) continue;
                var lines = System.IO.File.ReadAllLines(f);
                for (var i = 0; i < lines.Length; i++)
                    if (!lines[i].TrimStart().StartsWith("//") && spawn.IsMatch(lines[i])) offenders.Add($"{path}:{i + 1}: {lines[i].Trim()}");
            }
            Comprobar.Expect(offenders, Comprobar.IsEmpty, reason: "Usa WorkerPool.Shared (trozos) o WorkerPool.Heavy (lento).");
        });
    }
}
