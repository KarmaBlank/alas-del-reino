// Traducido de test/features/coop/coop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Coop;

public static partial class CoopTestLib
{
    public const double _r = 12500.0;

    public static RideState _state(double x = 0.0)
    {
        return new RideState(rider: new FlightState(position: Vector3.Create(x, CoopTestLib._r, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0)), bird: new BirdState(genome: BirdGenome.FromSeed(1L), body: new FlightState(position: Vector3.Create(x + 1L, CoopTestLib._r, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0))));
    }

    /// <summary>Un jugador que corre a 10 u/s por +x (lo bastante recto a esta escala).</summary>
    public static RideState _runnerAt(double t)
    {
        var s = CoopTestLib._state(x: 10L * t);
        var o1_ = s.Rider;
        o1_.Speed = 10.0;
        o1_.WingPhase = t * 6L;
        return s;
    }

    public static void MainOf()
    {
        Comprobar.Test("el estado se codifica y decodifica igual", () =>
        {
            var s = CoopTestLib._state(x: 3.25);
            s.Mounted = true;
            s.MountT = -1.0;
            var o2_ = s.Rider;
            o2_.Mode = MotionMode.Falling;
            o2_.Speed = 7.5;
            o2_.Climb = -11.0;
            o2_.PitchAngle = -0.4;
            o2_.Tumble = 0.2;
            o2_.InWater = true;
            var o3_ = s.Bird.Body;
            o3_.Mode = MotionMode.Airborne;
            o3_.Bank = 0.3;
            o3_.WingPhase = 123.5;
            s.Bird.Mode = BirdMode.Mounted;
            byte[] bytes = PlayerSnapshot.Encode(playerId: 2L, seq: 77L, time: 12.5, s: s);
            Comprobar.Expect(bytes.Length, PlayerSnapshot.Size);
            Comprobar.Expect(PlayerSnapshot.PlayerOf(bytes), 2L);
            var @out = CoopTestLib._state();
            (long Seq, double Time) meta = PlayerSnapshot.Decode(bytes, @out).Value;
            Comprobar.Expect(meta.Seq, 77L);
            Comprobar.Expect(meta.Time, 12.5);
            Comprobar.Expect(@out.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(@out.Mounting, Comprobar.IsFalse);
            Comprobar.Expect(@out.Rider.Position.X, 3.25);
            // 64 bits: exacto
            Comprobar.Expect(@out.Rider.Mode, MotionMode.Falling);
            Comprobar.Expect(@out.Rider.Climb, Comprobar.CloseTo(-11L, 1e-5));
            Comprobar.Expect(@out.Rider.InWater, Comprobar.IsTrue);
            Comprobar.Expect(@out.Bird.Body.WingPhase, Comprobar.CloseTo(123.5, 1e-4));
            Comprobar.Expect(@out.Bird.Mode, BirdMode.Mounted);
        });
        Comprobar.Test("basura o tamaño equivocado no se decodifica", () =>
        {
            Comprobar.Expect(PlayerSnapshot.Decode(new byte[10L], CoopTestLib._state()), Comprobar.IsNull);
            byte[] bytes = PlayerSnapshot.Encode(playerId: 1L, seq: 1L, time: 0.0, s: D.Also(CoopTestLib._state(), o4_ => { o4_.Rider.Speed = DartDouble.Nan; }));
            Comprobar.Expect(PlayerSnapshot.Decode(bytes, CoopTestLib._state()), Comprobar.IsNull);
        });
        Comprobar.Test("con 20 % de pérdida y 80 ms de variación el otro se ve suave", () =>
        {
            var random = new DartRandom(5L);
            var player = new RemotePlayer(id: 1L, name: "Ana", birdSeed: 1L);
            // Llegadas: cada 50 ms, con 30–110 ms de viaje, 20 % perdidas.
            DartList<(double, byte[])> arrivals = new DartList<(double, byte[])>();
            for (long i = 0; i < 200; i++)
            {
                double sent = i * 0.05;
                if (random.NextDouble() < 0.2)
                {
                    continue;
                }
                double travel = 0.03 + random.NextDouble() * 0.08;
                arrivals.Add((sent + travel, PlayerSnapshot.Encode(playerId: 1L, seq: i, time: 1000L + sent, s: CoopTestLib._runnerAt(sent))));
            }
            arrivals.Sort(((double, byte[]) a, (double, byte[]) b) => D.Compare(a.Item1, b.Item1));
            long next = 0;
            double? lastX = default;
            double worstError = 0.0;
            double worstStep = 0.0;
            for (long frame = 0; frame < 9.5 * 60L; frame++)
            {
                double now = (double)frame / 60;
                while (next < arrivals.Length && arrivals[next].Item1 <= now)
                {
                    player.Receive(arrivals[next].Item2, now);
                    next++;
                }
                player.Update(now, (double)1L / 60L);
                if ((!player.HasState) || now < 1L)
                {
                    continue;
                }
                double x = player.View.Rider.Position.X;
                // Se dibuja ~100–200 ms atrás de lo real, sin saltos.
                double error = System.Math.Abs((x - 10L * (now - 0.15)));
                worstError = System.Math.Max(worstError, error);
                if (lastX is not null)
                {
                    worstStep = System.Math.Max(worstStep, System.Math.Abs((x - lastX.Value)));
                }
                lastX = x;
            }
            Comprobar.Expect(worstError, Comprobar.LessThan(1.2));
            // A 10 u/s son 0,17 por cuadro; nunca más del doble.
            Comprobar.Expect(worstStep, Comprobar.LessThan(0.34));
        });
        Comprobar.Test("un salto grande se desliza en vez de teletransportar", () =>
        {
            var player = new RemotePlayer(id: 1L, name: "Ana", birdSeed: 1L);
            double? lastX = default;
            double worstStep = 0.0;
            for (long frame = 0; frame < 120; frame++)
            {
                double now = (double)frame / 60;
                if ((D.Mod(frame, 3)) == 0)
                {
                    double x2 = (now < 1L) ? 0.0 : 100.0;
                    player.Receive(PlayerSnapshot.Encode(playerId: 1L, seq: frame, time: now, s: CoopTestLib._state(x: x2)), now);
                }
                player.Update(now, (double)1L / 60L);
                double x = player.View.Rider.Position.X;
                if (lastX is not null)
                {
                    worstStep = System.Math.Max(worstStep, System.Math.Abs((x - lastX.Value)));
                }
                lastX = x;
            }
            Comprobar.Expect(lastX, Comprobar.CloseTo(100L, 1e-6));
            Comprobar.Expect(worstStep, Comprobar.LessThan(20L));
            // 100 u repartidas en 0,3 s
        });
        Comprobar.Group("sala", () =>
        {
            Task settle()
            {
                return Comprobar.PumpEventQueue();
            }
            Task<CoopSession> openHost(MemoryHub hub)
            {
                return CoopSession.Host(hub.Transport(), name: "Anfitrión", birdSeed: 10L, planetSeed: 42L, worldTime: () => 500.0, worldId: new string('a', 32));
            }
            Comprobar.Test("el invitado recibe planeta, hora y jugadores", async () =>
            {
                var hub = new MemoryHub();
                var host = await openHost(hub);
                double? clock = default;
                var guest = await CoopSession.Join(hub.Transport(), host.Code, name: "Ana", birdSeed: 20L);
                guest.OnClock = (double t) => { clock = t; };
                Comprobar.Expect(guest.LocalId, 1L);
                Comprobar.Expect(guest.PlanetSeed, 42L);
                Comprobar.Expect(guest.Players[0L].Name, "Anfitrión");
                Comprobar.Expect(guest.Players[0L].BirdSeed, 10L);
                await settle();
                Comprobar.Expect(host.Players[1L].Name, "Ana");
                // La hora llega con el primer update del anfitrión.
                host.Update(0.0, 0.0, CoopTestLib._state());
                await settle();
                Comprobar.Expect(clock, 500L);
            });
            Comprobar.Test("el anfitrión reenvía a todos menos al que envió", async () =>
            {
                var hub = new MemoryHub();
                var host = await openHost(hub);
                var a = await CoopSession.Join(hub.Transport(), host.Code, name: "Ana", birdSeed: 20L);
                var b = await CoopSession.Join(hub.Transport(), host.Code, name: "Beto", birdSeed: 30L);
                await settle();
                Comprobar.Expect(a.Players.Keys, Comprobar.UnorderedEquals(DartList<object>.Of(new object[] { 0L, 2L })));
                Comprobar.Expect(b.Players.Keys, Comprobar.UnorderedEquals(DartList<object>.Of(new object[] { 0L, 1L })));
                a.Update(1.0, 0.05, CoopTestLib._state(x: 7.0));
                await settle();
                host.Update(1.0, 0.05, CoopTestLib._state(x: 3.0));
                await settle();
                b.Update(1.2, 0.0, CoopTestLib._state());
                a.Update(1.2, 0.0, CoopTestLib._state());
                Comprobar.Expect(host.Players[1L].HasState, Comprobar.IsTrue);
                Comprobar.Expect(b.Players[1L].HasState, Comprobar.IsTrue);
                Comprobar.Expect(b.Players[1L].View.Rider.Position.X, 7L);
                Comprobar.Expect(a.Players[0L].View.Rider.Position.X, 3L);
                Comprobar.Expect(a.Players[1L], Comprobar.IsNull);
                // nunca se ve a sí mismo
            });
            Comprobar.Test("cambiar de ave se ve en los demás", async () =>
            {
                var hub = new MemoryHub();
                var host = await openHost(hub);
                var a = await CoopSession.Join(hub.Transport(), host.Code, name: "Ana", birdSeed: 20L);
                var b = await CoopSession.Join(hub.Transport(), host.Code, name: "Beto", birdSeed: 30L);
                await settle();
                a.SetBird(99L);
                await settle();
                Comprobar.Expect(host.Players[1L].BirdSeed, 99L);
                Comprobar.Expect(b.Players[1L].BirdSeed, 99L);
            });
            Comprobar.Test("sala llena y versión distinta: rechazo con motivo", async () =>
            {
                var hub = new MemoryHub();
                var host = await openHost(hub);
                for (long i = 0; i < CoopSessionLib.MaxPlayers - 1; i++)
                {
                    await CoopSession.Join(hub.Transport(), host.Code, name: $"J{i}", birdSeed: i);
                }
                await Comprobar.ExpectLater(CoopSession.Join(hub.Transport(), host.Code, name: "Uno más", birdSeed: 5L), Comprobar.ThrowsA(Comprobar.IsA<CoopException>().Having((CoopException e) => e.Message, "motivo", Comprobar.Contains("llena"))));
            });
            Comprobar.Test("al irse alguien, los demás lo dejan de ver", async () =>
            {
                var hub = new MemoryHub();
                var host = await openHost(hub);
                var a = await CoopSession.Join(hub.Transport(), host.Code, name: "Ana", birdSeed: 20L);
                var b = await CoopSession.Join(hub.Transport(), host.Code, name: "Beto", birdSeed: 30L);
                await settle();
                await a.Leave();
                await settle();
                Comprobar.Expect(host.Players.ContainsKey(1L), Comprobar.IsFalse);
                Comprobar.Expect(b.Players.ContainsKey(1L), Comprobar.IsFalse);
                string why = default;
                b.OnClosed = (string r) => { why = r; };
                await host.Leave();
                await settle();
                Comprobar.Expect(why, Comprobar.Contains("cerró"));
                Comprobar.Expect(b.Players, Comprobar.IsEmpty);
            });
            Comprobar.Test("el código acepta minúsculas y espacios", () => { Comprobar.Expect(CoopSession.NormalizeCode(" ab c d e "), "ABCDE"); });
        });
        Comprobar.Test("la hora del mundo converge sin saltos", () =>
        {
            var sync = new WorldClockSync();
            sync.Receive(1000.0);
            double local = 1000.0 - 20L;
            double worstStep = 0.0;
            for (long i = 0; i < 60L * 30L; i++)
            {
                double next = sync.Advance(local, (double)1L / 60L);
                worstStep = System.Math.Max(worstStep, next - local);
                local = next;
            }
            Comprobar.Expect(local, Comprobar.CloseTo(1000L + 30L, 0.1));
            Comprobar.Expect(worstStep, Comprobar.LessThan(0.2));
            // nunca más de ~12 cuadros de golpe
            // Al entrar muy lejos, se pone de una vez.
            var fresh = new WorldClockSync();
            fresh.Receive(5000.0);
            Comprobar.Expect(fresh.Advance(0.0, (double)1L / 60L), Comprobar.CloseTo(5000L + ((double)1L / 60L), 1e-9));
        });
    }
}
