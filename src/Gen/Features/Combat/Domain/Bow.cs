// Traducido de features/combat/domain/bow.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Tensar y soltar el arco (`combate.md` §5). Dart puro, a paso fijo.</summary>
public partial class BowDraw
{
    public const double FullTime = 0.8;
    public const double MinShot = 0.2;
    /// <summary>Cuánto baja la tensión por segundo, agotado (§4.1).</summary>
    public const double TiredSag = 1.2;
    /// <summary>Lo más que se tuerce la flecha agotado (rad, §4.1).</summary>
    public const double TiredSpread = 0.04;
    /// <summary>Tensión 0–1.</summary>
    public double Draw = 0.0;
    public bool Drawing = false;
    public bool _was = false;
    /// <summary>El arco en la mano (`BowForm`): cuánto tarda, cuánto deja moverse y cuánto cuesta soltar.</summary>
    public string Form;

    /// <summary>
    /// Avanza [dt]. [attack]: clic izquierdo mantenido; [cancel]: clic
    /// derecho. [quick]: Ojo de halcón (tensa 30 % más rápido). Devuelve la
    /// tensión del tiro si en este paso se soltó con ≥ [minShot] (gasta una
    /// flecha); null si no.
    /// </summary>
    public double? Step(double dt, bool attack, bool cancel = false, bool hasArrows = true, bool quick = false, PlayerStamina stamina = null)
    {
        bool pressed = attack && (!_was);
        bool released = (!attack) && _was;
        _was = attack;
        if (cancel && Drawing)
        {
            Drawing = false;
            Draw = 0.0;
            return null;
        }
        // Sin estamina no se empieza a tensar (§4.1).
        if (pressed && hasArrows && ((stamina is { } t1_ ? ((bool?)t1_.CanAct) : default(bool?)) ?? true))
        {
            Drawing = true;
            Draw = 0.0;
        }
        if (Drawing && attack)
        {
            // Tensar gasta mientras; agotado, la tensión baja sola.
            if (stamina is { } t2_) t2_.Drain(PlayerStamina.BowHold, dt);
            if ((stamina is not null) && stamina.Exhausted)
            {
                Draw = System.Math.Max(0.0, Draw - TiredSag * dt);
            }
            else
            {
                double full = BowForm.FullTime(Form) * (quick ? 0.7 : 1.0);
                Draw = System.Math.Min(1.0, Draw + (dt / full));
            }
        }
        if (released && Drawing)
        {
            Drawing = false;
            double d = Draw;
            Draw = 0.0;
            if (d >= MinShot)
            {
                if (stamina is { } t3_) t3_.Spend(PlayerStamina.BowRelease * BowForm.Release(Form));
                return d;
            }
        }
        return null;
    }

    /// <summary>Cuánto camina tensando (55 %; el corto, 85 %).</summary>
    public double MoveFactor
    {
        get => Drawing ? BowForm.Move(Form) : 1.0;
    }
}

/// <summary>
/// Dónde cae una flecha (`combate.md` §18.30): qué le pasa depende de
/// lo que toca.
/// </summary>
public sealed partial class ArrowSurface : DartEnum
{
    /// <summary>Árboles, troncos y construcciones: se clava y se puede recoger.</summary>
    public static readonly ArrowSurface Wood = new("wood", 0);
    /// <summary>Piedra o roca: se rompe en astillas y desaparece.</summary>
    public static readonly ArrowSurface Stone = new("stone", 1);
    /// <summary>Tierra, arena o pasto: cae y queda tirada (se recoge).</summary>
    public static readonly ArrowSurface Soil = new("soil", 2);
    /// <summary>Agua: se hunde.</summary>
    public static readonly ArrowSurface Water = new("water", 3);

    public static readonly DartList<ArrowSurface> Values = DartList<ArrowSurface>.Unmodifiable(new ArrowSurface[] { Wood, Stone, Soil, Water });

