#nullable disable
using System.Linq;
namespace Worldloom.Pruebas;
using Worldloom.Features.Creatures.Domain.Body;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Wildlife.Domain;

/// <summary>
/// `Pruebas --animales`: mide cómo se mueven los animales sin abrir el juego
/// (`despues_de_migrar.md` §1): cuánto resbala el pie que apoya, si se estira
/// la pata, si giran parados en una ladera y a qué dedican el tiempo.
/// </summary>
public static class RevisionAnimales
{
    const double R = 12500;
    static readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>Un plano inclinado (tangente de la pendiente) junto al polo.</summary>
    sealed class Ladera(double slope) : AnimalGround
    {
        public double FloorRadius(Vector3 d) => R + slope * d.X * R;
        public bool IsWater(Vector3 d) => false;
        public Vector3 At(Vector3 p) { var d = p.Normalized(); d.Scale(FloorRadius(d)); return d; }
    }

    public static AnimalDef[] Todos => [Animals.Rabbit, Animals.Deer, Animals.Boar, Animals.Pheasant, Animals.Aurochs, Animals.Fox, Animals.Hen, Animals.Sheep, Animals.Goat, Animals.Pig];

    public static int Run()
    {
        System.Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (System.Environment.GetEnvironmentVariable("TRAZA") is { } w) { Traza(Todos.First(d => d.Name.StartsWith(w))); return 0; }
        if (System.Environment.GetEnvironmentVariable("COSTO") is not null) { Costo(); return 0; }
        System.Console.WriteLine("DIBUJO SIMPLE (lejos): cuánto resbala el pie mientras toca el suelo / la zancada");
        foreach (var d in Todos.Append(Animals.Crab))
        {
            string Row(double v) { var r = Simple(d, v); return $"resbala {100 * r.Slip,4:0.0} %, apoya {100 * r.Down,3:0} % del ciclo, pata hasta {r.Long:0.00}×, se hunde {100 * r.Under:0.0} %, {v / new AnimalAgent(id: 1L, def: d, home: Up * R, size: 1.0, seed: 1L).StrideAt(v):0.0} ciclos/s"; }
            System.Console.WriteLine($"  {d.Name,-17} caminando {Row(d.WalkSpeed)} | huyendo {Row(d.FleeSpeed)}");
        }
        System.Console.WriteLine("CUERPO FÍSICO (cerca)");
        foreach (var d in Todos)
        {
            System.Console.WriteLine($"  {d.Name,-17} camina: {Anda(d, d.WalkSpeed, 0)} | huye: {Anda(d, d.FleeSpeed, 0)}");
            var e = Arranca(d, 0); var l = Arranca(d, 0.3);
            System.Console.WriteLine($"  {"",-17} arranque de golpe: llano hasta {e.Most:0.00}× ({100 * e.Over:0.0} % pasa de 1×), ladera 17° {l.Most:0.00}× ({100 * l.Over:0.0} %), {e.Early:0.0} pasos por pata en 0,5 s");
            foreach (var g in new[] { BodyGesture.Eat, BodyGesture.Stand })
                System.Console.WriteLine($"  {"",-17} {(g == BodyGesture.Eat ? "comiendo" : "de pie")} 20 s, giro del cuerpo: llano {Parado(d, 0, g):0.0}°, ladera 14° {Parado(d, 0.25, g):0.0}°, 27° {Parado(d, 0.5, g):0.0}°");
        }
        System.Console.WriteLine("CEREBRO de caza y granja, 10 min sin nadie cerca");
        foreach (var d in Todos) System.Console.WriteLine($"  {d.Name,-17} {Vida(d)}");
        System.Console.WriteLine($"CRIATURA paciendo: {Comer()}");
        return 0;
    }

