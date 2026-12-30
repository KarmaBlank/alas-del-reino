// Traducido de test/features/audio/agua_sutil_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;


/// <summary>Un sonido medido (canal izquierdo, volumen al 100 %).</summary>
public partial class Medida
{
    public readonly double[] X;

    public Medida(double[] x)
    {
        this.X = x;
    }

    public double Peak
    {
        get => X.Fold(0.0, (double m, double v) => System.Math.Max(m, System.Math.Abs(v)));
    }

    /// <summary>RMS mientras suena (hasta la última muestra audible).</summary>
    public double Rms
    {
        get
        {
            long last = 0;
            for (long i = 0; i < X.Length; i++)
            {
                if (System.Math.Abs(X[i]) > 1e-6)
                {
                    last = i;
                }
            }
            double s = 0.0;
            for (long i = 0; i <= last; i++)
            {
                s += X[i] * X[i];
            }
            return System.Math.Sqrt(s / System.Math.Max((double)1L, (double)(last + 1)));
        }
    }

    /// <summary>
    /// El salto más grande entre dos muestras, relativo al pico: un clic
    /// es un salto grande.
    /// </summary>
    public double Jump
    {
        get
        {
            double j = 0.0;
            for (long i = 1; i < X.Length; i++)
            {
                j = System.Math.Max(j, System.Math.Abs((X[i] - X[i - 1])));
            }
            return j / System.Math.Max(Peak, 1e-12);
        }
    }

    /// <summary>Fracción de la energía sobre [hz] y el centroide (Hz).</summary>
    public (double Above, double Centroid) Spectrum(double hz)
    {
        const long n = 8192;
        double[] re = new double[n];
        double[] im = new double[n];
        for (long i = 0; i < System.Math.Min((double)n, (double)X.Length); i++)
        {
            // Hann: que el borde de la ventana no sume agudos falsos.
            re[i] = X[i] * (0.5 - 0.5 * System.Math.Cos((2L * System.Math.PI * i) / (n - 1)));
        }
        AguaSutilTestLib._fft(re, im);
        double total = 0.0;
        double high = 0.0;
        double moment = 0.0;
        for (long k = 1; k < (D.DivInt(n, 2)); k++)
        {
            double p = re[k] * re[k] + im[k] * im[k];
            double f = (double)(k * SynthLib.MusicRate) / n;
            total += p;
            moment += p * f;
            if (f > hz)
            {
                high += p;
            }
        }
        return (Above: high / total, Centroid: moment / total);
    }
}
public static partial class AguaSutilTestLib
{
    /// <summary>Topes de §10.11 (dBFS, volumen al 100 %, el peor de 24).</summary>
    public static readonly DartMap<string, (double Peak, double Rms)> Topes = new DartMap<string, (double Peak, double Rms)>
    {
        { "plip", (Peak: -35.0, Rms: -47.0) },
        { "montura vadeando", (Peak: -39.0, Rms: -52.0) },
        { "brazada", (Peak: -36.0, Rms: -51.0) },
        { "chapuzón entrar", (Peak: -31.0, Rms: -46.0) },
        { "chapuzón caer", (Peak: -22.0, Rms: -39.0) },
        { "chapuzón salir", (Peak: -37.0, Rms: -52.0) },
        { "pez", (Peak: -28.0, Rms: -40.0) },
        { "corcho", (Peak: -22.0, Rms: -36.0) },
    };

    public static double Db(double x)
    {
        return (20L * System.Math.Log(System.Math.Max(x, 1e-12))) / D.Ln10;
    }

