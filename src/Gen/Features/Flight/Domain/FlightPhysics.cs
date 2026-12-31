// Traducido de features/flight/domain/flight_physics.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>Números de "sensación" que no dependen de la progresión.</summary>
public partial class FlightTuning
{
    /// <summary>
    /// El viajero a pie (`pesca_y_cocina.md` §5.4 y §5.5): nada hundido
    /// hasta el pecho y bucea libre en 3D. Las monturas usan sus propios
    /// números (`mount_tuning.dart`) y el ave los suyos: no lo llevan.
    /// </summary>
    public static readonly FlightTuning Traveler = new FlightTuning(swimDepth: 0.3, freeSwim: true, footMomentum: true);
    /// <summary>
    /// A pie con inercia (`flight.md` «Momentum a pie», [FootMomentum]):
    /// arranque y frenada en curva, giro más lento corriendo con derrape,
    /// rapidez que se gana bajando y se conserva al saltar y aterrizar.
    /// Solo el viajero; las monturas usan su resorte de siempre.
    /// </summary>
    public readonly bool FootMomentum;
    /// <summary>
    /// Nadando en agua honda, cuánto van los pies bajo la superficie (u):
    /// la línea del agua queda al pecho. 0: el centro va [groundOffset]
    /// sobre el agua, como antes (monturas).
    /// </summary>
    public readonly double SwimDepth;
    /// <summary>
    /// Bucea a pie (`pesca_y_cocina.md` §5.5): C se sumerge flotando en
    /// agua de al menos [diveMinDepth] u; bajo el agua, nado libre en 3D
    /// hacia [FlightInput.walk] (con la mirada), C baja y Espacio sube.
    /// </summary>
    public readonly bool FreeSwim;
    /// <summary>
    /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
    /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
    /// </summary>
    public readonly double SwimSpeed;
    /// <summary>
    /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
    /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
    /// </summary>
    public readonly double SwimBoostSpeed;
    /// <summary>
    /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
    /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
    /// </summary>
    public readonly double SwimVertical;
    /// <summary>
    /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
    /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
    /// </summary>
    public readonly double SwimResponse;
    /// <summary>
    /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
    /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
    /// </summary>
    public readonly double SwimFloat;
    /// <summary>Hondura mínima del agua (superficie − fondo, u) para sumergirse.</summary>
    public readonly double DiveMinDepth;
    /// <summary>
    /// No sale del agua (monturas de agua sin patas, `criaturas.md` §7.3.6):
    /// en la orilla se frena y se desliza a lo largo, sin trepar; al subir
    /// de un buceo queda flotando, nunca salta afuera. Si ya está en
    /// tierra (rara vez: la sacaste ahí), se arrastra como antes.
    /// </summary>
    public readonly bool WaterOnly;
    /// <summary>
    /// Con [waterOnly]: cuánto por delante de la silla va la cabeza (u). La
    /// orilla se mira ahí, así la cabeza tampoco sube a la playa.
    /// </summary>
    public readonly double ShoreReach;
    /// <summary>
    /// Monturas de tierra (`criaturas.md` §7.3.8): el agua más honda que
    /// esto (u, superficie − fondo) es un muro. Al llegar se frena y se
    /// desliza a lo largo de la orilla, igual que las de agua en tierra
    /// ([waterOnly]); la orilla se mira en la silla y [shoreReach] más
    /// adelante (el pecho). 0: sin muro.
    /// </summary>
    public readonly double WadeDepth;
    // Suelo.
    public readonly double WalkSpeed;
    // Suelo.
    public readonly double RunSpeed;
    // Suelo.
    public readonly double SwimFactor;
    // Suelo.
    public readonly double GroundTurnRate;
    /// <summary>Altura de los pies al centro del cuerpo.</summary>
    public readonly double GroundOffset;
    /// <summary>Radio del cuerpo para chocar con rocas y árboles.</summary>
    public readonly double BodyRadius;
    public readonly double JumpLift;
    /// <summary>
    /// Bajada mínima (u/s) para que W y S cuenten como picada y frenado
    /// cayendo (`mount.md` §13.1): por debajo es un salto, no caída libre.
    /// </summary>
    public readonly double DiveFromSink;
    /// <summary>Si el suelo baja más que esto de un paso a otro, te caes (y planeas).</summary>
    public readonly double StepDownToFall;
    // Aire.
    public readonly double CruiseSpeed;
    // Aire.
    public readonly double MinAirSpeed;
    // Aire.
    public readonly double MaxSpeed;
    // Aire.
    public readonly double BoostAccel;
    public readonly double Gravity;
    public readonly double Drag;
    public readonly double AirTurnRate;
    public readonly double MaxPitch;
    public readonly double PitchResponse;
    /// <summary>
    /// Arrastre cuando vas más rápido que el crucero: bajo, para que la
    /// rapidez ganada en picada dure y se pueda "jugar" con el planeo
    /// (picar, ganar rapidez, subir con ella).
    /// </summary>
    public readonly double MomentumDrag;
    /// <summary>
    /// Cuánto se puede apuntar la nariz hacia abajo (más que hacia arriba):
    /// picadas de verdad, de ~63°.
    /// </summary>
    public readonly double MaxDivePitch;
    /// <summary>Qué tan rápido se desvanece el empuje de un aleteo.</summary>
    public readonly double LiftDecay;
    /// <summary>Qué tan rápido llega el empuje del aleteo (más alto = más brusco).</summary>
    public readonly double FlapAttack;
    /// <summary>
    /// Inercia vertical: qué tan rápido la velocidad vertical alcanza la
    /// que piden las alas, el planeo y las corrientes.
    /// </summary>
    public readonly double VerticalResponse;
    // Energía.
    public readonly double GroundRecharge;
    // Energía.
    public readonly double UpdraftRecharge;
    // Techo suave.
    public readonly double CeilingBand;
    // Techo suave.
    public readonly double AboveCeilingSink;
    public readonly double BankMax;
    /// <summary>
    /// Velocidad de caída mínima al tocar el agua para zambullirse (si no,
    /// te quedas nadando en la superficie).
    /// </summary>
    public readonly double DiveMinSink;
    /// <summary>
    /// Monturas de tierra con alas (`criaturas.md` §17.13): en una caída de
    /// verdad (más que un salto, ~2,6 u) abren las alas y bajan planeando a
    /// lo más [glideSink] u/s, hacia [glideSpeed] u/s adelante. Con W
    /// bajan más rápido. 0: no planea.
    /// </summary>
    public readonly double GlideSink;
    /// <summary>
    /// Monturas de tierra con alas (`criaturas.md` §17.13): en una caída de
    /// verdad (más que un salto, ~2,6 u) abren las alas y bajan planeando a
    /// lo más [glideSink] u/s, hacia [glideSpeed] u/s adelante. Con W
    /// bajan más rápido. 0: no planea.
    /// </summary>
    public readonly double GlideSpeed;
    /// <summary>
    /// El planeo montado (`criaturas.md` §20.4):
    /// - [glideDiveSpeed]: la rapidez a la que va picando (S);
    /// - [glideThermal]: qué parte del empuje de una térmica la sube;
    /// - [glideClimb]: lo que sube remontando con Shift (u/s, neto), hasta
    ///   [glideClimbCeiling] u sobre el suelo;
    /// - [glideOpenHeight]: con al menos esto debajo, Espacio abre el planeo
    ///   aunque sea un salto.
    /// </summary>
    public readonly double GlideDiveSpeed;
    /// <summary>
    /// El planeo montado (`criaturas.md` §20.4):
    /// - [glideDiveSpeed]: la rapidez a la que va picando (S);
    /// - [glideThermal]: qué parte del empuje de una térmica la sube;
    /// - [glideClimb]: lo que sube remontando con Shift (u/s, neto), hasta
    ///   [glideClimbCeiling] u sobre el suelo;
    /// - [glideOpenHeight]: con al menos esto debajo, Espacio abre el planeo
    ///   aunque sea un salto.
    /// </summary>
    public readonly double GlideThermal;
    /// <summary>
    /// El planeo montado (`criaturas.md` §20.4):
    /// - [glideDiveSpeed]: la rapidez a la que va picando (S);
    /// - [glideThermal]: qué parte del empuje de una térmica la sube;
    /// - [glideClimb]: lo que sube remontando con Shift (u/s, neto), hasta
    ///   [glideClimbCeiling] u sobre el suelo;
    /// - [glideOpenHeight]: con al menos esto debajo, Espacio abre el planeo
    ///   aunque sea un salto.
    /// </summary>
    public readonly double GlideClimb;
    /// <summary>
    /// El planeo montado (`criaturas.md` §20.4):
    /// - [glideDiveSpeed]: la rapidez a la que va picando (S);
    /// - [glideThermal]: qué parte del empuje de una térmica la sube;
    /// - [glideClimb]: lo que sube remontando con Shift (u/s, neto), hasta
    ///   [glideClimbCeiling] u sobre el suelo;
    /// - [glideOpenHeight]: con al menos esto debajo, Espacio abre el planeo
    ///   aunque sea un salto.
    /// </summary>
    public readonly double GlideClimbCeiling;
    public readonly double GlideOpenHeight;
    /// <summary>
    /// Giro planeando (rad/s; 0: el de la caída) y hasta dónde toman las
    /// alas una térmica (u desde el centro del cuerpo): con el giro y el
    /// radio de una columna (3–6 u) a 8–11 u/s, si no, se salía de ella en
    /// cada vuelta y nunca subía (§20.4).
    /// </summary>
    public readonly double GlideTurnRate;
    /// <summary>
    /// Giro planeando (rad/s; 0: el de la caída) y hasta dónde toman las
    /// alas una térmica (u desde el centro del cuerpo): con el giro y el
    /// radio de una columna (3–6 u) a 8–11 u/s, si no, se salía de ella en
    /// cada vuelta y nunca subía (§20.4).
    /// </summary>
    public readonly double GlideCatch;
    /// <summary>
    /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
    /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
    ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
    ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
    /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
    ///   sostienen y se hunde hasta [stallSink] u/s más.
    /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
    /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
    ///   fracción de `flapLift` (1: cuando quieras).
    /// </summary>
    public readonly double TakeoffRun;
    /// <summary>
    /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
    /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
    ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
    ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
    /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
    ///   sostienen y se hunde hasta [stallSink] u/s más.
    /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
    /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
    ///   fracción de `flapLift` (1: cuando quieras).
    /// </summary>
    public readonly double StallSpeed;
    /// <summary>
    /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
    /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
    ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
    ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
    /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
    ///   sostienen y se hunde hasta [stallSink] u/s más.
    /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
    /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
    ///   fracción de `flapLift` (1: cuando quieras).
    /// </summary>
    public readonly double StallSink;
    /// <summary>
    /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
    /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
    ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
    ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
    /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
    ///   sostienen y se hunde hasta [stallSink] u/s más.
    /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
    /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
    ///   fracción de `flapLift` (1: cuando quieras).
    /// </summary>
    public readonly double FlapThrust;
    /// <summary>
    /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
    /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
    ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
    ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
    /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
    ///   sostienen y se hunde hasta [stallSink] u/s más.
    /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
    /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
    ///   fracción de `flapLift` (1: cuando quieras).
    /// </summary>
    public readonly double FlapReady;
    /// <summary>Rapidez a la que tiende el buceo, el freno del agua y el tope.</summary>
    public readonly double SwimCruise;
    /// <summary>Rapidez a la que tiende el buceo, el freno del agua y el tope.</summary>
    public readonly double WaterDrag;
    /// <summary>Rapidez a la que tiende el buceo, el freno del agua y el tope.</summary>
    public readonly double WaterMaxSpeed;
    /// <summary>Empujón de cada brazada (Espacio bajo el agua).</summary>
    public readonly double StrokeBoost;
    /// <summary>Cuánto te empuja el agua hacia arriba.</summary>
    public readonly double Buoyancy;
    /// <summary>Inercia vertical bajo el agua (más baja que en el aire: el agua pesa).</summary>
    public readonly double WaterResponse;
    /// <summary>
    /// Velocidad de subida mínima al salir para salir volando (si no, te
    /// quedas flotando en la superficie).
    /// </summary>
    public readonly double BreachMinClimb;
    /// <summary>
    /// Qué tan rápido gira el cuerpo hacia donde se camina (rad/s) cuando
    /// se camina en relación a la cámara.
    /// </summary>
    public readonly double FaceTurnRate;
    /// <summary>
    /// Velocidad final cayendo con los brazos abiertos, en picada (W) y
    /// frenando (S).
    /// </summary>
    public readonly double SkydiveTerminal;
    /// <summary>
    /// Velocidad final cayendo con los brazos abiertos, en picada (W) y
    /// frenando (S).
    /// </summary>
    public readonly double DiveTerminal;
    /// <summary>
    /// Velocidad final cayendo con los brazos abiertos, en picada (W) y
    /// frenando (S).
    /// </summary>
    public readonly double BrakeTerminal;
    /// <summary>Giro con A/D y freno de la rapidez horizontal cayendo.</summary>
    public readonly double FallTurnRate;
    /// <summary>Giro con A/D y freno de la rapidez horizontal cayendo.</summary>
    public readonly double FallDrag;
    /// <summary>Caer más rápido que esto da una voltereta de [tumbleTime] s.</summary>
    public readonly double TumbleImpact;
    /// <summary>Caer más rápido que esto da una voltereta de [tumbleTime] s.</summary>
    public readonly double TumbleTime;
    /// <summary>
    /// Altura de los ojos sobre el centro del cuerpo: dónde va la cámara en
    /// primera persona (`loop_criaturas.md` §14). Con el viajero de pie, el
    /// centro queda a [groundOffset] del suelo.
    /// </summary>
    public readonly double EyeHeight;
    /// <summary>Cuánto dura la rodada (s) y cuánto avanza (u).</summary>
    public readonly double DodgeTime;
    /// <summary>Cuánto dura la rodada (s) y cuánto avanza (u).</summary>
    public readonly double DodgeDistance;
    /// <summary>Espera entre una esquiva y la siguiente (s), contada desde que termina.</summary>
    public readonly double DodgeCooldown;
    /// <summary>Los primeros segundos de la esquiva no le pegan las técnicas (§6.6).</summary>
    public readonly double DodgeInvulnerable;
    /// <summary>
    /// En la superficie, mantener C bucea (monturas de agua, `mount.md`
    /// §18.4).
    /// </summary>
    public readonly bool SurfaceDive;
    /// <summary>
    /// Nunca se posa en el agua: la roza planeando (el ave, `mount.md`
    /// §18.2).
    /// </summary>
    public readonly bool HoverOverWater;
    /// <summary>
    /// Qué tan rápido llega a la rapidez pedida en el suelo (1/s, resorte
    /// exponencial): acelerando y frenando. A pie, 8 (casi al instante); las
    /// monturas, menos cuanto más grandes (`criaturas.md` §7.3.4).
    /// </summary>
    public readonly double GroundResponse;
    /// <summary>
    /// Qué tan rápido llega a la rapidez pedida en el suelo (1/s, resorte
    /// exponencial): acelerando y frenando. A pie, 8 (casi al instante); las
    /// monturas, menos cuanto más grandes (`criaturas.md` §7.3.4).
    /// </summary>
    public readonly double GroundBrake;
    /// <summary>
    /// Aceleración de lado máxima en el suelo (u/s²): a toda carrera gira
    /// como mucho `sideGrip / rapidez` rad/s, así una montura grande traza
    /// curvas en vez de pivotar (`criaturas.md` §7.3.4). A pie, sin tope.
    /// </summary>
    public readonly double SideGrip;
    /// <summary>
    /// La esquiva es un salto lateral que no cambia hacia dónde mira (la
    /// montura, `combate.md` §14); si no, la rodada de a pie.
    /// </summary>
    public readonly bool DodgeSideways;
    /// <summary>
    /// Cuánto va el pecho por delante del centro (u; la grupa, 0,8 de eso
    /// por detrás): montado en una criatura larga, también chocan ahí
    /// (`criaturas.md` §7.3.5). 0: no se prueba.
    /// </summary>
    public readonly double ChestReach;

