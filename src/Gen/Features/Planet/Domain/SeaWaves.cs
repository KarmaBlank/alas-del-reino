// Traducido de features/planet/domain/sea_waves.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>Una ola larga (marejada) que recorre el planeta.</summary>
public partial class SeaWave
{
    /// <summary>
    /// Hacia dónde viaja. Es un vector 3D: la ola es `sin(k · dot(dir, p))`,
    /// así que sobre la esfera sus crestas son círculos alrededor de [direction].
    /// </summary>
    public readonly Vector3 Direction;
    public readonly double Wavelength;
    public readonly double Amplitude;
    public readonly double Phase;

    public SeaWave(Vector3 direction, double wavelength, double amplitude, double phase)
    {
        this.Direction = direction;
        this.Wavelength = wavelength;
        this.Amplitude = amplitude;
        this.Phase = phase;
    }

    public double K
    {
        get => (2L * System.Math.PI) / Wavelength;
    }

    /// <summary>
    /// Rapidez angular de una ola de agua honda (ω = √(g·k)), más lenta para
    /// que el mar se vea tranquilo.
    /// </summary>
    public double Omega
    {
        get => System.Math.Sqrt(9.8 * K) * 0.55;
    }
}

/// <summary>
/// La marejada del mar. Es la misma fórmula en Dart (para flotar y
/// zambullirse) y en el shader del agua (para dibujarla), así lo que se ve y
/// lo que se siente coinciden. El shader recibe estas mismas ondas.
/// </summary>
public partial class SeaWaves
{
    /// <summary>
    /// Cuántas ondas lleva el mar (el shader del agua espera exactamente
    /// estas).
    /// </summary>
    public const long Count = 8;
    /// <summary>
    /// Hasta qué etapa de `water.md` §19 va el mar (`--olas N`, para
    /// comparar en el mismo lugar): 0 el de antes, con el corrimiento al
    /// revés; 1 crestas al derecho; 2 olas de mar abierto; 3 con espuma.
    /// </summary>
    public static long Stage = 3;
    // Las dos direcciones del mar abierto, casi cruzadas: sobre la esfera una
    // sola se apaga donde apunta hacia arriba. Cada onda se aparta un poco de
    // la suya, así los frentes no son infinitos.
    public static readonly Vector3 _familyA = Vector3.Create(0.62, 0.3, 0.72);
    public static readonly Vector3 _familyB = Vector3.Create(-0.55, 0.8, 0.15);
    public static readonly DartList<Vector3> _spread = DartList<Vector3>.Of(new Vector3[]
    {
        new Vector3(default(Vector3.CtorZero)),
        new Vector3(default(Vector3.CtorZero)),
        Vector3.Create(0.25, -0.3, 0.1),
        Vector3.Create(0.25, 0.1, -0.3),
        Vector3.Create(-0.2, 0.35, 0.2),
        Vector3.Create(-0.2, -0.3, 0.35),
        Vector3.Create(0.4, 0.3, -0.3),
        Vector3.Create(0.1, 0.4, 0.45),
    });
    /// <summary>
    /// Altura de cada onda en mar abierto (`water.md` §19.2), en calma. El
    /// peso va en las de 13–31 u: en las de 43–61 u la misma altura se lee
    /// como una loma suave.
    /// </summary>
    public static readonly DartList<double> _open = DartList<double>.Unmodifiable(new double[] { 0.15, 0.25, 0.55, 0.60, 0.46, 0.32, 0.19, 0.11 });
    /// <summary>Cuánto crece cada una con tormenta plena.</summary>
    public static readonly DartList<double> _openStorm = DartList<double>.Unmodifiable(new double[] { 3.2, 2.8, 2.0, 1.6, 1.45, 1.35, 1.25, 1.2 });
    /// <summary>
    /// Cuánto se corre el agua hacia la cresta: la suma de todas las ondas,
    /// en pendiente. Pasa de 1, pero como van en direcciones distintas la ola
    /// no llega a doblarse (el agua se junta hasta 0,23; 0 sería doblarse).
    /// </summary>
    public const double _openPinch = 1.3;
    /// <summary>Lo mismo en la costa, por onda (× 8 ondas = 0,6).</summary>
    public const double _coastPinch = 0.075;
    // Las cuatro largas, algo más altas (`water.md` §15, oleaje que rueda;
    // antes 0,22 / 0,18 / 0,16 / 0,135): la tormenta sigue bajo 2,5 u.
    public static readonly DartList<(Vector3, double, double, double)> _calm = DartList<(Vector3, double, double, double)>.Of(new (Vector3, double, double, double)[]
    {
        (Vector3.Create(0.62, 0.3, 0.72), 61.0, 0.28, 0.0),
        (Vector3.Create(-0.4, 0.8, 0.45), 43.0, 0.23, 1.7),
        (Vector3.Create(0.25, -0.55, 0.8), 31.0, 0.19, 3.1),
        (Vector3.Create(-0.8, -0.2, -0.55), 23.7, 0.15, 4.4),
        (Vector3.Create(0.5, 0.75, -0.42), 17.3, 0.11, 0.9),
        (Vector3.Create(-0.15, -0.9, -0.4), 12.9, 0.09, 2.6),
        (Vector3.Create(0.85, -0.35, 0.4), 9.4, 0.07, 5.2),
        (Vector3.Create(-0.55, 0.25, 0.8), 6.8, 0.05, 3.8),
    });
    public readonly DartList<SeaWave> _crossed;
    public readonly DartList<SeaWave> _rolling;
    /// <summary>
    /// Las ondas de lo que toca el agua (estelas, chapuzones; `water.md`
    /// §11). No entran en [height]: el mundo las suma también en lagos.
    /// </summary>
    public readonly WaterRipples Ripples = new WaterRipples();
    /// <summary>
    /// Oleaje del clima (`clima.md` §10.5): 0 la calma de siempre, 1 mar de
    /// tormenta. Lo pone el clima; el shader del agua recibe las mismas
    /// amplitudes ([amplitudeOf]), así lo que se ve y lo que flota coinciden.
    /// </summary>
    public double Storm = 0.0;
    public readonly double[] _along = new double[Count * 3];
    public readonly double[] _amp = new double[Count];
    public readonly double[] _slide = new double[Count];

