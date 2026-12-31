#nullable disable
using Worldloom.Test.Features.Colossi;
namespace Worldloom.Test;

/// <summary>Las piedras del borde del lomo no atrapan a nadie (`colosales.md` §12.6.1).</summary>
public static class TitanBordeTestLib
{
    public static void MainOf()
    {
        foreach (var seed in new long[] { 3, 5, 6 })
            Comprobar.Test($"semilla {seed}: se pasa entre las piedras del borde y se vuelve, caminando o cayendo del salto", () =>
            {
                TitanForms.Active = TitanForms.Generate(seed);
                foreach (var kind in ColossusKind.Values)
                {
                    if (!TitanForms.Active.ContainsKey(kind) || kind.Realm != TitanRealm.Tierra) continue;
                    const double r = 12500;
                    var world = new World();
                    var to = Vector3.Create(System.Math.Sin(0.24), System.Math.Cos(0.24), 0.0);
                    var w = new ColossusWalker(ColossusPlan.SkyLine(Vector3.Create(0.0, 1.0, 0.0), to, r), _ => r, scale: kind.Scale, dims: kind.Dims);
                    var col = new ColossusCollider(kind) { Props = DartTyped.Float32ListFromList(new ColossusMesh(kind: kind).Props) };
                    col.Update(w);
                    world.Obstacles.Put("c", col.Obstacles(w));
                    world.Deck = col.DeckRadius;
                    var pose = col.Pose;
                    double s = kind.Scale, edge = kind.Form.Edge;
                    int crossed = 0, tried = 0, stuck = 0;
                    var where = "";
                    for (var i = 0; i < 24; i++)
                    {
                        var ph = 2 * System.Math.PI * i / 24;
                        double ax = System.Math.Sin(ph) * kind.ShellW, az = System.Math.Cos(ph) * kind.ShellL;
                        // Donde sale el cuello o la cola no hay paso: es cuerpo.
                        if (System.Math.Abs(System.Math.Sin(ph)) < 0.45) continue;
                        foreach (var fell in new[] { false, true })
                        {
                            Vector3 At(double u, double up)
                            {
                                double x = ax * u * s, z = az * u * s;
                                // El ancho del lomo cambia a lo largo: se corrige al radio pedido.
                                var k = u / kind.Radial(x / s, z / s);
                                return pose.ToWorld(Vector3.Create(x * k, col.DeckHeight(x * k, z * k).Value + up, z * k));
                            }
                            double U(FlightState f) { var l = pose.ToLocal(f.Position); return kind.Radial(l.X / s, l.Z / s); }
                            var state = new FlightState(position: At(fell ? edge + 0.02 : edge - 0.05, fell ? 4 : 0.12), forward: pose.Forward);
                            var walker = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
                            void Walk(double x, double z, int steps)
                            {
                                var dir = (pose.Right * x + pose.Forward * z).Normalized();
                                for (var t = 0; t < steps; t++)
                                {
                                    walker.Step(state, new FlightInput(walk: dir), 1 / 60.0);
                                    if (state.IsGrounded && col.KeepIn(state.Position) is { } keep) state.Position = keep;
                                }
                            }
                            if (!fell) { Walk(ax, az, 720); tried++; if (U(state) > edge + 0.03) crossed++; }
                            Walk(-ax, -az, 600);
                            // De frente contra una piedra: se corre un poco al costado, como cualquiera.
                            if (U(state) > edge - 0.03) { Walk(-ax - az, -az + ax, 120); Walk(-ax, -az, 600); }
                            if (U(state) > edge - 0.03) { stuck++; var lp = pose.ToLocal(state.Position); where += $" {i}{(fell ? "c" : "")}:{U(state):0.000} {state.Mode} alto {lp.Y - (col.DeckHeight(lp.X, lp.Z) ?? 0):0.00} vel {state.Speed:0.00}/{state.Climb:0.00} {DeckProbe._blocker(col.Obstacles(w), state.Position, kind)}"; }
                        }
                    }
                    D.Print($"{seed} {kind.EnumName} s={s} edge={edge}: pasan {crossed}/{tried}, trabados {stuck}{where}");
                    Comprobar.Expect(stuck, Comprobar.Equals_(0), reason: $"{kind.EnumName}{where}");
                    Comprobar.Expect(crossed, Comprobar.GreaterThan(tried / 2), reason: $"{kind.EnumName} {crossed}/{tried}");
                }
            });
    }
}
