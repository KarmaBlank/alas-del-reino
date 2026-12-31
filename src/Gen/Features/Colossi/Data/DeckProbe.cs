// Traducido de features/colossi/data/deck_probe.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Data;


/// <summary>
/// La prueba del lomo (`colosales.md` §12.6.2): en una especie, con el
/// titán andando, el viajero sale del centro del lomo y camina en 8
/// rumbos hasta el borde (y sigue empujando contra él). En cada paso se
/// anota si hay lomo debajo, la altura sobre él y si cruzó alguna malla
/// sólida. Dart puro: la corre `flutter test` y `--prueba-lomo`.
/// </summary>
public partial class DeckProbe
{
    public const double _r = 12500.0;
    /// <summary>Las partes de la malla que no se deben cruzar caminando.</summary>
    public static readonly DartSet<string> Solid = DartSet<string>.Of(new string[] { "caparazón", "plaza", "piel", "cuerpo", "cabeza", "cola", "pata", "aleta", "borde", "cresta", "aguja", "roca", "pino" });
    public static readonly DartList<(string, double, double)> Directions = DartList<(string, double, double)>.Unmodifiable(new (string, double, double)[]
    {
        ("adelante", 0.0, 1.0),
        ("atrás", 0.0, -1.0),
        ("derecha", 1.0, 0.0),
        ("izquierda", -1.0, 0.0),
        ("adelante-derecha", 0.7071, 0.7071),
        ("adelante-izquierda", -0.7071, 0.7071),
        ("atrás-derecha", 0.7071, -0.7071),
        ("atrás-izquierda", -0.7071, -0.7071),
    });

    public struct CtorPrivate { }
    public DeckProbe(CtorPrivate _)
    {
    }

    /// <summary>Corre los 8 rumbos en [kind]. [seconds]: tope por rumbo.</summary>
    public static DeckReport Run(ColossusKind kind, double seconds = 240.0, bool props = true)
    {
        var mesh = new ColossusMesh(kind: kind);
        var tris = new SolidTris(mesh);
        // Lo del claro (§10.5) también choca: cuernos, troncos, carpas.
        float[] yard = props && kind.Plaza > 0 ? new ColossusYard(kind, 7).Props : [];
        DartList<DeckRun> runs = new DartList<DeckRun>();
        foreach (var it1_ in Directions)
        {
            var name = it1_.Item1;
            double ax = it1_.Item2;
            double az = it1_.Item3;
            runs.Add(_walk(kind, mesh, tris, name, ax, az, seconds, props, yard));
        }
        return new DeckReport(kind, runs);
    }

    public static ColossusWalker _titan(ColossusKind kind)
    {
        var from = Vector3.Create(0.0, 1.0, 0.0);
        var to = Vector3.Create(System.Math.Sin(3000L / _r), System.Math.Cos(3000L / _r), 0.0);
        var route = ColossusPlan.SkyLine(from, to, _r);
        // Como en el juego (`ColossusController._spawn`).
        return (kind.Realm == TitanRealm.Tierra) ? (ColossusWalker)(new ColossusWalker(route, (Vector3 _1) => _r, speed: ColossusPlan.Speed * kind.Form.SpeedScale, scale: kind.Scale, dims: kind.Dims)) : (ColossusWalker)(new ColossusFloater(route, (Vector3 _1) => _r - 300L, flies: kind.Realm == TitanRealm.Cielo, seaRadius: _r - 10L, waterY: kind.WaterY, speed: ColossusPlan.Speed * kind.Form.SpeedScale, scale: kind.Scale, dims: kind.Dims, flyHeight: kind.Form.FlyHeight ?? ColossusFloater.SkyHeight));
    }