    public struct CtorPrivate { }
    public SeaWaves(CtorPrivate _, DartList<SeaWave> _crossed, DartList<SeaWave> _rolling)
    {
        this._crossed = _crossed;
        this._rolling = _rolling;
    }

    /// <summary>
    /// El mar por defecto: ocho marejadas de largos distintos que viajan en
    /// dos familias de direcciones (`water.md` §19). Al no ser múltiplos entre
    /// sí, el dibujo casi no se repite.
    /// </summary>
    public static SeaWaves Calm()
    {
        return new SeaWaves(default(SeaWaves.CtorPrivate), _build(false), _build(true));
    }

    public static DartList<SeaWave> _build(bool rolling)
    {
        return D.Build(new DartList<SeaWave>(), l1_ =>
        {
            foreach (var it2_ in _calm.Indexed)
            {
                long i = it2_.Item1;
                var dir = it2_.Item2.Item1;
                double wavelength = it2_.Item2.Item2;
                double amplitude = it2_.Item2.Item3;
                double phase = it2_.Item2.Item4;
                l1_.Add(new SeaWave(direction: rolling ? ((D.IsEven(i) ? _familyA : _familyB).Normalized() + _spread[i]).Normalized() : dir.Normalized(), wavelength: wavelength, amplitude: amplitude, phase: phase));
            }
        });
    }

