// Traducido de test/features/villages/grand_house_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class GrandHouseTestLib
{

    /// <summary>Las casas con carácter en las aldeas (`aldeas_y_liga.md` §17.4).</summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        var ids = DartList<string>.Unmodifiable(new string[]
        {
            FolkHouses.Farm,
            FolkHouses.Inn,
            FolkHouses.Sage,
            FolkHouses.Forge,
        });
        var grounds = DartList<(string, System.Func<double, double, double>)>.Of(new (string, System.Func<double, double, double>)[]
        {
            ("llano", (System.Func<double, double, double>)((double u, double v) => 5.0)),
            ("loma hacia el frente", (System.Func<double, double, double>)((double u, double v) => 5L + 0.12 * u)),
            ("loma hacia el fondo", (System.Func<double, double, double>)((double u, double v) => 5L - 0.12 * u)),
            ("loma de costado", (System.Func<double, double, double>)((double u, double v) => 5L + 0.1 * v)),
        });
        foreach (var id in ids)
        {
            foreach (var it1_ in grounds)
            {
                var gname = it1_.Item1;
                var ground = it1_.Item2;
                Comprobar.Test($"{id} en {gname}: se entra, se llega adentro y se sale", () =>
                {
                    var plan = FolkHouses.Grand(id: id, u: 0.0, v: 0.0, yaw: 0.0, heightAt: ground);
                    var hs = plan.House;
                    var @base = new BuildBase(1L, Vector3.Create(0.0, r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
                    var f = @base.Frame;
                    double g(double x, double z)
                    {
                        var (u, v) = plan.UvOf(x, z);
                        return ground(u, v) - plan.H0;
                    }
                    var pieces = D.Build(new DartList<PieceRecord>(), l2_ =>
                    {
                        foreach (var it3_ in plan.Pieces.Indexed)
                        {
                            long i = it3_.Item1;
                            (double H, string Type, double X, double Yaw, double Z) p = it3_.Item2;
                            l2_.Add(new PieceRecord(id: i + 1, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
                        }
                    });
                    var solids = new SceneryObstacles();
                    void setDoor(bool open)
                    {
                        solids.Put("casa", PieceRecords.Solids(@base, pieces, open: D.Build(new DartSet<long>(), l4_ =>
                        {
                            if (open)
                            {
                                l4_.Add(hs.Door + 1);
                            }
                        }), groundAt: g));
                    }
                    var yard = new ProbeYard(@base, pieces, ground: (Vector3 d) =>
                    {
                        (double H, double X, double Z) p = f.ToLocal(d * (r + 6L));
                        return f.ToWorld(p.X, p.Z, g(p.X, p.Z)).Length;
                    }, push: solids.Push);
                    (double H, double X, double Z) o = hs.Outside;
                    (double H, double X, double Z) t = hs.Threshold;
                    (double H, double X, double Z) st = hs.Stand;
                    setDoor(true);
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) into = ObraProbeLib.ProbeWalk(yard, o.X, o.Z, 0.0, 1.0, seconds: 7.0, h: o.H, boost: false, reach: t.Z - o.Z + 0.5);
                    Comprobar.Expect(into.Z, Comprobar.GreaterThan(t.Z + 0.35), reason: $"no entra: {D.S(into.X)}, {D.S(into.Z)}, pies {D.S(into.Feet)}");
                    Comprobar.Expect(into.Feet, Comprobar.CloseTo(0L, 0.08), reason: "no pisa el piso");
                    double dx = st.X - into.X;
                    double dz = st.Z - into.Z;
                    double len = System.Math.Sqrt(dx * dx + dz * dz);
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) there = ObraProbeLib.ProbeWalk(yard, into.X, into.Z, dx, dz, seconds: 3.0, h: 0.0, boost: false, reach: System.Math.Max(0.02, len - 0.05));
                    Comprobar.Expect(System.Math.Sqrt(D.Pow(there.X - st.X, 2L) + D.Pow(there.Z - st.Z, 2L)), Comprobar.LessThan(0.2), reason: "se traba adentro");
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) @out = ObraProbeLib.ProbeWalk(yard, st.X, st.Z, t.X - st.X, t.Z - st.Z, seconds: 5.0, h: 0.0, boost: false);
                    Comprobar.Expect(@out.Z, Comprobar.LessThan(t.Z - 0.3), reason: "no sale");
                    setDoor(false);
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) shut = ObraProbeLib.ProbeWalk(yard, o.X, o.Z, 0.0, 1.0, seconds: 7.0, h: o.H, boost: false);
                    Comprobar.Expect(shut.Z, Comprobar.LessThan(t.Z), reason: "atraviesa la hoja");
                });
            }
            Comprobar.Test($"{id}: toda puerta tiene hoja y lo del patio toca el suelo", () =>
            {
                var plan = FolkHouses.Grand(id: id, u: 0.0, v: 0.0, yaw: 0.0, heightAt: (double u, double v) => 5L + 0.1 * v);
                var hs = plan.House;
                foreach (long i in D.Build(new DartList<long>(), l5_ =>
                {
                    l5_.Add(hs.Door);
                    l5_.AddAll(hs.OtherDoors);
                }))
                {
                    Comprobar.Expect(PieceRecords.LeafIds, Comprobar.Contains(plan.Pieces[i].Type));
                }
                foreach ((double H, string Type, double X, double Yaw, double Z) p in plan.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p2) => p2.Type == Pieces.VallaTablas))
                {
                    var (_, v) = plan.UvOf(p.X, p.Z);
                    Comprobar.Expect(p.H, Comprobar.LessThanOrEqualTo(5L + 0.1 * v - plan.H0 + 1e-6));
                }
            });
        }
        Comprobar.Group("en el mundo de la semilla 42", () =>
        {
            VillageWorld world = default;
            Comprobar.SetUpAll(() =>
            {
                var bare = new PlanetConfig(seed: 42L);
                world = VillagePlanner.Build(bare.WithAtlas(AtlasBuilder.Build(bare)));
            });
            Comprobar.Test("hay de las cuatro, y ninguna pisa a otra casa", () =>
            {
                var n = new DartMap<string, long>();
                long towns = 0;
                long none = 0;
                foreach (var v in world.Villages)
                {
                    if (v.Plans.IsEmpty)
                    {
                        continue;
                    }
                    var houses = D.Build(new DartList<FolkPlan>(), l6_ =>
                    {
                        foreach (var p in v.Plans)
                        {
                            if (p.House is not null)
                            {
                                l6_.Add(p);
                            }
                        }
                    });
                    var grand = houses.Where((FolkPlan p) => p.House.Grand is not null).ToList();
                    if ((v.Kind != VillageKind.Hamlet) && houses.IsNotEmpty)
                    {
                        towns++;
                        if (grand.IsEmpty)
                        {
                            none++;
                        }
                    }
                    foreach (var a in grand)
                    {
                        n[a.House.Grand] = (n.Get(a.House.Grand) ?? 0) + 1;
                        var hs = a.House;
                        foreach (var b in houses)
                        {
                            if (D.Identical(a, b))
                            {
                                continue;
                            }
                            // Ninguna pieza de la otra dentro de esta huella.
                            foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                            {
                                var (u, w) = b.UvOf(p.X, p.Z);
                                double du = u - a.U;
                                double dv = w - a.V;
                                double sn = System.Math.Sin(a.Yaw);
                                double cs = System.Math.Cos(a.Yaw);
                                double x = du * sn - dv * cs;
                                double z = (-du) * cs - dv * sn;
                                Comprobar.Expect(System.Math.Abs(x) < hs.HalfWidth && System.Math.Abs(z) < hs.HalfDepth, Comprobar.IsFalse, reason: $"{v.Name}: {p.Type} dentro de {D.S(hs.Grand)}");
                            }
                        }
                    }
                }
                D.Print($"con carácter: {D.S(n)} en {towns} aldeas (sin ninguna: {none})");
                foreach (var id in ids)
                {
                    Comprobar.Expect(n.Get(id) ?? 0, Comprobar.GreaterThan(3L), reason: id);
                }
            });
            Comprobar.Test("los techos tapan la lluvia y el patio no", () =>
            {
                var v = world.Villages.FirstWhere((Village v2) => v2.Plans.Any((FolkPlan p) => (p.House is { } t7_ ? t7_.Grand : default(string)) == FolkHouses.Farm));
                long i = v.Plans.IndexWhere((FolkPlan p) => (p.House is { } t8_ ? t8_.Grand : default(string)) == FolkHouses.Farm);
                var b = new FolkBuilt(v, i, v.Plans[i], r);
                var hs = b.House;
                var inn = b.Base.Frame.ToWorld(hs.Stand.X, hs.Stand.Z, 0.3);
                Comprobar.Expect(b.RoofTop(inn.Normalized()), Comprobar.IsNotNull);
                Comprobar.Expect(b.InRoof(inn), Comprobar.IsFalse, reason: "la cámara cabe adentro");
                Comprobar.Expect(b.FloorCovers(inn), Comprobar.IsTrue);
                // El huerto: la esquina de atrás a la derecha de la huella.
                var yard = b.Base.Frame.ToWorld(hs.HalfWidth - 0.4, hs.HalfDepth - 0.4, 0.0);
                Comprobar.Expect(b.RoofTop(yard.Normalized()), Comprobar.IsNull);
                Comprobar.Expect(b.FloorCovers(yard), Comprobar.IsFalse);
            });
        });
    }
}