    public static DeckRun _walk(ColossusKind kind, ColossusMesh mesh, SolidTris tris, string name, double ax, double az, double seconds, bool props, float[] yard)
    {
        // El suelo de abajo: la tierra para los de tierra; mar hondo para los
        // otros (si no, el lomo del de mar quedaba bajo este suelo).
        var world = new DeckWorld((kind.Realm == TitanRealm.Tierra) ? _r : _r - 300L);
        var w = _titan(kind);
        var col = new ColossusCollider(kind);
        col.Props = props ? [.. DartTyped.Float32ListFromList(mesh.Props), .. yard] : new float[0L];
        for (long t = 0; t < 30L * 20L; t++)
        {
            w.Update((double)1L / 30L);
        }
        col.Update(w);
        world.Obstacles.Put("c", col.Obstacles(w));
        double s = kind.Scale;
        var pose = col.Pose;
        // El centro del lomo, 3 u a la derecha (la piedra está adelante, en
        // la línea del medio: así «adelante» pasa a su lado).
        double h0 = col.DeckHeight(3.0, 0.0).Value;
        var state = new FlightState(position: pose.ToWorld(Vector3.Create(3.0, h0 + 0.12, 0.0)), forward: pose.Forward);
        var walker = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false);
        var run = new DeckRun(name);
        double atEdgeFor = 0.0;
        long steps = D.Round((seconds * 60L));
        for (long t = 0; t < steps; t++)
        {
            if (D.IsEven(t))
            {
                var before = col.Pose;
                w.Update((double)1L / 30L);
                col.Update(w);
                world.Obstacles.Put("c", col.Obstacles(w));
                if (col.Above(state.Position))
                {
                    world.Deck = col.DeckRadius;
                    var local = col.Pose.ToLocal(state.Position);
                    double? dh2 = col.DeckHeight(local.X, local.Z);
                    if ((dh2 is not null) && local.Y - dh2.Value <= 3L)
                    {
                        state.Position = col.Carry(state.Position, before);
                    }
                }
                else
                {
                    world.Deck = null;
                }
                if (state.IsGrounded)
                {
                    var keep = col.KeepIn(state.Position);
                    if (keep is not null)
                    {
                        state.Position = keep;
                    }
                }
            }
            var p = col.Pose;
            var prev = p.ToLocal(state.Position);
            var dir = (p.Right * ax) + (p.Forward * az);
            walker.Step(state, new FlightInput(walk: dir.Normalized()), (double)1L / 60L);
            // Como `ColossusController._keepOnDeck`, cada cuadro.
            if (state.IsGrounded)
            {
                var keep = col.KeepIn(state.Position);
                if (keep is not null)
                {
                    state.Position = keep;
                }
            }
            var now = p.ToLocal(state.Position);
            double? dh = col.DeckHeight(now.X, now.Z);
            run.Steps++;
            if ((dh is null) || now.Y < dh.Value - 1.0)
            {
                run.OffDeck++;
            }
            else
            {
                run.MinAbove = System.Math.Min(run.MinAbove, now.Y - dh.Value);
                run.MaxAbove = System.Math.Max(run.MaxAbove, now.Y - dh.Value);
            }
            double u = kind.Radial(now.X / s, now.Z / s);
            run.MaxRadial = System.Math.Max(run.MaxRadial, u);
            // ¿Cruzó una malla? El tramo del paso, a los pies y a la cabeza.
            foreach (double lift in DartList<double>.Unmodifiable(new double[] { 0.02, 0.18 }))
            {
                var a = p.ToWorld(prev + Vector3.Create(0.0, lift, 0.0));
                var b = p.ToWorld(now + Vector3.Create(0.0, lift, 0.0));
                var hit = tris.Cross(a, b, w.Frames);
                if (hit is not null)
                {
                    run.Crossed[hit] = (run.Crossed.Get(hit) ?? 0) + 1;
                    if (run.FirstCross is null)
                    {
                        run.FirstCross = now / s;
                        var t2 = tris.Last;
                        run.FirstTri = ($"articulaciones {t2.Js.Join("/")}, reposo " + $"{D.Wide(((t2.A + t2.B + t2.C) / 3.0).Storage).Map((System.Func<double, string>)((double v) => D.ToStringAsFixed(v, 0L))).Join(" ")}");
                    }
                    break;
                }
            }
            if (u >= kind.Form.Edge - 0.02)
            {
                run.ReachedEdge = true;
                atEdgeFor += (double)1L / 60L;
                if (atEdgeFor > 3L)
                {
                    break;
                }
            }
        }
        var end = col.Pose.ToLocal(state.Position);
        run.EndRadial = kind.Radial(end.X / s, end.Z / s);
        if (!run.ReachedEdge)
        {
            var ahead = state.Position + (((col.Pose.Right * ax) + (col.Pose.Forward * az)) * 0.5);
            run.BlockedBy = col.InHead(ahead) ? "el cuello o la cabeza" : _blocker(col.Obstacles(w), state.Position, kind);
        }
        return run;
    }

    /// <summary>
    /// Qué forma de choque toca a quien quedó en [p] (en el orden de
    /// [ColossusCollider.obstacles]: vientre, huesos, piedra, lo de encima).
    /// </summary>
    public static string _blocker(float[] o, Vector3 p, ColossusKind kind)
    {
        const long st = 9;
        long n = D.DivInt(o.Length, st);
        long props = n - 15;
        for (long i = 0; i < n; i++)
        {
            var ob = new Obstacle(Vector3.Create((double)o[i * st], (double)o[i * st + 1], (double)o[i * st + 2]), Vector3.Create((double)o[i * st + 3], (double)o[i * st + 4], (double)o[i * st + 5]), (double)o[i * st + 6], halfLength: (double)o[i * st + 7], squash: (double)o[i * st + 8]);
            if (ob.Push(p, 0.25) is null)
            {
                continue;
            }
            if (i < 3)
            {
                return "vientre";
            }
            if (i < 14)
            {
                return $"hueso {i - 3}";
            }
            if (i == 14)
            {
                return "piedra";
            }
            return $"encima {i - 15}/{props}";
        }
        return "nada";
    }

    /// <summary>Corre todas las especies y arma el texto de `prueba_lomo.txt`.</summary>
    public static string ReportAll(double seconds = 240.0)
    {
        var @out = new DartStringBuffer();
        // Las del planeta (`fauna_por_planeta.md` §7).
        foreach (var k in D.Build(new DartList<ColossusKind>(), l2_ =>
        {
            foreach (var r in TitanRealm.Values)
            {
                l2_.AddAll(ColossusKind.Of(r));
            }
        }))
        {
            @out.Writeln(Run(k, seconds: seconds).Summary);
        }
        return D.S(@out);
    }
}

