// Traducido de features/raft/domain/raft_rules.dart.
#nullable disable
namespace Worldloom.Features.Raft.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Lo que la balsa es para la física: su forma, su carga y hacia dónde va
/// la proa, en el marco de su obra. Sale de las piezas; no se guarda.
/// </summary>
public partial class RaftLayout
{
    /// <summary>El centro de los troncos y la proa (unitaria).</summary>
    public readonly double Cx;
    /// <summary>El centro de los troncos y la proa (unitaria).</summary>
    public readonly double Cz;
    /// <summary>El centro de los troncos y la proa (unitaria).</summary>
    public readonly double BowX;
    /// <summary>El centro de los troncos y la proa (unitaria).</summary>
    public readonly double BowZ;
    public readonly double HalfLength;
    public readonly double HalfWidth;
    /// <summary>Lo cargada que va: 0 vacía, 1 en el tope.</summary>
    public readonly double Load;
    public readonly long Sails;
    /// <summary>La espadilla (id de la pieza), o null.</summary>
    public readonly long? Oar;

    public RaftLayout(double cx, double cz, double bowX, double bowZ, double halfLength, double halfWidth, double load, long sails, long? oar)
    {
        this.Cx = cx;
        this.Cz = cz;
        this.BowX = bowX;
        this.BowZ = bowZ;
        this.HalfLength = halfLength;
        this.HalfWidth = halfWidth;
        this.Load = load;
        this.Sails = sails;
        this.Oar = oar;
    }
}

/// <summary>Las reglas de armar una balsa (`balsa_y_viento.md` §2).</summary>
public static partial class RaftRules
{
    public const string CarrierPrefix = "balsa:";
    /// <summary>Lo que aguanta cada tronco y la hondura mínima donde nace (u).</summary>
    public const double PerLog = 6.0;
    /// <summary>Lo que aguanta cada tronco y la hondura mínima donde nace (u).</summary>
    public const double MinDepth = 0.6;
    /// <summary>Hasta dónde llega desde su centro (u).</summary>
    public const double MaxSpan = 9.0;
    public const string NeedsWater = "La balsa va en el agua, donde haya hondura";
    public const string TooHeavy = "La balsa no aguanta más peso";
    public const string OffDeck = "Va sobre los troncos";
    public const string Apart = "Los troncos van pegados a la balsa";
    public const string Splits = "La balsa se partiría";
    public const string Holds = "Tiene algo encima";

    public static bool IsRaft(string carrier)
    {
        return (carrier is not null) && DartString.StartsWith(carrier, CarrierPrefix);
    }

    public static (long, long) CellOf(double x, double z)
    {
        return (D.Floor((x / BaseRules.Cell)), D.Floor((z / BaseRules.Cell)));
    }

    public static double WeightOf(PieceDef d)
    {
        if (d.Id == Pieces.BalsaTroncos)
        {
            return 0.0;
        }
        if (d.Stone || d.Cost.Keys.Any(((a0) => BuildSupport.Heavy.Contains(a0))))
        {
            return 3.0;
        }
        return 1.0;
    }

    public static DartSet<(long, long)> LogsOf(IEnumerable<PieceRecord> pieces)
    {
        return D.Build(new DartSet<(long, long)>(), l1_ =>
        {
            foreach (var p in pieces)
            {
                if (p.Type == Pieces.BalsaTroncos)
                {
                    l1_.Add(CellOf(p.X, p.Z));
                }
            }
        });
    }

    public static double _weight(IEnumerable<PieceRecord> pieces)
    {
        return pieces.Fold(0.0, (double s, PieceRecord p) => s + WeightOf(p.Def));
    }

    /// <summary>Por qué no se puede poner [def] en (x, z), o null.</summary>
    public static string PlaceProblem(IEnumerable<PieceRecord> pieces, PieceDef def, double x, double z)
    {
        var logs = LogsOf(pieces);
        var (i, j) = CellOf(x, z);
        if (System.Math.Sqrt(x * x + z * z) > MaxSpan)
        {
            return "La balsa ya es muy grande";
        }
        if (def.Id == Pieces.BalsaTroncos)
        {
            if (logs.IsEmpty)
            {
                return null;
            }
            return _around(i, j).Any(((a0) => logs.Contains(a0))) ? (string)(null) : (string)(Apart);
        }
        // Un borde o una esquina toca varias celdas: basta una con troncos.
        const double e = 0.05;
        bool on = D.Build(new DartList<(long, long)>(), l2_ =>
        {
            foreach (double dx in DartList<double>.Unmodifiable(new double[] { -e, e }))
            {
                foreach (double dz in DartList<double>.Unmodifiable(new double[] { -e, e }))
                {
                    l2_.Add(CellOf(x + dx, z + dz));
                }
            }
        }).Any(((a0) => logs.Contains(a0)));
        if (!on)
        {
            return OffDeck;
        }
        if (_weight(pieces) + WeightOf(def) > logs.Length * PerLog)
        {
            return TooHeavy;
        }
        return null;
    }

