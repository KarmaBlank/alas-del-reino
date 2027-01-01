// Traducido de test/features/creatures/summon_spot_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


public partial class SummonSpotTestYard : SummonProbe
{
    /// <summary>Agua: rectángulos (x0, z0, x1, z1) con su hondura.</summary>
    public readonly DartList<(double, double, double, double, double)> Pools = new DartList<(double, double, double, double, double)>();
    /// <summary>Pisos alzados (el lomo de un titán): rectángulos con su altura.</summary>
    public readonly DartList<(double, double, double, double, double)> Decks = new DartList<(double, double, double, double, double)>();
    /// <summary>Muros: rectángulos (x0, z0, x1, z1) sólidos de 0 a 3 u de alto.</summary>
    public readonly DartList<(double, double, double, double)> Walls = new DartList<(double, double, double, double)>();

    /// <summary>Techos altos (un titán del cielo): como [Decks], pero cuentan solo bajo [Under].</summary>
    public double Under = double.PositiveInfinity;

    public static (double, double) _xz(Vector3 d)
    {
        return (d.X * SummonSpotTestLib._r, d.Z * SummonSpotTestLib._r);
    }

    public double Floor(Vector3 dir)
    {
        var (x, z) = _xz(dir);
        double top = SummonSpotTestLib._r;
        foreach (var it1_ in Decks)
        {
            double x0 = it1_.Item1;
            double z0 = it1_.Item2;
            double x1 = it1_.Item3;
            double z1 = it1_.Item4;
            double h = it1_.Item5;
            if (x >= x0 && x <= x1 && z >= z0 && z <= z1 && SummonSpotTestLib._r + h <= Under)
            {
                top = SummonSpotTestLib._r + h;
            }
        }
        return top;
    }

    public double? Water(Vector3 dir)
    {
        var (x, z) = _xz(dir);
        foreach (var it2_ in Pools)
        {
            double x0 = it2_.Item1;
            double z0 = it2_.Item2;
            double x1 = it2_.Item3;
            double z1 = it2_.Item4;
            double deep = it2_.Item5;
            if (x >= x0 && x <= x1 && z >= z0 && z <= z1)
            {
                return Floor(dir) + deep;
            }
        }
        return null;
    }

    public bool Blocked(Vector3 p, double r)
    {
        var (x, z) = (p.X, p.Z);
        double h = p.Length - SummonSpotTestLib._r;
        foreach (var it3_ in Walls)
        {
            double x0 = it3_.Item1;
            double z0 = it3_.Item2;
            double x1 = it3_.Item3;
            double z1 = it3_.Item4;
            double cx = D.Clamp((double)x, x0, x1);
            double cz = D.Clamp((double)z, z0, z1);
            double dx = x - cx;
            double dz = z - cz;
            if (dx * dx + dz * dz < r * r && h < 3L + r)
            {
                return true;
            }
        }
        return false;
    }
}
public static partial class SummonSpotTestLib
{
    /// <summary>
    /// `criaturas.md` §7.1.1: dónde puede salir una criatura al invocarla.
    ///
    /// Un mundo de prueba plano cerca del polo: (x, z) en u sobre la esfera.
    /// </summary>
    public const double _r = 12500.0;
    public static readonly Vector3 _fwd = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly SummonNeed _deer = new SummonNeed(length: 1.6, width: 0.5, height: 1.2, swims: false, walks: true, flies: false);
    public static readonly SummonNeed _fish = new SummonNeed(length: 1.4, width: 0.5, height: 0.6, swims: true, walks: false, flies: false);
    public static readonly SummonNeed _hawk = new SummonNeed(length: 0.8, width: 0.4, height: 0.6, swims: false, walks: false, flies: true);

    /// <summary>El jugador en (x, z), parado en el piso de [w].</summary>
    public static Vector3 _at(SummonSpotTestYard w, double x, double z)
    {
        var d = Vector3.Create(x, SummonSpotTestLib._r, z).Normalized();
        return d * w.Floor(d);
    }

