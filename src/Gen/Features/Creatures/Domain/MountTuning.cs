// Traducido de features/creatures/domain/mount_tuning.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Física del viajero montado en una criatura de tierra o agua
/// (`criaturas.md` §7.3). Se usa la del viajero a pie (camina, nada y
/// bucea) con los números de la montura: así el agua, el buceo y los
/// choques ya funcionan y no hay una física nueva que mantener.
///
/// Rapidez (§4.6 del paraguas): la terrestre llega al 65 % del aire y la
/// acuática al 55 %; la peor (1 estrella) va un 25 % más lenta que la mejor.
/// </summary>
public static partial class MountTuning
{
    /// <summary>Sprint de la mejor ave (u/s), la referencia de §4.6.</summary>
    public const double AirTop = 22.0;
    /// <summary>Lo que queda entre el lomo y la cadera del viajero (montura, ropa).</summary>
    public const double SeatGap = 0.015;
    /// <summary>
    /// Monturas que no saltan (`criaturas.md` §7.3.2): pesadas, de patas
    /// muy cortas o de cuerpo de foca. Número del Códice.
    /// </summary>
    public static readonly DartSet<long> NoJump = DartSet<long>.Of(new long[] { 26L, 63L, 65L, 82L, 102L, 112L });
    public const double ShoreMargin = 1.5;
    /// <summary>
    /// Techo de las que vuelan con jinete (u sobre lo de debajo; null: sin
    /// techo, como el ave). El dueño decidió «sin techo» el 2026-12-23
    /// (§20.3): la regla vive solo aquí.
    /// </summary>
    public static readonly double? FlyCeiling = null;
    /// <summary>
    /// Planeando: lo más que baja (u/s) y hacia qué rapidez va adelante.
    /// (§20.4: 1,2 u/s; antes de §20, 2,5, que solo «caía lento».)
    /// </summary>
    public const double GlideSink = 1.2;

    public static double _rapidity(CreatureGenome g)
    {
        long stars = g.StatPotentials.IsEmpty ? 3L : g.StatPotentials[0];
        return 0.75 + ((0.25 * (stars - 1)) / 4L);
        // 1★ = 75 %, 5★ = 100 %
    }

    /// <summary>
    /// Altura del lomo sobre el suelo: la cadera del viajero va ahí, sentada
    /// a horcajadas (`criaturas.md` §7.3). El centro de la columna queda a
    /// la altura de pie del cuerpo (`CreatureBody`): patas × 0,85 con patas,
    /// su radio sin ellas; el lomo es ese centro más el radio.
    /// </summary>
    public static double SaddleHeight(CreatureGenome g)
    {
        var r = g.SpineRadii();
        double back = r[D.DivInt(r.Length, 2)];
        return ((double)(g.Species.Plan switch
        {
            var c1_ when c1_ == BodyPlan.Quadruped => System.Math.Max(g.LegLength * 0.85, CreatureBody.UncrossedStand(g)) + back + SeatGap,
            var c2_ when c2_ == BodyPlan.Biped => g.LegLength * 0.85 + back + SeatGap,
            _ => back * 2L + SeatGap,
        }));
    }

    /// <summary>
    /// Nadando (`criaturas.md` §7.3.10): el lomo sobre el agua cuando una de
    /// patas flota (`CreatureBody.floatSink`: la columna va 0,35 × el radio
    /// bajo el agua, el lomo es la columna más el radio).
    /// </summary>
    public static double AfloatSaddle(CreatureGenome g)
    {
        var r = g.SpineRadii();
        double back = r[D.DivInt(r.Length, 2)];
        return back * (1L - CreatureBody.FloatSink) + SeatGap;
    }

