// Traducido de features/wildlife/presentation/fauna_bodies.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// Cuerpos de la fauna cercana (`fauna_por_planeta.md` §6, F3a): el mismo
/// generador y la misma animación procedural que las criaturas del
/// Códice. El `AnimalAgent` sigue siendo el cerebro (a dónde va, si come,
/// duerme o huye); el `CreatureBody` lo sigue con peso, a paso fijo.
///
/// Presupuesto (§6, «Rendimiento»): a lo más [maxBodies] cuerpos, los más
/// cercanos dentro de [reach] u; 1 llamada de dibujo cada uno, sombra solo
/// a menos de [shadowReach] u. Los demás siguen con el dibujo simple, y el
/// cambio entre uno y otro es un fundido (nada aparece de golpe).
/// </summary>
public partial class FaunaBodies
{
    /// <summary>Cuántos cuerpos y hasta dónde (u).</summary>
    public const long MaxBodies = 20;
    /// <summary>`--sin-cuerpos`: todos con el dibujo simple (la medición A/B).</summary>
    public static bool Off = false;
    public const double Reach = 30.0;
    public const double LeaveReach = 34.0;
    /// <summary>Sombra solo de cerca (y a lo más [maxShadows]).</summary>
    public const double ShadowReach = 12.0;
    /// <summary>La cámara está bajo roca: las sombras de los de afuera no se ven.</summary>
    public bool Roofed;
    /// <summary>Sombra solo de cerca (y a lo más [maxShadows]).</summary>
    public const long MaxShadows = 6;
    /// <summary>Fundido de entrada y salida (s).</summary>
    public const double FadeTime = 0.5;
    /// <summary>Desde esta rapidez (u/s) se posa en cada cuadro, interpolado.</summary>
    public const double MovingSpeed = 0.8;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly FlightCreatureWorld _world;
    /// <summary>Malla por especie (una por animal; F3b la varía por semilla).</summary>
    public readonly DartMap<(AnimalKind, bool), Task<CreatureMeshData>> _meshes = new DartMap<(AnimalKind, bool), Task<CreatureMeshData>>();
    public readonly DartMap<long, Body> _bodies = new DartMap<long, Body>();
    public readonly AirProbe _air = (AirProbe.Path is null) ? (AirProbe)(null) : (AirProbe)(new AirProbe());

    public FaunaBodies(global::Worldloom.Motor.Scene scene, FlightWorld world)
    {
        this.Scene = scene;
        this._world = new FlightCreatureWorld(world);
    }

    /// <summary>
    /// El fundido del cuerpo de [id] (0 si no tiene): el dibujo simple se
    /// dibuja con lo que falta.
    /// </summary>
    public double ShownOf(long id)
    {
        return (_bodies[id] is { } t1_ ? ((double?)t1_.Shown) : default(double?)) ?? 0.0;
    }

    /// <summary>Solo fotos: el centro del cuerpo de [id] (null sin cuerpo).</summary>
    public Vector3 CenterOf(long id)
    {
        return (_bodies[id] is { } t2_ ? t2_.BodyValue.Center.Clone() : default(Vector3));
    }

    /// <summary>
    /// La caja de golpe del cuerpo de [id] tal como se dibuja
    /// (`FaunaHitbox`), o null si no tiene cuerpo a la vista (entonces vale
    /// la del dibujo simple, `AnimalHitbox`).
    /// </summary>
    public DartList<(Vector3, double)> HitSpheres(long id)
    {
        var b = _bodies[id];
        if ((b is null) || b.Shown < 0.5 || (!b.Posed))
        {
            return null;
        }
        return FaunaHitbox.Of(b.BodyValue, b.Shown_);
    }

    /// <summary>Lo que se ve, para las pruebas y el contador.</summary>
    public long Count
    {
        get => _bodies.Length;
    }

