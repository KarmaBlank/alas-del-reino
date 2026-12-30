// Traducido de test/features/fire/fire_field_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fire;

public static partial class FireFieldTestLib
{

    /// <summary>
    /// `fuego.md` §7: el fuego por celdas, en un planeta de prueba de radio
    /// 1000 (cerca del polo +Y el suelo es casi un plano XZ).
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
        FireField @field(System.Func<Vector3, FireFuel> fuel, long seed = 7)
        {
            return new FireField(seed: seed, fuelAt: fuel, toGround: toGround);
        }
        // Cuántas celdas ardieron en total (quemadas + ardiendo) tras [secs].
        long burn(FireField f, double secs, double rain = 0.0)
        {
            for (double t = 0.0; t < secs; t += 0.1)
            {
                f.Update(0.1, rain: rain);
                Comprobar.Expect(f.Burning.Length, Comprobar.LessThanOrEqualTo(FireField.MaxActive));
            }
            return f.Burned.Length + f.Burning.Length;
        }
        Comprobar.Test("el pasto verde se apaga a pocos saltos", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L, 4L, 5L }))
            {
                var f = @field((Vector3 _1) => FireFuel.Grass, seed: seed);
                Comprobar.Expect(f.Ignite(origin), Comprobar.IsTrue);
                long n = burn(f, 60.0);
                Comprobar.Expect(f.Active, Comprobar.IsFalse, reason: $"semilla {seed}");
                Comprobar.Expect(n, Comprobar.LessThan(40L), reason: $"semilla {seed}");
                // Nada a más de 3 saltos (más la diagonal) del origen.
                foreach ((long At, Vector3 Center) b in f.Burned.Values)
                {
                    Comprobar.Expect(b.Center.DistanceTo(origin), Comprobar.LessThan(FireField.Cell * 1.42 * (FireField.GrassHops + 0.5)));
                }
            }
        });
        Comprobar.Test("el pasto seco se propaga mucho más que el verde", () =>
        {
            long green = 0;
            long dry = 0;
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L }))
            {
                var g = @field((Vector3 _1) => FireFuel.Grass, seed: seed);
                g.Ignite(origin);
                var d = @field((Vector3 _1) => FireFuel.DryGrass, seed: seed);
                d.Ignite(origin);
                green += burn(g, 40.0);
                dry += burn(d, 40.0);
            }
            Comprobar.Expect(dry, Comprobar.GreaterThan(green * 4));
        });
        Comprobar.Test("un árbol arde más que el pasto", () =>
        {
            var f = @field((Vector3 g2) => (g2.DistanceTo(origin) < 0.3) ? FireFuel.Tree : FireFuel.None);
            f.Ignite(origin);
            burn(f, 13.0);
            Comprobar.Expect(f.Active, Comprobar.IsTrue);
            burn(f, 2.0);
            Comprobar.Expect(f.Active, Comprobar.IsFalse);
            var g = @field((Vector3 g2) => (g2.DistanceTo(origin) < 0.3) ? FireFuel.Grass : FireFuel.None);
            g.Ignite(origin);
            burn(g, 3.2);
            Comprobar.Expect(g.Active, Comprobar.IsFalse);
        });
        Comprobar.Test("no cruza el agua", () =>
        {
            // Pasto seco, una franja de agua de 3 u y más pasto seco del otro lado.
            var f = @field((Vector3 g) => (g.X > 3L && g.X < 6L) ? FireFuel.None : FireFuel.DryGrass);
            f.Ignite(origin);
            burn(f, 120.0);
            foreach (var b in D.Build(new DartList<Vector3>(), l2_ =>
            {
                l2_.AddAll(f.Burned.Values.Map((System.Func<(long At, Vector3 Center), Vector3>)(((long At, Vector3 Center) b2) => b2.Center)));
                l2_.AddAll(f.Burning.Values.Map((System.Func<FireCell, Vector3>)((FireCell c) => c.Center)));
            }))
            {
                Comprobar.Expect(b.X, Comprobar.LessThan(6L));
            }
        });
        Comprobar.Test("la lluvia lo frena y, fuerte, no deja prender", () =>
        {
            long dry = 0;
            long wet = 0;
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L }))
            {
                dry += burn(D.Also(@field((Vector3 _1) => FireFuel.DryGrass, seed: seed), o3_ => { o3_.Ignite(origin); }), 30.0);
                var w = @field((Vector3 _1) => FireFuel.DryGrass, seed: seed);
                w.Ignite(origin, rain: 0.5);
                wet += burn(w, 30.0, rain: 0.5);
            }
            Comprobar.Expect(wet * 3, Comprobar.LessThan(dry));
            var f = @field((Vector3 _1) => FireFuel.DryGrass);
            Comprobar.Expect(f.Ignite(origin, rain: 0.7), Comprobar.IsFalse);
        });
        Comprobar.Test("el tope de celdas que arden se respeta", () =>
        {
            var f = @field((Vector3 _1) => FireFuel.DryGrass);
            f.Ignite(origin);
            burn(f, 90.0);
            Comprobar.Expect(f.Burned.Length, Comprobar.LessThanOrEqualTo(FireField.MaxBurned));
        });
        Comprobar.Test("lo quemado no vuelve a prender hasta recuperarse", () =>
        {
            var f = @field((Vector3 g) => (g.DistanceTo(origin) < 0.3) ? FireFuel.Grass : FireFuel.None);
            f.Ignite(origin);
            burn(f, 5.0);
            Comprobar.Expect(f.Active, Comprobar.IsFalse);
            Comprobar.Expect(f.Ignite(origin), Comprobar.IsFalse);
            burn(f, FireField.Recover - 10L);
            Comprobar.Expect(f.Ignite(origin), Comprobar.IsFalse);
            burn(f, 15.0);
            Comprobar.Expect(f.Burned, Comprobar.IsEmpty);
            Comprobar.Expect(f.Ignite(origin), Comprobar.IsTrue);
        });
        Comprobar.Test("la misma semilla da el mismo fuego; toJson lo reproduce", () =>
        {
            var a = @field((Vector3 _1) => FireFuel.DryGrass, seed: 11L);
            a.Ignite(origin);
            var b = @field((Vector3 _1) => FireFuel.DryGrass, seed: 11L);
            b.Ignite(origin);
            burn(a, 12.0);
            burn(b, 12.0);
            Comprobar.Expect(D.S(a.ToJson()), D.S(b.ToJson()));
            // A medio fuego: se guarda, se carga en otro y siguen igual.
            var c = @field((Vector3 _1) => FireFuel.DryGrass, seed: 11L);
            c.LoadJson(a.ToJson());
            burn(a, 10.0);
            burn(c, 10.0);
            Comprobar.Expect(D.S(c.ToJson()), D.S(a.ToJson()));
        });
        Comprobar.Test("es barato: un paso con el tope lleno", () =>
        {
            var f = @field((Vector3 _1) => FireFuel.DryGrass);
            f.Ignite(origin);
            while (f.Burning.Length < FireField.MaxActive)
            {
                f.Update(FireField.Tick);
            }
            var sw = new DartStopwatch();
            sw.Start();
            for (long i = 0; i < 200; i++)
            {
                f.Update(FireField.Tick);
            }
            sw.Stop();
            // `fuego.md` §3: < 0,1 ms por paso (margen por la carga de la PC).
            Comprobar.Expect((double)sw.ElapsedMicroseconds / 200, Comprobar.LessThan(500L));
        });
    }
}