    /// <summary>
    /// Lo hondo desde lo que el jinete deja de ir por el fondo y flota con
    /// ella (§7.3.10): la silla de pie menos la silla flotando. Así el
    /// jinete va siempre pegado al lomo: vadeando, sobre el fondo; nadando,
    /// a flor de agua (antes iba sobre el agua con la altura de pie y,
    /// con la montura caminando por el fondo, quedaba flotando arriba).
    /// </summary>
    public static double SwimDepth(CreatureGenome g)
    {
        return System.Math.Max(0.0, SaddleHeight(g) - AfloatSaddle(g));
    }

    /// <summary>Si la montura salta con Espacio.</summary>
    public static bool Jumps(CreatureGenome g)
    {
        return (!NoJump.Contains(g.Species.Number)) && g.Species.LegCount >= 2 && ((g.Species.Mount == MountKind.Land) || (g.Species.Mount == MountKind.Amphibious));
    }

    /// <summary>
    /// Impulso del salto (u/s hacia arriba, la gravedad del viajero es 7):
    /// las de patas largas (ciervo, caballo) saltan más que las cortas
    /// (oso, jaguar). 0 si no salta.
    /// </summary>
    public static double JumpLift(CreatureGenome g)
    {
        return Jumps(g) ? 4.5 * (0.8 + 0.4 * D.Clamp((double)g.Species.LegLength, 0.3, 1.0)) : 0.0;
    }

    /// <summary>
    /// Peso al andar (`criaturas.md` §7.3.4): cuanto más grande, más
    /// despacio arranca, frena y gira. Tamaño acotado a 0,8–2,5.
    /// </summary>
    public static double _heft(CreatureGenome g)
    {
        return System.Math.Sqrt(D.Clamp((double)g.Size, 0.8, 2.5));
    }

    /// <summary>Giro hacia donde se camina (rad/s), parada o al paso.</summary>
    public static double FaceTurn(CreatureGenome g)
    {
        return 3.2 / D.Clamp((double)g.Size, 0.8, 2.5);
    }

    /// <summary>Cómo llega a la rapidez pedida (1/s): arranca y frena con peso.</summary>
    public static double Response(CreatureGenome g)
    {
        return 3.0 / _heft(g);
    }

    public static double Brake(CreatureGenome g)
    {
        return 4.0 / _heft(g);
    }

    /// <summary>Agarre de lado (u/s²): a toda carrera traza curvas, no pivota.</summary>
    public static double Grip(CreatureGenome g)
    {
        return 18L / _heft(g);
    }

    /// <summary>
    /// Pecho por delante de la silla (u): la cabeza y la grupa también
    /// chocan (`criaturas.md` §7.3.5).
    /// </summary>
    public static double ChestReach(CreatureGenome g)
    {
        return 0.4 * g.SpineLength;
    }

    /// <summary>
    /// Tope nadando de las monturas de agua (u/s, con Shift): 35 % del aire
    /// (§7.3.6; antes 55 %, «va súper rápido»).
    /// </summary>
    public static double WaterTop(CreatureGenome g)
    {
        return AirTop * 0.35 * _rapidity(g);
    }

    /// <summary>
    /// De la silla a la punta de la cabeza (u, en reposo) más 1,5 u de
    /// margen: la orilla se mira ahí (§7.3.6). Sin el margen, nadando la
    /// cabeza se adelanta y en la prueba quedaba sobre la playa.
    /// </summary>
    public static double HeadReach(CreatureGenome g)
    {
        return g.SpineLength * CreatureBody.SaddleShare(g.Species) + D.R(g.SpineRadii().First) + ShoreMargin;
    }

    /// <summary>
    /// Las de tierra con alas planean montadas (`criaturas.md` §17.13):
    /// toda ala tiene una función que se ve.
    /// Con medio de aire (`criaturas.md` §20), lo que diga; las clásicas
    /// con alas sin él, como hasta ahora. Las que vuelan (§20.3) planean
    /// también mientras su vuelo no esté.
    /// </summary>
    public static bool Glides(SpeciesDef s)
    {
        return (s.Mount == MountKind.Land) && (!Flies(s)) && ((s.AirStyle == AirStyle.Glide) || (s.AirStyle == AirStyle.None) && s.Wings);
    }

