// Traducido de test/features/inventory/loot_feed_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Inventory;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class LootFeedTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("el mismo objeto seguido se suma en vez de duplicarse", () =>
        {
            var f = new LootFeed();
            f.Add("madera", 3L, 3L, 0.0);
            f.Add("madera", 2L, 5L, 1.0);
            Comprobar.Expect(f.Entries, Comprobar.HasLength(1L));
            Comprobar.Expect(((LootEntry)(object)f.Entries.Single).Amount, 5L);
            Comprobar.Expect(((LootEntry)(object)f.Entries.Single).Total, 5L);
            Comprobar.Expect(LootFeed.Pulse(((LootEntry)(object)f.Entries.Single), 1.1), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("entra con fundido, se queda unos 3 s y se va con fundido", () =>
        {
            var f = new LootFeed();
            f.Add("piedra", 1L, 1L, 0.0);
            var e = ((LootEntry)(object)f.Entries.Single);
            Comprobar.Expect(LootFeed.Alpha(e, 0.0), 0L);
            Comprobar.Expect(LootFeed.Alpha(e, 0.1), Comprobar.InExclusiveRange(0L, 1L));
            Comprobar.Expect(LootFeed.Alpha(e, 1.0), 1L);
            Comprobar.Expect(f.Step(3.0), Comprobar.IsTrue);
            Comprobar.Expect(e.Leaving, -1L);
            f.Step(3.3);
            // pasó 0,25 + 3 s
            Comprobar.Expect(e.Leaving, 3.3);
            Comprobar.Expect(LootFeed.Alpha(e, 3.5), Comprobar.InExclusiveRange(0L, 1L));
            Comprobar.Expect(f.Step(3.8), Comprobar.IsFalse);
        });
        Comprobar.Test("sumarle algo reinicia sus 3 s", () =>
        {
            var f = new LootFeed();
            f.Add("madera", 1L, 1L, 0.0);
            f.Step(3.0);
            f.Add("madera", 1L, 2L, 3.0);
            f.Step(5.0);
            Comprobar.Expect(((LootEntry)(object)f.Entries.Single).Leaving, -1L);
        });
        Comprobar.Test("como máximo 5: el más viejo se va rápido", () =>
        {
            var f = new LootFeed();
            for (long i = 0; i < 6; i++)
            {
                f.Add($"o{i}", 1L, 1L, i * 0.01);
            }
            var active = f.Entries.Where((LootEntry e) => e.Leaving < 0L).ToList();
            Comprobar.Expect(active, Comprobar.HasLength(5L));
            Comprobar.Expect(((LootEntry)(object)f.Entries.First).Id, "o0");
            Comprobar.Expect(((LootEntry)(object)f.Entries.First).OutTime, LootFeed.Evict);
            f.Step(0.3);
            Comprobar.Expect(f.Entries.Map((System.Func<LootEntry, string>)((LootEntry e) => e.Id)), Comprobar.IsNot(Comprobar.Contains("o0")));
        });
        Comprobar.Test("un objeto que ya se está yendo no se suma: nace otro", () =>
        {
            var f = new LootFeed();
            f.Add("madera", 1L, 1L, 0.0);
            f.Step(3.3);
            f.Add("madera", 2L, 3L, 3.31);
            Comprobar.Expect(f.Entries, Comprobar.HasLength(2L));
        });
        Comprobar.Test("la mochila avisa lo que entra (y solo lo que cupo)", () =>
        {
            var got = new DartMap<string, long>();
            var inv = new Inventory(size: Inventory.HotbarSize + 1);
            inv.OnGained = (string id, long n) => { got[id] = (got.Get(id) ?? 0) + n; };
            long cap = Items.Of("madera").Stack * inv.Size;
            Comprobar.Expect(inv.Add("madera", cap + 4), 4L);
            Comprobar.Expect(got.Get("madera"), cap);
            inv.Add("madera", 3L);
            Comprobar.Expect(got.Get("madera"), cap);
        });
    }
}
