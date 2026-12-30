// Traducido de features/building/domain/blueprints.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Un plano: piezas que se proyectan como andamio (§9). Los del juego los
/// arma [Blueprints]; los del jugador salen de una caja de su obra
/// ([Blueprint.capture]). Dart puro.
/// </summary>
public partial class Blueprint
{
    public const long MaxPieces = 500;
    public static readonly DartSet<string> _stairs = DartSet<string>.Of(new string[] { global::Worldloom.Features.Building.Domain.Pieces.Escalera, global::Worldloom.Features.Building.Domain.Pieces.EscaleraSillar });
    /// <summary>
    /// Un plano del jugador (copiado o guardado): se pone igual que el
    /// original, sin cimiento ni nada que no tuviera
    /// (`construccion_v3.md` §7, [PlanSeat.exact]).
    /// </summary>
    public readonly bool Exact;
    /// <summary>
    /// Los huecos de las paredes editables (`construccion_v3.md` §5): índice
    /// en [pieces] → máscara. [placed] y el asiento conservan el orden.
    /// </summary>
    public readonly DartMap<long, long> Masks;
    public readonly string Id;
    public readonly string Name;
    /// <summary>Celdas que ocupa en x y en z (sin girar).</summary>
    public readonly long Width;
    /// <summary>Celdas que ocupa en x y en z (sin girar).</summary>
    public readonly long Depth;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces;

    public Blueprint(string id, string name, long width, long depth, DartList<(double H, string Type, double X, double Yaw, double Z)> pieces, DartMap<long, long> masks = null, bool exact = false)
    {
        masks ??= new DartMap<long, long>();
        this.Id = id;
        this.Name = name;
        this.Width = width;
        this.Depth = depth;
        this.Pieces = pieces;
        this.Masks = masks;
        this.Exact = exact;
    }