    public static void MainOf()
    {
        Comprobar.Test("en campo abierto la terrestre sale delante, a ~3 m de ti", () =>
        {
            var w = new SummonSpotTestYard();
            var me = SummonSpotTestLib._at(w, 0.0, 0.0);
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: me, forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p.Medium, SummonMedium.Ground);
            var d = (p.Point - me);
            d.Sub(me.Normalized() * (p.Point - me).Dot(me.Normalized()));
            Comprobar.Expect(d.Length, Comprobar.CloseTo(SummonSpot.Gap + 0.8, 0.01));
            Comprobar.Expect(d.Normalized().Dot(SummonSpotTestLib._fwd), Comprobar.GreaterThan(0.99));
        });
        Comprobar.Test("con un titán del cielo encima, sale igual en el suelo", () =>
        {
            var w = new SummonSpotTestYard();
            var me = SummonSpotTestLib._at(w, 0.0, 0.0);
            w.Decks.Add((-50.0, -50.0, 50.0, 50.0, 40.0));
            Comprobar.Expect(SummonSpot.Find(w, SummonSpotTestLib._deer, me: me, forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground).Item2, SummonRefusal.Space);
            w.Under = me.Length + SummonSpot.Level(SummonSpotTestLib._deer);
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: me, forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p.Point.Length, Comprobar.CloseTo(SummonSpotTestLib._r, 0.01));
        });
        Comprobar.Test("llamada en el aire: llega a la silla, a tiempo y sin pasar por el suelo", () =>
        {
            Comprobar.Expect(AirCatch.Time(100, 0), Comprobar.CloseTo(0.9, 1e-9));
            foreach (var (height, falling) in new[] { (5.0, 8.0), (20.0, 22.0), (60.0, 10.0) })
            {
                Comprobar.Expect(falling * AirCatch.Time(height, falling), Comprobar.LessThan(height));
            }
            var (back, side, down) = AirCatch.At(1, 2, 40);
            Comprobar.Expect(back + side + down, Comprobar.CloseTo(0, 1e-9));
            double last = double.PositiveInfinity;
            for (double k = 0; k <= 1; k += 0.1)
            {
                var at = AirCatch.At(k, 2, 5);
                Comprobar.Expect(at.Down, Comprobar.LessThan(5.0));
                Comprobar.Expect(at.Back, Comprobar.LessThan(last));
                last = at.Back;
            }
        });
        Comprobar.Test("charco chico (1 × 1): la acuática no cabe", () =>
        {
            var w = new SummonSpotTestYard();
            w.Pools.Add((1.5, -0.5, 2.5, 0.5, 1.0));
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._fish, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Water);
            Comprobar.Expect(p, Comprobar.IsNull);
            Comprobar.Expect(why, SummonRefusal.Space);
        });
        Comprobar.Test("estanque: la acuática sale en el agua", () =>
        {
            var w = new SummonSpotTestYard();
            w.Pools.Add((0.5, -4.0, 8.0, 4.0, 1.2));
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._fish, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Water);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p.Medium, SummonMedium.Water);
            // Sobre la superficie.
            Comprobar.Expect(p.Point.Length, Comprobar.CloseTo(SummonSpotTestLib._r + 1.2, 1e-3));
        });
        Comprobar.Test("estanque poco hondo: no alcanza para nadar", () =>
        {
            var w = new SummonSpotTestYard();
            w.Pools.Add((0.5, -4.0, 8.0, 4.0, 0.2));
            var (p, _) = SummonSpot.Find(w, SummonSpotTestLib._fish, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Water);
            Comprobar.Expect(p, Comprobar.IsNull);
        });
        Comprobar.Test("en el lomo de un titán sale sobre el lomo", () =>
        {
            var w = new SummonSpotTestYard();
            w.Decks.Add((-6.0, -6.0, 6.0, 6.0, 40.0));
            var me = SummonSpotTestLib._at(w, 0.0, 0.0);
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: me, forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p.Point.Length, Comprobar.CloseTo(SummonSpotTestLib._r + 40L, 1e-3));
        });
        Comprobar.Test("agua puesta en el lomo, si alcanza: la acuática sale ahí", () =>
        {
            var w = new SummonSpotTestYard();
            w.Decks.Add((-10.0, -10.0, 10.0, 10.0, 40.0));
            w.Pools.Add((0.5, -3.0, 6.0, 3.0, 0.8));
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._fish, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Water);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p.Point.Length, Comprobar.CloseTo(SummonSpotTestLib._r + 40.8, 1e-3));
        });
        Comprobar.Test("borde del lomo: no sale colgando en el vacío", () =>
        {
            // Lomo angosto que termina a 1 u delante; detrás de ti sí hay lomo.
            var w = new SummonSpotTestYard();
            w.Decks.Add((-8.0, -0.4, 1.0, 0.4, 40.0));
            var (p, _) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            // Delante cae al vacío; a los lados también (0,8 u de ancho): solo
            // cabe detrás, sobre el lomo.
            Comprobar.Expect(p, Comprobar.IsNotNull);
            Comprobar.Expect(p.Point.Length, Comprobar.CloseTo(SummonSpotTestLib._r + 40L, 1e-3));
            Comprobar.Expect(p.Point.X, Comprobar.LessThan(0L));
        });
        Comprobar.Test("hueco estrecho entre muros: no cabe", () =>
        {
            // Un pasillo de 0,3 u: alrededor todo es muro.
            var w = new SummonSpotTestYard();
            w.Walls.Add((-20.0, -20.0, 20.0, -0.15));
            w.Walls.Add((-20.0, 0.15, 20.0, 20.0));
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(p, Comprobar.IsNull);
            Comprobar.Expect(why, SummonRefusal.Space);
        });
        Comprobar.Test("si delante hay un muro, prueba alrededor", () =>
        {
            var w = new SummonSpotTestYard();
            w.Walls.Add((0.5, -0.8, 1.0, 0.8));
            var (p, why) = SummonSpot.Find(w, SummonSpotTestLib._deer, me: SummonSpotTestLib._at(w, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(why, Comprobar.IsNull);
            Comprobar.Expect(p, Comprobar.IsNotNull);
        });
        Comprobar.Test("por medio: en el agua solo las que nadan; en el aire las que vuelan", () =>
        {
            var w = new SummonSpotTestYard();
            w.Pools.Add((-20.0, -20.0, 20.0, 20.0, 3.0));
            var me = SummonSpotTestLib._at(w, 0.0, 0.0);
            Comprobar.Expect(SummonSpot.Find(w, SummonSpotTestLib._deer, me: me, forward: SummonSpotTestLib._fwd, here: SummonMedium.Water).Item2, SummonRefusal.Medium);
            Comprobar.Expect(SummonSpot.AllowedIn(SummonSpotTestLib._deer, SummonMedium.Air), Comprobar.IsFalse);
            Comprobar.Expect(SummonSpot.AllowedIn(SummonSpotTestLib._fish, SummonMedium.Air), Comprobar.IsFalse);
            Comprobar.Expect(SummonSpot.AllowedIn(SummonSpotTestLib._hawk, SummonMedium.Air), Comprobar.IsTrue);
            Comprobar.Expect(SummonSpot.AllowedIn(SummonSpotTestLib._hawk, SummonMedium.Ground), Comprobar.IsTrue);
            Comprobar.Expect(SummonSpot.AllowedIn(SummonSpotTestLib._fish, SummonMedium.Ground), Comprobar.IsFalse);
        });
        Comprobar.Test("el ave flota posada sobre el agua y se posa en el suelo", () =>
        {
            var bird = SummonNeed.Bird(0.9);
            var pond = new SummonSpotTestYard();
            pond.Pools.Add((-20.0, -20.0, 20.0, 20.0, 3.0));
            var (p, _) = SummonSpot.Find(pond, bird, me: SummonSpotTestLib._at(pond, 0.0, 0.0) * ((SummonSpotTestLib._r + 3L) / SummonSpotTestLib._r), forward: SummonSpotTestLib._fwd, here: SummonMedium.Water);
            Comprobar.Expect(p.Medium, SummonMedium.Water);
            var @field = new SummonSpotTestYard();
            var (q, _) = SummonSpot.Find(@field, bird, me: SummonSpotTestLib._at(@field, 0.0, 0.0), forward: SummonSpotTestLib._fwd, here: SummonMedium.Ground);
            Comprobar.Expect(q.Medium, SummonMedium.Ground);
        });
    }
}