    /// <summary>
    /// Todas las patas a lo largo de un ciclo, con la base inclinada como se
    /// dibuja: lo que se corre el pie en el mundo mientras está en el suelo.
    /// </summary>
    public static (double Slip, double Down, double Long, double Under) Simple(AnimalDef def, double v)
    {
        var a = new AnimalAgent(id: 1L, def: def, home: Up * R, size: 1.0, seed: 1L);
        var parts = AnimalRig.Parts[def.Kind]; var pose = new DartList<PartPose>();
        for (var i = 0; i < parts.Length; i++) pose.Add(new PartPose());
        double stride = a.StrideAt(v), slip = 0, down = 0, longest = 0, under = 0, len = def.Length; const int n = 1440; var legs = 0;
        for (var leg = 0; leg < parts.Length; leg++)
        {
            var d = parts[leg]; var side = d.Role == PartRole.LegSide; if (d.Role != PartRole.Leg && !side) continue;
            legs++;
            (double Y, double Along) Foot(double speed, double gait)
            {
                AnimalRig.Pose(def, len: len, speed: speed, gait: gait, headDown: 0.0, alertness: 0.0, t: 0.0, @out: pose);
                var p = pose[leg]; if (side) { var s = d.Px >= 0 ? 1 : -1; return (p.Y + s * System.Math.Sin(p.Roll) * p.Sx, -(p.X + s * System.Math.Cos(p.Roll) * p.Sx)); }
                double y = p.Y - System.Math.Cos(p.Pitch) * p.Sy, z = p.Z - System.Math.Sin(p.Pitch) * p.Sy; var k = AnimalRig.BodyTilt(def, speed: speed, gait: gait, turnRate: 0.0).Pitch;
                longest = System.Math.Max(longest, p.Sy / (d.Ry * len));
                return (y * System.Math.Cos(k) - z * System.Math.Sin(k), y * System.Math.Sin(k) + z * System.Math.Cos(k));
            }
            var ground = Foot(0, 0).Y; var tall = (side ? 0.35 : d.Ry - d.Oy) * len; (double Y, double Along)? before = null;
            for (var i = 0; i <= n; i++)
            {
                var f = Foot(v, (double)i / n); f.Along += stride * i / n; under = System.Math.Max(under, (ground - f.Y) / tall);
                if (f.Y > ground + 0.02 * tall) { before = null; continue; }
                if (before is { } b) { slip += System.Math.Abs(f.Along - b.Along); down += 1.0 / n; }
                before = f;
            }
        }
        return (slip / stride / legs, down / legs, longest, under);
    }

    /// <summary>De quieto a toda carrera en un paso: lo más que se aleja el pie de la cadera, en largos de pata.</summary>
    public static (double Most, double Over, double Early) Arranca(AnimalDef def, double slope)
    {
        double most = 0, over = 0, all = 0, early = 0;
        foreach (var hz in new[] { 60, 30 })
        {
            var g = new Ladera(slope); var at = g.At(Up * R); var h = Vector3.Create(0.0, 0.0, 1.0); var body = Cuerpo(def, g, at, h);
            var input = new FaunaInput(1L, def.Kind); input.Position.SetFrom(at); input.Heading.SetFrom(h);
            for (var i = 0; i < hz; i++) { FaunaBridge.Drive(input, body, dt: 1.0 / hz); body.Step(1.0 / hz); }
            input.Speed = def.FleeSpeed; var first = body.Feet.Sum(f => f.Touchdowns);
            for (var i = 0; i < 10 * hz; i++)
            {
                input.Position.AddScaled(h, def.FleeSpeed / hz); input.Position.SetFrom(g.At(input.Position)); FaunaBridge.Drive(input, body, dt: 1.0 / hz); body.Step(1.0 / hz);
                if (hz == 60 && i == 30) early = (double)(body.Feet.Sum(f => f.Touchdowns) - first) / body.Feet.Length;
                for (var k = 0; k < body.Feet.Length; k++)
                {
                    var f = body.Forward; var r = body._hip(k, body.Ground.Normal, f, new Vector3(default(Vector3.CtorZero))).DistanceTo(body.Feet[k].Position) / body.Genome.LegLength;
                    most = System.Math.Max(most, r); all++; if (r > 1.0) over++;
                }
            }
        }
        return (most, over / all, early);
    }

    /// <summary>`COSTO=1`: µs por paso del cuerpo, del dibujo simple y del cerebro, promedio de las diez (lo mejor de siete vueltas).</summary>
    static void Costo()
    {
        static double Best(System.Action run, int n) { var best = 1e9; for (var k = 0; k < 7; k++) { var w = System.Diagnostics.Stopwatch.StartNew(); run(); best = System.Math.Min(best, w.Elapsed.TotalMicroseconds / n); } return best; }
        double walk = 0, eat = 0, flee = 0, pose = 0, brain = 0;
        foreach (var d in Todos)
        {
            double Body(double v, BodyGesture gesture)
            {
                var g = new Ladera(0.1); var at = g.At(Up * R); var h = Vector3.Create(0.0, 0.0, 1.0); var body = Cuerpo(d, g, at, h); var input = new FaunaInput(1L, d.Kind) { Speed = v, Gesture = gesture };
                input.Position.SetFrom(at); input.Heading.SetFrom(h);
                return Best(() => { for (var i = 0; i < 2000; i++) { input.Position.AddScaled(h, v / 60); input.Position.SetFrom(g.At(input.Position)); FaunaBridge.Drive(input, body, dt: 1.0 / 60); body.Step(1.0 / 60); } }, 2000);
            }
            walk += Body(d.WalkSpeed, BodyGesture.Stand); flee += Body(d.FleeSpeed, BodyGesture.Stand); eat += Body(0, BodyGesture.Eat);
            var parts = new DartList<PartPose>(); for (var i = 0; i < AnimalRig.Count(d.Kind); i++) parts.Add(new PartPose());
            pose += Best(() => { for (var i = 0; i < 40000; i++) AnimalRig.Pose(d, len: d.Length, speed: d.WalkSpeed, gait: i * 0.013, headDown: 0.0, alertness: 0.0, t: i * 0.016, @out: parts); }, 40000);
            var a = new AnimalAgent(id: 2L, def: d, home: Up * R, size: 1.0, seed: 7L); var flat = new Ladera(0);
            brain += Best(() => { for (var i = 0; i < 40000; i++) a.Step(1.0 / 60, Up * -R, 0.0, flat); }, 40000);
        }
        System.Console.WriteLine($"cuerpo andando {walk / 10:0.00}, huyendo {flee / 10:0.00}, comiendo {eat / 10:0.00}; dibujo simple {pose / 10:0.000}; cerebro {brain / 10:0.000} µs");
    }

