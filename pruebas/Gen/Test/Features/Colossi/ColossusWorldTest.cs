// Traducido de test/features/colossi/colossus_world_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class ColossusWorldTestLib
{
    public const double _r = 12500.0;

    /// <summary>Una ruta recta por el ecuador de [length] u (un punto cada 50 u).</summary>
    public static ColossusRoute _straight(double length = 4000.0)
    {
        long n = D.Ceil((length / 50L));
        return new ColossusRoute(D.Build(new DartList<Vector3>(), l1_ =>
        {
            for (long i = 0; i <= n; i++)
            {
                l1_.Add(Vector3.Create(System.Math.Cos((i * 50) / ColossusWorldTestLib._r), 0.0, System.Math.Sin((i * 50) / ColossusWorldTestLib._r)));
            }
        }), ColossusWorldTestLib._r);
    }

    public static double _flat(Vector3 d)
    {
        return ColossusWorldTestLib._r;
    }

    /// <summary>Si alguna forma empuja a una esfera de [radius] en [p].</summary>
    public static bool _pushed(DartList<double> data, Vector3 p, double radius)
    {
        for (long i = 0; i < data.Length; i += Obstacle.Stride)
        {
            var o = new Obstacle(Vector3.Create(data[i], data[i + 1], data[i + 2]), Vector3.Create(data[i + 3], data[i + 4], data[i + 5]), data[i + 6], halfLength: data[i + 7], squash: data[i + 8]);
            if (o.Push(p, radius) is not null)
            {
                return true;
            }
        }
        return false;
    }

    public static void MainOf()
    {
        Comprobar.Group("Lomo y choque (colosales.md §9.1)", () =>
        {
            ColossusWalker w = default;
            ColossusCollider c = default;
            var kind = ColossusKind.Tortuga;
            Comprobar.SetUp(() =>
            {
                w = new ColossusWalker(ColossusWorldTestLib._straight(), ColossusWorldTestLib._flat, scale: kind.Scale);
                for (long i = 0; i < 30L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                var o2_ = new ColossusCollider(kind);
                o2_.Update(w);
                c = o2_;
            });
            Comprobar.Test("es un poco más grande: ~250 u de alto", () =>
            {
                Comprobar.Expect(kind.Height, Comprobar.CloseTo(250L, 1L));
                var pose = c.Pose;
                double top = c.DeckHeight(0.0, 0.0).Value;
                Comprobar.Expect(top, Comprobar.CloseTo(kind.PlazaY * kind.Scale + ColossusCollider.Skin, 1e-6));
                // El lomo, en el mundo, sobre el suelo a la altura de la plaza.
                double r = c.DeckRadius(pose.Origin.Normalized()).Value;
                Comprobar.Expect(r - ColossusWorldTestLib._r, Comprobar.CloseTo(top, 3L));
            });
            Comprobar.Test("la plaza es plana y del tamaño de una base grande", () =>
            {
                double s = kind.Scale;
                double h0 = c.DeckHeight(0.0, 0.0).Value;
                double rx = kind.ShellW * kind.Plaza * s;
                double rz = kind.ShellL * kind.Plaza * s;
                Comprobar.Expect(rx, Comprobar.GreaterThan(70L));
                Comprobar.Expect(rz, Comprobar.GreaterThan(100L));
                foreach (var it3_ in DartList<(double, double)>.Of(new (double, double)[]
                {
                    (rx * 0.9, 0.0),
                    (0.0, rz * 0.9),
                    ((-rx) * 0.6, rz * 0.6),
                }))
                {
                    double x = it3_.Item1;
                    double z = it3_.Item2;
                    Comprobar.Expect(c.DeckHeight(x, z), Comprobar.CloseTo(h0, 1e-6));
                }
                // Afuera de la plaza el lomo baja hacia el borde.
                double @out = c.DeckHeight(0.0, kind.ShellL * 0.85 * s).Value;
                Comprobar.Expect(@out, Comprobar.LessThan(h0 - 20L));
                // Más allá de lo caminable: pared (no hay suelo).
                Comprobar.Expect(c.DeckHeight(0.0, kind.ShellL * 0.97 * s), Comprobar.IsNull);
            });
            Comprobar.Test("el lomo no empuja a quien camina arriba, el costado sí", () =>
            {
                float[] data = c.Obstacles(w);
                var pose = c.Pose;
                double s = kind.Scale;
                long @checked = 0;
                for (long i = -8; i <= 8; i++)
                {
                    for (long j = -8; j <= 8; j++)
                    {
                        double x = ((double)i / 8) * kind.ShellW * s;
                        double z = ((double)j / 8) * kind.ShellL * s;
                        if (kind.Radial(x / s, z / s) > 0.85)
                        {
                            continue;
                        }
                        double h = c.DeckHeight(x, z).Value;
                        var p = pose.ToWorld(Vector3.Create(x, h + 0.25, z));
                        Comprobar.Expect(ColossusWorldTestLib._pushed(D.Wide(data), p, 0.2), Comprobar.IsFalse, reason: $"({D.S(x)}, {D.S(z)})");
                        @checked++;
                    }
                }
                Comprobar.Expect(@checked, Comprobar.GreaterThan(100L));
                // Contra el costado, bajo el borde (el vientre): choca. Sobre el
                // borde, lo de adentro sube al lomo (`ColossusCollider.above`).
                var side = pose.ToWorld(Vector3.Create(kind.ShellW * 0.9 * s, kind.RimY * 0.6 * s, 0.0));
                Comprobar.Expect(c.Above(pose.ToWorld(Vector3.Create(kind.ShellW * 0.5 * s, kind.RimY * s + 2L, 0.0))), Comprobar.IsTrue);
                Comprobar.Expect(ColossusWorldTestLib._pushed(D.Wide(data), side, 0.2), Comprobar.IsTrue);
                // Junto a un pie: choca con la pata.
                var foot = w.Foot(0L) + (w.Up * 20.0);
                Comprobar.Expect(ColossusWorldTestLib._pushed(D.Wide(data), foot, 0.2), Comprobar.IsTrue);
                // Lejos: nada.
                Comprobar.Expect(ColossusWorldTestLib._pushed(D.Wide(data), pose.ToWorld(Vector3.Create(600.0, 5.0, 0.0)), 0.2), Comprobar.IsFalse);
            });
            Comprobar.Test("quien va parado en el lomo se mueve con él", () =>
            {
                var before = c.Pose;
                var p = before.ToWorld(Vector3.Create(10.0, c.DeckHeight(10.0, -20.0).Value, -20.0));
                Comprobar.Expect(c.Above(p), Comprobar.IsTrue);
                for (long i = 0; i < 5L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                c.Update(w);
                var q = c.Carry(p, before);
                double moved = q.DistanceTo(p);
                Comprobar.Expect(moved, Comprobar.InInclusiveRange(10L, 20L));
                // ~3 u/s × 5 s
                var l0 = before.ToLocal(p);
                var l1 = c.Pose.ToLocal(q);
                Comprobar.Expect(l1.DistanceTo(l0), Comprobar.LessThan(1e-2));
                Comprobar.Expect(c.Above(q), Comprobar.IsTrue);
                // Bajo la panza, no está «arriba».
                Comprobar.Expect(c.Above(c.Pose.ToWorld(Vector3.Create(0.0, 5.0, 0.0))), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Rumbo: se desvía de lo importante (§9.2)", () =>
        {
            var route = ColossusWorldTestLib._straight();
            Vector3 onRoute(double s, double side)
            {
                var p = route.At(s);
                var right = p.Cross(D.Also(Vector3.Create(0.0, 0.0, 0.0), o4_ => { o4_.SetValues(-p.Z, 0.0, p.X); }));
                var o5_ = (p + (right.Normalized() * (side / ColossusWorldTestLib._r)));
                o5_.Normalize();
                return o5_;
            }
            Comprobar.Test("sin nada adelante, sigue", () =>
            {
                var far = new ProtectedZone(default(ProtectedZone.CtorAt), onRoute(3000.0, 0.0), 40.0);
                Comprobar.Expect(ColossusSteer.Detour(route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { far }), 175.0), Comprobar.IsNull);
                var aside = new ProtectedZone(default(ProtectedZone.CtorAt), onRoute(400.0, 600.0), 40.0);
                Comprobar.Expect(ColossusSteer.Detour(route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { aside }), 175.0), Comprobar.IsNull);
            });
            Comprobar.Test("una base en el camino: rodea por el otro lado y vuelve", () =>
            {
                const double half = 175.0;
                var @base = new ProtectedZone(default(ProtectedZone.CtorAt), onRoute(500.0, 30.0), 40.0);
                var d = ColossusSteer.Detour(route, 100.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }), half);
                // Sale de donde está y llega a donde iba.
                Comprobar.Expect(d.At(0.0).DistanceTo(route.At(100.0)), Comprobar.LessThan(1e-4));
                Comprobar.Expect(d.At(d.Length).DistanceTo(route.At(route.Length)), Comprobar.LessThan(1e-4));
                // Nunca pasa más cerca que el radio + medio ancho.
                var c = Vector3.Create(@base.X, @base.Y, @base.Z);
                for (double s = 0.0; s <= d.Length; s += 5L)
                {
                    double gap = System.Math.Acos(D.Clamp((double)d.At(s).Dot(c), -1.0, 1.0)) * ColossusWorldTestLib._r;
                    Comprobar.Expect(gap, Comprobar.GreaterThan(@base.Radius + half), reason: $"s = {D.S(s)}");
                }
                // Determinista.
                var again = ColossusSteer.Detour(route, 100.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }), half);
                Comprobar.Expect(again.Points.Length, d.Points.Length);
                for (long i = 0; i < d.Points.Length; i++)
                {
                    Comprobar.Expect(again.Points[i], d.Points[i]);
                }
            });
            Comprobar.Test("si un lado no se puede pisar, va por el otro", () =>
            {
                var @base = new ProtectedZone(default(ProtectedZone.CtorAt), onRoute(500.0, 0.0), 40.0);
                var d = ColossusSteer.Detour(route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }), 175.0);
                var mid = d.At(d.Length * 0.13);
                double side = D.Sign(mid.Dot(Vector3.Create(0.0, 1.0, 0.0)));
                // el ecuador: y = 0
                bool walkable(Vector3 v)
                {
                    return v.Y * side <= 1e-6;
                }
                var other = ColossusSteer.Detour(route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }), 175.0, walkable: walkable);
                Comprobar.Expect(D.Sign(other.At(other.Length * 0.13).Y), -side);
                // Encerrado de los dos lados: no hay desvío.
                Comprobar.Expect(ColossusSteer.Detour(route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base }), 175.0, walkable: (Vector3 v) => System.Math.Abs(v.Y) < 1e-4), Comprobar.IsNull);
            });
            Comprobar.Test("mira cada 6 s y su estado va y vuelve por JSON", () =>
            {
                var @base = new ProtectedZone(default(ProtectedZone.CtorAt), onRoute(500.0, 0.0), 40.0);
                var s = new ColossusSteer(halfWidth: 175.0);
                Comprobar.Expect(s.Update(0.0, route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base })), Comprobar.IsNotNull);
                Comprobar.Expect(s.Update(3.0, route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base })), Comprobar.IsNull);
                // aún no mira
                Comprobar.Expect(s.Update(6.5, route, 0.0, DartList<ProtectedZone>.Of(new ProtectedZone[] { @base })), Comprobar.IsNotNull);
                Comprobar.Expect(s.Detours, 2L);
                var back = ColossusSteer.FromJson(s.ToJson(), 175.0);
                Comprobar.Expect(back.ToJson(), s.ToJson());
            });
        });
        Comprobar.Group("Especies (§9.4)", () =>
        {
            Comprobar.Test("cada una con su malla, dentro del presupuesto", () =>
            {
                foreach (var k in ColossusKind.Values)
                {
                    var near = new ColossusMesh(kind: k);
                    var far = new ColossusMesh(kind: k, reduced: true);
                    D.Print(($"{k.Label}: {near.Arrays.TriangleCount} / " + $"{far.Arrays.TriangleCount} triángulos"));
                    Comprobar.Expect(near.Arrays.TriangleCount, Comprobar.InInclusiveRange(k.Fins ? 3000L : 4000L, 20000L));
                    Comprobar.Expect(far.Arrays.TriangleCount, Comprobar.LessThan(2000L));
                    var p = near.Arrays.Positions;
                    // Cuernos y lucecitas junto a la cabeza (§12.6.7).
                    for (long i = 1; i < p.Length; i += 3L)
                    {
                        Comprobar.Expect(p[i], Comprobar.LessThan(k.TopY + 90L));
                    }
                    Comprobar.Expect(ColossusKind.ByName(k.EnumName), k);
                }
            });
            Comprobar.Test("semilla 42: hay colosales en otros continentes", () =>
            {
                var config = new PlanetConfig(seed: 42L);
                var atlas = AtlasBuilder.Build(config);
                config = config.WithAtlas(atlas);
                var map = TerrainCostMap.Build(config, zones: ProtectedZones.FromAtlas(atlas));
                var start = TerrainSampler.StartDirection.Normalized();
                long home = (long)map.Continents[map.CellOf(start.X, start.Y, start.Z)];
                var others = D.Build(new DartList<(ColossusKind, ColossusRoute)>(), l6_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in ColossusPlan.Lands(map, 42L, home))
                    {
                        l6_.Add((t.Kind, t.Route));
                    }
                });
                D.Print($"otros colosales: {D.S(D.Build(new DartList<string>(), l7_ =>
                {
                    foreach (var it8_ in others)
                    {
                        var k = it8_.Item1;
                        var r = it8_.Item2;
                        l7_.Add($"{k.Label} {D.Round(r.Length)} u");
                    }
                }))}");
                Comprobar.Expect(others, Comprobar.IsNotEmpty);
                foreach (var it9_ in others)
                {
                    var r = it9_.Item2;
                    var p = ((Vector3)(object)r.Points.First);
                    Comprobar.Expect((long)map.Continents[map.CellOf(p.X, p.Y, p.Z)], Comprobar.IsNot(home));
                }
                // Lejos uno del otro (cada uno en su corredor).
                if (others.Length >= 2)
                {
                    var a = ((Vector3)(object)others[0].Item2.Points.First);
                    var b = ((Vector3)(object)others[1].Item2.Points.First);
                    Comprobar.Expect(System.Math.Acos(D.Clamp((double)a.Dot(b), -1.0, 1.0)) * ColossusWorldTestLib._r, Comprobar.GreaterThan(1000L));
                }
                var again = ColossusPlan.Lands(map, 42L, home);
                Comprobar.Expect(again.Length, others.Length);
            });
        });
    }
}
