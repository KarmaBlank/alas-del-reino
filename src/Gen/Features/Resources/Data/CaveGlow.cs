// Traducido de features/resources/data/cave_glow.dart.
#nullable disable
namespace Worldloom.Features.Resources.Data;


/// <summary>
/// Hongos de cueva (`scenery_v2.md` §21.4): en el piso de algunas esferas
/// de las cuevas (`picar.md` §13), sin las de la boca (llega la luz).
/// Salen solo de las esferas (que salen de la semilla): iguales en todas
/// las PCs. Dart puro.
/// </summary>
public static partial class CaveGlow
{
    /// <summary>Capa de sus ids (lo chico del suelo es 31; los nenúfares, 30).</summary>
    public const long Level = 29;
    /// <summary>Esferas del túnel con un racimo.</summary>
    public const double Odds = 0.3;
    /// <summary>Esferas del túnel con una flor de cueva (`picar.md` §15.3).</summary>
    public const double FlowerOdds = 0.2;
    /// <summary>Lo ya calculado de cada esfera de cueva (sin lo picado).</summary>
    [System.ThreadStatic] static DartMap<DigOp, DartList<ResourceNode>> _memoOwn; [System.ThreadStatic] static bool _memoHas;
    public static DartMap<DigOp, DartList<ResourceNode>> _memo
    {
        get { if (!_memoHas) { _memoOwn = new DartMap<DigOp, DartList<ResourceNode>>(); _memoHas = true; } return _memoOwn; }
        set { _memoOwn = value; _memoHas = true; }
    }
    /// <summary>
    /// Racimos de hongos en el piso de la caverna [hall] (`picar.md` §16):
    /// 3–5, de 3 hongos juntos (una luz cada racimo, `GlowLights`), entre
    /// 0,3 y 0,75 del ancho, sin los que caen en un lóbulo o en la poza.
    /// </summary>
    public const long HallClusters = 3;
    /// <summary>
    /// Racimos de hongos en el piso de la caverna [hall] (`picar.md` §16):
    /// 3–5, de 3 hongos juntos (una luz cada racimo, `GlowLights`), entre
    /// 0,3 y 0,75 del ancho, sin los que caen en un lóbulo o en la poza.
    /// </summary>
    public const long HallClustersMore = 3;
    /// <summary>
    /// Racimos de hongos en el piso de la caverna [hall] (`picar.md` §16):
    /// 3–5, de 3 hongos juntos (una luz cada racimo, `GlowLights`), entre
    /// 0,3 y 0,75 del ancho, sin los que caen en un lóbulo o en la poza.
    /// </summary>
    public const long PerCluster = 3;

    /// <summary>
    /// Los hongos de [natural] (las esferas de las cuevas cercanas, en
    /// orden), sin las de [open] ni donde [carved] (lo que se picó) ya no
    /// deja piso.
    ///
    /// Una red son ~700 esferas (`picar.md` §16): lo de cada esfera se
    /// calcula una vez ([_memo]) y lo picado se mira al final, en una
    /// rejilla. Antes se rehacía todo con cada golpe del pico.
    /// </summary>
    public static DartList<ResourceNode> Plants(DartList<DigOp> natural, DartSet<DigOp> open = null, IEnumerable<DigOp> carved = null)
    {
        open ??= new DartSet<DigOp>();
        carved ??= new DartList<DigOp>();
        var fresh = D.Build(new DartList<DigOp>(), l1_ =>
        {
            foreach (var o in natural)
            {
                if (!_memo.ContainsKey(o))
                {
                    l1_.Add(o);
                }
            }
        });
        if (fresh.IsNotEmpty)
        {
            var holes = new Holes(natural);
            // La forma de cada caverna (lóbulos, cúpulas y columnas, §15.3) no
            // lleva plantas propias: sus esferas no tienen piso (o son roca).
            var shapes = D.Build(new DartMap<DigOp, DartList<DigOp>>(), l2_ =>
            {
                foreach (var h in natural)
                {
                    if (CavernDecor.IsHall(h))
                    {
                        l2_[h] = CavernDecor.ShapeOf(natural, h);
                    }
                }
            });
            var shaped = D.Build(new DartSet<DigOp>(), l3_ =>
            {
                foreach (var s in shapes.Values)
                {
                    l3_.AddAll(s);
                }
            });
            foreach (var op in fresh)
            {
                DartList<ResourceNode> @out = new DartList<ResourceNode>();
                if ((!open.Contains(op)) && (!shaped.Contains(op)))
                {
                    _of(op, holes, @out, shapes);
                }
                _memo[op] = @out;
            }
        }
        if (_memo.Length > natural.Length + 4000)
        {
            var keep = natural.ToSet();
            _memo.RemoveWhere((DigOp o, DartList<ResourceNode> _1) => !keep.Contains(o));
        }
        var cut = D.Build(new DartList<DigOp>(), l4_ =>
        {
            foreach (var o in carved)
            {
                if ((o.Kind == DigOpKind.Dig) || (o.Kind == DigOpKind.Carve))
                {
                    l4_.Add(o);
                }
            }
        });
        Holes cutHoles = cut.IsEmpty ? (Holes)(null) : (Holes)(new Holes(cut));
        return D.Build(new DartList<ResourceNode>(), l5_ =>
        {
            foreach (var op in natural)
            {
                if (!open.Contains(op))
                {
                    foreach (var p in _memo[op])
                    {
                        if ((cutHoles is null) || (!_inHole(p.Base, null, cutHoles)))
                        {
                            l5_.Add(p);
                        }
                    }
                }
            }
        });
    }

