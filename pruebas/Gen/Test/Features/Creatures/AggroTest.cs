// Traducido de test/features/creatures/aggro_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AggroTestLib
{

    /// <summary>`criaturas.md` §5.2.1: vista más corta, esconderse y territorio.</summary>
    public static void MainOf()
    {
        CreatureBrain brain(Temperament t, Vector3 home = null)
        {
            return new CreatureBrain(temperament: t, active: ActiveTime.Day, home: home ?? new Vector3(default(Vector3.CtorZero)), size: 1.0, seed: 3L);
        }
        var fwd = Vector3.Create(0.0, 0.0, 1.0);
        PlayerSighting at(double z, PlayerMotion m, bool hidden = false)
        {
            return new PlayerSighting(position: Vector3.Create(0.0, 0.0, z), motion: m, hidden: hidden);
        }
        Comprobar.Test("la vista llega a 20 u de día (antes 35) y 10 de noche", () =>
        {
            Comprobar.Expect(CreatureBrain.Perceives(at(18.0, PlayerMotion.Still), new Vector3(default(Vector3.CtorZero)), fwd), Comprobar.IsTrue);
            Comprobar.Expect(CreatureBrain.Perceives(at(25.0, PlayerMotion.Still), new Vector3(default(Vector3.CtorZero)), fwd), Comprobar.IsFalse);
            Comprobar.Expect(CreatureBrain.Perceives(at(12.0, PlayerMotion.Still), new Vector3(default(Vector3.CtorZero)), fwd, nightness: 1.0), Comprobar.IsFalse);
        });
        Comprobar.Test("escondido no te ve; solo te oye de cerca", () =>
        {
            var open = at(8.0, PlayerMotion.Walking);
            var behind = at(8.0, PlayerMotion.Walking, hidden: true);
            Comprobar.Expect(CreatureBrain.Perceives(open, new Vector3(default(Vector3.CtorZero)), fwd), Comprobar.IsTrue);
            Comprobar.Expect(CreatureBrain.Perceives(behind, new Vector3(default(Vector3.CtorZero)), fwd), Comprobar.IsFalse);
            // Corriendo a 5 u se oye aunque estés detrás de algo.
            Comprobar.Expect(CreatureBrain.Perceives(at(5.0, PlayerMotion.Running, hidden: true), new Vector3(default(Vector3.CtorZero)), fwd), Comprobar.IsTrue);
        });
        Comprobar.Test("la territorial solo advierte si irrumpes a menos de 6 u", () =>
        {
            var far = brain(Temperament.Territorial);
            far.Decide(0.1, new Vector3(default(Vector3.CtorZero)), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[] { at(8.0, PlayerMotion.Running) }));
            Comprobar.Expect(far.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Warn), reason: "antes: a 10 u");
            var near = brain(Temperament.Territorial);
            near.Decide(0.1, new Vector3(default(Vector3.CtorZero)), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[] { at(5.0, PlayerMotion.Running) }));
            Comprobar.Expect(near.State, BrainStateOfCreatureBrain.Warn);
        });
        Comprobar.Test("fuera de su territorio no advierte ni te sigue", () =>
        {
            // Su hogar queda a 40 u: el jugador (a 5 u de ella) está fuera.
            var b = brain(Temperament.Territorial, home: Vector3.Create(0.0, 0.0, -40.0));
            Comprobar.Expect(b.Territory, 30L);
            b.Decide(0.1, Vector3.Create(0.0, 0.0, -12.0), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[]
            {
                new PlayerSighting(position: Vector3.Create(0.0, 0.0, -7.0), motion: PlayerMotion.Running),
            }));
            Comprobar.Expect(b.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Warn));
            var c = brain(Temperament.Curious, home: Vector3.Create(0.0, 0.0, -40.0));
            c.Decide(0.1, Vector3.Create(0.0, 0.0, -12.0), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[]
            {
                new PlayerSighting(position: Vector3.Create(0.0, 0.0, -5.0), motion: PlayerMotion.Walking),
            }));
            Comprobar.Expect(c.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Curious));
        });
        Comprobar.Test("si te escondes durante la advertencia, se calma", () =>
        {
            var b = brain(Temperament.Territorial);
            b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[] { at(5.0, PlayerMotion.Running) }));
            Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Warn);
            b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), fwd, DartList<PlayerSighting>.Of(new PlayerSighting[] { at(7.0, PlayerMotion.Still, hidden: true) }));
            Comprobar.Expect(b.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Warn));
            Comprobar.Expect(b.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Flee));
        });
        Comprobar.Test("si se salió de su territorio, vuelve a casa", () =>
        {
            var b = brain(Temperament.Curious);
            var pos = Vector3.Create(0.0, 0.0, 45.0);
            b.Decide(0.1, pos, fwd, DartList<PlayerSighting>.Of(new PlayerSighting[] { at(80.0, PlayerMotion.Still) }));
            Comprobar.Expect(b.State, BrainStateOfCreatureBrain.Wander);
            var home = (new Vector3(default(Vector3.CtorZero)) - pos);
            home.Normalize();
            Comprobar.Expect(b.DesiredVelocity.Normalized().Dot(home), Comprobar.GreaterThan(0.99));
        });
        Comprobar.Group("Línea de vista", () =>
        {
            const double r = 100.0;
            double flat(Vector3 d)
            {
                return r;
            }
            bool none(Vector3 p)
            {
                return false;
            }
            var eye = Vector3.Create(0.0, r + 1L, 0.0);
            var me = Vector3.Create(10.0, r + 1L, 0.0);
            Comprobar.Test("en campo abierto se ve", () =>
            {
                Comprobar.Expect(SightLine.Hidden(eye, me, surfaceRadius: flat, blocked: none), Comprobar.IsFalse);
            });
            Comprobar.Test("una loma en medio tapa", () =>
            {
                double hill(Vector3 d)
                {
                    return ((d.X / d.Y) > 0.03 && (d.X / d.Y) < 0.07) ? r + 3L : r;
                }
                Comprobar.Expect(SightLine.Hidden(eye, me, surfaceRadius: hill, blocked: none), Comprobar.IsTrue);
            });
            Comprobar.Test("un tronco en medio tapa", () =>
            {
                bool trunk(Vector3 p)
                {
                    return System.Math.Abs((p.X - 5L)) < 0.3 && System.Math.Abs(p.Z) < 0.3;
                }
                Comprobar.Expect(SightLine.Hidden(eye, me, surfaceRadius: flat, blocked: trunk), Comprobar.IsTrue);
            });
        });
    }
}
