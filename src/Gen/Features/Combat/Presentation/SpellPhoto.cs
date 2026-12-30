// Traducido de features/combat/presentation/spell_photo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>
/// `--foto-hechizos &lt;carpeta&gt;` (`combate.md` §18.31): cada hechizo en sus
/// tres momentos (carga, disparo e impacto). Como `--foto-flecha`,
/// escribe el nombre de cada captura en `estado.txt` y un script saca la
/// pantalla.
/// </summary>
public static partial class SpellPhoto
{
    public static string Dir;
    /// <summary>Espera a que cargue el mundo (s).</summary>
    public const double WarmUp = 14.0;
    /// <summary>
    /// Los proyectiles miran al suelo cercano (los ojos van a 0,44 u): caen
    /// a ~3–4 u y el impacto se ve grande (§18.32; antes, mirando casi al
    /// horizonte, caían lejos, contra la roca).
    /// </summary>
    public static readonly DartList<(double Pitch, string Spell, bool Third)> Shots = DartList<(double Pitch, string Spell, bool Third)>.Unmodifiable(new (double Pitch, string Spell, bool Third)[]
    {
        (Pitch: 0.22, Spell: Spells.Fuego, Third: false),
        (Pitch: 0.22, Spell: Spells.Hielo, Third: false),
        (Pitch: 0.22, Spell: Spells.Agua, Third: false),
        (Pitch: 0.22, Spell: Spells.Rayo, Third: false),
        (Pitch: 0.15, Spell: Spells.Tierra, Third: false),
        (Pitch: 0.6, Spell: Spells.Curar, Third: false),
        (Pitch: 0.35, Spell: Spells.Impulso, Third: true),
        (Pitch: 0.05, Spell: Spells.Fuego, Third: true),
        (Pitch: 0.05, Spell: Spells.Soplo, Third: false),
    });
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double Press = 1.2;
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double ChargeShot = 2.1;
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double Release = 2.3;
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double CastShot = 2.34;
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double ImpactShot = 3.6;
    /// <summary>
    /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
    /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
    /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
    /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
    /// no pegó); y el siguiente.
    /// </summary>
    public const double Length = 4.2;
    /// <summary>
    /// Cuánto después de pegar se saca el impacto (s): el anillo y la
    /// cúpula ya se abrieron.
    /// </summary>
    public const double ImpactDelay = 0.2;
    public static double? _hitAt;
    public static double _t = 0.0;
    public static long _i = -1;
    public static long _written = -1;
    public static double _shotT = 0.0;
    public static bool _done = false;
    /// <summary>Si el guion aprieta el botón ahora (null fuera del guion).</summary>
    public static bool? Attack;

    public static bool On
    {
        get => Dir is not null;
    }

    /// <summary>Las capturas de un hechizo: nombre y a los cuántos s.</summary>
    public static DartList<(string, double)> Captures((double Pitch, string Spell, bool Third) s)
    {
        string id = s.Third ? $"{s.Spell}_3p" : s.Spell;
        return DartList<(string, double)>.Of(new (string, double)[]
        {
            ($"{id}_carga", ChargeShot),
            ($"{id}_disparo", CastShot),
            ($"{id}_impacto", (s.Spell == Spells.Soplo) ? 2.7 : ImpactShot),
        });
    }

    /// <summary>
    /// Cuándo pegó el hechizo de ahora (s del paso; null: todavía no).
    /// La toma de ahora (null antes de empezar o al terminar).
    /// </summary>
    public static (double Pitch, string Spell, bool Third)? Current
    {
        get => (On && (!_done) && _i >= 0 && _i < Shots.Length) ? ((double Pitch, string Spell, bool Third)?)(Shots[_i]) : ((double Pitch, string Spell, bool Third)?)(null);
    }

    /// <summary>El hechizo del guion pegó (lo avisa el combate en el impacto).</summary>
    public static void Impact()
    {
        if ((!On) || _i < 0 || (_hitAt is not null) || _shotT < Release)
        {
            return;
        }
        _hitAt = _shotT;
    }

    /// <summary>
    /// Avanza. [start] prepara el hechizo [s] (elegirlo, maná lleno, la
    /// cámara); se llama una vez por hechizo.
    /// </summary>
    public static void Tick(double dt, System.Action<(double Pitch, string Spell, bool Third)> start)
    {
        if ((!On) || _done)
        {
            return;
        }
        _t += dt;
        if (_t < WarmUp)
        {
            return;
        }
        long i = D.Floor(((_t - WarmUp) / Length));
        if (i >= Shots.Length)
        {
            _done = true;
            Attack = null;
            _write("fin");
            DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
            return;
        }
        if (i != _i)
        {
            _i = i;
            _written = -1L;
            _hitAt = null;
            start(Shots[i]);
        }
        _shotT = _t - WarmUp - i * Length;
        Attack = _shotT >= Press && _shotT < Release;
        var caps = Captures(Shots[i]);
        double? hit = _hitAt;
        for (long k = 0; k < caps.Length; k++)
        {
            double due = ((k == 2) && (hit is not null) && (_written == 1)) ? hit.Value + ImpactDelay : caps[k].Item2;
            if (k > _written && _shotT >= due)
            {
                _written = k;
                _write(caps[k].Item1);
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