    public FlightTuning(double walkSpeed = 2.2, double runSpeed = 4.2, double swimFactor = 0.55, double groundTurnRate = 2.6, double groundOffset = 0.12, double bodyRadius = 0.15, double jumpLift = 3.2, double stepDownToFall = 0.35, double cruiseSpeed = 4.5, double minAirSpeed = 1.5, double maxSpeed = 22.0, double boostAccel = 5.0, double gravity = 7.0, double diveFromSink = 6.0, double drag = 0.6, double momentumDrag = 0.08, double airTurnRate = 1.4, double maxPitch = 0.6, double maxDivePitch = 1.1, double pitchResponse = 3.0, double liftDecay = 1.5, double flapAttack = 8.0, double verticalResponse = 4.0, double groundRecharge = 2.5, double updraftRecharge = 1.2, double ceilingBand = 6.0, double aboveCeilingSink = 1.5, double bankMax = 0.6, double diveMinSink = 1.2, double swimCruise = 2.0, double waterDrag = 1.1, double waterMaxSpeed = 9.0, double strokeBoost = 2.2, double buoyancy = 1.4, double waterResponse = 2.5, double breachMinClimb = 1.0, double faceTurnRate = 10.0, double skydiveTerminal = 12.0, double diveTerminal = 30.0, double brakeTerminal = 8.0, double fallTurnRate = 1.6, double fallDrag = 0.6, double tumbleImpact = 9.0, double tumbleTime = 0.9, double eyeHeight = 0.125, double dodgeTime = 0.35, double dodgeDistance = 2.0, double dodgeCooldown = 0.6, double dodgeInvulnerable = 0.2, bool surfaceDive = false, bool hoverOverWater = false, double groundResponse = 8.0, double groundBrake = 8.0, double sideGrip = double.PositiveInfinity, bool dodgeSideways = false, double chestReach = 0.0, double swimDepth = 0.0, double glideSink = 0.0, double glideSpeed = 0.0, double glideDiveSpeed = 0.0, double glideThermal = 0.8, double glideClimb = 1.8, double glideClimbCeiling = 40.0, double glideOpenHeight = 3.0, double glideTurnRate = 0.0, double glideCatch = 0.0, double takeoffRun = 0.0, double stallSpeed = 0.0, double stallSink = 0.0, double flapThrust = 0.0, double flapReady = 1.0, bool freeSwim = false, double swimSpeed = 1.4, double swimBoostSpeed = 2.2, double swimVertical = 1.0, double swimResponse = 3.0, double swimFloat = 0.15, double diveMinDepth = 0.9, bool waterOnly = false, double shoreReach = 0.0, bool footMomentum = false, double wadeDepth = 0.0)
    {
        this.WalkSpeed = walkSpeed;
        this.RunSpeed = runSpeed;
        this.SwimFactor = swimFactor;
        this.GroundTurnRate = groundTurnRate;
        this.GroundOffset = groundOffset;
        this.BodyRadius = bodyRadius;
        this.JumpLift = jumpLift;
        this.StepDownToFall = stepDownToFall;
        this.CruiseSpeed = cruiseSpeed;
        this.MinAirSpeed = minAirSpeed;
        this.MaxSpeed = maxSpeed;
        this.BoostAccel = boostAccel;
        this.Gravity = gravity;
        this.DiveFromSink = diveFromSink;
        this.Drag = drag;
        this.MomentumDrag = momentumDrag;
        this.AirTurnRate = airTurnRate;
        this.MaxPitch = maxPitch;
        this.MaxDivePitch = maxDivePitch;
        this.PitchResponse = pitchResponse;
        this.LiftDecay = liftDecay;
        this.FlapAttack = flapAttack;
        this.VerticalResponse = verticalResponse;
        this.GroundRecharge = groundRecharge;
        this.UpdraftRecharge = updraftRecharge;
        this.CeilingBand = ceilingBand;
        this.AboveCeilingSink = aboveCeilingSink;
        this.BankMax = bankMax;
        this.DiveMinSink = diveMinSink;
        this.SwimCruise = swimCruise;
        this.WaterDrag = waterDrag;
        this.WaterMaxSpeed = waterMaxSpeed;
        this.StrokeBoost = strokeBoost;
        this.Buoyancy = buoyancy;
        this.WaterResponse = waterResponse;
        this.BreachMinClimb = breachMinClimb;
        this.FaceTurnRate = faceTurnRate;
        this.SkydiveTerminal = skydiveTerminal;
        this.DiveTerminal = diveTerminal;
        this.BrakeTerminal = brakeTerminal;
        this.FallTurnRate = fallTurnRate;
        this.FallDrag = fallDrag;
        this.TumbleImpact = tumbleImpact;
        this.TumbleTime = tumbleTime;
        this.EyeHeight = eyeHeight;
        this.DodgeTime = dodgeTime;
        this.DodgeDistance = dodgeDistance;
        this.DodgeCooldown = dodgeCooldown;
        this.DodgeInvulnerable = dodgeInvulnerable;
        this.SurfaceDive = surfaceDive;
        this.HoverOverWater = hoverOverWater;
        this.GroundResponse = groundResponse;
        this.GroundBrake = groundBrake;
        this.SideGrip = sideGrip;
        this.DodgeSideways = dodgeSideways;
        this.ChestReach = chestReach;
        this.SwimDepth = swimDepth;
        this.GlideSink = glideSink;
        this.GlideSpeed = glideSpeed;
        this.GlideDiveSpeed = glideDiveSpeed;
        this.GlideThermal = glideThermal;
        this.GlideClimb = glideClimb;
        this.GlideClimbCeiling = glideClimbCeiling;
        this.GlideOpenHeight = glideOpenHeight;
        this.GlideTurnRate = glideTurnRate;
        this.GlideCatch = glideCatch;
        this.TakeoffRun = takeoffRun;
        this.StallSpeed = stallSpeed;
        this.StallSink = stallSink;
        this.FlapThrust = flapThrust;
        this.FlapReady = flapReady;
        this.FreeSwim = freeSwim;
        this.SwimSpeed = swimSpeed;
        this.SwimBoostSpeed = swimBoostSpeed;
        this.SwimVertical = swimVertical;
        this.SwimResponse = swimResponse;
        this.SwimFloat = swimFloat;
        this.DiveMinDepth = diveMinDepth;
        this.WaterOnly = waterOnly;
        this.ShoreReach = shoreReach;
        this.FootMomentum = footMomentum;
        this.WadeDepth = wadeDepth;
    }
}