/// <summary>Un rumbo de la prueba.</summary>
public partial class DeckRun
{
    public readonly string Direction;
    public long Steps = 0;
    public long OffDeck = 0;
    public double MinAbove = DartDouble.Infinity;
    public double MaxAbove = -DartDouble.Infinity;
    public double MaxRadial = 0.0;
    public double EndRadial = 0.0;
    public bool ReachedEdge = false;
    public string BlockedBy;
    /// <summary>Dónde cruzó la primera vez (marco del cuerpo, sin escalar).</summary>
    public Vector3 FirstCross;
    public string FirstTri;
    /// <summary>Cuántos pasos cruzaron cada parte sólida.</summary>
    public readonly DartMap<string, long> Crossed = new DartMap<string, long>();

    public DeckRun(string direction)
    {
        this.Direction = direction;
    }

    public bool Fell
    {
        get => OffDeck > 0;
    }
}

/// <summary>Lo que dio una especie.</summary>
public partial class DeckReport
{
    public readonly ColossusKind Kind;
    public readonly DartList<DeckRun> Runs;

    public DeckReport(ColossusKind kind, DartList<DeckRun> runs)
    {
        this.Kind = kind;
        this.Runs = runs;
    }

    public long Safe
    {
        get => Runs.Where((DeckRun r) => !r.Fell).Length;
    }