    /// <summary>
    /// Un paso: crea, mueve y quita cuerpos según [animals] y la cámara.
    /// Los que [view] no ve no mueven sus huesos (sí su cuerpo y sus cajas
    /// de golpe).
    /// </summary>
    public void Update(double dt, IEnumerable<FaunaInput> animals, Vector3 eye, ViewCone view = null)
    {
        if (_air is { } t3_) t3_.Begin();
        // Los más cercanos con cuerpo posible.
        DartList<(double, FaunaInput)> near = new DartList<(double, FaunaInput)>();
        foreach (var a in animals)
        {
            if (a.Hidden || (FaunaSpecies.Of(a.Kind) is null))
            {
                continue;
            }
            double d = a.Position.DistanceTo(eye);
            double keep = _bodies.ContainsKey(a.Id) ? LeaveReach : Reach;
            if (d < keep)
            {
                near.Add((d, a));
            }
        }
        near.Sort(((double, FaunaInput) x, (double, FaunaInput) y) => D.Compare(x.Item1, y.Item1));
        var want = new DartSet<long>();
        for (long i = 0; i < near.Length && i < (Off ? 0L : MaxBodies); i++)
        {
            want.Add(near[i].Item2.Id);
        }
        long shadows = 0;
        foreach (var it4_ in near)
        {
            double d = it4_.Item1;
            var a = it4_.Item2;
            if (!want.Contains(a.Id))
            {
                continue;
            }
            var b = _bodies[a.Id];
            // El mismo número con otro animal (se fue uno y vino otro): cuerpo
            // nuevo.
            if ((b is not null) && (b.Kind != a.Kind))
            {
                _drop(a.Id);
                b = null;
            }
            b ??= _bodies[a.Id] = _spawn(a);
            b.Leaving = false;
            // Esquilada o con lana otra vez: el mismo esqueleto, otra malla.
            if (b.Shorn != a.Shorn)
            {
                _dress(b, a.Shorn);
            }
            bool shadow = d < ShadowReach && (!Roofed) && shadows < MaxShadows;
            if (shadow)
            {
                shadows++;
            }
            _step(b, a, dt, d, shadow, view);
        }
        // Los que salen: fundido y fuera.
        DartList<long> gone = new DartList<long>();
        foreach (var e in _bodies.Entries)
        {
            var b = ((Body)(object)e.Value);
            if (want.Contains(D.L(e.Key)))
            {
                continue;
            }
            b.Leaving = true;
            b.Fade = System.Math.Max(0.0, b.Fade - (dt / FadeTime));
            if (b.Model is { } t5_) t5_.Root.Visible = b.Fade > 0L;
            if (b.Fade <= 0L)
            {
                gone.Add(D.L(e.Key));
            }
        }
        gone.ForEach(_drop);
    }

    public void _drop(long id)
    {
        var b = _bodies.Remove(id);
        if (b is null)
        {
            return;
        }
        b.Leaving = true;
        b.Fade = 0.0;
        var m = b.Model;
        if (m is not null)
        {
            Scene.Remove(m.Root);
        }
    }

    /// <summary>Quita todo de la escena.</summary>
    public void Dispose()
    {
        foreach (var b in _bodies.Values)
        {
            var m = b.Model;
            if (m is not null)
            {
                Scene.Remove(m.Root);
            }
            b.Leaving = true;
        }
        _bodies.Clear();
    }

    public Body _spawn(FaunaInput a)
    {
        var s = FaunaSpecies.Of(a.Kind);
        var g = CreatureGenome.Create(s, FaunaSpecies.MeshSeed);
        var up = a.Position.Normalized();
        var body = new CreatureBody(g, position: a.Position, heading: a.Heading, ground: _world.LocalGround(a.Position));
        body.FootQuery = _world.GroundPoint;
        body.GroundSource = (Vector3 p, double r) => _world.LocalGround(p, reach: r);
        var b = new Body(body, up, a.Kind);
        _dress(b, a.Shorn);
        return b;
    }