    public static void _fft(double[] re, double[] im)
    {
        long n = re.Length;
        for (long i = 1, j = 0; i < n; i++)
        {
            long bit = D.Shr(n, 1);
            for (; (j & bit) != 0; bit = D.Shr(bit, 1L))
            {
                j ^= bit;
            }
            j ^= bit;
            if (i < j)
            {
                double t = re[i];
                re[i] = re[j];
                re[j] = t;
                t = im[i];
                im[i] = im[j];
                im[j] = t;
            }
        }
        for (long len = 2; len <= n; len = D.Shl(len, 1L))
        {
            double a = ((-2L) * System.Math.PI) / len;
            for (long i = 0; i < n; i += len)
            {
                for (long k = 0; k < (D.DivInt(len, 2)); k++)
                {
                    double c = System.Math.Cos(a * k);
                    double s = System.Math.Sin(a * k);
                    double ur = re[i + k];
                    double ui = im[i + k];
                    double vr = re[i + k + (D.DivInt(len, 2))] * c - im[i + k + (D.DivInt(len, 2))] * s;
                    double vi = re[i + k + (D.DivInt(len, 2))] * s + im[i + k + (D.DivInt(len, 2))] * c;
                    re[i + k] = ur + vr;
                    im[i + k] = ui + vi;
                    re[i + k + (D.DivInt(len, 2))] = ur - vr;
                    im[i + k + (D.DivInt(len, 2))] = ui - vi;
                }
            }
        }
    }

    /// <summary>[count] veces [e] (cada una con su azar), una tras otra.</summary>
    public static DartList<Medida> Tocar(SfxEvent e, long count = 24, double seconds = 2.0)
    {
        var s = new SfxSynth();
        s.Volume = 1.0;
        long n = D.Round((seconds * SynthLib.MusicRate));
        return D.Build(new DartList<Medida>(), l1_ =>
        {
            for (long k = 0; k < count; k++)
            {
                l1_.Add(((System.Func<Medida>)(() =>
                {
                    s.Play(e);
                    double[] l = new double[n];
                    double[] r = new double[n];
                    s.Render(l, r, n);
                    return new Medida(l);
                }))());
            }
        });
    }

