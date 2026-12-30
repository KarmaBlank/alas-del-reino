// Traducido de test/features/combat/arrow_coop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ArrowCoopTestLib
{

    /// <summary>
    /// `combate.md` §18.30 y `coop.md`: las flechas por el coop. Quien dispara
    /// manda la flecha; los demás la simulan con la misma física. Planeta de
    /// prueba de radio 1000.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        const double dt = 0.016666666666666666;
        double ground(Vector3 _)
        {
            return r;
        }
        // El mensaje por la red: JSON de ida y vuelta.
        DartMap<string, object> wire(DartMap<string, object> m)
        {
            return (D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(m)))).Cast<string, object>();
        }
        // Un tronco en x ∈ [9,5; 10] (madera).
        (ArrowSurface Surface, double T)? trunk(Vector3 a, Vector3 b)
        {
            if (a.X < 9.5 && b.X >= 9.5)
            {
                return (Surface: ArrowSurface.Wood, T: (9.5 - a.X) / (b.X - a.X));
            }
            return null;
        }
        Comprobar.Test("la flecha va y vuelve por la red sin cambiar", () =>
        {
            var f = new ArrowFlight();
            var a = f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(1.0, 0.2, 0.1), 0.7);
            a.Burning = true;
            var b = Arrow.FromJson(wire(D.Build(new DartMap<string, object>(), l1_ =>
            {
                l1_.AddAll(a.ToJson());
                l1_["o"] = "5";
            })));
            Comprobar.Expect(b.Id, a.Id);
            Comprobar.Expect(b.Owner, "5");
            Comprobar.Expect(b.Draw, a.Draw);
            Comprobar.Expect(b.Gravity, a.Gravity);
            Comprobar.Expect(b.Burning, Comprobar.IsTrue);
            Comprobar.Expect(b.Position.DistanceTo(a.Position), Comprobar.LessThan(1e-9));
            Comprobar.Expect(b.Velocity.DistanceTo(a.Velocity), Comprobar.LessThan(1e-9));
        });
        Comprobar.Test("dos jugadores con el mismo mensaje ven el mismo vuelo y el mismo final", () =>
        {
            var shooter = new ArrowFlight();
            var other = new ArrowFlight();
            var a = shooter.Shoot(Vector3.Create(0.0, r + 0.2, 0.0), Vector3.Create(1.0, 0.05, 0.0), 1.0);
            other.Adopt(Arrow.FromJson(wire(D.Build(new DartMap<string, object>(), l2_ =>
            {
                l2_.AddAll(a.ToJson());
                l2_["o"] = "1";
            }))));
            DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)> h1 = new DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)>();
            DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)> h2 = new DartList<(Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)>();
            for (long i = 0; i < 120; i++)
            {
                h1.AddAll(shooter.Step(dt, ground: ground, solid: trunk));
                h2.AddAll(other.Step(dt, ground: ground, solid: trunk));
                Comprobar.Expect(((Arrow)(object)other.Arrows.Single).Position.DistanceTo(a.Position), Comprobar.LessThan(1e-9));
            }
            Comprobar.Expect((((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)h1.Single).Surface, ArrowSurface.Wood);
            Comprobar.Expect((((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)h2.Single).Surface, ArrowSurface.Wood);
            Comprobar.Expect((((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)h2.Single).At.DistanceTo((((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)h1.Single).At), Comprobar.LessThan(1e-9));
            // Clavada en el tronco para los dos.
            Comprobar.Expect(((Arrow)(object)shooter.Arrows.Single).Lodged, Comprobar.IsTrue);
            Comprobar.Expect(((Arrow)(object)other.Arrows.Single).Lodged, Comprobar.IsTrue);
        });
        Comprobar.Test("el final de quien disparó manda: clavada o se acabó", () =>
        {
            var other = new ArrowFlight();
            var a = new Arrow(3L, "1", Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(5.0, 0.0, 0.0), 0.5, 7.0);
            other.Adopt(a);
            // Allá quedó clavada en madera: aquí también, en el mismo lugar.
            var lodged = new Arrow(3L, "1", Vector3.Create(9.5, r + 1L, 0.0), Vector3.Create(5.0, 0.0, 0.0), 0.5, 7.0);
            lodged.Stuck = true;
            other.Adopt(Arrow.FromJson(wire(D.Build(new DartMap<string, object>(), l3_ =>
            {
                l3_.AddAll(lodged.ToJson());
                l3_["o"] = "1";
            }))));
            Comprobar.Expect(other.Arrows, Comprobar.HasLength(1L));
            Comprobar.Expect(((Arrow)(object)other.Arrows.Single).Lodged, Comprobar.IsTrue);
            Comprobar.Expect(((Arrow)(object)other.Arrows.Single).Position.X, 9.5);
            // Se acabó (se rompió, se hundió, cayó en tierra): se va.
            Comprobar.Expect(other.RemoveAll(DartList<(string, long)>.Of(new (string, long)[] { ("1", 3L) })), 1L);
            Comprobar.Expect(other.Arrows, Comprobar.IsEmpty);
        });
        Comprobar.Test("recogerla la saca para todos", () =>
        {
            var mine = new ArrowFlight();
            var theirs = new ArrowFlight();
            foreach (var f in DartList<ArrowFlight>.Of(new ArrowFlight[] { mine, theirs }))
            {
                f.Adopt(D.Also(new Arrow(1L, "2", Vector3.Create(0.0, r + 0.3, 0.0), Vector3.Create(1.0, 0.0, 0.0), 1.0, 7.0), o4_ => { o4_.Stuck = true; }));
                f.Adopt(D.Also(new Arrow(1L, "", Vector3.Create(5.0, r + 0.3, 0.0), Vector3.Create(1.0, 0.0, 0.0), 1.0, 7.0), o5_ => { o5_.Stuck = true; }));
            }
            var got = mine.PickedNear(Vector3.Create(0.0, r + 0.3, 0.0), 0.9);
            Comprobar.Expect(got, DartList<(string, long)>.Of(new (string, long)[] { ("2", 1L) }));
            // El mensaje `f7recoge` lleva dueño e id; el otro la saca.
            Comprobar.Expect(theirs.RemoveAll(got), 1L);
            Comprobar.Expect(((Arrow)(object)theirs.Arrows.Single).Owner, "");
            Comprobar.Expect(((Arrow)(object)mine.Arrows.Single).Owner, "");
        });
        Comprobar.Test("las clavadas se guardan con el mundo y vuelven", () =>
        {
            var f = new ArrowFlight();
            f.Adopt(D.Also(new Arrow(4L, "7", Vector3.Create(1.0, r, 0.0), Vector3.Create(1.0, 0.0, 0.0), 0.8, 7.0), o6_ =>
            {
                o6_.Stuck = true;
                o6_.StuckAge = 30.0;
            }));
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(1.0, 0.0, 0.0), 1.0);
            // en vuelo: no
            var saved = D.AsList<object>(D.JsonDecode(D.JsonEncode(f.ToJson())));
            Comprobar.Expect(saved, Comprobar.HasLength(1L));
            var g = new ArrowFlight();
            g.LoadJson(saved);
            var a = ((Arrow)(object)g.Arrows.Single);
            Comprobar.Expect((a.Owner, a.Id, a.Lodged, a.StuckAge), ("7", 4L, true, 30.0));
            // Las nuevas no chocan con las cargadas.
            Comprobar.Expect(g.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(1.0, 0.0, 0.0), 1.0).Id, Comprobar.GreaterThan(4L));
        });
    }
}
