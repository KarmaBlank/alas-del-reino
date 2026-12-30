// Traducido de features/creatures/presentation/codex_hints_controller.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Las pistas cercanas del Códice (`codice_v2.md` §3): cuando la guía ya
/// terminó, la tarjeta de arriba a la derecha muestra hasta 3 objetivos
/// suaves. Se recalculan cada [every] fuera del cuadro y solo cambia
/// [view] si cambia el texto: nada se rearma por cuadro.
/// </summary>
public partial class CodexHintsController
{
    public const long SurveyPerTick = 24;
    public const long Every = 5;
    public readonly CreatureController Creatures;
    /// <summary>Dónde está el jugador (null: todavía no hay planeta).</summary>
    public readonly System.Func<Vector3> Me;
    /// <summary>Si toca mostrarlas (la guía terminó y no está oculta).</summary>
    public readonly System.Func<bool> Enabled;
    /// <summary>Las moradas de los legendarios sin vencer.</summary>
    public readonly System.Func<DartList<(Vector3 At, string Text)>> Legends;
    /// <summary>La semilla del planeta (null antes de tener uno).</summary>
    public readonly System.Func<long?> Seed;
    public PlanetSurvey _survey;
    public long? _surveySeed;
    public readonly ValueNotifier<DartList<CodexHint>> View = new ValueNotifier<DartList<CodexHint>>(null);
    public DartTimer _timer;
    public long _since = Every;
    public long _research = -1;

    public CodexHintsController(CreatureController creatures, System.Func<Vector3> me, System.Func<bool> enabled, System.Func<DartList<(Vector3 At, string Text)>> legends, System.Func<long?> seed)
    {
        this.Creatures = creatures;
        this.Me = me;
        this.Enabled = enabled;
        this.Legends = legends;
        this.Seed = seed;
        _timer = DartTimer.Periodic(new DartDuration(seconds: 1L), (DartTimer _1) => { _tick(); });
    }

    /// <summary>
    /// Las especies posibles de este planeta (§4), muestreadas de a
    /// [surveyPerTick] puntos por segundo (~1,5 ms) para no trabar nada.
    /// </summary>
    public PlanetSurvey Survey
    {
        get => _survey;
    }

    /// <summary>Recalcula ya (F2, o algo cambió).</summary>
    public void Refresh()
    {
        _since = Every;
        _tick();
    }

    public void _tick()
    {
        var p = Me();
        var world = Creatures.CreatureWorld;
        _surveyTick();
        if ((!Enabled()) || (p is null) || (world is null))
        {
            View.Value = null;
            _since = Every;
            return;
        }
        // Una tarea recién cumplida se nota enseguida; si no, cada 5 s.
        long r = D.L(Creatures.Research.Value);
        if ((++_since) < Every && (r == _research))
        {
            return;
        }
        _since = 0L;
        _research = r;
        var got = CodexHints.Pick(me: p, codex: Creatures.Codex, mine: D.Build(new DartList<long>(), l1_ =>
        {
            foreach (var c in Creatures.Party.Party)
            {
                l1_.Add(c.Species.Number);
            }
        }), habitatAt: world.HabitatAt, cultureAt: world.CultureAt, legends: Legends());
        var old = ((DartList<CodexHint>)(object)View.Value);
        if ((old is not null) && CollectionsLib.ListEquals<CodexHint>(old, got))
        {
            return;
        }
        View.Value = got;
    }

    public void _surveyTick()
    {
        long? s = Seed();
        var world = Creatures.CreatureWorld;
        if ((s is null) || (world is null))
        {
            return;
        }
        if (s.Value != _surveySeed)
        {
            _surveySeed = s.Value;
            _survey = new PlanetSurvey();
        }
        var v = _survey;
        if (!v.Finished)
        {
            v.Step(SurveyPerTick, habitatAt: world.HabitatAt, cultureAt: world.CultureAt);
        }
    }

    /// <summary>Termina el muestreo de una vez (solo `--foto-codice`).</summary>
    public void FinishSurvey()
    {
        for (long i = 0; i < 100 && (!((_survey is { } t2_ ? ((bool?)t2_.Finished) : default(bool?)) ?? true)); i++)
        {
            _surveyTick();
        }
    }

    public void Dispose()
    {
        if (_timer is { } t3_) t3_.Cancel();
        View.Dispose();
    }
}
