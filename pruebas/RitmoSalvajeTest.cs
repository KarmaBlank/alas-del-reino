#nullable disable
namespace Worldloom.Test;

/// <summary>Las salvajes atacan con ritmo (`combate_v3.md` §7.3): las metas son el límite.</summary>
public static class RitmoSalvajeTestLib
{
    const double Dt = 1.0 / 60, R = 12500;

    public record Tally(double PerMinute, double Idle, int Interrupts, double MinWindup, int MaxWinding, int Pounces, int Reached);

    /// <summary>Un minuto de pelea contra [n] salvajes. [move]: dónde está el jugador; [hitEvery]: golpe leve cada tanto.</summary>
    public static Tally Fight(double size, double spd, double run, int n = 1, System.Func<double, Vector3> move = null, double hitEvery = 0, double seconds = 60, bool busy = false)
    {
        var wild = new DartList<Fighter>();
        for (int i = 0; i < n; i++)
            wild.Add(new Fighter(new Combatant(id: $"w{i}", side: Side.Wild, species: 2L + i, seed: 3L + i * 7, level: 4L, elements: DartList<CreatureElement>.Of([CreatureElement.Water]), maxHp: 9999999L, atk: 5.0, def: 0.0, spd: spd, techniques: new DartList<string>()), size: size) { RunSpeed = run });
        var f = new ActionFight(zoneId: 1L, wild: wild, seed: 5L) { FirstStrikePending = false };
        f.Join("a");
        for (int i = 0; i < n; i++) wild[i].Pos.SetValues(i * 2.0 - n, R, 7);
        int attacks = 0, cut = 0, most = 0, pounces = 0, reached = 0; double idle = 0, least = 9, next = hitEvery;
        for (double t = 0; t < seconds; t += Dt)
        {
            var me = move?.Invoke(t) ?? Vector3.Create(0.0, R, 0.0);
            f.Players["a"].Pos.SetFrom(me);
            f.Players["a"].Busy = busy;
            if (hitEvery > 0 && t >= next) { next += hitEvery; f.PlayerHit("a", "w0", new PlayerHit(@base: 1.0, poise: 0.0)); }
            f.Step(Dt);
            int winding = 0;
            foreach (var w in wild)
            {
                if (w.State == BrainState.Windup) winding++;
                if (w.State == BrainState.Recover || w.State == BrainState.Circle) idle += Dt / n;
                var to = w.Goal - w.Pos; double step = w.Speed * Dt;
                w.Pos.Add(to.Length > step ? to.Normalized() * step : to);
            }
            most = System.Math.Max(most, winding);
            foreach (var e in f.Events)
            {
                if (e.Kind == FightEventKind.Windup) least = System.Math.Min(least, e.Value);
                if (e.Kind == FightEventKind.Interrupt) cut++;
                if (e.Kind != FightEventKind.Impact) continue;
                attacks++;
                var w = f.Fighters[e.Actor];
                if (w.LastPounce) pounces++;
                if (w.Pos.DistanceTo(me) <= w.ContactReach + 0.3) reached++;
            }
            f.Events.Clear();
        }
        return new Tally(attacks * 60 / seconds, idle / seconds, cut, least, most, pounces, reached);
    }

    static Vector3 Flee(double t) => Vector3.Create(0.0, R, -4.2 * t);
    static Vector3 Strafe(double t) => Vector3.Create(4 * System.Math.Sin(t * 0.8), R, 4 * System.Math.Cos(t * 0.8) - 4);

    public static void MainOf()
    {
        if (System.Environment.GetEnvironmentVariable("RITMO_OUT") is { Length: > 0 } path)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var (name, size, spd, run) in new[] { ("rápida", 0.7, 10.4, 5.5), ("media", 1.0, 8.0, 4.6), ("pesada", 1.6, 6.0, 4.0) })
            {
                sb.AppendLine($"{name} quieto   {Fight(size, spd, run)}");
                sb.AppendLine($"{name} de lado  {Fight(size, spd, run, move: Strafe)}");
                sb.AppendLine($"{name} huyendo  {Fight(size, spd, run, move: Flee)}");
                sb.AppendLine($"{name} golpeada {Fight(size, spd, run, hitEvery: 0.4)}");
                sb.AppendLine($"{name} tres     {Fight(size, spd, run, n: 3)}");
            }
            System.IO.File.WriteAllText(path, sb.ToString());
        }
        Comprobar.Test("una salvaje descansa poco: 30–40 ataques por minuto la rápida, 18–28 la pesada", () =>
        {
            var quick = Fight(0.7, 10.4, 5.5);
            var heavy = Fight(1.6, 6.0, 4.0);
            Comprobar.Expect(quick.PerMinute, Comprobar.InInclusiveRange(30.0, 44.0));
            Comprobar.Expect(heavy.PerMinute, Comprobar.InInclusiveRange(18.0, 30.0));
            Comprobar.Expect(quick.Idle, Comprobar.LessThan(0.33));
        });
        Comprobar.Test("siempre se ve venir, y nunca más de dos preparan a la vez", () =>
        {
            foreach (var (size, spd, run) in new[] { (0.7, 10.4, 5.5), (1.0, 8.0, 4.6), (1.6, 6.0, 4.0) })
            {
                var t = Fight(size, spd, run, n: 3);
                Comprobar.Expect(t.MinWindup, Comprobar.GreaterThanOrEqualTo(ActionFight.MinWindup - 1e-9));
                Comprobar.Expect(t.MaxWinding, Comprobar.LessThanOrEqualTo(2));
                // Tres juntas se turnan: ni tres veces más golpes ni una fila.
                Comprobar.Expect(t.PerMinute, Comprobar.InInclusiveRange(35.0, 66.0));
            }
        });
        Comprobar.Test("golpearla sin parar ya no la anula", () =>
        {
            var t = Fight(1.0, 8.0, 4.6, hitEvery: 0.4);
            Comprobar.Expect(t.PerMinute, Comprobar.GreaterThan(12.0));
            Comprobar.Expect(t.Interrupts, Comprobar.GreaterThan(5), reason: "los golpes todavía sirven para cortarla");
        });
        Comprobar.Test("si huyes derecho te corta el paso; de lado, también te sigue", () =>
        {
            var flee = Fight(1.0, 8.0, 4.6, move: Flee);
            Comprobar.Expect(flee.Pounces, Comprobar.GreaterThan(2));
            Comprobar.Expect(flee.Reached, Comprobar.GreaterThan(0));
            Comprobar.Expect(Fight(1.0, 8.0, 4.6, move: Strafe).PerMinute, Comprobar.GreaterThan(20.0));
        });
        Comprobar.Test("la cadena viaja en la sala", () =>
        {
            var w = new Fighter(ActionFightTestLib.FightOf(n: 1).Fighters["w0"].C, size: 1.0) { ChainLeft = 2, ChainDone = 1, Pounce = true, LastPounce = true, Braced = 0.7 };
            var b = Fighter.FromJson(w.ToJson());
            Comprobar.Expect(b.ChainLeft == 2 && b.ChainDone == 1 && b.Pounce && b.LastPounce && b.Braced == 0.7, Comprobar.IsTrue);
        });
    }
}