    /// <summary>
    /// Las piezas giradas [quarter] cuartos de vuelta y llevadas a la
    /// esquina (ox, oz) y al alto [oh]. El giro es alrededor de la esquina
    /// y luego se corre de a celdas enteras: todo queda en la grilla.
    /// </summary>
    public DartList<(double H, string Type, double X, double Yaw, double Z)> Placed(double ox, double oz, double oh, long quarter)
    {
        long q = D.Mod(quarter, 4);
        const double c = 0.7;
        var (dx, dz) = (((double, double))(q switch
        {
            1 => (Depth * c, 0.0),
            2 => (Width * c, Depth * c),
            3 => (0.0, Width * c),
            _ => (0.0, 0.0),
        }));
        long cs = DartList<long>.Of(new long[] { 1L, 0L, -1L, 0L })[q];
        long sn = DartList<long>.Of(new long[] { 0L, 1L, 0L, -1L })[q];
        return D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l2_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in Pieces)
            {
                l2_.Add((H: oh + p.H, Type: p.Type, X: ox + dx + p.X * cs - p.Z * sn, Yaw: BlueprintsLib._wrap(p.Yaw + ((q * System.Math.PI) / 2L)), Z: oz + dz + p.X * sn + p.Z * cs));
            }
        });
    }

    /// <summary>Ancho y fondo girado [quarter] cuartos.</summary>
    public (long, long) SizeTurned(long quarter)
    {
        return D.IsOdd(quarter) ? (Depth, Width) : (Width, Depth);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", 3L },
            { "id", Id },
            { "nombre", Name },
            { "w", Width },
            { "d", Depth },
            { "p", D.Build(new DartList<DartList<object>>(), l3_ =>
            {
                foreach (var it4_ in Pieces.Indexed)
                {
                    long i = it4_.Item1;
                    (double H, string Type, double X, double Yaw, double Z) p = it4_.Item2;
                    l3_.Add(ScaffoldOfBlueprints.Row(p, Masks.Get(i) ?? 0));
                }
            }) },
        };
    }

    public static Blueprint FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var list = D.AsMap<object, object>(m)["p"];
        if (!(D.IsList(list)))
        {
            return null;
        }
        // Uno guardado antes de la escala ×1,75 (§3.1) crece al leerlo.
        double k = (BlueprintsLib._d(D.AsMap<object, object>(m)["v"]) >= 2L) ? 1.0 : BaseRules.Scale;
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        var masks = new DartMap<long, long>();
        foreach (var e in D.AsList<object>(list).Take(MaxPieces))
        {
            if ((!(D.IsList(e))) || D.AsList<object>(e).Length < 5)
            {
                continue;
            }
            var t = D.AsList<object>(e)[0];
            if ((!(t is string)) || (global::Worldloom.Features.Building.Domain.Pieces.Of(((string)t)) is null))
            {
                continue;
            }
            long mask = ScaffoldOfBlueprints.MaskOf(((string)t), D.AsList<object>(e));
            if (mask != 0)
            {
                masks[@out.Length] = mask;
            }
            @out.Add(D.Let<(string, double, double, double, double), (double H, string Type, double X, double Yaw, double Z)>((((string)t), BlueprintsLib._d(D.AsList<object>(e)[1]) * k, BlueprintsLib._d(D.AsList<object>(e)[2]) * k, BlueprintsLib._d(D.AsList<object>(e)[3]) * k, BlueprintsLib._d(D.AsList<object>(e)[4])), static r_ => (H: r_.Item4, Type: r_.Item1, X: r_.Item2, Yaw: r_.Item5, Z: r_.Item3)));
        }
        if (@out.IsEmpty)
        {
            return null;
        }
        return new Blueprint($"{D.S(D.AsMap<object, object>(m)["id"] ?? "propio")}", $"{D.S(D.AsMap<object, object>(m)["nombre"] ?? "Plano")}", D.ToInt(((D.NumOrNull(D.AsMap<object, object>(m)["w"])) ?? 1L)), D.ToInt(((D.NumOrNull(D.AsMap<object, object>(m)["d"])) ?? 1L)), @out, masks: masks, exact: true);
    }

    /// <summary>
    /// Un plano propio (§9.3) con las piezas de la caja de celdas entre
    /// (i0, j0) y (i1, j1), todos los niveles de [lo] a [hi] (alto del
    /// pie). [pieces]: (tipo, x, z, h, yaw) de la obra. Va relativo a la
    /// esquina de la caja y al nivel de [lo]. null si queda vacío.
    /// </summary>
    public static Blueprint Capture(string id, string name, IEnumerable<(double H, string Type, double X, double Yaw, double Z)> pieces, long i0, long j0, long i1, long j1, double lo, double hi, DartList<long> masks = null)
    {
        masks ??= new DartList<long>();
        const double c = 0.7;
        long ia = System.Math.Min(i0, i1);
        long ib = System.Math.Max(i0, i1);
        long ja = System.Math.Min(j0, j1);
        long jb = System.Math.Max(j0, j1);
        double x0 = ia * c;
        double z0 = ja * c;
        // Lo de la caja, entero: la copia es igual al original (§7 v3).
        var all = pieces.ToList();
        var keep = D.Build(new DartList<long>(), l5_ =>
        {
            foreach (var it6_ in all.Indexed)
            {
                long k = it6_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it6_.Item2;
                if (_inBox(p, i0, j0, i1, j1) && p.H >= lo - 0.3 && p.H <= hi + 0.3)
                {
                    l5_.Add(k);
                }
            }
        });
        if (keep.IsEmpty)
        {
            return null;
        }
        double bottom = keep.Map((long k) => all[k].H).Reduce(System.Math.Min);
        double level0 = BuildGrid.GroundLevel(bottom + 0.06) * BuildGrid.Level;
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        var kept = new DartMap<long, long>();
        foreach (long k in keep)
        {
            (double H, string Type, double X, double Yaw, double Z) p = all[k];
            if (k < masks.Length && (masks[k] != 0))
            {
                kept[@out.Length] = masks[k];
            }
            // Las de borde de la orilla de afuera entran (cierran la caja).
            @out.Add((H: p.H - level0, Type: p.Type, X: p.X - x0, Yaw: p.Yaw, Z: p.Z - z0));
            if (@out.Length >= MaxPieces)
            {
                break;
            }
        }
        if (@out.IsEmpty)
        {
            return null;
        }
        return new Blueprint(id, name, ib - ia + 1, jb - ja + 1, @out, masks: kept, exact: true);
    }

    /// <summary>
    /// Un plano con las piezas elegidas [picked] (pieza y máscara de
    /// huecos; `construccion_v3.md` §7): relativo a la esquina de la celda
    /// más baja y al nivel de la más baja. null si no hay piezas.
    /// </summary>
    public static Blueprint FromPieces(string id, string name, DartList<((double H, string Type, double X, double Yaw, double Z), long)> picked)
    {
        if (picked.IsEmpty)
        {
            return null;
        }
        const double c = 0.7;
        const double e = 0.0001;
        double minX = DartDouble.Infinity;
        double minZ = DartDouble.Infinity;
        double maxX = -DartDouble.Infinity;
        double maxZ = -DartDouble.Infinity;
        double lo = DartDouble.Infinity;
        foreach (var it7_ in picked)
        {
            (double H, string Type, double X, double Yaw, double Z) p = it7_.Item1;
            minX = System.Math.Min(minX, p.X);
            minZ = System.Math.Min(minZ, p.Z);
            maxX = System.Math.Max(maxX, p.X);
            maxZ = System.Math.Max(maxZ, p.Z);
            lo = System.Math.Min(lo, p.H);
        }
        long i0 = D.Floor(((minX / c) + e));
        long j0 = D.Floor(((minZ / c) + e));
        long w = System.Math.Max(1L, D.Ceil(((maxX / c) - e)) - i0);
        long d = System.Math.Max(1L, D.Ceil(((maxZ / c) - e)) - j0);
        double level0 = BuildGrid.GroundLevel(lo + 0.06) * BuildGrid.Level;
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        var masks = new DartMap<long, long>();
        foreach (var it8_ in picked.Take(MaxPieces))
        {
            (double H, string Type, double X, double Yaw, double Z) p = it8_.Item1;
            long m = it8_.Item2;
            if (m != 0)
            {
                masks[@out.Length] = m;
            }
            @out.Add((H: p.H - level0, Type: p.Type, X: p.X - i0 * c, Yaw: p.Yaw, Z: p.Z - j0 * c));
        }
        return new Blueprint(id, name, w, d, @out, masks: masks, exact: true);
    }

    /// <summary>
    /// Los índices de [pieces] que son cimiento de lo de arriba: los
    /// cimientos de celda y los bloques de relleno ([BuildSupport.isFill])
    /// con una pieza de celda que no es relleno encima, en su columna, y el
    /// escalón de entrada (una escalera bajo el piso más bajo) y los
    /// pilares de piedra bajo el piso más bajo. Los pone el asiento de cada
    /// plano del juego. Lo usa el paso de los mundos con bloques
    /// (`BuildState`); una copia sí los lleva.
    /// </summary>
    public static DartSet<long> FootingsOf(DartList<(double H, string Type, double X, double Yaw, double Z)> pieces)
    {
        const double c = 0.7;
        (long, long) col((double H, string Type, double X, double Yaw, double Z) p)
        {
            return (D.Floor((p.X / c)), D.Floor((p.Z / c)));
        }
        // Lo más bajo que no es relleno, por columna, y el piso más bajo.
        var low = new DartMap<(long, long), double>();
        double floor = DartDouble.Infinity;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
        {
            var d = global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type);
            if ((d is null) || (d.Snap != Snap.Cell) || d.IsPath)
            {
                continue;
            }
            if (BuildSupport.IsFill(p.Type))
            {
                continue;
            }
            (long, long) k = col(p);
            low[k] = System.Math.Min(low.Get(k) ?? DartDouble.Infinity, p.H);
            if ((!_stairs.Contains(p.Type)) && (!PlanSeat.StiltTypes.Contains(p.Type)))
            {
                floor = System.Math.Min(floor, p.H);
            }
        }
        // El escalón de entrada: una escalera que arranca bajo el piso más
        // bajo (las de adentro arrancan en un piso).
        bool step((double H, string Type, double X, double Yaw, double Z) p)
        {
            return (_stairs.Contains(p.Type) || PlanSeat.StiltTypes.Contains(p.Type)) && p.H < floor - 1e-3;
        }
        // Sobre pilares bajo el piso (§8), las vigas del piso más bajo son
        // parte de ese cimiento: tampoco viajan.
        bool stilts = pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => PlanSeat.StiltTypes.Contains(p.Type) && step(p));
        bool beam((double H, string Type, double X, double Yaw, double Z) p)
        {
            return stilts && BuildSupport.Beam(p.Type) && System.Math.Abs((p.H - floor)) < 1e-3;
        }
        return D.Build(new DartSet<long>(), l9_ =>
        {
            foreach (var it10_ in pieces.Indexed)
            {
                long i = it10_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it10_.Item2;
                if ((p.Type == global::Worldloom.Features.Building.Domain.Pieces.CimientoPiedra) || step(p) || beam(p) || (BuildSupport.IsFill(p.Type) && p.H < (low.Get(col(p)) ?? (-DartDouble.Infinity)) - 1e-3))
                {
                    l9_.Add(i);
                }
            }
        });
    }

    /// <summary>
    /// ¿Cae [p] en la huella de celdas entre (i0, j0) y (i1, j1)? Las de
    /// borde de la orilla de afuera entran (cierran la caja).
    /// </summary>
    public static bool _inBox((double H, string Type, double X, double Yaw, double Z) p, long i0, long j0, long i1, long j1)
    {
        const double c = 0.7;
        const double e = 0.000001;
        double x0 = System.Math.Min(i0, i1) * c;
        double x1 = (System.Math.Max(i0, i1) + 1) * c;
        double z0 = System.Math.Min(j0, j1) * c;
        double z1 = (System.Math.Max(j0, j1) + 1) * c;
        return p.X >= x0 - e && p.X <= x1 + e && p.Z >= z0 - e && p.Z <= z1 + e;
    }

    /// <summary>
    /// El pie más bajo, el pie más alto y el tope más alto de las piezas
    /// dentro de la huella (§9.3: la caja de Ctrl + C va de [lo] a [top] y
    /// se guarda todo entre [lo] y [hi]). null si no hay ninguna.
    /// </summary>
    public static (double Hi, double Lo, double Top)? HeightsIn(IEnumerable<(double H, string Type, double X, double Yaw, double Z)> pieces, long i0, long j0, long i1, long j1)
    {
        double? lo = default;
        double? hi = default;
        double? top = default;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
        {
            if (!_inBox(p, i0, j0, i1, j1))
            {
                continue;
            }
            double t = p.H + global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type).Height;
            lo = (lo is null) ? p.H : System.Math.Min(lo.Value, p.H);
            hi = (hi is null) ? p.H : System.Math.Max(hi.Value, p.H);
            top = (top is null) ? t : System.Math.Max(top.Value, t);
        }
        if (lo is null)
        {
            return null;
        }
        return (Hi: hi.Value, Lo: lo.Value, Top: top.Value);
    }

    /// <summary>Todo el costo de [pieces] (§9.2).</summary>
    public static DartMap<string, long> CostOf(IEnumerable<(double H, string Type, double X, double Yaw, double Z)> pieces)
    {
        var @out = new DartMap<string, long>();
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
        {
            foreach (var e in global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type).Cost.Entries)
            {
                @out[((string)(object)e.Key)] = (@out.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
        }
        return @out;
    }

    /// <summary>El costo del plano entero, sin cimiento.</summary>
    public DartMap<string, long> Cost
    {
        get => CostOf(Pieces);
    }

    /// <summary>
    /// «construida» o «construido», según el género de [name] (§9.2): lo
    /// dice su primera palabra («Casa del Hobbit», «Torre de vigía»:
    /// femenino; «Corral con establo», «Plano 3»: masculino).
    /// </summary>
    public static string BuiltWord(string name)
    {
        var first = DartString.ToLowerCase(((string)(object)DartString.Split(DartString.Trim(name), " ").First));
        var feminine = DartSet<string>.Of(new string[] { "torre", "base", "fuente", "calle", "nave" });
        var masculine = DartSet<string>.Of(new string[] { "día", "mapa", "sistema", "tema", "planeta" });
        bool fem = feminine.Contains(first) || (DartString.EndsWith(first, "a") && (!masculine.Contains(first))) || DartString.EndsWith(first, "ión") || DartString.EndsWith(first, "dad");
        return fem ? "construida" : "construido";
    }

    /// <summary>
    /// Casa de tierra (§9.2): lleva lomas de pasto. Su cimiento es de
    /// tierra y se rodea de un terraplén en pendiente.
    /// </summary>
    public bool Earthy
    {
        get => Pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => (p.Type == global::Worldloom.Features.Building.Domain.Pieces.Loma) || (p.Type == global::Worldloom.Features.Building.Domain.Pieces.LomaEsquina));
    }
}

