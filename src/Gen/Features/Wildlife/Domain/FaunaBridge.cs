// Traducido de features/wildlife/domain/fauna_bridge.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Lo que el cuerpo de un animal necesita saber de su cerebro en cada
/// cuadro (`fauna_por_planeta.md` §6, F3a), venga de un `AnimalAgent`
/// (caza, fauna de granja) o de un caminante de corral.
/// </summary>
public partial class FaunaInput
{
    /// <summary>Único dentro de su fuente.</summary>
    public readonly long Id;
    public readonly AnimalKind Kind;
    /// <summary>Dónde está (sobre el suelo) y hacia dónde va (unitario, tangente).</summary>
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    public double Speed = 0.0;
    public BodyGesture Gesture = BodyGesture.Stand;
    /// <summary>La oveja esquilada (sin el volumen de lana).</summary>
    public bool Shorn = false;
    /// <summary>Aparecer o irse (0–1) y escondido (no se dibuja).</summary>
    public double Fade = 1.0;
    public bool Hidden = false;
    /// <summary>Muerto: segundos desde que cayó (−1 vivo).</summary>
    public double DyingT = -1.0;
    /// <summary>
    /// Hace cuánto (s) que el cuerpo está a otra altura que el animal, y
    /// cuánto falta para asentar las patas quietas ([FaunaBridge.drive]).
    /// </summary>
    public double Astray = 0.0;
    /// <summary>
    /// Hace cuánto (s) que el cuerpo está a otra altura que el animal, y
    /// cuánto falta para asentar las patas quietas ([FaunaBridge.drive]).
    /// </summary>
    public double SettleIn = 0.0;
    /// <summary>
    /// Todavía va hacia su animal; al llegar con él parado se queda quieto
    /// hasta alejarse más de [FaunaBridge.RestRoom] (§8.6).
    /// </summary>
    public bool Homing = true;

    public FaunaInput(long id, AnimalKind kind)
    {
        this.Id = id;
        this.Kind = kind;
    }

    public bool Dead
    {
        get => DyingT >= 0L;
    }
}

/// <summary>
/// Puente del cerebro de la fauna a su cuerpo (`fauna_por_planeta.md` §6,
/// F3a): el cerebro decide a dónde va y qué hace; el `CreatureBody` lo
/// sigue con peso. El cuerpo no decide nada: camina hacia donde está el
/// animal y hace el gesto de su estado.
/// </summary>
public static partial class FaunaBridge
{
    /// <summary>
    /// Cuánto corrige hacia el cerebro por cada u de distancia (1/s): si el
    /// cuerpo se atrasa en una curva, lo alcanza sin saltos.
    /// </summary>
    public const double Pull = 3.0;
    /// <summary>
    /// Más lejos que esto (u), el cuerpo se corre adonde está el animal.
    /// Corriendo, más: el cuerpo gira antes de arrancar y se atrasa un poco
    /// (`criaturas.md` §5.2.4).
    /// </summary>
    public const double Snap = 1.5;
    /// <summary>Lo que se suma a [snap] por cada u/s de rapidez (s).</summary>
    public const double SnapPerSpeed = 0.6;
    /// <summary>Desde esta rapidez (u/s) va huyendo: acelera más.</summary>
    public const double FleeSpeed = 1.2;
    /// <summary>
    /// Cuánto más acelera huyendo (con el giro antes de arrancar, que vale
    /// hasta 1,5).
    /// </summary>
    public const double FleeAccel = 1.5;
    /// <summary>La cabeza gacha desde esta fracción ya es comer.</summary>
    public const double EatFrom = 0.5;
    /// <summary>
    /// Altura (u) que el cuerpo puede diferir de su animal: esto, más
    /// [slopeRoom] por cada u que los separe de lado (en una ladera, el que
    /// va atrás está de verdad más arriba o más abajo).
    /// </summary>
    public const double HeightRoom = 0.4;
    /// <summary>
    /// Altura (u) que el cuerpo puede diferir de su animal: esto, más
    /// [slopeRoom] por cada u que los separe de lado (en una ladera, el que
    /// va atrás está de verdad más arriba o más abajo).
    /// </summary>
    public const double SlopeRoom = 1.0;
    /// <summary>Cuánto (s) puede pasarse de eso: bajar un escalón lleva un momento.</summary>
    public const double AstrayTime = 0.25;
    /// <summary>Más lento que esto (u/s) el animal está parado (§8.6).</summary>
    public const double RestSpeed = 0.05;
    /// <summary>
    /// Parado, lo que el cuerpo puede separarse (× su tamaño) sin volver, y a
    /// cuánto deja de acercarse (parte de eso).
    /// </summary>
    public const double RestRoom = 0.5;
    public const double RestReached = 0.4;
    /// <summary>Cada cuánto (s) se asientan las patas de uno quieto.</summary>
    public const double SettlePeriod = 0.5;
    [System.ThreadStatic] static Vector3 _dOwn; [System.ThreadStatic] static bool _dHas;
    public static Vector3 _d
    {
        get { if (!_dHas) { _dOwn = new Vector3(default(Vector3.CtorZero)); _dHas = true; } return _dOwn; }
        set { _dOwn = value; _dHas = true; }
    }