/// <summary>
/// Movimiento del viajero sobre un planeta esférico: caminar, saltar,
/// planear, aletear y aterrizar.
///
/// La gravedad siempre apunta al centro, así que "arriba" cambia según dónde
/// estés: puedes dar la vuelta al mundo volando derecho.
/// </summary>
public partial class FlightPhysics
{
    /// <summary>
    /// Alto (u) del centro de las esferas bajas del pecho y la grupa
    /// montado (`criaturas.md` §7.3.5).
    /// </summary>
    public const double ChestKnee = 0.15;
    /// <summary>
    /// Rozando el agua planeando (ave, `mount.md` §18.2): a esta altura
    /// sobre ella. La estela la pone su `WakeEmitter` (`water.md` §11.2).
    /// </summary>
    public const double SkimHeight = 0.3;
    /// <summary>
    /// Herramientas de desarrollo (`herramientas_dev.md` §4): el viajero
    /// vuela libre (sin gravedad ni choques). Espacio sube, [devFlyDown]
    /// baja, Mayús va rápido. No se guarda.
    /// </summary>
    public static bool DevFly = false;
    /// <summary>Lo pone la vista con C mantenida (a pie, C no llega a [FlightInput]).</summary>
    public static bool DevFlyDown = false;
    /// <summary>
    /// Trepar lo picado (`picar.md` §6): a qué rapidez sube (u/s), cuánto
    /// aprieta contra la pared y cuánto hay que ir hacia ella (coseno).
    /// </summary>
    public const double ClimbSpeed = 1.5;
    /// <summary>
    /// Trepar lo picado (`picar.md` §6): a qué rapidez sube (u/s), cuánto
    /// aprieta contra la pared y cuánto hay que ir hacia ella (coseno).
    /// </summary>
    public const double ClimbPress = 0.9;
    /// <summary>
    /// Trepar lo picado (`picar.md` §6): a qué rapidez sube (u/s), cuánto
    /// aprieta contra la pared y cuánto hay que ir hacia ella (coseno).
    /// </summary>
    public const double ClimbFacing = 0.35;
    /// <summary>Cuánto se aparta de la pared al topar un saliente (s).</summary>
    public const double ClimbAround = 0.2;
    /// <summary>Con qué rapidez resbala de un borde quien quedó apoyado en él (u/s).</summary>
    public const double LipSlide = 0.8;
    /// <summary>
    /// Picada mirando abajo (`mount.md` §23): lo más empinado (rad, casi a
    /// plomo), qué tan rápido baja la nariz (1/s), la rapidez a plomo (u/s) y
    /// lo que pierde por segundo al enderezar.
    /// </summary>
    public const double SteepestDive = 1.45, DiveResponse = 3.5, DiveSpeed = 32.0, DiveBleed = 5.0;
    /// <summary>Lo que le cuesta subir a la montura que vuela (del peso) y lo que baja con C (u/s).</summary>
    public const double BeatClimbCost = 0.15, DescendSink = 2.5;
    /// <summary>Frenado contra la orilla (1/s) cuando se va de frente.</summary>
    public const double ShoreBrake = 8.0;
    /// <summary>
    /// Lo mismo contra el agua honda de las de tierra (§7.3.8): arrancan
    /// con más fuerza que las de agua; con 8 seguían «corriendo» a 1,1–1,5
    /// u/s de frente al muro (en la prueba). Con 30, &lt; 1.
    /// </summary>
    public const double WallBrake = 30.0;
    public readonly FlightWorld World;
    /// <summary>Cambia con la progresión; se puede reemplazar en cualquier momento.</summary>
    public FlightAbilities Abilities;
    /// <summary>
    /// La brisa de las plumas (`fauna_por_planeta.md` §5): cuánto rinde el
    /// impulso y cuánto sube la rapidez máxima con impulso (1 = sin plumas).
    /// Planeando, [topSpeedScale] también sube la rapidez hacia adelante.
    /// </summary>
    public double BoostScale = 1.0;
    /// <summary>
    /// La brisa de las plumas (`fauna_por_planeta.md` §5): cuánto rinde el
    /// impulso y cuánto sube la rapidez máxima con impulso (1 = sin plumas).
    /// Planeando, [topSpeedScale] también sube la rapidez hacia adelante.
    /// </summary>
    public double TopSpeedScale = 1.0;
    /// <summary>
    /// El equipo de la montura (§5): × de lo que cae planeando (amuleto de
    /// planeo, arnés) y × del nado (aletas). 1 sin efecto.
    /// </summary>
    public double GlideScale = 1.0;
    /// <summary>
    /// El equipo de la montura (§5): × de lo que cae planeando (amuleto de
    /// planeo, arnés) y × del nado (aletas). 1 sin efecto.
    /// </summary>
    public double SwimScale = 1.0;
    /// <summary>
    /// La comida de la montura (`pesca_y_cocina.md` §6.5): × la carrera y
    /// el nado con boost (1 sin efecto).
    /// </summary>
    public double RunScale = 1.0;
    public readonly FlightTuning Tuning;
    /// <summary>
    /// Clima (`clima.md` §10.9), lo pone el juego cada cuadro:
    /// - [gust]: ráfaga de tormenta (u/s, mundo) que empuja en el aire (en
    ///   vuelo, cayendo o planeando; nunca en el suelo). Ya viene con tope.
    /// - [groundSpeedScale]: caminar en nieve honda es más lento (1 normal).
    /// - [airDrain]: aleteos (cargas/s) que cuesta volar en tormenta: la
    ///   montura se cansa más.
    /// </summary>
    public Vector3 Gust = new Vector3(default(Vector3.CtorZero));
    public double GroundSpeedScale = 1.0;
    public double AirDrain = 0.0;
    /// <summary>
    /// Si tiene alas que aletean (el ave). Sin ellas (el viajero) todo lo
    /// que deja el suelo cae: caída libre, picada o planeo corto.
    /// </summary>
    public readonly bool CanFly;
    /// <summary>
    /// El hilo prendido del viajero a pie, o null (lo pone la vista del
    /// gancho). Se quita solo al llegar o al soltarse con Espacio.
    /// </summary>
    public GrappleLine Grapple;
    /// <summary>
    /// Llegó al ancla en este paso (la vista monta o suena); la lee y la
    /// apaga quien la use.
    /// </summary>
    public bool GrappleArrived = false;
    /// <summary>El hilo de Viento del viajero (planear), o null si no lo tiene.</summary>
    public GlideLevel FootGlide;
    public FlightState _climber;
    public double _climbLen = 0.0;
    public double _climbAway = 0.0;
    /// <summary>La altura del agua en el paso anterior del que flota ([_floating]).</summary>
    public double? _floatSurface;
    public FlightState _floating;

    public FlightPhysics(FlightWorld world, FlightAbilities abilities = null, FlightTuning tuning = null, bool canFly = true)
    {
        abilities ??= new FlightAbilities(level: 1L, flapCharges: 2L, ceiling: 16.0, glideSink: 0.6, flapLift: 2.6, airRecharge: 0.0, canBoost: false);
        tuning ??= new FlightTuning();
        this.World = world;
        this.Abilities = abilities;
        this.Tuning = tuning;
        this.CanFly = canFly;
    }

    /// <summary>Avanza [s] un paso de [dt] segundos (lo modifica en el lugar).</summary>
    public void Step(FlightState s, FlightInput input, double dt)
    {
        bool pressed = input.Action && (!s.ActionHeld);
        s.ActionHeld = input.Action;
        s.Impact = 0.0;
        if (s.Mode != MotionMode.Falling)
        {
            var o1_ = s;
            o1_.Hop = false;
            o1_.WingsShut = false;
        }
        s.DodgeCooldown = System.Math.Max(0.0, s.DodgeCooldown - dt);
        if ((!s.IsGrounded) && s.Dodge > 0L)
        {
            // Se acabó el suelo a mitad de la rodada: se corta.
            var o2_ = s;
            o2_.Dodge = 0.0;
            o2_.DodgeCooldown = Tuning.DodgeCooldown;
        }
        if (DevFly && (!CanFly))
        {
            _devFly(s, input, dt);
            return;
        }
        if (!s.IsGrounded)
        {
            _floatSurface = null;
        }
        if (s.Mode != MotionMode.Falling)
        {
            var o3_ = s;
            o3_.Gliding = false;
            o3_.Fling = false;
        }
        GrappleLine line = CanFly ? (GrappleLine)(null) : (GrappleLine)(Grapple);
        if ((line is null) || s.IsDiving)
        {
            s.Hooked = false;
        }
        else
        {
            _swing(s, line, input, pressed, dt);
            return;
        }
        switch (s.Mode)
        {
            case var c4_ when c4_ == MotionMode.Grounded:
                _ground(s, input, pressed, dt);
                break;
            case var c5_ when c5_ == MotionMode.Airborne:
                _air(s, input, pressed, dt);
                break;
            case var c6_ when c6_ == MotionMode.Falling:
                _fall(s, input, pressed, dt);
                break;
            case var c7_ when c7_ == MotionMode.Diving:
                _dive(s, input, pressed, dt);
                break;
            default: throw new DartStateError("switch");
        }
        s.Charges = D.Clamp((double)s.Charges, 0.0, (double)Abilities.FlapCharges);
    }

    /// <summary>Volar libre (u/s): normal, con Shift y lo más que alcanza con Shift mantenido.</summary>
    public const double DevSlow = 12, DevFast = 45, DevFastest = 220, DevRushTime = 3;
    public double _devRush = 0;

    public void _devFly(FlightState s, FlightInput input, double dt)
    {
        var up = s.Position.Normalized();
        var move = (input.Walk is { } t8_ ? t8_.Clone() : default(Vector3)) ?? (s.Forward * input.Pitch);
        move.Sub(up * move.Dot(up));
        double rise = (input.Action ? 1.0 : 0.0) - (DevFlyDown ? 1.0 : 0.0);
        // Con Shift acelera mientras se mantiene: rápido para cruzar el mundo
        // y sin perder el control al soltarlo (`herramientas_dev.md` §3).
        bool goes = move.Length2 > 1e-6 || rise != 0;
        _devRush = (input.Boost && goes) ? System.Math.Min(1.0, _devRush + dt / DevRushTime) : 0.0;
        double speed = input.Boost ? DevFast + (DevFastest - DevFast) * _devRush * _devRush : DevSlow;
        s.Position.AddScaled(move, speed * dt);
        s.Position.AddScaled(up, rise * speed * dt);
        // Nunca bajo el suelo.
        double floor = World.SurfaceRadius(s.Position.Normalized()) + 0.05;
        if (s.Position.Length < floor)
        {
            s.Position.SetFrom(s.Position.Normalized() * floor);
        }
        if (move.Length2 > 1e-6)
        {
            s.Forward = move.Normalized();
        }
        var o9_ = s;
        o9_.Mode = MotionMode.Airborne;
        o9_.Speed = 0.0;
    }

    /// <summary>
    /// Pone la velocidad [v] (mundo) en el estado: lo horizontal manda hacia
    /// dónde mira el cuerpo.
    /// </summary>
    public void _setVelocity(FlightState s, Vector3 v)
    {
        var up = s.Up;
        s.Climb = v.Dot(up);
        var flat = v - (up * s.Climb);
        double h = flat.Length;
        if (h > 0.05)
        {
            s.Forward = flat / h;
        }
        var o10_ = s;
        o10_.Speed = h;
        o10_.Drift.SetZero();
    }

    /// <summary>Suelta el gancho conservando todo el impulso.</summary>
    public void ReleaseGrapple(FlightState s)
    {
        Grapple = null;
        if (!s.Hooked)
        {
            return;
        }
        var o11_ = s;
        o11_.Hooked = false;
        o11_.Fling = s.IsFalling;
        o11_.Hop = s.IsFalling;
    }