    public static void MainOf()
    {
        var brazadas = new SwimStrokes();
        var sonidos = new DartMap<string, SfxEvent>
        {
            { "plip", new SfxEvent(SfxKind.Step, surface: Surface.Water, gain: 0.9, pitch: 0.85) },
            { "montura vadeando", new SfxEvent(SfxKind.Step, surface: Surface.Water, gain: 0.45, pitch: 0.75 / System.Math.Sqrt(1.6)) },
            { "brazada", brazadas.Step(1.0, swimming: true, speed: 3.0) },
            { "chapuzón entrar", WorldSoundsLib.SplashOf(entering: true, down: 0.6, distance: 0.0) },
            { "chapuzón caer", WorldSoundsLib.SplashOf(entering: true, down: 12.0, distance: 0.0) },
            { "chapuzón salir", WorldSoundsLib.SplashOf(entering: false, down: 0.0, distance: 0.0) },
            { "pez", WorldSoundsLib.FishPlop(size: 1.0, distance: 0.0) },
            { "corcho", new SfxEvent(SfxKind.BobberPlop, gain: 1.0) },
        };
        Comprobar.Group("topes (§10.11)", () =>
        {
            foreach (var it2_ in sonidos.Entries)
            {
                var name = it2_.Key;
                var e = it2_.Value;
                Comprobar.Test($"{name}: pico y RMS bajo el tope", () =>
                {
                    (double Peak, double Rms) tope = AguaSutilTestLib.Topes.Get(name).Value;
                    foreach (var m in AguaSutilTestLib.Tocar(e))
                    {
                        Comprobar.Expect(AguaSutilTestLib.Db(m.Peak), Comprobar.LessThanOrEqualTo(tope.Peak), reason: name);
                        Comprobar.Expect(AguaSutilTestLib.Db(m.Rms), Comprobar.LessThanOrEqualTo(tope.Rms), reason: name);
                        Comprobar.Expect(m.Peak, Comprobar.GreaterThan(1e-4), reason: $"{name} suena");
                    }
                });
            }
            Comprobar.Test("la orilla: un lamido de fondo bajo −58 dBFS RMS", () =>
            {
                foreach (double surf in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                {
                    var a = new AmbientSynth();
                    a.Volume = 1.0;
                    a.Target = new AmbientLevels(water: 1.0, surf: surf);
                    long n = (20 * SynthLib.MusicRate);
                    double[] l = new double[n];
                    double[] r = new double[n];
                    a.Render(l, r, n);
                    var m = new Medida(DartTyped.Float64ListSublistView(l, 3 * SynthLib.MusicRate));
                    Comprobar.Expect(AguaSutilTestLib.Db(m.Rms), Comprobar.LessThanOrEqualTo((surf > 0L) ? -55L : -60L), reason: $"surf {D.S(surf)}");
                    Comprobar.Expect(AguaSutilTestLib.Db(m.Peak), Comprobar.LessThanOrEqualTo(-38L), reason: $"surf {D.S(surf)}");
                    Comprobar.Expect(AguaSutilTestLib.Db(m.Rms), Comprobar.GreaterThan(-75L), reason: $"se oye, surf {D.S(surf)}");
                    // Suave: casi nada sobre 3 kHz, sin saltos.
                    Comprobar.Expect(m.Spectrum(3000.0).Above, Comprobar.LessThan(0.01), reason: $"surf {D.S(surf)}");
                    Comprobar.Expect(m.Jump, Comprobar.LessThan(0.1), reason: $"surf {D.S(surf)}");
                }
            });
        });
        Comprobar.Group("suena a agua suave (§10.11)", () =>
        {
            Comprobar.Test("el plip: redondo, sin siseo y sin clic", () =>
            {
                foreach (var m in AguaSutilTestLib.Tocar(sonidos["plip"]))
                {
                    (double Above, double Centroid) s = m.Spectrum(3000.0);
                    Comprobar.Expect(s.Above, Comprobar.LessThan(0.02), reason: "sin ruido agudo");
                    Comprobar.Expect(s.Centroid, Comprobar.LessThan(900L));
                    Comprobar.Expect(m.Jump, Comprobar.LessThan(0.15), reason: "sin clic");
                    // Empieza y termina en silencio.
                    Comprobar.Expect(System.Math.Abs(D.R(m.X.First)), Comprobar.LessThan(m.Peak * 0.02));
                }
            });
            Comprobar.Test("la brazada: un murmullo grave, sin clic", () =>
            {
                foreach (var m in AguaSutilTestLib.Tocar(sonidos["brazada"]))
                {
                    (double Above, double Centroid) s = m.Spectrum(2000.0);
                    Comprobar.Expect(s.Above, Comprobar.LessThan(0.01));
                    Comprobar.Expect(s.Centroid, Comprobar.LessThan(450L));
                    Comprobar.Expect(m.Jump, Comprobar.LessThan(0.1));
                }
            });
            Comprobar.Test("el chapuzón: apagado (antes subía a 2,6 kHz)", () =>
            {
                foreach (var m in AguaSutilTestLib.Tocar(sonidos["chapuzón entrar"], count: 8L))
                {
                    Comprobar.Expect(m.Spectrum(4000.0).Above, Comprobar.LessThan(0.02));
                }
            });
            Comprobar.Test("nunca dos iguales: tono y fuerza al azar", () =>
            {
                foreach (var name in DartList<string>.Of(new string[] { "plip", "brazada", "chapuzón entrar" }))
                {
                    var ms = AguaSutilTestLib.Tocar(sonidos[name], count: 16L);
                    var peaks = ms.Map((Medida m) => AguaSutilTestLib.Db(m.Peak)).ToList();
                    var tones = ms.Map((Medida m) => m.Spectrum(20000.0).Centroid).ToList();
                    double spread(DartList<double> v)
                    {
                        return v.Reduce(System.Math.Max) - v.Reduce(System.Math.Min);
                    }
                    Comprobar.Expect(spread(peaks), Comprobar.GreaterThan(1.5), reason: $"{name}: fuerza");
                    Comprobar.Expect(spread(tones), Comprobar.GreaterThan(40L), reason: $"{name}: tono");
                }
            });
        });
        Comprobar.Group("la montura grande (§10.11)", () =>
        {
            Comprobar.Test("su brazada es más grave, no más fuerte", () =>
            {
                var r = new SwimStrokes();
                var big = new SwimStrokes();
                var small = r.Step(1.0, swimming: true, speed: 1.6);
                var large = big.Step(1.0, swimming: true, speed: 1.6, size: 3.0);
                Comprobar.Expect(large.Pitch, Comprobar.LessThan(small.Pitch * 0.75));
                Comprobar.Expect(large.Gain, Comprobar.CloseTo(small.Gain, 1e-9));
                double mean(DartList<double> v)
                {
                    return v.Reduce((double a, double b) => a + b) / v.Length;
                }
                var ms = AguaSutilTestLib.Tocar(small, count: 12L);
                var ml = AguaSutilTestLib.Tocar(large, count: 12L);
                Comprobar.Expect(mean(D.Build(new DartList<double>(), l3_ =>
                {
                    foreach (var m in ml)
                    {
                        l3_.Add(m.Spectrum(20000.0).Centroid);
                    }
                })), Comprobar.LessThan(mean(D.Build(new DartList<double>(), l4_ =>
                {
                    foreach (var m in ms)
                    {
                        l4_.Add(m.Spectrum(20000.0).Centroid);
                    }
                }))));
                Comprobar.Expect(mean(D.Build(new DartList<double>(), l5_ =>
                {
                    foreach (var m in ml)
                    {
                        l5_.Add(AguaSutilTestLib.Db(m.Rms));
                    }
                })), Comprobar.LessThanOrEqualTo(mean(D.Build(new DartList<double>(), l6_ =>
                {
                    foreach (var m in ms)
                    {
                        l6_.Add(AguaSutilTestLib.Db(m.Rms));
                    }
                })) + 0.5));
            });
            Comprobar.Test("su chapuzón también: más grave, igual de fuerte", () =>
            {
                var one = WorldSoundsLib.SplashOf(entering: true, down: 1.0, distance: 0.0);
                var two = WorldSoundsLib.SplashOf(entering: true, down: 1.0, distance: 0.0, size: 2.5);
                Comprobar.Expect(two.Gain, Comprobar.CloseTo(one.Gain, 1e-9));
                Comprobar.Expect(two.Pitch, Comprobar.LessThan(one.Pitch));
            });
        });
        Comprobar.Group("las brazadas (§10.11)", () =>
        {
            Comprobar.Test("suenan nadando y moviéndose; quieto, buceando o fuera, no", () =>
            {
                var s = new SwimStrokes();
                long n = 0;
                for (long i = 0; i < 600; i++)
                {
                    if (s.Step((double)1L / 60L, swimming: true, speed: 1.2) is not null)
                    {
                        n++;
                    }
                }
                // 10 s a ~1,3 s por brazada.
                Comprobar.Expect(n, Comprobar.InInclusiveRange(6L, 10L));
                for (long i = 0; i < 600; i++)
                {
                    Comprobar.Expect(s.Step((double)1L / 60L, swimming: true, speed: 0.1), Comprobar.IsNull);
                    Comprobar.Expect(s.Step((double)1L / 60L, swimming: false, speed: 2.0), Comprobar.IsNull);
                }
            });
            Comprobar.Test("la primera llega pronto; lo grande, más espaciado", () =>
            {
                var s = new SwimStrokes();
                double t = 0.0;
                while (s.Step((double)1L / 60L, swimming: true, speed: 1.0) is null)
                {
                    t += (double)1L / 60L;
                }
                Comprobar.Expect(t, Comprobar.CloseTo(SwimStrokes.FirstAt, 0.03));
                Comprobar.Expect(SwimStrokes.Interval(1.0, 3.0), Comprobar.GreaterThan(SwimStrokes.Interval(1.0, 0.0)));
                Comprobar.Expect(SwimStrokes.Interval(3.0, 0.0), Comprobar.LessThan(SwimStrokes.Interval(0.5, 0.0)));
            });
        });
    }
}
