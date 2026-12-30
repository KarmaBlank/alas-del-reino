// Traducido de test/features/digging/salir_del_hoyo_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


/// <summary>
/// Como el juego: además del suelo de la densidad, las paredes de lo
/// picado empujan ([DigOps.wallPush]) con los pies a más de 0,3 u bajo el
/// suelo natural (`DigController._push`).
/// </summary>
public partial class WallWorld : DigWorld
{

    public WallWorld(DartList<DigOp> ops, double slope = 0.1) : base(ops, slope: slope)
    {
    }

    public override Vector3 ObstaclePush(Vector3 p, double r)
    {
        var d = p.Normalized();
        if (p.Length - TravelerBody.FeetBelowCenter > Base(d) - 0.3)
        {
            return null;
        }
        return DigOps.WallPush((Vector3 q) => DigOps.DensityWith(Base(q.Normalized()), q.X, q.Y, q.Z, Ops), p, r);
    }
}
public static partial class SalirDelHoyoTestLib
{

    /// <summary>
    /// Salir de lo picado sin trabarse (`picar.md` §6): el viajero a pie
    /// (sus números de verdad) cruza 20 hoyos al azar con W apretada y, como
    /// un jugador, salta si 0,2 s no avanza. Ninguno lo deja más de 0,3 s
    /// sin avanzar ni lo hace temblar.
    /// </summary>
    public static void MainOf()
    {
        // Cruza con W desde [startX] hasta x = 3 (12 s como mucho).
        (double Deepest, bool Out, double Stuck, double Time) cross(DartList<DigOp> ops, double slope, double startX = -3.0, double startZ = 0.0, bool boost = false)
        {
            var w = new WallWorld(ops, slope: slope);
            var start = Vector3.Create(startX, HoyoQuietoTestLib.RadiusOf, startZ).Normalized();
            var s = new FlightState(position: start * (w.Ground(start) + 0.12), forward: Vector3.Create(1.0, 0.0, 0.0));
            w.Me = s;
            var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
            const double dt = 0.008333333333333333;
            double t = 0.0;
            double mark = s.Position.X;
            double markT = 0.0;
            double stuck = 0.0;
            double jump = 0.0;
            double deepest = 0.0;
            while (s.Position.X < 3L && t < 12L)
            {
                p.Step(s, new FlightInput(pitch: 1.0, boost: boost, action: jump > 0L), dt);
                if (jump > 0L)
                {
                    jump -= dt;
                }
                t += dt;
                if (s.Position.X > mark + 0.05)
                {
                    mark = s.Position.X;
                    markT = t;
                }
                double still = t - markT;
                stuck = System.Math.Max(stuck, still);
                // Como un jugador: sin avanzar 0,2 s, salta.
                if (still > 0.2 && s.IsGrounded && jump <= 0L)
                {
                    jump = 0.1;
                }
                var d = s.Position.Normalized();
                deepest = System.Math.Max(deepest, w.Base(d) - w.Ground(d));
            }
            return (Deepest: deepest, Out: s.Position.X >= 3L, Stuck: stuck, Time: t);
        }
        Comprobar.Test("la zanja con tapas al costado: el salto sale (antes, nunca)", () =>
        {
            // Golpes de 0,08 a 0,35 u bajo el suelo: los más hondos dejan una
            // tapa de roca al costado del camino, que empujaba hacia abajo.
            var depths = DartList<double>.Unmodifiable(new double[] { 0.355, 0.261, 0.34, 0.292, 0.311, 0.117, 0.097, 0.094, 0.276 });
            var ops = D.Build(new DartList<DigOp>(), l1_ =>
            {
                for (long k = 0; k < depths.Length; k++)
                {
                    l1_.Add(DigOp.Dig(HoyoQuietoTestLib.At(-0.3, (-0.9) + k * 0.25, HoyoQuietoTestLib.RadiusOf - depths[k])));
                }
            });
            (double Deepest, bool Out, double Stuck, double Time) r = cross(ops, slope: 0.035, startZ: -0.0765);
            Comprobar.Expect(r.Deepest, Comprobar.GreaterThan(0.35));
            Comprobar.Expect(r.Out, Comprobar.IsTrue);
            Comprobar.Expect(r.Stuck, Comprobar.LessThanOrEqualTo(0.3));
        });
        Comprobar.Test("20 hoyos al azar: siempre sale, nunca trabado más de 0,3 s", () =>
        {
            var rng = new DartRandom(7L);
            var kinds = DartList<string>.Unmodifiable(new string[] { "pozo", "zanja", "racimo", "propio" });
            double worst = 0.0;
            for (long h = 0; h < 20; h++)
            {
                var kind = kinds[D.Mod(h, 4)];
                DartList<DigOp> ops = new DartList<DigOp>();
                double startX = -3.0;
                switch (kind)
                {
                    case "pozo":
                        // golpes hacia abajo en el camino, hasta 0,5 u
                        for (long k = 0; k < 1 + rng.NextInt(2L); k++)
                        {
                            ops.Add(DigOp.Dig(HoyoQuietoTestLib.At(rng.NextDouble() * 0.2 - 0.1, rng.NextDouble() * 0.2 - 0.1, HoyoQuietoTestLib.RadiusOf - 0.08 - k * 0.25)));
                        }
                        break;
                    case "zanja":
                        // de lado a lado del camino, con tapas al costado
                        for (long k = 0; k < 6 + rng.NextInt(5L); k++)
                        {
                            ops.Add(DigOp.Dig(HoyoQuietoTestLib.At(-0.3, (-0.9) + k * 0.25, HoyoQuietoTestLib.RadiusOf - 0.08 - rng.NextDouble() * 0.3)));
                        }
                        break;
                    case "racimo":
                        // golpes sueltos sobre el camino
                        for (long k = 0; k < 3 + rng.NextInt(6L); k++)
                        {
                            ops.Add(DigOp.Dig(HoyoQuietoTestLib.At(rng.NextDouble() * 1.2 - 0.6, rng.NextDouble() * 0.3 - 0.15, HoyoQuietoTestLib.RadiusOf - 0.08 - rng.NextDouble() * 0.4)));
                        }
                        break;
                    default:
                        // el hoyo propio: picó hacia abajo bajo sus pies
                        for (long k = 0; k < 1 + rng.NextInt(3L); k++)
                        {
                            ops.Add(DigOp.Dig(HoyoQuietoTestLib.At(0.0, 0.0, HoyoQuietoTestLib.RadiusOf - k * 0.3)));
                        }
                        startX = 0.0;
                        break;
                }
                (double Deepest, bool Out, double Stuck, double Time) r = cross(ops, slope: rng.NextDouble() * 0.15, startX: startX, boost: rng.NextBool());
                D.Print(($"hoyo {h} ({kind}, {ops.Length} golpes, " + $"hondo {D.ToStringAsFixed(r.Deepest, 2L)} u): " + $"{(r.Out ? "salió" : "NO SALIÓ")} en " + $"{D.ToStringAsFixed(r.Time, 1L)} s, sin avanzar " + $"{D.ToStringAsFixed(r.Stuck, 2L)} s"));
                Comprobar.Expect(r.Out, Comprobar.IsTrue, reason: $"hoyo {h}");
                worst = System.Math.Max(worst, r.Stuck);
            }
            Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(0.3));
        });
    }
}
