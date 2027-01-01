// Traducido de features/building/presentation/stable_helpers.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;


/// <summary>Una compañera que pasea por la base (`construccion.md` §9).</summary>
public partial class Walker
{
    public readonly global::Worldloom.Features.Creatures.Domain.Companion Companion;
    public readonly CreatureBody Body;
    public CreatureModel Model;
    private double[] ShownLate;
    private bool ShownLateSet;
    public double[] Shown
    {
        get
        {
            if (!ShownLateSet) { ShownLate = new double[Body.Frames.Length]; ShownLateSet = true; }
            return ShownLate;
        }
        set { ShownLate = value; ShownLateSet = true; }
    }
    public double Fade = 0.0;
    public double StepAcc = 0.0;
    public double GroundAcc = 0.0;
    public double Think = 0.0;
    public double Rest = 0.0;
    public bool Leaving = false;
    public long Beat = 0;
    public Vector3 Goal;
    /// <summary>
    /// Va a su punto de trabajo; [worked]: acaba de trabajar (la próxima
    /// vez pasea). [goalT]: segundos yendo a la meta (a los 25 la deja).
    /// </summary>
    public bool Working = false;
    /// <summary>
    /// Va a su punto de trabajo; [worked]: acaba de trabajar (la próxima
    /// vez pasea). [goalT]: segundos yendo a la meta (a los 25 la deja).
    /// </summary>
    public bool Worked = false;
    public double GoalT = 0.0;

    public Walker(global::Worldloom.Features.Creatures.Domain.Companion companion, CreatureBody body)
    {
        this.Companion = companion;
        this.Body = body;
    }
}

/// <summary>
/// Las compañeras del establo que pasean (hasta [StableHelp.maxWalking]),
/// con el cuerpo procedural de la fase 5: caminan a otro punto cerca del
/// establo, se quedan comiendo o sentadas un rato y siguen. Solo cerca de
/// la cámara; entran y salen con fundido (nada aparece de golpe).
/// </summary>
public partial class StableWalkers
{
    public const double ShowReach = 45.0;
    public const double FadeTime = 0.6;
    public const double Hz = 30.0;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly FlightCreatureWorld World;
    public readonly DartMap<string, Walker> _live = new DartMap<string, Walker>();
    /// <summary>El punto de trabajo de cada una (lo engancha la granja).</summary>
    public System.Func<Companion, Vector3> WorkPoint;
    /// <summary>Llegó a su punto de trabajo (`granja.md` §9.3): ahí pasa el trabajo.</summary>
    public System.Action<Companion, Vector3> OnWork;

    public StableWalkers(global::Worldloom.Motor.Scene scene, FlightCreatureWorld world)
    {
        this.Scene = scene;
        this.World = world;
    }

    public long Count
    {
        get => _live.Length;
    }

    /// <summary>Las que se ven ahora y dónde están (para asignarles tarea con E).</summary>
    public IEnumerable<(Vector3 At, Companion C)> Shown
    {
        get
        {
            foreach (var w in _live.Values)
            {
                if ((!w.Leaving) && w.Fade > 0.5)
                {
                    yield return (At: w.Body.Center.Clone(), C: w.Companion);
                }
            }
        }
    }

    /// <summary>[stable]: dónde está el establo (null: no hay o está lejos).</summary>
    public void Update(double dt, DartList<Companion> companions, Vector3 stable, Vector3 camera)
    {
        var want = new DartMap<string, Companion>();
        if ((stable is not null) && stable.DistanceTo(camera) < ShowReach)
        {
            foreach (var c in companions)
            {
                if (want.Length >= StableHelp.MaxWalking)
                {
                    break;
                }
                var plan = c.Species.Plan;
                // Las aves y las que nadan no pasean por tierra.
                if ((plan == BodyPlan.Bird) || (plan == BodyPlan.Fish) || (plan == BodyPlan.Manta) || (plan == BodyPlan.Serpent))
                {
                    continue;
                }
                // Con el tamaño: si una cría crece, se rearma con fundido.
                want[$"{c.Species.Number}:{c.Genome.Seed}:{D.S(c.Genome.Growth)}"] = c;
            }
        }
        foreach (var e in want.Entries)
        {
            if (_live.ContainsKey(((string)(object)e.Key)))
            {
                continue;
            }
            _live[((string)(object)e.Key)] = _spawn(((Companion)(object)e.Value), stable, D.Hash(((string)(object)e.Key)));
        }
        foreach (var e in _live.Entries)
        {
            ((Walker)(object)e.Value).Leaving = !want.ContainsKey(((string)(object)e.Key));
        }
        DartList<string> gone = new DartList<string>();
        foreach (var e in _live.Entries)
        {
            var w = ((Walker)(object)e.Value);
            _tick(w, dt, stable, camera);
            if (w.Leaving && w.Fade <= 0L)
            {
                gone.Add(((string)(object)e.Key));
            }
        }
        foreach (var k in gone)
        {
            if (_live.Remove(k) is { } t2_ && t2_.Model is { } t1_) t1_.Dispose();
        }
    }

