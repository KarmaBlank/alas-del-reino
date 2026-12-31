// Traducido de features/combat/domain/mount_controls.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Qué hace cada tecla montado, para que se lea en pantalla (§9.1). Dart
/// puro.
/// </summary>
public static partial class MountControls
{

    /// <summary>
    /// Las teclas de la pelea montada. [rider]: el arma del jinete manda el
    /// clic ('arco', 'hechizo', 'tajo' o null: la montura); [basic],
    /// [second] y [charged]: los nombres de las técnicas de la montura
    /// (null si no sabe); [basicLeft]/[basicFull] y [secondLeft]/
    /// [secondFull]: sus recargas (s); [charge]: la carga de Q (0–1).
    /// </summary>
    public static DartList<(string Key, string Label, double Ready)> Slots(string rider = null, string basic = null, string second = null, string charged = null, double basicLeft = 0.0, double basicFull = 1.0, double secondLeft = 0.0, double secondFull = 1.0, double charge = 0.0)
    {
        double left(double l, double full)
        {
            return (full <= 0L) ? 1.0 : D.Clamp((double)(1L - (l / full)), 0.0, 1.0);
        }
        bool ranged = (rider == "arco") || (rider == "hechizo");
        return D.Build(new DartList<(string Key, string Label, double Ready)>(), l1_ =>
        {
            l1_.Add((Key: "Clic", Label: ((string)(rider switch
            {
                "arco" => "Tu arco",
                "hechizo" => "Tu hechizo",
                "tajo" => "Tu tajo",
                _ => basic ?? "Sin técnica",
            })), Ready: (rider is not null) ? 1.0 : left(basicLeft, basicFull)));
            if (ranged)
            {
                l1_.Add((Key: "Clic der.", Label: (rider == "arco") ? "Apuntar" : "Barrera", Ready: 1.0));
            }
            else
            {
                if (second is not null)
                {
                    l1_.Add((Key: "Clic der.", Label: second, Ready: left(secondLeft, secondFull)));
                }
            }
            if (charged is not null)
            {
                l1_.Add((Key: "Z", Label: charged, Ready: D.Clamp((double)charge, 0.0, 1.0)));
            }
            l1_.Add((Key: "Ctrl", Label: "Esquiva", Ready: 1.0));
        });
    }

    /// <summary>
    /// Cómo se mueve la montura con [move] y la técnica de tipo [kind]:
    /// la básica muerde, la de área pisa, la de golpe se encabrita y la
    /// embestida embiste.
    /// </summary>
    public static MountStrikeKind StrikeFor(MountMove move, TechniqueKind kind)
    {
        return ((MountStrikeKind)(kind switch
        {
            var c3_ when c3_ == TechniqueKind.Area => MountStrikeKind.Stomp,
            var c4_ when c4_ == TechniqueKind.Charge => MountStrikeKind.Ram,
            var c5_ when (c5_ == TechniqueKind.Strike || c5_ == TechniqueKind.AtPlayer) => (move == MountMove.Basic) ? MountStrikeKind.Bite : MountStrikeKind.Shot,
            _ => (move == MountMove.Charged) ? MountStrikeKind.Ram : MountStrikeKind.Bite,
        }));
    }

    /// <summary>El sacudón de cámara de cada golpe (rad: giro, cabeceo).</summary>
    public static (double, double) KickFor(MountStrikeKind k)
    {
        return (((double, double))(k switch
        {
            var c7_ when c7_ == MountStrikeKind.Bite => (0.0, 0.015),
            var c8_ when c8_ == MountStrikeKind.Shot => (0.0, 0.02),
            var c9_ when c9_ == MountStrikeKind.Stomp => (0.0, 0.035),
            var c10_ when c10_ == MountStrikeKind.Ram => (0.0, 0.04),
        }));
    }
}
