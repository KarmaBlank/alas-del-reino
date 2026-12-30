// Traducido de test/features/fire/fire_coop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fire;

public static partial class FireCoopTestLib
{

    /// <summary>
    /// `fuego.md` §6: en el coop manda el anfitrión. Él simula y manda lo que
    /// prende y se apaga; los invitados lo aplican y quedan iguales.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        Vector3 toGround(Vector3 p)
        {
            var o1_ = p.Normalized();
            o1_.Scale(r);
            return o1_;
        }
        var origin = Vector3.Create(0.0, r, 0.0);
        FireField @field(bool follower = false)
        {
            var o2_ = new FireField(seed: 3L, fuelAt: (Vector3 _1) => FireFuel.DryGrass, toGround: toGround);
            o2_.Follower = follower;
            return o2_;
        }
        // El mensaje `f8fuego` por la red (JSON de ida y vuelta).
        DartMap<string, object> wire(FireField host)
        {
            return (D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(new DartMap<string, object> { { "s", host.Step }, { "e", host.TakeEvents() } })))).Cast<string, object>();
        }
        DartSet<long> keys(DartMap<long, object> m)
        {
            return m.Keys.ToSet();
        }
        Comprobar.Test("dos invitados con los mismos mensajes terminan como el anfitrión", () =>
        {
            var host = @field();
            var a = @field(follower: true);
            var b = @field(follower: true);
            Comprobar.Expect(host.Ignite(origin), Comprobar.IsTrue);
            for (long t = 0; t < 400; t++)
            {
                host.Update(0.1);
                a.Update(0.1);
                b.Update(0.1);
                var m = wire(host);
                if ((D.AsList<object>(m["e"])).IsEmpty)
                {
                    continue;
                }
                foreach (var g in DartList<FireField>.Of(new FireField[] { a, b }))
                {
                    g.ApplyEvents(D.AsList<object>(m["e"]), D.ToInt((D.Num(m["s"]))));
                }
                Comprobar.Expect(keys(a.Burning.Cast<long, object>()), keys(host.Burning.Cast<long, object>()));
                Comprobar.Expect(keys(b.Burning.Cast<long, object>()), keys(a.Burning.Cast<long, object>()));
            }
            Comprobar.Expect(keys(host.Burned.Cast<long, object>()), Comprobar.IsNotEmpty);
            Comprobar.Expect(keys(a.Burned.Cast<long, object>()), keys(host.Burned.Cast<long, object>()));
            Comprobar.Expect(keys(b.Burned.Cast<long, object>()), keys(host.Burned.Cast<long, object>()));
        });
        Comprobar.Test("el invitado no propaga ni apaga por su cuenta", () =>
        {
            var g = @field(follower: true);
            g.ApplyEvents(DartList<object>.Of(new object[]
            {
                DartList<double>.Of(new double[]
                {
                    0L,
                    FireField.KeyOf(origin),
                    origin.X,
                    origin.Y,
                    origin.Z,
                    FireFuel.DryGrass.Index,
                    6.0,
                    0L,
                }),
            }), 1L);
            for (long t = 0; t < 200; t++)
            {
                g.Update(0.1);
            }
            Comprobar.Expect(g.Burning, Comprobar.HasLength(1L));
            Comprobar.Expect(g.Burned, Comprobar.IsEmpty);
            // 20 s a pasos de 0,25 s.
            Comprobar.Expect(g.Step, Comprobar.GreaterThanOrEqualTo(80L));
        });
        Comprobar.Test("el fuego se guarda con el mundo y vuelve igual", () =>
        {
            var host = @field();
            host.Ignite(origin);
            for (long t = 0; t < 60; t++)
            {
                host.Update(0.1);
            }
            var saved = (D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(host.ToJson())))).Cast<string, object>();
            var back = @field();
            back.LoadJson(saved);
            Comprobar.Expect(back.Step, host.Step);
            Comprobar.Expect(keys(back.Burning.Cast<long, object>()), keys(host.Burning.Cast<long, object>()));
            Comprobar.Expect(keys(back.Burned.Cast<long, object>()), keys(host.Burned.Cast<long, object>()));
            back.Reset();
            Comprobar.Expect(back.Burning.IsEmpty && back.Burned.IsEmpty, Comprobar.IsTrue);
        });
    }
}
