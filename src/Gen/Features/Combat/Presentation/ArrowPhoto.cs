// Traducido de features/combat/presentation/arrow_photo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>Qué se hace al empezar un paso.</summary>
public sealed partial class PhotoAct : DartEnum
{
    public static readonly PhotoAct None = new("none", 0);
    /// <summary>Prende el árbol de la toma (`fuego.md` §5.1).</summary>
    public static readonly PhotoAct IgniteTree = new("igniteTree", 1);
    /// <summary>Una flecha floja que cruza la vista de perfil, a 1,3 u.</summary>
    public static readonly PhotoAct Crossing = new("crossing", 2);
    /// <summary>Lo mismo, encendida.</summary>
    public static readonly PhotoAct CrossingFire = new("crossingFire", 3);
    public static readonly PhotoAct ShootUp = new("shootUp", 4);
    /// <summary>Al suelo, a 2 u delante.</summary>
    public static readonly PhotoAct ShootGround = new("shootGround", 5);
    /// <summary>Prende el pasto a 3 u delante.</summary>
    public static readonly PhotoAct Ignite = new("ignite", 6);
    /// <summary>Una flecha encendida al suelo, a 5,5 u delante.</summary>
    public static readonly PhotoAct ShootFire = new("shootFire", 7);
    /// <summary>Lleva al viajero a 2,5 u del árbol más cercano y lo mira.</summary>
    public static readonly PhotoAct GoTree = new("goTree", 8);
    /// <summary>Una flecha al tronco del árbol.</summary>
    public static readonly PhotoAct ShootTree = new("shootTree", 9);
    /// <summary>Lleva al viajero a un lugar cercano con poco pasto.</summary>
    public static readonly PhotoAct GoLowGrass = new("goLowGrass", 10);
    /// <summary>
    /// `ALAS_ALCANCE=1` (`combate.md` §5): mantiene el clic izquierdo de
    /// verdad hasta 0,2 / 0,6 / 1 de tensión y suelta.
    /// </summary>
    public static readonly PhotoAct Draw02 = new("draw02", 11);
    public static readonly PhotoAct Draw06 = new("draw06", 12);
    public static readonly PhotoAct Draw10 = new("draw10", 13);
    /// <summary>
    /// `--foto-flecha-tiers` (`combate.md` §5.0.2–5.0.3): tres flechas al
    /// tronco desde tres ángulos (izquierda, arriba, derecha).
    /// </summary>
    public static readonly PhotoAct ShootTree3 = new("shootTree3", 14);
    /// <summary>Rodea el árbol 80° (para ver las clavadas de costado).</summary>
    public static readonly PhotoAct CircleTree = new("circleTree", 15);
    /// <summary>
    /// Una salva por tier (rústico a la izquierda, compuesto a la
    /// derecha), horizontal, con tensión 0,2 / 0,4 / 0,6.
    /// </summary>
    public static readonly PhotoAct TierVolley = new("tierVolley", 16);

    public static readonly DartList<PhotoAct> Values = DartList<PhotoAct>.Unmodifiable(new PhotoAct[] { None, IgniteTree, Crossing, CrossingFire, ShootUp, ShootGround, Ignite, ShootFire, GoTree, ShootTree, GoLowGrass, Draw02, Draw06, Draw10, ShootTree3, CircleTree, TierVolley });