    static CreatureBody Cuerpo(AnimalDef def, Ladera g, Vector3 at, Vector3 heading)
    {
        var body = new CreatureBody(CreatureGenome.Create(FaunaSpecies.Of(def.Kind), FaunaSpecies.MeshSeed), position: at, heading: heading, ground: LocalGround.Fit(at, g.At, up: at.Normalized()));
        body.FootQuery = g.At;
        body.GroundSource = (Vector3 p, double r) => LocalGround.Fit(p, g.At, up: p.Normalized(), reach: r);
        return body;
    }

    static Vector3 Frente(CreatureBody b)
    {
        var f = b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1L); var u = b.Center.Normalized();
        f.AddScaled(u, -f.Dot(u)); f.Normalize(); return f;
    }

    static string Anda(AnimalDef def, double v, double slope)
    {
        var g = new Ladera(slope); var at = g.At(Up * R); var h = Vector3.Create(0.0, 0.0, 1.0);
        var body = Cuerpo(def, g, at, h); var input = new FaunaInput(1L, def.Kind);
        input.Position.SetFrom(at); input.Heading.SetFrom(h); input.Speed = v;
        const double dt = 1.0 / 60; double worstLag = 0, reach = 0, slip = 0; long steps = 0, jumps = 0, wrong = 0, samples = 0; double t0 = 2, t1 = 10, bob = 0;
        var before = new Vector3[body.Feet.Length]; var down = new bool[body.Feet.Length]; var heads = new List<double>();
        for (var i = 0; i < t1 / dt; i++)
        {
            input.Position.AddScaled(h, v * dt); input.Position.SetFrom(g.At(input.Position));
            var c = body.Center.Clone();
            FaunaBridge.Drive(input, body, dt: dt);
            if (body.Center.DistanceTo(c) > 0.3) jumps++;
            body.Step(dt);
            if (i * dt < t0) { for (var k = 0; k < before.Length; k++) { before[k] = body.Feet[k].Planted.Clone(); down[k] = !body.Feet[k].Swinging; } steps = -body.Feet.Sum(f => f.Touchdowns); continue; }
            worstLag = System.Math.Max(worstLag, body.Center.DistanceTo(input.Position)); heads.Add(body.HeadPosition.Length - R);
            for (var k = 0; k < before.Length; k++)
            {
                var f = body.Feet[k]; samples++;
                if (down[k] && !f.Swinging) slip += f.Planted.DistanceTo(before[k]);
                before[k] = f.Planted.Clone(); down[k] = !f.Swinging;
                var hip = body._hip(k, body.Ground.Normal, body.Forward, new Vector3(default(Vector3.CtorZero)));
                reach = System.Math.Max(reach, hip.DistanceTo(f.Position) / body.Genome.LegLength);
            }
        }
        steps += body.Feet.Sum(f => f.Touchdowns);
        return $"resbala {100 * slip / (v * (t1 - t0) * before.Length):0.0} %, pata hasta {reach:0.00}× su largo, {steps / (t1 - t0) / before.Length:0.0} pasos/s, atraso {worstLag / def.Length:0.0} cuerpos, saltos {jumps}, cabeza sube y baja {100 * (heads.Max() - heads.Min()) / FaunaSpecies.Withers(def.Kind):0} % de su altura";
    }

    /// <summary>Lo más que gira (°) en 20 s parado, en cuatro rumbos.</summary>
    public static double Parado(AnimalDef def, double slope, BodyGesture gesture)
    {
        var worst = 0.0;
        for (var k = 0; k < 4; k++)
        {
            var g = new Ladera(slope); var at = g.At(Up * R); var h = Vector3.Create(System.Math.Sin(k * System.Math.PI / 4), 0.0, System.Math.Cos(k * System.Math.PI / 4));
            var body = Cuerpo(def, g, at, h); var input = new FaunaInput(1L, def.Kind);
            input.Position.SetFrom(at); input.Heading.SetFrom(h); input.Gesture = BodyGesture.Stand;
            Vector3 start = null;
            for (var i = 0; i < 60 * 21; i++)
            {
                if (i == 60) { start = Frente(body); input.Gesture = gesture; }
                FaunaBridge.Drive(input, body); body.Step(1.0 / 60);
                if (i > 60) worst = System.Math.Max(worst, start.AngleTo(Frente(body)));
            }
        }
        return worst * 180 / System.Math.PI;
    }

    static void Traza(AnimalDef def)
    {
        var k = double.Parse(System.Environment.GetEnvironmentVariable("RUMBO") ?? "0") * System.Math.PI / 4;
        var g = new Ladera(double.Parse(System.Environment.GetEnvironmentVariable("LADERA") ?? "0.25", System.Globalization.CultureInfo.InvariantCulture)); var at = g.At(Up * R); var h = Vector3.Create(System.Math.Sin(k), 0.0, System.Math.Cos(k)); var body = Cuerpo(def, g, at, h); var input = new FaunaInput(1L, def.Kind);
        System.Console.WriteLine($"size {body.Genome.Size:0.000} leg {body.Genome.LegLength:0.000} stand {body._standHeight:0.000} rest {body.RestHeight:0.000}");
        input.Position.SetFrom(at); input.Heading.SetFrom(h);
        for (var i = 0; i < 1260; i++)
        {
            if (i == 60) input.Gesture = BodyGesture.Eat;
            FaunaBridge.Drive(input, body); body.Step(1.0 / 60);
            if (i > 50 && i % 10 == 0 && i < 240) { var c = body.Center; var n = body.Ground.Normal; var f = Frente(body); var hd = body.Forward;
                System.Console.WriteLine($"{i / 60.0:0.0} c({c.X:0.000},{c.Y - R:0.000},{c.Z:0.000}) h {body.Ground.HeightOf(c.X, c.Y, c.Z):0.000} n({n.X:0.00},{n.Y:0.00}) lomo [{string.Join(" ", Enumerable.Range(0, (int)body.Spine.Count).Select(q => { var p = body.Spine.Point(q); return $"{p.Dot(h):0.00},{p.Y - R:0.00}"; }))}] want {body.DesiredVelocity.Length:0.000} v {body.Velocity.Length:0.000} lomo {System.Math.Atan2(f.X, f.Z) * 57.3:0} frente {System.Math.Atan2(hd.X, hd.Z) * 57.3:0} pies {string.Join(" ", body.Feet.Select(q => $"{q.Planted.X:0.00},{q.Planted.Z:0.00}{(q.Swinging ? "*" : "")}{q.Touchdowns}"))}"); }
        }
    }

    static string Vida(AnimalDef def)
    {
        var g = new Ladera(0); var a = new AnimalAgent(id: 2L, def: def, home: Up * R, size: 1.0, seed: 7L);
        var time = new Dictionary<string, double>(); var far = 0.0; var changes = 0; AnimalState last = a.State;
        for (var i = 0; i < 600 * 30; i++)
        {
            a.Step(1.0 / 30, Up * -R, 0.0, g, night: def.Activity == AnimalActivity.Night ? 1.0 : 0.0);
            time[a.State.EnumName] = time.GetValueOrDefault(a.State.EnumName) + 1.0 / 30;
            if (a.State != last) { changes++; last = a.State; }
            far = System.Math.Max(far, a.Position.DistanceTo(a.Home));
        }
        return string.Join(", ", time.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / 6:0} %")) + $"; cambia {changes / 10.0:0.0} veces/min; se aleja {far:0.0} u";
    }

    /// <summary>Cuántas veces por segundo cambia entre comer y no comer una criatura que pace.</summary>
    static string Comer()
    {
        var b = new CreatureBrain(temperament: Temperament.Curious, active: ActiveTime.Always, home: new Vector3(default(Vector3.CtorZero)), size: 1.0, seed: 5L);
        var p = new Vector3(default(Vector3.CtorZero)); int flips = 0, n = 0; var was = false; var none = new DartList<PlayerSighting>();
        for (var i = 0; i < 6000; i++)
        {
            b.Decide(0.1, p, Vector3.Create(0.0, 0.0, 1.0), none);
            p.AddScaled(b.DesiredVelocity, 0.1);
            if (b.State == BrainStateOfCreatureBrain.Graze && b.DesiredVelocity.Length2 == 0) { n++; if (b.Eating != was) flips++; }
            was = b.Eating;
        }
        return $"parada {n / 10.0:0} s de 600, cambia entre comer y no comer {flips / System.Math.Max(0.1, n / 10.0):0.0} veces por segundo";
    }
}
