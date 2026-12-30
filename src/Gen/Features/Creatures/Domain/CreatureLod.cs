// Traducido de features/creatures/domain/creature_lod.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Presupuesto de dibujo y simulación de las criaturas (`criaturas.md`
/// §4.8 y §10, y `presupuesto_fps` de la sesión principal):
///
/// - ≤ 30 draws en la escena (cada criatura cuesta 1, o 2 si brilla).
/// - Sombra solo a &lt; 40 u y en las 8 más cercanas.
/// - Nada en el reflejo del agua (lo pone la presentación con la capa).
/// - Lógica ≤ 0,8 ms: el cuerpo se simula a 60/30/15 Hz según la
///   distancia y lejos se congela (no se ve).
///
/// Dart puro: se prueba sin motor.
/// </summary>
public static partial class CreatureLod
{
    /// <summary>Tope de llamadas de dibujo en la escena.</summary>
    public const long MaxDraws = 30;
    /// <summary>Se dibuja hasta aquí (más lejos se desvanece y no cuesta nada).</summary>
    public const double DrawRadius = 110.0;
    /// <summary>Sombra: a menos de esta distancia y como mucho [maxShadows].</summary>
    public const double ShadowOn = 38.0;
    /// <summary>Sombra: a menos de esta distancia y como mucho [maxShadows].</summary>
    public const double ShadowOff = 42.0;
    public const long MaxShadows = 8;
    /// <summary>
    /// Tope por rango de cercanía: solo las 8 más cercanas a 60 Hz y las
    /// 20 más cercanas a 30 Hz; el resto a 15 Hz como mucho. Así el peor caso
    /// (48 activas pegadas al jugador) cuesta ≤ 17 pasos de cuerpo por
    /// cuadro (≈ 0,4 ms) y no 48: solo se simulan las que se dibujan (≤ 30).
    /// </summary>
    public const long FullRateCount = 8;
    /// <summary>
    /// Tope por rango de cercanía: solo las 8 más cercanas a 60 Hz y las
    /// 20 más cercanas a 30 Hz; el resto a 15 Hz como mucho. Así el peor caso
    /// (48 activas pegadas al jugador) cuesta ≤ 17 pasos de cuerpo por
    /// cuadro (≈ 0,4 ms) y no 48: solo se simulan las que se dibujan (≤ 30).
    /// </summary>
    public const long HalfRateCount = 20;

    /// <summary>Frecuencia del cuerpo (Hz) según la distancia a la cámara; 0: quieto.</summary>
    public static double BodyHz(double distance)
    {
        if (distance < 30L)
        {
            return 60.0;
        }
        if (distance < 70L)
        {
            return 30.0;
        }
        if (distance < DrawRadius + 10L)
        {
            return 15.0;
        }
        return 0.0;
    }

    /// <summary>Pasos de cuerpo por cuadro (a 60 FPS) de una selección ya hecha.</summary>
    public static double StepsPerFrame(IEnumerable<LodCandidate> items)
    {
        double s = 0.0;
        foreach (var c in items)
        {
            s += c.Hz / 60L;
        }
        return s;
    }

    /// <summary>
    /// Frecuencia del cerebro (Hz): lejos piensa poco (sigue la confianza y
    /// el Códice, pero su cuerpo está quieto).
    /// </summary>
    public static double BrainHz(double distance)
    {
        return (distance < DrawRadius) ? 10.0 : 1.0;
    }