    /// <summary>Colgado del gancho (`santuarios_y_mazmorras.md` §3.2).</summary>
    public void _swing(FlightState s, GrappleLine line, FlightInput input, bool pressed, double dt)
    {
        var t = Tuning;
        if (!s.Hooked)
        {
            var v2 = s.Velocity;
            if (s.IsGrounded)
            {
                v2.AddScaled(s.Up, System.Math.Max(0.0, 1.6 - v2.Dot(s.Up)));
            }
            var o12_ = s;
            o12_.Mode = MotionMode.Falling;
            o12_.Hooked = true;
            o12_.Gliding = false;
            o12_.Sliding = false;
            o12_.InWater = false;
            o12_.Afloat = false;
            o12_.Lift = 0.0;
            o12_.FlapPower = 0.0;
            o12_.Tumble = 0.0;
            _setVelocity(s, v2);
        }
        var v = line.Swing(s.Position, s.Velocity, s.Up, input.Walk, t.Gravity, dt);
        if (pressed)
        {
            v.AddScaled(s.Up, GrappleTuning.JumpOff);
            _setVelocity(s, v);
            ReleaseGrapple(s);
            _reproject(s);
            return;
        }
        var next = s.Position + (v * dt);
        var push = World.ObstaclePush(next, t.BodyRadius);
        if (push is not null)
        {
            next = next + push;
            var n = push.Normalized();
            double into = v.Dot(n);
            if (into < 0L)
            {
                v.AddScaled(n, -into);
            }
        }
        var dir = next.Normalized();
        double floor = World.SurfaceRadius(dir) + t.GroundOffset;
        double under = floor - next.Length;
        if (under > 0L)
        {
            if (under > 0.45)
            {
                // Una pared: no se sube de golpe; se trepa pegado a ella.
                var up = s.Up;
                double rise = System.Math.Max(v.Dot(up), System.Math.Min(v.Length, 6.0));
                next = s.Position + (up * (rise * dt));
                v.SetFrom(up * rise);
            }
            else
            {
                next = dir * floor;
                double down = v.Dot(dir);
                if (down < 0L)
                {
                    v.AddScaled(dir, -down);
                }
            }
        }
        s.Position = next;
        _setVelocity(s, v);
        var o13_ = s;
        o13_.Updraft = 0.0;
        o13_.WingPhase += dt * 1.5;
        o13_.PitchAngle += (0L - s.PitchAngle) * _ease(6.0, dt);
        o13_.Bank += (0L - s.Bank) * _ease(4.0, dt);
        if (line.Anchor().DistanceTo(s.Position) < line.Arrive)
        {
            s.Climb = System.Math.Max(s.Climb * 0.5, GrappleTuning.Mantle);
            s.Speed = System.Math.Min(s.Speed, 5.0);
            ReleaseGrapple(s);
            GrappleArrived = true;
        }
        _reproject(s);
    }

    /// <summary>
    /// La tela de luz abierta (§3.1): Espacio apretado en el aire la abre y
    /// soltarlo la cierra.
    /// </summary>
    public void _stepFootGlide(FlightState s, FlightInput input, bool pressed)
    {
        if ((FootGlide is null) || (!Tuning.FootMomentum))
        {
            s.Gliding = false;
            return;
        }
        if (s.Gliding && (!input.Action))
        {
            var o14_ = s;
            o14_.Gliding = false;
            o14_.Fling = true;
            o14_.Hop = true;
        }
        else if ((!s.Gliding) && pressed)
        {
            double below = s.Position.Length - World.SurfaceRadius(s.Position.Normalized()) - Tuning.GroundOffset;
            if (below >= global::Worldloom.Features.Flight.Domain.FootGlide.OpenHeight)
            {
                s.Gliding = true;
            }
        }
    }

    public void _glideOnFoot(FlightState s, FlightInput input, double dt)
    {
        var level = FootGlide;
        var o15_ = s;
        o15_.Updraft = global::Worldloom.Features.Flight.Domain.FootGlide.Thermal * World.Updraft(s.Position);
        o15_.Hop = false;
        double sinkTo = (-level.Sink) + s.Updraft;
        if (s.Climb > sinkTo + 0.2 && s.Updraft <= 0L)
        {
            // Venía subiendo: sigue su arco y se acomoda sin tirón.
            s.Climb = System.Math.Max(sinkTo, s.Climb - Tuning.Gravity * 0.8 * dt);
        }
        else
        {
            s.Climb += (sinkTo - s.Climb) * _ease(global::Worldloom.Features.Flight.Domain.FootGlide.CatchRate, dt);
        }
        double turned = 0.0;
        var w = input.Walk;
        double ahead = input.Pitch;
        if (w is not null)
        {
            var flat = w - (s.Up * w.Dot(s.Up));
            // Con S se frena sin darse vuelta.
            if (flat.Length > 0.05 && ahead > (-0.3))
            {
                var d = flat.Normalized();
                double angle = System.Math.Atan2(s.Forward.Cross(d).Dot(s.Up), s.Forward.Dot(d));
                turned = D.Clamp((double)angle, (-global::Worldloom.Features.Flight.Domain.FootGlide.TurnRate) * dt, global::Worldloom.Features.Flight.Domain.FootGlide.TurnRate * dt);
                _yaw(s, turned);
            }
        }
        double target = (ahead > 0.3) ? level.Fast : ((ahead < (-0.3)) ? global::Worldloom.Features.Flight.Domain.FootGlide.Slow : level.Cruise);
        double rate = (s.Speed > target && ahead > (-0.3)) ? global::Worldloom.Features.Flight.Domain.FootGlide.CarryRate : global::Worldloom.Features.Flight.Domain.FootGlide.SpeedRate;
        s.Speed += (target - s.Speed) * _ease(rate, dt);
        s.Drift.Scale(System.Math.Exp((-3L) * dt));
        double lean = D.Clamp((double)(turned / (global::Worldloom.Features.Flight.Domain.FootGlide.TurnRate * dt)), -1.0, 1.0);
        s.Bank += (lean * 0.35 - s.Bank) * _ease(4.0, dt);
        s.PitchAngle += (0L - s.PitchAngle) * _ease(4.0, dt);
    }

    /// <summary>
    /// Volando con el impulso del gancho: casi no se frena y WASD lo dirige
    /// un poco, sin regalar rapidez.
    /// </summary>
    public void _flingControl(FlightState s, Vector3 walk, double dt)
    {
        if (walk is null)
        {
            return;
        }
        var up = s.Up;
        var v = (s.Forward * s.Speed) + s.Drift;
        double most = System.Math.Max(v.Length, Tuning.RunSpeed);
        v.AddScaled(walk - (up * walk.Dot(up)), GrappleTuning.AirControl * dt);
        if (v.Length > most)
        {
            v.Scale(most / v.Length);
        }
        double climb = s.Climb;
        _setVelocity(s, v);
        s.Climb = climb;
    }

    /// <summary>
    /// Altura sobre lo que hay debajo (suelo o agua). El techo de las alas
    /// se mide desde aquí: con montañas de más de 100 unidades, un techo
    /// medido desde el mar no dejaría ni aletear en una ladera.
    /// </summary>
    public double AltitudeOf(FlightState s)
    {
        double r = s.Position.Length;
        return r - World.SurfaceRadius(s.Position / r);
    }

    /// <summary>
    /// Si está en los primeros [FlightTuning.dodgeInvulnerable] s de una
    /// esquiva: las técnicas no le pegan (`loop_criaturas.md` §6.6).
    /// </summary>
    public bool Invulnerable(FlightState s)
    {
        return s.Dodge > Tuning.DodgeTime - Tuning.DodgeInvulnerable;
    }

    /// <summary>1 lejos del techo, 0 en el techo: cuánto rinden los aleteos y el aire.</summary>
    public double CeilingFactor(FlightState s)
    {
        return double.IsInfinity(Abilities.Ceiling) ? 1.0 : 1L - _smooth(Abilities.Ceiling - Tuning.CeilingBand, Abilities.Ceiling, AltitudeOf(s));
    }

