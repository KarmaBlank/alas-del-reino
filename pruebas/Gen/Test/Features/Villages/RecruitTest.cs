// Traducido de test/features/villages/recruit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;

public static partial class RecruitTestLib
{

    /// <summary>`aldeas_y_liga.md` §15: reclutar aldeanos para tu base.</summary>
    public static void MainOf()
    {
        VillageWorld world = default;
        Comprobar.SetUpAll(() =>
        {
            var bare = new PlanetConfig(seed: 42L);
            world = VillagePlanner.Build(bare.WithAtlas(AtlasBuilder.Build(bare)));
        });
        IEnumerable<(Village, Villager)> recruitable()
        {
            foreach (var v in world.Villages)
            {
                foreach (var p in v.People)
                {
                    if (RecruitRules.CanRecruit(v, p))
                    {
                        yield return (v, p);
                    }
                }
            }
        }
        bool none(string _, long _2)
        {
            return false;
        }
        bool all(string _, long _2)
        {
            return true;
        }
        Comprobar.Test("quién se puede mudar", () =>
        {
            Comprobar.Expect(recruitable().Length, Comprobar.GreaterThan(50L));
            foreach (var v in world.Villages)
            {
                foreach (var p in v.People)
                {
                    bool ok = RecruitRules.CanRecruit(v, p);
                    if ((p.Role == VillagerRole.Master) || (p.Role == VillagerRole.Sage))
                    {
                        Comprobar.Expect(ok, Comprobar.IsFalse);
                    }
                    if (!v.Inhabited)
                    {
                        Comprobar.Expect(ok, Comprobar.IsFalse);
                    }
                }
            }
        });
        Comprobar.Test("lo que pide es fijo por semilla y tiene sentido", () =>
        {
            var kinds = new DartSet<RecruitMissionKind>();
            foreach (var it1_ in recruitable())
            {
                var v = it1_.Item1;
                var p = it1_.Item2;
                var a = RecruitRules.Terms(world, v, p);
                var b = RecruitRules.Terms(world, v, p);
                Comprobar.Expect(a.Pay, b.Pay);
                Comprobar.Expect(a.Mission.Text, b.Mission.Text);
                Comprobar.Expect(a.Pay.Get(Items.Madera), Comprobar.InInclusiveRange(8L, 12L));
                Comprobar.Expect(a.Pay.Get(Items.Cuerda), Comprobar.InInclusiveRange(2L, 4L));
                foreach (var id in a.Pay.Keys)
                {
                    Comprobar.Expect(Items.Of(id).Name, Comprobar.IsNotEmpty);
                }
                var m = a.Mission;
                kinds.Add(m.Kind);
                switch (m.Kind)
                {
                    case var c2_ when c2_ == RecruitMissionKind.Fetch:
                        Comprobar.Expect(m.Count, Comprobar.GreaterThan(0L));
                        Comprobar.Expect(Items.Of(m.Item).Name, Comprobar.IsNotEmpty);
                        break;
                    case var c3_ when c3_ == RecruitMissionKind.Visit:
                        var o = world.Village(m.Village);
                        Comprobar.Expect(o.Inhabited, Comprobar.IsTrue);
                        Comprobar.Expect(o.Id, Comprobar.IsNot(v.Id));
                        Comprobar.Expect(m.Text, Comprobar.Contains(o.Name));
                        break;
                    case var c4_ when c4_ == RecruitMissionKind.Read:
                        var o2 = world.Village(m.Village);
                        Comprobar.Expect(o2.Kind, VillageKind.Ruin);
                        Comprobar.Expect(m.Text, Comprobar.Contains(o2.Name));
                        break;
                    default: throw new DartStateError("switch");
                }
            }
            Comprobar.Expect(kinds, Comprobar.HasLength(3L));
        });
        Comprobar.Test("amistad, pago y misión", () =>
        {
            var (v, p) = (((Village, Villager))(object)recruitable().First);
            var t = RecruitRules.Terms(world, v, p);
            var pr = new VillageProgress();
            foreach (var way in RecruitWay.Values)
            {
                Comprobar.Expect(RecruitRules.Blocked(way, t, p, pr, has: all), Comprobar.IsNotNull);
            }
            pr.AddFriend(p.Id, RecruitRules.ListenFrom);
            Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Payment, t, p, pr, has: none), Comprobar.Contains("Te falta"));
            Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Payment, t, p, pr, has: all), Comprobar.IsNull);
            Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: all), "Primero acepta la misión");
            pr.RecruitMissions.Add(p.Id);
            var m = t.Mission;
            switch (m.Kind)
            {
                case var c5_ when c5_ == RecruitMissionKind.Fetch:
                    Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: none), Comprobar.IsNotNull);
                    Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: all), Comprobar.IsNull);
                    Comprobar.Expect(RecruitRules.Cost(RecruitWay.Mission, t), new DartMap<string, long> { { m.Item, m.Count } });
                    break;
                case var c6_ when c6_ == RecruitMissionKind.Visit:
                    Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: all), Comprobar.IsNotNull);
                    pr.Visited.Add(m.Village);
                    Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: none), Comprobar.IsNull);
                    break;
                case var c7_ when c7_ == RecruitMissionKind.Read:
                    pr.Lore.Add($"estela:{m.Village}:1");
                    Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Mission, t, p, pr, has: none), Comprobar.IsNull);
                    break;
                default: throw new DartStateError("switch");
            }
            Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Friendship, t, p, pr, has: all), Comprobar.IsNotNull);
            pr.AddFriend(p.Id, 100L);
            Comprobar.Expect(RecruitRules.Blocked(RecruitWay.Friendship, t, p, pr, has: none), Comprobar.IsNull);
            Comprobar.Expect(RecruitRules.Cost(RecruitWay.Friendship, t), Comprobar.IsEmpty);
            Comprobar.Expect(RecruitRules.Cost(RecruitWay.Payment, t), t.Pay);
        });
        Comprobar.Test("se muda con su raza y su aspecto", () =>
        {
            foreach (var it8_ in recruitable().Take(40L))
            {
                var v = it8_.Item1;
                var p = it8_.Item2;
                (RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide) r2 = RecruitRules.RecruitOf(world, v, p, RecruitWay.Payment);
                var folk = world.Roster[(p.Folk >= 0) ? p.Folk : v.Folk];
                Comprobar.Expect(folk.Alive, Comprobar.IsTrue);
                Comprobar.Expect(r2.VillagerId, p.Id);
                Comprobar.Expect(r2.VillageId, v.Id);
                Comprobar.Expect(r2.Folk, folk.Id);
                Comprobar.Expect(r2.FolkName, folk.Name);
                Comprobar.Expect(r2.Skin, folk.Skin);
                Comprobar.Expect(r2.Tall, folk.Height);
                Comprobar.Expect(r2.Wide, folk.Girth);
                Comprobar.Expect(r2.Tint, p.Tint);
                Comprobar.Expect(r2.Trade, Comprobar.IsNotEmpty);
                Comprobar.Expect(r2.Craft, RecruitRules.Craft(world, v, p));
                if (p.Role == VillagerRole.Trader)
                {
                    Comprobar.Expect(r2.Craft, RecruitCraft.Weaver);
                }
            }
            var crafts = D.Build(new DartSet<RecruitCraft>(), l9_ =>
            {
                foreach (var it10_ in recruitable())
                {
                    var v = it10_.Item1;
                    var p = it10_.Item2;
                    l9_.Add(RecruitRules.Craft(world, v, p));
                }
            });
            Comprobar.Expect(crafts, Comprobar.HasLength(RecruitCraft.Values.Length));
            var (r, g, b) = RecruitLook.HeadTint(RecruitLook.MeshSkin);
            Comprobar.Expect(r, Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(g, Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(b, Comprobar.CloseTo(1L, 1e-9));
        });
        Comprobar.Test("la misión aceptada se guarda", () =>
        {
            var pr = new VillageProgress();
            pr.RecruitMissions.AddAll(DartList<string>.Of(new string[] { "a:1:2", "b:3:4" }));
            var back = VillageProgress.FromJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(pr.ToJson()))));
            Comprobar.Expect(back.RecruitMissions, DartSet<string>.Of(new string[] { "a:1:2", "b:3:4" }));
            Comprobar.Expect(VillageProgress.FromJson(new DartMap<string, object>()).RecruitMissions, Comprobar.IsEmpty);
        });
    }
}
