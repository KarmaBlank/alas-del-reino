#nullable disable
namespace Worldloom.Features.Worlds.Domain;

/// <summary>
/// El identificador de un mundo para el coop (`coop.md` §9.2): 32 letras
/// hexadecimales al azar, sin nada de la PC ni de la partida.
/// </summary>
public static class WorldIdentity
{
    public const int Length = 32;

    public static string New() => System.Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(Length / 2));

    /// <summary>Si [id] se puede usar como carpeta: llega por la red.</summary>
    public static bool IsValid(string id)
    {
        if (id is null || id.Length != Length) return false;
        foreach (var c in id)
        {
            if (c is not ((>= '0' and <= '9') or (>= 'a' and <= 'f'))) return false;
        }
        return true;
    }
}

/// <summary>El mundo de un amigo en el que se está de visita.</summary>
public sealed record WorldVisit(string Id, long Seed, global::Worldloom.Features.Creatures.Domain.CodexMode Codex, long Terrain = 1);
