#nullable disable
namespace Worldloom.Test.Features.Digging;

/// <summary>
/// Picar como una persona (`picar.md` §6.2): apunta a cualquier lado, camina y
/// salta. El cuerpo nunca queda en la roca, ni sube de golpe, ni se traba.
/// </summary>
public static class HoyosAlAzarTestLib
{
    public static (double Rock, double Jump, double Stuck, double Far) Dig(long seed, FlightTuning tuning, long hits)
    {
        var rng = new DartRandom(seed);
        DartList<DigOp> ops = new();
        var w = new PitWorld(ops);
        var s = new FlightState(position: TreparHoyoTestLib.At(0, 0, TreparHoyoTestLib.Top + tuning.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
        w.Me = s;
        var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: tuning);
        const double dt = 1.0 / 120;
        double rock = 0, jumpUp = 0, stuck = 0, still = 0, yaw = 0, press = 0;
        var from = s.Position.Clone();
        for (long k = 0; k < hits; k++)
        {
            // Un golpe: el rayo desde los ojos, hasta 1,2 u.
            yaw += (rng.NextDouble() - 0.5) * 1.2;
            double pitch = -1.1 + rng.NextDouble() * 1.4;
            var dir = Vector3.Create(System.Math.Cos(yaw), 0.0, System.Math.Sin(yaw));
            var eye = s.Position + (s.Up * 0.225);
            var look = (dir * System.Math.Cos(pitch)) + (s.Up * System.Math.Sin(pitch));
            for (double a = 0; a < 1.2; a += 0.03)
            {
                var q = eye + (look * a);
                if (w.Density(q) > 0) { ops.Add(DigOp.Carve(q + (look * 0.08))); break; }
            }
            // Y camina hacia ahí 0,6 s; si no avanza, salta.
            for (int i = 0; i < 72; i++)
            {
                var was = s.Position.Clone();
                p.Step(s, new FlightInput(walk: dir, action: press > 0), dt);
                press -= dt;
                double up = s.Position.Length - was.Length;
                if (s.IsGrounded) jumpUp = System.Math.Max(jumpUp, up);
                rock = System.Math.Max(rock, w.Density(s.Position));
                still = s.Position.DistanceTo(was) < 0.1 * dt ? still + dt : 0;
                stuck = System.Math.Max(stuck, still);
                if (still > 0.2 && press <= 0) press = 0.4;
            }
        }
        return (rock, jumpUp, stuck, s.Position.DistanceTo(from));
    }

    public static void MainOf()
    {
        Comprobar.Test("40 excavaciones al azar a pie", () => Many(FlightTuning.Traveler, "a pie"));
        Comprobar.Test("y montado", () => Many(ObraProbe.Mount, "montado"));
        Comprobar.Test("picando escalones sin poner nada: siempre de lo bajo (de lo hondo, con material: TreparHoyoTest)", () =>
        {
            int left = 0, low = 0;
            foreach (double deep in new[] { 0.6, 1.0, 1.6, 2.5, 4.0 })
            {
                double worst = 0;
                for (int k = 0; k < 8; k++)
                {
                    var r = TreparHoyoTestLib.Escape(TreparHoyoTestLib.ShaftOf(deep), angle: k * 0.785, seconds: 60, pickAt: 0.5, holds: false, stairs: true);
                    if (!r.Out) { left++; if (deep <= 1.0) low++; }
                    worst = System.Math.Max(worst, r.Time);
                }
                D.Print($"hondo {deep:0.0} u: el peor, {worst:0.0} s");
            }
            Comprobar.Expect(low, 0);
            Comprobar.Expect(left, Comprobar.LessThan(25));
        });
        Comprobar.Test("un animal no se mete en un hoyo más angosto que él", () =>
        {
            const double top = TreparHoyoTestLib.Top;
            var w = new PitWorld(TreparHoyoTestLib.ShaftOf(1.5));
            // Lejos, para que mande el suelo de cada punto y no el del viajero.
            w.Me = new FlightState(position: TreparHoyoTestLib.At(50, 0, top), forward: Vector3.Create(1.0, 0.0, 0.0));
            var over = TreparHoyoTestLib.At(0, 0, 1);
            Comprobar.Expect(w._ground(over), Comprobar.LessThan(top - 1));
            Comprobar.Expect(DugFooting.Stand(w._ground, over, top, FlightCreatureWorld.CreatureFit), Comprobar.GreaterThan(top - 0.25));
            // En uno ancho sí cae.
            var wide = new PitWorld(new DartList<DigOp> { DigOp.Carve(TreparHoyoTestLib.At(0, 0, top), radius: 1.5) }) { Me = w.Me };
            Comprobar.Expect(DugFooting.Stand(wide._ground, over, top, FlightCreatureWorld.CreatureFit), Comprobar.LessThan(top - 1));
        });
    }

    static void Many(FlightTuning t, string who)
    {
        double rock = 0, jump = 0, stuck = 0; int badRock = 0, badJump = 0;
        for (long i = 0; i < 40; i++)
        {
            var r = Dig(900 + i, t, 25);
            rock = System.Math.Max(rock, r.Rock); jump = System.Math.Max(jump, r.Jump); stuck = System.Math.Max(stuck, r.Stuck);
            if (r.Rock > 0.02) badRock++;
            if (r.Jump > 0.12) badJump++;
        }
        D.Print($"{who}: en la roca {rock:0.000} u ({badRock}/40), salto {jump:0.000} u ({badJump}/40), quieto {stuck:0.00} s");
        Comprobar.Expect(rock, Comprobar.LessThan(0.02));
        Comprobar.Expect(jump, Comprobar.LessThan(0.12));
    }
}