    public void _ground(FlightState s, FlightInput input, bool pressed, double dt)
    {
        var t = Tuning;
        double target = 0.0;
        double dodgeSlide = 0.0;
        var walk = input.Walk;
        bool mom = t.FootMomentum;
        var oldFwd = s.Forward.Clone();
        // Deslizarse (§ «Deslizarse con C»): corriendo y C entra; soltar C o
        // perder rapidez lo levanta. En el agua C sigue siendo bucear.
        if (mom)
        {
            bool want = input.Descend && (!s.InWater) && s.Dodge <= 0L && s.Tumble <= 0L;
            if ((!s.Sliding) && want && s.Speed >= FootSlide.Start)
            {
                s.Sliding = true;
            }
            if (s.Sliding && ((!want) || s.Speed < FootSlide.Stop))
            {
                s.Sliding = false;
            }
        }
        else
        {
            s.Sliding = false;
        }
        if (s.Dodge <= 0L && input.Dodge && s.DodgeCooldown <= 0L && s.Tumble <= 0L && (!s.InWater))
        {
            _startDodge(s, walk);
        }
        if (s.Dodge > 0L)
        {
            // Esquivando: sin control. La rapidez sale de la curva de la rodada
            // (rápida al empezar, frena al final) y conserva el sentido.
            s.Dodge = System.Math.Max(0.0, s.Dodge - dt);
            double u = 1L - (s.Dodge / t.DodgeTime);
            double v = ((1.5 * t.DodgeDistance) / t.DodgeTime) * (1L - u * u);
            // De lado (montada): la rapidez hacia adelante se conserva.
            if (s.DodgeSide == 0)
            {
                s.Speed = D.IsNegative(s.Speed) ? -v : v;
            }
            dodgeSlide = v * s.DodgeSide;
            if (s.Dodge <= 0L)
            {
                s.DodgeCooldown = t.DodgeCooldown;
            }
            pressed = false;
        }
        else if (s.Tumble > 0L)
        {
            // Voltereta: sin control, rodando hasta pararse.
            s.Tumble = System.Math.Max(0.0, s.Tumble - dt);
            pressed = false;
        }
        else if (s.Sliding)
        {
            // Deslizando: solo se corrige un poco la dirección.
            if (walk is not null)
            {
                var up = s.Up;
                var w = walk - (up * walk.Dot(up));
                if (w.Length > 0.05)
                {
                    var d = w.Normalized();
                    double angle = System.Math.Atan2(s.Forward.Cross(d).Dot(up), s.Forward.Dot(d));
                    double most = FootSlide.Steer * dt;
                    _yaw(s, D.Clamp((double)angle, -most, most));
                }
            }
        }
        else if (walk is not null)
        {
            // En relación a la cámara: el cuerpo gira hacia donde se camina.
            var up = s.Up;
            var w = walk - (up * walk.Dot(up));
            double amount = System.Math.Min(1.0, w.Length);
            if (amount > 0.05)
            {
                var d = w.Normalized();
                double angle = System.Math.Atan2(s.Forward.Cross(d).Dot(up), s.Forward.Dot(d));
                // Con agarre (monturas), a más rapidez gira menos (§7.3.4).
                double rate = System.Math.Min(t.FaceTurnRate, t.SideGrip / System.Math.Max(0.1, System.Math.Abs(s.Speed)));
                // Con inercia, corriendo gira más ancho (§ «Momentum a pie»).
                if (mom)
                {
                    rate = System.Math.Min(rate, FootMomentum.TurnRate(s.Speed));
                }
                double most = rate * dt;
                _yaw(s, D.Clamp((double)angle, -most, most));
                // Mientras gira mucho, avanza menos (no patina de lado).
                double facing = System.Math.Max(0.0, System.Math.Cos(angle));
                target = amount * facing * (input.Boost ? t.RunSpeed * RunScale : t.WalkSpeed);
            }
        }
        else
        {
            _yaw(s, input.Turn * t.GroundTurnRate * dt);
            target = (input.Pitch >= 0L) ? input.Pitch * (input.Boost ? t.RunSpeed * RunScale : t.WalkSpeed) : input.Pitch * t.WalkSpeed * 0.6;
        }
        if (mom && target > 0L && (!s.InWater))
        {
            // Cuesta abajo se gana rapidez; cuesta arriba se pierde un poco.
            double here = World.SurfaceRadius(s.Position.Normalized());
            double ahead = World.SurfaceRadius((s.Position + (s.Forward * FootMomentum.SlopeProbe)).Normalized());
            target *= FootMomentum.SlopeScale((ahead - here) / FootMomentum.SlopeProbe);
        }
        if (s.InWater)
        {
            // A pie (`pesca_y_cocina.md` §5.4.2): bajo la rodilla casi igual,
            // vadeando más lento y nadando como siempre.
            // Solo el viajero vadea (§5.4.2); las monturas, como siempre.
            target *= ((!t.FreeSwim) || (s.Stance == WaterStance.Swim)) ? t.SwimFactor : ((s.Stance == WaterStance.Wade) ? WadeRule.WadeSpeed : WadeRule.ShallowSpeed);
        }
        target *= GroundSpeedScale;
        if (mom)
        {
            // El derrape: al girar, la velocidad vieja que ya no va hacia
            // adelante queda de lado y se apaga con el agarre.
            if (s.Dodge > 0L || s.Tumble > 0L && System.Math.Abs(s.Speed) < 0.05)
            {
                s.Drift.SetZero();
            }
            else
            {
                s.Drift.AddScaled(oldFwd - s.Forward, s.Speed);
            }
            s.Drift.Scale(System.Math.Exp((-(s.InWater ? FootMomentum.WaterGrip : FootMomentum.Grip)) * dt));
            if (s.Drift.Length > FootMomentum.DriftMax)
            {
                s.Drift.Scale(FootMomentum.DriftMax / s.Drift.Length);
            }
        }
        if (s.Dodge <= 0L)
        {
            if (s.Sliding)
            {
                double here = World.SurfaceRadius(s.Position.Normalized());
                double ahead = World.SurfaceRadius((s.Position + (s.Forward * FootMomentum.SlopeProbe)).Normalized());
                s.Speed = FootSlide.Next(s.Speed, (ahead - here) / FootMomentum.SlopeProbe, dt);
            }
            else if (mom)
            {
                s.Speed = FootMomentum.Approach(s.Speed, target, dt, carryAbove: t.RunSpeed);
            }
            else
            {
                double k = (System.Math.Abs(target) > System.Math.Abs(s.Speed)) ? t.GroundResponse : t.GroundBrake;
                s.Speed += (target - s.Speed) * _ease(k, dt);
            }
        }
        double before = s.Position.Length - t.GroundOffset;
        var moved = s.Position + (s.Forward * (s.Speed * dt));
        if (mom)
        {
            moved.AddScaled(s.Drift, dt);
        }
        if (dodgeSlide != 0)
        {
            moved.AddScaled(s.Up.Cross(s.Forward), dodgeSlide * dt);
        }
        // Rocas y troncos: se resbala por el costado (solo de lado; el suelo
        // sigue mandando en la altura).
        var push = World.ObstaclePush(moved, t.BodyRadius);
        // Montado en algo alto, el cuerpo pasa por encima de una cerca baja:
        // también chocan las patas, una esfera a la altura de las rodillas
        // del viajero (0,12 u o menos): así empuja de lado aun contra el
        // borde de la huerta (`granja.md` §4.7, §6.1).
        if (t.GroundOffset - t.BodyRadius > 0.05)
        {
            double knee = System.Math.Min(t.BodyRadius, 0.12);
            var feet = moved - (moved.Normalized() * (t.GroundOffset - knee));
            var low = World.ObstaclePush(feet, t.BodyRadius);
            if (low is not null)
            {
                push = (push is null) ? low : push + low;
            }
        }
        // Montado en una criatura larga, la cabeza y la grupa van lejos de
        // la silla: pecho y grupa, a media altura y a la de las patas (abajo,
        // una cerca la toca de lado; `criaturas.md` §7.3.5).
        if (t.ChestReach > 0L)
        {
            var up = moved.Normalized();
            var f = s.Forward;
            foreach (double h in DartList<double>.Of(new double[]
            {
                System.Math.Max(0.0, t.GroundOffset - t.BodyRadius) * 0.5,
                t.GroundOffset - System.Math.Min(t.BodyRadius, ChestKnee),
            }))
            {
                var at = moved - (up * h);
                foreach (double k in DartList<double>.Unmodifiable(new double[] { 1.0, -0.8 }))
                {
                    var hit = World.ObstaclePush(at + (f * (t.ChestReach * k)), t.BodyRadius);
                    if (hit is not null)
                    {
                        push = (push is null) ? hit : push + hit;
                    }
                }
            }
        }
        if (push is not null)
        {
            var up = moved.Normalized();
            moved = moved + push - (up * push.Dot(up));
            // Contra una roca no se sigue derrapando.
            if (mom)
            {
                s.Drift.Scale(0.3);
            }
        }
        if (t.WaterOnly && s.InWater)
        {
            moved = _keepIn(s, moved, dt, World.IsWater, ShoreBrake);
        }
        else if (t.WadeDepth > 0L)
        {
            moved = _keepIn(s, moved, dt, _wadeable, WallBrake);
        }
        var dir = moved.Normalized();
        double surface = World.SurfaceRadius(dir);
        s.Charges += t.GroundRecharge * dt;
        s.PitchAngle += (0L - s.PitchAngle) * _ease(6.0, dt);
        s.Bank += (0L - s.Bank) * _ease(6.0, dt);
        s.WingPhase += dt * System.Math.Abs(s.Speed) * 5L;
        s.Updraft = 0.0;
        if (before - surface > t.StepDownToFall)
        {
            // Se acabó el suelo (un risco): a planear.
            s.Position = moved;
            _takeOff(s, lift: 0.0);
        }
        else
        {
            s.InWater = World.IsWater(dir);
            s.Afloat = false;
            if (t.FreeSwim && t.SwimDepth > 0L)
            {
                _wade(s, moved, dt);
            }
            if (s.InWater && t.SwimDepth > 0L)
            {
                // Hundido hasta el pecho nadando; caminando o vadeando, por el
                // fondo. Entre una y otra, un resorte (`pesca_y_cocina.md` §5.4).
                // Nadar o no lo decide el vadeo, con histéresis (§5.4.2): una
                // sola muestra hacía saltitos en una orilla despareja.
                double floor = World.FloorRadius(dir) + t.GroundOffset;
                double @float = surface + t.GroundOffset - t.SwimDepth;
                // Las monturas siguen flotando con el agua sobre su altura de nado.
                s.Afloat = t.FreeSwim ? s.Stance == WaterStance.Swim : @float > floor;
                // La ola lleva al que flota: el resorte solo no alcanza las de mar
                // abierto y la cabeza quedaba bajo cada cresta (`water.md` §19).
                double? last = _floatSurface;
                double carry = (s.Afloat && (last is not null) && D.Identical(_floating, s)) ? D.Clamp((double)(surface - last.Value), -1.0, 1.0) : 0.0;
                _floatSurface = s.Afloat ? (double?)(surface) : (double?)(null);
                _floating = s;
                double cur = moved.Length + carry;
                double want = s.Afloat ? System.Math.Max(floor, @float) : floor;
                s.Position = dir * System.Math.Max(floor, cur + (want - cur) * _ease(8.0, dt));
            }
            else
            {
                s.Position = dir * (surface + t.GroundOffset);
            }
            if (mom)
            {
                s.Drift.AddScaled(dir, -s.Drift.Dot(dir));
            }
            if (s.InWater && t.HoverOverWater && CanFly)
            {
                // El ave no se para en el agua (`mount.md` §18.2): alza el vuelo.
                _takeOff(s, lift: System.Math.Max(t.JumpLift, 2.0));
                _reproject(s);
                return;
            }
            if (s.InWater && input.Descend && t.FreeSwim && (!CanFly) && surface - World.FloorRadius(dir) >= t.DiveMinDepth)
            {
                // C flotando en agua honda: a pie se sumerge (§5.5).
                var o16_ = s;
                o16_.Mode = MotionMode.Diving;
                o16_.Afloat = false;
                o16_.Speed = System.Math.Abs(s.Speed);
                o16_.Climb = -0.6;
                _reproject(s);
                return;
            }
            if (s.InWater && input.Descend && t.SurfaceDive)
            {
                // C en la superficie: bucea con el jinete (`mount.md` §18.4).
                var o17_ = s;
                o17_.Mode = MotionMode.Diving;
                o17_.Position = dir * (surface - 0.05);
                o17_.PitchAngle = -0.5;
                o17_.Speed = System.Math.Max(System.Math.Abs(s.Speed), t.SwimCruise);
                o17_.Climb = -1.0;
                _reproject(s);
                return;
            }
            // Sin impulso (monturas que no saltan, `criaturas.md` §7.3.2): nada.
            if (pressed && t.JumpLift > 0L)
            {
                _takeOff(s, lift: t.JumpLift * (s.InWater ? (double)(0.7) : (double)(1L)));
            }
        }
        _reproject(s);
    }

    /// <summary>
    /// Empieza una esquiva: con dirección, gira hacia ella y rueda hacia
    /// adelante; sin dirección, da un paso atrás sin girarse.
    /// </summary>
    public void _startDodge(FlightState s, Vector3 walk)
    {
        var up = s.Up;
        Vector3 w = (walk is null) ? (Vector3)(null) : (Vector3)(walk - (up * walk.Dot(up)));
        s.Dodge = Tuning.DodgeTime;
        s.DodgeSide = 0.0;
        if (Tuning.DodgeSideways)
        {
            // Salto lateral hacia el lado de la dirección pedida (sin dirección,
            // a la derecha); no gira ni frena.
            var side = up.Cross(s.Forward);
            s.DodgeSide = ((w is not null) && w.Dot(side) < 0L) ? -1.0 : 1.0;
            return;
        }
        if ((w is not null) && w.Length > 0.2)
        {
            s.Forward = w.Normalized();
            s.Speed = 1.0;
        }
        else
        {
            s.Speed = -1.0;
        }
    }

    /// <summary>
    /// Un salto sí da el empujón de inmediato (las piernas empujan); al caer
    /// de un risco se empieza sin velocidad vertical y el planeo entra suave.
    /// </summary>
    public void _takeOff(FlightState s, double lift)
    {
        if (!CanFly)
        {
            var o18_ = s;
            o18_.Mode = MotionMode.Falling;
            o18_.Hop = true;
            o18_.Sliding = false;
            o18_.Climb = lift + _slopeClimb(s);
            o18_.Lift = 0.0;
            o18_.FlapPower = 0.0;
            o18_.InWater = false;
            return;
        }
        double run = Tuning.TakeoffRun;
        if (run > 0L && lift > 0L)
        {
            // Montura que vuela (`criaturas.md` §20.3): el primer aletazo rinde
            // con la carrera; la altura se gana aleteando.
            double k = 0.5 + 0.5 * D.Clamp((double)(s.Speed / run), 0.0, 1.0);
            double flap = Abilities.FlapLift * k;
            var o19_ = s;
            o19_.Mode = MotionMode.Airborne;
            o19_.Lift = 0.0;
            o19_.FlapPower = flap;
            o19_.Climb = flap * 0.5;
            o19_.InWater = false;
            o19_.Speed = System.Math.Max(s.Speed, Tuning.MinAirSpeed) + Tuning.FlapThrust;
            return;
        }
        var o20_ = s;
        o20_.Mode = MotionMode.Airborne;
        o20_.Lift = lift;
        o20_.FlapPower = lift;
        o20_.Climb = lift;
        o20_.InWater = false;
        o20_.Speed = System.Math.Max(s.Speed, Tuning.MinAirSpeed);
    }

