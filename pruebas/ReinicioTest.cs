#nullable disable
using System.IO;
using System.Linq;
using Worldloom.Features.Worlds.Data;
namespace Worldloom.Test;
using Path = System.IO.Path;
using FileStream = System.IO.FileStream;

/// <summary>Mundos nuevos para todos, una vez y sin borrar nada (`mundos.md` §9).</summary>
public static partial class ReinicioTestLib
{
    static readonly System.DateTime Now = new(2026, 12, 31, 20, 0, 0);

    static string Played()
    {
        var root = Path.Combine(Path.GetTempPath(), "wl_reinicio_" + System.Guid.NewGuid().ToString("N"));
        foreach (var f in new[] { "ajustes.json", "coop.json", "coop_2.json", "notas.json", "mundos.json", "jugador.json", "criaturas.json", "identidad.json", "mundos/42/bases.json", "partidas/m1/jugador.json", "visitas/x/jugador.json" })
        {
            var p = Path.Combine(root, f); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, "dato " + f);
        }
        return root;
    }

    static string[] All(string root) => [.. Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).OrderBy(x => x, System.StringComparer.Ordinal)];

    public static void MainOf()
    {
        Comprobar.Test("aparta las partidas enteras, deja los ajustes y no lo hace dos veces", () =>
        {
            var root = Played();
            Comprobar.Expect(WorldReset.Run(root, Now), Comprobar.IsTrue);
            const string old = "mundos_viejos/2026-12-31_200000/";
            Comprobar.Expect(string.Join(" ", All(root)), "ajustes.json coop.json coop_2.json " + string.Join(" ", new[] { "criaturas.json", "identidad.json", "jugador.json", "mundos.json", "mundos/42/bases.json", "partidas/m1/jugador.json", "visitas/x/jugador.json" }.Select(f => old + f)) + " notas.json reinicio.json");
            Comprobar.Expect(File.ReadAllText(Path.Combine(root, old + "partidas/m1/jugador.json")), "dato partidas/m1/jugador.json");
            File.WriteAllText(Path.Combine(root, "mundos.json"), "nuevo");
            Comprobar.Expect(WorldReset.Run(root, Now.AddDays(1)), Comprobar.IsFalse);
            Comprobar.Expect(File.ReadAllText(Path.Combine(root, "mundos.json")), "nuevo");
            Directory.Delete(root, true);
        });
        Comprobar.Test("si algo está en uso, todo vuelve a su lugar y se reintenta", () =>
        {
            var root = Played(); var before = All(root);
            using (new FileStream(Path.Combine(root, "jugador.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Comprobar.Expect(WorldReset.Run(root, Now), Comprobar.IsFalse);
            Comprobar.Expect(string.Join(" ", All(root)), string.Join(" ", before));
            Comprobar.Expect(WorldReset.Run(root, Now), Comprobar.IsTrue);
            Directory.Delete(root, true);
        });
        Comprobar.Test("quien juega por primera vez no nota nada y queda marcado", () =>
        {
            var root = Path.Combine(Path.GetTempPath(), "wl_reinicio_" + System.Guid.NewGuid().ToString("N"));
            Comprobar.Expect(WorldReset.Run(root, Now), Comprobar.IsFalse);
            Comprobar.Expect(string.Join(" ", All(root)), "reinicio.json");
            Comprobar.Expect(Directory.Exists(Path.Combine(root, "mundos_viejos")), Comprobar.IsFalse);
            Directory.Delete(root, true);
        });
    }
}