/// <summary>
/// Un plano asentado en el terreno (`construccion.md` §9.2): el nivel de
/// grilla del piso, las piezas (los caminos pegados al suelo y, al final,
/// los bloques de cimiento) y por qué no va, si no va. Dart puro.
/// </summary>
public partial class PlanSeat
{
    /// <summary>El piso queda a lo sumo [sink] bajo el punto más alto de la huella.</summary>
    public const double Sink = 0.1;
    /// <summary>Un hueco de más de [gap] bajo una celda lleva cimiento.</summary>
    public const double Gap = 0.12;
    /// <summary>Bloques de cimiento como mucho (más: «muy desnivelado»).</summary>
    public const long MaxFoundation = 2;
    public static readonly string Foundation = global::Worldloom.Features.Building.Domain.Pieces.BloquePiedra;
    /// <summary>
    /// El cimiento de piedra de una celda: una pieza que baja hasta el
    /// terreno ([PillarDepth]); el de las casas de tierra sigue en bloques.
    /// </summary>
    public static readonly string StoneFooting = global::Worldloom.Features.Building.Domain.Pieces.CimientoPiedra;
    /// <summary>El cimiento y el terraplén de una casa de tierra (§9.2).</summary>
    public static readonly string EarthFoundation = global::Worldloom.Features.Building.Domain.Pieces.BloqueTierra;
    /// <summary>Una puerta más alta que esto sobre el suelo de afuera lleva escalón.</summary>
    public const double DoorStep = 0.15;
    /// <summary>
    /// Si el cimiento de alguna celda quedaría más de esto a la vista (u
    /// del mundo), el plano va sobre pilares con vigas en vez de cimiento
    /// (`construccion_v3.md` §8: un cimiento alto se ve como pedestal). El
    /// piso va en la grilla de niveles (0,735), así que en cualquier loma
    /// asoma hasta un nivel: los pilares, desde algo más de uno.
    /// </summary>
    public const double TallFooting = 1.0;
    /// <summary>La escalinata de entrada baja a lo sumo tantos tramos hacia afuera.</summary>
    public const long MaxSteps = 3;
    /// <summary>
    /// El escalón de entrada: de madera en las casas de tierra, de sillar
    /// (macizo hasta el suelo, como el cimiento) en las demás.
    /// </summary>
    public static readonly string WoodStep = global::Worldloom.Features.Building.Domain.Pieces.Escalera;
    /// <summary>
    /// El escalón de entrada: de madera en las casas de tierra, de sillar
    /// (macizo hasta el suelo, como el cimiento) en las demás.
    /// </summary>
    public static readonly string StoneStep = global::Worldloom.Features.Building.Domain.Pieces.EscaleraSillar;
    public static readonly DartSet<string> _doors = DartSet<string>.Of(new string[] { global::Worldloom.Features.Building.Domain.Pieces.Puerta, global::Worldloom.Features.Building.Domain.Pieces.PuertaRedonda, global::Worldloom.Features.Building.Domain.Pieces.Arco, global::Worldloom.Features.Building.Domain.Pieces.MarcoPuertaPiedra, global::Worldloom.Features.Building.Domain.Pieces.MarcoPuertaLadrillo, global::Worldloom.Features.Building.Domain.Pieces.MarcoPuertaAdobe, global::Worldloom.Features.Building.Domain.Pieces.MarcoPuertaSillar, global::Worldloom.Features.Building.Domain.Pieces.MarcoPuertaTroncos });
    /// <summary>Los pilares que pone el asiento (§8): de piedra o pilote de tronco.</summary>
    public static readonly DartSet<string> StiltTypes = DartSet<string>.Of(new string[] { global::Worldloom.Features.Building.Domain.Pieces.PilarPiedra, global::Worldloom.Features.Building.Domain.Pieces.PiloteTronco });
    public readonly long Level;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces;
    /// <summary>
    /// Máscaras por índice de [pieces] que pone el asiento: lo que baja cada
    /// pilar hasta el terreno ([PillarDepth]).
    /// </summary>
    public readonly DartMap<long, long> Masks;
    /// <summary>
    /// Cuántas de [pieces], al final, agrega el asiento (cimiento y
    /// escalones de entrada).
    /// </summary>
    public readonly long Foundations;
    public readonly string Why;

    public PlanSeat(long level, DartList<(double H, string Type, double X, double Yaw, double Z)> pieces, long foundations, string why, DartMap<long, long> masks = null)
    {
        masks ??= new DartMap<long, long>();
        this.Level = level;
        this.Pieces = pieces;
        this.Foundations = foundations;
        this.Why = why;
        this.Masks = masks;
    }

    /// <summary>
    /// El terreno como lo ve el apoyo de un plano asentado en el nivel
    /// [level] (`construccion_v3.md` §4): donde el asiento podría poner
    /// cimiento (el terreno hasta [maxFoundation] bloques y [gap] bajo el
    /// piso), el piso del plano cuenta como suelo. Así lo que el asiento de
    /// v2 deja suelto a ras del plano (la pared y la cerca de la obra de
    /// prueba en una loma) apoya, y lo que sale en voladizo más arriba no.
    /// </summary>
    public static System.Func<double, double, double> SeatGround(System.Func<double, double, double> groundAt, long level)
    {
        const double l = 0.735;
        double floor = level * l;
        return (double x, double z) =>
        {
            double g = groundAt(x, z);
            return (g >= floor - MaxFoundation * l - Gap) ? System.Math.Max(g, floor) : g;
        };
    }

    /// <summary>
    /// Lo que del asiento [seat] quedaría en el aire (`construccion_v3.md`
    /// §4), con lo que ya hay en la obra [existing]: lo que mira el martillo
    /// antes de proyectar (y el test del terreno real).
    /// </summary>
    public static DartList<PieceRecord> LooseOf(PlanSeat seat, System.Func<double, double, double> groundAt, long @base = -1, IEnumerable<PieceRecord> existing = null)
    {
        existing ??= new DartList<PieceRecord>();
        long id = -1;
        var recs = D.Build(new DartList<PieceRecord>(), l11_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in seat.Pieces)
            {
                l11_.Add(new PieceRecord(id: id--, @base: @base, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
            }
        });
        var sup = new BuildSupport(D.Build(new DartList<PieceRecord>(), l12_ =>
        {
            l12_.AddAll(existing);
            l12_.AddAll(recs);
        }), SeatGround(groundAt, seat.Level));
        return D.Build(new DartList<PieceRecord>(), l13_ =>
        {
            foreach (var r in recs)
            {
                if (!sup.Supported(r.Id))
                {
                    l13_.Add(r);
                }
            }
        });
    }