    /// <summary>
    /// La térmica que toman las alas abiertas (§20.4): la mejor entre el
    /// cuerpo y 6 puntos alrededor a [reach] u.
    /// </summary>
    public double _thermalCatch(FlightState s, double reach)
    {
        double best = World.Updraft(s.Position);
        if (reach <= 0L)
        {
            return best;
        }
        var up = s.Up;
        var f = s.Forward - (up * s.Forward.Dot(up));
        if (f.Length2 < 1e-9)
        {
            return best;
        }
        f.Normalize();
        var side = up.Cross(f);
        for (long k = 0; k < 6; k++)
        {
            double a = (k * System.Math.PI) / 3L;
            var p = s.Position + (f * (reach * System.Math.Cos(a))) + (side * (reach * System.Math.Sin(a)));
            best = System.Math.Max(best, World.Updraft(p));
        }
        return best;
    }

    /// <summary>
    /// Lo que subía por la cuesta al despegar (u/s): corriendo cuesta
    /// arriba se conserva, así el salto se aleja del suelo como en el llano
    /// (antes en una ladera de 35° subía 0,26 u en vez de 1,5,
    /// `criaturas.md` §4.3.2). Cuesta abajo no resta; tope a la rapidez.
    /// </summary>
    public double _slopeClimb(FlightState s)
    {
        double v = s.Speed;
        if (v <= 0L || s.InWater)
        {
            return 0.0;
        }
        const double ahead = 0.5;
        var here = s.Position.Normalized();
        var next = (s.Position + (s.Forward * ahead)).Normalized();
        double rise = (World.SurfaceRadius(next) - World.SurfaceRadius(here)) / ahead;
        return D.Clamp((double)(0.8 * rise * v), 0.0, v);
    }

    public void _air(FlightState s, FlightInput input, bool pressed, double dt)
    {
        var t = Tuning;
        var a = Abilities;
        var up = s.Up;
        _yaw(s, input.Turn * t.AirTurnRate * dt);
        double pitchLimit = (input.Pitch < 0L) ? t.MaxDivePitch : t.MaxPitch;
        bool diving = input.Dive > 0L;
        double nose = diving ? -System.Math.Min(input.Dive, SteepestDive) : input.Pitch * pitchLimit;
        s.PitchAngle += (nose - s.PitchAngle) * _ease(diving ? System.Math.Max(DiveResponse, t.PitchResponse) : t.PitchResponse, dt);
        // Subir cuesta rapidez y picar la da. Por debajo del crucero el aire
        // te devuelve a él; por encima frena poco: la rapidez de una picada se
        // conserva y se puede cambiar por altura.
        double excess = s.Speed - t.CruiseSpeed;
        // La montura que vuela bate sola (`criaturas.md` §20.11): se mantiene a
        // nivel y sube con W sin quedarse sin aire. Solo baja si se lo pides.
        bool beats = t.TakeoffRun > 0L;
        double accel = (-t.Gravity) * System.Math.Sin(s.PitchAngle) * ((beats && s.PitchAngle > 0L) ? BeatClimbCost : 1.0) - ((excess > 0L) ? t.MomentumDrag : t.Drag) * excess;
        bool boosting = input.Boost && a.CanBoost;
        if (boosting)
        {
            accel += t.BoostAccel * BoostScale;
        }
        // En picada pasa de su tope; al enderezar lo pierde de a poco, no de golpe.
        double top = t.MaxSpeed * (boosting ? (double)(TopSpeedScale) : (double)(1L));
        if (diving)
        {
            top = System.Math.Max(top, top + (DiveSpeed - top) * D.Clamp((double)(-System.Math.Sin(s.PitchAngle)), 0.0, 1.0));
        }
        s.Speed = D.Clamp((double)(s.Speed + accel * dt), t.MinAirSpeed, System.Math.Max(top, s.Speed - DiveBleed * dt));
        double ceiling = CeilingFactor(s);
        // Aletear: un impulso por carga. Cerca del techo rinde menos y, en el
        // techo, no gasta (para no castigar).
        if ((pressed || beats && input.Action) && s.Charges >= 1L && ceiling > 0.05 && s.FlapPower <= t.FlapReady * a.FlapLift)
        {
            s.FlapPower = System.Math.Max(s.FlapPower, a.FlapLift * ceiling);
            s.Charges -= 1L;
            s.Speed += t.FlapThrust;
        }
        s.FlapPower *= System.Math.Exp((-t.LiftDecay) * dt);
        s.Lift += (s.FlapPower - s.Lift) * _ease(t.FlapAttack, dt);
        s.Updraft = World.Updraft(s.Position) * ceiling;
        if (s.Updraft > 0.5)
        {
            s.Charges += t.UpdraftRecharge * dt;
        }
        s.Charges += (a.AirRecharge - AirDrain) * dt;
        double vertical = s.Speed * System.Math.Sin(s.PitchAngle) - a.GlideSink * GlideScale * (beats ? D.Clamp((double)(-s.PitchAngle / 0.15), 0.0, 1.0) : 1.0) + s.Lift + s.Updraft;
        if (beats && input.Descend)
        {
            vertical -= DescendSink;
        }
        // Lenta, las alas no la sostienen (§20.3).
        if (s.Speed < t.StallSpeed)
        {
            vertical -= t.StallSink * (1L - (s.Speed / t.StallSpeed));
        }
        if (AltitudeOf(s) > a.Ceiling)
        {
            vertical -= t.AboveCeilingSink;
        }
        s.Climb += (vertical - s.Climb) * _ease(t.VerticalResponse, dt);
        double horizontal = s.Speed * System.Math.Cos(s.PitchAngle);
        s.Position = s.Position + (s.Forward * (horizontal * dt)) + (up * (s.Climb * dt)) + (Gust * dt);
        // Rocas y árboles: te sacan de ellos. Si es desde arriba, te posas
        // (no se cae a través); si es de frente o de lado, frena.
        var push = World.ObstaclePush(s.Position, t.BodyRadius);
        if (push is not null)
        {
            s.Position = s.Position + push;
            if (push.Normalized().Dot(up) > 0.6)
            {
                s.Climb = System.Math.Max(s.Climb, 0.0);
            }
            else
            {
                s.Speed = System.Math.Max(t.MinAirSpeed, s.Speed * System.Math.Exp((-4L) * dt));
            }
        }
        // Tocar el agua con fuerza: zambullirse (sin perder la velocidad).
        var dir = s.Position.Normalized();
        if (World.IsWater(dir) && s.Position.Length <= World.SurfaceRadius(dir) + t.GroundOffset && (-s.Climb) >= t.DiveMinSink)
        {
            var o21_ = s;
            o21_.Mode = MotionMode.Diving;
            // Justo bajo la superficie, para no "salir" en el mismo cuadro.
            o21_.Position = dir * System.Math.Min(s.Position.Length, World.SurfaceRadius(dir) - 0.02);
            o21_.Lift = 0.0;
            o21_.FlapPower = 0.0;
            o21_.Updraft = 0.0;
            _reproject(s);
            return;
        }
        // Aterrizar al tocar suelo o agua.
        double minR = World.SurfaceRadius(dir) + t.GroundOffset;
        if (t.HoverOverWater && World.IsWater(dir) && s.Position.Length <= minR + SkimHeight)
        {
            // El ave no se posa en el agua: la roza planeando (`mount.md` §18.2).
            var o22_ = s;
            o22_.Position = dir * (minR + SkimHeight);
            o22_.Climb = System.Math.Max(s.Climb, 0.0);
            o22_.Speed = System.Math.Max(s.Speed, t.MinAirSpeed);
        }
        else if (s.Position.Length <= minR && s.Climb > 0.5)
        {
            // Subiendo con fuerza (al salir del agua o rozando una ladera): el
            // suelo te empuja hacia arriba, no te detiene.
            s.Position = dir * minR;
        }
        else if (s.Position.Length <= minR)
        {
            var o23_ = s;
            o23_.Position = dir * minR;
            o23_.Mode = MotionMode.Grounded;
            o23_.InWater = World.IsWater(dir);
            o23_.Speed = D.Clamp((double)s.Speed, 0.0, t.RunSpeed);
            o23_.Lift = 0.0;
            o23_.FlapPower = 0.0;
            o23_.Climb = 0.0;
            o23_.Updraft = 0.0;
        }
        _reproject(s);
        s.Bank += (input.Turn * t.BankMax - s.Bank) * _ease(4.0, dt);
        s.WingPhase += dt * ((s.Lift > 0.8) ? (double)(16L) : (double)(2.5));
    }

