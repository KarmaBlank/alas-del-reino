// Traducido de features/interaction/domain/interact_rule.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Domain;


/// <summary>
/// Qué hace la E (`recursos.md` §5.1, `mount.md` §15). El aviso de abajo
/// y la tecla usan esta misma regla: lo que dice el aviso es lo que hace
/// la E; si la E no puede hacer nada, no sale aviso de E.
///
/// Montar no tiene regla aparte por cercanía (`mount.md` §15.7): el ave y
/// la compañera son objetivos más, y solo se montan si están bajo el
/// punto de mira ([focus]).
/// </summary>
public sealed partial class InteractChoice : DartEnum
{
    /// <summary>Lo que tienes enfrente y al alcance de la fase 3 (talar, recoger…).</summary>
    public static readonly InteractChoice Target = new("target", 0);
    /// <summary>
    /// El objetivo de otro sistema bajo el punto de mira, al alcance (su
    /// acción; montar el ave o la compañera es una de estas).
    /// </summary>
    public static readonly InteractChoice Focus = new("focus", 1);
    /// <summary>
    /// Algo delante pero lejos («acércate»): la E no hace nada, y tampoco
    /// llama al ave (`mount.md` §15).
    /// </summary>
    public static readonly InteractChoice Approach = new("approach", 2);
    /// <summary>Nada a mano: la E llama al ave si está lejos (o no hace nada).</summary>
    public static readonly InteractChoice Call = new("call", 3);

    public static readonly DartList<InteractChoice> Values = DartList<InteractChoice>.Unmodifiable(new InteractChoice[] { Target, Focus, Approach, Call });

    private InteractChoice(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
public static partial class InteractRuleLib
{

    /// <summary>
    /// La regla, en orden: lo de enfrente al alcance, luego «acércate»,
    /// luego llamar.
    /// </summary>
    public static InteractChoice InteractChoiceOf(bool hasTarget, bool hasFocus, bool focusInReach)
    {
        if (hasTarget)
        {
            return InteractChoice.Target;
        }
        if (hasFocus && focusInReach)
        {
            return InteractChoice.Focus;
        }
        if (hasFocus)
        {
            return InteractChoice.Approach;
        }
        return InteractChoice.Call;
    }
}
