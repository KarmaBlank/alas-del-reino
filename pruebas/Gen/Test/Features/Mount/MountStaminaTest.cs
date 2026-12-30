// Traducido de test/features/mount/mount_stamina_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;


public partial class MountStaminaTestFlat : FlightWorld
{
    public const double R = 400.0;

    public double SeaRadius
    {
        get => R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class MountStaminaTestLib
{
    public const double Dt = 0.016666666666666666;

    /// <summary>
    /// Corre [seconds] s con Shift sostenido; el boost lo decide la estamina,
    /// como en `WorldGame._stepMountStamina`. Devuelve la rapidez final.
    /// </summary>
    public static double RideOf(MountStamina st, double seconds, double meal = 0.0)
    {
        var t = new FlightTuning();
        var p = new FlightPhysics(world: new MountStaminaTestFlat(), tuning: t, canFly: false);
        var s = new FlightState(position: Vector3.Create(0.0, MountStaminaTestFlat.R + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        for (long i = 0; i < D.Round((seconds / MountStaminaTestLib.Dt)); i++)
        {
            bool ok = st.Step(MountStaminaTestLib.Dt, wantsBoost: true, mealBonus: meal);
            p.Step(s, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: ok), MountStaminaTestLib.Dt);
        }
        return System.Math.Abs(s.Speed);
    }

    /// <summary>Vacía de verdad (boosteando hasta el final): la espera de 0,6 s corre.</summary>
    public static MountStamina Drained()
    {
        var st = new MountStamina();
        while (st.Step(MountStaminaTestLib.Dt, wantsBoost: true))
        {
        }
        return st;
    }

    public static double WalkSpeed(double seconds)
    {
        var t = new FlightTuning();
        var p = new FlightPhysics(world: new MountStaminaTestFlat(), tuning: t, canFly: false);
        var s = new FlightState(position: Vector3.Create(0.0, MountStaminaTestFlat.R + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        for (long i = 0; i < D.Round((seconds / MountStaminaTestLib.Dt)); i++)
        {
            p.Step(s, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0)), MountStaminaTestLib.Dt);
        }
        return System.Math.Abs(s.Speed);
    }

    public static void MainOf()
    {
        Comprobar.Group("Estamina de la montura (loop_criaturas.md §4.2)", () =>
        {
            Comprobar.Test("el boost gasta 25/s y se acaba en 4 s", () =>
            {
                var st = new MountStamina();
                for (long i = 0; i < 60; i++)
                {
                    Comprobar.Expect(st.Step(MountStaminaTestLib.Dt, wantsBoost: true), Comprobar.IsTrue);
                }
                Comprobar.Expect(st.Value, Comprobar.CloseTo(75L, 0.5));
                long steps = 0;
                while (st.Step(MountStaminaTestLib.Dt, wantsBoost: true))
                {
                    steps++;
                }
                Comprobar.Expect(steps, Comprobar.CloseTo(3L * 60L, 2L));
                Comprobar.Expect(st.Value, 0L);
                Comprobar.Expect(st.Exhausted, Comprobar.IsTrue);
                Comprobar.Expect(st.Step(MountStaminaTestLib.Dt, wantsBoost: true), Comprobar.IsFalse);
            });
            Comprobar.Test("sin estamina la montura va a su velocidad normal, sin frenarse", () =>
            {
                // Shift sostenido sin estamina (antes de que llegue a 20, ~2 s):
                // lo mismo que caminar sin Shift.
                double tired = MountStaminaTestLib.RideOf(MountStaminaTestLib.Drained(), 1.5);
                Comprobar.Expect(tired, Comprobar.CloseTo(MountStaminaTestLib.WalkSpeed(1.5), 1e-6));
                Comprobar.Expect(tired, Comprobar.GreaterThan(0L));
                // Con estamina, el galope es más rápido.
                Comprobar.Expect(MountStaminaTestLib.RideOf(new MountStamina(), 1.5), Comprobar.GreaterThan(tired * 1.2));
            });
            Comprobar.Test("se recarga sola tras 0,6 s y el boost vuelve recién con 20", () =>
            {
                var st = MountStaminaTestLib.Drained();
                for (long i = 0; i < 30; i++)
                {
                    st.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                }
                Comprobar.Expect(st.Value, 0L, reason: "todavía en la espera de 0,6 s");
                for (long i = 0; i < 60; i++)
                {
                    st.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                }
                Comprobar.Expect(st.Value, Comprobar.CloseTo(14L * (1.5 - 0.6), 0.5));
                Comprobar.Expect(st.Exhausted, Comprobar.IsTrue);
                Comprobar.Expect(st.Step(MountStaminaTestLib.Dt, wantsBoost: true), Comprobar.IsFalse);
                while (st.Value < MountStamina.ResumeAt)
                {
                    st.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                }
                Comprobar.Expect(st.Exhausted, Comprobar.IsFalse);
                Comprobar.Expect(st.Step(MountStaminaTestLib.Dt, wantsBoost: true), Comprobar.IsTrue);
            });
            Comprobar.Test("un bocado recarga 30 de golpe", () =>
            {
                var st = new MountStamina();
                st.Value = 5.0;
                st.Exhausted = true;
                st.Eat();
                Comprobar.Expect(st.Value, 35L);
                Comprobar.Expect(st.Exhausted, Comprobar.IsFalse);
                st.Eat();
                st.Eat();
                st.Eat();
                Comprobar.Expect(st.Value, MountStamina.Base);
            });
            Comprobar.Test("el plato de estamina sube la máxima y la recarga mientras dura", () =>
            {
                var meals = new CreatureMeals();
                meals.Mount.Eat(Dishes.All.FirstWhere((DishDef d) => d.Creature.Any((MealEffect e) => e.Kind == MealEffectKind.Stamina)), creature: true);
                double bonus = meals.MountStaminaBonus;
                Comprobar.Expect(bonus, Comprobar.GreaterThan(0L));
                var plain = new MountStamina();
                var fed = new MountStamina();
                plain.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                fed.Step(MountStaminaTestLib.Dt, wantsBoost: false, mealBonus: bonus);
                Comprobar.Expect(fed.Max, Comprobar.CloseTo(MountStamina.Base * (1L + bonus), 1e-9));
                Comprobar.Expect(fed.ArcScale, Comprobar.GreaterThan(1L));
                // Recarga: desde vacías, 3 s sin boost.
                while (plain.Step(MountStaminaTestLib.Dt, wantsBoost: true))
                {
                }
                while (fed.Step(MountStaminaTestLib.Dt, wantsBoost: true, mealBonus: bonus))
                {
                }
                for (long i = 0; i < 180; i++)
                {
                    plain.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                    fed.Step(MountStaminaTestLib.Dt, wantsBoost: false, mealBonus: bonus);
                }
                Comprobar.Expect(fed.Value, Comprobar.CloseTo(plain.Value * (1L + bonus), 0.5));
                // Dura más el boost: con la máxima llena.
                fed.Fill();
                double secs = 0.0;
                while (fed.Step(MountStaminaTestLib.Dt, wantsBoost: true, mealBonus: bonus))
                {
                    secs += MountStaminaTestLib.Dt;
                }
                Comprobar.Expect(secs, Comprobar.GreaterThan(4L * (1L + bonus) - 0.1));
                // Al terminar el efecto, lo que sobra baja con fundido, no de golpe.
                fed.Fill();
                double before = fed.Value;
                fed.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                Comprobar.Expect(fed.Value, Comprobar.LessThan(before));
                Comprobar.Expect(fed.Value, Comprobar.GreaterThan(MountStamina.Base));
                for (long i = 0; i < 120; i++)
                {
                    fed.Step(MountStaminaTestLib.Dt, wantsBoost: false);
                }
                Comprobar.Expect(fed.Value, MountStamina.Base);
            });
            Comprobar.Test("el equipo: máxima, gasto y recarga", () =>
            {
                var g = new Gear();
                g.Equip(GearItems.AmuletoSaciedad, GearBody.Bird);
                var fx = g.Effects;
                Comprobar.Expect(fx.StaminaRegen, 1.25);
                var st = MountStaminaTestLib.Drained();
                var gear = new StaminaGear(regen: fx.StaminaRegen);
                for (long i = 0; i < 60L + 36L; i++)
                {
                    st.Step(MountStaminaTestLib.Dt, wantsBoost: false, gear: gear);
                }
                Comprobar.Expect(st.Value, Comprobar.CloseTo(14L * 1.25, 1L));
            });
        });
    }
}