    /// <summary>
    /// Una copia o un plano propio ([Blueprint.exact]) en el nivel [level]:
    /// las piezas del original y nada más (`construccion_v3.md` §7). Solo
    /// los pilares, pilotes y cimientos que ya traía bajan hasta el terreno,
    /// como puestos a mano; uno parado sobre otro no baja (se encimarían).
    /// </summary>
    public static PlanSeat Exact(Blueprint bp, long quarter, double ox, double oz, long level, System.Func<double, double, double> groundAt)
    {
        var @out = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l14_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Placed(ox, oz, level * BuildGrid.Level, quarter))
            {
                l14_.Add(global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type).IsPath ? (H: groundAt(p.X, p.Z), Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z) : p);
            }
        });
        (long, long, long) spot(double x, double z, double h)
        {
            return (D.Round((x * 100L)), D.Round((z * 100L)), D.Round((h / BuildGrid.Level)));
        }
        var deep = D.Build(new DartSet<(long, long, long)>(), l15_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in @out)
            {
                if (PillarDepth.Applies(p.Type))
                {
                    l15_.Add(spot(p.X, p.Z, p.H));
                }
            }
        });
        return new PlanSeat(level, @out, 0L, null, masks: D.Build(new DartMap<long, long>(), l16_ =>
        {
            foreach (var it17_ in @out.Indexed)
            {
                long i = it17_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it17_.Item2;
                if (PillarDepth.Applies(p.Type))
                {
                    l16_[i] = deep.Contains(spot(p.X, p.Z, p.H - BuildGrid.Level)) ? PillarDepth.MaskFor(0.0) : PillarDepth.MaskCopy(p.H - groundAt(p.X, p.Z), bp.Masks.Get(i) ?? 0);
                }
            }
        }));
    }

    /// <summary>
    /// El nivel para poner la copia [bp] en el terreno: el mismo que tomaría
    /// su pieza más baja puesta a mano en el punto más alto que pisa.
    /// </summary>
    public static long ExactLevel(Blueprint bp, long quarter, double ox, double oz, System.Func<double, double, double> groundAt)
    {
        double top = -DartDouble.Infinity;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Placed(ox, oz, 0.0, quarter))
        {
            if (p.H > 0.3 || global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type).IsPath)
            {
                continue;
            }
            top = System.Math.Max(top, groundAt(p.X, p.Z));
        }
        return BuildGrid.GroundLevel(double.IsFinite(top) ? top : 0.0);
    }

    /// <summary>
    /// Si la copia puesta en [seat] se apoya en algo: una pieza suya toca el
    /// terreno o lo que ya hay ([existing]). Con eso basta.
    /// </summary>
    public static bool Holds(PlanSeat seat, System.Func<double, double, double> groundAt, IEnumerable<PieceRecord> existing = null)
    {
        existing ??= new DartList<PieceRecord>();
        long id = -1;
        var recs = D.Build(new DartList<PieceRecord>(), l18_ =>
        {
            foreach (var it19_ in seat.Pieces.Indexed)
            {
                long i = it19_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it19_.Item2;
                l18_.Add(new PieceRecord(id: id--, @base: -1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0, mask: seat.Masks.Get(i) ?? 0));
            }
        });
        var sup = new BuildSupport(D.Build(new DartList<PieceRecord>(), l20_ =>
        {
            l20_.AddAll(existing);
            l20_.AddAll(recs);
        }), groundAt);
        return recs.Any((PieceRecord r) => sup.Supported(r.Id));
    }

    /// <summary>
    /// Asienta [bp] girado [quarter] con la esquina en (ox, oz). [groundAt]
    /// da el alto del terreno en el marco de la base.
    /// </summary>
    public static PlanSeat Seat(Blueprint bp, long quarter, double ox, double oz, System.Func<double, double, double> groundAt)
    {
        const double c = 0.7;
        const double l = 0.735;
        var (w, d) = bp.SizeTurned(quarter);
        var corners = D.Build(new DartList<double>(), l21_ =>
        {
            for (long j = 0; j <= d; j++)
            {
                for (long i = 0; i <= w; i++)
                {
                    l21_.Add(groundAt(ox + i * c, oz + j * c));
                }
            }
        });
        var low = DartList<double>.Filled(w * d, 0.0);
        double top = -DartDouble.Infinity;
        for (long j = 0; j < d; j++)
        {
            for (long i = 0; i < w; i++)
            {
                var g = DartList<double>.Of(new double[]
                {
                    groundAt(ox + (i + 0.5) * c, oz + (j + 0.5) * c),
                    corners[j * (w + 1) + i],
                    corners[j * (w + 1) + i + 1],
                    corners[(j + 1) * (w + 1) + i],
                    corners[(j + 1) * (w + 1) + i + 1],
                });
                double lo = g.Reduce(System.Math.Min);
                double hi = g.Reduce(System.Math.Max);
                low[j * w + i] = lo;
                top = System.Math.Max(top, hi);
            }
        }
        long level = D.Ceil(((top - Sink) / l));
        double floor = level * l;
        long blocksFor(double ground)
        {
            double h = floor - ground;
            return (h <= Gap) ? 0L : D.Ceil(((h - Gap) / l));
        }
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        var cells = new DartSet<long>();
        foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Placed(ox, oz, floor, quarter))
        {
            var def = global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type);
            if (def.IsPath)
            {
                @out.Add((H: groundAt(p.X, p.Z), Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
                continue;
            }
            @out.Add(p);
            if ((def.Snap == Snap.Cell) && System.Math.Abs((p.H - floor)) < 0.06)
            {
                long i = D.Clamp(D.Floor(((p.X - ox) / c)), 0L, w - 1);
                long j = D.Clamp(D.Floor(((p.Z - oz) / c)), 0L, d - 1);
                cells.Add(j * w + i);
            }
        }
        long @base = @out.Length;
        // Por celda (`construccion_v3.md` §8): cimiento donde asoma hasta
        // [tallFooting]; las que asoman más van sobre pilares con vigas (en
        // una loma: muro de cimiento del lado alto, pocos pilares del bajo).
        var tall = D.Build(new DartSet<long>(), l22_ =>
        {
            if (!bp.Earthy)
            {
                foreach (long k in cells)
                {
                    if (floor - low[k] > TallFooting)
                    {
                        l22_.Add(k);
                    }
                }
            }
        });
        bool stilts = tall.IsNotEmpty;
        if (stilts)
        {
            _stilts(@out, cells, tall, w, ox, oz, level, _woody(@out));
        }
        foreach (long k in D.Also(cells.ToList(), o23_ => { o23_.Sort(); }))
        {
            if (tall.Contains(k))
            {
                continue;
            }
            long n = blocksFor(low[k]);
            double x = ox + ((D.Mod(k, w)) + 0.5) * c;
            double z = oz + ((D.DivInt(k, w)) + 0.5) * c;
            if (n == 0)
            {
                continue;
            }
            // Una pieza hasta el terreno (§2.1 v3), no una pila de bloques
            // (tampoco en las casas de tierra, etapa 5b).
            @out.Add((H: (level - 1) * l, Type: StoneFooting, X: x, Yaw: 0.0, Z: z));
        }
        // Muy desnivelado: solo si alguna celda con piso a ras pide más
        // cimiento del que hay. Un plano sin piso a ras (sobre pilares,
        // `construccion_v3.md` §4) no: ahí decide el apoyo.
        // Sobre pilares decide lo que bajan los pilares (más abajo).
        bool steep = cells.Any((long k) => (!tall.Contains(k)) && blocksFor(low[k]) > MaxFoundation);
        // Escalinata de entrada: afuera de cada puerta que quede alta sobre el
        // suelo de afuera (el paso del viajero es 0,22), tramos de un nivel
        // que bajan derecho hacia afuera hasta el suelo (a lo sumo
        // [maxSteps]), cada uno con su cimiento si le queda hueco debajo.
        string step = bp.Earthy ? WoodStep : StoneStep;
        foreach ((double Cx, double Cz, double Nx, double Nz, double X, double Z) e in DoorsOf(@out.Sublist(0L, @base), w, d, ox, oz, floor))
        {
            // En ladera, el suelo al pie de la hoja puede quedar más abajo que el
            // del medio de la celda de afuera.
            double low2 = System.Math.Min(groundAt(e.Cx, e.Cz), groundAt(e.Cx - e.Nx * c * 0.4, e.Cz - e.Nz * c * 0.4));
            if (floor - low2 <= DoorStep)
            {
                continue;
            }
            // La escalera sube hacia la puerta (−n): +x 3π/2, −x π/2, +z 0, −z π.
            double yaw = (e.Nx < (-0.5)) ? (3L * System.Math.PI) / 2L : (e.Nx > 0.5) ? System.Math.PI / 2L : (e.Nz < (-0.5)) ? 0.0 : System.Math.PI;
            for (long k = 0; k < MaxSteps; k++)
            {
                double x = e.Cx + e.Nx * k * c;
                double z = e.Cz + e.Nz * k * c;
                double h = (level - 1 - k) * l;
                double g = groundAt(x, z);
                @out.Add((H: h, Type: step, X: x, Yaw: yaw, Z: z));
                // El tramo que sigue, si este queda más de medio nivel sobre el
                // suelo de afuera (y hay suelo más abajo para llegar).
                double next = groundAt(x + e.Nx * c, z + e.Nz * c);
                bool more = h - g > (l / 2L) && h - next > (l / 2L) && k + 1 < MaxSteps;
                double under = h - g;
                long n = (under <= Gap) ? 0L : D.Ceil(((under - Gap) / l));
                if ((!more) && n + 1 + k > MaxFoundation + 1)
                {
                    steep = true;
                }
                if (n > 0)
                {
                    @out.Add((H: h - l, Type: StoneFooting, X: x, Yaw: 0.0, Z: z));
                }
                if (!more)
                {
                    break;
                }
            }
        }
        if (stilts)
        {
            // Los pilares que no llegan: muy desnivelado.
            foreach ((double H, string Type, double X, double Yaw, double Z) p in @out.Skip(@base))
            {
                if (StiltTypes.Contains(p.Type) && p.H - groundAt(p.X, p.Z) > PillarDepth.Max)
                {
                    steep = true;
                }
            }
        }
        if (bp.Earthy)
        {
            _berm(@out, @out.Sublist(0L, @base), w, d, ox, oz, level, groundAt);
        }
        string why = steep ? (string)("Muy desnivelado: busca un lugar más plano") : (string)(null);
        // Cada pilar y cada cimiento baja justo hasta el terreno (§2.1 v3).
        var masks = D.Build(new DartMap<long, long>(), l24_ =>
        {
            foreach (var it25_ in @out.Indexed)
            {
                long i = it25_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it25_.Item2;
                if (PillarDepth.Applies(p.Type))
                {
                    l24_[i] = PillarDepth.MaskFor(p.H - groundAt(p.X, p.Z));
                }
            }
        });
        return new PlanSeat(level, @out, @out.Length - @base, why, masks: masks);
    }

    /// <summary>
    /// Si las paredes del piso de abajo de [pieces] son bastante más de
    /// madera o troncos que de piedra, sillar, ladrillo o adobe: los pilares del
    /// asiento son pilotes de tronco con vigas de tronco.
    /// </summary>
    public static bool _woody(DartList<(double H, string Type, double X, double Yaw, double Z)> pieces)
    {
        if (pieces.IsEmpty)
        {
            return false;
        }
        double lo = pieces.Map(((double H, string Type, double X, double Yaw, double Z) p) => p.H).Reduce(System.Math.Min);
        long wood = 0;
        long stone = 0;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
        {
            var d = global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type);
            if ((d is null) || (d.Snap != Snap.Edge) || p.H > lo + 0.06)
            {
                continue;
            }
            if (d.Cost.Keys.Any(((a0) => BuildSupport.Heavy.Contains(a0))))
            {
                stone++;
            }
            else if (d.Cost.ContainsKey("madera"))
            {
                wood++;
            }
        }
        // Las ventanas, puertas y hastiales de madera de una casa de piedra
        // no la vuelven de madera: hace falta el doble.
        return wood > 2 * stone;
    }

    /// <summary>
    /// Pilares con vigas bajo las celdas altas [tall] de las celdas con piso
    /// a ras [cells] (`construccion_v3.md` §8). Una viga bajo cada borde de
    /// esas celdas que no tenga ya una pieza (la pared, la puerta) en el
    /// nivel del piso, y pilares solo donde hacen falta: en las esquinas
    /// de la orilla del piso y uno cada 2 celdas a lo largo de ella (y cada
    /// 2 × 2 adentro); ninguno junto a una celda con cimiento, que ya
    /// carga. De piedra, o pilotes de tronco con vigas de tronco si la casa
    /// es de madera ([wood]).
    /// </summary>
    public static void _stilts(DartList<(double H, string Type, double X, double Yaw, double Z)> @out, DartSet<long> cells, DartSet<long> tall, long w, double ox, double oz, long level, bool wood)
    {
        const double c = 0.7;
        const double l = 0.735;
        double floor = level * l;
        string key(double x, double z)
        {
            return $"{D.Round(((x / c) * 2L))}:{D.Round(((z / c) * 2L))}";
        }
        // Lo que ya ocupa un borde en el nivel del piso (la pared, la puerta)
        // o una esquina en el de abajo (un poste o pilar del plano).
        var taken = D.Build(new DartSet<string>(), l26_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in @out)
            {
                if (global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type) is var s27_ && s27_ is { } t28_ && t28_ is var d && ((d.Snap == Snap.Edge) && System.Math.Abs((p.H - floor)) < 0.06 || (d.Snap == Snap.Vertex) && System.Math.Abs((p.H - (floor - l))) < 0.06))
                {
                    l26_.Add(key(p.X, p.Z));
                }
            }
        });
        bool floored(long i, long j)
        {
            return i >= 0 && i < w && j >= 0 && cells.Contains(j * w + i);
        }
        bool high(long i, long j)
        {
            return floored(i, j) && tall.Contains(j * w + i);
        }
        var verts = new DartSet<(long, long)>();
        var edges = new DartSet<(long, long, bool)>();
        foreach (long k in tall)
        {
            long i = D.Mod(k, w);
            long j = D.DivInt(k, w);
            verts.AddAll(DartList<(long, long)>.Of(new (long, long)[] { (i, j), (i + 1, j), (i, j + 1), (i + 1, j + 1) }));
            edges.AddAll(DartList<(long, long, bool)>.Of(new (long, long, bool)[]
            {
                (i, j, true),
                (i, j + 1, true),
                (i, j, false),
                (i + 1, j, false),
            }));
        }
        string post = wood ? global::Worldloom.Features.Building.Domain.Pieces.PiloteTronco : global::Worldloom.Features.Building.Domain.Pieces.PilarPiedra;
        foreach (var it30_ in D.Also(verts.ToList(), o29_ =>
        {
            o29_.Sort(((long, long) a, (long, long) b) => (a.Item2 != b.Item2) ? a.Item2 - b.Item2 : a.Item1 - b.Item1);
        }))
        {
            long i = it30_.Item1;
            long j = it30_.Item2;
            // Las 4 celdas alrededor de la esquina: (i−1, j−1) (i, j−1)
            // (i−1, j) (i, j).
            var around = DartList<(long, long)>.Of(new (long, long)[] { (i - 1, j - 1), (i, j - 1), (i - 1, j), (i, j) });
            // Junto a una celda con cimiento: ya carga.
            if (around.Any(((long, long) q) => floored(q.Item1, q.Item2) && (!high(q.Item1, q.Item2))))
            {
                continue;
            }
            var inside = D.Build(new DartList<bool>(), l31_ =>
            {
                foreach ((long, long) q in around)
                {
                    l31_.Add(floored(q.Item1, q.Item2));
                }
            });
            long n = inside.Where((bool b) => b).Length;
            bool keep = default;
            if (n == 4)
            {
                keep = D.IsEven(i) && D.IsEven(j);
                // adentro
            }
            else if ((n == 2) && (inside[0] == inside[3]))
            {
                keep = true;
                // dos en diagonal: una esquina
            }
            else if (n == 2)
            {
                // Orilla derecha: a lo largo de x (arriba o abajo) o de z.
                keep = (inside[0] == inside[1]) ? D.IsEven(i) : D.IsEven(j);
            }
            else
            {
                keep = true;
                // esquina (1 o 3 celdas)
            }
            if (!keep)
            {
                continue;
            }
            double x = ox + i * c;
            double z = oz + j * c;
            if (taken.Contains(key(x, z)))
            {
                continue;
            }
            @out.Add((H: floor - l, Type: post, X: x, Yaw: 0.0, Z: z));
        }
        foreach (var it33_ in D.Also(edges.ToList(), o32_ =>
        {
            o32_.Sort(((long, long, bool) a, (long, long, bool) b) => (a.Item2 != b.Item2) ? a.Item2 - b.Item2 : (a.Item1 != b.Item1) ? a.Item1 - b.Item1 : (a.Item3 ? 0L : 1L) - (b.Item3 ? 0L : 1L));
        }))
        {
            long i = it33_.Item1;
            long j = it33_.Item2;
            bool alongX = it33_.Item3;
            double x = ox + (alongX ? i + 0.5 : (double)i) * c;
            double z = oz + (alongX ? (double)j : j + 0.5) * c;
            if (taken.Contains(key(x, z)))
            {
                continue;
            }
            @out.Add((H: floor, Type: wood ? global::Worldloom.Features.Building.Domain.Pieces.VigaTroncos : global::Worldloom.Features.Building.Domain.Pieces.VigaMadera, X: x, Yaw: alongX ? 0.0 : System.Math.PI / 2L, Z: z));
        }
    }

    /// <summary>
    /// El terraplén de una casa de tierra (§9.2): en cada celda de afuera
    /// del borde (menos en el frente de las puertas, que queda a la vista
    /// con sus ventanas) donde el suelo queda más de
    /// [gap] bajo el piso, bloques de tierra hasta el suelo (a lo sumo
    /// [maxFoundation]) y una loma encima que sube hacia la casa.
    /// </summary>
    public static void _berm(DartList<(double H, string Type, double X, double Yaw, double Z)> @out, DartList<(double H, string Type, double X, double Yaw, double Z)> house, long w, long d, double ox, double oz, long level, System.Func<double, double, double> groundAt)
    {
        const double c = 0.7;
        const double l = 0.735;
        double floor = level * l;
        // Los lados con puerta, por su normal hacia afuera.
        var fronts = D.Build(new DartSet<(long, long)>(), l34_ =>
        {
            foreach ((double Cx, double Cz, double Nx, double Nz, double X, double Z) e in DoorsOf(house, w, d, ox, oz, floor))
            {
                l34_.Add((D.Round(e.Nx), D.Round(e.Nz)));
            }
        });
        // Celda de afuera, su lado y el giro de la loma (sube hacia la casa,
        // como las del domo: 0 hacia +z, π hacia −z, −π/2 hacia +x, π/2
        // hacia −x).
        var ring = D.Build(new DartList<(long, long, (long, long), double)>(), l35_ =>
        {
            for (long i = 0; i < w; i++)
            {
                l35_.AddAll(DartList<(long, long, (long, long), double)>.Of(new (long, long, (long, long), double)[]
                {
                    (i, -1L, (0L, -1L), 0.0),
                    (i, d, (0L, 1L), System.Math.PI),
                }));
            }
            for (long j = 0; j < d; j++)
            {
                l35_.AddAll(DartList<(long, long, (long, long), double)>.Of(new (long, long, (long, long), double)[]
                {
                    (-1L, j, (-1L, 0L), (-System.Math.PI) / 2L),
                    (w, j, (1L, 0L), System.Math.PI / 2L),
                }));
            }
        });
        foreach (var it36_ in ring)
        {
            long i = it36_.Item1;
            long j = it36_.Item2;
            (long, long) side = it36_.Item3;
            double yaw = it36_.Item4;
            if (fronts.Contains(side))
            {
                continue;
            }
            double x = ox + (i + 0.5) * c;
            double z = oz + (j + 0.5) * c;
            double g = DartList<double>.Of(new double[]
            {
                groundAt(x, z),
                groundAt(x - (c / 2L), z - (c / 2L)),
                groundAt(x + (c / 2L), z - (c / 2L)),
                groundAt(x - (c / 2L), z + (c / 2L)),
                groundAt(x + (c / 2L), z + (c / 2L)),
            }).Reduce(System.Math.Min);
            double h = floor - g;
            if (h <= Gap)
            {
                continue;
            }
            // Un cimiento hasta el suelo (etapa 5b, no bloques de tierra) y la
            // loma encima.
            @out.Add((H: (level - 1) * l, Type: StoneFooting, X: x, Yaw: 0.0, Z: z));
            @out.Add((H: (level - 1) * l, Type: global::Worldloom.Features.Building.Domain.Pieces.Loma, X: x, Yaw: yaw, Z: z));
        }
    }

    /// <summary>
    /// Las puertas (y arcos) al nivel [floor] en el borde de la huella
    /// [w] × [d] con esquina en (ox, oz): dónde están, hacia dónde da
    /// afuera (nx, nz) y el centro de la celda de afuera (cx, cz). También
    /// las que dan a un patio del plano: con piso de un lado y nada (o un
    /// camino) del otro.
    /// </summary>
    public static DartList<(double Cx, double Cz, double Nx, double Nz, double X, double Z)> DoorsOf(DartList<(double H, string Type, double X, double Yaw, double Z)> pieces, long w, long d, double ox, double oz, double floor)
    {
        const double c = 0.7;
        DartList<(double Cx, double Cz, double Nx, double Nz, double X, double Z)> @out = new DartList<(double Cx, double Cz, double Nx, double Nz, double X, double Z)>();
        // Las celdas ocupadas a ras del piso (los caminos no cuentan).
        var floored = D.Build(new DartSet<(long, long)>(), l37_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
            {
                if (global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type) is var s38_ && s38_ is { } t39_ && t39_ is var d2 && ((d2.Snap == Snap.Cell) && (!d2.IsPath) && (d2.Layer != CellLayer.Roof) && System.Math.Abs((p.H - floor)) < 0.06))
                {
                    l37_.Add((D.Floor(((p.X - ox) / c)), D.Floor(((p.Z - oz) / c))));
                }
            }
        });
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
        {
            if ((!_doors.Contains(p.Type)) || System.Math.Abs((p.H - floor)) > 0.06)
            {
                continue;
            }
            double fx = (p.X - ox) / c;
            double fz = (p.Z - oz) / c;
            if (System.Math.Abs((fx - D.Round(fx))) < 1e-6)
            {
                long i = D.Round(fx);
                long j = D.Floor(fz);
                bool before = floored.Contains((i - 1, j));
                if (i > 0 && i < w && (before == floored.Contains((i, j))))
                {
                    continue;
                }
                bool low = i <= 0 || i < w && (!before);
                double nx = low ? -1.0 : 1.0;
                @out.Add((Cx: ox + (low ? i - 0.5 : i + 0.5) * c, Cz: oz + (j + 0.5) * c, Nx: nx, Nz: 0.0, X: p.X, Z: p.Z));
            }
            else
            {
                long i = D.Floor(fx);
                long j = D.Round(fz);
                bool before = floored.Contains((i, j - 1));
                if (j > 0 && j < d && (before == floored.Contains((i, j))))
                {
                    continue;
                }
                bool low = j <= 0 || j < d && (!before);
                double nz = low ? -1.0 : 1.0;
                @out.Add((Cx: ox + (i + 0.5) * c, Cz: oz + (low ? j - 0.5 : j + 0.5) * c, Nx: 0.0, Nz: nz, X: p.X, Z: p.Z));
            }
        }
        return @out;
    }
}

