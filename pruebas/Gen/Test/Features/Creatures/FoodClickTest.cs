// Traducido de test/features/creatures/food_click_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class FoodClickTestLib
{

    /// <summary>
    /// Distancia del viajero en [me] al borde de una criatura de un solo
    /// hueso en [at] con radio [r] (como `CreatureController._gapTo`).
    /// </summary>
    public static double _gap(Vector3 at, double r, Vector3 me)
    {
        return TrustRules.BodyGap(DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { at.X, at.Y, at.Z })), DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { r })), me);
    }

    /// <summary>
    /// Bayas o pez en la mano + salvaje cerca → se le da la comida, nunca se
    /// le pega (`criaturas.md` §17.10.4, queja del dueño 2026-12-12).
    /// </summary>
    public static void MainOf()
    {
        const string pez = "pez_trucha";
        Comprobar.Group("Qué se le da", () =>
        {
            Comprobar.Test("bayas y peces son comida; lo demás no", () =>
            {
                Comprobar.Expect(FoodClick.Of(Items.Baya), Food.Berries);
                Comprobar.Expect(FoodClick.Of(pez), Food.Fish);
                Comprobar.Expect(FoodClick.Of(null), Comprobar.IsNull);
                Comprobar.Expect(FoodClick.Of(Items.Palo), Comprobar.IsNull);
            });
        });
        Comprobar.Group("El clic no es de la pelea con comida en la mano", () =>
        {
            foreach (var held in DartList<string>.Of(new string[] { Items.Baya, pez }))
            {
                Comprobar.Test($"{held} fuera de pelea: da de comer", () =>
                {
                    Comprobar.Expect(FoodClick.Feeds(held, inFight: false), Comprobar.IsTrue);
                    // No es arma: aunque el combate mirara, no tiene tajo propio.
                    Comprobar.Expect(Weapons.Of(held).IsBow || Weapons.Of(held).IsCaster, Comprobar.IsFalse);
                });
                Comprobar.Test($"{held} en plena pelea: el clic sigue siendo de la pelea", () => { Comprobar.Expect(FoodClick.Feeds(held, inFight: true), Comprobar.IsFalse); });
            }
            Comprobar.Test("mano vacía o con otra cosa: la pelea decide como siempre", () =>
            {
                Comprobar.Expect(FoodClick.Feeds(null, inFight: false), Comprobar.IsFalse);
                Comprobar.Expect(FoodClick.Feeds(Items.Palo, inFight: false), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("A quién va la comida", () =>
        {
            Comprobar.Test("a pie: la salvaje de al lado, aunque la compañera ande cerca", () =>
            {
                var me = Vector3.Create(0.0, 0.1, 0.0);
                double wild = FoodClickTestLib._gap(Vector3.Create(1.2, 0.3, 0.0), 0.3, me);
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { wild, 6.5 }), companionDistance: 2.6), 0L, reason: "la salvaje está más cerca que la compañera");
                // La compañera más cerca que la salvaje se lleva la comida (§17.4).
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { 2.8 }), companionDistance: 1.0), -1L);
                // Nadie a tiro.
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { 9.0 })), Comprobar.IsNull);
            });
            Comprobar.Test("nadando junto a una acuática: se la da a ella", () =>
            {
                // El viajero flota con la cabeza fuera; la acuática nada debajo.
                var me = Vector3.Create(4.0, -0.05, 4.0);
                double fish = FoodClickTestLib._gap(Vector3.Create(5.1, -0.6, 4.2), 0.35, me);
                Comprobar.Expect(fish, Comprobar.LessThan(TrustRules.FeedReach));
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { fish })), 0L);
                Comprobar.Expect(FoodClick.Feeds(pez, inFight: false), Comprobar.IsTrue);
            });
            Comprobar.Test("montado en la compañera: va a la salvaje, no a la montura", () =>
            {
                // La montura está debajo (a 0,4 u del jinete); la salvaje a 1,8 u.
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { 1.8 }), companionDistance: 0.4, riding: true), 0L);
                // Sin salvaje a tiro, la montura sí la come.
                Comprobar.Expect(FoodClick.Target(new DartList<double>(), companionDistance: 0.4, riding: true), -1L);
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { 12.0 }), companionDistance: 0.4, riding: true), -1L);
                // Montado en el ave (sin compañera afuera): la salvaje.
                Comprobar.Expect(FoodClick.Target(DartList<double>.Of(new double[] { 2.5 }), riding: true), 0L);
            });
        });
        Comprobar.Group("Y sube la confianza", () =>
        {
            Comprobar.Test("bayas a una de tierra que las adora: más de medio corazón", () =>
            {
                var s = new TrustState();
                double gain = TrustRules.Feed(s, FoodClick.Of(Items.Baya), Food.Berries, calmWindow: true);
                Comprobar.Expect(gain, Comprobar.GreaterThan(0L));
                Comprobar.Expect(s.Value, gain);
                Comprobar.Expect(s.Hearts, Comprobar.GreaterThanOrEqualTo(1L));
            });
            Comprobar.Test("un pez a una acuática nadando: también sube", () =>
            {
                var s = new TrustState();
                double gain = TrustRules.Feed(s, FoodClick.Of(pez), Food.Fish);
                Comprobar.Expect(gain, Comprobar.GreaterThan(0L));
            });
        });
    }
}
