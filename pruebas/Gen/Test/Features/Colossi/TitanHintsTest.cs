// Traducido de test/features/colossi/titan_hints_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanHintsTestLib
{

    public static (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen) SpotOf(TitanRealm realm, double x, bool seen = false, bool rumored = false)
    {
        return (At: Vector3.Create(x, 0.0, 0.0), Realm: realm, Rumored: rumored, Seen: seen);
    }

    public static void MainOf()
    {
        var me = new Vector3(default(Vector3.CtorZero));
        Comprobar.Test("la brújula marca por reino: tierra a 3 km, mar y cielo a 9 km", () =>
        {
            var t = DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)>.Of(new (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)[]
            {
                TitanHintsTestLib.SpotOf(TitanRealm.Tierra, 2900.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Tierra, 3500.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 8800.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 9500.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Cielo, 8000.0),
            });
            Comprobar.Expect(TitanHints.Marked(t, me), DartList<long>.Of(new long[] { 0L, 2L, 4L }));
        });
        Comprobar.Test("el conocido más cercano de cada reino sale a cualquier distancia", () =>
        {
            var t = DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)>.Of(new (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)[]
            {
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 30000.0, seen: true),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 20000.0, rumored: true),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 15000.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Tierra, 40000.0, seen: true),
                TitanHintsTestLib.SpotOf(TitanRealm.Cielo, 5000.0, seen: true),
            });
            Comprobar.Expect(TitanHints.Marked(t, me), DartList<long>.Of(new long[] { 1L, 3L, 4L }));
        });
        Comprobar.Test("el rumor toca al más cercano no visto ni rumoreado de cada reino", () =>
        {
            var t = DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)>.Of(new (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)[]
            {
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 5000.0, seen: true),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 14000.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 9000.0, rumored: true),
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 20000.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Cielo, 30000.0),
                TitanHintsTestLib.SpotOf(TitanRealm.Cielo, 12000.0),
            });
            Comprobar.Expect(TitanHints.Rumors(t, me), DartList<long>.Of(new long[] { 1L, 5L }));
            // Todos sabidos: nadie.
            Comprobar.Expect(TitanHints.Rumors(DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)>.Of(new (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)[]
            {
                TitanHintsTestLib.SpotOf(TitanRealm.Mar, 1.0, rumored: true),
            }), me), Comprobar.IsEmpty);
        });
        Comprobar.Test("el aviso del rumor", () =>
        {
            Comprobar.Expect(TitanHints.RumorText(DartList<(double D, string Label, TitanRealm Realm, string Toward)>.Of(new (double D, string Label, TitanRealm Realm, string Toward)[]
            {
                (D: 14200.0, Label: "Isla viva", Realm: TitanRealm.Mar, Toward: "al norte"),
                (D: 820.0, Label: "Manta de nubes", Realm: TitanRealm.Cielo, Toward: "al sureste"),
            })), ("En la aldea hablan de titanes: una Isla viva nada en el mar a unos " + "14 km al norte y una Manta de nubes vuela sobre las nubes a unos " + "800 m al sureste."));
        });
        Comprobar.Test("hacia dónde queda (el norte es +Y)", () =>
        {
            var me2 = Vector3.Create(0.0, 0.0, 12500.0);
            Comprobar.Expect(TitanHints.Toward(me2, Vector3.Create(0.0, 300.0, 12500.0)), "al norte");
            Comprobar.Expect(TitanHints.Toward(me2, Vector3.Create(0.0, -300.0, 12500.0)), "al sur");
            // Derecha = arriba × norte = (0,0,1) × (0,1,0) = (−1,0,0).
            Comprobar.Expect(TitanHints.Toward(me2, Vector3.Create(-300.0, 0.0, 12500.0)), "al este");
            Comprobar.Expect(TitanHints.Toward(me2, Vector3.Create(300.0, 300.0, 12500.0)), "al noroeste");
        });
        Comprobar.Test("el rumor va y vuelve en el JSON del libro", () =>
        {
            var b = new TitanBond();
            b.Rumored = true;
            Comprobar.Expect(b.ToJson()["rumor"], true);
            Comprobar.Expect(TitanBond.FromJson(b.ToJson()).Rumored, Comprobar.IsTrue);
            Comprobar.Expect(new TitanBond().ToJson().ContainsKey("rumor"), Comprobar.IsFalse);
            Comprobar.Expect(TitanBond.FromJson(new TitanBond().ToJson()).Rumored, Comprobar.IsFalse);
        });
    }
}