    /// <summary>
    /// Elige qué se dibuja y qué hace sombra en este cuadro.
    ///
    /// Las que ya se ven siguen contando hasta terminar de desvanecerse, así
    /// que el total nunca pasa de [maxDraws] ni algo aparece o desaparece de
    /// golpe. Si una nueva está más cerca que la más lejana que se ve, esa
    /// lejana empieza a irse para dejarle lugar.
    /// </summary>
    public static void Select(DartList<LodCandidate> items)
    {
        items.Sort((LodCandidate a, LodCandidate b) =>
        {
            if (a.Priority != b.Priority)
            {
                return a.Priority ? -1L : 1L;
            }
            return D.Compare(a.Distance, b.Distance);
        });
        long used = 0;
        foreach (var c in items)
        {
            if (c.ShownNow)
            {
                used += c.Cost;
            }
        }
        // Las que se ven: siguen si están dentro del radio.
        LodCandidate farthestShown = default;
        foreach (var c in items)
        {
            if (!c.ShownNow)
            {
                continue;
            }
            c.Draw = c.Priority || c.Distance < DrawRadius;
            if (c.Draw && (!c.Priority) && ((farthestShown is null) || c.Distance > farthestShown.Distance))
            {
                farthestShown = c;
            }
        }
        // Las nuevas entran si caben; si no caben y están más cerca que la
        // más lejana visible, esa se va (libera lugar en medio segundo).
        foreach (var c in items)
        {
            if (c.ShownNow)
            {
                continue;
            }
            bool wanted = c.Priority || c.Distance < DrawRadius;
            if (!wanted)
            {
                c.Draw = false;
                continue;
            }
            // Se guardan 2 para la compañera, que entra siempre.
            if (c.Priority || used + c.Cost <= MaxDraws - 2)
            {
                c.Draw = true;
                used += c.Cost;
            }
            else
            {
                c.Draw = false;
                var far = farthestShown;
                if ((far is not null) && far.Draw && far.Distance > c.Distance + 5L)
                {
                    far.Draw = false;
                    farthestShown = null;
                }
            }
        }
        // Frecuencia del cuerpo por distancia y por rango (la compañera, 60).
        long rank = 0;
        foreach (var c in items)
        {
            if (c.Priority)
            {
                c.Hz = 60.0;
                continue;
            }
            // Lo que no se ve (ni se está desvaneciendo) no necesita cuerpo.
            double hz = (c.Draw || c.ShownNow) ? BodyHz(c.Distance) : 0.0;
            if (hz > 0L)
            {
                if (rank >= HalfRateCount)
                {
                    hz = System.Math.Min(hz, 15.0);
                }
                else if (rank >= FullRateCount)
                {
                    hz = System.Math.Min(hz, 30.0);
                }
                rank++;
            }
            c.Hz = hz;
        }
        // Sombras: las más cercanas que se dibujan, con histéresis.
        long shadows = 0;
        foreach (var c in items)
        {
            double limit = c.Shadow ? ShadowOff : ShadowOn;
            bool on = c.Draw && c.Distance < limit && shadows < MaxShadows;
            c.Shadow = on;
            if (on)
            {
                shadows++;
            }
        }
    }
}

/// <summary>Una criatura vista por [CreatureLod.select].</summary>
public partial class LodCandidate
{
    /// <summary>Distancia a la cámara.</summary>
    public double Distance;
    /// <summary>Llamadas de dibujo (1, o 2 si tiene partes que brillan).</summary>
    public long Cost;
    /// <summary>Si ya se ve (aunque sea desvaneciéndose): ya está gastando.</summary>
    public bool ShownNow;
    /// <summary>La compañera: siempre primero.</summary>
    public bool Priority;
    /// <summary>
    /// Salida: debe verse (entrar o seguir), si hace sombra y a cuántos Hz
    /// se simula su cuerpo (0: quieto).
    /// </summary>
    public bool Draw = false;
    public bool Shadow;
    public double Hz = 0.0;

    public LodCandidate(double distance = 0.0, long cost = 1, bool shownNow = false, bool priority = false, bool shadow = false)
    {
        this.Distance = distance;
        this.Cost = cost;
        this.ShownNow = shownNow;
        this.Priority = priority;
        this.Shadow = shadow;
    }
}

/// <summary>
/// Reloj de paso fijo de un cuerpo (§4.8, `fisica-paso-fijo`): junta el
/// tiempo del cuadro y dice cuántos pasos dar. Arranca desfasado por la
/// semilla, así las lejanas (15–30 Hz) no dan el paso todas en el mismo
/// cuadro (sin picos en el p95).
/// </summary>
public partial class StepClockOfCreatureLod
{
    /// <summary>Tiempo juntado (s) desde el último paso.</summary>
    public double Acc;
    /// <summary>Entre el último paso y el próximo (0–1), para interpolar.</summary>
    public double Alpha = 1.0;

    public StepClockOfCreatureLod(long seed)
    {
        this.Acc = ((double)(seed & 1023) / 1024) / 15L;
    }

    /// <summary>
    /// Suma [dt] a [hz] Hz (0: quieto). Devuelve los pasos a dar (≤ 4:
    /// nunca la espiral de la muerte).
    /// </summary>
    public long Advance(double dt, double hz)
    {
        if (hz <= 0L)
        {
            Acc = 0.0;
            Alpha = 1.0;
            return 0;
        }
        double step = 1L / hz;
        Acc += dt;
        long n = 0;
        while (Acc >= step && n < 4)
        {
            Acc -= step;
            n++;
        }
        if (Acc > step)
        {
            Acc = 0.0;
        }
        Alpha = Acc / step;
        return n;
    }
}
