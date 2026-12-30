// Traducido de test/features/digging/cave_v3_walk_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveV3WalkTestLib
{

    /// <summary>
    /// La etapa 7 de las cuevas v3 (`cuevas_v3.md` §7): el campo que lee la
    /// física, sobre el terreno real de la semilla 42.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        double sea = config.Radius;
        var @base = DigBase.Of(config);
        double ground(double x, double y, double z)
        {
            (long Face, double U, double V) uv = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
            return g.Wet ? sea : g.Radius;
        }
        var world = new CaveWorldV3(new CaveGeology(42L, sea), ground);
        var @field = new CaveField(42L, sea);
        @field.V3 = world;
        double groundAt(Vector3 p)
        {
            return ground(p.X, p.Y, p.Z);
        }
        double density(Vector3 p)
        {
            return @field.Density(p.X, p.Y, p.Z, groundAt(p));
        }
        // Las 4 regiones: las primeras con galerías y con boca de una vuelta
        // por las caras.
        DartList<(long, long, long)> regions = new DartList<(long, long, long)>();
        for (long t = 0; regions.Length < 4 && t < 200; t++)
        {
            (long, long, long) r = (D.Mod(t, 6), 4 + (D.Mod((t * 7), 40)), 4 + (D.Mod((t * 13), 40)));
            var net = world.Network(r.Item1, r.Item2, r.Item3);
            if (net.Mouths.IsNotEmpty)
            {
                regions.Add(r);
            }
        }
        Comprobar.Test("|∇| del campo cerca de las paredes (§7)", () =>
        {
            // Como en las etapas 2–5: diferencias de 0,002 u, a < 3 u de la pared.
            // La rejilla: lo guardado es la interpolación de los nodos exactos
            // (su |∇| baja donde las facetas son más chicas que la celda; se
            // informa, no se exige).
            var rnd = new DartRandom(5L);
            long n = 0;
            long ok = 0;
            long nSampled = 0;
            long okSampled = 0;
            long apart = 0;
            foreach ((long, long, long) r in regions)
            {
                var net = world.Network(r.Item1, r.Item2, r.Item3);
                double exactAt(double x, double y, double z)
                {
                    return net.Evaluate(x, y, z).Distance;
                }
                double tri(Vector3 q)
                {
                    const double c = 0.5;
                    double fx = q.X / c;
                    double fy = q.Y / c;
                    double fz = q.Z / c;
                    long i = D.Floor(fx);
                    long j = D.Floor(fy);
                    long l = D.Floor(fz);
                    double tx = fx - i;
                    double ty = fy - j;
                    double tz = fz - l;
                    double at(long a, long b, long d)
                    {
                        return D.Clamp((double)exactAt((i + a) * c, (j + b) * c, (l + d) * c), -CaveChunkField.ClampDistance, CaveChunkField.ClampDistance);
                    }
                    double c00 = at(0L, 0L, 0L) * (1L - tx) + at(1L, 0L, 0L) * tx;
                    double c10 = at(0L, 1L, 0L) * (1L - tx) + at(1L, 1L, 0L) * tx;
                    double c01 = at(0L, 0L, 1L) * (1L - tx) + at(1L, 0L, 1L) * tx;
                    double c11 = at(0L, 1L, 1L) * (1L - tx) + at(1L, 1L, 1L) * tx;
                    return (c00 * (1L - ty) + c10 * ty) * (1L - tz) + (c01 * (1L - ty) + c11 * ty) * tz;
                }
                foreach (var p in net.Pieces)
                {
                    for (long k = 0; k < 150; k++)
                    {
                        (double, double, double) a = p.Probes[rnd.NextInt(p.Probes.Length)];
                        var q = Vector3.Create(a.Item1 + (rnd.NextDouble() - 0.5) * 8L, a.Item2 + (rnd.NextDouble() - 0.5) * 8L, a.Item3 + (rnd.NextDouble() - 0.5) * 8L);
                        double exact(Vector3 v)
                        {
                            return exactAt(v.X, v.Y, v.Z);
                        }
                        double sampled(Vector3 v)
                        {
                            return world.Distance(v.X, v.Y, v.Z);
                        }
                        double grad(System.Func<Vector3, double> f)
                        {
                            const double e = 0.002;
                            double gx = f(q + Vector3.Create(e, 0.0, 0.0)) - f(q - Vector3.Create(e, 0.0, 0.0));
                            double gy = f(q + Vector3.Create(0.0, e, 0.0)) - f(q - Vector3.Create(0.0, e, 0.0));
                            double gz = f(q + Vector3.Create(0.0, 0.0, e)) - f(q - Vector3.Create(0.0, 0.0, e));
                            return System.Math.Sqrt(gx * gx + gy * gy + gz * gz) / (2L * e);
                        }
                        double d = exact(q);
                        if (System.Math.Abs(d) < 3L)
                        {
                            n++;
                            double g = grad(exact);
                            if (g >= 0.9 && g <= 1.1)
                            {
                                ok++;
                            }
                        }
                        if (System.Math.Abs(d) < 0.5)
                        {
                            nSampled++;
                            double g = grad(sampled);
                            if (g >= 0.8 && g <= 1.2)
                            {
                                okSampled++;
                            }
                            if (System.Math.Abs((sampled(q) - tri(q))) > 0.05)
                            {
                                apart++;
                            }
                        }
                    }
                }
            }
            double share = (double)ok / n;
            D.Print(($"|∇| en rango: exacto {D.ToStringAsFixed((share * 100L), 1L)} % de {n} " + $"(a < 3 u); rejilla {D.ToStringAsFixed(((double)(100 * okSampled) / nSampled), 1L)} % " + $"de {nSampled} (a < 0,5 u, 0,8–1,2), {apart} lejos de los nodos exactos"));
            Comprobar.Expect(share, Comprobar.GreaterThanOrEqualTo(0.99));
            Comprobar.Expect(apart, 0L);
        });
        // Búsqueda de camino sobre los pisos de una pieza, como un jugador:
        // celdas de 0,5 u en el plano de la pieza (hasta 6 u de su eje); cada
        // nodo es un piso (celda y altura). Sube escalones de 0,35 u caminando
        // y hasta 1 u saltando (con aire arriba), baja cualquier altura y
        // cruza de un salto un hoyo de hasta 3 u (el viajero salta ~3,8 u de
        // largo: jumpLift 3,2, gravedad 7, 4,2 u/s). Nunca con el cuerpo en la
        // roca (aire a 0,1 y 0,5 u sobre el piso).
        //
        // Devuelve si llega de la primera punta a la última y cuántos nodos son
        // trampa: se llega a ellos pero desde ahí no se llega ni a la otra
        // punta ni a salir del área (a otra pieza de la red).
        (bool Reached, long Traps) walkPiece(CavePiece p, bool reverse = false)
        {
            var inAir = D.Build(new DartList<Vector3>(), l1_ =>
            {
                foreach ((double, double, double) q in p.Probes)
                {
                    if (p.Evaluate(q.Item1, q.Item2, q.Item3).Distance < (-0.3))
                    {
                        l1_.Add(Vector3.Create(q.Item1, q.Item2, q.Item3));
                    }
                }
            });
            DartList<Vector3> path = reverse ? inAir.Reversed.ToList() : inAir;
            if (path.Length < 2)
            {
                return (Reached: true, Traps: 0L);
            }
            var o = ((Vector3)(object)path.First);
            var up = o.Normalized();
            Vector3 @ref = (System.Math.Abs(up.Z) < 0.9) ? Vector3.Create(0.0, 0.0, 1.0) : Vector3.Create(1.0, 0.0, 0.0);
            var e1 = up.Cross(@ref);
            e1.Normalize();
            var e2 = up.Cross(e1);
            const double cell = 0.5;
            const double reach = 6.0;
            Vector3 dirOf(long i, long j)
            {
                return (o + (e1 * (i * cell)) + (e2 * (j * cell))).Normalized();
            }
            (long, long) cellOf(Vector3 v)
            {
                return (D.Round(((v - o).Dot(e1) / cell)), D.Round(((v - o).Dot(e2) / cell)));
            }
            long ck(long i, long j)
            {
                return (i + 4096) * 8192 + (j + 4096);
            }
            var allowed = new DartSet<long>();
            const long rc = 12;
            // reach / cell
            foreach ((double, double, double) q in p.Probes)
            {
                var (ci, cj) = cellOf(Vector3.Create(q.Item1, q.Item2, q.Item3));
                for (long a = -rc; a <= rc; a++)
                {
                    for (long b = -rc; b <= rc; b++)
                    {
                        if (a * a + b * b <= rc * rc)
                        {
                            allowed.Add(ck(ci + a, cj + b));
                        }
                    }
                }
            }
            double? floorAt(long i, long j, double from, double down)
            {
                var u = dirOf(i, j);
                double dens(double len)
                {
                    return density(u * len);
                }
                if (dens(from) > 0L)
                {
                    return null;
                }
                double? f = DigOps.SurfaceBelow(dens, from, from - down);
                if (f is null)
                {
                    return null;
                }
                if (dens(f.Value + 0.1) > 0L || dens(f.Value + 0.5) > 0L)
                {
                    return null;
                }
                return f.Value;
            }
            var height = new DartMap<long, double>();
            var cellOfNode = new DartMap<long, (long, long)>();
            long nk(long i, long j, double h)
            {
                return ck(i, j) * 4096 + D.Round(((h - o.Length) * 4L)) + 2048;
            }
            var (si, sj) = cellOf(((Vector3)(object)path.First));
            double? s0 = floorAt(si, sj, o.Length, 14.0);
            if (s0 is null)
            {
                return (Reached: false, Traps: 0L);
            }
            long start = nk(si, sj, s0.Value);
            height[start] = s0.Value;
            cellOfNode[start] = (si, sj);
            var edges = new DartMap<long, DartList<long>>();
            var exits = new DartSet<long>();
            var queue = DartList<long>.Of(new long[] { start });
            for (long qi = 0; qi < queue.Length; qi++)
            {
                long n = queue[qi];
                double h = height.Get(n).Value;
                var (i, j) = cellOfNode.Get(n).Value;
                var @out = edges[n] = new DartList<long>();
                void add(long a, long b, double f)
                {
                    long k = nk(a, b, f);
                    @out.Add(k);
                    if (height.ContainsKey(k))
                    {
                        return;
                    }
                    height[k] = f;
                    cellOfNode[k] = (a, b);
                    queue.Add(k);
                }
                foreach (var it2_ in DartList<(long, long)>.Unmodifiable(new (long, long)[]
                {
                    (1L, 0L),
                    (-1L, 0L),
                    (0L, 1L),
                    (0L, -1L),
                    (1L, 1L),
                    (1L, -1L),
                    (-1L, 1L),
                    (-1L, -1L),
                }))
                {
                    long di = it2_.Item1;
                    long dj = it2_.Item2;
                    long a = i + di;
                    long b = j + dj;
                    if (!allowed.Contains(ck(a, b)))
                    {
                        exits.Add(n);
                        continue;
                    }
                    // Caminando (sube 0,35; para bajar o seguir al ras alcanza con
                    // aire a 0,1 u: el viajero mide 0,2) o saltando 1 u.
                    double? f = floorAt(a, b, h + 0.35, 30.0) ?? floorAt(a, b, h + 0.1, 30.0);
                    if ((f is null) && density(dirOf(i, j) * (h + 1.5)) <= 0L)
                    {
                        f = floorAt(a, b, h + 1.0, 30.0);
                    }
                    if (f is not null)
                    {
                        add(a, b, f.Value);
                    }
                    // Un hoyo de más de 1 u (o sin piso): el salto largo.
                    if ((f is null) || f.Value < h - 1.0)
                    {
                        for (long d = 2; d <= 6; d++)
                        {
                            long c = i + di * d;
                            long e = j + dj * d;
                            if (!allowed.Contains(ck(c, e)))
                            {
                                break;
                            }
                            var mid = dirOf(i + di * (D.DivInt(d, 2)), j + dj * (D.DivInt(d, 2)));
                            if (density(mid * (h + 0.8)) > 0L)
                            {
                                break;
                            }
                            double? g = floorAt(c, e, h + 1.0, 2.0);
                            if ((g is not null) && g.Value >= h - 1.0)
                            {
                                add(c, e, g.Value);
                                break;
                            }
                        }
                    }
                }
            }
            // La otra punta: a ≤ 2 u en el plano, no más de 6 u abajo.
            var (gi, gj) = cellOf(((Vector3)(object)path.Last));
            var goals = D.Build(new DartSet<long>(), l3_ =>
            {
                foreach (long n in height.Keys)
                {
                    if (((System.Func<bool>)(() =>
                    {
                        var (i, j) = cellOfNode.Get(n).Value;
                        return (i - gi) * (i - gi) + (j - gj) * (j - gj) <= 16 && height.Get(n).Value > ((Vector3)(object)path.Last).Length - 6L;
                    }))())
                    {
                        l3_.Add(n);
                    }
                }
            });
            var back = new DartMap<long, DartList<long>>();
            edges.ForEach((long a, DartList<long> l) =>
            {
                foreach (long b in l)
                {
                    (back[b] ??= new DartList<long>()).Add(a);
                }
            });
            var ok = D.Build(new DartSet<long>(), l4_ =>
            {
                l4_.AddAll(goals);
                l4_.AddAll(exits);
            });
            var stack = D.Build(new DartList<long>(), l5_ =>
            {
                l5_.AddAll(ok);
            });
            while (stack.IsNotEmpty)
            {
                foreach (long m in back[stack.RemoveLast()] ?? new DartList<long>())
                {
                    if (ok.Add(m))
                    {
                        stack.Add(m);
                    }
                }
            }
            return (Reached: goals.IsNotEmpty, Traps: height.Keys.Where((long n) => !ok.Contains(n)).Length);
        }
        Comprobar.Test("cada galería y bajada se recorre de punta a punta, sin trampas (§7)", () =>
        {
            long pieces = 0;
            long walked = 0;
            long traps = 0;
            foreach ((long, long, long) r in regions)
            {
                var net = world.Network(r.Item1, r.Item2, r.Item3);
                foreach (var p in net.Pieces)
                {
                    if ((p.Gallery is null) && (p.Kind != CavePieceKind.Ramp))
                    {
                        continue;
                    }
                    pieces++;
                    // En algún sentido (una bajada que arranca sobre el cañón de una
                    // cerradura se baja, y el cañón se sale por sus rampas); las
                    // trampas, desde las dos puntas.
                    (bool Reached, long Traps) a = walkPiece(p);
                    (bool Reached, long Traps) b = walkPiece(p, reverse: true);
                    if (a.Reached || b.Reached)
                    {
                        walked++;
                    }
                    else
                    {
                        D.Print($"sin camino: {p.Kind.EnumName} {net.Pieces.IndexOf(p)} de {D.S(r)}");
                    }
                    if (a.Traps + b.Traps > 0)
                    {
                        D.Print(($"trampa: {p.Kind.EnumName} {net.Pieces.IndexOf(p)} de {D.S(r)}, " + $"{a.Traps + b.Traps} nodos"));
                    }
                    traps += a.Traps + b.Traps;
                }
            }
            D.Print(($"Caminante: {walked} de {pieces} galerías y bajadas de punta a " + $"punta en {regions.Length} regiones; {traps} nodos trampa"));
            Comprobar.Expect(walked, pieces);
            Comprobar.Expect(traps, 0L);
        });
        Comprobar.Test("entre dos niveles con pozo siempre hay bajada (§6.1)", () =>
        {
            long pairs = 0;
            long withShaft = 0;
            long linked = 0;
            for (long t = 0; t < 30; t++)
            {
                (long, long, long) r = (D.Mod(t, 6), 4 + (D.Mod((t * 7), 40)), 4 + (D.Mod((t * 13), 40)));
                var net = world.Network(r.Item1, r.Item2, r.Item3);
                var levels = D.Build(new DartSet<long>(), l6_ =>
                {
                    foreach (var p in net.Pieces)
                    {
                        if (p.Level is { } t7_) l6_.Add(t7_);
                    }
                }).ToList();
                levels.Sort();
                bool touches((double, double, double) q, long lv)
                {
                    return net.Pieces.Any((CavePiece g) => (g.Level == lv) && (g.Gallery is not null) && g.Evaluate(q.Item1, q.Item2, q.Item3).Distance < 1.5);
                }
                for (long iLoop = 0; iLoop + 1 < levels.Length; iLoop++)
                {
                    long i = iLoop;
                    pairs++;
                    bool joins(CavePieceKind k)
                    {
                        return net.Pieces.Any((CavePiece p) => (p.Kind == k) && touches((((double, double, double))(object)p.Probes.First), levels[i]) && touches((((double, double, double))(object)p.Probes.Last), levels[i + 1]));
                    }
                    if (!joins(CavePieceKind.Shaft))
                    {
                        continue;
                    }
                    withShaft++;
                    if (joins(CavePieceKind.Ramp))
                    {
                        linked++;
                    }
                    else
                    {
                        D.Print($"pozo sin bajada entre {levels[i]} y {levels[i + 1]} en {D.S(r)}");
                    }
                }
            }
            D.Print($"Niveles: {pairs} pares, {withShaft} con pozo, {linked} con bajada");
            Comprobar.Expect(linked, withShaft);
        });
        Comprobar.Test("una criatura cae a una sala y camina (§7)", () =>
        {
            long rooms = 0;
            long landed = 0;
            long walks = 0;
            foreach ((long, long, long) r in regions)
            {
                var net = world.Network(r.Item1, r.Item2, r.Item3);
                foreach (var p in net.Pieces)
                {
                    ((double, double, double) C, double R)? sp = p.Sphere;
                    if (sp is null)
                    {
                        continue;
                    }
                    rooms++;
                    // Desde lo más alto del aire de la sala (cerca del centro), cae
                    // hasta el piso.
                    var c0 = Vector3.Create(sp.Value.C.Item1, sp.Value.C.Item2, sp.Value.C.Item3);
                    var up = c0.Normalized();
                    Vector3 @ref = (System.Math.Abs(up.Z) < 0.9) ? Vector3.Create(0.0, 0.0, 1.0) : Vector3.Create(1.0, 0.0, 0.0);
                    var e1 = up.Cross(@ref);
                    e1.Normalize();
                    var e2 = up.Cross(e1);
                    Vector3 q = default;
                    for (double h = 8.0; h >= (-10L) && (q is null); h -= 0.5)
                    {
                        for (long a = -4; a <= 4 && (q is null); a++)
                        {
                            for (long b = -4; b <= 4; b++)
                            {
                                var v = c0 + (up * h) + (e1 * (a * 1.5)) + (e2 * (b * 1.5));
                                if (density(v) < (-0.5))
                                {
                                    q = v;
                                    break;
                                }
                            }
                        }
                    }
                    if (q is null)
                    {
                        continue;
                    }
                    double dens(double len)
                    {
                        return density(q.Normalized() * len);
                    }
                    double? floor = DigOps.SurfaceBelow(dens, q.Length, q.Length - 30L);
                    if (floor is null)
                    {
                        continue;
                    }
                    landed++;
                    // Camina (sin saltar) por el piso alrededor, buscando camino como
                    // un animal: sube escalones de ≤ 0,35 u, baja hasta 1 u, nunca con
                    // el cuerpo en la roca; celdas de 0,5 u hasta 6 u de donde cayó.
                    // En línea recta se frenaba en el primer canto de una losa.
                    var land = q.Normalized() * floor.Value;
                    Vector3 at(long i, long j)
                    {
                        return (land + (e1 * (i * 0.5)) + (e2 * (j * 0.5))).Normalized();
                    }
                    var seen = new DartMap<(long, long), double> { { (0L, 0L), floor.Value } };
                    var queue = DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) });
                    var far = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0, 0.0 });
                    for (long k = 0; k < queue.Length; k++)
                    {
                        var (i, j) = queue[k];
                        double h = seen.Get((i, j)).Value;
                        foreach (var it8_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
                        {
                            long di = it8_.Item1;
                            long dj = it8_.Item2;
                            long a = i + di;
                            long b = j + dj;
                            if (seen.ContainsKey((a, b)) || a * a + b * b > 144)
                            {
                                continue;
                            }
                            var u = at(a, b);
                            double d2(double len)
                            {
                                return density(u * len);
                            }
                            double from = (d2(h + 0.35) <= 0L) ? h + 0.35 : h + 0.1;
                            if (d2(from) > 0L)
                            {
                                continue;
                            }
                            double? f = DigOps.SurfaceBelow(d2, from, h - 1.0);
                            if ((f is null) || density(u * (f.Value + 0.3)) > 0L)
                            {
                                continue;
                            }
                            seen[(a, b)] = f.Value;
                            queue.Add((a, b));
                            far[0] = System.Math.Max(far[0], a * 0.5);
                            far[1] = System.Math.Max(far[1], b * 0.5);
                            far[2] = System.Math.Max(far[2], (-a) * 0.5);
                            far[3] = System.Math.Max(far[3], (-b) * 0.5);
                        }
                    }
                    // Se aleja ≥ 2 u en ≥ 2 de los 4 rumbos.
                    long ok = far.Where((double x) => x >= 2L).Length;
                    if (ok >= 2)
                    {
                        walks++;
                    }
                }
            }
            D.Print(($"Salas: {rooms}, la criatura llega al piso en {landed} y camina " + $"≥ 2 u en ≥ 2 rumbos en {walks}"));
            Comprobar.Expect(landed, rooms);
            Comprobar.Expect(walks, landed);
        });
    }
}