    /// <summary>Las plantas de la esfera [op] (sin las de la forma de una caverna).</summary>
    public static void _of(DigOp op, Holes holes, DartList<ResourceNode> @out, DartMap<DigOp, DartList<DigOp>> shapes)
    {
        _flowers(op, holes, @out, shapes[op] ?? new DartList<DigOp>());
        if (CavernDecor.IsHall(op))
        {
            _hallMushrooms(op, holes, @out);
        }
        var c = op.Center;
        var rng = new DartRandom(_hash(c));
        if (rng.NextDouble() >= Odds)
        {
            return;
        }
        var up = c.Normalized();
        // Algo corrido del fondo, sobre el piso curvo de la esfera.
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        double a = rng.NextDouble() * 2L * System.Math.PI;
        double d = op.Radius * 0.35 * rng.NextDouble();
        var side = (e1 * (System.Math.Cos(a) * d)) + (e2 * (System.Math.Sin(a) * d));
        // La caverna es un elipsoide aplanado (§15.3): su piso, más arriba.
        double down = op.Drop(d);
        var floor = c + side - (up * (down * 0.98));
        // Piso de verdad: no dentro del hueco de otra esfera.
        if (_inHole(floor, op, holes))
        {
            return;
        }
        var (face, u, v) = SmallNodeField.FaceOf(up);
        const long cells = 524288;
        long i = D.Floor((((u + 1L) / 2L) * cells));
        long j = D.Floor((((v + 1L) / 2L) * cells));
        @out.Add(new ResourceNode(id: NodeIds.Pack(face, Level, i, j, 0L, NodeKind.GlowPlant.Index), kind: NodeKind.GlowPlant, @base: floor, up: D.Also((c - floor), o6_ => { o6_.Normalize(); }), species: GlowSpecies.CaveMushroom.Index, height: 0.2, scale: 0.9 + 0.5 * rng.NextDouble()));
    }

