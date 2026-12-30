// Traducido de test/features/combat/wild_strike_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;


/// <summary>
/// Un mundo plano: la criatura va hacia su meta a la rapidez pedida y el
/// jugador se mueve con [move] (devuelve su posición y altura).
/// </summary>
public partial class Sim
{
    public readonly WildStrike S;
    public readonly Vector3 Me;
    public readonly Vector3 Player = Vector3.Create(5.0, 0.0, 0.0);
    public double Alt = 0.0;
    public bool Dodging = false;
    public long Strikes = 0;
    public bool? LastHit;

    public Sim(WildStrike s, Vector3 at = null)
    {
        this.S = s;
        this.Me = at ?? new Vector3(default(Vector3.CtorZero));
    }

    public void Run(double seconds, System.Action<double> move = null)
    {
        double t = 0.0;
        while (t < seconds && (!S.Finished))
        {
            if (move is { } t1_) t1_(t);
            Player.Y = Alt;
            if (S.Step(WildStrikeTestLib._dt, Me, Player, Alt, WildStrikeTestLib._up, 4.0))
            {
                Strikes++;
                LastHit = S.Hits(Player, Alt, WildStrikeTestLib._up, dodging: Dodging);
                S.Resolve(hit: LastHit.Value);
            }
            var to = S.Goal - Me;
            to.Y = 0.0;
            double l = to.Length;
            double v = S.Speed * WildStrikeTestLib._dt;
            if (l > 1e-6)
            {
                Me.AddScaled(to, ((v < l) ? v : l) / l);
            }
            t += WildStrikeTestLib._dt;
        }
    }
}
public static partial class WildStrikeTestLib
{
    public const double _dt = 0.016666666666666666;
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>`combate.md` §2.1: la zona se abre solo si el tajo conecta.</summary>
    public static void MainOf()
    {
        Comprobar.Test("advierte, carga y conecta si te quedas cerca", () =>
        {
            var sim = new Sim(new WildStrike("a", size: 1.0));
            sim.Run(3.2);
            Comprobar.Expect(sim.S.Phase, Comprobar.IsNot(StrikePhase.Warn), reason: "ya cargó");
            sim.Run(10.0);
            Comprobar.Expect(sim.Strikes, 1L);
            Comprobar.Expect(sim.LastHit, Comprobar.IsTrue);
            Comprobar.Expect(sim.S.End, StrikeEnd.Hit);
        });
        Comprobar.Test("el amago avanza 1,5 u y se planta", () =>
        {
            var sim = new Sim(new WildStrike("a", size: 1.0));
            sim.Run(2.5);
            Comprobar.Expect(sim.Me.X, Comprobar.CloseTo(WildStrike.Feint, 0.05));
            Comprobar.Expect(sim.S.Phase, StrikePhase.Warn);
        });
        Comprobar.Test("si te alejas durante la advertencia, se calma", () =>
        {
            var sim = new Sim(new WildStrike("a", size: 1.0));
            sim.Run(5.0, (double t) => { sim.Player.X = 5L + t * 6L; });
            Comprobar.Expect(sim.Strikes, 0L);
            Comprobar.Expect(sim.S.End, StrikeEnd.Calmed);
        });
        Comprobar.Test("a más de 8 u al final de la advertencia no carga", () =>
        {
            var sim = new Sim(new WildStrike("a", size: 1.0));
            sim.Player.X = 10.0;
            sim.Run(5.0);
            Comprobar.Expect(sim.Strikes, 0L);
            Comprobar.Expect(sim.S.End, StrikeEnd.Calmed);
        });
        Comprobar.Test("volando por encima de su tajo solo gruñe", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            var sim = new Sim(s);
            sim.Alt = WildStrike.HeightFor(1.0) + 0.5;
            sim.Player.X = 3.0;
            sim.Run(10.0);
            Comprobar.Expect(sim.Strikes, 0L);
            Comprobar.Expect(s.End, StrikeEnd.TooHigh);
        });
        Comprobar.Test("esquivar el tajo: no pasa nada", () =>
        {
            var sim = new Sim(new WildStrike("a", size: 1.0));
            sim.Dodging = true;
            sim.Run(12.0);
            Comprobar.Expect(sim.Strikes, 1L);
            Comprobar.Expect(sim.LastHit, Comprobar.IsFalse);
            Comprobar.Expect(sim.S.End, StrikeEnd.Missed);
            Comprobar.Expect(sim.S.Finished, Comprobar.IsTrue);
        });
        Comprobar.Test("salir de la marca durante la anticipación: no conecta", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            var sim = new Sim(s);
            bool moved = false;
            sim.Run(12.0, (double t) =>
            {
                if ((s.Phase == StrikePhase.Windup) && (!moved))
                {
                    moved = true;
                    // 0,7 s para moverse unas 3 u de lado (a pie corriendo).
                }
                if (moved)
                {
                    sim.Player.Z += 5L * WildStrikeTestLib._dt;
                }
            });
            Comprobar.Expect(moved, Comprobar.IsTrue);
            Comprobar.Expect(sim.LastHit, Comprobar.IsFalse);
        });
        Comprobar.Test("pasar de largo corriendo nunca abre pelea", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            var sim = new Sim(s);
            sim.Player.SetValues(-6.0, 0.0, 4.0);
            // A 8 u/s en línea recta: pasa a 4 u y sigue.
            sim.Run(20.0, (double t) => { sim.Player.X = (-6L) + 8L * t; });
            Comprobar.Expect(sim.Strikes, 0L);
            Comprobar.Expect(s.End, StrikeEnd.Calmed);
        });
        Comprobar.Test("la carga se rinde si te alejas a más de 16 u", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            var sim = new Sim(s);
            sim.Player.X = 7.0;
            sim.Run(20.0, (double t) =>
            {
                if (s.Phase == StrikePhase.Charge)
                {
                    sim.Player.X += 9L * WildStrikeTestLib._dt;
                }
            });
            Comprobar.Expect(sim.Strikes, 0L);
            Comprobar.Expect(s.End, StrikeEnd.GaveUp);
        });
        Comprobar.Test("anticipación + tajo = 1 s desde que aparece la marca", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            var sim = new Sim(s);
            sim.Dodging = true;
            double? markAt = default;
            double? strikeAt = default;
            double t = 0.0;
            sim.Run(12.0, (double _1) =>
            {
                if (s.Phase == StrikePhase.Windup)
                {
                    markAt ??= t;
                }
                if (s.Phase == StrikePhase.Recover)
                {
                    strikeAt ??= t;
                }
                t += WildStrikeTestLib._dt;
            });
            Comprobar.Expect(strikeAt.Value - markAt.Value, Comprobar.CloseTo(1.0, 2L * WildStrikeTestLib._dt));
        });
        Comprobar.Test("la nocturna carga sin advertir y repite tras fallar", () =>
        {
            var s = new WildStrike("n", size: 1.0, hunting: true);
            var sim = new Sim(s);
            sim.Player.X = 20.0;
            sim.Dodging = true;
            sim.Run(12.0);
            Comprobar.Expect(sim.Strikes, Comprobar.GreaterThanOrEqualTo(2L));
            Comprobar.Expect(s.Finished, Comprobar.IsFalse);
            sim.Dodging = false;
            sim.Run(8.0);
            Comprobar.Expect(s.End, StrikeEnd.Hit);
        });
        Comprobar.Test("la nocturna te pierde a más de 30 u", () =>
        {
            var s = new WildStrike("n", size: 1.0, hunting: true);
            var sim = new Sim(s);
            sim.Player.X = 31.0;
            sim.Run(1.0);
            Comprobar.Expect(s.End, StrikeEnd.GaveUp);
        });
        Comprobar.Test("montado: el radio de la montura cuenta", () =>
        {
            var s = new WildStrike("a", size: 1.0);
            s.Mark.SetValues(0.0, 0.0, 0.0);
            var p = Vector3.Create(2.2, 0.0, 0.0);
            Comprobar.Expect(s.Hits(p, 0.0, WildStrikeTestLib._up, dodging: false), Comprobar.IsFalse);
            Comprobar.Expect(s.Hits(p, 0.0, WildStrikeTestLib._up, dodging: false, targetRadius: 0.8), Comprobar.IsTrue);
        });
        Comprobar.Test("pasos grandes: la lógica avanza a paso fijo", () =>
        {
            var b = new WildStrike("a", size: 1.0);
            var me = new Vector3(default(Vector3.CtorZero));
            var pl = Vector3.Create(5.0, 0.0, 0.0);
            // Un solo paso de 1 s = 30 pasos de 1/30: el mismo reloj.
            b.Step(1.0, me, pl, 0.0, WildStrikeTestLib._up, 4.0);
            Comprobar.Expect(b.Timer, Comprobar.CloseTo(WildStrike.WarnTime - 1L, 1e-9));
            Comprobar.Expect(b.Phase, StrikePhase.Warn);
        });
        Comprobar.Test("en --medir la territorial no advierte (sin peleas)", () =>
        {
            CreatureBrain b()
            {
                return new CreatureBrain(temperament: Temperament.Territorial, active: ActiveTime.Day, home: new Vector3(default(Vector3.CtorZero)), size: 1.0, seed: 1L);
            }
            var p = DartList<PlayerSighting>.Of(new PlayerSighting[]
            {
                new PlayerSighting(position: Vector3.Create(0.0, 0.0, 4.0), motion: PlayerMotion.FlyingLow),
            });
            var calm = b();
            var normal = b();
            for (long i = 0; i < 20; i++)
            {
                calm.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), p, peaceful: true);
                Comprobar.Expect(calm.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Warn));
            }
            normal.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), p);
            Comprobar.Expect(normal.State, BrainStateOfCreatureBrain.Warn);
        });
    }
}
