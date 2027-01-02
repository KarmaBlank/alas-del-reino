#nullable disable
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Digging.Data;
using Worldloom.Features.Dungeons.Domain;
namespace Worldloom.Test;

/// <summary>Las guaridas (`mazmorras_v2.md` §12).</summary>
public static partial class GuaridaTestLib
{
    sealed class Cave(CaveField f, DigBase b) : FlightWorld
    {
        public Vector3 Me;
        public double Ground(Vector3 d) { var u = VoxelGrid.FaceUv(d); return b.RadiusAt(u.Face, u.U, u.V); }
        public double Dens(Vector3 p) => DigOps.DensityWith(Ground(p.Normalized()), p.X, p.Y, p.Z, new DartList<DigOp>(), caves: f);
        public double SeaRadius => f.Sea;
        public double SurfaceRadius(Vector3 d) => FloorRadius(d);
        public double FloorRadius(Vector3 d)
        {
            double feet = Me.Length - TravelerBody.FeetBelowCenter, g = Ground(d);
            return DigOps.TunnelGround(r => DigOps.DensityWith(g, d.X * r, d.Y * r, d.Z * r, new DartList<DigOp>(), caves: f), feet, g - 90, inRock: Dens(Me) > 0) ?? feet;
        }
        public bool IsWater(Vector3 d) => false;
        public double Updraft(Vector3 p) => 0;
        public Vector3 ObstaclePush(Vector3 p, double r) => DigOps.WallPush(Dens, p, r);
    }

    // Camina por [way]; hasta dónde llegó y la caída más alta.
    static (int At, double Fell) Walk(Cave w, Vector3[] way)
    {
        var phys = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
        w.Me = way[0];
        var d0 = way[0].Normalized();
        var s = new FlightState(position: d0 * (w.SurfaceRadius(d0) + 0.12), forward: Vector3.Create(1.0, 0.0, 0.0)) { Mode = MotionMode.Grounded };
        double fell = 0, from = 0; bool falling = false; int at = 1;
        for (int t = 0; t < 60 * 100 && at < way.Length; t++)
        {
            w.Me = s.Position.Clone();
            var up = s.Position.Normalized();
            var to = way[at] - s.Position;
            var flat = to - up * to.Dot(up);
            if (flat.Length < 0.8) { at++; continue; }
            phys.Step(s, new FlightInput(walk: flat.Normalized(), pitch: 1.0), 1.0 / 60);
            if (s.IsFalling && !falling) from = s.Position.Length;
            if (!s.IsFalling && falling) fell = System.Math.Max(fell, from - s.Position.Length);
            falling = s.IsFalling;
        }
        return (at, fell);
    }

