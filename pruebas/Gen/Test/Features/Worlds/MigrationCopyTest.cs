// Traducido de test/features/worlds/migration_copy_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Worlds;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;

public static partial class MigrationCopyTestLib
{

    /// <summary>
    /// La migración contra una COPIA de una partida real (`mundos.md` §3):
    /// `ALAS_MIGRACION_COPIA=1` y `APPDATA` apuntando a la carpeta que tiene
    /// la copia de `alas_del_reino`. Sin eso, no corre.
    /// </summary>
    public static void MainOf()
    {
        bool on = DartPlatform.Environment["ALAS_MIGRACION_COPIA"] == "1";
        Comprobar.Test("la partida de siempre queda como «Mi primer mundo», intacta", () =>
        {
            var root = new DartDirectory(SavePaths.Root);
            DartMap<string, string> hashes()
            {
                return D.Build(new DartMap<string, string>(), l1_ =>
                {
                    foreach (var e in root.ListSync(recursive: true))
                    {
                        if ((e is DartFile) && (!DartString.EndsWith(((DartFile)e).Path, "mundos.json")) && (!DartString.EndsWith(((DartFile)e).Path, "mundos.json.tmp")))
                        {
                            l1_[((DartFile)e).Path] = D.Base64.Encode(((DartFile)e).ReadAsBytesSync());
                        }
                    }
                });
            }
            var before = hashes();
            Comprobar.Expect(before, Comprobar.IsNotEmpty);
            Worlds.Choose(new DartList<string>());
            Worlds.Choose(new DartList<string>());
            Comprobar.Expect(hashes(), before, reason: "no se movió ni cambió nada");
            Comprobar.Expect(Worlds.Current.Name, "Mi primer mundo");
            Comprobar.Expect(Worlds.Current.Seed, 42L);
            Comprobar.Expect(SavePaths.World, root.Path);
            Comprobar.Expect(Worlds.List.Worlds, Comprobar.HasLength(1L));
            Comprobar.Expect(new CreatureStore().ModeOf(42L), CodexMode.Classic, reason: "el Códice clásico de siempre");
            var j = D.AsMap<object, object>(D.JsonDecode(new DartFile($"{root.Path}{DartPlatform.PathSeparator}mundos.json").ReadAsStringSync()));
            Comprobar.Expect((D.AsMap<object, object>((D.AsList<object>(j["mundos"])).Single))["carpeta"], "");
        }, skip: on ? (object)(false) : (object)("solo con ALAS_MIGRACION_COPIA=1"));
    }
}
