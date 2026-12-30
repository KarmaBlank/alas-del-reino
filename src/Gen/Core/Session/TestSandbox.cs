// Traducido de core/session/test_sandbox.dart.
#nullable disable
namespace Worldloom.Core.Session;


/// <summary>
/// `--prueba` con un guardado aparte y desechable (`guia.md` §6).
///
/// Todos los guardados del juego viven bajo `%APPDATA%\alas_del_reino\`
/// y cada sistema arma su ruta con la variable `APPDATA`. Para que nada
/// de una partida de prueba (jugador, bases y piezas, cofres, granja,
/// agua, criaturas…) toque el guardado real, el juego se vuelve a lanzar
/// a sí mismo con `APPDATA` apuntando a una carpeta de prueba **nueva**
/// (se borra en cada arranque) y este proceso se cierra antes de abrir
/// la ventana. Solo se copian los ajustes (calidad, ave, cámara, música).
/// </summary>
public static partial class TestSandbox
{
    /// <summary>Marca del proceso ya aislado (evita relanzar sin fin).</summary>
    public const string Flag = "WORLDLOOM_PRUEBA";
    /// <summary>Los archivos del guardado real que pasan a la prueba (solo ajustes).</summary>
    public static readonly DartList<string> Copied = DartList<string>.Unmodifiable(new string[] { "ajustes.json" });

    /// <summary>
    /// La carpeta que hace de `APPDATA` en la prueba: junto a la real, una
    /// por jugador (`--jugador N`, para dos copias en esta PC).
    /// </summary>
    public static string RootFor(string appData, DartList<string> args)
    {
        long i = args.IndexOf("--jugador");
        long? n = (i >= 0 && i + 1 < args.Length) ? (long?)(DartInt.TryParse(args[i + 1])) : (long?)(null);
        string suffix = ((n is null) || (n.Value == 1)) ? "" : $"_{n.Value}";
        return $"{appData}{DartPlatform.PathSeparator}alas_del_reino_prueba{suffix}";
    }

    /// <summary>Si este proceso ya corre aislado.</summary>
    public static bool Isolated
    {
        get => DartPlatform.Environment[Flag] == "1";
    }

    /// <summary>
    /// Relanza el juego aislado. true: lanzó la copia y este proceso debe
    /// cerrarse. false: ya está aislado o no se pudo (sigue aquí; los
    /// guardados de la fase 3, criaturas, combate y guía igual se frenan
    /// con `TestMode`).
    /// </summary>
    public static async Task<bool> Relaunch(DartList<string> args)
    {
        if (Isolated || (!DartPlatform.IsWindows))
        {
            return false;
        }
        var real = DartPlatform.Environment["APPDATA"];
        if (real is null)
        {
            return false;
        }
        var sep = DartPlatform.PathSeparator;
        try
        {
            var root = new DartDirectory(RootFor(real, args));
            if (root.ExistsSync())
            {
                root.DeleteSync(recursive: true);
            }
            var game = new DartDirectory($"{root.Path}{sep}alas_del_reino");
            game.CreateSync(recursive: true);
            foreach (var name in Copied)
            {
                var f = new DartFile($"{real}{sep}alas_del_reino{sep}{name}");
                if (f.ExistsSync())
                {
                    f.CopySync($"{game.Path}{sep}{name}");
                }
            }
            await DartProcess.Start(DartPlatform.ResolvedExecutable, args, environment: new DartMap<string, string> { { "APPDATA", root.Path }, { Flag, "1" } }, mode: DartProcessStartMode.Detached);
            return true;
        }
        catch (System.Exception _)
        {
            return false;
        }
    }
}
