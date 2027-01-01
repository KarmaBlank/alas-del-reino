#nullable disable
namespace Worldloom.Features.Guide.Domain;

/// <summary>
/// Lo que el consejo necesita saber del juego ahora mismo (`guia.md`
/// §2). Lo arma la presentación.
/// </summary>
public partial class TipFacts
{
    /// <summary>Si llevas el objeto (en la barra o la mochila).</summary>
    public readonly System.Func<string, bool> Has;
    /// <summary>Lo que llevas en la mano.</summary>
    public readonly string Held;
    public readonly bool Fighting;
    public readonly bool Riding;
    public readonly bool Flying;
    public readonly bool Night;
    /// <summary>Vida, 0–1.</summary>
    public readonly double Health;
    public readonly long Bonded;
    public readonly long Bases;
    public readonly long Stations;
    public readonly long Villages;
    /// <summary>Criaturas y gente que trabajan en tus bases.</summary>
    public readonly long Workers;
    /// <summary>Los hilos que ya tienes (`santuarios_y_mazmorras.md` §3).</summary>
    public readonly ThreadPowers Powers;

    public TipFacts(System.Func<string, bool> has, string held = null, bool fighting = false, double health = 1.0, long bonded = 0, bool riding = false, bool flying = false, ThreadPowers powers = null, bool night = false, long bases = 0, long stations = 0, long villages = 0, long workers = 0)
    {
        powers ??= new ThreadPowers(0L);
        this.Has = has;
        this.Held = held;
        this.Fighting = fighting;
        this.Health = health;
        this.Bonded = bonded;
        this.Riding = riding;
        this.Flying = flying;
        this.Powers = powers;
        this.Night = night;
        this.Bases = bases;
        this.Stations = stations;
        this.Villages = villages;
        this.Workers = workers;
    }
}

/// <summary>
/// El consejo que se pide (`guia.md` §2.1): qué conviene hacer ahora, en una
/// frase, según lo que tienes. Como el Guía de Terraria: orienta y no lleva
/// de la mano. No sale solo; lo dicen los aldeanos y el panel de F1.
/// </summary>
public static class Advice
{
    /// <summary>De lo primero a lo último: vale la primera que aún no cumples.</summary>
    static readonly (System.Func<TipFacts, bool> Pending, string Text)[] All =
    [
        (f => f.Health < 0.4, "Tienes poca vida. Aléjate de la pelea y come algo para recuperarte."),
        (f => !Any(f, Axes) && !Any(f, Picks) && f.Bases == 0, "Recoge ramas, piedras y hierba para fabricar tus primeras herramientas."),
        (f => !Any(f, Picks), "Fabrica un pico para sacar minerales. Los que brillan en las cuevas son los mejores."),
        (f => f.Bases == 0 && !f.Has("martillo"), "Haz una fogata antes de la noche y un martillo para empezar a construir."),
        (f => f.Bases == 0 || f.Stations == 0, "Con el martillo en la mano, presiona Q para ver qué construir. Empieza por una mesa de trabajo: ahí haces armas y monturas."),
        (f => f.Bonded == 0, "Para domar una criatura, acércate despacio y dale su comida favorita."),
        (f => !Any(f, "lingote_cobre", "hacha_cobre", "pico_cobre", "lingote_hierro", "hacha_hierro", "pico_hierro"),
            "Busca cobre en las cuevas y fúndelo en un horno para mejorar tus herramientas."),
        (f => f.Powers.Glide <= 0 && f.Powers.Hook <= 0, "En los santuarios puedes conseguir nuevas formas de moverte, como planear."),
        (f => f.Workers == 0, "Construye un establo para que tus criaturas trabajen por ti. Las de fuego funden metal y las de tierra traen leña."),
        (f => !Any(f, "lingote_hierro", "hacha_hierro", "pico_hierro"), "El hierro está más profundo que el cobre. Necesitas un pico de cobre."),
    ];

    static readonly string[] Axes = ["hacha_piedra", "hacha_roca", "hacha_cobre", "hacha_hierro"];
    static readonly string[] Picks = ["pico_piedra", "pico_cobre", "pico_hierro"];

    public const string Free = "Ya sabes lo básico. Dicen que hay criaturas que nadie ha visto y que se puede vivir sobre los titanes.";

    static bool Any(TipFacts f, params string[] ids) => System.Array.Exists(ids, i => f.Has(i));

    public static string For(TipFacts f)
    {
        foreach (var a in All) if (a.Pending(f)) return a.Text;
        return Free;
    }
}