    public Walker _spawn(Companion c, Vector3 stable, long salt)
    {
        var r = new DartRandom(salt);
        var up = stable.Normalized();
        var at = World.GroundPoint(stable + (_tangent(up, r.NextDouble() * 6.3) * (1.2 + r.NextDouble() * 2L)));
        var g = World.LocalGround(at);
        var body = new CreatureBody(c.Genome, position: g.Point, heading: _tangent(up, r.NextDouble() * 6.3), ground: g, reduced: true);
        var w = new Walker(c, body);
        w.Think = r.NextDouble();
        long glow = c.Genome.Palette.Glow ?? c.Genome.Palette.Marks;
        // Del genoma (`fauna_por_planeta.md` §6: especies por planeta).
        CreatureMeshData.OfAsync(c.Genome, true).Then((CreatureMeshData data) =>
        {
            if (w.Leaving && w.Fade <= 0L)
            {
                return;
            }
            var m = new CreatureModel(data, glowColor: Worldloom.Features.Creatures.Data.CreatureMesh.GrownGlow(c.Genome, Vector3.Create((double)((D.Shr(glow, 16)) & 255) / 255, (double)((D.Shr(glow, 8)) & 255) / 255, (double)(glow & 255) / 255)));
            w.Model = m;
            Scene.Add(m.Root);
        });
        return w;
    }

    public void _tick(Walker w, double dt, Vector3 stable, Vector3 camera)
    {
        double target = (w.Leaving || (w.Model is null)) ? 0.0 : 1.0;
        w.Fade = D.Clamp((double)(w.Fade + (((target > w.Fade) ? dt : -dt) / FadeTime)), 0.0, 1.0);
        var center = w.Body.Center;
        // Suelo a 10 Hz.
        w.GroundAcc += dt;
        if (w.GroundAcc >= 0.1)
        {
            w.GroundAcc = 0.0;
            var g = World.LocalGround(center);
            w.Body.Ground.Point.SetFrom(g.Point);
            w.Body.Ground.Normal.SetFrom(g.Normal);
            w.Body.Ground.WaterHeight = g.WaterHeight;
        }
        // Cerebro a 2 Hz: ir a un punto cerca del establo y quedarse un rato.
        w.Think -= dt;
        if (w.Think <= 0L && (stable is not null))
        {
            w.Think = 0.5;
            long seed = PlantsLib.MixRoll(w.Companion.Genome.Seed, (++w.Beat));
            if (w.Rest > 0L)
            {
                w.Rest -= 0.5;
                w.Body.DesiredVelocity.SetZero();
            }
            else
            {
                var goal = w.Goal;
                if (goal is not null)
                {
                    w.GoalT += 0.5;
                }
                if ((goal is null) || goal.DistanceTo(center) < 0.4 || w.GoalT > 25L)
                {
                    if (goal is not null)
                    {
                        if (w.Working && goal.DistanceTo(center) < 0.6)
                        {
                            if (OnWork is { } t3_) t3_(w.Companion, goal);
                        }
                        // Trabajando se queda 4–8 s, con la cabeza gacha (§9.1).
                        w.Rest = (w.Working ? 4.0 : 3.0) + (D.Mod(seed, 5));
                        w.Body.Gesture = (w.Working || D.IsEven(seed)) ? BodyGesture.Eat : BodyGesture.Sit;
                        w.Goal = null;
                        w.Worked = w.Working;
                        w.Working = false;
                    }
                    else
                    {
                        Vector3 work = w.Worked ? (Vector3)(null) : (Vector3)((WorkPoint is { } t4_ ? t4_(w.Companion) : default(Vector3)));
                        w.Worked = false;
                        w.GoalT = 0.0;
                        if (work is not null)
                        {
                            w.Goal = World.GroundPoint(work);
                            w.Working = true;
                        }
                        else
                        {
                            var up = stable.Normalized();
                            w.Goal = World.GroundPoint(stable + (_tangent(up, (double)(D.Mod(seed, 628)) / 100) * (0.8 + ((double)(D.Mod((D.DivInt(seed, 7)), 100)) / 100) * (StableHelp.Roam - 1L))));
                        }
                        w.Body.Gesture = BodyGesture.Stand;
                    }
                }
                var g = w.Goal;
                if (g is not null)
                {
                    var to = g - center;
                    double speed = 0.25 + 0.35 * w.Companion.Genome.Size;
                    if (to.Length2 > 1e-6)
                    {
                        w.Body.DesiredVelocity.SetFrom(to.Normalized() * speed);
                    }
                    w.Body.LookTarget = g;
                }
                else
                {
                    w.Body.DesiredVelocity.SetZero();
                }
            }
        }
        // Cuerpo a paso fijo (30 Hz), solo mientras se ve.
        double alpha = 1.0;
        if (w.Fade > 0L)
        {
            const double step = 0.03333333333333333;
            w.StepAcc += dt;
            long steps = 0;
            while (w.StepAcc >= step && steps < 3)
            {
                w.Body.Step(step);
                w.StepAcc -= step;
                steps++;
            }
            if (w.StepAcc > step)
            {
                w.StepAcc = 0.0;
            }
            alpha = w.StepAcc / step;
        }
        var m = w.Model;
        if (m is not null)
        {
            m.Root.Visible = w.Fade > 0L;
            if (w.Fade > 0L)
            {
                m.CastShadow = center.DistanceTo(camera) < 25L;
                w.Body.InterpolatedFrames(alpha, w.Shown);
                double ease = w.Fade * w.Fade * (3L - 2L * w.Fade);
                m.Pose(w.Shown, ease, center);
            }
        }
    }

    public static Vector3 _tangent(Vector3 up, double angle)
    {
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var t1 = up.Cross(@ref);
        t1.Normalize();
        var t2 = up.Cross(t1);
        t2.Normalize();
        return (t1 * System.Math.Cos(angle)) + (t2 * System.Math.Sin(angle));
    }

    public void Dispose()
    {
        foreach (var w in _live.Values)
        {
            if (w.Model is { } t5_) t5_.Dispose();
        }
        _live.Clear();
    }
}
