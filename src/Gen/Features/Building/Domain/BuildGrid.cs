// Traducido de features/building/domain/build_grid.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// La grilla 3D de v2 (§3): celdas de 0,4 u y niveles de 0,42 u desde el
/// centro de la base. Dart puro.
/// </summary>
public static partial class BuildGrid
{
    public const double Cell = 0.7;
    public const double Level = 0.735;
    /// <summary>Paso del giro sin grilla (15°).</summary>
    public const double FreeYawStep = 0.2617993877991494;

    /// <summary>El nivel de un pie a la altura [h].</summary>
    public static long LevelOf(double h)
    {
        return D.Floor(((h / Level) + 1e-6));
    }

    /// <summary>
    /// El nivel más cercano a un suelo de alto [ground] (un poco hacia abajo:
    /// el terreno puede asomar unos centímetros, mejor que flotar).
    /// </summary>
    public static long GroundLevel(double ground)
    {
        return D.Round(((ground - 0.06) / Level));
    }

    /// <summary>
    /// La clave del lugar de [def] en (x, z, yaw) del nivel [lvl], o null
    /// si no ocupa lugar (libres, establo, corral, caminos sueltos).
    /// </summary>
    public static string SlotOf(PieceDef def, double x, double z, double yaw, long lvl)
    {
        if (def.IsPath)
        {
            long i = D.Floor((x / Cell));
            long j = D.Floor((z / Cell));
            return $"p:{i}:{j}";
        }
        switch (def.Snap)
        {
            case var c1_ when c1_ == Snap.Free:
                return null;
            case var c2_ when c2_ == Snap.Vertex:
                // Las grandes (establo, corral) chocan por su radio.
                if (def.ModelRadius > 0.3)
                {
                    return null;
                }
                long i = D.Round((x / Cell));
                long j = D.Round((z / Cell));
                return $"v:{i}:{j}:{lvl}";
            case var c3_ when c3_ == Snap.Cell:
            case var c4_ when c4_ == Snap.Edge:
                var s = GridSnap.Snap(def, x, z, yaw).Slot;
                if (s is null)
                {
                    return null;
                }
                // La viga tiene su lugar en el borde, aparte del de la pared
                // (`construccion_v3.md` §3): la faja que separa dos pisos.
                return IsBeam(def) ? $"{s}:{lvl}:v" : $"{s}:{lvl}";
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Las vigas de borde: derechas y diagonales.</summary>
    public static bool IsBeam(PieceDef def)
    {
        return (def.Snap == Snap.Edge) && ((def.Id == Pieces.VigaMadera) || (def.Id == Pieces.VigaTroncos) || (def.Id == Pieces.VigaDiagonal) || (def.Id == Pieces.VigaDiagonal45));
    }

    /// <summary>
    /// La clave del lugar de una pieza ya puesta (de su alto): para las de
    /// v1, el nivel sale de `h` (estaban a ras del suelo: nivel 0).
    /// </summary>
    public static string SlotOfPlaced(PieceDef def, double x, double z, double yaw, double h, bool free = false)
    {
        return free ? (string)(null) : (string)(SlotOf(def, x, z, yaw, GroundLevel(h + 0.06)));
    }

    /// <summary>
    /// Encaja [def] donde apunta [aim] con el giro pedido [yaw].
    ///
    /// - Con [grid]: celda, borde o esquina del nivel que toca (§3). Si
    ///   apunta a una pieza, va del lado de la cara que mira; si apunta al
    ///   terreno, al nivel más cercano a ese suelo.
    /// - Sin [grid]: el punto exacto, con el giro de a 15°.
    ///
    /// [groundAt] da el alto del terreno en (x, z) (para los caminos, que
    /// siempre van pegados a él, y los muebles con grilla).
    /// </summary>
    public static (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place(PieceDef def, (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) aim, double yaw, bool grid, System.Func<double, double, double> groundAt)
    {
        // Un pelín del lado de afuera de la cara que se mira.
        const double eps = 0.02;
        double px = aim.X + aim.Nx * eps;
        double ph = aim.H + aim.Ny * eps;
        double pz = aim.Z + aim.Nz * eps;
        if (def.IsPath)
        {
            if (!grid)
            {
                double y = D.Round((yaw / FreeYawStep)) * FreeYawStep;
                return (Free: true, H: groundAt(px, pz), Level: 0L, Slot: (string)(null), X: px, Yaw: y, Z: pz);
            }
            long i = D.Floor((px / Cell));
            long j = D.Floor((pz / Cell));
            double x = (i + 0.5) * Cell;
            double z = (j + 0.5) * Cell;
            return (Free: false, H: groundAt(x, z), Level: 0L, Slot: $"p:{i}:{j}", X: x, Yaw: (GridSnap.Quarter(yaw) * System.Math.PI) / 2L, Z: z);
        }
        if (!grid)
        {
            double y = D.Round((yaw / FreeYawStep)) * FreeYawStep;
            // Contra una cara de costado, la pieza se aparta medio grosor; desde
            // abajo, cuelga.
            double side = System.Math.Sqrt(aim.Nx * aim.Nx + aim.Nz * aim.Nz);
            double half = ((double)(def.Snap switch
            {
                var c5_ when c5_ == Snap.Cell => Cell / 2L,
                var c6_ when c6_ == Snap.Edge => 0.03 * BaseRules.Scale,
                _ => System.Math.Max(def.Radius, 0.03),
            }));
            double h = aim.H;
            if (aim.Ny < (-0.5))
            {
                h -= def.Height;
            }
            return (Free: true, H: h, Level: LevelOf(h + 0.01), Slot: (string)(null), X: aim.X + ((side > 0.5) ? (double)((aim.Nx / side) * half) : (double)(0L)), Yaw: y, Z: aim.Z + ((side > 0.5) ? (double)((aim.Nz / side) * half) : (double)(0L)));
        }
        // Con grilla.
        if (def.Snap == Snap.Free)
        {
            // Muebles: a 0,1 u, sobre lo que se mira (no van por niveles).
            double x = D.Round((px / 0.1)) * 0.1;
            double z = D.Round((pz / 0.1)) * 0.1;
            double step = def.YawStep;
            return (Free: false, H: aim.Ground ? groundAt(x, z) : aim.H, Level: LevelOf(aim.H + 0.01), Slot: (string)(null), X: x, Yaw: D.Round((yaw / step)) * step, Z: z);
        }
        long lvl = aim.Ground ? GroundLevel(aim.H) : LevelOf(ph);
        (string Slot, double X, double Yaw, double Z) s = GridSnap.Snap(def, px, pz, yaw);
        return D.Let<(double, double, double, double, long, string, bool), (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)>((s.X, s.Z, lvl * Level, (def.Snap == Snap.Cell) ? ((GridSnap.Quarter(yaw) * System.Math.PI) / 2L) + ((def.Layer == CellLayer.Diagonal) ? (double)(System.Math.PI / 4L) : (double)(0L)) : s.Yaw, lvl, SlotOf(def, s.X, s.Z, s.Yaw, lvl), false), static r_ => (Free: r_.Item7, H: r_.Item3, Level: r_.Item5, Slot: r_.Item6, X: r_.Item1, Yaw: r_.Item4, Z: r_.Item2));
    }

    /// <summary>
    /// La misma colocación un nivel más arriba (si el lugar está ocupado, el
    /// martillo prueba encima: mirar una pared pone la de arriba).
    /// </summary>
    public static (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Up(PieceDef def, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p)
    {
        long lvl = p.Level + 1;
        return (Free: p.Free, H: lvl * Level, Level: lvl, Slot: SlotOf(def, p.X, p.Z, p.Yaw, lvl), X: p.X, Yaw: p.Yaw, Z: p.Z);
    }
}
