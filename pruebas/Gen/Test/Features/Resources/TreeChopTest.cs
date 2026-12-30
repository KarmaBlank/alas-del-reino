// Traducido de test/features/resources/tree_chop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class TreeChopTestLib
{

    /// <summary>Cortar alrededor (`golpes_reales.md` §2).</summary>
    public static void MainOf()
    {
        ResourceNode tree(double radius, long id = 9)
        {
            return new ResourceNode(id: id, kind: NodeKind.Tree, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 3.0, trunkRadius: radius);
        }
        // Pega a un árbol de [radius] por los lados que da [angle] hasta que
        // cae; devuelve los golpes, el mundo del anfitrión y el del invitado.
        (WorldChanges Guest, long Hits, WorldChanges Host) fell(double radius, System.Func<long, double> angle, double damage = 1.0, long id = 9)
        {
            var host = new WorldChanges();
            var guest = new WorldChanges();
            var a = new WorldAuthority(host);
            var n = tree(radius, id);
            long i = 0;
            while (host.Felled.IsEmpty && i < 30)
            {
                var req = new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", id },
                    { "a", angle(i) },
                    { "d", damage },
                    { "y", 0.2 },
                    { "node", WorldAuthorityLib.NodeJson(n) },
                    { "j", "yo" },
                };
                foreach (var c in a.Handle(req, (double)i))
                {
                    // Lo que viaja: ida y vuelta por el mensaje.
                    var sent = (D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(c)))).Cast<string, object>();
                    host.Apply(c, me: "yo");
                    guest.Apply(sent, me: "ana");
                }
                i++;
            }
            return (Guest: guest, Hits: i, Host: host);
        }
        Comprobar.Test("de un lado o dando la vuelta cuesta lo de siempre: 4 a 8 golpes", () =>
        {
            foreach (double r in DartList<double>.Of(new double[] { 0.05, 0.1, 0.15, 0.22, 0.3 }))
            {
                long need = ChopTuning.HitsToFell(r);
                Comprobar.Expect(need, Comprobar.InInclusiveRange(4L, 8L));
                Comprobar.Expect(fell(r, (long _1) => 1.0).Hits, need);
                Comprobar.Expect(fell(r, (long i) => (i * 2 * System.Math.PI) / need).Hits, need);
                Comprobar.Expect(fell(r, (long i) => i * 2.4).Hits, need);
                // Un hacha mejor, los que daba el daño: ⌈need / 1,6⌉.
                Comprobar.Expect(fell(r, (long i) => i * 2.4, damage: 1.6).Hits, D.Ceil((need / 1.6)));
            }
        });
        Comprobar.Test("cae hacia el lado más cortado, igual en todas las PCs", () =>
        {
            for (long id = 1; id < 30; id++)
            {
                double cut = id * 0.7;
                (WorldChanges Guest, long Hits, WorldChanges Host) w2 = fell(0.15, (long i) => cut + (D.IsEven(i) ? 0.2 : -0.2), id: id);
                var up = Vector3.Create(0.0, 1.0, 0.0);
                var f = ((LogRecord)(object)w2.Host.Logs.Values.Single).Fall;
                Comprobar.Expect(f.Dot(WorldAuthorityLib.DirAt(up, cut)), Comprobar.GreaterThan(System.Math.Cos((13L * System.Math.PI) / 180L)));
                Comprobar.Expect(((LogRecord)(object)w2.Guest.Logs.Values.Single).Fall.DistanceTo(f), Comprobar.LessThan(1e-6));
            }
            // Cuatro golpes al este y dos al oeste: al este.
            (WorldChanges Guest, long Hits, WorldChanges Host) w = fell(0.15, (long i) => (i < 4) ? 0.0 : System.Math.PI);
            Comprobar.Expect(w.Hits, 6L);
            Comprobar.Expect(((LogRecord)(object)w.Host.Logs.Values.Single).Fall.Dot(WorldAuthorityLib.DirAt(Vector3.Create(0.0, 1.0, 0.0), 0.0)), Comprobar.GreaterThan(0.95));
        });
        Comprobar.Test("un golpe ahonda su sector y algo los vecinos, no el otro lado", () =>
        {
            var h = new TreeHits();
            h.Hit(0.0, 1.0, 0.0, height: 0.2);
            var c = h.Active;
            Comprobar.Expect(c.Load[0], 1L);
            Comprobar.Expect(c.Load[1], Comprobar.InExclusiveRange(0.3, 1L));
            Comprobar.Expect(c.Load[15], Comprobar.CloseTo(c.Load[1], 1e-9));
            Comprobar.Expect(c.Load[2], Comprobar.InExclusiveRange(0L, c.Load[1]));
            Comprobar.Expect(c.Load[8], 0L);
            double before = c.DepthAt(0.0, 6L);
            h.Hit(System.Math.PI, 1.0, 1.0, height: 0.2);
            Comprobar.Expect(c.DepthAt(0.0, 6L), before);
            Comprobar.Expect(c.DepthAt(System.Math.PI, 6L), Comprobar.CloseTo(before, 1e-9));
            h.Hit(0.0, 1.0, 2.0, height: 0.2);
            Comprobar.Expect(c.DepthAt(0.0, 6L), Comprobar.GreaterThan(before));
            // Lleno: hondura entera, y nunca más.
            for (long i = 0; i < 9; i++)
            {
                h.Hit(0.0, 1.0, 3.0, height: 0.2);
            }
            Comprobar.Expect(c.DepthAt(0.0, 6L), 1L);
        });
        Comprobar.Test("a otra altura no borra nada; cerca ensancha; tope de 4 grietas", () =>
        {
            var h = new TreeHits();
            h.Hit(0.0, 1.0, 0.0, height: 0.1);
            h.Hit(0.0, 1.0, 1.0, height: 0.2);
            Comprobar.Expect(h.Cuts, Comprobar.HasLength(1L));
            Comprobar.Expect(h.Bites(6L, 0.2).Map(((double Angle, double Depth, double Height) b) => b.Height), DartList<double>.Of(new double[] { 0.1, 0.2 }));
            h.Hit(2.0, 1.0, 2.0, height: 0.35);
            Comprobar.Expect(h.Cuts, Comprobar.HasLength(2L));
            Comprobar.Expect(((ChopCut)(object)h.Cuts.First).Damage, 2L);
            Comprobar.Expect(h.Bites(6L, 0.2), Comprobar.HasLength(3L));
            Comprobar.Expect((((double Angle, double Depth, double Height))(object)h.Bites(6L, 0.2).Last).Angle, 2L);
            // Con las cuatro abiertas, otra altura va a la más cercana.
            var full = new TreeHits();
            foreach (double y in DartList<double>.Of(new double[] { 0.05, 0.19, 0.33, 0.47 }))
            {
                full.Hit(0.0, 1.0, 0.0, height: y);
            }
            Comprobar.Expect(full.Cuts, Comprobar.HasLength(ChopAround.MaxCuts));
            full.Hit(0.0, 1.0, 1.0, height: 0.9);
            Comprobar.Expect(full.Cuts, Comprobar.HasLength(ChopAround.MaxCuts));
            Comprobar.Expect(full.Active.Height, 0.47);
        });
        Comprobar.Test("sin golpes 60 s se cierran todas las grietas", () =>
        {
            var h = new TreeHits();
            h.Hit(0.0, 1.0, 0.0, height: 0.1);
            h.Hit(0.0, 1.0, 1.0, height: 0.4);
            h.Hit(1.0, 1.0, 2L + ChopTuning.NotchHeal, height: 0.3);
            Comprobar.Expect(h.Cuts, Comprobar.HasLength(1L));
            Comprobar.Expect(h.Damage, 1L);
            Comprobar.Expect(h.Height, 0.3);
        });
        Comprobar.Test("se guarda y vuelve igual", () =>
        {
            var h = new TreeHits();
            for (long i = 0; i < 7; i++)
            {
                h.Hit(i * 1.3, 1L + i * 0.1, (double)i, height: 0.05 + 0.07 * i);
            }
            h.Hit(1.0, 1.0, 8.0);
            var b = TreeHits.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(h.ToJson())))).Cast<string, object>());
            Comprobar.Expect(b.Bites(8L, 0.2), h.Bites(8L, 0.2));
            Comprobar.Expect(b.Damage, Comprobar.CloseTo(h.Damage, 1e-9));
            Comprobar.Expect(b.Side, Comprobar.CloseTo(h.Side, 1e-9));
            Comprobar.Expect(b.LastHit, h.LastHit);
        });
        Comprobar.Test("un guardado viejo se lee: su muesca, con su daño y sus lados", () =>
        {
            var h = TreeHits.FromJson(new DartMap<string, object>
            {
                { "d", 3.0 },
                { "l", DartList<double>.Of(new double[] { 0.1, 0.2, 0.3 }) },
                { "t", 50.0 },
                { "y", 0.25 },
            });
            Comprobar.Expect(h.Damage, 3L);
            Comprobar.Expect(((ChopCut)(object)h.Cuts.Single).Height, 0.25);
            Comprobar.Expect(h.Side, Comprobar.CloseTo(0.2, 1e-9));
            Comprobar.Expect(h.Bites(6L, 0.2), Comprobar.IsNotEmpty);
            Comprobar.Expect(h.Active.Left(6L), Comprobar.CloseTo(0.5, 1e-9));
            // Sin altura (más viejo todavía), a la de siempre.
            var older = TreeHits.FromJson(new DartMap<string, object>
            {
                { "d", 2.0 },
                { "l", DartList<double>.Of(new double[] { 1.0, 1.0 }) },
                { "t", 0L },
            });
            Comprobar.Expect((((double Angle, double Depth, double Height))(object)older.Bites(6L, 0.2).Single).Height, 0.2);
            // Y la versión vieja lee lo nuevo.
            var back = HitState.FromJson(h.ToJson());
            Comprobar.Expect(back.Damage, 3L);
            Comprobar.Expect(back.Height, 0.25);
            // Vacío o roto: sin golpes.
            Comprobar.Expect(TreeHits.FromJson(new DartMap<string, object>()).Cuts, Comprobar.IsEmpty);
            Comprobar.Expect(TreeHits.FromJson(new DartMap<string, object>
            {
                { "g", DartList<object>.Of(new object[] { new DartList<object>(), "x", DartList<long>.Of(new long[] { 1L }) }) },
            }).Cuts, Comprobar.IsEmpty);
        });
    }
}
