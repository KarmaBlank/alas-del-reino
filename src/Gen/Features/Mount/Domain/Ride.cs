// Traducido de features/mount/domain/ride.dart.
#nullable disable
namespace Worldloom.Features.Mount.Domain;


/// <summary>
/// El viajero y su ave: todo lo que se simula del jugador (y lo que se
/// mandará por red en el multijugador, `mount.md` §9).
/// Si el ave es tuya (`mount.md` §16).
/// </summary>
public sealed partial class BirdStatus : DartEnum
{
    /// <summary>Partida nueva: posada en su nido; se doma con 3 bayas.</summary>
    public static readonly BirdStatus Wild = new("wild", 0);
    /// <summary>Tuya: te sigue, la llamas y la montas.</summary>
    public static readonly BirdStatus Tame = new("tame", 1);
    /// <summary>Tuya, pero hay una compañera afuera: se fue a descansar.</summary>
    public static readonly BirdStatus Resting = new("resting", 2);

    public static readonly DartList<BirdStatus> Values = DartList<BirdStatus>.Unmodifiable(new BirdStatus[] { Wild, Tame, Resting });

    private BirdStatus(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class RideState
{
    public readonly FlightState Rider;
    public readonly BirdState Bird;
    public bool Mounted = false;
    /// <summary>Salvaje, domada o descansando (`mount.md` §16).</summary>
    public BirdStatus Status = BirdStatus.Tame;
    /// <summary>Segundos desde que volvió de descansar (para su fundido).</summary>
    public double Entered = 1e9;
    /// <summary>El nido del ave salvaje (null: sin nido).</summary>
    public Vector3 Nest;
    /// <summary>Subiendo al lomo: de 0 a 1 en [Ride.mountTime] (−1: no).</summary>
    public double MountT = -1.0;
    /// <summary>Desde dónde saltó al subir y por qué lado (+1 derecha del ave).</summary>
    public readonly Vector3 MountFrom = new Vector3(default(Vector3.CtorZero));
    public double MountSide = 1.0;

    public RideState(FlightState rider, BirdState bird)
    {
        this.Rider = rider;
        this.Bird = bird;
    }

    /// <summary>El cuerpo que manda: el ave montada, o el viajero.</summary>
    public FlightState Active
    {
        get => Mounted ? Bird.Body : Rider;
    }

    public bool Mounting
    {
        get => MountT >= 0L;
    }

    public RideState Copy()
    {
        var o1_ = new RideState(rider: Rider.Copy(), bird: Bird.Copy());
        o1_.SetFrom(this);
        return o1_;
    }

    public void SetFrom(RideState o)
    {
        Rider.SetFrom(o.Rider);
        Bird.SetFrom(o.Bird);
        Mounted = o.Mounted;
        MountT = o.MountT;
        MountFrom.SetFrom(o.MountFrom);
        MountSide = o.MountSide;
        Status = o.Status;
        Entered = o.Entered;
        Nest = o.Nest;
    }

    /// <summary>Lo que se dibuja entre dos pasos de la física.</summary>
    public void SetLerp(RideState a, RideState b, double t)
    {
        SetFrom(b);
        Rider.SetLerp(a.Rider, b.Rider, t);
        Bird.SetLerp(a.Bird, b.Bird, t);
        if (a.MountT >= 0L && b.MountT >= 0L)
        {
            MountT = a.MountT + (b.MountT - a.MountT) * t;
        }
    }

    /// <summary>
    /// Dónde se dibuja al viajero mientras sube al lomo: una curva que pasa
    /// por el costado del ave (si estaba frente a la cabeza, la rodea).
    /// </summary>
    public Vector3 MountPoint()
    {
        var body = Bird.Body;
        double t = D.Clamp((double)MountT, 0.0, 1.0);
        double k = Bird.Genome.Size;
        var side = body.Position + (body.Right * (MountSide * 0.95 * k)) + (body.Up * (0.85 * k)) - (body.Forward * (0.1 * k));
        var end = Bird.Saddle;
        var a = MountFrom * ((1L - t) * (1L - t));
        return a + (side * (2L * t * (1L - t))) + (end * (t * t));
    }
}

/// <summary>
/// Las reglas de montar, bajar, caer y llamar al ave (`mount.md` §5–7).
/// Un paso a la vez, en el bucle fijo.
/// </summary>
public partial class Ride
{
    public const double MountTime = 0.4;
    /// <summary>
    /// Montar se mide al cuerpo del ave, no a su centro (`mount.md` §15.7):
    /// del viajero a la cápsula cola–pecho ([keepOutOfBird]), en planta.
    /// Con su borde a esto o menos (~1,5 m), «E Montar»; y solo si la miras
    /// (el objetivo bajo el punto de mira, [aimed]).
    /// </summary>
    public const double MountGap = 0.5;
    /// <summary>
    /// Al llamarla apunta a posarse con el pecho a esto de ti: se posa
    /// hasta 0,4 u antes (del lado por donde llega) y [keepOutOfBird] no la
    /// deja más cerca de ~0,2 u, así queda entre las dos, a un paso, dentro
    /// de [mountGap].
    /// </summary>
    public const double CallGap = 0.05;
    /// <summary>En el aire, el ave te atrapa cuando su lomo pasa a menos de esto.</summary>
    public const double CatchReach = 0.8;
    /// <summary>Más lejos que esto, al llamarla entra volando desde la niebla.</summary>
    public const double FarCall = 400.0;
    /// <summary>
    /// Sola, se queda a su aire mientras estés a menos de esto (sobre el
    /// suelo): posada, picoteando, dando pasitos.
    /// </summary>
    public const double StayRadius = 12.0;
    /// <summary>
    /// Si quedas más lejos que esto, se acerca un poco (margen sobre
    /// [stayRadius] para que no salte a cada paso).
    /// </summary>
    public const double LeaveRadius = 16.0;
    /// <summary>Al acercarse se posa a esta distancia de ti: cerca, nunca a la par.</summary>
    public const double RestDistance = 8.0;
    /// <summary>Más lejos que esto, despega y te sigue por arriba.</summary>
    public const double EscortDistance = 60.0;
    /// <summary>Altura de sus vueltas sobre el suelo que pisas (u).</summary>
    public const double EscortHeight = 30.0;
    /// <summary>Radio de esas vueltas (u).</summary>
    public const double EscortRadius = 10.0;
    /// <summary>Si te quedas quieto este tiempo (s) bajo ella, baja a posarse.</summary>
    public const double EscortSettle = 5.0;
    /// <summary>Más lento que esto (u/s) cuenta como quieto.</summary>
    public const double StillSpeed = 1.0;
    /// <summary>Rapidez de un vuelo corto para acercarse o posarse (u/s).</summary>
    public const double HopSpeed = 12.0;
    /// <summary>Rapidez al llamarla: viene rapidito (u/s).</summary>
    public const double CallSpeed = 26.0;
    /// <summary>Rapidez máxima siguiéndote por arriba (alcanza a una montura).</summary>
    public const double EscortSpeed = 34.0;
    /// <summary>Vueltas en el aire antes de bajar a posarse (s).</summary>
    public const double CircleTime = 10.0;
    /// <summary>
    /// Margen extra para la cámara en 1.ª persona (u): el ojo no se mete
    /// en las plumas al retroceder contra el ave (`mount.md` §19).
    /// </summary>
    public const double BirdCameraMargin = 0.12;
    /// <summary>Bayas que pide para dejarse domar.</summary>
    public const long TameBerries = 3;
    /// <summary>A esta distancia (sobre el suelo) aparece «E Dar bayas».</summary>
    public const double TameReach = 3.0;
    /// <summary>
    /// Lo que vuela al irse a descansar antes de dejar de verse (s, a ~150 u), y de
    /// eso, lo que dura el fundido.
    /// </summary>
    public const double RestFade = 6.0, FadeTail = 1.5;
    /// <summary>
    /// Al volver de descansar entra detrás de la vista: a estas u de ti y a esta
    /// altura; cayendo, de más cerca, para llegar a atraparte.
    /// </summary>
    public const double EnterDistance = 70.0, EnterHeight = 18.0, EnterFalling = 22.0;
    /// <summary>El nido queda entre estas distancias del inicio.</summary>
    public const double NestMin = 300.0;
    /// <summary>El nido queda entre estas distancias del inicio.</summary>
    public const double NestMax = 700.0;
    /// <summary>Puntos que se prueban para la cima del nido.</summary>
    public const long NestTries = 64;
    /// <summary>Libre de rocas y árboles alrededor del nido (u).</summary>
    public const double NestClear = 6.0;
    /// <summary>A esta distancia sus rocas ya están cargadas: ahí se corre al claro.</summary>
    public const double NestSettle = 100.0;
    /// <summary>
    /// Da vueltas sobre su cima los últimos [nestFly] s de cada
    /// [nestCycle], a [nestHeight] u de alto, si no estás a [nestShy] u
    /// (`doma_ganada.md` §5).
    /// </summary>
    public const double NestCycle = 60.0;
    /// <summary>
    /// Da vueltas sobre su cima los últimos [nestFly] s de cada
    /// [nestCycle], a [nestHeight] u de alto, si no estás a [nestShy] u
    /// (`doma_ganada.md` §5).
    /// </summary>
    public const double NestFly = 25.0;
    public const double NestHeight = 30.0;
    public const double NestShy = 40.0;
    /// <summary>
    /// El viajero a pie o cayendo (o montado en una criatura de tierra o
    /// agua, con los números de la montura: [setWalkerTuning]).
    /// </summary>
    public FlightPhysics Walker;
    /// <summary>El ave montada.</summary>
    public FlightPhysics Flyer;
    /// <summary>El ave con la que se armó (o la última de [setGenome]).</summary>
    public BirdGenome FlyerGenome;
    public readonly BirdPilot Pilot;
    /// <summary>
    /// Si la E de este paso va dirigida al ave (es el objetivo bajo el
    /// punto de mira, `recursos.md` §5.1). Lo pone el juego antes de cada
    /// [step]. Sin mirarla, la E no la monta ni la trae a tu lado si ya
    /// está cerca (§15.7). Por defecto true: la física sola (pruebas,
    /// vuelo de prueba) se comporta como siempre.
    /// </summary>
    public bool Aimed = true;
    public Vector3 _nestClean;

    public Ride(FlightWorld world, BirdGenome genome)
    {
        this.FlyerGenome = genome;
        this.Walker = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
        this.Flyer = new FlightPhysics(world: world, abilities: BirdLib.BirdAbilities, tuning: genome.Tuning);
        this.Pilot = new BirdPilot(world);
    }

    /// <summary>
    /// Pone los números de una montura de tierra o agua al viajero (null:
    /// vuelve a ser el viajero a pie). `criaturas.md` §7.3. Con [wings]
    /// (las que vuelan con jinete, §20.3) despega y aletea con esos números.
    /// </summary>
    public void SetWalkerTuning(FlightTuning tuning, FlightAbilities wings = null)
    {
        Walker = new FlightPhysics(world: Walker.World, abilities: ((tuning is not null) && (wings is not null)) ? wings : BirdLib.WalkerAbilities, canFly: (tuning is not null) && (wings is not null), tuning: tuning ?? FlightTuning.Traveler);
    }

    /// <summary>Cambia de ave (otra semilla): su tamaño cambia la física.</summary>
    public void SetGenome(RideState r, BirdGenome genome)
    {
        r.Bird.Genome = genome;
        FlyerGenome = genome;
        Flyer = new FlightPhysics(world: Flyer.World, abilities: BirdLib.BirdAbilities, tuning: genome.Tuning);
        if (r.Mounted)
        {
            _sitOnSaddle(r);
        }
        else if (r.Bird.Body.IsGrounded)
        {
            Pilot.Settle(r.Bird);
        }
    }

    /// <summary>
    /// Hasta dónde llega montar, del viajero al centro del ave en el peor
    /// caso (la cola hacia ti): para la oferta de la E y el cono.
    /// </summary>
    public static double MountReach(BirdGenome g)
    {
        return 0.6 * g.Size + 0.8 * g.BodyRadius + MountGap;
    }

    /// <summary>
    /// Cuánto dura subirse desde [from]: [mountTime] al lado; desde más de
    /// 1,5 u, un salto algo más largo.
    /// </summary>
    public static double MountDuration(Vector3 from, Vector3 saddle)
    {
        return MountTime + 0.15 * System.Math.Max(0.0, from.DistanceTo(saddle) - 1.5);
    }

    /// <summary>Si el viajero puede montar ahora (para el aviso «E Montar»).</summary>
    public bool CanMount(RideState r)
    {
        return (r.Status == BirdStatus.Tame) && (!r.Mounted) && (!r.Mounting) && r.Rider.IsGrounded && r.Rider.Tumble <= 0L && (r.Bird.Mode == BirdMode.Waiting) && BodyGap(r.Rider.Position, r.Bird) <= MountGap;
    }

    /// <summary>
    /// Del viajero en [p] al borde del cuerpo del ave posada (la cápsula
    /// cola–pecho de [keepOutOfBird]), en planta.
    /// </summary>
    public static double BodyGap(Vector3 p, BirdState bird)
    {
        var g = bird.Genome;
        var b = bird.Body;
        var up = p.Normalized();
        var rel = b.Position - p;
        var flat = rel - (up * rel.Dot(up));
        var fwd = b.Forward - (up * b.Forward.Dot(up));
        if (fwd.Length2 < 1e-8)
        {
            return flat.Length - 0.8 * g.BodyRadius;
        }
        fwd.Normalize();
        double along = D.Clamp((double)(-flat.Dot(fwd)), (-0.6) * g.Size, 0.3 * g.Size);
        return (flat + (fwd * along)).Length - 0.8 * g.BodyRadius;
    }

    /// <summary>Ya está cerca y esperando: la E sin mirarla no la llama (§15.7).</summary>
    public bool _settledNear(RideState r)
    {
        return (r.Bird.Mode == BirdMode.Waiting) && _flatDistance(r.Rider.Position, r.Bird.Body.Position) < LeaveRadius;
    }

    /// <summary>
    /// Distancia sobre el suelo (sin la diferencia de altura: el lomo del
    /// ave queda más alto que el viajero).
    /// </summary>
    public static double _flatDistance(Vector3 a, Vector3 b)
    {
        var up = a.Normalized();
        var d = b - a;
        return (d - (up * d.Dot(up))).Length;
    }

    public void Step(RideState r, FlightInput input, double dt)
    {
        if (r.Mounting)
        {
            r.MountT += dt / MountDuration(r.MountFrom, r.Bird.Saddle);
            _sitOnSaddle(r);
            if (r.MountT >= 1L)
            {
                var o2_ = r;
                o2_.MountT = -1.0;
                o2_.Mounted = true;
                r.Bird.Mode = BirdMode.Mounted;
                r.Bird.Body.ActionHeld = true;
                // la E no cuenta como salto
            }
            return;
        }
        if (r.Mounted)
        {
            Flyer.Step(r.Bird.Body, input.CopyWith(interact: false), dt);
            _sitOnSaddle(r);
            if (input.Interact)
            {
                _dismount(r);
            }
            return;
        }
        // E antes que la física: si en el mismo paso llega Espacio, el salto
        // no le gana a subirse.
        if (input.Interact && Aimed && CanMount(r))
        {
            _startMount(r);
            return;
        }
        Walker.Step(r.Rider, input, dt);
        KeepOutOfBird(r.Rider, r.Bird, Walker.Tuning.BodyRadius);
        switch (r.Status)
        {
            case var c3_ when c3_ == BirdStatus.Tame:
                if (input.Interact && (Aimed || (!_settledNear(r))))
                {
                    Call(r);
                }
                _flyAlone(r, dt);
                break;
            case var c4_ when c4_ == BirdStatus.Wild:
                _stayAtNest(r, dt);
                break;
            case var c5_ when c5_ == BirdStatus.Resting:
                _rest(r, dt);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// El cuerpo del ave como cápsula en planta: de la cola al pecho, con
    /// radio 0,8 × [BirdGenome.bodyRadius]. Si el viajero a pie quedó
    /// dentro (más [radius] y [birdCameraMargin]), lo saca de lado, sin
    /// cambiar su altura. No hace nada si el ave está en el aire.
    /// </summary>
    public static void KeepOutOfBird(FlightState rider, BirdState bird, double radius)
    {
        var g = bird.Genome;
        var b = bird.Body;
        var up = rider.Up;
        var rel = b.Position - rider.Position;
        double h = rel.Dot(up);
        if (System.Math.Abs(h) > 1.2 * g.Size + 0.3)
        {
            return;
        }
        var fwd = b.Forward - (up * b.Forward.Dot(up));
        if (fwd.Length2 < 1e-8)
        {
            return;
        }
        fwd.Normalize();
        // Segmento cola–pecho (u desde el centro del ave).
        double tail = (-0.6) * g.Size;
        double chest = 0.3 * g.Size;
        var flat = rel - (up * h);
        // del viajero al ave, en planta
        double along = D.Clamp((double)(-flat.Dot(fwd)), tail, chest);
        var closest = flat + (fwd * along);
        // del viajero al eje, en planta
        double d = closest.Length;
        double need = 0.8 * g.BodyRadius + radius + BirdCameraMargin;
        if (d >= need)
        {
            return;
        }
        Vector3 away = (d > 1e-6) ? closest / (-d) : up.Cross(fwd).Normalized();
        double len = rider.Position.Length;
        var o6_ = rider.Position;
        o6_.AddScaled(away, need - d);
        o6_.Normalize();
        o6_.Scale(len);
    }

    /// <summary>Pone al viajero en el ave de una (vuelo de prueba, multijugador).</summary>
    public void MountNow(RideState r)
    {
        Pilot.Settle(r.Bird);
        var o7_ = r;
        o7_.Mounted = true;
        o7_.MountT = -1.0;
        r.Bird.Mode = BirdMode.Mounted;
        _sitOnSaddle(r);
    }

    /// <summary>
    /// Llega con el gancho al ave (`santuarios_y_mazmorras.md` §3.2): la
    /// monta de una, posada o volando.
    /// </summary>
    public void HookMount(RideState r)
    {
        if (r.Bird.Body.IsGrounded)
        {
            MountNow(r);
        }
        else
        {
            _catch(r);
        }
    }

    public void _startMount(RideState r)
    {
        var body = r.Bird.Body;
        var rel = r.Rider.Position - body.Position;
        var o8_ = r;
        o8_.MountT = 0.0;
        o8_.MountSide = (rel.Dot(body.Right) >= 0L) ? 1.0 : -1.0;
        r.MountFrom.SetFrom(r.Rider.Position);
    }

    /// <summary>El viajero va sentado: misma orientación que el ave, alas plegadas.</summary>
    public void _sitOnSaddle(RideState r)
    {
        var b = r.Bird.Body;
        var o9_ = r.Rider;
        o9_.Position = r.Mounting ? r.MountPoint() : r.Bird.Saddle;
        o9_.Forward = b.Forward.Clone();
        o9_.PitchAngle = b.PitchAngle;
        o9_.Bank = b.Bank;
        o9_.Mode = MotionMode.Grounded;
        o9_.Speed = 0.0;
        o9_.Climb = 0.0;
        o9_.Tumble = 0.0;
        o9_.InWater = false;
    }

    public void _dismount(RideState r)
    {
        var b = r.Bird;
        var body = b.Body;
        r.Mounted = false;
        var rider = r.Rider;
        if (body.IsGrounded)
        {
            // Baja por un costado.
            var side = body.Position + (body.Right * 1.1);
            var dir = side.Normalized();
            rider.Position = dir * (Walker.World.SurfaceRadius(dir) + Walker.Tuning.GroundOffset);
            rider.Mode = MotionMode.Grounded;
            rider.PitchAngle = 0.0;
            rider.Bank = 0.0;
            Pilot.Settle(b);
        }
        else
        {
            // En pleno vuelo: sale con la velocidad del ave, en caída libre.
            var v = body.Velocity;
            var up = body.Up;
            double vertical = v.Dot(up);
            var horizontal = v - (up * vertical);
            rider.Mode = MotionMode.Falling;
            rider.Speed = horizontal.Length;
            rider.Climb = vertical;
            rider.PitchAngle = 0.0;
            rider.ActionHeld = false;
            if (horizontal.Length2 > 1e-6)
            {
                rider.Forward = horizontal.Normalized();
            }
            b.Velocity.SetFrom(v);
            b.Mode = BirdMode.Circling;
            b.Timer = 0.0;
            // Da vueltas al lado de donde te soltaste.
            b.Anchor.SetFrom(body.Position - (body.Right * 10.0));
        }
        rider.ActionHeld = true;
    }

    /// <summary>
    /// X (o E sin poder montar): el ave viene rapidito a donde estás
    /// (`mount.md` §7, §15). Montado o subiendo, nada.
    /// </summary>
    public void Call(RideState r, Vector3 look = null)
    {
        var b = r.Bird;
        if (r.Status == BirdStatus.Wild)
        {
            return;
        }
        if (r.Status == BirdStatus.Resting)
        {
            // Vuelve de descansar (`mount.md` §16): si todavía se veía, da la
            // vuelta; si no, entra desde donde no la ves.
            if (Hidden(r) && (!r.Mounted) && (!r.Mounting))
            {
                _enter(r, look ?? r.Rider.Forward);
            }
            r.Status = BirdStatus.Tame;
            b.Mode = BirdMode.Waiting;
        }
        if (r.Mounted || r.Mounting || (b.Mode == BirdMode.Coming))
        {
            return;
        }
        var rider = r.Rider.Position;
        var away = b.Body.Position - rider;
        if (away.Length > FarCall)
        {
            // Muy lejos: entra volando desde el borde de la niebla, del lado
            // donde estaba (no aparece de golpe a la vista).
            var up = rider.Normalized();
            var flat = away - (up * away.Dot(up));
            if (flat.Length2 < 1e-6)
            {
                flat = r.Rider.Forward.Clone();
            }
            double ground = Walker.World.SurfaceRadius(up);
            var start = rider + (flat.Normalized() * (FarCall * 0.95));
            var dir = start.Normalized();
            // A tu altura si estás en lo alto (p. ej. en el lomo de un titán
            // del cielo, `colosales.md` §12.6.1): si no, subía 700 u.
            b.Body.Position = dir * System.Math.Max(System.Math.Max(Walker.World.SurfaceRadius(dir), ground) + 30L, rider.Length + 10L);
            b.Velocity.SetFrom((-flat.Normalized()) * 14.0);
        }
        else if (b.Body.IsGrounded)
        {
            // Despega: un saltito hacia arriba.
            b.Velocity.SetFrom((b.Body.Up * 4.0) + (b.Body.Forward * 2.0));
        }
        b.Mode = BirdMode.Coming;
        b.Timer = 0.0;
    }

    /// <summary>La pone volando hacia ti, detrás de donde miras ([look]).</summary>
    public void _enter(RideState r, Vector3 look)
    {
        var b = r.Bird;
        var me = r.Rider.Position;
        var up = me.Normalized();
        var back = up * look.Dot(up) - look;
        if (back.Length2 < 1e-6)
        {
            back = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        }
        back.Normalize();
        bool falling = r.Rider.IsFalling;
        var at = me + (back * (falling ? EnterFalling : EnterDistance));
        var dir = at.Normalized();
        double high = falling ? me.Length + 1L : System.Math.Max(Walker.World.SurfaceRadius(dir), me.Length) + EnterHeight;
        b.Body.Position = dir * System.Math.Max(high, Walker.World.SurfaceRadius(dir) + 2L);
        b.Body.Forward = -back;
        // Cayendo entra lanzada: te alcanza en ~1 s.
        b.Velocity.SetFrom(back * (falling ? -26.0 : -14.0));
        if (falling)
        {
            b.Velocity.AddScaled(r.Rider.Velocity, 1.0);
        }
        b.Body.Mode = MotionMode.Airborne;
        r.Entered = 0.0;
    }

    /// <summary>El ave sin jinete: espera, viene, da vueltas o se posa.</summary>
    public void _flyAlone(RideState r, double dt)
    {
        var b = r.Bird;
        var rider = r.Rider;
        b.Timer += dt;
        r.Entered += dt;
        double distance = rider.Position.DistanceTo(b.Body.Position);
        switch (b.Mode)
        {
            case var c10_ when c10_ == BirdMode.Waiting:
            case var c11_ when c11_ == BirdMode.Mounted:
                b.Mode = BirdMode.Waiting;
                if (b.Body.IsGrounded)
                {
                    b.Body.WingPhase += dt;
                }
                else
                {
                    // Sobre el agua no se posa: suspendida (`mount.md` §18.1).
                    Pilot.Hover(b, dt, b.Anchor);
                }
                if (rider.IsFalling)
                {
                    break;
                }
                // Radio de estancia (§15): lejísimos, te sigue por arriba; fuera
                // del radio, se acerca un poco con un vuelo corto.
                double flat = _flatDistance(rider.Position, b.Body.Position);
                if (flat > EscortDistance)
                {
                    _takeOff(b);
                    b.Mode = BirdMode.Escort;
                    b.Timer = 0.0;
                }
                else if (flat > LeaveRadius)
                {
                    _takeOff(b);
                    b.Mode = BirdMode.Landing;
                    b.Timer = 0.0;
                    b.Anchor.SetFrom(_restSpot(r));
                }
                break;
            case var c12_ when c12_ == BirdMode.Escort:
                _escort(r, dt);
                break;
            case var c13_ when c13_ == BirdMode.Circling:
                _circle(b, b.Anchor, dt);
                if (b.Timer > CircleTime)
                {
                    var dir = b.Body.Position.Normalized();
                    b.Mode = BirdMode.Landing;
                    b.Timer = 0.0;
                    b.Anchor.SetFrom(_landSpot(b, dir));
                }
                break;
            case var c14_ when c14_ == BirdMode.Landing:
                if ((!rider.IsFalling) && _flatDistance(rider.Position, b.Body.Position) > EscortDistance)
                {
                    b.Mode = BirdMode.Escort;
                    b.Timer = 0.0;
                    break;
                }
                _approach(b, b.Anchor, dt, face: null, maxSpeed: HopSpeed);
                break;
            case var c15_ when c15_ == BirdMode.Coming:
                if (rider.IsFalling)
                {
                    // A atraparlo: apunta a donde estará, debajo, a su velocidad.
                    var v = rider.Velocity;
                    double lead = D.Clamp((double)(distance / 30L), 0.0, 1.0);
                    // Que su LOMO (no su centro) quede donde estará el viajero: en
                    // picada el lomo va de lado, no arriba.
                    var saddle = b.Saddle - b.Body.Position;
                    var target = rider.Position + (v * lead) - saddle;
                    // Llega a tiempo si la llamaste con caída por delante
                    // (`combate.md` §17.10.3): de lejos acelera más.
                    double fast = D.Clamp((double)(distance * 1.1), 34.0, 60.0);
                    Pilot.Fly(b, dt, target: target, targetVelocity: v, maxSpeed: fast);
                    if (b.Saddle.DistanceTo(rider.Position) < CatchReach)
                    {
                        _catch(r);
                    }
                }
                else
                {
                    // Se posa cerca del viajero (a su alcance para montar), del lado
                    // por donde llega.
                    var up = rider.Up;
                    var side = b.Body.Position - rider.Position;
                    side.AddScaled(up, -side.Dot(up));
                    if (side.Length2 < 1e-6)
                    {
                        side = rider.Forward.Clone();
                    }
                    // De frente a ti: el pecho queda a [callGap] (§15.7).
                    var g = b.Genome;
                    var spot = rider.Position + (side.Normalized() * (0.3 * g.Size + 0.8 * g.BodyRadius + CallGap));
                    var dir = spot.Normalized();
                    // Si nadas, se queda suspendida a tu lado (`mount.md` §18.1).
                    Vector3 point = Pilot.World.IsWater(dir) ? Pilot.HoverPoint(b, spot) : dir * (Pilot.World.SurfaceRadius(dir) + b.Genome.GroundOffset);
                    _approach(b, point, dt, face: rider.Position, maxSpeed: CallSpeed);
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// El claro más cercano a [nest] (hasta 40 u), en tierra; si no hay, el
    /// mismo. Las rocas son de la semilla: siempre sale el mismo.
    /// </summary>
    public Vector3 _clearNest(Vector3 nest, double groundOffset)
    {
        var world = Pilot.World;
        bool clear(Vector3 dir)
        {
            return (!world.IsWater(dir)) && (world.ObstaclePush(dir * (world.SurfaceRadius(dir) + 1L), NestClear) is null);
        }
        var up = nest.Normalized();
        if (clear(up))
        {
            return nest;
        }
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        for (double r = 5.0; r <= 40L; r += 5L)
        {
            for (long k = 0; k < 12; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                var dir = (nest + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * r)).Normalized();
                if (clear(dir))
                {
                    return dir * (world.SurfaceRadius(dir) + groundOffset);
                }
            }
        }
        return nest;
    }

    /// <summary>Si el viajero puede darle las bayas ahora.</summary>
    public bool CanTame(RideState r)
    {
        return (r.Status == BirdStatus.Wild) && (!r.Mounted) && r.Rider.IsGrounded && _flatDistance(r.Rider.Position, r.Bird.Body.Position) < System.Math.Max(TameReach, MountReach(r.Bird.Genome));
    }

    /// <summary>
    /// Con las bayas se deja montar por primera vez (`doma_ganada.md` §5):
    /// sigue siendo salvaje hasta que la aguantes.
    /// </summary>
    public bool TryWild(RideState r)
    {
        if (!CanTame(r))
        {
            return false;
        }
        _startMount(r);
        return true;
    }

    /// <summary>
    /// Terminó la prueba: [tamed], es tuya y sigues volando; si no, te bajas
    /// (rodando con [thrown]) y vuelve a su nido.
    /// </summary>
    public void EndWild(RideState r, bool tamed, bool thrown = false)
    {
        if (r.Status != BirdStatus.Wild)
        {
            return;
        }
        if (tamed)
        {
            r.Status = BirdStatus.Tame;
            return;
        }
        r.MountT = -1.0;
        if (r.Mounted)
        {
            _dismount(r);
        }
        if (thrown)
        {
            r.Rider.Tumble = Walker.Tuning.TumbleTime;
        }
        r.Bird.Timer = 0.0;
    }

    /// <summary>Se deja domar: ya es tuya y espera donde está.</summary>
    public void Tame(RideState r)
    {
        if (r.Status != BirdStatus.Wild)
        {
            return;
        }
        r.Status = BirdStatus.Tame;
        var o16_ = r.Bird;
        o16_.Mode = BirdMode.Waiting;
        o16_.Timer = 0.0;
    }

    /// <summary>
    /// Sale una compañera: el ave se va a descansar (vuela arriba y lejos y
    /// se desvanece). Montada o salvaje, nada.
    /// </summary>
    public void Rest(RideState r)
    {
        if ((r.Status != BirdStatus.Tame) || r.Mounted || r.Mounting)
        {
            return;
        }
        var b = r.Bird;
        r.Status = BirdStatus.Resting;
        _takeOff(b);
        var up = r.Rider.Position.Normalized();
        var away = b.Body.Position - r.Rider.Position;
        away.AddScaled(up, -away.Dot(up));
        if (away.Length2 < 1e-6)
        {
            away = -r.Rider.Forward;
        }
        b.Mode = BirdMode.Escort;
        b.Timer = 0.0;
        b.Anchor.SetFrom(b.Body.Position + (away.Normalized() * 220.0) + (up * 90.0));
    }

    /// <summary>
    /// La quita ya, sin despedida: solo fotos y pruebas (V es [Rest]). Montada,
    /// subiendo o salvaje, nada (false).
    /// </summary>
    public bool Store(RideState r)
    {
        if ((r.Status != BirdStatus.Tame) || r.Mounted || r.Mounting)
        {
            return false;
        }
        r.Status = BirdStatus.Resting;
        var o17_ = r.Bird;
        o17_.Mode = BirdMode.Waiting;
        o17_.Timer = RestFade;
        r.Bird.Velocity.SetZero();
        return true;
    }

    /// <summary>
    /// La pone ya en [point] (el suelo o la superficie del agua bajo su
    /// centro), mirando a [forward]: solo fotos, pruebas y el tráiler (V es [Call]). Sobre el agua queda
    /// flotando posada (§18.1). En el aire ([air]) sale debajo de ti y te
    /// atrapa ([point] no se usa). Salvaje, montada o subiendo, nada (false).
    /// </summary>
    public bool Summon(RideState r, Vector3 point, Vector3 forward, bool air = false)
    {
        if ((r.Status == BirdStatus.Wild) || r.Mounted || r.Mounting)
        {
            return false;
        }
        r.Status = BirdStatus.Tame;
        var b = r.Bird;
        b.Timer = 0.0;
        b.Mode = BirdMode.Waiting;
        b.Velocity.SetZero();
        var up = point.Normalized();
        var f = forward - (up * forward.Dot(up));
        if (f.Length2 > 1e-8)
        {
            b.Body.Forward = f.Normalized();
        }
        if (air)
        {
            // Sale debajo de ti y te atrapa al momento, a tu velocidad (cayendo
            // o planeando no hay dónde posarla).
            b.Body.Position = r.Rider.Position.Clone();
            b.Body.Position = r.Rider.Position - (b.Saddle - b.Body.Position);
            b.Velocity.SetFrom(r.Rider.Velocity);
            _catch(r);
            return true;
        }
        b.Body.Position = up * (point.Length + b.Genome.GroundOffset);
        Pilot.Settle(b);
        return true;
    }

    /// <summary>Descansando y ya fuera de la vista: no se dibuja ni se simula.</summary>
    public static bool Hidden(RideState r)
    {
        return (r.Status == BirdStatus.Resting) && r.Bird.Timer >= RestFade;
    }

    /// <summary>Cuánto se ve: baja al final de irse a descansar y sube al volver.</summary>
    public static double Fade(RideState r)
    {
        return D.Clamp((r.Status == BirdStatus.Resting) ? (RestFade - r.Bird.Timer) / FadeTail : r.Entered / FadeTail, 0.0, 1.0);
    }

    public void _rest(RideState r, double dt)
    {
        var b = r.Bird;
        if (b.Timer >= RestFade)
        {
            return;
        }
        b.Timer += dt;
        Pilot.Fly(b, dt, target: b.Anchor, targetVelocity: new Vector3(default(Vector3.CtorZero)), maxSpeed: CallSpeed);
    }

    /// <summary>La salvaje se queda en su nido (si la apartan, vuelve a él).</summary>
    public void _stayAtNest(RideState r, double dt)
    {
        var b = r.Bird;
        var nest = r.Nest;
        b.Body.WingPhase += dt;
        if (nest is null)
        {
            return;
        }
        b.Timer += dt;
        if ((!D.Identical(nest, _nestClean)) && r.Rider.Position.DistanceTo(nest) < NestSettle)
        {
            nest = r.Nest = _nestClean = _clearNest(nest, b.Genome.GroundOffset);
        }
        bool away = r.Rider.Position.DistanceTo(nest) > NestShy;
        if (away && (D.Mod(b.Timer, NestCycle)) > NestCycle - NestFly)
        {
            var up = nest.Normalized();
            _circle(b, nest + (up * NestHeight), dt);
            return;
        }
        if (b.Body.IsGrounded && b.Body.Position.DistanceTo(nest) < 1L)
        {
            return;
        }
        _approach(b, nest, dt, face: null, maxSpeed: HopSpeed);
    }

    /// <summary>
    /// El nido del ave salvaje: la cima más alta de 64 puntos de tierra a
    /// 300–700 u de
    /// [start], elegidos con la [seed] del planeta (igual en toda PC).
    /// </summary>
    public static Vector3 NestFor(FlightWorld world, Vector3 start, long seed, double groundOffset)
    {
        var up = start.Normalized();
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        var rng = new DartRandom(seed ^ 0x6e1d0);
        double radius = world.SurfaceRadius(up);
        Vector3 best = default;
        double bestH = DartDouble.NegativeInfinity;
        for (long i = 0; i < NestTries; i++)
        {
            double a = rng.NextDouble() * 2L * System.Math.PI;
            double d = NestMin + rng.NextDouble() * (NestMax - NestMin);
            var dir = (up + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (d / radius)));
            dir.Normalize();
            // En el agua, solo si no hay tierra.
            double h2 = world.SurfaceRadius(dir) - (world.IsWater(dir) ? (double)(1e6) : (double)(0L));
            if (h2 > bestH)
            {
                bestH = h2;
                best = dir;
            }
        }
        // De ahí se sube hasta la cumbre: el más alto de la muestra suele
        // quedar en una ladera.
        var top = best;
        double h = world.SurfaceRadius(top);
        foreach (double step in DartList<double>.Unmodifiable(new double[] { 24.0, 12.0, 6.0, 3.0 }))
        {
            {
                bool moved = true;
                long n = 0;
                for (; moved && n < 12; n++)
                {
                    moved = false;
                    for (long k = 0; k < 8; k++)
                    {
                        double a = (k * System.Math.PI) / 4L;
                        var d = (top + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (step / radius)));
                        d.Normalize();
                        double far = d.AngleTo(up) * radius;
                        if (far < NestMin || far > NestMax || world.IsWater(d))
                        {
                            continue;
                        }
                        double r = world.SurfaceRadius(d);
                        if (r <= h + 0.05)
                        {
                            continue;
                        }
                        top = d;
                        h = r;
                        moved = true;
                    }
                }
            }
        }
        return top * (h + groundOffset);
    }

    /// <summary>Despega con un saltito (si estaba posada).</summary>
    public void _takeOff(BirdState b)
    {
        if (!b.Body.IsGrounded)
        {
            return;
        }
        b.Velocity.SetFrom((b.Body.Up * 4.0) + (b.Body.Forward * 1.5));
    }

    /// <summary>
    /// Dónde se posa al acercarse: a [restDistance] de ti, del lado por
    /// donde viene y un poco girada (no en tu camino ni a la par).
    /// </summary>
    public Vector3 _restSpot(RideState r)
    {
        var rider = r.Rider;
        var up = rider.Position.Normalized();
        var side = r.Bird.Body.Position - rider.Position;
        side.AddScaled(up, -side.Dot(up));
        if (side.Length2 < 1e-4)
        {
            side = rider.Right - (up * rider.Right.Dot(up));
        }
        side.Normalize();
        Quaternion.AxisAngle(up, 0.5).Rotate(side);
        var spot = rider.Position + (side * RestDistance);
        return _landSpot(r.Bird, spot);
    }

    /// <summary>
    /// Tierra cerca de [spot] donde posarse; si solo hay agua, el punto
    /// suspendido sobre ella (`mount.md` §18.1).
    /// </summary>
    public Vector3 _landSpot(BirdState b, Vector3 spot)
    {
        return Pilot.DryNear(spot, b.Genome.GroundOffset) ?? Pilot.HoverPoint(b, spot);
    }

    /// <summary>
    /// Te sigue en círculos bien arriba (§15). Si te quedas quieto un rato,
    /// baja a posarse cerca.
    /// </summary>
    public void _escort(RideState r, double dt)
    {
        var b = r.Bird;
        var rider = r.Rider;
        var up = rider.Position.Normalized();
        double r0 = System.Math.Max(Pilot.World.SurfaceRadius(up) + EscortHeight, rider.Position.Length + EscortHeight * 0.6);
        var center = up * r0;
        var rel = b.Body.Position - center;
        rel.AddScaled(up, -rel.Dot(up));
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        double angle = System.Math.Atan2(rel.Dot(e2), rel.Dot(e1)) + 0.5;
        var target = center + (((e1 * System.Math.Cos(angle)) + (e2 * System.Math.Sin(angle))) * EscortRadius);
        var v = rider.Velocity;
        var tangent = ((e2 * System.Math.Cos(angle)) - (e1 * System.Math.Sin(angle))) * 6.0;
        tangent.AddScaled(v, 1.0);
        tangent.AddScaled(up, -v.Dot(up));
        Pilot.Fly(b, dt, target: target, targetVelocity: tangent, maxSpeed: EscortSpeed);
        bool moving = rider.IsFalling || v.Length > StillSpeed;
        if (moving)
        {
            b.Timer = 0.0;
        }
        if (b.Timer > EscortSettle)
        {
            b.Mode = BirdMode.Landing;
            b.Timer = 0.0;
            b.Anchor.SetFrom(_restSpot(r));
        }
    }

    /// <summary>Vuela hacia [point] y, al llegar, se posa ahí.</summary>
    public void _approach(BirdState b, Vector3 point, double dt, Vector3 face = null, double maxSpeed = 18.0)
    {
        var up = point.Normalized();
        var rel = point - b.Body.Position;
        double flat = (rel - (up * rel.Dot(up))).Length;
        // De lejos llega por arriba y baja al final (no a ras del suelo).
        Vector3 target = (flat > 8L) ? point + (up * (4L + flat * 0.12)) : point;
        Pilot.Fly(b, dt, target: target, targetVelocity: new Vector3(default(Vector3.CtorZero)), maxSpeed: maxSpeed, landing: true);
        if (b.Body.Position.DistanceTo(point) < 0.4 && b.Velocity.Length < 2.5)
        {
            Pilot.Settle(b, face: face);
        }
    }

    /// <summary>Da vueltas de 10 u de radio alrededor de [anchor].</summary>
    public void _circle(BirdState b, Vector3 anchor, double dt)
    {
        var up = anchor.Normalized();
        var rel = b.Body.Position - anchor;
        rel.AddScaled(up, -rel.Dot(up));
        // Base fija del círculo (no depende de lo que haga el viajero).
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        double angle = System.Math.Atan2(rel.Dot(e2), rel.Dot(e1)) + 0.6;
        const double radius = 10.0;
        // Arriba del suelo al menos 15.
        double r0 = System.Math.Max(anchor.Length, Pilot.World.SurfaceRadius(up) + 15L);
        var center = up * r0;
        var target = center + (((e1 * System.Math.Cos(angle)) + (e2 * System.Math.Sin(angle))) * radius);
        var tangent = ((e2 * System.Math.Cos(angle)) - (e1 * System.Math.Sin(angle))) * 8.0;
        Pilot.Fly(b, dt, target: target, targetVelocity: tangent, maxSpeed: 14.0);
    }

    /// <summary>El ave atrapó al viajero en el aire: sigue volando, ya montada.</summary>
    public void _catch(RideState r)
    {
        var b = r.Bird;
        var body = b.Body;
        var v = b.Velocity;
        var up = body.Up;
        double vertical = v.Dot(up);
        double hs = (v - (up * vertical)).Length;
        body.Mode = MotionMode.Airborne;
        body.PitchAngle = D.Clamp((double)System.Math.Atan2(vertical, System.Math.Max(hs, 0.5)), -1.1, 0.6);
        body.Speed = System.Math.Max(System.Math.Sqrt(hs * hs + vertical * vertical), Flyer.Tuning.MinAirSpeed);
        body.Climb = vertical;
        body.ActionHeld = true;
        r.Mounted = true;
        b.Mode = BirdMode.Mounted;
        _sitOnSaddle(r);
    }
}
