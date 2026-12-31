#nullable disable
namespace Worldloom.Features.Villages.Domain;

public enum FolkEars { Round, Long, Fin, Fluffy }
public enum FolkCrown { None, StrawHat, Branches, Crest, Plumes, Horns, Mushroom }
public enum FolkMantle { None, Kerchief, Stones, Leaves, Shells, Feathers }
public enum FolkTail { None, Fin, Long }
/// <summary>Vestuario: túnica y pantalón, vestido largo o anciano con bastón.</summary>
public enum FolkDress { Tunic, Gown, Elder }

/// <summary>
/// El cuerpo de una raza (`aldeas_y_liga.md` §18.1). Sale de la raza: la
/// misma semilla da siempre la misma gente.
/// </summary>
public sealed record FolkForm
{
    public long Skin;
    /// <summary>Alto y ancho de la raza (§14.1).</summary>
    public double Tall = 1, Wide = 1;
    /// <summary>Tamaño de la cabeza y qué parte de lo que queda son piernas.</summary>
    public double Head = 1, LegShare = 0.5;
    public FolkEars Ears;
    public FolkCrown Crown;
    public FolkMantle Mantle;
    public FolkTail Tail;
    public bool Beard, Muzzle, Barefoot, Gills, Freckles;
    /// <summary>Largo de la nariz (1: la del viajero).</summary>
    public double Nose = 1;
    /// <summary>Color del pelo y de los ojos (0xRRGGBB).</summary>
    public long Hair = 0x5a3a22, Eyes = 0x4a6a4a;
    /// <summary>Color de lo propio: hojas, plumas, aletas, cuernos.</summary>
    public long Accent = 0xd9b45a;

    /// <summary>La forma de la raza [id] de la lista de su mundo.</summary>
    public static FolkForm Of(FolkRoster roster, long id)
    {
        var f = roster[id];
        var b = new FolkForm { Skin = f.Skin, Tall = f.Height, Wide = f.Girth };
        if (f.Base)
        {
            if (f.Home == FolkHome.Mountains)
                return b with { Head = 1.14, LegShare = 0.4, Mantle = FolkMantle.Stones, Beard = true, Nose = 2.1, Hair = 0xa8502a, Eyes = 0x5a4632, Accent = 0x8d8a84 };
            if (f.Home == FolkHome.Forest)
                return b with { Head = 0.96, LegShare = 0.54, Ears = FolkEars.Long, Crown = FolkCrown.Branches, Mantle = FolkMantle.Leaves, Hair = 0x6f7a3a, Eyes = 0x5c8a3c, Accent = 0x6d9a3e };
            if (f.Home == FolkHome.Coast)
                return b with { LegShare = 0.48, Ears = FolkEars.Fin, Crown = FolkCrown.Crest, Mantle = FolkMantle.Shells, Tail = FolkTail.Fin, Gills = true, Barefoot = true, Nose = 0.6, Hair = 0x234f5e, Eyes = 0xd9a441, Accent = 0x2f8f94 };
            if (f.Home == FolkHome.Peaks)
                return b with { Head = 0.98, LegShare = 0.51, Crown = FolkCrown.Plumes, Mantle = FolkMantle.Feathers, Nose = 1.2, Hair = 0xd8d2c4, Eyes = 0x7fb4d8, Accent = 0x8fb0cf };
            return b with { Crown = FolkCrown.StrawHat, Mantle = FolkMantle.Kerchief, Freckles = true, Accent = 0xd9b45a };
        }
        // Raras y extintas: el turno entre ellas reparte rasgos sin repetir.
        long turn = 0;
        foreach (var o in roster.All) { if (o.Id == id) break; if (!o.Base) turn++; }
        var first = roster.All.FirstWhere((Folk o) => !o.Base);
        var rng = new DartRandom(first.Skin + Stable(first.Name));
        long a = rng.NextInt(4), t = rng.NextInt(3), m = rng.NextInt(3), c = rng.NextInt(6);
        var own = new DartRandom(f.Skin * 31 + Stable(f.Name));
        long[] hair = [0x3a2c26, 0xc9c2b4, 0x8a4a2c, 0x4a3f5e, 0xb98f4a], accents = [0xc85a3a, 0x7a5aa0, 0x3f8f86, 0xd9a23f, 0x5a7f3a, 0xb0567a];
        var kind = (a + turn) % 4;
        b = b with
        {
            Head = 0.95 + own.NextDouble() * 0.25, LegShare = 0.42 + own.NextDouble() * 0.12, Nose = 0.6 + own.NextDouble(),
            Hair = hair[own.NextInt(hair.Length)], Accent = accents[(c + turn) % accents.Length], Eyes = accents[(c + turn + 3) % accents.Length],
            Mantle = ((m + turn) % 3) switch { 0 => FolkMantle.Kerchief, 1 => FolkMantle.Feathers, _ => FolkMantle.Leaves },
            Tail = ((t + turn) % 3) switch { 0 => FolkTail.Long, 1 => FolkTail.None, _ => FolkTail.Fin },
        };
        return kind switch
        {
            0 => b with { Ears = FolkEars.Fluffy, Muzzle = true, Tail = FolkTail.Long },
            1 => b with { Crown = FolkCrown.Horns, Ears = FolkEars.Long },
            2 => b with { Crown = FolkCrown.Mushroom, Freckles = true, Beard = true },
            _ => b with { Crown = FolkCrown.Horns, Ears = FolkEars.Fluffy, Beard = true },
        };
    }

    /// <summary>Con qué se viste [p]: el sabio, de anciano; los demás, por su id.</summary>
    public static FolkDress DressOf(string id, bool sage) =>
        sage ? FolkDress.Elder : (Stable(id) >> 3 & 1) == 0 ? FolkDress.Tunic : FolkDress.Gown;

    /// <summary>Un número fijo por texto (el de C# cambia en cada partida).</summary>
    public static long Stable(string s)
    {
        var h = 2166136261u;
        foreach (var c in s) h = (h ^ c) * 16777619u;
        return (h ^ h >> 15) % 100003;
    }
}