    public long Crossings
    {
        get => Runs.Fold(0L, (long n, DeckRun r) => n + r.Crossed.Values.Fold(0L, (long a, long b) => a + b));
    }

    public string Summary
    {
        get
        {
            long reached = Runs.Where((DeckRun r) => r.ReachedEdge).Length;
            var parts = new DartMap<string, long>();
            foreach (var r in Runs)
            {
                r.Crossed.ForEach((string k, long v) => { parts[k] = (parts.Get(k) ?? 0) + v; });
            }
            double low = Runs.Map((DeckRun r) => r.MinAbove).Where((double v) => double.IsFinite(v)).Fold(DartDouble.Infinity, System.Math.Min);
            var b = new DartStringBuffer(($"{Kind.EnumName}: {Safe}/{Runs.Length} rumbos sin caer, " + $"{Crossings} atravesadas" + $"{(parts.IsEmpty ? "" : $" ({parts.Entries.Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.L(e.Value)}")).Join(", ")})")}" + $", {reached}/{Runs.Length} llegan al borde, " + $"lo más bajo {(double.IsFinite(low) ? D.ToStringAsFixed(low, 2L) : "-")} u sobre el lomo"));
            foreach (var r in Runs)
            {
                b.Write($"\n  {r.Direction}: ");
                b.Write(r.Fell ? $"CAE ({r.OffDeck} pasos sin lomo)" : "sin caer");
                b.Write($", borde {D.ToStringAsFixed(r.MaxRadial, 2L)}");
                if (!r.ReachedEdge)
                {
                    b.Write($" (se detuvo antes: {D.S(r.BlockedBy)})");
                }
                if (r.Crossed.IsNotEmpty)
                {
                    b.Write($", atraviesa {r.Crossed.Entries.Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.L(e.Value)}")).Join(", ")}");
                    var c = r.FirstCross;
                    if (c is not null)
                    {
                        b.Write(($" (la 1.ª en x {D.ToStringAsFixed(c.X, 1L)}, " + $"y {D.ToStringAsFixed(c.Y, 1L)}, z {D.ToStringAsFixed(c.Z, 1L)}; " + $"{D.S(r.FirstTri)})"));
                    }
                }
            }
            return D.S(b);
        }
    }
}

/// <summary>
/// Suelo liso, el lomo como suelo y el choque del titán (como
/// `PlanetFlightWorld`).
/// </summary>
public partial class DeckWorld : FlightWorld
{
    public readonly double Ground;
    public readonly SceneryObstacles Obstacles = new SceneryObstacles();
    public System.Func<Vector3, double?> Deck;

    public DeckWorld(double ground)
    {
        this.Ground = ground;
    }

    public double SeaRadius
    {
        get => Ground - 10L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return System.Math.Max((Deck is { } t4_ ? t4_(d) : default(double?)) ?? 0.0, Ground);
    }

    public double FloorRadius(Vector3 d)
    {
        return Ground;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return Obstacles.Push(p, r);
    }
}

/// <summary>
/// Los triángulos sólidos de la malla, por articulación, en su marco de
/// reposo y en una grilla. Para ver si un tramo los cruza se lleva el
/// tramo al reposo de cada articulación (barato: no se mueve la malla).
/// </summary>
public partial class SolidTris
{
    public const double _cell = 8.0;
    public readonly double[] _rest;
    public readonly DartMap<long, DartMap<long, DartList<Tri>>> _grids = new DartMap<long, DartMap<long, DartList<Tri>>>();
    /// <summary>El último triángulo cruzado (para el informe).</summary>
    public Tri Last;