    /// <summary>Vuela con jinete (`criaturas.md` §20.3): despega desde el suelo.</summary>
    public static bool Flies(SpeciesDef s)
    {
        return s.FliesMounted;
    }

    /// <summary>
    /// Pesada (tamaño ≥ 1,8, §20.3): más lenta, gira más abierto y le
    /// cuesta más despegar (aleteo más bajo).  Sube igual de alto.
    /// </summary>
    public static bool HeavyFlyer(CreatureGenome g)
    {
        return g.Size >= 1.8;
    }

    /// <summary>
    /// Alas chicas, membrana o vela (`criaturas.md` §20.11): vuela sin otra
    /// limitante, pero sube más despacio, gira más abierto y se cansa antes.
    /// </summary>
    public static bool WeakFlyer(SpeciesDef s) => Flies(s) && (s.AirStyle != AirStyle.Fly);

    /// <summary>Lo que gasta de más el impulso en el aire.</summary>
    public static double AirCost(SpeciesDef s) => WeakFlyer(s) ? 1.5 : 1.0;

    /// <summary>
    /// Lo que pueden sus alas montada (null: no vuela), §20.3: aletea
    /// cuanto quiera, sin techo ([flyCeiling]).
    /// </summary>
    public static FlightAbilities Abilities(CreatureGenome g)
    {
        if (!Flies(g.Species))
        {
            return null;
        }
        bool heavy = HeavyFlyer(g);
        return new FlightAbilities(level: 5L, flapCharges: 99L, ceiling: FlyCeiling ?? DartDouble.Infinity, glideSink: heavy ? 0.5 : 0.4, flapLift: (heavy ? 2.6 : 3.0) * (WeakFlyer(g.Species) ? 0.8 : 1.0), airRecharge: 99.0, canBoost: true);
    }

    public static double GlideSpeed(CreatureGenome g)
    {
        return AirTop * 0.5 * _rapidity(g);
    }

    /// <summary>Picando planeando (S, §20.4).</summary>
    public static double GlideDiveSpeed(CreatureGenome g)
    {
        return AirTop * 0.75 * _rapidity(g);
    }

    /// <summary>
    /// Hasta qué hondura vadea una de tierra (u): el largo de sus patas.
    /// Más honda, el agua es un muro (§7.3.8).
    /// </summary>
    public static double WadeDepth(CreatureGenome g)
    {
        return System.Math.Max(0.2, g.LegLength);
    }

