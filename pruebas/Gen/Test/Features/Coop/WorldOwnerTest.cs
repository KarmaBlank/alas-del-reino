// Traducido de test/features/coop/world_owner_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Coop;

public static partial class WorldOwnerTestLib
{

    public static void MainOf()
    {
        WorldGate gate = default;
        WorldOwner owner = default;
        DartList<string> disk = default;
        string world = default;
        void save()
        {
            if (owner.Mine)
            {
                disk.Add(world);
            }
        }
        Comprobar.SetUp(() =>
        {
            gate = new WorldGate();
            disk = new DartList<string>();
            world = "mío";
            owner = new WorldOwner(gate, save);
        });
        Comprobar.Test("misma semilla: guarda lo propio al entrar y nunca lo del amigo", () =>
        {
            gate.EnterAsGuest(42L);
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío" }));
            world = "del amigo";
            save();
            // en la sala
            save();
            // ya afuera, jugando solo ahí
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío" }));
        });
        Comprobar.Test("otra semilla: el mundo de la sala tampoco se escribe", () =>
        {
            gate.EnterAsGuest(7L);
            owner.Loaded(7L);
            world = "del amigo";
            save();
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío" }));
            // Al cargar uno propio vuelve a guardar.
            owner.Loaded(42L);
            world = "mío, más tarde";
            save();
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío", "mío, más tarde" }));
        });
        Comprobar.Test("si no se llega a entrar, se sigue guardando", () =>
        {
            gate.EnterAsGuest(7L);
            gate.Cancel();
            save();
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío", "mío" }));
        });
        Comprobar.Test("fallar al entrar a otra sala no hace propio el mundo de un amigo", () =>
        {
            gate.EnterAsGuest(7L);
            owner.Loaded(7L);
            world = "del amigo";
            gate.EnterAsGuest(9L);
            gate.Cancel();
            save();
            Comprobar.Expect(disk, DartList<string>.Of(new string[] { "mío" }));
            Comprobar.Expect(gate.IsGuestWorld(7L), Comprobar.IsTrue);
        });
    }
}