    public SolidTris(ColossusMesh mesh)
    {
        this._rest = mesh.Rest;
        float[] v = mesh.Arrays.Interleaved();
        const long stride = 26;
        for (long p = 0; p < mesh.PartNames.Length; p++)
        {
            var name = mesh.PartNames[p];
            if (!DeckProbe.Solid.Contains(name))
            {
                continue;
            }
            long from = mesh.PartRanges[2 * p];
            long to = mesh.PartRanges[2 * p + 1];
            for (long t = from; t < to; t++)
            {
                long o = t * 3 * stride;
                long j = D.Round((double)v[o + 18]);
                var js = D.Build(new DartList<long>(), l5_ =>
                {
                    for (long k = 0; k < 3; k++)
                    {
                        l5_.Add(D.Round((double)v[o + k * stride + 18]));
                    }
                });
                var pts = D.Build(new DartList<Vector3>(), l6_ =>
                {
                    for (long k = 0; k < 3; k++)
                    {
                        l6_.Add(Vector3.Create((double)v[o + k * stride], (double)v[o + k * stride + 1], (double)v[o + k * stride + 2]));
                    }
                });
                var tri = new Tri(pts[0], pts[1], pts[2], js, name);
                var grid = _grids.PutIfAbsent(j, () => new DartMap<long, DartList<Tri>>());
                var lo = Vector3.Copy(pts[0]);
                lo[0L] = System.Math.Min(pts[0].X, System.Math.Min(pts[1].X, pts[2].X));
                lo[1L] = System.Math.Min(pts[0].Y, System.Math.Min(pts[1].Y, pts[2].Y));
                lo[2L] = System.Math.Min(pts[0].Z, System.Math.Min(pts[1].Z, pts[2].Z));
                var hi = new Vector3(default(Vector3.CtorZero));
                hi[0L] = System.Math.Max(pts[0].X, System.Math.Max(pts[1].X, pts[2].X));
                hi[1L] = System.Math.Max(pts[0].Y, System.Math.Max(pts[1].Y, pts[2].Y));
                hi[2L] = System.Math.Max(pts[0].Z, System.Math.Max(pts[1].Z, pts[2].Z));
                for (long x = _c(lo.X); x <= _c(hi.X); x++)
                {
                    for (long y = _c(lo.Y); y <= _c(hi.Y); y++)
                    {
                        for (long z = _c(lo.Z); z <= _c(hi.Z); z++)
                        {
                            grid.PutIfAbsent(_key(x, y, z), () => new DartList<Tri>()).Add(tri);
                        }
                    }
                }
            }
        }
    }

    public static long _c(double v)
    {
        return D.Floor((v / _cell));
    }

    public static long _key(long x, long y, long z)
    {
        return ((x + 4096) * 8192 + (y + 4096)) * 8192 + (z + 4096);
    }

    /// <summary>
    /// La parte cruzada por el tramo [a]→[b] (mundo), o null. Los
    /// candidatos se buscan en el reposo de cada articulación (con una
    /// celda de margen) y se prueban ya movidos, cada vértice con la suya.
    /// </summary>
    public string Cross(Vector3 a, Vector3 b, double[] frames)
    {
        var seen = new DartSet<Tri>();
        foreach (var it7_ in _grids.Entries)
        {
            long j = it7_.Key;
            var grid = it7_.Value;
            var ra = _toRest(frames, j, a);
            var rb = _toRest(frames, j, b);
            for (long x = _c(System.Math.Min(ra.X, rb.X)) - 1; x <= _c(System.Math.Max(ra.X, rb.X)) + 1; x++)
            {
                for (long y = _c(System.Math.Min(ra.Y, rb.Y)) - 1; y <= _c(System.Math.Max(ra.Y, rb.Y)) + 1; y++)
                {
                    for (long z = _c(System.Math.Min(ra.Z, rb.Z)) - 1; z <= _c(System.Math.Max(ra.Z, rb.Z)) + 1; z++)
                    {
                        var list = grid[_key(x, y, z)];
                        if (list is null)
                        {
                            continue;
                        }
                        foreach (var t in list)
                        {
                            if (!seen.Add(t))
                            {
                                continue;
                            }
                            var wa = _toWorld(frames, t.Js[0], t.A);
                            var wb = _toWorld(frames, t.Js[1], t.B);
                            var wc = _toWorld(frames, t.Js[2], t.C);
                            if (Tri.SegmentHits(a, b, wa, wb, wc))
                            {
                                Last = t;
                                return t.Part;
                            }
                        }
                    }
                }
            }
        }
        return null;
    }

