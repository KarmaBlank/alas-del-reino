// Traducido de test/features/player/hunger_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HungerTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("hambre suave (progresion_y_automatizacion.md §3.1)", () =>
        {
            Comprobar.Test("llena dura ~2 días caminando; corriendo, la mitad", () =>
            {
                var h = new PlayerHunger();
                h.Step(PlayerHunger.Day, HungerPace.Rest);
                Comprobar.Expect(h.Fraction, Comprobar.CloseTo(0.5, 1e-6));
                h.Step(PlayerHunger.Day * 0.999, HungerPace.Rest);
                Comprobar.Expect(h.Starving, Comprobar.IsFalse);
                var r = new PlayerHunger();
                r.Step(PlayerHunger.Day, HungerPace.Run);
                Comprobar.Expect(r.Starving, Comprobar.IsTrue);
                var f = new PlayerHunger();
                f.Step(PlayerHunger.Day * 0.5, HungerPace.Fight);
                Comprobar.Expect(f.Fraction, Comprobar.CloseTo(1L - 0.625, 1e-6));
            });
            Comprobar.Test("nunca baja de 0 ni pasa de lleno", () =>
            {
                var h = new PlayerHunger();
                h.Step(PlayerHunger.Day * 10L, HungerPace.Swim);
                Comprobar.Expect(h.Value, 0L);
                h.Eat(500.0);
                Comprobar.Expect(h.Value, PlayerHunger.Max);
            });
            Comprobar.Test("lo cocinado llena más que lo crudo", () =>
            {
                var raw = new PlayerHunger();
                raw.Value = 0.0;
                raw.EatRaw();
                var dish = new PlayerHunger();
                dish.Value = 0.0;
                dish.EatDish(1.0);
                Comprobar.Expect(dish.Value, Comprobar.GreaterThan(raw.Value * 3L));
            });
            Comprobar.Test("con hambre la vida no se regenera, pero tampoco baja", () =>
            {
                var hp = new Health();
                hp.Hurt(30.0);
                double before = hp.Value;
                hp.NoRegen = true;
                hp.Step(60.0);
                Comprobar.Expect(hp.Value, before);
                hp.NoRegen = false;
                hp.Step(60.0);
                Comprobar.Expect(hp.Value, Comprobar.GreaterThan(before));
            });
            Comprobar.Test("se guarda y vuelve; sin dato, llena", () =>
            {
                var h = new PlayerHunger();
                h.Value = 42.123;
                var back = new PlayerHunger();
                back.Load(h.ToJson());
                Comprobar.Expect(back.Value, Comprobar.CloseTo(42.12, 1e-9));
                Comprobar.Expect((D.Also(new PlayerHunger(), o1_ => { o1_.Load(null); })).Value, PlayerHunger.Max);
            });
        });
    }
}
