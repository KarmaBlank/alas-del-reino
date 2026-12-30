// Traducido de test/features/combat/wild_moves_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class WildMovesTestLib
{
    public const double Dt = 0.016666666666666666;
    public const double R = 12500.0;

    public static Combatant Wolf(long species)
    {
        return new Combatant(id: "w0", side: Side.Wild, species: species, seed: 3L, level: 3L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Water }), maxHp: 500L, atk: 5.0, def: 0.0, spd: 6.0, techniques: new DartList<string>());
    }

    public static void MainOf()
    {
        Comprobar.Test("patrón: 2 o 3 ataques, la mordida primero, fijo por especie", () =>
        {
            for (long sp = 0; sp < 20; sp++)
            {
                foreach (double size in DartList<double>.Of(new double[] { 0.6, 1.0, 1.6 }))
                {
                    var p = WildMoves.PatternOf(sp, size);
                    Comprobar.Expect(p.Length, Comprobar.InInclusiveRange(2L, 3L));
                    Comprobar.Expect(((WildMove)(object)p.First), Comprobar.Same(WildMoves.Bite));
                    Comprobar.Expect(WildMoves.PatternOf(sp, size), p);
                }
            }
            foreach (var m in WildMoves.All)
            {
                Comprobar.Expect(m.Recover, Comprobar.GreaterThan(0.5), reason: "ventana para castigar");
                Comprobar.Expect(m.Windup, Comprobar.GreaterThanOrEqualTo(0.45), reason: "se ve venir");
            }
        });
        Comprobar.Test("ataca en orden y cierra la vuelta con su técnica", () =>
        {
            var f = new Fighter(WildMovesTestLib.Wolf(2L), size: 1.0);
            DartList<string> seen = new DartList<string>();
            for (long i = 0; i < 8; i++)
            {
                seen.Add(f.TechniqueNext ? "técnica" : f.Move.Name);
                f.Attacks++;
            }
            Comprobar.Expect(seen, DartList<string>.Of(new string[]
            {
                "Mordida",
                "Zarpazo",
                "Embestida",
                "técnica",
                "Mordida",
                "Zarpazo",
                "Embestida",
                "técnica",
            }));
        });
        Comprobar.Test("pelea de frente: al golpear llega hasta ti y no te atraviesa (§18.8)", () =>
        {
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(WildMovesTestLib.Wolf(2L), size: 1.0) }), seed: 1L);
            f.FirstStrikePending = false;
            f.Join("a");
            var me = Vector3.Create(0.0, WildMovesTestLib.R, 0.0);
            var w = f.Fighters["w0"];
            w.Pos.SetValues(0.0, WildMovesTestLib.R, 8.0);
            double closest = DartDouble.Infinity;
            var kinds = new DartSet<WildMoveKind>();
            for (long i = 0; i < 60L * 20L; i++)
            {
                f.Players["a"].Pos.SetFrom(me);
                f.Step(WildMovesTestLib.Dt);
                // El cuerpo va hacia su meta (como lo haría el controlador).
                var to = w.Goal - w.Pos;
                double step = w.Speed * WildMovesTestLib.Dt;
                if (to.Length > step)
                {
                    w.Pos.Add(to.Normalized() * step);
                }
                else
                {
                    w.Pos.SetFrom(w.Goal);
                }
                closest = (closest < w.Pos.DistanceTo(me)) ? closest : w.Pos.DistanceTo(me);
                if (w.State == BrainState.Recover)
                {
                    kinds.Add(w.LastMove.Kind);
                }
            }
            Comprobar.Expect(closest, Comprobar.GreaterThanOrEqualTo(w.PlayerTouchGap - 0.05));
            Comprobar.Expect(closest, Comprobar.LessThanOrEqualTo(w.ContactReach));
            Comprobar.Expect(kinds, Comprobar.ContainsAll(DartList<object>.Of(new object[] { WildMoveKind.Bite, WildMoveKind.Sweep, WildMoveKind.Lunge })));
        });
        Comprobar.Test("la mordida de la que te apartaste falla en el aire (§18.8)", () =>
        {
            foreach (bool dodge in DartList<bool>.Of(new bool[] { false, true }))
            {
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(WildMovesTestLib.Wolf(2L), size: 1.0) }), seed: 1L);
                f.FirstStrikePending = false;
                f.Join("a");
                var w = f.Fighters["w0"];
                w.Pos.SetValues(0.0, WildMovesTestLib.R, 3.0);
                var me = Vector3.Create(0.0, WildMovesTestLib.R, 0.0);
                double? gap = default;
                for (long i = 0; i < 60L * 6L && (gap is null); i++)
                {
                    // Al lanzarse, si se aparta: 2 u al costado.
                    if (dodge && w.Lunging)
                    {
                        me.SetValues(2.0, WildMovesTestLib.R, 0.0);
                    }
                    f.Players["a"].Pos.SetFrom(me);
                    f.Step(WildMovesTestLib.Dt);
                    var to = w.Goal - w.Pos;
                    double step = w.Speed * WildMovesTestLib.Dt;
                    w.Pos.Add((to.Length > step) ? to.Normalized() * step : to);
                    foreach (var e in f.Events)
                    {
                        if ((e.Kind == FightEventKind.Impact) && (e.Actor == "w0"))
                        {
                            gap = me.DistanceTo(w.Pos);
                        }
                    }
                    f.Events.Clear();
                }
                Comprobar.Expect(gap, Comprobar.IsNotNull);
                // Lo que mide el controlador: su cuerpo real contra tu radio (0,3).
                bool hit = gap.Value <= w.ContactReach + 0.3;
                Comprobar.Expect(hit, !dodge, reason: dodge ? "esquivada y pegó" : "quieto y no llegó");
            }
        });
        Comprobar.Test("el ataque que le toca viaja en la sala (coop)", () =>
        {
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(WildMovesTestLib.Wolf(2L), size: 1.0) }), seed: 1L);
            f.FirstStrikePending = false;
            var w = f.Fighters["w0"];
            w.Attacks = 2L;
            // le toca la embestida
            Comprobar.Expect(w.Move, Comprobar.Same(WildMoves.Lunge));
            var back = Fighter.FromJson(w.ToJson());
            Comprobar.Expect(back.Move, Comprobar.Same(WildMoves.Lunge));
        });
        Comprobar.Test("los cuerpos no se atraviesan en toda una pelea (§18.10)", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.6, 1.0, 1.6 }))
            {
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(WildMovesTestLib.Wolf(2L), size: size) }), seed: 1L);
                f.FirstStrikePending = false;
                f.Join("a");
                var me = Vector3.Create(0.0, WildMovesTestLib.R, 0.0);
                var w = f.Fighters["w0"];
                w.Pos.SetValues(0.0, WildMovesTestLib.R, 8.0);
                double closest = DartDouble.Infinity;
                long lunges = 0;
                for (long i = 0; i < 60L * 20L; i++)
                {
                    f.Players["a"].Pos.SetFrom(me);
                    f.Step(WildMovesTestLib.Dt);
                    if (w.Lunging)
                    {
                        lunges++;
                    }
                    var to = w.Goal - w.Pos;
                    double step = w.Speed * WildMovesTestLib.Dt;
                    w.Pos.Add((to.Length > step) ? to.Normalized() * step : to);
                    // Lo que hace el controlador a paso fijo: me saca de su cuerpo.
                    me.Add(BodyContact.Push(me, BodyContact.PlayerRadius, w.Pos, w.Radius, me.Normalized()));
                    double d = me.DistanceTo(w.Pos);
                    if (d < closest)
                    {
                        closest = d;
                    }
                }
                Comprobar.Expect(lunges, Comprobar.GreaterThan(0L));
                Comprobar.Expect(closest, Comprobar.GreaterThanOrEqualTo(w.Radius + BodyContact.PlayerRadius - 0.05), reason: $"tamaño {D.S(size)}");
            }
        });
        Comprobar.Test("si cae encima, sale hacia un costado, nunca queda adentro", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var me = Vector3.Create(0.0, 0.0, 0.0);
            var d = BodyContact.Push(me, 0.3, Vector3.Create(0.0, 0.2, 0.0), 0.9, up, fallback: Vector3.Create(0.0, 0.0, -1.0));
            Comprobar.Expect(d.Length, Comprobar.CloseTo(System.Math.Sqrt(1.2 * 1.2 - 0.04), 1e-6));
            Comprobar.Expect(d.Z, Comprobar.LessThan(0L));
            Comprobar.Expect(d.Y, 0L);
        });
        Comprobar.Test(("la cápsula va de los pies a los ojos: un cuerpo a la altura de la " + "cámara también empuja"), () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var me = Vector3.Create(0.0, 0.0, 0.0);
            // Una esfera a la altura de los ojos (0,6 sobre el centro), pegada.
            var head = Vector3.Create(0.2, 0.6, 0.0);
            Comprobar.Expect(BodyContact.Push(me, 0.3, head, 0.2, up).Length, 0L, reason: "un punto no la ve");
            var d = BodyContact.Push(me, 0.3, head, 0.2, up, down: BodyContact.Below, rise: BodyContact.Above);
            Comprobar.Expect(d.X, Comprobar.CloseTo(0.2 - System.Math.Sqrt(0.25 - 0.15 * 0.15), 1e-6));
            // Muy por encima de los ojos: no.
            Comprobar.Expect(BodyContact.Push(me, 0.3, Vector3.Create(0.2, 1.5, 0.0), 0.2, up, down: BodyContact.Below, rise: BodyContact.Above).Length, 0L);
        });
        Comprobar.Test("el largo de un cuerpo: la esfera más lejana sobre el suelo", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            double e = BodyContact.Extent(new Vector3(default(Vector3.CtorZero)), DartList<(Vector3, double)>.Of(new (Vector3, double)[]
            {
                (Vector3.Create(0.9, 0.5, 0.0), 0.2),
                (Vector3.Create(-0.3, 0.0, 0.0), 0.3),
            }), up);
            Comprobar.Expect(e, Comprobar.CloseTo(0.9 + 0.2 * BodyContact.VisibleScale, 1e-6));
        });
    }
}
