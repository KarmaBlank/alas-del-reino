// Traducido de features/farm/presentation/farm_pens.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>Un animal del corral a la vista: su paseo y sus poses.</summary>
public partial class PenBody
{
    public const long PenIdBase = 16777216;
    /// <summary>Se refresca cada cuadro desde el estado (puede recargarse entero).</summary>
    public PenAnimal Animal;
    public readonly PenWalker Walker;
    public readonly DartList<PartPose> Poses;
    public double Px = 0.0;
    public double Pz = 0.0;
    public double Ph = 0.0;
    /// <summary>Paso de las patas del dibujo simple: avanza con lo que camina.</summary>
    public double Gait = 0.0;
    /// <summary>Fundido de entrada y salida (0..1) y si se va.</summary>
    public double Fade = 0.0;
    public bool Leaving = false;
    /// <summary>Dónde se dibujó por última vez (para la E).</summary>
    public readonly Vector3 At = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Lo que lee su cuerpo de esqueleto (`fauna_por_planeta.md` §6). Los
    /// de corral van con su propio número (no chocan con los salvajes).
    /// </summary>
    private FaunaInput InputLate;
    private bool InputLateSet;
    public FaunaInput Input
    {
        get
        {
            if (!InputLateSet) { InputLate = new FaunaInput(PenIdBase + Animal.Id, Animal.Species.Def.Kind); InputLateSet = true; }
            return InputLate;
        }
        set { InputLate = value; InputLateSet = true; }
    }

    public PenBody(PenAnimal animal, PenWalker walker, long parts)
    {
        this.Animal = animal;
        this.Walker = walker;
        this.Poses = D.Build(new DartList<PartPose>(), l1_ =>
        {
            for (long i = 0; i < parts; i++)
            {
                l1_.Add(new PartPose());
            }
        });
    }
}

/// <summary>
/// Los animales de los corrales cercanos (`granja.md` §6, §11): pasean a
/// 30 Hz con paso fijo y el dibujo interpola. Los corrales a &gt; 45 u no se
/// simulan.
/// </summary>
public partial class FarmPens
{
    public const double SimRange = 45.0;
    public const double DrawRange = 60.0;
    public readonly FlightWorld World;
    /// <summary>Corral → animal → cuerpo.</summary>
    public readonly DartMap<long, DartMap<long, PenBody>> Bodies = new DartMap<long, DartMap<long, PenBody>>();
    public double _acc = 0.0;
    public double _clock = 0.0;

    public FarmPens(FlightWorld world)
    {
        this.World = world;
    }

    /// <summary>Un cuadro: agrega y quita cuerpos según [state] y avanza el paseo.</summary>
    public void Update(double dt, FarmState state, BuildState build, Vector3 player, double night)
    {
        _clock += dt;
        // Altas y bajas.
        foreach (var e in state.Pens.Entries)
        {
            var piece = build.Pieces[D.L(e.Key)];
            BuildBase @base = (piece is null) ? (BuildBase)(null) : (BuildBase)(build.Bases[piece.Base]);
            if ((piece is null) || (@base is null))
            {
                continue;
            }
            bool near = @base.Frame.ToWorld(piece.X, piece.Z, piece.H).DistanceTo(player) < SimRange;
            var m = Bodies.PutIfAbsent(D.L(e.Key), () => new DartMap<long, PenBody>());
            if (!near)
            {
                m.Clear();
                continue;
            }
            foreach (var a in ((PenState)(object)e.Value).Animals.Values)
            {
                if (m[a.Id] is { } t2_) t2_.Animal = a;
                m.PutIfAbsent(a.Id, () => new PenBody(a, new PenWalker(a.Seed, walkSpeed: a.Species.Def.WalkSpeed), AnimalRig.Count(a.Species.Def.Kind)));
            }
        }
        foreach (var e in Bodies.Entries)
        {
            var live = state.PenAnimals(D.L(e.Key));
            foreach (var b in ((DartMap<long, PenBody>)(object)e.Value).Values)
            {
                if (!live.ContainsKey(b.Animal.Id))
                {
                    b.Leaving = true;
                }
            }
        }
        // Paso fijo.
        _acc = System.Math.Min(_acc + dt, 0.25);
        while (_acc >= PenWalker.Step)
        {
            _acc -= PenWalker.Step;
            foreach (var m in Bodies.Values)
            {
                foreach (var b in m.Values)
                {
                    b.Px = b.Walker.X;
                    b.Pz = b.Walker.Z;
                    b.Ph = b.Walker.Heading;
                    b.Walker.Advance(night);
                    var walks = b.Animal.Species.Def;
                    b.Gait += b.Walker.Speed * PenWalker.Step / AnimalRig.Stride(walks, walks.Length, b.Walker.Speed);
                    b.Fade = D.Clamp((double)(b.Fade + (((b.Leaving ? -1L : 1L) * PenWalker.Step) / 0.6)), 0.0, 1.0);
                }
            }
        }
        foreach (var m in Bodies.Values)
        {
            m.RemoveWhere((long _1, PenBody b) => b.Leaving && b.Fade <= 0L);
        }
        Bodies.RemoveWhere((long id, DartMap<long, PenBody> m) => m.IsEmpty && (!state.Pens.ContainsKey(id)));
    }