    /// <summary>
    /// Pone la malla de [b] (con o sin lana); la anterior sale al llegar
    /// la nueva.
    /// </summary>
    public void _dress(Body b, bool shorn)
    {
        b.Shorn = shorn;
        SpeciesDef s = shorn ? FaunaSpecies.ShornOf(b.Kind) : FaunaSpecies.Of(b.Kind);
        var g = CreatureGenome.Create(s, FaunaSpecies.MeshSeed);
        _meshes.PutIfAbsent((b.Kind, shorn), () => CreatureMeshData.OfAsync(g, false)).Then((CreatureMeshData data) =>
        {
            if ((b.Leaving && b.Fade <= 0L) || (b.Shorn != shorn))
            {
                return;
            }
            long c = g.Palette.Marks;
            var model = new CreatureModel(data, crowd: CreatureCrowd.Of(Scene), glowColor: Vector3.Create((double)((D.Shr(c, 16)) & 255) / 255, (double)((D.Shr(c, 8)) & 255) / 255, (double)(c & 255) / 255));
            var old = b.Model;
            if (old is not null)
            {
                Scene.Remove(old.Root);
                b.Posed = false;
            }
            b.Model = model;
            Scene.Add(model.Root);
        });
    }

    public void _step(Body b, FaunaInput a, double dt, double dist, bool shadow, ViewCone view)
    {
        var body = b.BodyValue;
        FaunaBridge.Drive(a, body, dt: dt);
        // Fuera de la vista y sin sombra cerca, el cuerpo anda a paso lento.
        bool unseen = (dist > ShadowReach || Roofed) && view is not null && view.Hides(body.Center, body.Genome.Size * 3L);
        double hz = unseen ? 15.0 : (dist < ShadowReach) ? 60.0 : ((dist < 22L) ? 30.0 : 15.0);
        long steps = b.Clock.Advance(dt, hz);
        for (long i = 0; i < steps; i++)
        {
            body.Step(1L / hz);
        }
        if (_air is { } t6_) t6_.Note(a, body, _world.GroundPoint);
        var model = b.Model;
        // Sin malla todavía, sigue el dibujo simple.
        double target = ((model is null) || a.Fade < 1L) ? 0.0 : 1.0;
        b.Fade = D.Clamp((double)(b.Fade + (((target > b.Fade) ? dt : -dt) / FadeTime)), 0.0, 1.0);
        if (model is null)
        {
            return;
        }
        model.Root.Visible = b.Fade > 0L;
        // Quietos, a 30 o 15 Hz se posan solo en el cuadro de su paso; en
        // movimiento, en cada cuadro e interpolados: si no, huyendo saltaban
        // ~0,4 u por pose (`criaturas.md` §5.2.4).
        bool moving = a.Speed > MovingSpeed;
        if (b.Fade <= 0L || (hz < 60L && (!moving) && (steps == 0) && b.Posed && (!b.Stale)))
        {
            return;
        }
        b.Posed = true;
        model.CastShadow = shadow;
        body.InterpolatedFrames((hz < 60L && (!moving)) ? 1.0 : b.Clock.Alpha, b.Shown_);
        // Fuera de la vista y sin sombra que asome: los huesos esperan.
        b.Stale = (!shadow) && ((view is { } t7_ ? t7_.Hides(body.Center, body.Genome.Size * 3L) : default(bool?)) ?? false);
        if (b.Stale)
        {
            return;
        }
        // Al morir se desvanece como el dibujo simple.
        double k = b.Fade * a.Fade * (a.Dead ? (double)(D.Clamp((double)(1L - (a.DyingT / 3L)), 0.0, 1.0)) : (double)(1L));
        model.Pose(b.Shown_, k * k * (3L - 2L * k), body.Center);
    }
}

public partial class Body
{
    public readonly CreatureBody BodyValue;
    public readonly AnimalKind Kind;
    public readonly StepClockOfCreatureLod Clock;
    public readonly double[] Shown_;
    public CreatureModel Model;
    public double Fade = 0.0;
    public bool Leaving = false;
    public bool Posed = false;
    public bool Shorn = false;
    /// <summary>Los huesos del dibujo quedaron atrás (no se veía).</summary>
    public bool Stale = false;

    public Body(CreatureBody body, Vector3 up, AnimalKind kind)
    {
        this.BodyValue = body;
        this.Kind = kind;
        this.Clock = new StepClockOfCreatureLod(body.Genome.Seed + D.Hash(up));
        this.Shown_ = new double[body.Frames.Length];
    }

    /// <summary>Cuánto se ve el cuerpo (0–1).</summary>
    public double Shown
    {
        get => Fade;
    }
}