    /// <summary>[p] del reposo de la articulación [j] al mundo.</summary>
    public Vector3 _toWorld(double[] f, long j, Vector3 p)
    {
        long o = j * 12;
        double[] r = _rest;
        double dx = p.X - r[o];
        double dy = p.Y - r[o + 1];
        double dz = p.Z - r[o + 2];
        double lx = dx * r[o + 3] + dy * r[o + 4] + dz * r[o + 5];
        double ly = dx * r[o + 6] + dy * r[o + 7] + dz * r[o + 8];
        double lz = dx * r[o + 9] + dy * r[o + 10] + dz * r[o + 11];
        return Vector3.Create(f[o] + f[o + 3] * lx + f[o + 6] * ly + f[o + 9] * lz, f[o + 1] + f[o + 4] * lx + f[o + 7] * ly + f[o + 10] * lz, f[o + 2] + f[o + 5] * lx + f[o + 8] * ly + f[o + 11] * lz);
    }

    /// <summary>[p] del mundo al marco de reposo de la articulación [j].</summary>
    public Vector3 _toRest(double[] f, long j, Vector3 p)
    {
        long o = j * 12;
        double dx = p.X - f[o];
        double dy = p.Y - f[o + 1];
        double dz = p.Z - f[o + 2];
        double dot(long a)
        {
            long i = o + 3 + a * 3;
            double l2 = f[i] * f[i] + f[i + 1] * f[i + 1] + f[i + 2] * f[i + 2];
            return (dx * f[i] + dy * f[i + 1] + dz * f[i + 2]) / l2;
        }
        double lx = dot(0L);
        double ly = dot(1L);
        double lz = dot(2L);
        double[] r = _rest;
        return Vector3.Create(r[o] + r[o + 3] * lx + r[o + 6] * ly + r[o + 9] * lz, r[o + 1] + r[o + 4] * lx + r[o + 7] * ly + r[o + 10] * lz, r[o + 2] + r[o + 5] * lx + r[o + 8] * ly + r[o + 11] * lz);
    }
}

public partial class Tri
{
    public readonly Vector3 A;
    public readonly Vector3 B;
    public readonly Vector3 C;
    public readonly DartList<long> Js;
    public readonly string Part;

    public Tri(Vector3 a, Vector3 b, Vector3 c, DartList<long> js, string part)
    {
        this.A = a;
        this.B = b;
        this.C = c;
        this.Js = js;
        this.Part = part;
    }

    /// <summary>Si el tramo [p]→[q] corta el triángulo [a] [b] [c] (Möller–Trumbore).</summary>
    public static bool SegmentHits(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
    {
        var d = q - p;
        double len = d.Length;
        if (len < 1e-6)
        {
            return false;
        }
        var e1 = b - a;
        var e2 = c - a;
        var h = d.Cross(e2);
        double det = e1.Dot(h);
        if (System.Math.Abs(det) < 1e-9)
        {
            return false;
        }
        double inv = 1L / det;
        var s = p - a;
        double u = s.Dot(h) * inv;
        if (u < 0L || u > 1L)
        {
            return false;
        }
        var qv = s.Cross(e1);
        double v = d.Dot(qv) * inv;
        if (v < 0L || u + v > 1L)
        {
            return false;
        }
        double t = e2.Dot(qv) * inv;
        return t >= 0L && t <= 1L;
    }
}