    /// <summary>
    /// Caída libre del viajero (`mount.md` §6, §13.1): como paracaidista
    /// cae hasta ~12 u/s; con W, de cabeza, hasta ~30; con S se abre y
    /// frena. No tiene alas: no planea. La rapidez horizontal se conserva al
    /// saltar del ave y se apaga de a poco.
    /// </summary>
    public void _fall(FlightState s, FlightInput input, bool pressed, double dt)
    {
        var t = Tuning;
        bool gliding = t.GlideSink > 0L && (!s.Hop) && (!s.WingsShut);
        _stepFootGlide(s, input, pressed);
        if (s.Gliding)
        {
            _glideOnFoot(s, input, dt);
            _fallMove(s, input, dt);
            return;
        }
        if (_climbDug(s, input, dt))
        {
            _fallMove(s, input, dt);
            return;
        }
        _climber = null;
        if (s.Fling)
        {
            s.Hop = true;
            _flingControl(s, input.Walk, dt);
        }
        if (!s.Fling)
        {
            _yaw(s, input.Turn * ((gliding && t.GlideTurnRate > 0L) ? t.GlideTurnRate : t.FallTurnRate) * dt);
        }
        // W solo es picada en una caída de verdad: al saltar caminando con W
        // apretada se iba de cabeza (y la cámara miraba al suelo). Un salto o
        // un escalón nunca pasan de ~[jumpLift] de bajada.
        bool falling = (-s.Climb) > t.DiveFromSink;
        // Con alas (§17.13): pasada la bajada de un salto, planea hasta el
        // suelo (`hop` se apaga al empezar a caer de verdad y no vuelve).
        if (falling && (!s.Fling))
        {
            s.Hop = false;
        }
        bool wings = t.GlideSink > 0L;
        // Espacio en el aire (§20.4): planeando, cierra las alas y cae; con al
        // menos [glideOpenHeight] debajo, las abre (también recién saltada).
        double below = wings ? s.Position.Length - World.SurfaceRadius(s.Position.Normalized()) - t.GroundOffset : 0.0;
        if (wings && pressed)
        {
            if ((!s.Hop) && (!s.WingsShut))
            {
                s.WingsShut = true;
            }
            else if (below >= t.GlideOpenHeight)
            {
                var o24_ = s;
                o24_.Hop = false;
                o24_.WingsShut = false;
            }
        }
        bool glide = wings && (!s.Hop) && (!s.WingsShut);
        // Con alas, S pica y W levanta la nariz (las teclas del aire,
        // `flight.md`); a pie y sin alas, W es la picada de siempre.
        bool dive = glide ? input.Pitch < (-0.3) : falling && (!s.Fling) && input.Pitch > 0.3;
        bool brake = glide ? input.Pitch > 0.3 : falling && input.Pitch < (-0.3);
        s.Updraft = 0.0;
        if (glide)
        {
            // Planeando (§20.4): baja a [glideSink] (más picando o con la nariz
            // arriba), sube en las térmicas y remontando con Shift.
            double @base = t.GlideSink * GlideScale;
            double sink = dive ? @base * (1L + 1.5 * System.Math.Min(1.0, -input.Pitch)) : (brake ? @base * 1.3 : @base);
            s.Updraft = t.GlideThermal * _thermalCatch(s, t.GlideCatch);
            double want = (-sink) + s.Updraft;
            if (input.Boost)
            {
                double room = D.Clamp((double)(1L - ((below - (t.GlideClimbCeiling - 4L)) / 4L)), 0.0, 1.0);
                want = System.Math.Max(want, t.GlideClimb * room + s.Updraft * room);
            }
            // Al abrir las alas cayendo rápido, frenan firme (como el planeo de
            // antes, ~2 g); subir o bajar en el planeo, más suave.
            s.Climb += (want - s.Climb) * _ease((s.Climb < want - 0.5) ? 4.0 : 2.0, dt);
        }
        else
        {
            double terminal = dive ? t.DiveTerminal : (brake ? t.BrakeTerminal : t.SkydiveTerminal);
            // Gravedad contra el aire (arrastre ∝ v²): se llega solo a la
            // velocidad final, y al abrirse desde una picada se frena firme
            // pero sin tirón (como mucho 2 g).
            double v = -s.Climb;
            double accel = (-t.Gravity) + ((t.Gravity * v * System.Math.Abs(v)) / (terminal * terminal));
            accel = D.Clamp((double)accel, -t.Gravity, 2L * t.Gravity);
            s.Climb += accel * dt;
        }
        // Saltando o bajando un escalón a pie, casi toda la rapidez se
        // conserva (§ «Momentum a pie»); la caída de verdad frena como antes.
        bool hop = t.FootMomentum && s.Hop;
        if (glide)
        {
            // Planeando, las alas llevan hacia adelante: picando, más rápido;
            // con la nariz arriba, frena.
            // Girando fuerte frena (−30 %): la vuelta se cierra y entra en
            // una térmica (§20.4).
            double turning = 1L - 0.3 * D.Clamp((double)System.Math.Abs(input.Turn), 0.0, 1.0);
            double target = dive ? System.Math.Max(t.GlideDiveSpeed, t.GlideSpeed) * TopSpeedScale : (brake ? t.GlideSpeed * 0.6 : t.GlideSpeed * TopSpeedScale * turning);
            s.Speed += (target - s.Speed) * _ease(dive ? 0.8 : 1.5, dt);
        }
        else
        {
            s.Speed += (-s.Speed) * (dive ? 0.15 : (s.Fling ? GrappleTuning.FlingDrag : (hop ? FootMomentum.HopDrag : t.FallDrag))) * dt;
        }
        if (t.FootMomentum)
        {
            s.Drift.Scale(System.Math.Exp((-(hop ? 0.8 : t.FallDrag)) * dt));
        }
        double pitchTarget = glide ? (dive ? -0.5 : (brake ? 0.15 : -0.08)) : (dive ? -1.3 : (brake ? 0.1 : -0.05));
        s.PitchAngle += (pitchTarget - s.PitchAngle) * _ease(3.0, dt);
        _fallMove(s, input, dt);
        s.Bank += (input.Turn * t.BankMax - s.Bank) * _ease(4.0, dt);
    }

    /// <summary>
    /// Con el salto apretado y caminando contra una pared picada: la trepa.
    /// Con solo caminar no: en una cueva cualquier saltito lo agarraba. True si
    /// este paso va trepando.
    /// </summary>
    public bool _climbDug(FlightState s, FlightInput input, double dt)
    {
        var w = World;
        if ((!input.Action) || (!(w is DugWalls)) || (!Tuning.FootMomentum) || CanFly || s.Fling)
        {
            return false;
        }
        // Cayendo de verdad no alcanza a agarrarse.
        if ((-s.Climb) > Tuning.DiveFromSink)
        {
            return false;
        }
        var up = s.Up;
        Vector3 want = default;
        var walk = input.Walk;
        if (walk is not null)
        {
            want = walk - (up * walk.Dot(up));
        }
        else if (input.Pitch > 0.3)
        {
            want = s.Forward.Clone();
        }
        else
        {
            return false;
        }
        if (want.Length < 0.2)
        {
            return false;
        }
        want.Normalize();
        var @out = ((DugWalls)w).DugWall(s.Position, Tuning.BodyRadius);
        if ((@out is null) || (-want.Dot(@out)) < ClimbFacing)
        {
            return false;
        }
        double angle = System.Math.Atan2(s.Forward.Cross(want).Dot(up), s.Forward.Dot(want));
        double most = Tuning.FaceTurnRate * dt;
        _yaw(s, D.Clamp((double)angle, -most, most));
        // Bajo un saliente chico no sube: se aparta un poco de la pared y lo
        // rodea, en vez de quedarse colgado debajo.
        double len = s.Position.Length;
        if (D.Identical(_climber, s) && len - _climbLen < 0.3 * ClimbSpeed * dt)
        {
            _climbAway = ClimbAround;
        }
        else if (!D.Identical(_climber, s))
        {
            _climbAway = 0.0;
        }
        _climber = s;
        _climbLen = len;
        _climbAway = System.Math.Max(0.0, _climbAway - dt);
        var o25_ = s;
        o25_.Climb = System.Math.Max(ClimbSpeed, s.Climb - Tuning.Gravity * dt);
        o25_.Speed = (_climbAway > 0L) ? 0.0 : ClimbPress;
        o25_.Hop = true;
        o25_.Updraft = 0.0;
        o25_.PitchAngle += (0L - s.PitchAngle) * _ease(6.0, dt);
        o25_.Bank += (0L - s.Bank) * _ease(4.0, dt);
        if (_climbAway > 0L)
        {
            s.Position.AddScaled(@out, ClimbPress * dt);
        }
        s.Drift.Scale(System.Math.Exp((-8L) * dt));
        return true;
    }

    /// <summary>Mueve al que cae o planea, choca y aterriza.</summary>
    public void _fallMove(FlightState s, FlightInput input, double dt)
    {
        var t = Tuning;
        var up = s.Up;
        s.Lift = 0.0;
        s.Position = s.Position + (s.Forward * (s.Speed * dt)) + (up * (s.Climb * dt)) + (Gust * dt);
        if (t.FootMomentum)
        {
            s.Position.AddScaled(s.Drift, dt);
        }
        var push = World.ObstaclePush(s.Position, t.BodyRadius);
        if (push is not null)
        {
            s.Position = s.Position + push;
            double top = push.Normalized().Dot(up);
            if (top > 0.6)
            {
                s.Climb = System.Math.Max(s.Climb, 0.0);
            }
            // Justo en la punta de una piedra no hay hacia dónde resbalar: baja
            // hacia adelante. Si no, quedaba «cayendo» quieto para siempre
            // (`colosales.md` §12.6.1).
            if (top >= 0.95 && !s.Gliding)
            {
                s.Position.AddScaled(s.Forward, LipSlide * dt);
            }
            // En el labio de un borde no se queda colgado: resbala hacia afuera
            // y deja de empujar contra él (`mazmorras.md` §2.3).
            if (t.FootMomentum && (!s.Gliding) && top < 0.95)
            {
                var side = push - (up * push.Dot(up));
                if (side.Length2 > 1e-12 && (top > 0.6 || s.Climb < (-0.5)))
                {
                    side.Normalize();
                    if (top > 0.6)
                    {
                        s.Position.AddScaled(side, LipSlide * dt);
                    }
                    double against = -s.Forward.Dot(side);
                    if (against > 0L)
                    {
                        s.Speed *= System.Math.Exp((-12L) * against * against * dt);
                    }
                }
            }
        }
        // De clavado al agua (`water.md` §6): entra con toda la velocidad.
        var dir = s.Position.Normalized();
        if (World.IsWater(dir) && s.Position.Length <= World.SurfaceRadius(dir) + t.GroundOffset && (-s.Climb) >= t.DiveMinSink)
        {
            double total = System.Math.Sqrt(s.Speed * s.Speed + s.Climb * s.Climb);
            var o26_ = s;
            o26_.Mode = MotionMode.Diving;
            o26_.Position = dir * System.Math.Min(s.Position.Length, World.SurfaceRadius(dir) - 0.02);
            o26_.PitchAngle = System.Math.Atan2(s.Climb, System.Math.Max(s.Speed, 0.1));
            o26_.Speed = System.Math.Min(total, t.WaterMaxSpeed);
            o26_.Lift = 0.0;
            o26_.Updraft = 0.0;
            _reproject(s);
            return;
        }
        double minR = World.SurfaceRadius(dir) + t.GroundOffset;
        if (s.Position.Length <= minR)
        {
            double impact = -s.Climb;
            bool water = World.IsWater(dir);
            var o27_ = s;
            o27_.Position = dir * minR;
            o27_.Mode = MotionMode.Grounded;
            o27_.Hop = false;
            o27_.InWater = water;
            // Caer al agua no golpea (§14.1).
            o27_.Impact = water ? 0.0 : impact;
            // Con inercia, las piernas absorben y se sigue: se conserva lo
            // ganado (hasta 1,6 × correr) menos lo que cuesta el golpe.
            o27_.Speed = t.FootMomentum ? D.Clamp((double)s.Speed, 0.0, (s.Fling || s.Gliding) ? GrappleTuning.FlingLand : t.RunSpeed * FootMomentum.LandCarry) * (water ? 1.0 : FootMomentum.LandKeep(impact)) : D.Clamp((double)s.Speed, 0.0, t.RunSpeed);
            o27_.Lift = 0.0;
            o27_.Climb = 0.0;
            o27_.Updraft = 0.0;
            // Caer fuerte no hace daño: rueda y se levanta.
            o27_.Tumble = (impact > t.TumbleImpact) ? t.TumbleTime : 0.0;
        }
        _reproject(s);
        s.WingPhase += dt * 1.5;
    }

