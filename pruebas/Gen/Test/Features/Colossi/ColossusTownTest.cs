// Traducido de test/features/colossi/colossus_town_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;
using Building = global::Worldloom.Features.Villages.Domain.Building;

public static partial class ColossusTownTestLib
{

    /// <summary>El pueblo del lomo (`colosales.md` §10.3).</summary>
    public static void MainOf()
    {
        var kind = ColossusKind.Tortuga;
        var town = ColossusTown.Of(kind, 42L);
        var collider = new ColossusCollider(kind);
        Comprobar.Test("solo la tortuga lleva pueblo, y es el mismo cada vez", () =>
        {
            foreach (var k in ColossusKind.Values)
            {
                Comprobar.Expect(ColossusTown.Of(k, 42L) is null, !k.HasTown);
            }
            var again = ColossusTown.Of(kind, 42L);
            Comprobar.Expect(again.Village.Name, town.Village.Name);
            Comprobar.Expect(again.Village.Culture, town.Village.Culture);
            for (long i = 0; i < town.Village.Buildings.Length; i++)
            {
                var a = town.Village.Buildings[i];
                var b = again.Village.Buildings[i];
                Comprobar.Expect((a.U, a.V, a.Yaw, a.Width), (b.U, b.V, b.Yaw, b.Width));
            }
            Comprobar.Expect(D.Build(new DartList<string>(), l1_ =>
            {
                foreach (var p in town.Village.People)
                {
                    l1_.Add(p.Name);
                }
            }), D.Build(new DartList<string>(), l2_ =>
            {
                foreach (var p in again.Village.People)
                {
                    l2_.Add(p.Name);
                }
            }));
            Comprobar.Expect(town.Village.Name, Comprobar.StartsWith("Lomo de "));
            var kinds = town.Village.Buildings.Map((System.Func<Building, BuildingKind>)((Building b) => b.Kind)).ToList();
            Comprobar.Expect(kinds.Where((BuildingKind k) => k == BuildingKind.Market), Comprobar.HasLength(1L));
            Comprobar.Expect(kinds.Where((BuildingKind k) => k == BuildingKind.Sage), Comprobar.HasLength(1L));
            var roles = town.Village.People.Map((System.Func<Villager, VillagerRole>)((Villager p) => p.Role)).ToList();
            Comprobar.Expect(roles, DartList<VillagerRole>.Of(new VillagerRole[]
            {
                VillagerRole.Trader,
                VillagerRole.Sage,
                VillagerRole.Neighbor,
                VillagerRole.Neighbor,
                VillagerRole.Neighbor,
            }));
            Comprobar.Expect(town.Village.People.Map((System.Func<Villager, string>)((Villager p) => p.Id)).ToSet(), Comprobar.HasLength(5L));
        });
        Comprobar.Test("el campamento cabe en la plaza plana", () =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in ColossusTown.Camp)
            {
                Comprobar.Expect(collider.DeckHeight(p.X * 1.3, p.Z * 1.3), Comprobar.CloseTo(town.Deck, 1e-6));
            }
        });
        Comprobar.Test("la malla va del piso de la plaza a la vigía, en pocos dibujos", () =>
        {
            (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid) m = ColossusTownMesh.Build();
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            double far = 0.0;
            long tris = 0;
            foreach (var c in D.Build(new DartList<MeshArraysOfMeshArrays>(), l3_ =>
            {
                l3_.AddAll(m.Solid);
                l3_.AddAll(m.Lamps);
            }))
            {
                tris += c.TriangleCount;
                float[] p = c.Positions;
                for (long i = 0; i < p.Length; i += 3L)
                {
                    lo = System.Math.Min(lo, (double)p[i + 1]);
                    hi = System.Math.Max(hi, (double)p[i + 1]);
                    far = System.Math.Max(far, System.Math.Sqrt((double)p[i] * (double)p[i] + (double)p[i + 2] * (double)p[i + 2]));
                }
            }
            D.Print(($"campamento: {tris} triángulos en {m.Solid.Length} + " + $"{m.Lamps.Length} mallas, alto {D.S(lo)}..{D.S(hi)}, radio {D.S(far)}, " + $"{D.DivInt(ColossusTownMesh.Solids.Length, Obstacle.Stride)} choques"));
            Comprobar.Expect(m.Solid.Length + m.Lamps.Length, Comprobar.LessThanOrEqualTo(6L));
            // Los pilotes bajan un poco dentro del caparazón.
            Comprobar.Expect(lo, Comprobar.GreaterThan(-1.6));
            Comprobar.Expect(hi, Comprobar.InInclusiveRange(3L, 5L));
            Comprobar.Expect(far, Comprobar.LessThan(6L));
        });
        Comprobar.Test("la gente: tendero y maestra quietos; los vecinos van y vuelven", () =>
        {
            var pose = new TownPose();
            foreach (long i in DartList<long>.Of(new long[] { 0L, 1L }))
            {
                town.Pose(i, 0.0, pose);
                var a = Vector2.Create(pose.X, pose.Z);
                town.Pose(i, 23.5, pose);
                Comprobar.Expect(Vector2.Create(pose.X, pose.Z).DistanceTo(a), Comprobar.LessThan(1e-9));
                Comprobar.Expect(pose.Moving, Comprobar.IsFalse);
            }
            foreach (long i in DartList<long>.Of(new long[] { 2L, 3L, 4L }))
            {
                bool moved = false;
                bool still = false;
                var start = new Vector2(default(Vector2.CtorZero));
                town.Pose(i, 0.0, pose);
                start.SetValues(pose.X, pose.Z);
                for (double t = 0.0; t < ColossusTown.Cycle; t += 0.5)
                {
                    town.Pose(i, t, pose);
                    if (pose.Moving)
                    {
                        moved = true;
                    }
                    if (!pose.Moving)
                    {
                        still = true;
                    }
                    // Nunca sale de la plaza.
                    Comprobar.Expect(System.Math.Sqrt(pose.X * pose.X + pose.Z * pose.Z), Comprobar.LessThan(7L));
                }
                Comprobar.Expect(moved && still, Comprobar.IsTrue);
                town.Pose(i, ColossusTown.Cycle, pose);
                Comprobar.Expect(Vector2.Create(pose.X, pose.Z).DistanceTo(start), Comprobar.LessThan(1e-6));
            }
        });
        Comprobar.Test("se sube a pie: plataforma baja, puente y plataforma alta", () =>
        {
            const double r = 12500.0;
            // La plaza en el polo de un planeta: el marco del cuerpo sin girar.
            var @base = new BuildBase(1L, Vector3.Create(0.0, r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
            var f = @base.Frame;
            var all = D.Build(new DartList<PieceRecord>(), l4_ =>
            {
                foreach (var it5_ in ColossusTown.Camp.Indexed)
                {
                    long i = it5_.Item1;
                    (double H, string Type, double X, double Yaw, double Z) p = it5_.Item2;
                    l4_.Add(new PieceRecord(id: i, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
                }
            });
            var solids = new SceneryObstacles();
            float[] s = DartTyped.Float32ListFromList(ColossusTownMesh.Solids);
            for (long i = 0; i < s.Length; i += Obstacle.Stride)
            {
                s[i + 1] = (float)((double)s[i + 1] + r);
            }
            solids.Put("campamento", s);
            var yard = new ProbeYard(@base, all, ground: (Vector3 d) =>
            {
                (double H, double X, double Z) p = f.ToLocal(d * r);
                return f.ToWorld(p.X, p.Z, 0.0).Length;
            }, push: solids.Push);
            (double, double) at(double cx, double cz)
            {
                return (cx * 0.7 - ColossusTown.HalfX, cz * 0.7 - ColossusTown.HalfZ);
            }
            var (x, z) = at(1.5, -1.0);
            double h = 0.0;
            foreach (var it6_ in DartList<(double, double, long)>.Unmodifiable(new (double, double, long)[]
            {
                (1.5, 1.5, 1L),
                (3.3, 2.4, 1L),
                (7.5, 2.5, 2L),
                (10.0, 1.9, 2L),
            }))
            {
                double cx = it6_.Item1;
                double cz = it6_.Item2;
                long level = it6_.Item3;
                var (tx, tz) = at(cx, cz);
                double dx = tx - x;
                double dz = tz - z;
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) end = ObraProbeLib.ProbeWalk(yard, x, z, dx, dz, seconds: 8.0, h: h, boost: false, reach: System.Math.Sqrt(dx * dx + dz * dz));
                Comprobar.Expect(Vector2.Create(end.X - tx, end.Z - tz).Length, Comprobar.LessThan(0.35), reason: $"se traba camino a ({D.S(cx)}, {D.S(cz)}): {D.S(end.X)}, {D.S(end.Z)}");
                Comprobar.Expect(end.Feet, Comprobar.CloseTo(level * BuildGrid.Level, 0.1), reason: $"piso en ({D.S(cx)}, {D.S(cz)})");
                _ = (x, z, h) = (end.X, end.Z, end.Feet);
            }
        });
        Comprobar.Test("el tendero y la maestra están parados en su piso, sin tocar nada", () =>
        {
            var pose = new TownPose();
            var solids = new SceneryObstacles();
            solids.Put("c", ColossusTownMesh.Solids);
            foreach (long i in DartList<long>.Of(new long[] { 0L, 1L }))
            {
                town.Pose(i, 0.0, pose);
                double? top = ColossusTown.Walkway.FloorAt(pose.X, pose.Z, pose.Y + 0.05);
                Comprobar.Expect(top, Comprobar.CloseTo(pose.Y, 0.06), reason: $"vecino {i}");
                Comprobar.Expect(solids.Push(Vector3.Create(pose.X, pose.Y + 0.25, pose.Z), 0.08), Comprobar.IsNull, reason: $"vecino {i} dentro de algo");
            }
        });
    }
}
