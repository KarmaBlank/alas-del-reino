// Traducido de features/villages/domain/chatter.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Lo que la gente dice sola, en voz alta, cuando pasas cerca
/// (`aldeas_y_liga.md` §14.4). Una línea corta por vez; nunca la misma
/// dos veces seguidas.
/// </summary>
public partial class VillageChatter
{

    /// <summary>Las líneas posibles de [p] en [v] a la hora [hour].</summary>
    public static DartList<string> Lines(Village v, Villager p, Folk folk, double hour)
    {
        bool night = hour >= 21L || hour < 6L;
        bool dusk = hour >= 18L && hour < 21L;
        var @out = D.Build(new DartList<string>(), l1_ =>
        {
            if (night)
            {
                l1_.Add("Shh… ya casi todos duermen.");
            }
            else
            {
                if (dusk)
                {
                    l1_.Add("¡Qué lindo atardecer!");
                }
                else
                {
                    if (hour < 11L)
                    {
                        l1_.Add("¡Buen día, viajero!");
                    }
                    else
                    {
                        l1_.Add("¡Buenas tardes!");
                    }
                }
            }
            l1_.Add(((string)(p.Role switch
            {
                var c2_ when c2_ == VillagerRole.Trader => "¡Cambio, cambio! Traigan lo que tengan.",
                var c3_ when c3_ == VillagerRole.Sage => $"Los {folk.Name} somos {folk.Trait}.",
                var c4_ when c4_ == VillagerRole.Trainer => "¿Tu criatura pelea? La mía está lista.",
                var c5_ when c5_ == VillagerRole.Master => "Que venga quien quiera la insignia.",
                var c6_ when c6_ == VillagerRole.Neighbor && p.Night => "Todo tranquilo por aquí.",
                var c7_ when c7_ == VillagerRole.Neighbor && (dusk || night) => "Hoy rindió el trabajo.",
                var c8_ when c8_ == VillagerRole.Neighbor => "Hay que terminar antes de que caiga el sol.",
            })));
            l1_.Add($"Aquí en {v.Name} {folk.Custom}.");
            l1_.AddAll(v.Rumors);
        });
        return @out;
    }

    /// <summary>La línea siguiente: elige con [salt] sin repetir [last].</summary>
    public static string Pick(DartList<string> lines, long salt, string last)
    {
        if (lines.IsEmpty)
        {
            return "";
        }
        long i = D.Mod(System.Math.Abs(salt), lines.Length);
        if (lines.Length > 1 && (lines[i] == last))
        {
            i = D.Mod((i + 1), lines.Length);
        }
        return lines[i];
    }
}
