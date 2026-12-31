// Traducido de features/guide/presentation/guide_controller.dart.
#nullable disable
namespace Worldloom.Features.Guide.Presentation;
using Guide = global::Worldloom.Features.Guide.Domain.Guide;


/// <summary>
/// Revisa la guía 4 veces por segundo (`guia.md` §3) y guarda el avance.
/// El juego entra por funciones, para no depender de cada controlador.
/// </summary>
public partial class GuideController
{
    public const double WelcomeTime = 12.0;
    /// <summary>El de la partida (para las fotos con `--prueba`).</summary>
    public static GuideController Live;
    /// <summary>Dónde está el viajero a pie (null: montado o sin mundo).</summary>
    public readonly System.Func<Vector3> RiderPosition;
    /// <summary>El resto de lo que cuenta para los pasos (inventario).</summary>
    public readonly System.Func<double, GuideSnapshot> Snapshot;
    /// <summary>Lo que mira el consejo (null: aún no hay partida).</summary>
    public readonly System.Func<TipFacts> Facts;
    public readonly Guide _guide = GuideStore.Load();
    public readonly ValueNotifier<(string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?> View = new ValueNotifier<(string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?>(null);
    public readonly ValueNotifier<bool> ControlsOpen = new ValueNotifier<bool>(false);
    public DartTimer _timer;
    public readonly Vector3 _last = new Vector3(default(Vector3.CtorZero));
    public bool _hasLast = false;
    public double _walked = 0.0;
    /// <summary>Cuánto le queda al mensaje de inicio (`loop_criaturas.md` §3).</summary>
    public double _welcomeFor = 0.0;
    /// <summary>Las secciones de F1 de lo que estás haciendo (`guia.md` §4).</summary>
    public System.Func<DartList<string>> Doing = () => DartList<string>.Of(["A pie"]);
    /// <summary>Ya se avisó que el circuito terminó.</summary>
    private bool _courseToldLate;
    private bool _courseToldLateSet;
    public bool _courseTold
    {
        get
        {
            if (!_courseToldLateSet) { _courseToldLate = Course.Over; _courseToldLateSet = true; }
            return _courseToldLate;
        }
        set { _courseToldLate = value; _courseToldLateSet = true; }
    }
    /// <summary>Resaltar las barras de vida, estamina y maná (último subpaso, §4).</summary>
    public readonly ValueNotifier<bool> HighlightBars = new ValueNotifier<bool>(false);

    public GuideController(System.Func<Vector3> riderPosition, System.Func<double, GuideSnapshot> snapshot, System.Func<TipFacts> facts)
    {
        this.RiderPosition = riderPosition;
        this.Snapshot = snapshot;
        this.Facts = facts;
        // Partida nueva: primero el mensaje de inicio (`loop_criaturas.md`
        // §3), 12 s o hasta que camines.
        if (_guide.Index == 0)
        {
            _welcomeFor = WelcomeTime;
        }
        Live = this;
        _publish();
        _timer = DartTimer.Periodic(new DartDuration(milliseconds: 250L), (DartTimer _1) => { _tick(); });
    }

    /// <summary>Aún está en los pasos del inicio.</summary>
    public bool Starting
    {
        get => !_guide.Finished;
    }

    /// <summary>
    /// El circuito de combate (`tutorial_combate.md`): el armero y el claro
    /// le cuentan lo que haces.
    /// </summary>
    public CombatCourse Course
    {
        get => _guide.Course;
    }

    /// <summary>Se está en el circuito (en el claro y sin terminarlo).</summary>
    public bool InCourse
    {
        get => _guide.InCourse;
    }

    /// <summary>El claro dice a cuánto está el armero.</summary>
    public void ApproachClearing(double? distance)
    {
        if (_guide.Approach(distance))
        {
            _publish();
        }
    }

    /// <summary>
    /// Para las fotos (`--prueba`): la guía en el circuito, en el paso
    /// [step] con [style].
    /// </summary>
    public void PhotoCourse(CourseStep step, CourseStyle style)
    {
        var o1_ = _guide;
        o1_.NearClearing = true;
        o1_.Hidden = false;
        _welcomeFor = 0.0;
        var o2_ = _guide.Course;
        o2_.Done = false;
        o2_.Skipped = false;
        o2_.Legacy = false;
        o2_.Style = style;
        o2_.Step = step;
        _publish();
    }

    /// <summary>
    /// El circuito avanzó (o se eligió arma): guardar y mostrar. Si
    /// terminó, el aviso de §4 durante 6 s.
    /// </summary>
    public void CourseChanged()
    {
        if (Course.Done && (!_courseTold))
        {
            _courseTold = true;
        }
        _guide.Update(_snap());
        GuideStore.Save(_guide);
        _publish();
    }

    public GuideSnapshot _snap()
    {
        return Snapshot(_walked);
    }

    public void ToggleControls()
    {
        ControlsOpen.Value = !((bool)(object)ControlsOpen.Value);
    }

    public bool CloseControls()
    {
        if (!((bool)(object)ControlsOpen.Value))
        {
            return false;
        }
        ControlsOpen.Value = false;
        return true;
    }

    public void _tick()
    {
        const double dt = 0.25;
        // Cargando el mundo o en la pantalla de inicio nada corre: la
        // bienvenida gastaba sus 12 s detrás de la carga.
        var f = Facts();
        if (f is null)
        {
            return;
        }
        var p = RiderPosition();
        if ((p is not null) && double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z))
        {
            if (_hasLast)
            {
                double d = p.DistanceTo(_last);
                // Un salto grande es reaparecer o viajar, no caminar.
                if (d < 5L)
                {
                    _walked += d;
                }
            }
            _last.SetFrom(p);
            _hasLast = true;
        }
        else
        {
            _hasLast = false;
        }
        if (_guide.InCourse && Course.Tick(dt))
        {
            CourseChanged();
        }
        bool bars = _guide.InCourse && (Course.Step == CourseStep.Bars);
        if (((bool)(object)HighlightBars.Value) != bars)
        {
            HighlightBars.Value = bars;
        }
        if (_welcomeFor > 0L)
        {
            _welcomeFor -= dt;
            if (_walked > 2L)
            {
                _welcomeFor = 0.0;
            }
            if (_welcomeFor <= 0L)
            {
                _publish();
            }
        }
        if ((!_guide.Finished) && _guide.Update(_snap()))
        {
            GuideStore.Save(_guide);
            _publish();
        }
    }

    /// <summary>
    /// Solo la bienvenida (`guia.md` §2): ni pasos, ni avisos de primera vez,
    /// ni el circuito. Lo demás se pide ([AskAdvice]).
    /// </summary>
    public void _publish()
    {
        View.Value = _welcomeFor > 0L
            ? (Body: "", Done: true, Header: "Worldloom", Keys: "WASD caminar · ratón mirar · E recoger · F1 controles", Number: 0L, Progress: null, Title: "", Total: 0L)
            : null;
    }

    /// <summary>El consejo de ahora (null: cargando).</summary>
    public string AskAdvice() => Facts() is { } f ? Advice.For(f) : null;

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        if (_timer is { } t5_) t5_.Cancel();
        View.Dispose();
        ControlsOpen.Dispose();
        HighlightBars.Dispose();
    }
}
