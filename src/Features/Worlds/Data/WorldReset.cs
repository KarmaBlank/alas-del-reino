#nullable disable
using System.Collections.Generic;
using System.IO;
namespace Worldloom.Features.Worlds.Data;
using Path = System.IO.Path;

/// <summary>
/// Mundos nuevos para todos (`mundos.md` §9): la primera vez que se abre una
/// versión con otro [Round], las partidas de antes se apartan, enteras, en
/// `mundos_viejos\`. No se borra nada, y es todo o nada: si algo no se puede
/// mover, vuelve a su lugar y se prueba la próxima vez.
/// </summary>
public static class WorldReset
{
    /// <summary>Subirlo vuelve a empezar los mundos de todos los jugadores: solo si lo pide el dueño.</summary>
    public const int Round = 1;
    public const string Marker = "reinicio.json";
    public const string OldWorlds = "mundos_viejos";
    static readonly string[] Folders = ["mundos", "partidas", "visitas"];

    /// <summary>Lo de la máquina, que no es de ninguna partida.</summary>
    public static bool IsSettings(string file) =>
        file is "ajustes.json" or "notas.json" or Marker || file.StartsWith("coop", System.StringComparison.Ordinal);

    /// <summary>Aparta las partidas de [root] si falta hacerlo. True si había y se apartaron.</summary>
    public static bool Run(string root, System.DateTime now)
    {
        if (root is null) return false;
        var marker = Path.Combine(root, Marker);
        var moved = new List<(string From, string To)>();
        string into = null;
        try
        {
            if (Done(marker)) return false;
            Directory.CreateDirectory(root);
            into = Path.Combine(root, OldWorlds, now.ToString("yyyy-MM-dd_HHmmss", System.Globalization.CultureInfo.InvariantCulture));
            for (var n = 2; Directory.Exists(into); n++) into = into.Split('~')[0] + "~" + n;
            var files = new List<string>();
            foreach (var f in Directory.GetFiles(root, "*.json")) if (!IsSettings(Path.GetFileName(f))) files.Add(f);
            var folders = new List<string>();
            foreach (var d in Folders) if (Directory.Exists(Path.Combine(root, d))) folders.Add(Path.Combine(root, d));
            if (files.Count + folders.Count > 0) Directory.CreateDirectory(into);
            // Primero las carpetas: son las que pueden estar en uso.
            foreach (var from in folders) { var to = Path.Combine(into, Path.GetFileName(from)); Directory.Move(from, to); moved.Add((from, to)); }
            foreach (var from in files) { var to = Path.Combine(into, Path.GetFileName(from)); File.Move(from, to); moved.Add((from, to)); }
            File.WriteAllText(marker + ".tmp", $"{{\"vez\":{Round}}}");
            File.Move(marker + ".tmp", marker, overwrite: true);
            return moved.Count > 0;
        }
        catch (System.Exception)
        {
            for (var i = moved.Count - 1; i >= 0; i--)
                try
                {
                    var (from, to) = moved[i];
                    if (Directory.Exists(to)) Directory.Move(to, from); else File.Move(to, from);
                }
                catch (System.Exception) { }
            try { if (into != null && Directory.Exists(into)) Directory.Delete(into); } catch (System.Exception) { }
            return false;
        }
    }

    static bool Done(string marker)
    {
        if (!File.Exists(marker)) return false;
        var j = D.JsonDecode(File.ReadAllText(marker));
        return D.IsMap(j) && D.AsMap<object, object>(j)["vez"] is { } v && D.IsNum(v) && D.Whole(v) >= Round;
    }
}