    /// <summary>Los números del viajero mientras la monta (null: no se monta así).</summary>
    public static FlightTuning ForGenome(CreatureGenome g)
    {
        var kind = g.Species.Mount;
        double k = _rapidity(g);
        double seat = SaddleHeight(g);
        switch (kind)
        {
            case var c4_ when c4_ == MountKind.Land:
                double top = AirTop * 0.65 * k;
                bool fly = Flies(g.Species);
                bool heavy = HeavyFlyer(g);
                double nimble = WeakFlyer(g.Species) ? 0.75 : 1.0;
                return new FlightTuning(walkSpeed: top * 0.45, runSpeed: top, swimFactor: 0.35, groundTurnRate: 2.2 / D.Clamp((double)g.Size, 0.8, 2.0), groundOffset: seat, bodyRadius: 0.3 * g.Size, jumpLift: fly ? System.Math.Max(3.2, JumpLift(g)) : JumpLift(g), stepDownToFall: 0.5 * g.Size, faceTurnRate: FaceTurn(g), groundResponse: Response(g), groundBrake: Brake(g), sideGrip: Grip(g), dodgeSideways: true, dodgeDistance: 1.2 * D.Clamp((double)g.Size, 0.8, 2.5), chestReach: ChestReach(g), eyeHeight: 0.125, wadeDepth: WadeDepth(g), swimDepth: SwimDepth(g), glideSink: Glides(g.Species) ? GlideSink : 0.0, glideSpeed: Glides(g.Species) ? GlideSpeed(g) : 0.0, glideDiveSpeed: Glides(g.Species) ? GlideDiveSpeed(g) : 0.0, glideTurnRate: Glides(g.Species) ? 2.4 : 0.0, glideCatch: Glides(g.Species) ? 1.0 + 1.2 * g.Size : 0.0, shoreReach: ChestReach(g), cruiseSpeed: fly ? (heavy ? 5.5 : 6.0) : 4.5, minAirSpeed: fly ? 3.0 : 1.5, maxSpeed: fly ? AirTop * (heavy ? 0.75 : 0.85) * nimble * k : 22.0, boostAccel: fly ? 3.0 : 5.0, airTurnRate: fly ? nimble / System.Math.Sqrt(D.Clamp((double)g.Size, 0.8, 2.5)) : 1.4, maxPitch: fly ? 0.5 * nimble : 0.6, maxDivePitch: fly ? 0.8 : 1.1, pitchResponse: fly ? 1.8 : 3.0, flapAttack: fly ? 4.0 : 8.0, liftDecay: fly ? 1.0 : 1.5, verticalResponse: fly ? 2.5 : 4.0, bankMax: fly ? 0.5 : 0.6, diveMinSink: fly ? 1e9 : 1.2, takeoffRun: fly ? top * 0.6 : 0.0, stallSpeed: fly ? 4.0 : 0.0, stallSink: fly ? 2.0 : 0.0, flapThrust: fly ? 1.0 : 0.0, flapReady: fly ? 0.35 : 1.0);
            case var c5_ when c5_ == MountKind.Water:
                // Sin patas: solo agua (§7.3.6). Rapidez de crucero manejable y
                // un tope que no marea; arranca, frena y gira con su peso.
                double top2 = WaterTop(g);
                double heft = _heft(g);
                return new FlightTuning(walkSpeed: 0.6, runSpeed: 1.0, swimFactor: top2, groundOffset: seat, bodyRadius: 0.3 * g.Size, jumpLift: 0.0, swimCruise: top2 * 0.45, waterMaxSpeed: top2, strokeBoost: top2 * 0.12, waterDrag: 0.8, buoyancy: 0.6, diveMinSink: 0.6, surfaceDive: true, faceTurnRate: 2.6 / heft, groundTurnRate: 1.6 / heft, airTurnRate: 1.6 / heft, groundResponse: 1.5 / heft, groundBrake: 2.0 / heft, sideGrip: 8L / heft, pitchResponse: 1.8, waterResponse: 1.8, waterOnly: true, shoreReach: HeadReach(g));
            case var c6_ when c6_ == MountKind.Amphibious:
                double top3 = AirTop * 0.45 * k;
                return new FlightTuning(walkSpeed: top3 * 0.4, runSpeed: top3 * 0.6, swimFactor: 1.4, groundOffset: seat, bodyRadius: 0.3 * g.Size, jumpLift: JumpLift(g) * 0.6, swimCruise: top3 * 0.4, waterMaxSpeed: top3 * 0.6, strokeBoost: top3 * 0.15, buoyancy: 0.8, diveMinSink: 0.8, surfaceDive: false, swimDepth: SwimDepth(g), faceTurnRate: System.Math.Min(3.0, FaceTurn(g)), groundResponse: Response(g), groundBrake: Brake(g), sideGrip: Grip(g), dodgeSideways: true, dodgeDistance: 1.2 * D.Clamp((double)g.Size, 0.8, 2.5), chestReach: ChestReach(g));
            case var c7_ when c7_ == MountKind.Air:
            case var c8_ when c8_ == MountKind.None:
                return null;
            default: throw new DartStateError("switch");
        }
    }
}
