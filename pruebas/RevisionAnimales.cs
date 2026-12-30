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

    static AnimalDef[] Todos => [Animals.Rabbit, Animals.Deer, Animals.Boar, Animals.Pheasant, Animals.Aurochs, Animals.Fox, Animals.Hen, Animals.Sheep, Animals.Goat, Animals.Pig];

    public static int Run()
    {
        System.Console.OutputEncoding = System.Text.Encoding.UTF8;
        System.Console.WriteLine("DIBUJO SIMPLE (lejos): por paso, cuánto se corre en el suelo el pie bajo / la zancada");
        foreach (var d in Todos) System.Console.WriteLine($"  {d.Name,-17} caminando {Simple(d, d.WalkSpeed)}   huyendo {Simple(d, d.FleeSpeed)}");
        System.Console.WriteLine("CUERPO FÍSICO (cerca)");
        foreach (var d in Todos)
        {
            System.Console.WriteLine($"  {d.Name,-17} camina: {Anda(d, d.WalkSpeed, 0)} | huye: {Anda(d, d.FleeSpeed, 0)}");
            System.Console.WriteLine($"  {"",-17} parado 30 s, giro del cuerpo: llano {Parado(d, 0):0}°, ladera 14° {Parado(d, 0.25):0}°, 27° {Parado(d, 0.5):0}°");
        }
        Detalle();
        System.Console.WriteLine("CEREBRO de caza y granja, 10 min sin nadie cerca");
        foreach (var d in Todos) System.Console.WriteLine($"  {d.Name,-17} {Vida(d)}");
        System.Console.WriteLine($"CRIATURA paciendo: {Comer()}");
        return 0;
    }

    /// <summary>Adelante (+) o atrás del mundo lo que corre el pie mientras está abajo.</summary>
    static string Simple(AnimalDef def, double v)
    {
        var a = new AnimalAgent(id: 1L, def: def, home: Up * R, size: 1.0, seed: 1L);
        var parts = AnimalRig.Parts[def.Kind]; var pose = new DartList<PartPose>();
        for (var i = 0; i < parts.Length; i++) pose.Add(new PartPose());
        var leg = Enumerable.Range(0, (int)parts.Length).First(i => parts[i].Role == PartRole.Leg);
        double stride = a.StrideAt(v), slip = 0, last = double.NaN, high = double.NegativeInfinity, low = double.PositiveInfinity; const int n = 720;
        var foot = new (double Y, double Z)[n + 1];
        for (var i = 0; i <= n; i++)
        {
            AnimalRig.Pose(def, len: def.Length, speed: v, gait: (double)i / n, headDown: 0.0, alertness: 0.0, t: 0.0, @out: pose);
            var p = pose[leg]; // la punta de abajo del elipsoide
            foot[i] = (p.Y - System.Math.Cos(p.Pitch) * p.Sy, p.Z - System.Math.Sin(p.Pitch) * p.Sy + stride * i / n);
            low = System.Math.Min(low, foot[i].Y); high = System.Math.Max(high, foot[i].Y);
        }
        // Abajo: la mitad del ciclo con el pie más cerca del suelo.
        var cut = foot.Select(f => f.Y).OrderBy(y => y).ElementAt(n / 2);
        for (var i = 1; i <= n; i++) if (foot[i].Y <= cut && foot[i - 1].Y <= cut) slip += foot[i].Z - foot[i - 1].Z;
        return $"{100 * slip / stride,4:0} %";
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
                var hip = body._hip(k, body.Ground.Normal, Frente(body), body.Ground.Normal.Cross(Frente(body)));
                reach = System.Math.Max(reach, hip.DistanceTo(f.Position) / body.Genome.LegLength);
            }
        }
        steps += body.Feet.Sum(f => f.Touchdowns);
        return $"resbala {100 * slip / (v * (t1 - t0) * before.Length):0.0} %, pata hasta {reach:0.00}× su largo, {steps / (t1 - t0) / before.Length:0.0} pasos/s, atraso {worstLag / def.Length:0.0} cuerpos, saltos {jumps}, cabeza sube y baja {100 * (heads.Max() - heads.Min()) / FaunaSpecies.Withers(def.Kind):0} % de su altura";
    }

    static double Parado(AnimalDef def, double slope)
    {
        var worst = 0.0;
        for (var k = 0; k < 4; k++)
        {
            var g = new Ladera(slope); var at = g.At(Up * R); var h = Vector3.Create(System.Math.Sin(k * System.Math.PI / 4), 0.0, System.Math.Cos(k * System.Math.PI / 4));
            var body = Cuerpo(def, g, at, h); var input = new FaunaInput(1L, def.Kind);
            input.Position.SetFrom(at); input.Heading.SetFrom(h); input.Gesture = BodyGesture.Eat;
            Vector3 start = null; var total = 0.0;
            for (var i = 0; i < 60 * 31; i++)
            {
                FaunaBridge.Drive(input, body); body.Step(1.0 / 60);
                if (i == 60) start = Frente(body);
                if (i > 60) total = System.Math.Max(total, start.AngleTo(Frente(body)));
            }
            worst = System.Math.Max(worst, total);
        }
        return worst * 180 / System.Math.PI;
    }

    /// <summary>Los dos casos raros, segundo a segundo.</summary>
    static void Detalle()
    {
        foreach (var gesture in new[] { BodyGesture.Eat, BodyGesture.Stand })
        {
            var def = Animals.Deer; var g = new Ladera(0); var at = g.At(Up * R); var h = Vector3.Create(0.0, 0.0, 1.0); var row = new List<string>();
            var body = Cuerpo(def, g, at, h); var input = new FaunaInput(1L, def.Kind); input.Position.SetFrom(at); input.Heading.SetFrom(h); input.Gesture = gesture;
            for (var i = 0; i <= 60 * 30; i++)
            {
                FaunaBridge.Drive(input, body); body.Step(1.0 / 60);
                var f = Frente(body); if (i % 150 == 0) row.Add($"{System.Math.Atan2(f.X, f.Z) * 180 / System.Math.PI:0}°({body.Center.DistanceTo(at):0.00}u)");
            }
            System.Console.WriteLine($"  ciervo quieto en llano, {gesture.EnumName}, rumbo cada 2,5 s: {string.Join(" ", row)}");
        }
        foreach (var def in new[] { Animals.Boar, Animals.Rabbit })
        {
            var g = new Ladera(0); var at = g.At(Up * R); var h = Vector3.Create(0.0, 0.0, 1.0); var body = Cuerpo(def, g, at, h);
            var input = new FaunaInput(1L, def.Kind); input.Position.SetFrom(at); input.Heading.SetFrom(h); input.Speed = def.FleeSpeed; var over = 0; var hits = new List<string>();
            for (var i = 0; i < 600; i++)
            {
                input.Position.AddScaled(h, def.FleeSpeed / 60); input.Position.SetFrom(g.At(input.Position)); FaunaBridge.Drive(input, body); body.Step(1.0 / 60);
                for (var k = 0; k < body.Feet.Length; k++)
                {
                    var f = Frente(body); var r = body._hip(k, body.Ground.Normal, f, body.Ground.Normal.Cross(f)).DistanceTo(body.Feet[k].Position) / body.Genome.LegLength;
                    if (r > 1.15) { over++; if (hits.Count < 8) hits.Add($"{i / 60.0:0.00}s pata {k} {r:0.0}×{(body.Feet[k].Swinging ? " aire" : " apoyada")}"); }
                }
            }
            System.Console.WriteLine($"  {def.Name} huyendo: {over} de 2400 muestras con la pata a más de 1,15×: {string.Join("; ", hits)}");
        }
    }

    static string Vida(AnimalDef def)
    {
        var g = new Ladera(0); var a = new AnimalAgent(id: 2L, def: def, home: Up * R, size: 1.0, seed: 7L);
        var time = new Dictionary<string, double>(); var far = 0.0; var changes = 0; AnimalState last = a.State;
        for (var i = 0; i < 600 * 30; i++)
        {
            a.Step(1.0 / 30, Up * -R, 0.0, g);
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