    /// <summary>
    /// Bajo el agua: como volar, pero el agua frena, empuja hacia arriba y
    /// tiene más inercia. Espacio da brazadas para tomar velocidad; si sales
    /// rápido hacia arriba, sales volando con todo ese impulso.
    /// </summary>
    public void _dive(FlightState s, FlightInput input, bool pressed, double dt)
    {
        var t = Tuning;
        if (t.FreeSwim && (!CanFly))
        {
            _swimFree(s, input, dt);
            return;
        }
        var up = s.Up;
        _yaw(s, input.Turn * t.AirTurnRate * dt);
        // C mantenida (monturas de agua): la nariz abajo (`mount.md` §18.4).
        double wantPitch = (input.Descend && t.SurfaceDive) ? (-t.MaxPitch) * 1.3 : input.Pitch * t.MaxPitch * 1.3;
        s.PitchAngle += (wantPitch - s.PitchAngle) * _ease(t.PitchResponse, dt);
        double accel = (-t.WaterDrag) * (s.Speed - t.SwimCruise);
        if (pressed)
        {
            s.Speed += t.StrokeBoost;
        }
        s.Speed = D.Clamp((double)(s.Speed + accel * dt), 0.5, t.WaterMaxSpeed);
        s.Charges += t.GroundRecharge * 0.5 * dt;
        double vertical = s.Speed * System.Math.Sin(s.PitchAngle) + t.Buoyancy;
        s.Climb += (vertical - s.Climb) * _ease(t.WaterResponse, dt);
        double horizontal = s.Speed * System.Math.Cos(s.PitchAngle);
        var next = s.Position + (s.Forward * (horizontal * dt)) + (up * (s.Climb * dt));
        if (t.WaterOnly)
        {
            next = _keepIn(s, next, dt, World.IsWater, ShoreBrake);
        }
        s.Position = next;
        // No atravesar el fondo.
        var dir = s.Position.Normalized();
        double floor = World.FloorRadius(dir) + t.GroundOffset;
        if (s.Position.Length < floor)
        {
            s.Position = dir * floor;
            s.Climb = System.Math.Max(s.Climb, 0.0);
        }
        // Llegar a la superficie (o a una orilla que sale del agua).
        dir = s.Position.Normalized();
        if (s.Position.Length >= World.SurfaceRadius(dir) || (!World.IsWater(dir)))
        {
            // Solo agua: llega a la superficie y queda flotando (no salta).
            if (s.Climb >= t.BreachMinClimb && (!t.WaterOnly))
            {
                // ¡Fuera del agua! El impulso de subida se vuelve empuje que se
                // apaga solo, igual que un aleteo grande.
                double glide = s.Speed * System.Math.Sin(s.PitchAngle) - Abilities.GlideSink;
                double burst = System.Math.Max(0.0, s.Climb - glide);
                if (!CanFly)
                {
                    var o28_ = s;
                    o28_.Mode = MotionMode.Falling;
                    o28_.Position = dir * (World.SurfaceRadius(dir) + t.GroundOffset);
                    _reproject(s);
                    return;
                }
                var o29_ = s;
                o29_.Mode = MotionMode.Airborne;
                o29_.Position = dir * (World.SurfaceRadius(dir) + t.GroundOffset);
                o29_.Speed = System.Math.Max(s.Speed, t.MinAirSpeed);
                o29_.FlapPower = burst;
                o29_.Lift = burst;
            }
            else
            {
                var o30_ = s;
                o30_.Mode = MotionMode.Grounded;
                o30_.InWater = World.IsWater(dir);
                o30_.Position = dir * (World.SurfaceRadius(dir) + t.GroundOffset);
                o30_.Speed = D.Clamp((double)s.Speed, 0.0, t.WalkSpeed);
                o30_.Climb = 0.0;
            }
        }
        _reproject(s);
        s.Bank += (input.Turn * t.BankMax - s.Bank) * _ease(4.0, dt);
        s.WingPhase += dt * (pressed ? 20L : 4L);
    }

    /// <summary>
    /// Buceo a pie (`pesca_y_cocina.md` §5.5): la velocidad sigue con un
    /// resorte a la pedida, en 3D: [FlightInput.walk] (con la mirada) por
    /// la rapidez, C baja y Espacio sube; sin nada, sube despacio. Al
    /// llegar a la superficie vuelve a flotar, sin salir disparado.
    /// Caminar, vadear o nadar (`pesca_y_cocina.md` §5.4.2): la hondura
    /// bajo los pies con cinco muestras, suavizada, y el estado con
    /// histéresis y tiempo mínimo.
    /// </summary>
    public void _wade(FlightState s, Vector3 at, double dt)
    {
        double raw = WadeRule.Sample(at, s.Forward, (Vector3 d) =>
        {
            if (!World.IsWater(d))
            {
                return 0.0;
            }
            return World.SurfaceRadius(d) - World.FloorRadius(d);
        });
        var (depth, stance, held) = WadeRule.Step(s.WadeDepth, raw, s.Stance, s.StanceHeld, dt);
        var o31_ = s;
        o31_.WadeDepth = depth;
        o31_.Stance = stance;
        o31_.StanceHeld = held;
    }

    public void _swimFree(FlightState s, FlightInput input, double dt)
    {
        var t = Tuning;
        var up = s.Up;
        var want = new Vector3(default(Vector3.CtorZero));
        var w = input.Walk;
        bool moving = (w is not null) && w.Length2 > 0.0025;
        if (moving)
        {
            want.AddScaled(w, SwimScale * (input.Boost ? t.SwimBoostSpeed * RunScale : t.SwimSpeed));
        }
        double vertical = 0.0;
        if (input.Descend)
        {
            vertical -= t.SwimVertical;
        }
        if (input.Action)
        {
            vertical += t.SwimVertical;
        }
        if ((!moving) && (vertical == 0))
        {
            vertical = t.SwimFloat;
        }
        want.AddScaled(up, vertical);
        // Velocidad de ahora (al entrar de un clavado, con tope).
        var vel = (s.Forward * s.Speed) + (up * s.Climb);
        if (vel.Length > t.WaterMaxSpeed)
        {
            vel.Scale(t.WaterMaxSpeed / vel.Length);
        }
        vel.Add(D.Also((want - vel), o32_ => { o32_.Scale(_ease(t.SwimResponse, dt)); }));
        s.Climb = vel.Dot(up);
        var flat = vel - (up * s.Climb);
        double h = flat.Length;
        if (h > 1e-3)
        {
            // El cuerpo gira hacia donde nada (como al caminar).
            var d = flat / h;
            double angle = System.Math.Atan2(s.Forward.Cross(d).Dot(up), s.Forward.Dot(d));
            double most = t.FaceTurnRate * dt;
            _yaw(s, D.Clamp((double)angle, -most, most));
            _reproject(s);
        }
        s.Speed = flat.Dot(s.Forward);
        // Sin cabeceo: la cámara lo sigue fuera del suelo y nadar hacia donde
        // miras se volvería un círculo. La pose sale de la velocidad.
        s.PitchAngle += (0L - s.PitchAngle) * _ease(6.0, dt);
        s.Charges += t.GroundRecharge * 0.5 * dt;
        s.Updraft = 0.0;
        s.Position = s.Position + (vel * dt);
        var push = World.ObstaclePush(s.Position, t.BodyRadius);
        if (push is not null)
        {
            s.Position = s.Position + push;
        }
        // No atravesar el fondo.
        var dir = s.Position.Normalized();
        double floor = World.FloorRadius(dir) + t.GroundOffset;
        if (s.Position.Length < floor)
        {
            s.Position = dir * floor;
            s.Climb = System.Math.Max(s.Climb, 0.0);
        }
        // La superficie (o una orilla): a flotar o de pie.
        dir = s.Position.Normalized();
        double surface = World.SurfaceRadius(dir);
        bool water = World.IsWater(dir);
        double @float = surface + t.GroundOffset - t.SwimDepth;
        if ((!water) || (s.Position.Length >= @float && s.Climb >= 0L))
        {
            double floorHere = World.FloorRadius(dir) + t.GroundOffset;
            var o33_ = s;
            o33_.Mode = MotionMode.Grounded;
            o33_.InWater = water;
            o33_.Afloat = water && @float > floorHere;
            o33_.Position = dir * (water ? System.Math.Max(@float, floorHere) : surface + t.GroundOffset);
            o33_.Speed = D.Clamp((double)s.Speed, -t.WalkSpeed, t.WalkSpeed);
            o33_.Climb = 0.0;
            if (s.Afloat)
            {
                // Sale a la superficie nadando (§5.4.2).
                var o34_ = s;
                o34_.Stance = WaterStance.Swim;
                o34_.StanceHeld = 0.0;
                o34_.WadeDepth = surface - World.FloorRadius(dir);
            }
        }
        _reproject(s);
        s.Bank += (0L - s.Bank) * _ease(4.0, dt);
        s.WingPhase += dt * (moving ? 6L : 3L);
    }

    /// <summary>
    /// Si una montura de tierra puede pisar en [dir]: tierra, o agua de
    /// a lo más [FlightTuning.wadeDepth] de hondo (§7.3.8).
    /// </summary>
    public bool _wadeable(Vector3 dir)
    {
        return (!World.IsWater(dir)) || World.SurfaceRadius(dir) - World.FloorRadius(dir) <= Tuning.WadeDepth;
    }

    /// <summary>
    /// La orilla de su medio (§7.3.6, §7.3.8): [inside] dice qué puede
    /// pisar (las de agua: el agua; las de tierra: lo vadeable). Si [to] (o
    /// la cabeza, [FlightTuning.shoreReach] más adelante) cae fuera, se
    /// saca del paso lo que va hacia afuera (se desliza a lo largo), se
    /// frena y el cuerpo gira de a poco a lo largo de la orilla. Solo
    /// consulta de más cerca del borde. Si ya está fuera (cayó al agua
    /// honda), no se la traba: sale nadando.
    /// </summary>
    public Vector3 _keepIn(FlightState s, Vector3 to, double dt, System.Func<Vector3, bool> inside, double brake)
    {
        var t = Tuning;
        var up = to.Normalized();
        var fwd = s.Forward - (up * s.Forward.Dot(up));
        if (fwd.Length2 > 1e-10)
        {
            fwd.Normalize();
        }
        var head = to + (fwd * t.ShoreReach);
        if (inside(to.Normalized()) && inside(head.Normalized()))
        {
            return to;
        }
        if (!inside(s.Position.Normalized()))
        {
            return to;
        }
        // Hacia dónde está la tierra: suma de las direcciones con tierra
        // alrededor de la cabeza (8 muestras a 1,5 u).
        var side = up.Cross(fwd);
        var land = new Vector3(default(Vector3.CtorZero));
        const long n = 8;
        for (long i = 0; i < n; i++)
        {
            double a = (i * 2 * System.Math.PI) / n;
            var o = (fwd * System.Math.Cos(a)) + (side * System.Math.Sin(a));
            if (!inside((head + (o * 1.5)).Normalized()))
            {
                land.Add(o);
            }
        }
        if (land.Length2 < 1e-8)
        {
            land.SetFrom(fwd);
        }
        land.Normalize();
        var step = to - s.Position;
        var vertical = up * step.Dot(up);
        var flat = step - vertical;
        double wanted = flat.Length;
        double into = flat.Dot(land);
        if (into > 0L)
        {
            flat.AddScaled(land, -into);
        }
        // Cuánto del paso queda a lo largo (1 rozando, 0 de frente).
        double along = (wanted > 1e-9) ? flat.Length / wanted : 1.0;
        // Un empujoncito de vuelta al agua (que no se quede pegada).
        flat.AddScaled(land, (-0.4) * dt);
        var @out = s.Position + flat + vertical;
        if (!inside(@out.Normalized()))
        {
            @out = s.Position + vertical;
        }
        // Frena más cuanto más de frente (al cuadrado): contra la orilla se
        // para; al rozarla casi no frena y, girando a lo largo, sigue.
        double frontal = 1L - along;
        s.Speed -= s.Speed * System.Math.Min(1.0, frontal * frontal * brake * dt);
        // Y gira hacia lo largo de la orilla (el lado más cercano al frente).
        var tangent = fwd - (land * fwd.Dot(land));
        if (tangent.Length2 > 1e-6)
        {
            tangent.Normalize();
            double ang = System.Math.Atan2(fwd.Cross(tangent).Dot(up), fwd.Dot(tangent));
            double most = t.FaceTurnRate * dt;
            _yaw(s, D.Clamp((double)ang, -most, most));
        }
        return @out;
    }

    public void _yaw(FlightState s, double angle)
    {
        s.Forward = (s.Forward * System.Math.Cos(angle)) + (s.Right * System.Math.Sin(angle));
    }

    /// <summary>"Adelante" debe seguir tangente a la superficie donde estás.</summary>
    public void _reproject(FlightState s)
    {
        var dir = s.Position.Normalized();
        var o35_ = (s.Forward - (dir * s.Forward.Dot(dir)));
        o35_.Normalize();
        s.Forward = o35_;
    }

    public static double _ease(double rate, double dt)
    {
        return 1L - System.Math.Exp((-rate) * dt);
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