    /// <summary>Dibuja los animales de los corrales a la vista.</summary>
    public void Draw(FarmBodies @out, BuildState build, Vector3 camera, double now, System.Func<long, double> shownOf = null, DartList<FaunaInput> inputs = null)
    {
        double alpha = _acc / PenWalker.Step;
        foreach (var e in Bodies.Entries)
        {
            var piece = build.Pieces[D.L(e.Key)];
            BuildBase @base = (piece is null) ? (BuildBase)(null) : (BuildBase)(build.Bases[piece.Base]);
            if ((piece is null) || (@base is null))
            {
                continue;
            }
            var f = @base.Frame;
            foreach (var b in ((DartMap<long, PenBody>)(object)e.Value).Values)
            {
                var w = b.Walker;
                double lx = b.Px + (w.X - b.Px) * alpha;
                double lz = b.Pz + (w.Z - b.Pz) * alpha;
                double dh = w.Heading - b.Ph;
                if (dh > System.Math.PI)
                {
                    dh -= 2L * System.Math.PI;
                }
                if (dh < (-System.Math.PI))
                {
                    dh += 2L * System.Math.PI;
                }
                double heading = b.Ph + dh * alpha;
                (double X, double Z) g = PenRules.ToBase(piece, lx, lz);
                var d = f.ToWorld(g.X, g.Z, piece.H).Normalized();
                var at = d * World.FloorRadius(d);
                b.At.SetFrom(at);
                if (at.DistanceTo(camera) > DrawRange)
                {
                    continue;
                }
                if ((inputs is not null) && (!b.Leaving))
                {
                    var dir = f.Direction(piece.Yaw + heading);
                    inputs.Add(D.Also(b.Input, o3_ =>
                    {
                        o3_.Position.SetFrom(at);
                        o3_.Heading.SetFrom(dir);
                        o3_.Speed = w.Speed;
                        o3_.Gesture = FaunaBridge.GestureOf(dead: false, sleep: w.SleepK, speed: w.Speed, headDown: (w.Move == PenMove.Graze) ? 1.0 : 0.2);
                        o3_.Fade = b.Fade;
                        o3_.Shorn = (b.Animal.Species.Id == "oveja") && b.Animal.Adult(now) && (ProductRules.Ready(b.Animal, now) == 0);
                    }));
                }
                double k0 = b.Fade * (1L - ((shownOf is { } t4_ ? t4_(b.Input.Id) : default(double?)) ?? 0L));
                double k = k0 * k0 * (3L - 2L * k0);
                if (k <= 0.001)
                {
                    continue;
                }
                var def = b.Animal.Species.Def;
                double len = def.Length * b.Animal.Size(now);
                AnimalRig.Pose(def, len: len, speed: w.Speed, gait: b.Gait, headDown: (w.Move == PenMove.Graze) ? 1.0 : 0.2, alertness: 0.0, t: _clock + (D.Mod(b.Animal.Id, 97)), @out: b.Poses, sleep: w.SleepK);
                @out.Frame(at, f.Direction(piece.Yaw + heading));
                long ready = ProductRules.Ready(b.Animal, now);
                // La oveja se ve esquilada hasta que vuelve a tener lana (§8).
                bool shorn = (b.Animal.Species.Id == "oveja") && b.Animal.Adult(now) && (ready == 0);
                @out.Body(b.Poses, at, def, k, 0.9 + ((double)(D.Mod(b.Animal.Seed, 21)) / 100), shorn: shorn);
                // Los huevos de la gallina, en el heno junto al comedero.
                if (b.Animal.Species.Id == "gallina")
                {
                    for (long i = 0; i < ready; i++)
                    {
                        // Delante del comedero, que la malla agranda con la obra.
                        const double k2 = 1.75;
                        double ex = (-PenRules.Half) + (0.1 + (D.Mod((b.Animal.Id * 3 + i), 7)) * 0.045) * k2;
                        double ez = (-PenRules.Half) + (0.22 + (D.Mod((b.Animal.Id + i), 3)) * 0.04) * k2;
                        (double X, double Z) eg = PenRules.ToBase(piece, ex, ez);
                        var ed = f.ToWorld(eg.X, eg.Z, piece.H).Normalized();
                        @out.Ball(ed * (World.FloorRadius(ed) + 0.012), 0.012, 0xf4ead8L);
                    }
                }
                // Enamorado (§7): dos corazones (bolitas rojas) que suben.
                if (b.Animal.InLove(now))
                {
                    var up = d;
                    for (long i = 0; i < 2; i++)
                    {
                        double ph = D.Mod((_clock * 0.5 + ((double)i / 2)), 1L);
                        @out.Ball(at + (up * (len * (0.8 + ph * 0.9))), 0.01 * (1L - ph * 0.4), 0xe8465aL);
                    }
                }
            }
        }
    }

    /// <summary>El animal del corral más cercano a [at] a ≤ [radius] u.</summary>
    public PenBody Nearest(Vector3 at, double radius)
    {
        PenBody best = default;
        double bd = radius;
        foreach (var m in Bodies.Values)
        {
            foreach (var b in m.Values)
            {
                if (b.Leaving)
                {
                    continue;
                }
                double d = b.At.DistanceTo(at);
                if (d < bd)
                {
                    bd = d;
                    best = b;
                }
            }
        }
        return best;
    }
}
