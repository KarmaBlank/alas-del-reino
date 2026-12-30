// Traducido de test/features/guide/combat_course_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Guide;

public static partial class CombatCourseTestLib
{

    /// <summary>
    /// Recorre el circuito con [s] como lo haría un jugador y devuelve los
    /// segundos simulados (a ritmo humano: un golpe por s, el brazo cada 3 s).
    /// </summary>
    public static double _run(CombatCourse c, CourseStyle s)
    {
        double t = 0.0;
        c.Pick(s);
        t += 10L;
        // caminar al armero y elegir
        long guard = 0;
        while ((!c.Over) && guard++ < 500)
        {
            switch (c.Step)
            {
                case var c1_ when c1_ == CourseStep.Pick:
                    Comprobar.Fail("no avanzó de elegir");
                    break;
                case var c2_ when c2_ == CourseStep.Attack:
                    c.Hit(new CourseHit(target: !s.Melee, arrow: s == CourseStyle.Bow, spell: s == CourseStyle.Staff));
                    t += s.Melee ? (double)(0.6) : (double)(2L);
                    break;
                case var c3_ when c3_ == CourseStep.Heavy:
                    c.Hit(new CourseHit(target: !s.Melee, heavy: s.Melee, arrow: s == CourseStyle.Bow, spell: s == CourseStyle.Staff, charge: 1.0));
                    t += 3L;
                    break;
                case var c4_ when c4_ == CourseStep.Dodge:
                    // A la diana del pecho; cada 3 s el brazo avisa y se esquiva.
                    c.Hit(new CourseHit(target: true, arrow: s == CourseStyle.Bow, spell: s == CourseStyle.Staff));
                    t += 1L;
                    c.Arm(ArmOutcome.Dodged);
                    t += 1L;
                    break;
                case var c5_ when c5_ == CourseStep.Defend:
                    switch (s)
                    {
                        case var c6_ when c6_ == CourseStyle.Shield:
                        case var c7_ when c7_ == CourseStyle.TwoHand:
                            c.Arm(ArmOutcome.Blocked);
                            c.Arm(ArmOutcome.Blocked);
                            c.Arm(ArmOutcome.Parried);
                            t += 9L;
                            break;
                        case var c8_ when c8_ == CourseStyle.Bow:
                            c.Hit(new CourseHit(target: true, arrow: true, distance: 9.0));
                            t += 2L;
                            break;
                        case var c9_ when c9_ == CourseStyle.Staff:
                            c.Hit(new CourseHit(target: true, spell: true, charge: 1.0));
                            t += 2.5;
                            if ((!c.Over) && (c.Step == CourseStep.Defend))
                            {
                                c.Arm(ArmOutcome.Barrier);
                                t += 3L;
                            }
                            break;
                        default: throw new DartStateError("switch");
                    }
                    break;
                case var c10_ when c10_ == CourseStep.Bars:
                    c.Tick(0.25);
                    t += 0.25;
                    break;
                default: throw new DartStateError("switch");
            }
        }
        return t;
    }