    /// <summary>Por qué no se puede quitar [gone], o null.</summary>
    public static string RemoveProblem(IEnumerable<PieceRecord> pieces, PieceRecord gone)
    {
        if (gone.Type != Pieces.BalsaTroncos)
        {
            return null;
        }
        var rest = D.Build(new DartList<PieceRecord>(), l3_ =>
        {
            foreach (var p in pieces)
            {
                if (p.Id != gone.Id)
                {
                    l3_.Add(p);
                }
            }
        });
        if (rest.IsEmpty)
        {
            return null;
        }
        var logs = LogsOf(rest);
        if (logs.IsEmpty)
        {
            return Holds;
        }
        var others = rest.Where((PieceRecord p) => p.Type != Pieces.BalsaTroncos);
        if (_weight(rest) > logs.Length * PerLog)
        {
            return TooHeavy;
        }
        foreach (var p in others)
        {
            if (PlaceProblem(rest.Where((PieceRecord q) => q.Type == Pieces.BalsaTroncos), p.Def, p.X, p.Z) == OffDeck)
            {
                return Holds;
            }
        }
        var seen = DartSet<(long, long)>.Of(new (long, long)[] { (((long, long))(object)logs.First) });
        var todo = DartList<(long, long)>.Of(new (long, long)[] { (((long, long))(object)logs.First) });
        while (todo.IsNotEmpty)
        {
            var (i, j) = todo.RemoveLast();
            foreach ((long, long) n in _around(i, j))
            {
                if (logs.Contains(n) && seen.Add(n))
                {
                    todo.Add(n);
                }
            }
        }
        return (seen.Length == logs.Length) ? (string)(null) : (string)(Splits);
    }

    public static DartList<(long, long)> _around(long i, long j)
    {
        return DartList<(long, long)>.Of(new (long, long)[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) });
    }

    /// <summary>
    /// La forma de la balsa. La proa queda del lado contrario a la
    /// espadilla; sin ella, hacia el norte de la obra.
    /// </summary>
    public static RaftLayout Layout(IEnumerable<PieceRecord> pieces)
    {
        var logs = LogsOf(pieces);
        if (logs.IsEmpty)
        {
            return null;
        }
        const double c = 0.7;
        double sx = 0.0;
        double sz = 0.0;
        foreach (var it4_ in logs)
        {
            long i = it4_.Item1;
            long j = it4_.Item2;
            sx += (i + 0.5) * c;
            sz += (j + 0.5) * c;
        }
        double cx = sx / logs.Length;
        double cz = sz / logs.Length;
        PieceRecord oar = default;
        long sails = 0;
        foreach (var p in pieces)
        {
            if ((p.Type == Pieces.Espadilla) && ((oar is null) || p.Id < oar.Id))
            {
                oar = p;
            }
            if (p.Type == Pieces.MastilVela)
            {
                sails++;
            }
        }
        double bx = 0.0;
        double bz = 1.0;
        if (oar is not null)
        {
            double dx = cx - oar.X;
            double dz = cz - oar.Z;
            if (System.Math.Abs(dx) > System.Math.Abs(dz))
            {
                bx = D.Sign(dx);
                bz = 0.0;
            }
            else if (dz != 0)
            {
                bz = D.Sign(dz);
            }
        }
        double length = 0.0;
        double width = 0.0;
        foreach (var it5_ in logs)
        {
            long i = it5_.Item1;
            long j = it5_.Item2;
            double x = (i + 0.5) * c - cx;
            double z = (j + 0.5) * c - cz;
            length = System.Math.Max(length, System.Math.Abs((x * bx + z * bz)) + (c / 2L));
            width = System.Math.Max(width, System.Math.Abs((x * bz - z * bx)) + (c / 2L));
        }
        return new RaftLayout(cx: cx, cz: cz, bowX: bx, bowZ: bz, halfLength: length, halfWidth: width, load: D.Clamp((double)(_weight(pieces) / (logs.Length * PerLog)), 0.0, 1.0), sails: sails, oar: (oar is { } t6_ ? ((long?)t6_.Id) : default(long?)));
    }
}