    private ArrowSurface(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una flecha en vuelo.</summary>
public partial class Arrow
{
    public readonly long Id;
    /// <summary>Quién la disparó ('' para la PC local).</summary>
    public readonly string Owner;
    /// <summary>
    /// La posición de la punta y la velocidad (al clavarse queda la
    /// dirección con la que entró).
    /// </summary>
    public readonly Vector3 Position;
    /// <summary>
    /// La posición de la punta y la velocidad (al clavarse queda la
    /// dirección con la que entró).
    /// </summary>
    public readonly Vector3 Velocity;
    public readonly double Draw;
    public readonly double Gravity;
    public double Age = 0.0;
    /// <summary>El daño de su arco (`BowTier.damage`; 1 sin tier).</summary>
    public double Power = 1.0;
    /// <summary>
    /// Clavada en madera del mundo (se recoge, `combate.md` §18.30) o en
    /// una criatura ([stuckTo], 3 s, §17.3).
    /// </summary>
    public bool Stuck = false;
    /// <summary>Pasó por fuego y lleva la punta encendida (`fuego.md` §1).</summary>
    public bool Burning = false;
    /// <summary>La criatura donde quedó clavada (null: la madera o en vuelo).</summary>
    public string StuckTo;
    /// <summary>Dónde, respecto del centro de esa criatura (lo sigue).</summary>
    public readonly Vector3 StuckOffset = new Vector3(default(Vector3.CtorZero));
    public double StuckAge = 0.0;
    /// <summary>De cuáles es (`combate_v3.md` §4).</summary>
    public ArrowKind Kind = ArrowKind.Normal;
    /// <summary>Le queda atravesar a una criatura (arco largo a tope).</summary>
    public bool Pierce = false;
    /// <summary>La que ya atravesó: no la vuelve a tocar.</summary>
    public string Through;
    public bool Done = false;

    public Arrow(long id, string owner, Vector3 position, Vector3 velocity, double draw, double gravity)
    {
        this.Id = id;
        this.Owner = owner;
        this.Position = position;
        this.Velocity = velocity;
        this.Draw = draw;
        this.Gravity = gravity;
    }

    /// <summary>Clavada en madera: se puede recoger.</summary>
    public bool Lodged
    {
        get => Stuck && (StuckTo is null);
    }

    /// <summary>Cuánto dura clavada.</summary>
    public double StuckLife
    {
        get => (StuckTo is null) ? ArrowFlight.WoodStuckLife : ArrowFlight.CreatureStuckLife;
    }

    /// <summary>
    /// Cuánto se ve (1 entera, 0 desaparecida): se encoge en los últimos
    /// 0,4 s de clavada.
    /// </summary>
    public double Shown
    {
        get => (!Stuck) ? 1.0 : D.Clamp((double)(1L - ((StuckAge - (StuckLife - 0.4)) / 0.4)), 0.0, 1.0);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l4_ =>
        {
            l4_["i"] = Id;
            l4_["o"] = Owner;
            l4_["p"] = DartList<double>.Of(new double[] { Position.X, Position.Y, Position.Z });
            l4_["v"] = DartList<double>.Of(new double[] { Velocity.X, Velocity.Y, Velocity.Z });
            l4_["d"] = Draw;
            l4_["g"] = Gravity;
            l4_["a"] = Age;
            if (Power != 1)
            {
                l4_["k"] = Power;
            }
            if (Stuck)
            {
                l4_["s"] = StuckAge;
            }
            if (Burning)
            {
                l4_["f"] = true;
            }
            if (Kind != ArrowKind.Normal)
            {
                l4_["t"] = Kind.Id;
            }
            if (Pierce)
            {
                l4_["x"] = true;
            }
        });
    }

    /// <summary>La flecha de [toJson] (las clavadas en criaturas no se guardan).</summary>
    public static Arrow FromJson(DartMap<string, object> j)
    {
        Vector3 v(object o)
        {
            var l = (D.AsList<object>(o)).Cast<double>();
            return Vector3.Create(l[0], l[1], l[2]);
        }
        var a = new Arrow(D.Whole(j["i"]), (string)j["o"], v(j["p"]), v(j["v"]), (D.Num(j["d"])), (D.Num(j["g"])));
        a.Age = ((D.NumOrNull(j["a"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0;
        a.Power = ((D.NumOrNull(j["k"])) is { } t6_ ? t6_ : default(double?)) ?? 1.0;
        a.Burning = D.Eq(j["f"], true);
        a.Kind = ArrowKind.Of(j["t"] as string);
        a.Pierce = D.Eq(j["x"], true);
        double? s = D.NumOrNull(j["s"]);
        if (s is not null)
        {
            a.Stuck = true;
            a.StuckAge = s.Value;
        }
        return a;
    }
}

/// <summary>El agua de celdas en el tramo de un paso de la flecha (§18.30).</summary>
public static partial class ArrowWater
{
    /// <summary>
    /// Puntos que se miran en cada tramo (a 50 u/s y 60 pasos por segundo,
    /// cada 0,14 u: no se salta una capa de agua).
    /// </summary>
    public const long Samples = 6;

    /// <summary>
    /// La fracción del tramo [from]–[to] donde entra en el agua (null: no
    /// entra, o ya estaba adentro al empezar).
    /// </summary>
    public static double? FirstWet(Vector3 from, Vector3 to, System.Func<Vector3, bool> wet)
    {
        if (wet(from))
        {
            return null;
        }
        var p = new Vector3(default(Vector3.CtorZero));
        for (long i = 1; i <= Samples; i++)
        {
            double k = (double)i / Samples;
            p.SetFrom(from);
            p.Scale(1L - k);
            p.AddScaled(to, k);
            if (wet(p))
            {
                return k;
            }
        }
        return null;
    }
}

/// <summary>
/// Las flechas en vuelo con su física (§5, §18.30): salida 8 + 42 ×
/// tensión² (tope 50), gravedad 7 u/s² hacia el centro del planeta y 16 s
/// de vida (tirada hacia arriba sube, se frena y vuelve a caer); tocan una
/// criatura si su recorrido del paso pasa a menos de su radio.
/// </summary>
public partial class ArrowFlight
{
    public const double Gravity = 7.0;
    public const double Life = 16.0;
    public const long MaxArrows = 48;
    /// <summary>Clavada en una criatura (§17.3).</summary>
    public const double CreatureStuckLife = 3.0;
    /// <summary>Clavada en madera: se queda hasta que la recojas (10 min).</summary>
    public const double WoodStuckLife = 600.0;
    /// <summary>Cuánto entra la punta en la madera (u).</summary>
    public const double WoodBite = 0.04;
    public readonly DartList<Arrow> Arrows = new DartList<Arrow>();
    public long _next = 0;
    public readonly Vector3 _prev = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _seg = new Vector3(default(Vector3.CtorZero));

    /// <summary>
    /// Las clavadas en criaturas siguen su cuerpo: [centerOf] da su centro
    /// ahora (null si ya no está: se va).
    /// </summary>
    public void Follow(System.Func<string, Vector3> centerOf)
    {
        foreach (var a in Arrows)
        {
            var k = a.StuckTo;
            if (k is null)
            {
                continue;
            }
            var c = centerOf(k);
            if (c is null)
            {
                a.Done = true;
                continue;
            }
            var o7_ = a.Position;
            o7_.SetFrom(c);
            o7_.Add(a.StuckOffset);
        }
        Arrows.RemoveWhere((Arrow a) => a.Done);
    }

    /// <summary>Recoge las clavadas en madera a ≤ [r] de [p]: cuántas.</summary>
    public long PickNear(Vector3 p, double r)
    {
        return PickedNear(p, r).Length;
    }

    /// <summary>
    /// Como [pickNear], pero dice cuáles (dueño e id), para mandarlo por el
    /// coop (§18.30).
    /// </summary>
    public DartList<(string, long)> PickedNear(Vector3 p, double r, System.Action<Arrow> each = null)
    {
        DartList<(string, long)> @out = new DartList<(string, long)>();
        foreach (var a in Arrows)
        {
            if (a.Lodged && (!a.Done) && a.Position.DistanceTo(p) <= r)
            {
                a.Done = true;
                @out.Add((a.Owner, a.Id));
                each?.Invoke(a);
            }
        }
        if (@out.IsNotEmpty)
        {
            Arrows.RemoveWhere((Arrow a) => a.Done);
        }
        return @out;
    }

    /// <summary>La flecha [id] de [owner] (null si ya no está).</summary>
    public Arrow Find(string owner, long id)
    {
        foreach (var a in Arrows)
        {
            if ((a.Id == id) && (a.Owner == owner))
            {
                return a;
            }
        }
        return null;
    }

    /// <summary>
    /// Pone la flecha de otro jugador (`coop.md`, §18.30): la de su disparo,
    /// que aquí se simula con la misma física, o la que quedó clavada. Si
    /// ya estaba, la reemplaza.
    /// </summary>
    public void Adopt(Arrow a)
    {
        Arrows.RemoveWhere((Arrow b) => (b.Id == a.Id) && (b.Owner == a.Owner));
        if (Arrows.Length >= MaxArrows)
        {
            Arrows.RemoveAt(0L);
        }
        Arrows.Add(a);
    }

    /// <summary>Saca las flechas [ids] (dueño e id): las recogió alguien.</summary>
    public long RemoveAll(IEnumerable<(string, long)> ids)
    {
        var set = ids.ToSet();
        long before = Arrows.Length;
        Arrows.RemoveWhere((Arrow a) => set.Contains((a.Owner, a.Id)));
        return before - Arrows.Length;
    }

    /// <summary>Las clavadas en madera, para guardarlas (`coop.md`).</summary>
    public DartList<DartMap<string, object>> ToJson()
    {
        return D.Build(new DartList<DartMap<string, object>>(), l8_ =>
        {
            foreach (var a in Arrows)
            {
                if (a.Lodged && (!a.Done))
                {
                    l8_.Add(a.ToJson());
                }
            }
        });
    }

    /// <summary>Vuelve a poner las clavadas en madera de [toJson].</summary>
    public void LoadJson(DartList<object> list)
    {
        Arrows.RemoveWhere((Arrow a) => a.Lodged);
        foreach (var j in list.Cast<DartMap<string, object>>())
        {
            var a = Arrow.FromJson(j);
            Arrows.Add(a);
            _next = System.Math.Max(_next, a.Id + 1);
        }
    }

    /// <summary>
    /// Salida de una flecha (§5): 8 + 42 × tensión² (0,2 → 9,7; 0,6 → 23;
    /// 1 → 50 u/s). Cuadrática: floja cae a pocos metros; el último tramo
    /// de la tensión es el que la hace llegar lejos y recta.
    /// </summary>
    public static double SpeedFor(double draw)
    {
        double d = D.Clamp((double)draw, 0.0, 1.0);
        return 8L + 42L * d * d;
    }

    /// <summary>
    /// A qué apunta la flecha (§5.0): lo que cruza la mira desde el ojo, a
    /// [reach] de [eye] por [look] (un blanco, el suelo o, si nada, el
    /// alcance máximo). La flecha sale de la mano y va a ese punto: así se
    /// corrige el paralaje entre la mano y el ojo. Nunca se aplana: el
    /// parche de 7b201f2 la sacaba horizontal cuando la mira tocaba suelo
    /// cerca, y mirando abajo la flecha salía recta (dueño, v0.5.2). Que la
    /// mira de 3.ª persona no toque el suelo a 2 u lo arregla la cámara al
    /// tensar (`FollowCamera.aimLift`), no el tiro.
    /// </summary>
    public static Vector3 AimPoint(Vector3 eye, Vector3 look, double reach)
    {
        return eye + (look * reach);
    }

    /// <summary>
    /// Hacia dónde sale una flecha de [from] que apunta a [target] (§5.0):
    /// a tope se levanta lo justo para que la caída la deje en la mira
    /// (larga y recta); floja sale derecho a la mira y cae antes. La
    /// compensación va con tensión² (0,2 → 4 %, 0,6 → 36 %, 1 → toda).
    /// [gravityScale] como en [shoot].
    /// </summary>
    public static Vector3 AimFor(Vector3 from, Vector3 target, double draw, double gravityScale = 1.0, (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)? bow = default)
    {
        var up = from.Normalized();
        var to = target - from;
        double y = to.Dot(up);
        var flat = to - (up * y);
        double x = flat.Length;
        if (x < 1e-3)
        {
            return to.Normalized();
        }
        double v = (bow is null) ? SpeedFor(draw) : BowTiers.Speed(bow.Value, draw);
        double g = Gravity * gravityScale;
        double direct = System.Math.Atan2(y, x);
        // El arco bajo que pasa por el blanco; si no alcanza, el de más
        // alcance (45°).
        double v2 = v * v;
        double disc = v2 * v2 - g * (g * x * x + 2L * y * v2);
        double ballistic = (disc < 0L) ? System.Math.PI / 4L : System.Math.Atan((v2 - System.Math.Sqrt(disc)) / (g * x));
        double k = D.Clamp((double)draw, 0.0, 1.0);
        double angle = direct + (ballistic - direct) * k * k;
        return ((flat / x) * System.Math.Cos(angle)) + (up * System.Math.Sin(angle));
    }

    /// <summary>Daño de una flecha (§5): 3 + 11 × tensión, tope 14.</summary>
    public static double DamageFor(double draw)
    {
        return System.Math.Min(14.0, 3L + 11L * draw);
    }

    /// <summary>Radio con el que una flecha toca a una criatura de [size].</summary>
    public static double TargetRadius(double size)
    {
        return 0.4 + 0.5 * size;
    }

    /// <summary>
    /// Dispara desde [from] hacia [dir] (normalizado). [gravityScale]: 0,5
    /// con el Ojo de halcón. Con [maxArrows] en vuelo, se va la más vieja.
    /// </summary>
    public Arrow Shoot(Vector3 from, Vector3 dir, double draw, string owner = "", double gravityScale = 1.0, (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)? bow = default, ArrowKind kind = null)
    {
        if (Arrows.Length >= MaxArrows)
        {
            Arrows.RemoveAt(0L);
        }
        var a = new Arrow(_next++, owner, from.Clone(), dir.Normalized() * ((bow is null) ? SpeedFor(draw) : BowTiers.Speed(bow.Value, draw)), draw, Gravity * gravityScale);
        a.Power = (bow is { } t9_ ? t9_.Damage : default(double?)) ?? 1.0;
        a.Kind = kind ?? ArrowKind.Normal;
        a.Burning = a.Kind.Fire;
        a.Pierce = bow is { } b9_ && BowForm.Pierces(b9_.Id, draw);
        Arrows.Add(a);
        return a;
    }

    /// <summary>
    /// Avanza [dt]. [ground]: radio del suelo bajo una dirección (desde el
    /// centro del planeta); [groundKind]: de qué es ese suelo (tierra si no
    /// se dice). [solid]: lo sólido del mundo que cruza el tramo de un paso
    /// (árboles, piedras, construcciones). [fires]: lo que las prende al
    /// pasar. Devuelve lo que tocaron en este paso (§18.30):
    ///
    /// - criatura: se clava en ella y la sigue 3 s;
    /// - madera: se clava y queda hasta que la recojas ([pickNear]);
    /// - piedra: se rompe (termina);
    /// - tierra: cae (termina; quien llama la deja tirada en el mundo);
    /// - agua: se hunde (termina).
    /// </summary>
    public DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)> Step(double dt, System.Func<Vector3, double> ground, System.Func<Vector3, ArrowSurface> groundKind = null, System.Func<Vector3, Vector3, (ArrowSurface Surface, double T)?> solid = null, DartList<(Vector3 Center, string Key, double Radius)> targets = null, IEnumerable<(Vector3 Center, double Radius)> fires = null)
    {
        targets ??= new DartList<(Vector3 Center, string Key, double Radius)>();
        fires ??= new DartList<(Vector3 Center, double Radius)>();
        DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)> hits = new DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)>();
        foreach (var a in Arrows)
        {
            if (a.Done)
            {
                continue;
            }
            if (a.Stuck)
            {
                a.StuckAge += dt;
                if (a.StuckAge >= a.StuckLife)
                {
                    a.Done = true;
                }
                continue;
            }
            a.Age += dt;
            if (a.Age >= Life)
            {
                a.Done = true;
                continue;
            }
            _prev.SetFrom(a.Position);
            var up = a.Position.Normalized();
            a.Velocity.AddScaled(up, (-a.Gravity) * dt);
            a.Position.AddScaled(a.Velocity, dt);
            var o10_ = _seg;
            o10_.SetFrom(a.Position);
            o10_.Sub(_prev);
            double len2 = _seg.Length2;
            double along(Vector3 c)
            {
                return (len2 < 1e-12) ? 0.0 : D.Clamp((double)((c - _prev).Dot(_seg) / len2), 0.0, 1.0);
            }
            // El fuego la prende al pasar (`fuego.md` §1).
            if (!a.Burning)
            {
                foreach ((Vector3 Center, double Radius) f in fires)
                {
                    if ((_prev + (_seg * along(f.Center))).DistanceTo(f.Center) <= f.Radius)
                    {
                        a.Burning = true;
                        break;
                    }
                }
            }
            // Criaturas: el segmento del paso contra su esfera.
            string hitKey = default;
            double best = DartDouble.Infinity;
            foreach ((Vector3 Center, string Key, double Radius) t in targets)
            {
                if (t.Key == a.Through)
                {
                    continue;
                }
                double k = along(t.Center);
                var closest = _prev + (_seg * k);
                if (closest.DistanceTo(t.Center) <= t.Radius && k < best)
                {
                    best = k;
                    hitKey = t.Key;
                }
            }
            // Lo sólido del mundo, si está antes que la criatura.
            (ArrowSurface Surface, double T)? wall = (solid is { } t11_ ? t11_(_prev, a.Position) : default((ArrowSurface Surface, double T)?));
            if ((wall is not null) && wall.Value.T < best)
            {
                var dir2 = _seg.Normalized();
                var at = _prev + (_seg * wall.Value.T);
                if (wall.Value.Surface == ArrowSurface.Wood)
                {
                    at.AddScaled(dir2, WoodBite);
                    a.Stuck = true;
                    a.Position.SetFrom(at);
                }
                else
                {
                    a.Done = true;
                    a.Position.SetFrom(at);
                }
                hits.Add((Arrow: a, At: at, Burning: a.Burning, Key: (string)(null), Surface: wall.Value.Surface));
                continue;
            }
            if (hitKey is not null)
            {
                // Se clava en la criatura y la sigue (§17.3). La esfera de
                // acierto es más grande que el cuerpo: la punta entra hasta el
                // 45 % del radio (sin pasar del punto más cercano al centro) para
                // no quedar flotando (§18.17).
                (Vector3 Center, string Key, double Radius) t = targets.FirstWhere(((Vector3 Center, string Key, double Radius) t2) => t2.Key == hitKey);
                var center = t.Center;
                var dir2 = _seg.Normalized();
                var entry = _prev + (_seg * best);
                double inward = System.Math.Max(0.0, (center - entry).Dot(dir2));
                var at = entry + (dir2 * System.Math.Min(inward, t.Radius * 0.45));
                if (a.Pierce)
                {
                    // La atraviesa y sigue, más lenta (`combate_v3.md` §3).
                    a.Pierce = false;
                    a.Through = hitKey;
                    a.Velocity.Scale(BowForm.PierceSpeed);
                    hits.Add((Arrow: a, At: at, Burning: a.Burning, Key: hitKey, Surface: (ArrowSurface)(null)));
                    continue;
                }
                a.Stuck = true;
                a.StuckTo = hitKey;
                a.Position.SetFrom(at);
                var o12_ = a.StuckOffset;
                o12_.SetFrom(at);
                o12_.Sub(center);
                hits.Add((Arrow: a, At: at, Burning: a.Burning, Key: hitKey, Surface: (ArrowSurface)(null)));
                continue;
            }
            // El suelo: según de qué es.
            var dir = a.Position.Normalized();
            double g = ground(dir);
            if (a.Position.Length <= g)
            {
                // Donde cruzó el suelo dentro del paso, no al final: a 50 u/s un
                // paso es 0,8 u y la flecha quedaba pasada de la mira (§5.0).
                double before = _prev.Length - ground(_prev.Normalized());
                double after = a.Position.Length - g;
                if (before > 0L && before - after > 1e-9)
                {
                    var cross = _prev + (_seg * (before / (before - after)));
                    dir = cross.Normalized();
                    g = ground(dir);
                }
                a.Position.SetFrom(dir * g);
                var kind = (groundKind is { } t13_ ? t13_(dir) : default(ArrowSurface)) ?? ArrowSurface.Soil;
                // El suelo no es madera: si dicen madera, cae como en tierra.
                if (kind == ArrowSurface.Wood)
                {
                    kind = ArrowSurface.Soil;
                }
                a.Done = true;
                hits.Add((Arrow: a, At: a.Position.Clone(), Burning: a.Burning, Key: (string)(null), Surface: kind));
            }
        }
        Arrows.RemoveWhere((Arrow a) => a.Done);
        return hits;
    }
}

/// <summary>
/// Cómo se dibuja una flecha (`combate.md` §18.17; dueño, 2026-12-15:
/// «a veces queda clavada pero girada»): la punta (+Z de la malla) hacia
/// [dir] (la velocidad, o la del impacto si está clavada) y el +Y de la
/// malla hacia el arriba del planeta en [at], siempre igual. Sin giro
/// propio ni al azar: dos flechas que entran igual quedan iguales. Antes
/// `Quaternion.fromTwoVectors` dejaba un giro que cambiaba según la
/// dirección y las plumas se veían volteadas.
/// </summary>
public static partial class ArrowPose
{

    public static Quaternion Rotation(Vector3 dir, Vector3 at)
    {
        var z = dir.Normalized();
        var up = at.Normalized();
        var y = up - (z * up.Dot(z));
        if (y.Length2 < 1e-6)
        {
            // Vertical: cualquier lado fijo del planeta.
            Vector3 side = (up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Length2 > 1e-6) ? Vector3.Create(0.0, 0.0, 1.0) : Vector3.Create(1.0, 0.0, 0.0);
            y = side - (z * side.Dot(z));
        }
        y.Normalize();
        var x = y.Cross(z);
        x.Normalize();
        var m = Matrix3.Columns(x, y, z);
        return Quaternion.FromRotation(m);
    }
}
