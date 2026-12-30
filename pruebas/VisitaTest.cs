#nullable disable
using System.IO;
using System.Linq;
using Worldloom.Features.Camp.Data;
using Worldloom.Features.Coop.Domain;
using Worldloom.Features.Creatures.Data;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Worlds.Data;
using Worldloom.Features.Worlds.Domain;
using Path = System.IO.Path;
namespace Worldloom.Test.Features.Coop;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;

/// <summary>Lo del invitado va por mundo (`coop.md` §9.2).</summary>
public static class VisitaTestLib
{
    static readonly string A = new('a', 32), B = new('b', 32);

    public static void MainOf()
    {
        string root = null;
        // Lo que hace la página del juego: leer al montarse, guardar al soltarse.
        long wood = 0; string recipe = null;
        void load()
        {
            var d = new CampStore().LoadPlayer();
            wood = d is null ? 0 : D.ToInt(D.Num(d["madera"]));
            recipe = d?["receta"] as string;
        }
        void save() => new CampStore().SavePlayer(new DartMap<string, object> { { "madera", wood }, { "receta", recipe } });
        void page() { if (Worlds.Page.Value is null) save(); else load(); }
        async Task pump(Task t)
        {
            while (!t.IsCompleted) { SchedulerBinding.Instance.AfterFrame(new DartDuration()); await Task.Delay(1); }
            await t;
        }
        Task visit(string id, long seed) => pump(Worlds.Visit(new WorldVisit(id, seed, CodexMode.Planet)));
        Task home() => pump(Worlds.Open(Worlds.Current.Id, again: true));

        Comprobar.SetUp(() =>
        {
            root = Path.Combine(Path.GetTempPath(), "wl_visita_" + System.Guid.NewGuid().ToString("N"));
            DartPlatform.Environment["APPDATA"] = root;
            Worlds.Choose(new DartList<string>());
            Worlds.Page.AddListener(page);
            load();
        });
        Comprobar.TearDown(() =>
        {
            Worlds.Page.RemoveListener(page);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        });

        Comprobar.Test("llega sin nada, al volver encuentra lo que dejó y lo propio queda intacto", async () =>
        {
            wood = 40; recipe = "horno";
            await visit(A, 42);
            Comprobar.Expect(wood, 0L);
            Comprobar.Expect(recipe, null);
            wood = 7;
            await home();
            Comprobar.Expect(wood, 40L);
            Comprobar.Expect(recipe, "horno");
            wood = 41;
            await visit(A, 42);
            Comprobar.Expect(wood, 7L);
            await home();
            Comprobar.Expect(wood, 41L);
        });
        Comprobar.Test("dos amigos con la misma semilla no se mezclan, ni pasando de uno a otro", async () =>
        {
            await visit(A, 42); wood = 3;
            await visit(B, 42);
            Comprobar.Expect(wood, 0L);
            wood = 5;
            await visit(A, 42);
            Comprobar.Expect(wood, 3L);
            await home();
            Comprobar.Expect(wood, 0L);
        });
        Comprobar.Test("si el juego se corta de visita, arranca en el mundo propio con lo suyo, y lo guardado allá sigue", async () =>
        {
            wood = 40;
            await visit(A, 42);
            wood = 9; save();
            // Se cortó: nadie desmontó nada. Otro arranque.
            Worlds.Choose(new DartList<string>());
            Comprobar.Expect(Worlds.Visiting, null);
            load();
            Comprobar.Expect(wood, 40L);
            await visit(A, 42);
            Comprobar.Expect(wood, 9L);
        });
        Comprobar.Test("las criaturas también son de cada mundo, con la misma semilla", async () =>
        {
            void put(string id) => new CreatureStore().Save(42, new Codex(), new CompanionParty(), new DartSet<string> { id });
            List<string> tamed() => new CreatureStore().Load(42).Item3.ToList();
            put("mia");
            await visit(A, 42);
            Comprobar.Expect(tamed().Count, 0);
            put("de_alla");
            await home();
            Comprobar.Expect(string.Join(",", tamed()), "mia");
            await visit(A, 42);
            Comprobar.Expect(string.Join(",", tamed()), "de_alla");
        });
        Comprobar.Test("un mundo viejo recibe su identificador al abrirse y lo conserva", async () =>
        {
            var id = Worlds.Identity;
            Comprobar.Expect(WorldIdentity.IsValid(id), true);
            Worlds.Choose(new DartList<string>());
            Comprobar.Expect(Worlds.Identity, id);
            await visit(A, 42);
            Comprobar.Expect(Worlds.Identity, null);
            await home();
            Comprobar.Expect(Worlds.Identity, id);
            var other = Worlds.Create("Otro", 42);
            await pump(Worlds.Open(other.Id));
            Comprobar.Expect(WorldIdentity.IsValid(Worlds.Identity) && Worlds.Identity != id, true);
        });
        Comprobar.Test("un identificador ilegible se repone; si no se puede guardar, no hay", () =>
        {
            var f = Path.Combine(root, "x"); Directory.CreateDirectory(f);
            File.WriteAllText(Path.Combine(f, WorldIdentityStore.FileName), "{\"id\":\"../../otro\"}");
            var id = WorldIdentityStore.Ensure(f);
            Comprobar.Expect(WorldIdentity.IsValid(id), true);
            Comprobar.Expect(WorldIdentityStore.Ensure(f), id);
            // La carpeta es un archivo: no se puede escribir ahí.
            Comprobar.Expect(WorldIdentityStore.Ensure(Path.Combine(f, WorldIdentityStore.FileName)), null);
            Comprobar.Expect(WorldIdentityStore.Ensure(null), null);
        });
        Comprobar.Test("lo que llega por la red no se usa en una ruta si no tiene la forma exacta", () =>
        {
            foreach (var bad in new[] { null, "", "..", new string('a', 31), new string('a', 33), new string('A', 32), new string('a', 32) + "\n", new string('a', 31) + "\n", new string('a', 31) + "/", "../" + new string('a', 29), new string('a', 31) + "é", new string('a', 31) + "٣" })
            {
                Comprobar.Expect(WorldIdentity.IsValid(bad), false);
                var threw = false;
                try { SavePaths.UseVisit(bad); } catch (System.ArgumentException) { threw = true; }
                Comprobar.Expect(threw, true);
            }
            Comprobar.Expect(SavePaths.World, SavePaths.Root);
            var made = Enumerable.Range(0, 200).Select(_ => WorldIdentity.New()).ToList();
            Comprobar.Expect(made.All(WorldIdentity.IsValid) && made.Distinct().Count() == 200, true);
        });

        Task<CoopSession> host(MemoryHub hub, string id) => CoopSession.Host(hub.Transport(), name: "Ana", birdSeed: 1, planetSeed: 42, worldTime: () => 0, worldId: id);
        Comprobar.Test("el saludo lleva el identificador", async () =>
        {
            var hub = new MemoryHub();
            var h = await host(hub, A);
            var g = await CoopSession.Join(hub.Transport(), h.Code, name: "Beto", birdSeed: 2);
            Comprobar.Expect(g.WorldId, A);
            Comprobar.Expect(g.Closed, false);
            await h.Leave();
            await Comprobar.PumpEventQueue();
            Comprobar.Expect(g.Closed, true);
        });
        Comprobar.Test("sin identificador, o con uno raro, no se entra y se pide actualizar", async () =>
        {
            foreach (var id in new[] { null, "../../partidas/m1" })
            {
                var hub = new MemoryHub();
                var h = await host(hub, id);
                string why = null;
                try { await CoopSession.Join(hub.Transport(), h.Code, name: "Beto", birdSeed: 2); } catch (CoopException e) { why = e.Message; }
                Comprobar.Expect(why, CoopSessionLib.NoWorldId);
                await Comprobar.PumpEventQueue();
                Comprobar.Expect(h.Players.IsEmpty, true);
            }
        });
    }
}