    public static void MainOf()
    {
        Comprobar.Group("CombatCourse", () =>
        {
            foreach (var s in CourseStyle.Values)
            {
                Comprobar.Test($"{s.Label}: un recorrido termina en ≤ 3 min", () =>
                {
                    var c = new CombatCourse();
                    double t = CombatCourseTestLib._run(c, s);
                    Comprobar.Expect(c.Done, Comprobar.IsTrue);
                    Comprobar.Expect(c.Skipped, Comprobar.IsFalse);
                    Comprobar.Expect(t, Comprobar.LessThanOrEqualTo(180L));
                });
            }
            Comprobar.Test("el combo cuenta con muñeco en cuerpo a cuerpo, no con la diana", () =>
            {
                var c = new CombatCourse();
                c.Pick(CourseStyle.Shield);
                Comprobar.Expect(c.Step, CourseStep.Attack);
                for (long i = 0; i < 5; i++)
                {
                    c.Hit(new CourseHit(target: true, arrow: true));
                }
                Comprobar.Expect(c.Step, CourseStep.Attack);
                c.Hit(new CourseHit(target: false));
                c.Hit(new CourseHit(target: false));
                Comprobar.Expect(c.Hit(new CourseHit(target: false)), Comprobar.IsTrue);
                Comprobar.Expect(c.Step, CourseStep.Heavy);
            });
            Comprobar.Test("el fuerte pide carga ≥ 50 %; el arco, tensión a tope", () =>
            {
                var m = new CombatCourse(step: CourseStep.Heavy, style: CourseStyle.TwoHand);
                Comprobar.Expect(m.Hit(new CourseHit(target: false, heavy: true, charge: 0.3)), Comprobar.IsFalse);
                Comprobar.Expect(m.Hit(new CourseHit(target: false, heavy: true, charge: 0.5)), Comprobar.IsTrue);
                var b = new CombatCourse(step: CourseStep.Heavy, style: CourseStyle.Bow);
                Comprobar.Expect(b.Hit(new CourseHit(target: true, arrow: true, charge: 0.8)), Comprobar.IsFalse);
                Comprobar.Expect(b.Hit(new CourseHit(target: true, arrow: true, charge: 1.0)), Comprobar.IsTrue);
            });
            Comprobar.Test("paso 4: 3 golpes a la diana y esquivar el brazo, con contador", () =>
            {
                var c = new CombatCourse(step: CourseStep.Dodge, style: CourseStyle.Shield);
                Comprobar.Expect(c.Progress(), "Diana 0/3  ·  Esquiva 0/1");
                (string Body, string Keys, string Title) card = c.Card();
                Comprobar.Expect(card.Title, "Pega 3 veces a la diana · esquiva el brazo cuando brille");
                // Esquivar solo no alcanza; si el brazo te pega, no se pierde nada.
                Comprobar.Expect(c.Arm(ArmOutcome.Dodged), Comprobar.IsFalse);
                c.Arm(ArmOutcome.Hit);
                Comprobar.Expect(c.Progress(), "Diana 0/3  ·  Esquiva 1/1");
                long rev = c.Revision;
                c.Hit(new CourseHit(target: false));
                // un muñeco de paja: no
                Comprobar.Expect(c.Revision, rev);
                c.Hit(new CourseHit(target: true));
                Comprobar.Expect(c.Revision, rev + 1);
                c.Hit(new CourseHit(target: true));
                Comprobar.Expect(c.Progress(), "Diana 2/3  ·  Esquiva 1/1");
                Comprobar.Expect(c.Hit(new CourseHit(target: true)), Comprobar.IsTrue);
                Comprobar.Expect(c.Step, CourseStep.Defend);
            });
            Comprobar.Test("paso 4 con arco: las flechas a la diana también cuentan", () =>
            {
                var c = new CombatCourse(step: CourseStep.Dodge, style: CourseStyle.Bow);
                for (long i = 0; i < 3; i++)
                {
                    c.Hit(new CourseHit(target: true, arrow: true, distance: 5.0));
                }
                Comprobar.Expect(c.Step, CourseStep.Dodge);
                Comprobar.Expect(c.Arm(ArmOutcome.Dodged), Comprobar.IsTrue);
                Comprobar.Expect(c.Step, CourseStep.Defend);
            });
            Comprobar.Test("cada paso tiene título, texto y teclas", () =>
            {
                foreach (var s in CourseStyle.Values)
                {
                    foreach (var st in CourseStep.Values)
                    {
                        (string Body, string Keys, string Title) card = new CombatCourse(step: st, style: s).Card();
                        Comprobar.Expect(card.Title, Comprobar.IsNotEmpty);
                        Comprobar.Expect(card.Body, Comprobar.IsNotEmpty);
                        Comprobar.Expect(card.Keys, Comprobar.IsNotEmpty);
                        // Nada de la diana «del fondo»: está en el pecho del muñeco.
                        Comprobar.Expect(card.Body, Comprobar.IsNot(Comprobar.Contains("fondo")));
                    }
                }
            });
            Comprobar.Test("el arco se defiende desde lejos: de cerca no cuenta", () =>
            {
                var c = new CombatCourse(step: CourseStep.Defend, style: CourseStyle.Bow);
                for (long i = 0; i < 5; i++)
                {
                    c.Hit(new CourseHit(target: true, arrow: true, distance: 4.0));
                }
                c.Arm(ArmOutcome.Dodged);
                Comprobar.Expect(c.Step, CourseStep.Defend);
                // Un bloqueo no le sirve al arco.
                c.Arm(ArmOutcome.Blocked);
                for (long i = 0; i < 3; i++)
                {
                    c.Hit(new CourseHit(target: true, arrow: true, distance: 8.0));
                }
                Comprobar.Expect(c.Step, CourseStep.Bars);
            });
            Comprobar.Test("la Barrera solo cuenta para el bastón", () =>
            {
                var c = new CombatCourse(step: CourseStep.Defend, style: CourseStyle.Shield);
                c.Arm(ArmOutcome.Barrier);
                c.Arm(ArmOutcome.Barrier);
                c.Arm(ArmOutcome.Barrier);
                Comprobar.Expect(c.Step, CourseStep.Defend);
            });
            Comprobar.Test("F2 lo salta y ya no avanza", () =>
            {
                var c = new CombatCourse();
                c.Pick(CourseStyle.Shield);
                c.Skip();
                Comprobar.Expect(c.Over, Comprobar.IsTrue);
                Comprobar.Expect(c.Skipped, Comprobar.IsTrue);
                Comprobar.Expect(c.Hit(new CourseHit(target: false)), Comprobar.IsFalse);
            });
            Comprobar.Group("el armero", () =>
            {
                Comprobar.Test("durante el circuito cambiar es libre", () =>
                {
                    var c = new CombatCourse();
                    Comprobar.Expect((c.Pick(CourseStyle.Bow) is { } t11_ ? t11_.Take : default(CourseStyle)), Comprobar.IsNull);
                    (CourseStyle Give, CourseStyle Take)? r = c.Pick(CourseStyle.Staff);
                    Comprobar.Expect((r is { } t12_ ? t12_.Give : default(CourseStyle)), CourseStyle.Staff);
                    Comprobar.Expect((r is { } t13_ ? t13_.Take : default(CourseStyle)), CourseStyle.Bow);
                    Comprobar.Expect(c.Pick(CourseStyle.Shield), Comprobar.IsNotNull);
                    Comprobar.Expect(c.SwapUsed, Comprobar.IsFalse);
                    Comprobar.Expect(c.Pick(CourseStyle.Shield), Comprobar.IsNull, reason: "ya lo tienes");
                });
                Comprobar.Test("después del circuito, un solo cambio", () =>
                {
                    var c = new CombatCourse();
                    c.Pick(CourseStyle.Bow);
                    c.Skip();
                    Comprobar.Expect((c.Pick(CourseStyle.TwoHand) is { } t14_ ? t14_.Take : default(CourseStyle)), CourseStyle.Bow);
                    Comprobar.Expect(c.SwapUsed, Comprobar.IsTrue);
                    Comprobar.Expect(c.CanPick(CourseStyle.Bow), Comprobar.IsFalse);
                    Comprobar.Expect(c.Pick(CourseStyle.Bow), Comprobar.IsNull);
                });
                Comprobar.Test("un guardado viejo elige uno y cambia uno", () =>
                {
                    var c = CombatCourse.FromJson(null);
                    Comprobar.Expect(c.Legacy, Comprobar.IsTrue);
                    Comprobar.Expect(c.Active, Comprobar.IsFalse);
                    Comprobar.Expect((c.Pick(CourseStyle.Shield) is { } t15_ ? t15_.Take : default(CourseStyle)), Comprobar.IsNull);
                    Comprobar.Expect(c.SwapUsed, Comprobar.IsFalse);
                    Comprobar.Expect((c.Pick(CourseStyle.Staff) is { } t16_ ? t16_.Take : default(CourseStyle)), CourseStyle.Shield);
                    Comprobar.Expect(c.Pick(CourseStyle.Bow), Comprobar.IsNull);
                });
                Comprobar.Test("dos jugadores: cada uno el suyo, el armero no se agota", () =>
                {
                    var a = new CombatCourse();
                    a.Pick(CourseStyle.Bow);
                    var b = new CombatCourse();
                    b.Pick(CourseStyle.Bow);
                    Comprobar.Expect(a.Style, CourseStyle.Bow);
                    Comprobar.Expect(b.Style, CourseStyle.Bow);
                });
            });
            Comprobar.Test("JSON de ida y vuelta", () =>
            {
                var c = new CombatCourse();
                c.Pick(CourseStyle.Staff);
                c.Hit(new CourseHit(target: true, spell: true));
                var d = CombatCourse.FromJson(c.ToJson());
                Comprobar.Expect(d.Step, CourseStep.Attack);
                Comprobar.Expect(d.Style, CourseStyle.Staff);
                Comprobar.Expect(d.Active, Comprobar.IsTrue);
                var e = CombatCourse.FromJson((D.Also(new CombatCourse(), o17_ =>
                {
                    o17_.Pick(CourseStyle.Bow);
                    o17_.Skip();
                    o17_.Pick(CourseStyle.Shield);
                })).ToJson());
                Comprobar.Expect(e.Skipped, Comprobar.IsTrue);
                Comprobar.Expect(e.SwapUsed, Comprobar.IsTrue);
                Comprobar.Expect(e.Style, CourseStyle.Shield);
            });
            Comprobar.Test("una guía nueva sin combate no es un guardado viejo", () => { Comprobar.Expect(CombatCourse.FromJson(null, fresh: true).Active, Comprobar.IsTrue); });
            Comprobar.Test("cada paso tiene su tarjeta", () =>
            {
                foreach (var s in D.Build(new DartList<CourseStyle>(), l18_ =>
                {
                    l18_.Add(null);
                    l18_.AddAll(CourseStyle.Values);
                }))
                {
                    foreach (var st in CourseStep.Values)
                    {
                        (string Body, string Keys, string Title) card = new CombatCourse(step: st, style: s).Card();
                        Comprobar.Expect(card.Title, Comprobar.IsNotEmpty);
                        Comprobar.Expect(card.Keys, Comprobar.IsNotEmpty);
                    }
                }
            });
        });
    }
}