/// <summary>
/// Dónde va un plano llevado a pie (`construccion.md` §9.2): delante del
/// viajero, con su borde cercano a [gap] de los pies, encajado a la celda.
/// Dart puro.
/// </summary>
public static partial class PlanAnchor
{
    /// <summary>Del viajero al borde cercano del plano.</summary>
    public const double Gap = 1.5;

    /// <summary>
    /// La esquina (ox, oz) de un plano de [w] × [d] celdas para el viajero
    /// en (px, pz) mirando hacia (fx, fz) (horizontal, en el marco).
    /// </summary>
    public static (double, double) Corner(long w, long d, double px, double pz, double fx, double fz)
    {
        const double c = 0.7;
        var (cx, cz) = Center(w, d, px, pz, fx, fz);
        return (D.Round(((cx / c) - ((double)w / 2))) * c, D.Round(((cz / c) - ((double)d / 2))) * c);
    }

    /// <summary>El centro del plano sin encajar.</summary>
    public static (double, double) Center(long w, long d, double px, double pz, double fx, double fz)
    {
        const double c = 0.7;
        double len = System.Math.Sqrt(fx * fx + fz * fz);
        if (len < 1e-6)
        {
            _ = (fx, fz, len) = (0.0, 1.0, 1.0);
        }
        double ux = fx / len;
        double uz = fz / len;
        // Media huella a lo largo de la mirada.
        double half = ((System.Math.Abs(ux) * w + System.Math.Abs(uz) * d) * c) / 2L;
        double t = Gap + half;
        return (px + ux * t, pz + uz * t);
    }
}