    private PhotoAct(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// `--foto-flecha &lt;carpeta&gt;` (`combate.md` §18.30, §18.32, `fuego.md`): el
/// guion de la flecha con física y el fuego. Como `--foto-arco`, escribe
/// el nombre de cada captura en `estado.txt` y un script saca la pantalla.
///
/// Cada toma encuadra lo suyo: la flecha cruza de perfil cerca, el fuego
/// se ve desde atrás y arriba (3.ª persona, a ~3 u) y la flecha clavada,
/// de cerca en un árbol. Al escribir cada captura empieza la pausa de
/// las fotos ([PhotoHold]).
/// </summary>
public static partial class ArrowPhoto
{
    public static string Dir;
    /// <summary>Espera a que cargue el mundo (s).</summary>
    public const double WarmUp = 14.0;
    /// <summary>
    /// Con `ALAS_ALCANCE=1`, solo el alcance del arco (`combate.md` §5):
    /// tres tiros horizontales por el camino real del clic, y `notas.txt`
    /// anota la tensión de cada uno y a cuánto cayó.
    /// </summary>
    public static readonly bool Range = DartPlatform.Environment["ALAS_ALCANCE"] == "1";
    /// <summary>
    /// `--foto-flecha-tiers`: las flechas clavadas desde 3 ángulos y la
    /// trayectoria de 2 tiers de arco (dueño, 2026-12-15).
    /// </summary>
    public static bool Tiers = false;
    public static readonly DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)> _tiers = DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)>.Of(new (PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)[]
    {
        ArrowPhotoLib._step("arbol", 0.0, PhotoAct.GoTree, 2.0, 2.5),
        ArrowPhotoLib._step("clavadas_3_angulos", 0.0, PhotoAct.ShootTree3, 1.6, 2.4),
        ArrowPhotoLib._step("clavadas_de_costado", 0.0, PhotoAct.CircleTree, 2.2, 2.6),
        ArrowPhotoLib._step("pasto_bajo", 0.4, PhotoAct.GoLowGrass, 2.5, 3.0),
        ArrowPhotoLib._step("tiers_vuelo", 0.3, PhotoAct.TierVolley, 0.1, 1.5, third: true),
        ArrowPhotoLib._step("tiers_vuelo_2", 0.3, PhotoAct.TierVolley, 0.22, 1.5, third: true),
        ArrowPhotoLib._step("tiers_suelo", 0.3, PhotoAct.None, 1.0, 1.5, third: true),
    });
    public static readonly DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)> _range = D.Build(new DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)>(), l1_ =>
    {
        l1_.Add(ArrowPhotoLib._step("pasto_bajo", 0.4, PhotoAct.GoLowGrass, 2.5, 3.0));
        foreach (var it2_ in DartList<(string, PhotoAct)>.Unmodifiable(new (string, PhotoAct)[]
        {
            ("alcance_02", PhotoAct.Draw02),
            ("alcance_06", PhotoAct.Draw06),
            ("alcance_10", PhotoAct.Draw10),
        }))
        {
            var name = it2_.Item1;
            var act = it2_.Item2;
            l1_.Add(ArrowPhotoLib._step(name, -0.1, act, 2.4, 4.5, third: true));
        }
        l1_.Add(ArrowPhotoLib._step("tensando_3p", 0.0, PhotoAct.Draw10, 0.45, 3.5, third: true));
        l1_.Add(ArrowPhotoLib._step("tensando_1p", 0.0, PhotoAct.Draw10, 0.45, 3.5));
        l1_.Add(ArrowPhotoLib._step("tenso_tope_1p", 0.0, PhotoAct.Draw10, 0.78, 3.5));
    });
    public static readonly DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)> _all = DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)>.Of(new (PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)[]
    {
        ArrowPhotoLib._step("inicio", 0.0, PhotoAct.None, 1.6, 3.0),
        ArrowPhotoLib._step("armadura", 0.2, PhotoAct.None, 1.2, 1.6, close: true),
        ArrowPhotoLib._step("tiro_frente", 0.03, PhotoAct.Crossing, 0.05, 1.5),
        ArrowPhotoLib._step("flecha_fuego", 0.03, PhotoAct.CrossingFire, 0.05, 1.5),
        ArrowPhotoLib._step("tiro_arriba", -1.2, PhotoAct.ShootUp, 0.6, 2.0),
        ArrowPhotoLib._step("tiro_arriba_cae", -1.2, PhotoAct.None, 13.6, 15.0),
        ArrowPhotoLib._step("fuego_prende", 0.35, PhotoAct.Ignite, 1.2, 2.0, third: true),
        ArrowPhotoLib._step("fuego_crece", 0.35, PhotoAct.None, 2.5, 3.0, third: true),
        ArrowPhotoLib._step("fuego_lejos", 0.3, PhotoAct.ShootFire, 2.5, 3.5, third: true),
        ArrowPhotoLib._step("quemado", 0.4, PhotoAct.None, 10.0, 11.0, third: true),
        ArrowPhotoLib._step("arbol", 0.0, PhotoAct.GoTree, 2.0, 2.5),
        ArrowPhotoLib._step("flecha_clavada", 0.0, PhotoAct.ShootTree, 1.2, 2.0),
        ArrowPhotoLib._step("arbol_arde", 0.0, PhotoAct.IgniteTree, 3.0, 3.5),
        ArrowPhotoLib._step("pasto_bajo", 0.4, PhotoAct.GoLowGrass, 2.5, 3.0),
        ArrowPhotoLib._step("flecha_tirada", 0.55, PhotoAct.ShootGround, 1.6, 3.0),
    });
    public static readonly DartList<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third)> Steps = Tiers ? _tiers : (Range ? _range : _all);
    public static double _t = 0.0;
    public static double _stepT = 0.0;
    public static long _i = -1;
    public static bool _shot = false;
    public static long _written = -1;
    /// <summary>
    /// Corre [f]; si falla, lo anota en `errores.txt` y el guion sigue
    /// (antes un fallo en `ready` lo dejaba quieto sin ninguna foto).
    /// </summary>
    public static readonly DartSet<string> _failed = new DartSet<string>();

    public static bool On
    {
        get => Dir is not null;
    }

    /// <summary>El nombre de la captura de ahora (null fuera del guion).</summary>
    public static string Current
    {
        get => (_i >= 0 && _i < Steps.Length) ? (string)(Steps[_i].Name) : (string)(null);
    }

    /// <summary>
    /// Avanza. [look] pone la cámara (cada cuadro; `start` al empezar el
    /// paso); [act] hace lo del paso (una vez).
    /// </summary>
    public static void Tick(double dt, System.Action<(PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third), bool> look, System.Action<PhotoAct> act, System.Action ready)
    {
        if (!On)
        {
            return;
        }
        _t += dt;
        if (_t < WarmUp)
        {
            return;
        }
        if (_i < 0)
        {
            _guard("ready", ready);
            _next();
        }
        if (_i >= Steps.Length)
        {
            return;
        }
        (PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third) step = Steps[_i];
        var r3_ = step;
        var name = r3_.Name;
        var what = r3_.Act;
        double shotAt = r3_.ShotAt;
        double length = r3_.Length;
        bool start = _stepT == 0;
        _guard("look", () => { look(step, start); });
        _stepT += dt;
        // Lo del paso, cuando la cámara ya llegó.
        if ((!_shot) && _stepT >= 0.4)
        {
            _shot = true;
            _guard(name, () => { act(what); });
        }
        if (_shot && _stepT - 0.4 >= shotAt && (_written != _i))
        {
            _written = _i;
            _write(name);
        }
        if (_stepT >= length + 0.4)
        {
            _next();
        }
    }

    public static void _next()
    {
        _i++;
        _stepT = 0.0;
        _shot = false;
        if (_i >= Steps.Length)
        {
            _write("fin");
            DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
        }
    }

    /// <summary>Anota [s] en `notas.txt` (qué prendió, qué árbol halló).</summary>
    public static void Note(string s)
    {
        if (Dir is null)
        {
            return;
        }
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}notas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
        }
        catch (System.Exception _)
        {
        }
    }

    public static void _guard(string where, System.Action f)
    {
        try
        {
            f();
        }
        catch (System.Exception e)
        {
            var st = new DartStackTrace();
            if (!_failed.Add(where))
            {
                return;
            }
            try
            {
                new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}errores.txt").WriteAsStringSync($"{where}: {D.S(e)}\n{D.S(st)}\n", mode: DartFileMode.Append);
            }
            catch (System.Exception _)
            {
            }
        }
    }

    public static void _write(string s)
    {
        if (s != "fin")
        {
            PhotoHold.Start();
        }
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(s);
        }
        catch (System.Exception _)
        {
        }
    }
}
public static partial class ArrowPhotoLib
{

    public static (PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third) _step(string name, double pitch, PhotoAct act, double shotAt, double length, bool third = false, bool close = false)
    {
        return (Act: act, Close: close, Length: length, Name: name, Pitch: pitch, ShotAt: shotAt, Third: third || close);
    }
}