    /// <summary>
    /// Las flores de cueva de [op] (§15.3): las de la sala, alrededor de
    /// la poza; en el túnel, una en 1 de cada 5 esferas.
    /// </summary>
    public static void _flowers(DigOp op, Holes holes, DartList<ResourceNode> @out, DartList<DigOp> shape)
    {
        var c = op.Center;
        DartList<(Vector3 At, Vector3 Up)> spots = default;
        if (CavernDecor.IsHall(op))
        {
            spots = CavernDecor.Of(op, shape: shape).Flowers;
        }
        else
        {
            var rng = new DartRandom(_hash(c) ^ 0x5F3759DF);
            if (rng.NextDouble() >= FlowerOdds)
            {
                return;
            }
            var up = c.Normalized();
            var (e1, e2) = CavernDecor.Axes(up);
            double a = rng.NextDouble() * 2L * System.Math.PI;
            double d = op.Radius * 0.5 * rng.NextDouble();
            double down = op.Drop(d);
            var at = c + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * d) - (up * (down * 0.98));
            spots = DartList<(Vector3 At, Vector3 Up)>.Of(new (Vector3 At, Vector3 Up)[]
            {
                (At: at, Up: D.Also((c - at), o7_ => { o7_.Normalize(); })),
            });
        }
        foreach (var it8_ in spots.Indexed)
        {
            long k = it8_.Item1;
            (Vector3 At, Vector3 Up) s = it8_.Item2;
            if (_inHole(s.At, op, holes))
            {
                continue;
            }
            var (face, u, v) = SmallNodeField.FaceOf(s.At.Normalized());
            const long cells = 524288;
            long i = D.Floor((((u + 1L) / 2L) * cells));
            long j = D.Floor((((v + 1L) / 2L) * cells));
            @out.Add(new ResourceNode(id: NodeIds.Pack(face, Level, i, j, 1 + (D.Mod(k, 7)), NodeKind.GlowPlant.Index), kind: NodeKind.GlowPlant, @base: s.At, up: s.Up, species: GlowSpecies.CaveFlower.Index, height: 0.26, scale: 0.9 + ((0.4 * (D.Mod((i + j), 5))) / 4L)));
        }
    }

    public static void _hallMushrooms(DigOp hall, Holes holes, DartList<ResourceNode> @out)
    {
        var c = hall.Center;
        var up = c.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        var rng = new DartRandom(_hash(c) ^ 0x6A09E667);
        (Vector3 Center, double Radius)? pool = CavernDecor.Of(hall).Pool;
        long n = HallClusters + rng.NextInt(HallClustersMore);
        for (long k = 0; k < n; k++)
        {
            double a = ((k + 0.4 * rng.NextDouble()) * 2L * System.Math.PI) / n;
            double rho = hall.Radius * (0.3 + 0.45 * rng.NextDouble());
            for (long m = 0; m < PerCluster; m++)
            {
                double b = a + (((rng.NextDouble() - 0.5) * 0.5) / System.Math.Max(1.0, rho));
                double d = rho + (rng.NextDouble() - 0.5) * 0.5;
                var side = (e1 * (System.Math.Cos(b) * d)) + (e2 * (System.Math.Sin(b) * d));
                var floor = c + side - (up * (hall.Drop(d) * 0.98));
                if ((pool is not null) && (floor - pool.Value.Center).Length < pool.Value.Radius * 1.05)
                {
                    continue;
                }
                if (_inHole(floor, hall, holes))
                {
                    continue;
                }
                var (face, u, v) = SmallNodeField.FaceOf(floor.Normalized());
                const long cells = 524288;
                long i = D.Floor((((u + 1L) / 2L) * cells));
                long j = D.Floor((((v + 1L) / 2L) * cells));
                @out.Add(new ResourceNode(id: NodeIds.Pack(face, Level, i, j, 0L, NodeKind.GlowPlant.Index), kind: NodeKind.GlowPlant, @base: floor, up: D.Also((c - floor), o9_ => { o9_.Normalize(); }), species: GlowSpecies.CaveMushroom.Index, height: 0.2, scale: 0.9 + 0.6 * rng.NextDouble()));
            }
        }
    }

    public static bool _inHole(Vector3 p, DigOp own, Holes holes)
    {
        foreach (var h in holes.Near(p))
        {
            if (D.Identical(h, own))
            {
                continue;
            }
            if (h.Radius <= 0.08)
            {
                continue;
            }
            if (h.CarveDistance(p.X, p.Y, p.Z) < (-0.08))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Semilla de una esfera: su centro a 1 cm (no depende del orden).</summary>
    public static long _hash(Vector3 c)
    {
        long h = 0x2545F491;
        foreach (double x in DartList<double>.Of(new double[] { c.X, c.Y, c.Z }))
        {
            h = (h * 31 + D.Round((x * 100L))) & 0x3FFFFFFF;
        }
        return h;
    }
}

/// <summary>
/// Los huecos (esferas picadas) en una rejilla de [cell] u: [near] da los
/// que pueden contener un punto.
/// </summary>
public partial class Holes
{
    public const double Cell = 4.0;
    public readonly DartMap<long, DartList<DigOp>> _cells = new DartMap<long, DartList<DigOp>>();

    public Holes(DartList<DigOp> ops)
    {
        foreach (var o in ops)
        {
            double r = o.Radius;
            long x0 = D.Floor(((o.X - r) / Cell));
            long x1 = D.Floor(((o.X + r) / Cell));
            long y0 = D.Floor(((o.Y - r) / Cell));
            long y1 = D.Floor(((o.Y + r) / Cell));
            long z0 = D.Floor(((o.Z - r) / Cell));
            long z1 = D.Floor(((o.Z + r) / Cell));
            for (long x = x0; x <= x1; x++)
            {
                for (long y = y0; y <= y1; y++)
                {
                    for (long z = z0; z <= z1; z++)
                    {
                        (_cells[_key(x, y, z)] ??= new DartList<DigOp>()).Add(o);
                    }
                }
            }
        }
    }

    public static long _key(long x, long y, long z)
    {
        return ((D.Shl((x & 0x1FFFFF), 42)) | (D.Shl((y & 0x1FFFFF), 21))) | (z & 0x1FFFFF);
    }

    public DartList<DigOp> Near(Vector3 p)
    {
        return _cells[_key(D.Floor((p.X / Cell)), D.Floor((p.Y / Cell)), D.Floor((p.Z / Cell)))] ?? new DartList<DigOp>();
    }
}
