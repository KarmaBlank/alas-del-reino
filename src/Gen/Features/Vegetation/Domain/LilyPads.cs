// Traducido de features/vegetation/domain/lily_pads.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Domain;


/// <summary>
/// Nenúfares (`water.md` §13): hojas redondas que flotan en el agua
/// quieta y baja, cerca de la orilla. Puro Dart.
/// </summary>
public static partial class LilyRules
{
    /// <summary>Hasta esta hondura (u) bajo la superficie.</summary>
    public const double MaxDepth = 1.4;
    /// <summary>Solo donde casi no llega el oleaje del mar (lagos, ríos, caletas).</summary>
    public const double MaxSwell = 0.08;
    /// <summary>Probabilidad de un grupo en una celda de agua que sirve.</summary>
    public const double CellOdds = 0.35;
    /// <summary>Hojas por grupo, y cuánto se abren alrededor de su centro (u).</summary>
    public const long MinPads = 4;
    /// <summary>Hojas por grupo, y cuánto se abren alrededor de su centro (u).</summary>
    public const long MaxPads = 9;
    public const double Spread = 0.7;
    /// <summary>Radio de una hoja (u; el viajero mide ~0,36).</summary>
    public const double MinRadius = 0.08;
    /// <summary>Radio de una hoja (u; el viajero mide ~0,36).</summary>
    public const double MaxRadius = 0.15;
    /// <summary>Hojas con flor.</summary>
    public const double FlowerOdds = 0.2;

    /// <summary>¿Sirve el agua de esta hondura y este oleaje?</summary>
    public static bool Fits(double depth, double swell)
    {
        return depth > 0.05 && depth <= MaxDepth && swell <= MaxSwell;
    }
}

/// <summary>
/// Una hoja ya colocada: dirección de su sitio (unitaria), radio de la
/// superficie del agua quieta ahí, tamaño, giro y si tiene flor.
/// </summary>
public partial class LilyPad
{
    public readonly long Id;
    public readonly Vector3 Dir;
    public readonly double Level;
    public readonly double Radius;
    public readonly double Yaw;
    public readonly bool Flower;

    public LilyPad(long id, Vector3 dir, double level, double radius, double yaw, bool flower)
    {
        this.Id = id;
        this.Dir = dir;
        this.Level = level;
        this.Radius = radius;
        this.Yaw = yaw;
        this.Flower = flower;
    }
}

/// <summary>
/// El empuje de una hoja cuando pasa alguien nadando (`water.md` §13.2):
/// se corre hacia afuera y vuelve despacio a su sitio. Paso fijo.
/// </summary>
public partial class LilyPush
{
    /// <summary>A menos de esto (u) del centro de quien pasa, se aparta.</summary>
    public const double Reach = 0.55;
    /// <summary>Lo más que se corre.</summary>
    public const double MaxOffset = 0.7;
    public const double Step = 0.016666666666666666;
    /// <summary>Corrimiento y velocidad (en el plano del agua, u y u/s).</summary>
    public readonly Vector3 Offset = new Vector3(default(Vector3.CtorZero));
    /// <summary>Corrimiento y velocidad (en el plano del agua, u y u/s).</summary>
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    public double _acc = 0.0;

    public bool Resting
    {
        get => Offset.Length2 < 1e-6 && Velocity.Length2 < 1e-6;
    }

    /// <summary>
    /// Avanza [dt] s. [away]: de quien pasa hacia la hoja, ya en el plano
    /// del agua (null si no hay nadie cerca del agua).
    /// </summary>
    public void Advance(double dt, Vector3 away)
    {
        _acc = System.Math.Min(_acc + dt, 0.25);
        while (_acc >= Step)
        {
            _acc -= Step;
            if (away is not null)
            {
                double d = (away + Offset).Length;
                if (d < Reach)
                {
                    double push = (Reach - d) / Reach;
                    Vector3 dir = (d > 1e-6) ? (away + Offset) / d : Vector3.Create(1.0, 0.0, 0.0);
                    Velocity.AddScaled(dir, push * 9L * Step);
                }
            }
            // Vuelve a su sitio como un resorte blando, con freno.
            var o1_ = Velocity;
            o1_.AddScaled(Offset, (-1.2) * Step);
            o1_.Scale(1L - 2.2 * Step);
            Offset.AddScaled(Velocity, Step);
            double o = Offset.Length;
            if (o > MaxOffset)
            {
                Offset.Scale(MaxOffset / o);
                Velocity.Scale(0.5);
            }
            if (Offset.Length2 < 1e-8 && Velocity.Length2 < 1e-8)
            {
                Offset.SetZero();
                Velocity.SetZero();
            }
        }
    }
}
