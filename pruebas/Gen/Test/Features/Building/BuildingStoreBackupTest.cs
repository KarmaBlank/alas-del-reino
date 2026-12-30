// Traducido de test/features/building/building_store_backup_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;

public static partial class BuildingStoreBackupTestLib
{

    /// <summary>
    /// Respaldo antes de migrar un mundo de antes de v3
    /// (`construccion_v3.md` §9).
    /// </summary>
    public static void MainOf()
    {
        DartDirectory root = default;
        Comprobar.SetUp(() => root = DartDirectory.SystemTemp.CreateTempSync("obra_bak"));
        Comprobar.TearDown(() => { root.DeleteSync(recursive: true); });
        DartFile world()
        {
            return new DartFile(DartList<string>.Of(new string[] { root.Path, "mundos", "7", "bases.json" }).Join(DartPlatform.PathSeparator));
        }
        DartFile bak()
        {
            return new DartFile($"{world().Path}.pre_v3.bak");
        }
        Comprobar.Test("un mundo de antes de v3 se copia tal cual antes de migrarse", () =>
        {
            var old = D.JsonEncode(new DartMap<string, object> { { "v", 2L }, { "bases", new DartList<object>() } });
            var o1_ = world();
            o1_.Parent.CreateSync(recursive: true);
            o1_.WriteAsStringSync(old);
            var d = new BuildingStore(root: root).LoadWorld(7L);
            Comprobar.Expect(d, Comprobar.IsNotNull);
            Comprobar.Expect(bak().ReadAsStringSync(), old);
            // Guardar el mundo migrado no toca el respaldo, y cargar otra vez
            // (ya en v3) no lo pisa.
            new BuildingStore(root: root).SaveWorld(7L, new DartMap<string, object> { { "v", BuildState.FormatVersion }, { "bases", new DartList<object>() } });
            new BuildingStore(root: root).LoadWorld(7L);
            Comprobar.Expect(bak().ReadAsStringSync(), old);
        });
        Comprobar.Test("sin versión también es de antes; uno de v3 no se respalda", () =>
        {
            var o2_ = world();
            o2_.Parent.CreateSync(recursive: true);
            o2_.WriteAsStringSync(D.JsonEncode(new DartMap<string, DartList<object>> { { "bases", new DartList<object>() } }));
            new BuildingStore(root: root).LoadWorld(7L);
            Comprobar.Expect(bak().ExistsSync(), Comprobar.IsTrue);
            bak().DeleteSync();
            world().WriteAsStringSync(D.JsonEncode(new DartMap<string, object> { { "v", BuildState.FormatVersion }, { "bases", new DartList<object>() } }));
            new BuildingStore(root: root).LoadWorld(7L);
            Comprobar.Expect(bak().ExistsSync(), Comprobar.IsFalse);
        });
    }
}
