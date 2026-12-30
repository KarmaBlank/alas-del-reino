// Traducido de features/creatures/domain/creature_flight.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Las salvajes con alas que pelean en el aire (`combate.md` §17.10,
/// §18.19): quién vuela, cuándo despega y aterriza y qué tan rápido va.
/// Dart puro.
/// </summary>
public static partial class CreatureFlight
{
    /// <summary>Despega si su meta queda a más de esto sobre el suelo (u).</summary>
    public const double TakeOff = 1.5;
    /// <summary>
    /// Aterriza si la meta queda a menos de esto y ella a menos de
    /// [landBody] del suelo (u): baja volando y recién ahí pisa.
    /// </summary>
    public const double LandGoal = 0.6;
    /// <summary>
    /// Aterriza si la meta queda a menos de esto y ella a menos de
    /// [landBody] del suelo (u): baja volando y recién ahí pisa.
    /// </summary>
    public const double LandBody = 1.0;
    /// <summary>
    /// Cuánto se aleja del jugador antes de volver (u): en el aire la
    /// pelea se estira más que en tierra (la zona es una esfera).
    /// </summary>
    public const double KeepAway = 4.0;
    /// <summary>
    /// Una territorial con alas que te ve volando bajo a menos de esto
    /// (u) te persigue y pelea en el aire (en vez de avisar y huir).
    /// </summary>
    public const double ChaseRange = 14.0;
    /// <summary>
    /// Altura del jugador sobre el suelo que cuenta como «volando bajo» y
    /// la provoca (más arriba no te alcanza a ver, §5.2).
    /// </summary>
    public const double ChaseCeiling = 20.0;

    /// <summary>
    /// Vuelan las de alas con patas (grifo, león y toro alados, caballo
    /// alado, esfinge, peri…) y la serpiente emplumada (`criaturas.md`
    /// §17.13: toda ala sirve; antes quedaba en el suelo con alas). La manta
    /// tiene su propio nado.
    /// </summary>
    public static bool CanFly(SpeciesDef s)
    {
        return s.Wings && ((s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped) || (s.Plan == BodyPlan.Serpent));
    }

    /// <summary>
    /// Si vuela este cuadro: [goalAlt] y [bodyAlt], alturas de la meta y
    /// del cuerpo sobre el suelo; [was], si ya volaba (con margen, sin
    /// parpadear en el borde).
    /// </summary>
    public static bool Airborne(double goalAlt, double bodyAlt, bool was)
    {
        if (!was)
        {
            return goalAlt > TakeOff;
        }
        return !(goalAlt < LandGoal && bodyAlt < LandBody);
    }

    /// <summary>
    /// Rapidez en el aire (u/s): alcanza al ave del jugador planeando
    /// (~12–14 u/s), no a la picada; las grandes, más rápidas.
    /// </summary>
    public static double Speed(double size)
    {
        return 9L + 3L * System.Math.Min(size, 2.0);
    }
}

/// <summary>Por qué vuela una criatura alada que te acompaña.</summary>
public sealed partial class CompanionLift : DartEnum
{
    public static readonly CompanionLift None = new("none", 0);
    public static readonly CompanionLift CatchUp = new("catchUp", 1);
    public static readonly CompanionLift Water = new("water", 2);
    public static readonly CompanionLift Drop = new("drop", 3);
    public static readonly CompanionLift WithYou = new("withYou", 4);
    public static readonly CompanionLift Stretch = new("stretch", 5);

    public static readonly DartList<CompanionLift> Values = DartList<CompanionLift>.Unmodifiable(new CompanionLift[] { None, CatchUp, Water, Drop, WithYou, Stretch });