/// <summary>
/// Un andamio (§9.2): las piezas pendientes de un plano proyectado en una
/// obra. Se guarda con el mundo; cada pendiente se construye sola (y sale
/// de aquí) o se quita el andamio entero.
/// </summary>
public partial class ScaffoldOfBlueprints
{
    /// <summary>Los huecos de las pendientes que son paredes editables (§5 v3).</summary>
    public readonly DartMap<long, long> Masks;
    public readonly long Id;
    public readonly long Base;
    public readonly string Name;
    /// <summary>Índice en el plano → pieza (en el marco de la base).</summary>
    public readonly DartMap<long, (double H, string Type, double X, double Yaw, double Z)> Pending;

    public ScaffoldOfBlueprints(long id, long @base, string name, DartMap<long, (double H, string Type, double X, double Yaw, double Z)> pending, DartMap<long, long> masks = null)
    {
        this.Id = id;
        this.Base = @base;
        this.Name = name;
        this.Pending = pending;
        this.Masks = masks ?? new DartMap<long, long>();
    }

    /// <summary>Las piezas de un cambio `proyectado` (`p`: [tipo, x, z, h, giro]).</summary>
    public static DartMap<long, (double H, string Type, double X, double Yaw, double Z)> Parse(object list)
    {
        var @out = new DartMap<long, (double H, string Type, double X, double Yaw, double Z)>();
        if (!(D.IsList(list)))
        {
            return @out;
        }
        long k = 0;
        foreach (var e in D.AsList<object>(list).Take(Blueprint.MaxPieces))
        {
            long i = k++;
            if ((!(D.IsList(e))) || D.AsList<object>(e).Length < 5)
            {
                continue;
            }
            var t = D.AsList<object>(e)[0];
            if ((!(t is string)) || (Pieces.Of(((string)t)) is null))
            {
                continue;
            }
            @out[i] = D.Let<(string, double, double, double, double), (double H, string Type, double X, double Yaw, double Z)>((((string)t), BlueprintsLib._d(D.AsList<object>(e)[1]), BlueprintsLib._d(D.AsList<object>(e)[2]), BlueprintsLib._d(D.AsList<object>(e)[3]), BlueprintsLib._d(D.AsList<object>(e)[4])), static r_ => (H: r_.Item4, Type: r_.Item1, X: r_.Item2, Yaw: r_.Item5, Z: r_.Item3));
        }
        return @out;
    }

    /// <summary>
    /// Una pieza como lista para los mensajes y el guardado; con huecos,
    /// la máscara de 6.º (`construccion_v3.md` §5).
    /// </summary>
    public static DartList<object> Row((double H, string Type, double X, double Yaw, double Z) p, long mask = 0)
    {
        return D.Build(new DartList<object>(), l40_ =>
        {
            l40_.Add(p.Type);
            l40_.Add(BlueprintsLib._r(p.X));
            l40_.Add(BlueprintsLib._r(p.Z));
            l40_.Add(BlueprintsLib._r(p.H));
            l40_.Add(BlueprintsLib._r(p.Yaw));
            if (mask != 0)
            {
                l40_.Add(mask);
            }
        });
    }

    /// <summary>La máscara de huecos de una fila (0 si no tiene o no vale).</summary>
    public static long MaskOf(string type, DartList<object> e)
    {
        if (e.Length < 6 || (!(D.IsNum(e[5]))))
        {
            return 0;
        }
        long m = D.ToInt((D.Num(e[5])));
        return PieceMasks.Valid(type, m) ? m : 0L;
    }

