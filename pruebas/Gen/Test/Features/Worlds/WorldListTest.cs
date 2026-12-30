// Traducido de test/features/worlds/world_list_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Worlds;

public static partial class WorldListTestLib
{

    /// <summary>
    /// `mundos.md` (dueño, 2026-12-15): «un mundo que empiece desde cero» sin
    /// perder el suyo.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("la lista nueva es «Mi primer mundo» en la raíz, semilla 42", () =>
        {
            var l = WorldList.Initial();
            Comprobar.Expect(l.Worlds, Comprobar.HasLength(1L));
            var w = ((WorldEntry)(object)l.Worlds.Single);
            Comprobar.Expect(w.Name, "Mi primer mundo");
            Comprobar.Expect(w.Seed, 42L);
            Comprobar.Expect(w.Folder, Comprobar.IsEmpty);
            Comprobar.Expect(l.Last.Id, WorldList.FirstId);
        });
        Comprobar.Test("un mundo nuevo tiene su carpeta propia y queda primero al jugarlo", () =>
        {
            var l = WorldList.Initial();
            var t = new DartDateTime(2099L, 1L, 1L);
            var w = l.Create("  Prueba  ", 1234L, now: t);
            Comprobar.Expect(w.Name, "Prueba");
            Comprobar.Expect(w.Folder, w.Id);
            Comprobar.Expect(w.Folder, Comprobar.IsNotEmpty);
            var w2 = l.Create("", 99L, now: t);
            Comprobar.Expect(w2.Id, Comprobar.IsNot(w.Id));
            Comprobar.Expect(w2.Name, "Mundo 3");
            l.Played(w.Id, now: t.Add(new DartDuration(hours: 1L)));
            Comprobar.Expect(((WorldEntry)(object)l.Sorted.First).Id, w.Id);
            Comprobar.Expect(l.Last.Id, w.Id);
        });
        Comprobar.Test("ida y vuelta por JSON; la partida de la raíz nunca se pierde", () =>
        {
            var l = WorldList.Initial();
            l.Create("Otro", 7L);
            var back = WorldList.FromJson(l.ToJson());
            Comprobar.Expect(back.Worlds.Map((WorldEntry w) => (w.Id, w.Seed, w.Folder)), l.Worlds.Map((WorldEntry w) => (w.Id, w.Seed, w.Folder)));
            var sinRaiz = WorldList.FromJson(new DartMap<string, DartList<DartMap<string, object>>>
            {
                { "mundos", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    new DartMap<string, object> { { "id", "x" }, { "nombre", "X" }, { "semilla", 5L }, { "carpeta", "x" } },
                }) },
            });
            Comprobar.Expect(sinRaiz.Worlds.Any((WorldEntry w) => DartString.IsEmpty(w.Folder)), Comprobar.IsTrue);
            Comprobar.Expect(((WorldEntry)(object)WorldList.FromJson("basura").Worlds.Single).Seed, 42L);
        });
        Comprobar.Test("semillas al azar positivas y < 2³⁰", () =>
        {
            for (long i = 0; i < 200; i++)
            {
                long s = WorldList.RandomSeed();
                Comprobar.Expect(s, Comprobar.InInclusiveRange(0L, (D.Shl(1L, 30)) - 1L));
            }
        });
        Comprobar.Test("la migración crea la lista una vez y no toca nada más", () =>
        {
            var dir = DartDirectory.SystemTemp.CreateTempSync("mundos_");
            try
            {
                var f = new DartFile($"{dir.Path}{DartPlatform.PathSeparator}mundos.json");
                var store = new WorldStore(file: f);
                var first = store.Load();
                Comprobar.Expect(f.ExistsSync(), Comprobar.IsTrue);
                var text = f.ReadAsStringSync();
                var again = store.Load();
                Comprobar.Expect(f.ReadAsStringSync(), text);
                Comprobar.Expect(((WorldEntry)(object)again.Worlds.Single).Id, ((WorldEntry)(object)first.Worlds.Single).Id);
                // Una lista ilegible no se pisa.
                f.WriteAsStringSync("{no es json");
                store.Load();
                Comprobar.Expect(f.ReadAsStringSync(), "{no es json");
            }
            finally
            {
                dir.DeleteSync(recursive: true);
            }
        });
    }
}
