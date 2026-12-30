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
        Comprobar.Test("montada de visita, ninguna parte escribe ni antes de cargar el planeta", () =>
        {
            gate = new WorldGate();
            gate.EnterAsGuest(7L);
            owner = new WorldOwner(gate, save);
            save();
            owner.Loaded(7L);
            save();
            Comprobar.Expect(disk, Comprobar.IsEmpty);
            Comprobar.Expect(gate.IsGuestWorld(7L), Comprobar.IsTrue);
        });
    }
}