    /// <summary>Las máscaras de una lista de filas, por índice.</summary>
    public static DartMap<long, long> ParseMasks(object list)
    {
        var @out = new DartMap<long, long>();
        if (!(D.IsList(list)))
        {
            return @out;
        }
        long k = 0;
        foreach (var e in D.AsList<object>(list).Take(Blueprint.MaxPieces))
        {
            long i = k++;
            if ((!(D.IsList(e))) || D.AsList<object>(e).IsEmpty || (!(D.AsList<object>(e)[0] is string)))
            {
                continue;
            }
            long m = MaskOf((string)D.AsList<object>(e)[0], D.AsList<object>(e));
            if (m != 0)
            {
                @out[i] = m;
            }
        }
        return @out;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "i", Id },
            { "b", Base },
            { "nombre", Name },
            { "p", D.Build(new DartMap<string, DartList<object>>(), l41_ =>
            {
                foreach (var e in Pending.Entries)
                {
                    l41_[$"{D.L(e.Key)}"] = Row((((double H, string Type, double X, double Yaw, double Z))(object)e.Value), Masks.Get(D.L(e.Key)) ?? 0);
                }
            }) },
        };
    }

    public static ScaffoldOfBlueprints FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var rows = D.AsMap<object, object>(m)["p"];
        if (!(D.IsMap(rows)))
        {
            return null;
        }
        var pending = new DartMap<long, (double H, string Type, double X, double Yaw, double Z)>();
        var masks = new DartMap<long, long>();
        foreach (var e in D.AsMap<object, object>(rows).Entries)
        {
            long? i = DartInt.TryParse($"{D.S(e.Key)}");
            var one = Parse(DartList<object>.Of(new object[] { e.Value }));
            if ((i is not null) && one.IsNotEmpty)
            {
                pending[i.Value] = (((double H, string Type, double X, double Yaw, double Z))(object)one.Values.First);
                var mk = ParseMasks(DartList<object>.Of(new object[] { e.Value }));
                if (mk.IsNotEmpty)
                {
                    masks[i.Value] = D.L(mk.Values.First);
                }
            }
        }
        if (pending.IsEmpty)
        {
            return null;
        }
        return new ScaffoldOfBlueprints(D.ToInt(((D.NumOrNull(D.AsMap<object, object>(m)["i"])) ?? 0L)), D.ToInt(((D.NumOrNull(D.AsMap<object, object>(m)["b"])) ?? 0L)), $"{D.S(D.AsMap<object, object>(m)["nombre"] ?? "Plano")}", pending, masks: masks);
    }
}

/// <summary>Los planos del juego (§9.1): fijos, generados por código.</summary>
public static partial class Blueprints
{
    // Giros de las piezas de borde y de los techos (§3): un techo con
    // yaw 0 sube hacia +z; un hastial con yaw π/2 sube hacia +z.
    public const double _n = 0.0;
    // Giros de las piezas de borde y de los techos (§3): un techo con
    // yaw 0 sube hacia +z; un hastial con yaw π/2 sube hacia +z.
    public const double _s = 3.141592653589793;
    // Giros de las piezas de borde y de los techos (§3): un techo con
    // yaw 0 sube hacia +z; un hastial con yaw π/2 sube hacia +z.
    public const double _w = 1.5707963267948966;
    // Giros de las piezas de borde y de los techos (§3): un techo con
    // yaw 0 sube hacia +z; un hastial con yaw π/2 sube hacia +z.
    public const double _e = -1.5707963267948966;
    public static readonly DartList<Blueprint> All = DartList<Blueprint>.Of(new Blueprint[]
    {
        _hobbit(),
        _cabin(),
        _brickHouse(),
        _tower(),
        _wellPlaza(),
        _stableYard(),
    });

    public static Blueprint Of(string id)
    {
        foreach (var b in All)
        {
            if (b.Id == id)
            {
                return b;
            }
        }
        return null;
    }

    /// <summary>
    /// Casa del Hobbit (5 × 5): frente de adobe con la puerta redonda al
    /// medio; el domo (lomas sobre las paredes y tierra con pasto en el
    /// medio) va encima: adentro todo es piso libre (§9.1).
    /// </summary>
    public static Blueprint _hobbit()
    {
        var p = new Plan();
        const long n = 5;
        p.Fill(Pieces.Suelo, n, n);
        // Frente (sur): ventana, puerta al medio, ventana.
        for (long i = 0; i < n; i++)
        {
            p.EdgeX(((string)(i switch
            {
                2 => Pieces.PuertaRedonda,
                var c42_ when (c42_ == 1L || c42_ == 3L) => Pieces.VentanaRedonda,
                _ => Pieces.ParedAdobe,
            })), i, 0L);
        }
        for (long k = 0; k < n; k++)
        {
            p.EdgeX(Pieces.ParedAdobe, k, n);
            p.EdgeZ(Pieces.ParedAdobe, 0L, k);
            p.EdgeZ(Pieces.ParedAdobe, n, k);
        }
        // El domo: lomas sobre las paredes (capa de techo) que suben hacia
        // adentro, y tierra con pasto en el medio, un nivel más arriba.
        // Las esquinas bajan a los dos lados (corrida 15: el domo terminaba
        // en el corte de un cañón). La esquina baja hacia su −z y su −x.
        for (long i = 1; i < n - 1; i++)
        {
            p.Cell(Pieces.Loma, i, 0L, yaw: _n);
            p.Cell(Pieces.Loma, i, n - 1, yaw: _s);
        }
        p.Cell(Pieces.LomaEsquina, 0L, 0L, yaw: _n);
        p.Cell(Pieces.LomaEsquina, n - 1, 0L, yaw: _w);
        p.Cell(Pieces.LomaEsquina, n - 1, n - 1, yaw: _s);
        p.Cell(Pieces.LomaEsquina, 0L, n - 1, yaw: _e);
        for (long j = 1; j < n - 1; j++)
        {
            p.Cell(Pieces.Loma, 0L, j, yaw: _e);
            p.Cell(Pieces.Loma, n - 1, j, yaw: _w);
            // El medio: techo plano con tierra y pasto (v3 §8, sin bloques).
            for (long i = 1; i < n - 1; i++)
            {
                p.Cell(Pieces.TechoPasto, i, j, level: 1L);
            }
        }
        // Muebles contra los costados: el medio y la entrada quedan libres
        // para el lecho, la fogata y moverse.
        p.Free(Pieces.Farol, 0.4, 4.6);
        p.Free(Pieces.MesaComer, 4.4, 3.4);
        p.Free(Pieces.Banco, 4.4, 2.5);
        p.Free(Pieces.Cofre, 0.45, 0.5);
        return p.Done("hobbit", "Casa del Hobbit", n, n);
    }

    /// <summary>
    /// Cabaña de troncos a dos aguas (4 × 2), con el kit (v3 §8): paredes,
    /// marcos y hastiales de troncos.
    /// </summary>
    public static Blueprint _cabin()
    {
        var p = new Plan();
        p.Fill(Pieces.Suelo, 4L, 2L);
        p.EdgeX(Pieces.ParedTroncos, 0L, 0L);
        p.EdgeX(Pieces.MarcoPuertaTroncos, 1L, 0L);
        p.EdgeX(Pieces.MarcoVentanaTroncos, 2L, 0L);
        p.EdgeX(Pieces.ParedTroncos, 3L, 0L);
        p.EdgeX(Pieces.MarcoVentanaTroncos, 0L, 2L);
        p.EdgeX(Pieces.ParedTroncos, 1L, 2L);
        p.EdgeX(Pieces.ParedTroncos, 2L, 2L);
        p.EdgeX(Pieces.MarcoVentanaTroncos, 3L, 2L);
        // Los costados son hastiales: suben hacia el caballete (z = 1 celda).
        p.EdgeZ(Pieces.HastialTroncos, 0L, 0L, yaw: _w);
        p.EdgeZ(Pieces.HastialTroncos, 0L, 1L, yaw: _w + System.Math.PI);
        p.EdgeZ(Pieces.HastialTroncos, 4L, 0L, yaw: _w);
        p.EdgeZ(Pieces.HastialTroncos, 4L, 1L, yaw: _w + System.Math.PI);
        // De tablas: la paja de v1 se veía como una plancha verde pálida
        // (corrida 15).
        for (long i = 0; i < 4; i++)
        {
            p.Cell(Pieces.TechoTablas, i, 0L, yaw: _n);
            p.Cell(Pieces.TechoTablas, i, 1L, yaw: _s);
        }
        p.Free(Pieces.Mesa, 0.5, 1.5);
        p.Free(Pieces.Cofre, 3.5, 1.6);
        return p.Done("cabana", "Cabaña de troncos", 4L, 2L);
    }