    public static void MainOf()
    {
        Comprobar.Test("la rejilla de la roca da el mismo piso que el cálculo exacto, y olvida al picar", () =>
        {
            var config = new PlanetConfig(seed: 42);
            var b = DigBase.Of(config);
            var f = CaveV3SwitchLib.CaveFieldOf(config, b);
            var w = new Cave(f, b);
            LairSite l = null;
            var r = new DartRandom(5);
            while (l is null) { var near = LairSite.Near(f, Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized() * f.Sea, 1500); if (near.Count > 0) l = near[0]; }
            var memo = new RockMemo();
            int asked = 0;
            double exact(Vector3 p) { asked++; return w.Dens(p); }
            var a = l.Up.Cross(l.Door - l.Floor).Normalized(); var c = l.Up.Cross(a);
            double worst = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                int before = asked;
                for (int n = 0; n < 200; n++)
                {
                    double q = l.Radius * 0.8 * System.Math.Sqrt(n / 200.0), t = n * 2.4;
                    var d = (l.Floor + a * (q * System.Math.Cos(t)) + c * (q * System.Math.Sin(t))).Normalized();
                    double from = l.Floor.Length + 0.9;
                    double x = DigOps.SurfaceBelow(h => w.Dens(d * h), from, from - 6) ?? 0, y = DigOps.SurfaceBelow(h => memo.At(d * h, 1, exact), from, from - 6) ?? 0;
                    if (w.Dens(d * from) > -0.6) continue; // pegado a la pared no hay piso que comparar
                    worst = System.Math.Max(worst, System.Math.Abs(x - y));
                }
                if (pass == 1) Comprobar.Expect(asked - before, Comprobar.LessThan(1), reason: "la segunda vuelta no vuelve a calcular");
            }
            Comprobar.Expect(worst, Comprobar.LessThan(0.08));
            int now = asked;
            memo.At(l.Floor, 2, exact);
            Comprobar.Expect(asked - now, Comprobar.GreaterThan(7), reason: "se picó algo");
        });
        Comprobar.Test("los animales junto a un hoyo pisan el mismo suelo con la rejilla, con pocas preguntas", () =>
        {
            // Un llano con un hoyo de 2 u de radio: afuera, en el borde y dentro.
            var up = Vector3.Create(0.3, 0.8, 0.5).Normalized(); var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized(); var c = up.Cross(a);
            const double ground = 12540; var hole = up * (ground - 0.3); int asked = 0;
            double dens(Vector3 p) { double r = p.Length, out_ = 2 - p.DistanceTo(hole); return System.Math.Min(ground - r, -out_); }
            double counted(Vector3 p) { asked++; return dens(p); }
            var memo = new RockMemo(); double worst = 0; int n = 0;
            for (double x = -5; x <= 5; x += 0.37) for (double y = -5; y <= 5; y += 0.41)
            {
                var d = (up + (a * x + c * y) / ground).Normalized(); double flat = System.Math.Sqrt(x * x + y * y);
                double real = DigOps.SurfaceBelow(h => dens(d * h), ground + 0.35, ground - 8).Value, soft = memo.Below(d, ground + 0.35, ground - 8, 1, counted).Value;
                // En el canto mismo el exacto salta; con la rejilla es una rampa de una casilla.
                if (System.Math.Abs(flat - 1.98) > 0.45) { worst = System.Math.Max(worst, System.Math.Abs(real - soft)); n++; }
            }
            Comprobar.Expect(n, Comprobar.GreaterThan(400));
            Comprobar.Expect(worst, Comprobar.LessThan(0.08));
            Comprobar.Expect(asked, Comprobar.LessThan(60000));
        });
        foreach (var seed in new[] { 42L, 7L, 90210L })
            Comprobar.Test($"semilla {seed}: se entra caminando, es honda, tiene aire y se sale", () =>
            {
                var config = new PlanetConfig(seed: seed);
                var b = DigBase.Of(config);
                var f = CaveV3SwitchLib.CaveFieldOf(config, b);
                var r = new DartRandom(seed);
                var found = new System.Collections.Generic.Dictionary<long, LairSite>();
                const int spots = 16; const double range = 1400;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int n = 0; n < spots; n++)
                {
                    var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized();
                    foreach (var l in LairSite.Near(f, d * f.Sea, range)) found[l.Id] = l;
                }
                double ms = sw.Elapsed.TotalMilliseconds / spots;
                double per = found.Count / (spots * System.Math.PI * range * range), all = per * 4 * System.Math.PI * f.Sea * f.Sea;
                System.Console.WriteLine($"  {found.Count} guaridas; ~{all:0} en el planeta (una cada {1 / System.Math.Sqrt(System.Math.Max(per, 1e-12)):0} u); buscar {ms:0} ms");
                int ok = 0, tries = 0;
                foreach (var l in found.Values)
                {
                    if (tries == 10) break;
                    tries++;
                    var w = new Cave(f, b);
                    var up = l.Up;
                    double deep = w.Ground(up) - l.Floor.Length;
                    Comprobar.Expect(deep, Comprobar.GreaterThan(7.0), reason: "honda"); Comprobar.Expect(deep, Comprobar.LessThan(30.0), reason: "no tanto");
                    // Aire a la altura de los ojos, y techo encima.
                    Comprobar.Expect(w.Dens(l.Floor + up * 1.0), Comprobar.LessThan(0)); Comprobar.Expect(w.Dens(l.Store + up * 0.8), Comprobar.LessThan(0), reason: "despensa");
                    Comprobar.Expect(w.Dens(l.Floor - up * 0.6), Comprobar.GreaterThan(0), reason: "piso");
                    double roof = 1; while (roof < 30 && w.Dens(l.Floor + up * roof) < 0) roof += 0.25;
                    Comprobar.Expect(roof, Comprobar.LessThan(deep - 1.5), reason: "el techo no llega al pasto");
                    var (at, fell) = Walk(w, l.Way);
                    var back = (Vector3[])l.Way.Clone(); System.Array.Reverse(back);
                    var (at2, fell2) = Walk(w, back);
                    bool good = at == l.Way.Length && at2 == back.Length && fell < 1.5 && fell2 < 1.5;
                    if (good) ok++;
                    else System.Console.WriteLine($"  {l.Id}: entra {at}/{l.Way.Length} cae {fell:0.0}, sale {at2}/{back.Length} cae {fell2:0.0}; honda {deep:0.0}, techo {roof:0.0}");
                }
                Comprobar.Expect(tries, Comprobar.GreaterThan(2));
                Comprobar.Expect((double)ok / tries, Comprobar.GreaterThanOrEqualTo(0.9), reason: $"{ok} de {tries}");
            });
    }
}
