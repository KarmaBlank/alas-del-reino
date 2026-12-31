#nullable disable
namespace Worldloom.Features.Farm.Domain;

/// <summary>Alguien que puede atender una estación: qué hace ahora y [Put] para ponerlo ahí (null: ya está).</summary>
public sealed record CrewMember(string Name, string Doing, System.Action Put);

/// <summary>Quién puede atender una estación y, si no hay nadie, qué falta (`estaciones.md` §4.1).</summary>
public sealed record CrewInfo(DartList<CrewMember> Members, string Missing);

/// <summary>El trabajo de una criatura en tu base, para su ficha (`inventario.md` §2.4).</summary>
public sealed record PalWork(
    /// <summary>El nombre de la base del establo (null: no hay establo).</summary>
    string Base,
    /// <summary>Vive en el establo (si no, anda contigo).</summary>
    bool Living,
    /// <summary>Lo que sabe hacer ahí, en frases.</summary>
    DartList<string> Knows,
    DartList<(string Id, string Label)> Tasks,
    string Task,
    System.Action Send,
    System.Action<string> Give);

/// <summary>Las frases de quién sabe qué (`granja.md` §9.1).</summary>
public static class CrewWords
{
    /// <summary>La tarea de una estación (null: solo la trabajas tú).</summary>
    public static FarmJob JobOf(StationOfRecipes s) =>
        s == StationOfRecipes.Workbench ? FarmJob.Bench
        : s == StationOfRecipes.Kiln ? FarmJob.Smelt
        : s == StationOfRecipes.Anvil ? FarmJob.Forge
        : s == StationOfRecipes.Loom ? FarmJob.Weave
        : s == StationOfRecipes.Woodpile ? FarmJob.Chop : null;

    /// <summary>Quién sabe [j]: qué criaturas y qué aldeano.</summary>
    public static string Who(FarmJob j) =>
        j == FarmJob.Bench ? "una criatura de planta o de tierra, o un aldeano carpintero"
        : j == FarmJob.Smelt ? "una criatura de fuego, o un aldeano herrero"
        : j == FarmJob.Forge ? "una criatura de piedra, una grande de fuego, o un aldeano herrero"
        : j == FarmJob.Weave ? "una criatura de planta o de viento, o un aldeano tejedor"
        : j == FarmJob.Chop ? "una criatura de tierra, de piedra o grande, o un aldeano con un hacha en el cofre"
        : null;

    /// <summary>Lo que falta para que alguien la atienda.</summary>
    public static string Missing(FarmJob j, bool stable)
    {
        if (j is null) return "Esta la trabajas tú: avanza mientras estás aquí.";
        var how = stable ? "Mándala al establo desde la mochila, en Criaturas." : "Las criaturas trabajan si hay un establo en la base: se construye con el martillo, en Estaciones.";
        return $"Avanza mientras estás aquí. También puede atenderla {Who(j)}. {how}";
    }
}