    /// <summary>Casa de ladrillo de dos pisos con escalera adentro.</summary>
    public static Blueprint _brickHouse()
    {
        var p = new Plan();
        // Suelo de ladrillo menos la celda de la escalera (va sobre el
        // terreno, ocupa la capa del suelo).
        for (long i = 0; i < 4; i++)
        {
            for (long j = 0; j < 2; j++)
            {
                if ((i != 3) || (j != 0))
                {
                    p.Cell(Pieces.SueloLadrillo, i, j);
                }
            }
        }
        for (long lvl = 0; lvl < 2; lvl++)
        {
            for (long i = 0; i < 4; i++)
            {
                string front = ((lvl == 0) && (i == 1)) ? Pieces.MarcoPuertaLadrillo : ((i == 2) ? Pieces.MarcoVentanaLadrillo : Pieces.ParedLadrillo);
                p.EdgeX(front, i, 0L, level: lvl);
                p.EdgeX(D.IsOdd(i) ? Pieces.MarcoVentanaLadrillo : Pieces.ParedLadrillo, i, 2L, level: lvl);
            }
            // Arriba, los costados son hastiales que suben al caballete.
            for (long j = 0; j < 2; j++)
            {
                string side = (lvl == 1) ? Pieces.HastialLadrillo : Pieces.ParedLadrillo;
                double yaw = (lvl == 1) ? _w + j * System.Math.PI : _w;
                p.EdgeZ(side, 0L, j, level: lvl, yaw: yaw);
                p.EdgeZ(side, 4L, j, level: lvl, yaw: yaw);
            }
        }
        // Escalera en la esquina (3, 0): sube hacia el este, se entra desde
        // la celda (2, 0) y arriba se sale a la (3, 1).
        p.Cell(Pieces.Escalera, 3L, 0L, yaw: _e);
        for (long i = 0; i < 4; i++)
        {
            for (long j = 0; j < 2; j++)
            {
                if ((i == 3) && (j == 0))
                {
                    continue;
                }
                // el hueco de la escalera
                p.Cell(Pieces.Suelo, i, j, level: 1L);
            }
        }
        // Techo de tejas a dos aguas sobre el piso alto.
        for (long i = 0; i < 4; i++)
        {
            p.Cell(Pieces.TechoTejas, i, 0L, level: 1L, yaw: _n);
            p.Cell(Pieces.TechoTejas, i, 1L, level: 1L, yaw: _s);
        }
        p.Free(Pieces.MesaComer, 1.5, 1.5);
        p.Free(Pieces.Cofre, 0.5, 1.6);
        p.Free(Pieces.Farol, 0.4, 1.6, level: 1L);
        return p.Done("casa_ladrillo", "Casa de ladrillo", 4L, 2L);
    }

    /// <summary>Torre de vigía de sillar con escalera de mano y baranda.</summary>
    public static Blueprint _tower()
    {
        var p = new Plan();
        p.Fill(Pieces.SueloSillar, 2L, 2L);
        for (long lvl = 0; lvl < 3; lvl++)
        {
            for (long k = 0; k < 2; k++)
            {
                bool door = (lvl == 0) && (k == 0);
                p.EdgeX(door ? Pieces.Arco : Pieces.ParedSillar, k, 0L, level: lvl);
                p.EdgeX((lvl == 2) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, k, 2L, level: lvl);
                p.EdgeZ((lvl == 1) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, 0L, k, level: lvl);
                p.EdgeZ(Pieces.ParedSillar, 2L, k, level: lvl);
            }
            // Escalera de mano en el medio, de frente al norte.
            p.EdgeX(Pieces.EscaleraMano, 1L, 1L, level: lvl);
            for (long i = 0; i < 2; i++)
            {
                for (long j = 0; j < 2; j++)
                {
                    if ((i == 1) && (j == 1))
                    {
                        continue;
                    }
                    // el hueco de la escalera
                    p.Cell(Pieces.SueloSillar, i, j, level: lvl + 1);
                }
            }
        }
        for (long k = 0; k < 2; k++)
        {
            p.EdgeX(Pieces.Baranda, k, 0L, level: 3L);
            p.EdgeX(Pieces.Baranda, k, 2L, level: 3L);
            p.EdgeZ(Pieces.Baranda, 0L, k, level: 3L);
            p.EdgeZ(Pieces.Baranda, 2L, k, level: 3L);
        }
        p.Free(Pieces.Farol, 0.4, 0.4, level: 3L);
        return p.Done("torre", "Torre de vigía", 2L, 2L);
    }

    /// <summary>Plaza del pozo: losas, un pozo de muro bajo, faroles y bancos.</summary>
    public static Blueprint _wellPlaza()
    {
        var p = new Plan();
        for (long i = 0; i < 5; i++)
        {
            for (long j = 0; j < 5; j++)
            {
                if ((i == 2) && (j == 2))
                {
                    continue;
                }
                // el pozo
                p.Cell(Pieces.Losas, i, j);
            }
        }
        p.EdgeX(Pieces.MuroBajo, 2L, 2L);
        p.EdgeX(Pieces.MuroBajo, 2L, 3L);
        p.EdgeZ(Pieces.MuroBajo, 2L, 2L);
        p.EdgeZ(Pieces.MuroBajo, 3L, 2L);
        foreach (var it44_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (5L, 0L), (0L, 5L), (5L, 5L) }))
        {
            long i = it44_.Item1;
            long j = it44_.Item2;
            p.Vert(Pieces.Columna, i, j);
        }
        foreach (var it45_ in DartList<(double, double)>.Of(new (double, double)[] { (0.4, 0.4), (4.6, 0.4), (0.4, 4.6), (4.6, 4.6) }))
        {
            double x = it45_.Item1;
            double z = it45_.Item2;
            p.Free(Pieces.Farol, x, z);
        }
        p.Free(Pieces.Banco, 2.5, 0.8);
        p.Free(Pieces.Banco, 2.5, 4.2, yaw: System.Math.PI);
        p.Free(Pieces.Banco, 0.8, 2.5, yaw: System.Math.PI / 2L);
        p.Free(Pieces.Banco, 4.2, 2.5, yaw: (-System.Math.PI) / 2L);
        return p.Done("plaza_pozo", "Plaza del pozo", 5L, 5L);
    }

    /// <summary>Corral con establo: valla de tablas, portón y camino de grava.</summary>
    public static Blueprint _stableYard()
    {
        var p = new Plan();
        for (long k = 0; k < 6; k++)
        {
            if ((k != 2) && (k != 3))
            {
                p.EdgeX(Pieces.VallaTablas, k, 0L);
            }
            p.EdgeX(Pieces.VallaTablas, k, 8L);
        }
        for (long k = 0; k < 8; k++)
        {
            p.EdgeZ(Pieces.VallaTablas, 0L, k);
            p.EdgeZ(Pieces.VallaTablas, 6L, k);
        }
        foreach (var it46_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (6L, 0L), (0L, 8L), (6L, 8L), (2L, 0L), (4L, 0L) }))
        {
            long i = it46_.Item1;
            long j = it46_.Item2;
            p.Vert(Pieces.Poste, i, j);
        }
        for (long j = 0; j < 2; j++)
        {
            p.Cell(Pieces.CaminoGrava, 2L, j);
            p.Cell(Pieces.CaminoGrava, 3L, j);
        }
        // El establo (radio 0,9 u) entra entero detrás del camino.
        p.Vert(Pieces.Establo, 3L, 5L);
        p.Free(Pieces.Nido, 0.6, 0.6);
        return p.Done("corral_establo", "Corral con establo", 6L, 8L);
    }
}

/// <summary>Ayuda para armar planos en celdas (i, j) y niveles.</summary>
public partial class Plan
{
    public const double C = 0.7;
    public const double L = 0.735;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces = new DartList<(double H, string Type, double X, double Yaw, double Z)>();

    public void _add(string t, double x, double z, long level, double yaw)
    {
        Pieces.Add((H: level * L, Type: t, X: x, Yaw: BlueprintsLib._wrap(yaw), Z: z));
    }

    /// <summary>Pieza de celda.</summary>
    public void Cell(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, (j + 0.5) * C, level, yaw);
    }

    /// <summary>Todas las celdas de w × d.</summary>
    public void Fill(string t, long w, long d, long level = 0)
    {
        for (long i = 0; i < w; i++)
        {
            for (long j = 0; j < d; j++)
            {
                Cell(t, i, j, level: level);
            }
        }
    }

    /// <summary>Lado horizontal (corre en x) en z = j·c.</summary>
    public void EdgeX(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, j * C, level, yaw);
    }

    /// <summary>Lado vertical (corre en z) en x = i·c.</summary>
    public void EdgeZ(string t, long i, long j, long level = 0, double yaw = 1.5707963267948966)
    {
        _add(t, i * C, (j + 0.5) * C, level, yaw);
    }

    /// <summary>Esquina (postes, columnas, establo).</summary>
    public void Vert(string t, long i, long j, long level = 0)
    {
        _add(t, i * C, j * C, level, 0.0);
    }

    /// <summary>Mueble en (x, z) medidos en celdas.</summary>
    public void Free(string t, double x, double z, long level = 0, double yaw = 0.0)
    {
        _add(t, x * C, z * C, level, yaw);
    }

    public Blueprint Done(string id, string name, long w, long d)
    {
        return new Blueprint(id, name, w, d, DartList<(double H, string Type, double X, double Yaw, double Z)>.Unmodifiable(Pieces));
    }
}
public static partial class BlueprintsLib
{

    public static double _wrap(double a)
    {
        const double tau = 6.283185307179586;
        double r = D.Mod(a, tau);
        if (r < 0L)
        {
            r += tau;
        }
        if (System.Math.Abs((r - tau)) < 1e-9)
        {
            r = 0.0;
        }
        return r;
    }

    public static double _r(double v)
    {
        return D.RoundToDouble((v * 10000L)) / 10000L;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t47_ ? t47_ : default(double?)) ?? 0.0;
    }
}