    private CompanionLift(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las alas se usan (`criaturas.md` §17.13.1, dueño 0.5.4: «el Cachorro
/// alado tiene alas y nunca vuela»). Una alada que te acompaña y no se
/// monta despega si te alejas mucho, si entre ella y su puesto hay agua o
/// un desnivel, y de vez en cuando para estirar las alas; si sales
/// volando, vuela a tu lado y aterriza contigo. Dart puro.
/// </summary>
public static partial class CompanionFlight
{
    /// <summary>
    /// Más lejos que esto de su puesto (u), alcanza volando; ya en el
    /// aire, sigue hasta [catchDone] (si no, daba un saltito y aterrizaba
    /// lejos).
    /// </summary>
    public const double CatchUp = 14.0;
    /// <summary>
    /// Más lejos que esto de su puesto (u), alcanza volando; ya en el
    /// aire, sigue hasta [catchDone] (si no, daba un saltito y aterrizaba
    /// lejos).
    /// </summary>
    public const double CatchDone = 4.0;
    /// <summary>Desnivel entre ella y su puesto (u) que salva volando.</summary>
    public const double Drop = 2.5;
    /// <summary>Tú en el aire (u sobre el suelo): vuela contigo.</summary>
    public const double YouFlying = 3.0;
    /// <summary>
    /// Vuelos cortos: cada [stretchEvery]..+[stretchSpread] s, de
    /// [stretchTime] s, a [stretchHeight] u del suelo; solo si está cerca y
    /// tranquila.
    /// </summary>
    public const double StretchEvery = 25.0;
    /// <summary>
    /// Vuelos cortos: cada [stretchEvery]..+[stretchSpread] s, de
    /// [stretchTime] s, a [stretchHeight] u del suelo; solo si está cerca y
    /// tranquila.
    /// </summary>
    public const double StretchSpread = 35.0;
    public const double StretchTime = 4.0;
    public const double StretchHeight = 2.5;
    /// <summary>A qué altura sobre el suelo vuela al alcanzarte o cruzar (u).</summary>
    public const double CruiseHeight = 3.0;

    /// <summary>
    /// Vuelan así las que tienen alas que sirven y no se montan (las
    /// grandes que se montan, después). La que se monta por su cuerpo ya
    /// volaba a tu lado y lo sigue haciendo.
    /// </summary>
    public static bool Flies(SpeciesDef s)
    {
        return CreatureFlight.CanFly(s) && ((!s.Rideable) || s.MountByBody);
    }

    /// <summary>
    /// Por qué vuela ahora (o [CompanionLift.none]). [dist]: a su puesto;
    /// [playerAlt]: tú sobre el suelo; [goalOverWater]: su puesto cae en
    /// agua; [heightGap]: desnivel del suelo entre ella y su puesto;
    /// [stretching]: en un vuelo corto.
    /// </summary>
    public static CompanionLift Why(double dist, double playerAlt, bool goalOverWater, double heightGap, bool stretching, bool flying = false)
    {
        if (playerAlt > YouFlying)
        {
            return CompanionLift.WithYou;
        }
        if (goalOverWater)
        {
            return CompanionLift.Water;
        }
        if (System.Math.Abs(heightGap) > Drop)
        {
            return CompanionLift.Drop;
        }
        if (dist > (flying ? CatchDone : CatchUp))
        {
            return CompanionLift.CatchUp;
        }
        if (stretching)
        {
            return CompanionLift.Stretch;
        }
        return CompanionLift.None;
    }

    /// <summary>
    /// A qué altura sobre el suelo va su meta (u). Contigo en el aire, a tu
    /// altura (un poco más abajo, al costado); si no, la de crucero o la del
    /// vuelo corto. Sin motivo, 0: baja y aterriza.
    /// </summary>
    public static double GoalHeight(CompanionLift why, double playerAlt)
    {
        return ((double)(why switch
        {
            var c1_ when c1_ == CompanionLift.None => 0.0,
            var c2_ when c2_ == CompanionLift.WithYou => System.Math.Max(CruiseHeight, playerAlt - 0.5),
            var c3_ when c3_ == CompanionLift.Stretch => StretchHeight,
            _ => CruiseHeight,
        }));
    }

    /// <summary>
    /// Rapidez en el aire (u/s): la suya, o algo más que la tuya si te
    /// alcanza ([playerSpeed]).
    /// </summary>
    public static double Speed(double size, double playerSpeed, double dist)
    {
        double own = CreatureFlight.Speed(size);
        double chase = (dist > 4L) ? playerSpeed * 1.15 : playerSpeed;
        return System.Math.Max(own * System.Math.Min(1.0, dist / 3L), System.Math.Min(chase, 30.0));
    }

    /// <summary>Segundos hasta el próximo vuelo corto, de 0..1 ([roll]).</summary>
    public static double NextStretch(double roll)
    {
        return StretchEvery + StretchSpread * D.Clamp((double)roll, 0.0, 1.0);
    }
}