    /// <summary>Hasta dónde se corre (u) según la rapidez.</summary>
    public static double SnapAt(double speed)
    {
        return Snap + SnapPerSpeed * speed;
    }

    /// <summary>Llena [into] con lo que pide el agente [a].</summary>
    public static FaunaInput FromAgent(AnimalAgent a, FaunaInput into)
    {
        var o1_ = into;
        o1_.Position.SetFrom(a.Position);
        o1_.Heading.SetFrom(a.Heading);
        o1_.Speed = a.Speed;
        o1_.Gesture = GestureOf(dead: a.Dead, sleep: a.SleepK, speed: a.Speed, headDown: a.HeadDown);
        o1_.Fade = a.Fade;
        o1_.Hidden = a.Hidden;
        o1_.DyingT = a.DyingT;
        return into;
    }

    /// <summary>
    /// Pone en [body] la velocidad y el gesto que pide [a]; [dt], lo que
    /// pasó desde la vez anterior.
    /// </summary>
    public static void Drive(FaunaInput a, CreatureBody body, double dt = 0.016666666666666666)
    {
        body.Gesture = a.Gesture;
        var v = body.DesiredVelocity;
        // A otra altura que su animal (`fauna_por_planeta.md` §8.5): el cuerpo
        // solo se corregía de lado, y el que quedaba en el aire seguía ahí.
        var o2_ = _d;
        o2_.SetFrom(body.Center);
        o2_.Sub(a.Position);
        var up = body.Ground.WaterUp;
        double high = _d.Dot(up);
        double side = System.Math.Sqrt(System.Math.Max((double)0L, _d.Length2 - high * high));
        double off = System.Math.Abs((high - body.RestHeight));
        a.Astray = (off > HeightRoom + body.RestHeight + SlopeRoom * side) ? a.Astray + dt : 0.0;
        if (a.Astray > AstrayTime)
        {
            a.Astray = 0.0;
            body.StandAt(a.Position);
        }
        // Quieto ninguna pata da un paso: sin esto se queda parado sobre el
        // aire donde se apoyó.
        a.SettleIn -= dt;
        if (a.SettleIn <= 0L && body.Speed < CreatureBody.SettleBelow)
        {
            a.SettleIn = SettlePeriod;
            body.SettleFeet();
        }
        if ((a.Gesture == BodyGesture.Sleep) || (a.Gesture == BodyGesture.Die))
        {
            v.SetZero();
            return;
        }
        v.SetFrom(a.Heading);
        v.Scale(a.Speed);
        // Hacia el animal desde el punto del suelo que el cuerpo tiene debajo
        // por la normal, que es como se para (§8.6): por la vertical, en una
        // ladera quedaba siempre una diferencia y caminaba sin llegar. A nivel
        // y después subido en vertical al plano del suelo. Quitando lo que sobra por la normal del parche, muy inclinada
        // junto a un borde, iba a un punto del costado del que nunca volvía
        // (§8.5).
        var o3_ = _d;
        o3_.SetFrom(a.Position);
        o3_.Sub(body.Center);
        var n = body.Ground.Normal;
        var c = body.Center;
        o3_.AddScaled(n, body.Ground.HeightOf(c.X, c.Y, c.Z));
        _d.AddScaled(up, -_d.Dot(up));
        double level = _d.Length;
        double steep = n.Dot(up);
        if (steep > 0.3)
        {
            _d.AddScaled(up, (-_d.Dot(n)) / steep);
        }
        // Huyendo acelera más, así no queda atrás.
        body.AccelScale = (a.Speed > FleeSpeed) ? FleeAccel : 1.0;
        if (level > SnapAt(a.Speed))
        {
            // Muy atrás (un salto del cerebro): se para donde está el animal, a
            // su altura (`fauna_por_planeta.md` §8.5: corrido sin cambiar de
            // altura quedaba en el aire en las laderas), y sigue con su
            // rapidez. Antes la ponía en 0: huyendo, se atrasaba de nuevo,
            // volvía a saltar y nunca llegaba a correr («se teletransporta paso
            // a paso», 0.5.4).
            body.StandAt(a.Position);
            body.Velocity.SetFrom(v);
            return;
        }
        // Parado: lo que se corre el lomo al bajar la cabeza no es una orden
        // de caminar (comiendo daba media vuelta).
        double room = RestRoom * body.Genome.Size;
        a.Homing = a.Speed > RestSpeed || level > (a.Homing ? room * RestReached : room);
        if (!a.Homing)
        {
            v.SetZero();
            return;
        }
        v.AddScaled(_d, Pull);
    }

    /// <summary>El gesto del cuerpo: echado si duerme o murió; gacha si come quieto.</summary>
    public static BodyGesture GestureOf(bool dead, double sleep, double speed, double headDown)
    {
        if (dead)
        {
            return BodyGesture.Die;
        }
        if (sleep > 0.5)
        {
            return BodyGesture.Sleep;
        }
        if (speed < 0.15 && headDown > EatFrom)
        {
            return BodyGesture.Eat;
        }
        return BodyGesture.Stand;
    }
}
