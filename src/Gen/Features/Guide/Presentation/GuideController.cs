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
    /// <summary>Cuánto se ve el cierre del inicio (s).</summary>
    public const double DoneTime = 8.0;
    /// <summary>Dónde está el viajero a pie (null: montado o sin mundo).</summary>
    public readonly System.Func<Vector3> RiderPosition;
    /// <summary>El resto de lo que cuenta para los pasos (inventario).</summary>
    public readonly System.Func<double, GuideSnapshot> Snapshot;
    /// <summary>Lo que miran los avisos de primera vez (null: aún no hay partida).</summary>
    public readonly System.Func<TipFacts> Facts;
    public readonly Guide _guide = GuideStore.Load();
    public readonly ValueNotifier<(string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?> View = new ValueNotifier<(string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?>(null);
    public readonly ValueNotifier<bool> ControlsOpen = new ValueNotifier<bool>(false);
    public DartTimer _timer;
    public readonly Vector3 _last = new Vector3(default(Vector3.CtorZero));
    public bool _hasLast = false;
    public double _walked = 0.0;
    public double _doneFor = 0.0;
    /// <summary>Cuánto le queda al mensaje de inicio (`loop_criaturas.md` §3).</summary>
    public double _welcomeFor = 0.0;
    /// <summary>Las secciones de F1 de lo que estás haciendo (`guia.md` §4).</summary>
    public System.Func<DartList<string>> Doing = () => DartList<string>.Of(["A pie"]);
    /// <summary>El aviso del circuito (terminado o saltado) y cuánto le queda.</summary>
    public (string Body, string Keys, string Title)? _note;
    public double _noteFor = 0.0;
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
        if ((_guide.Index == 0) && (!_guide.Hidden))
        {
            _welcomeFor = WelcomeTime;
        }
        Live = this;
        _publish();
        _timer = DartTimer.Periodic(new DartDuration(milliseconds: 250L), (DartTimer _1) => { _tick(); });
    }

    public bool Hidden
    {
        get => _guide.Hidden;
    }

    /// <summary>
    /// Ya terminó el inicio y no hay tarjeta: las pistas del Códice toman su
    /// lugar (`codice_v2.md` §3).
    /// </summary>
    public bool Idle
    {
        get => _guide.Finished && (!_guide.Hidden) && ((((string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?)(object)View.Value) is null);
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

    public void ToggleHidden()
    {
        // Durante el circuito, F2 lo salta y lo dice (§6).
        if (_guide.InCourse)
        {
            Course.Skip();
            _showNote((Body: "El claro sigue ahí.", Keys: "", Title: "Circuito saltado"), 3.0);
            _courseTold = true;
            GuideStore.Save(_guide);
            _publish();
            return;
        }
        _guide.Hidden = !_guide.Hidden;
        GuideStore.Save(_guide);
        _publish();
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
            _showNote((Body: "Los otros estilos se fabrican en la mesa.", Keys: "", Title: "¡Listo para pelear!"), 6.0);
        }
        _guide.Update(_snap());
        GuideStore.Save(_guide);
        _publish();
    }

    public void _showNote((string Body, string Keys, string Title) c, double seconds)
    {
        _note = c;
        _noteFor = seconds;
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
        if (_noteFor > 0L)
        {
            _noteFor -= dt;
            if (_noteFor <= 0L)
            {
                _note = null;
                _publish();
            }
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
        if (_doneFor > 0L)
        {
            _doneFor -= dt;
            if (_doneFor <= 0L)
            {
                _publish();
            }
        }
        else if ((!_guide.Finished) && _guide.Update(_snap()))
        {
            GuideStore.Save(_guide);
            if (_guide.Finished)
            {
                _doneFor = DoneTime;
            }
            _publish();
        }
        // Los avisos de primera vez, cuando no hay otra tarjeta en su lugar.
        if (_guide.Tips.Update(f, dt, blocked: _welcomeFor > 0L || _doneFor > 0L || (_note is not null) || InCourse, silent: _guide.Hidden))
        {
            GuideStore.Save(_guide);
            _publish();
        }
    }

    public void _publish()
    {
        long n = _guide.Steps.Length;
        (string Body, string Keys, string Title)? note = _note;
        if (note is not null)
        {
            View.Value = (Body: note.Value.Body, Done: true, Header: "Combate", Keys: note.Value.Keys, Number: 0L, Progress: (string)(null), Title: note.Value.Title, Total: 0L);
        }
        else if (_guide.Hidden)
        {
            View.Value = null;
        }
        else if (_welcomeFor > 0L)
        {
            View.Value = (Body: "", Done: true, Header: "Worldloom", Keys: "WASD caminar · ratón mirar · F1 controles", Number: 0L, Progress: (string)(null), Title: "", Total: n);
        }
        else if (_doneFor > 0L)
        {
            View.Value = (Body: ("Tu meta es llenar el Códice: encuentra las criaturas de este " + "mundo y dómalas. Consigue mejores herramientas y haz tu base."), Done: true, Header: (string)(null), Keys: "J Códice · F1 todos los controles", Number: n, Progress: (string)(null), Title: "¡Listo! Lo demás te lo explico cuando lo hagas", Total: n);
        }
        else
        {
            var s = _guide.Current;
            if (_guide.InCourse)
            {
                (string Body, string Keys, string Title) c = Course.Card();
                View.Value = (Body: c.Body, Done: false, Header: ($"Combate · {Course.Step.Index + 1} de " + $"{CourseStep.Values.Length}"), Keys: c.Keys, Number: 0L, Progress: Course.Progress(), Title: c.Title, Total: n);
                return;
            }
            if (_guide.Tips.Current is var s3_ && s3_ is { } t4_ && t4_ is var t)
            {
                View.Value = (Body: t.Body, Done: true, Header: "Primera vez", Keys: t.Keys, Number: 0L, Progress: (string)(null), Title: t.Title, Total: 0L);
                return;
            }
            View.Value = (s is null) ? ((string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?)(null) : ((string Body, bool Done, string Header, string Keys, long Number, string Progress, string Title, long Total)?)((Body: s.Body, Done: false, Header: (string)(null), Keys: s.Keys, Number: _guide.Index + 1, Progress: (string)(null), Title: s.Title, Total: n));
        }
    }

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
