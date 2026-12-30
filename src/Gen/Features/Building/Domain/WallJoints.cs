// Traducido de features/building/domain/wall_joints.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Paredes apiladas (`construccion_v3.md` §2.4): una pared con otra justo
/// arriba o justo abajo, en el mismo borde, se ve como una sola pared
/// continua. El marco (la solera de abajo y la viga de arriba) va solo
/// donde la pared termina. Dart puro.
/// </summary>
public static partial class WallJoints
{
    /// <summary>Hay pared justo arriba (sin viga) / justo abajo (sin solera).</summary>
    public const long Above = 1;
    /// <summary>Hay pared justo arriba (sin viga) / justo abajo (sin solera).</summary>
    public const long Below = 2;
    /// <summary>Las piezas que llevan marco arriba o abajo y lo pierden al apilarse.</summary>
    public static readonly DartSet<string> Trimmed = DartSet<string>.Of(new string[] { Pieces.Pared, Pieces.MediaPared, Pieces.Ventana, Pieces.Puerta });

    /// <summary>
    /// Lo que cuenta como pared arriba o abajo: toda pared, ventana,
    /// puerta, arco, marco o hastial de borde (no cercas ni vigas).
    /// </summary>
    public static bool Stacks(string type)
    {
        return WallHoles.CanHole(type) || Pieces.Frames.ContainsKey(type) || DartSet<string>.Of(new string[] { Pieces.Ventana, Pieces.Puerta, Pieces.Hastial, Pieces.HastialLadrillo, Pieces.HastialTroncos, Pieces.HastialSillar, Pieces.HastialAdobe, Pieces.VentanaSillar, Pieces.VentanaLadrillo, Pieces.VentanaRedonda, Pieces.PuertaRedonda, Pieces.Arco }).Contains(type);
    }

    /// <summary>El alto de la pieza (u del mundo): un nivel, o medio en las medias.</summary>
    public static double HeightOf(string type)
    {
        return (WallHoles.CanHole(type) && (WallHoles.RowsOf(type) == 2)) ? BuildGrid.Level / 2L : BuildGrid.Level;
    }

    /// <summary>
    /// Las uniones de las piezas de [trimmed] entre [pieces] (de una obra):
    /// id → [above] | [below]; las que no tienen ninguna no están.
    /// </summary>
    public static DartMap<long, long> Of(IEnumerable<PieceRecord> pieces)
    {
        const double eps = 0.03;
        // Por borde (x, z redondeados): lo que apila ahí.
        var byEdge = new DartMap<(long, long), DartList<PieceRecord>>();
        (long, long) key(PieceRecord p)
        {
            return (D.Round((p.X / 0.05)), D.Round((p.Z / 0.05)));
        }
        var walls = D.Build(new DartList<PieceRecord>(), l1_ =>
        {
            foreach (var p in pieces)
            {
                if (Stacks(p.Type))
                {
                    l1_.Add(p);
                }
            }
        });
        foreach (var p in walls)
        {
            (byEdge[key(p)] ??= new DartList<PieceRecord>()).Add(p);
        }
        var @out = new DartMap<long, long>();
        foreach (var p in walls)
        {
            if (!Trimmed.Contains(p.Type))
            {
                continue;
            }
            double top = p.H + HeightOf(p.Type);
            long j = 0;
            foreach (var q in byEdge[key(p)])
            {
                if (D.Identical(q, p) || (q.Id == p.Id))
                {
                    continue;
                }
                if (System.Math.Abs((q.X - p.X)) > eps || System.Math.Abs((q.Z - p.Z)) > eps)
                {
                    continue;
                }
                // El mismo borde: paralelas (de a 180°).
                if (System.Math.Abs(System.Math.Sin(q.Yaw - p.Yaw)) > 0.1)
                {
                    continue;
                }
                if (System.Math.Abs((q.H - top)) < eps)
                {
                    j |= Above;
                }
                if (System.Math.Abs((q.H + HeightOf(q.Type) - p.H)) < eps)
                {
                    j |= Below;
                }
            }
            if (j != 0)
            {
                @out[p.Id] = j;
            }
        }
        return @out;
    }
}
