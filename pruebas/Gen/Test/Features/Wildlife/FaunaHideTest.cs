// Traducido de test/features/wildlife/fauna_hide_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;


public partial class FaunaHideTestFlat : AnimalGround
{

    public double FloorRadius(Vector3 d)
    {
        return 100.0;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }
}
public static partial class FaunaHideTestLib
{

    /// <summary>`pesca_y_cocina.md` §13.3.1: detrás de algo, solo te oye de cerca.</summary>
    public static void MainOf()
    {
        AnimalState after(bool hidden)
        {
            var a = new AnimalAgent(id: 1L, def: Animals.Deer, home: Vector3.Create(0.0, 100.0, 0.0), size: 1.0, seed: 8L);
            // Caminando (2 u/s) a 0,8 de su alerta.
            var player = Vector3.Create(Animals.Deer.Alert * 0.8, 100.0, 0.0);
            for (long i = 0; i < 60; i++)
            {
                a.Step((double)1L / 60L, player, 2.0, new FaunaHideTestFlat(), playerHidden: hidden);
            }
            return a.State;
        }
        Comprobar.Test("a la vista se alerta; escondido sigue comiendo", () =>
        {
            Comprobar.Expect(after(false), Comprobar.IsIn(DartList<AnimalState>.Of(new AnimalState[] { AnimalState.Alert, AnimalState.Flee })));
            Comprobar.Expect(after(true), Comprobar.IsNot(AnimalState.Alert));
            Comprobar.Expect(after(true), Comprobar.IsNot(AnimalState.Flee));
        });
    }
}