    /// <summary>
    /// Cuánto queda de la marejada sobre [depth] u de agua (`water.md` §17):
    /// 0 en la orilla, ~0,03 a 0,3 u, 0,5 a 1,5 u, 1 desde 3 u. Igual que
    /// `water.fmat` (`shore`): así lo que se ve y lo que flota coinciden y
    /// el agua nunca sube sobre una playa a ras del mar.
    /// </summary>
    public static double Shore(double depth)
    {
        double t = D.Clamp((double)(depth / 3L), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Lo más que sube el mar sobre [depth] u de agua: la mitad. En calma
    /// [shore] ya lo cumple; con tormenta recorta la cresta en lo bajo.
    /// </summary>
    public static double ShoreCap(double depth)
    {
        return 0.5 * System.Math.Max(depth, 0.0);
    }

    /// <summary>
    /// Cuánto es mar abierto sobre [depth] u de agua: 0 hasta 5 u, 1 desde
    /// 14 u (casi la mitad del mar). Igual que `water.fmat` (`open`).
    /// </summary>
    public static double OpenAt(double depth)
    {
        if (Stage < 2)
        {
            return 0.0;
        }
        double t = D.Clamp((double)((depth - 5L) / 9L), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>Las ondas de ahora.</summary>
    public DartList<SeaWave> Waves
    {
        get => (Stage < 2) ? _crossed : _rolling;
    }

    /// <summary>
    /// Cuánto crece la ola [i] con tormenta plena: las largas (las primeras)
    /// mucho más que las cortas, como en un mar de verdad.
    /// </summary>
    public static double StormGain(long i, long count)
    {
        return 2.6 - ((1.6 * i) / System.Math.Max((double)1L, (double)(count - 1)));
    }

    /// <summary>La amplitud de la ola [i] con el [storm] de ahora.</summary>
    public double AmplitudeOf(long i)
    {
        return Waves[i].Amplitude * (1L + Storm * (StormGain(i, Waves.Length) - 1L));
    }

    /// <summary>La amplitud de la ola [i] en mar abierto con el [storm] de ahora.</summary>
    public double OpenAmplitudeOf(long i)
    {
        return _open[i] * (1L + Storm * (_openStorm[i] - 1L));
    }

    /// <summary>
    /// Corrimiento por altura en mar abierto: reparte [_openPinch] entre las
    /// ondas según lo que inclina cada una.
    /// </summary>
    public double OpenSlide
    {
        get
        {
            double sum = 0.0;
            for (long i = 0; i < Count; i++)
            {
                sum += OpenAmplitudeOf(i) * Waves[i].K;
            }
            return _openPinch / sum;
        }
    }

    /// <summary>Corrimiento de cada onda en la costa, por su largo.</summary>
    public double CoastSlide
    {
        get => (Stage < 1) ? -_coastPinch : _coastPinch;
    }

    /// <summary>
    /// Cuánto sube el agua en el punto [p] (al nivel del mar) en el tiempo
    /// [t], con [calm] 0..1 de oleaje y [open] 0..1 de mar abierto
    /// ([openAt]).
    ///
    /// Las olas también corren el agua de costado, así que la que está en
    /// [p] salió de otro lado: se busca de dónde, en cinco vueltas (error
    /// &lt; 0,02 u, `water.md` §19.2). Es lo que dibuja `water.fmat`.
    /// </summary>
    public double Surface(Vector3 p, double t, double calm = 1.0, double open = 0.0)
    {
        if (calm <= 0L)
        {
            return 0.0;
        }
        var list = Waves;
        double inv = 1L / p.Length;
        double ux = p.X * inv;
        double uy = p.Y * inv;
        double uz = p.Z * inv;
        double wide = OpenSlide;
        double coast = CoastSlide;
        for (long i = 0; i < Count; i++)
        {
            var w = list[i];
            var d = w.Direction;
            double dot = d.X * ux + d.Y * uy + d.Z * uz;
            _along[i * 3] = d.X - ux * dot;
            _along[i * 3 + 1] = d.Y - uy * dot;
            _along[i * 3 + 2] = d.Z - uz * dot;
            double big = OpenAmplitudeOf(i);
            _amp[i] = calm * (AmplitudeOf(i) * (1L - open) + big * open);
            _slide[i] = calm * ((coast / w.K) * (1L - open) + big * wide * open);
        }
        double x = p.X;
        double y = p.Y;
        double z = p.Z;
        for (long turn = 0; turn < 5; turn++)
        {
            double sx = 0.0;
            double sy = 0.0;
            double sz = 0.0;
            for (long i = 0; i < Count; i++)
            {
                var w = list[i];
                var d = w.Direction;
                double s = _slide[i] * System.Math.Cos(w.K * (d.X * x + d.Y * y + d.Z * z) - w.Omega * t + w.Phase);
                sx += _along[i * 3] * s;
                sy += _along[i * 3 + 1] * s;
                sz += _along[i * 3 + 2] * s;
            }
            x = p.X - sx;
            y = p.Y - sy;
            z = p.Z - sz;
        }
        double h = 0.0;
        for (long i = 0; i < Count; i++)
        {
            var w = list[i];
            var d = w.Direction;
            h += _amp[i] * System.Math.Sin(w.K * (d.X * x + d.Y * y + d.Z * z) - w.Omega * t + w.Phase);
        }
        return h;
    }

    /// <summary>
    /// Cuánto sube (o baja) la marejada de la costa en el punto [p] del mundo
    /// en el tiempo [t], sin contar el corrimiento ([surface] sí lo cuenta).
    /// </summary>
    public double Height(Vector3 p, double t)
    {
        double h = 0.0;
        for (long i = 0; i < Waves.Length; i++)
        {
            var w = Waves[i];
            h += AmplitudeOf(i) * System.Math.Sin(w.K * w.Direction.Dot(p) - w.Omega * t + w.Phase);
        }
        return h;
    }

    /// <summary>La amplitud máxima posible (suma de todas).</summary>
    public double MaxHeight
    {
        get
        {
            double sum = 0.0;
            for (long i = 0; i < Waves.Length; i++)
            {
                sum += AmplitudeOf(i);
            }
            return sum;
        }
    }
}
