#nullable disable
using System.Collections.Generic;
using System.Linq;
namespace Worldloom.Features.Combat.Domain;

/// <summary>
/// Las flechas que se juegan distinto (`combate_v3.md` §4). Cambian qué pasa al
/// dar, no solo cuánto: los números van contra la normal.
/// </summary>
public sealed class ArrowKind
{
    public string Id { get; private init; }
    /// <summary>Lo que dice la barra junto a las que quedan.</summary>
    public string Short { get; private init; }
    public double Damage { get; private init; } = 1.0;
    public double Poise { get; private init; } = 1.0;
    public double Gravity { get; private init; } = 1.0;
    /// <summary>Contra cuerpos duros (roca, coraza).</summary>
    public double Hard { get; private init; } = 1.0;
    /// <summary>Sale encendida y se consume: no se recupera.</summary>
    public bool Fire { get; private init; }
    /// <summary>Suena donde cae y las salvajes van a ver (§4).</summary>
    public bool Whistle { get; private init; }

    public const string HeavyId = "flecha_pesada";
    public const string FireId = "flecha_fuego";
    public const string WhistleId = "flecha_silbadora";

    public static readonly ArrowKind Normal = new() { Id = CombatItems.Flecha, Short = "" };
    public static readonly ArrowKind Heavy = new() { Id = HeavyId, Short = "Pesada", Poise = 2.5, Gravity = 1.8, Hard = 1.35 };
    public static readonly ArrowKind Burning = new() { Id = FireId, Short = "Fuego", Damage = 0.8, Fire = true };
    public static readonly ArrowKind Whistling = new() { Id = WhistleId, Short = "Silbadora", Damage = 0.3, Poise = 0.3, Whistle = true };

    /// <summary>En el orden de la R.</summary>
    public static readonly IReadOnlyList<ArrowKind> All = new[] { Normal, Heavy, Burning, Whistling };

    /// <summary>La de [id]; lo desconocido (otra versión) es la normal.</summary>
    public static ArrowKind Of(string id) => Enumerable.FirstOrDefault(All, k => k.Id == id) ?? Normal;
    public int Index => this == Heavy ? 1 : this == Burning ? 2 : this == Whistling ? 3 : 0;

    /// <summary>La que sale: la elegida si queda; si no, la primera que haya (null: ninguna).</summary>
    public static ArrowKind Ready(string chosen, System.Func<string, long> count)
    {
        var want = Of(chosen);
        return count(want.Id) > 0 ? want : Enumerable.FirstOrDefault(All, k => count(k.Id) > 0);
    }

    /// <summary>La siguiente que se lleva encima, hacia [dir].</summary>
    public static ArrowKind Next(string chosen, long dir, System.Func<string, long> count)
    {
        var have = new List<ArrowKind>(Enumerable.Where(All, k => count(k.Id) > 0));
        if (have.Count == 0) return null;
        int at = have.IndexOf(Ready(chosen, count));
        int step = dir < 0 ? -1 : 1;
        return have[(at + step + have.Count) % have.Count];
    }
}

/// <summary>
/// Cómo se juega cada forma de arco (`combate_v3.md` §3). Los de siempre son el
/// largo: a tope atraviesa al primero y sigue. El corto tensa casi en la mitad y
/// deja moverse, con menos alcance y menos daño por flecha.
/// </summary>
public static class BowForm
{
    public const string Short = "arco_corto";
    public const string ShortCopper = "arco_corto_cobre";
    public const string ShortIron = "arco_corto_hierro";
    public const double ShortTime = 0.45;
    public const double ShortMove = 0.85;
    /// <summary>Soltar cuesta menos: se tira más seguido.</summary>
    public const double ShortRelease = 0.6;
    /// <summary>Su tamaño en la mano, contra el largo.</summary>
    public const double ShortSize = 0.72;
    /// <summary>Desde qué tensión atraviesa el largo, y con qué sigue.</summary>
    public const double PierceDraw = 0.95;
    public const double PierceDamage = 0.6;
    public const double PierceSpeed = 0.8;

    public static bool IsShort(string id) => id is Short or ShortCopper or ShortIron;
    public static double FullTime(string id) => IsShort(id) ? ShortTime : BowDraw.FullTime;
    public static double Move(string id) => IsShort(id) ? ShortMove : 0.55;
    public static double Release(string id) => IsShort(id) ? ShortRelease : 1.0;
    public static double Size(string id) => IsShort(id) ? ShortSize : 1.0;
    public static bool Pierces(string id, double draw) => !IsShort(id) && draw >= PierceDraw;
}
