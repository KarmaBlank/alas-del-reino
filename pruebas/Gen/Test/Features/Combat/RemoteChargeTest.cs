// Traducido de test/features/combat/remote_charge_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class RemoteChargeTestLib
{

    /// <summary>`combate.md` §18.33: los demás ven la carga de tu hechizo.</summary>
    public static void MainOf()
    {
        Comprobar.Test("quien carga manda al empezar, a 5 Hz y uno al soltar", () =>
        {
            var s = new ChargeSender();
            Comprobar.Expect(s.Tick(0.016, null, 0.0), Comprobar.IsNull);
            var first = s.Tick(0.016, "fuego", 0.1);
            Comprobar.Expect(first, new DartMap<string, object> { { "k", "f7carga" }, { "s", "fuego" }, { "c", 0.1 } });
            long sent = 0;
            for (long i = 0; i < 60; i++)
            {
                if (s.Tick((double)1L / 60L, "fuego", (double)i / 60) is not null)
                {
                    sent++;
                }
            }
            Comprobar.Expect(sent, Comprobar.InInclusiveRange(4L, 6L));
            Comprobar.Expect(s.Tick(0.016, null, 0.0), new DartMap<string, string> { { "k", "f7carga" } });
            Comprobar.Expect(s.Tick(0.016, null, 0.0), Comprobar.IsNull);
        });
        Comprobar.Test("cambiar de hechizo se manda enseguida", () =>
        {
            var s = new ChargeSender();
            s.Tick(0.016, "fuego", 0.2);
            Comprobar.Expect((s.Tick(0.016, "hielo", 0.2) is { } t1_ ? t1_["s"] : default(object)), "hielo");
        });
        Comprobar.Test("los demás la ven, la sueltan y se apaga sola si se corta", () =>
        {
            var r = new RemoteCharges();
            r.Apply(2L, RemoteCharges.Message("rayo", 0.5), 10.0);
            Comprobar.Expect((((double Charge, long From, string Spell))(object)r.Active(10.1).Single), (Charge: 0.5, From: 2L, Spell: "rayo"));
            r.Apply(2L, RemoteCharges.Message(null, 0.0), 10.2);
            Comprobar.Expect(r.Active(10.2), Comprobar.IsEmpty);
            r.Apply(3L, RemoteCharges.Message("agua", 2.0), 11.0);
            Comprobar.Expect((((double Charge, long From, string Spell))(object)r.Active(11.0).Single).Charge, 1L);
            Comprobar.Expect(r.Active(11L + RemoteCharges.Stale + 0.01), Comprobar.IsEmpty);
        });
        Comprobar.Test("el mensaje es chico", () =>
        {
            var m = RemoteCharges.Message("fuego", 0.123456);
            Comprobar.Expect(m["c"], 0.12);
            Comprobar.Expect(DartString.Length(D.S(m)), Comprobar.LessThan(40L));
        });
    }
}
