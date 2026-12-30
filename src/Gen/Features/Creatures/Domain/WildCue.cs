// Traducido de features/creatures/domain/wild_cue.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Lo que se ve mientras aguantas a una salvaje (`doma_ganada.md` §4):
/// hacia dónde inclinarse, cuánto falta y cómo vas. Redondeado, para que
/// la pantalla se rehaga solo si cambia a la vista.
/// </summary>
public partial class WildCue
{
    /// <summary>El tirón que avisa o que da ahora (null: descansa).</summary>
    public readonly global::Worldloom.Features.Creatures.Domain.Buck Buck;
    public readonly bool Pulling;
    /// <summary>Lo que falta para el tirón: 1 recién avisa, 0 ya tira.</summary>
    public readonly double Lead;
    /// <summary>Te estás inclinando bien.</summary>
    public readonly bool Leaning;
    public readonly double Grip;
    public readonly double Calm;
    public readonly bool WeakReins;
    /// <summary>«Frena» es hundirse o picar.</summary>
    public readonly bool Dives;

    public WildCue(global::Worldloom.Features.Creatures.Domain.Buck buck, bool pulling, double lead, bool leaning, double grip, double calm, bool weakReins, bool dives = false)
    {
        this.Buck = buck;
        this.Pulling = pulling;
        this.Lead = lead;
        this.Leaning = leaning;
        this.Grip = grip;
        this.Calm = calm;
        this.WeakReins = weakReins;
        this.Dives = dives;
    }

    public static WildCue Of(HoldOn h, bool dives = false)
    {
        return new WildCue(buck: h.Buck, pulling: h.Phase == BuckPhase.Pull, lead: (double)D.Round((h.Lead * 50L)) / 50, leaning: h.Leaning, grip: (double)D.Round((h.Grip * 100L)) / 100, calm: (double)D.Round((h.Calm * 100L)) / 100, weakReins: h.Missing > 0, dives: dives);
    }

    /// <summary>La tecla de [buck].</summary>
    public string Key
    {
        get => ((string)(Buck switch
        {
            var c1_ when c1_ == global::Worldloom.Features.Creatures.Domain.Buck.Left => "A",
            var c2_ when c2_ == global::Worldloom.Features.Creatures.Domain.Buck.Right => "D",
            var c3_ when c3_ == global::Worldloom.Features.Creatures.Domain.Buck.Stop => "S",
            null => null,
        }));
    }

    /// <summary>Qué hacer, en una línea.</summary>
    public string Line
    {
        get => ((string)(Buck switch
        {
            null => WeakReins ? "Se te resbalan las riendas" : "Aguanta: mira hacia dónde tira",
            var c4_ when Leaning => Pulling ? "¡Eso! No sueltes" : "¡Bien! Sigue así",
            var c5_ when c5_ == global::Worldloom.Features.Creatures.Domain.Buck.Left => Pulling ? "¡Mantén A!" : "Va a tirar a la izquierda: mantén A",
            var c6_ when c6_ == global::Worldloom.Features.Creatures.Domain.Buck.Right => Pulling ? "¡Mantén D!" : "Va a tirar a la derecha: mantén D",
            var c7_ when c7_ == global::Worldloom.Features.Creatures.Domain.Buck.Stop && Pulling => "¡Mantén S!",
            var c8_ when c8_ == global::Worldloom.Features.Creatures.Domain.Buck.Stop => Dives ? "Va a bajar de golpe: mantén S" : "Va a frenar de golpe: mantén S",
        }));
    }

    public override bool Equals(object other)
    {
        return (other is WildCue) && (((WildCue)other).Buck == Buck) && (((WildCue)other).Pulling == Pulling) && (((WildCue)other).Lead == Lead) && (((WildCue)other).Leaning == Leaning) && (((WildCue)other).Grip == Grip) && (((WildCue)other).Calm == Calm) && (((WildCue)other).WeakReins == WeakReins) && (((WildCue)other).Dives == Dives);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Buck, Pulling, Lead, Leaning, Grip, Calm, WeakReins, Dives));
    }

    public static bool operator ==(WildCue a, WildCue b) => D.Eq(a, b);
    public static bool operator !=(WildCue a, WildCue b) => !D.Eq(a, b);
}
