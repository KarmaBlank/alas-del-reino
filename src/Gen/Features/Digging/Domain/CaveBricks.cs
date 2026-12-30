// Traducido de features/digging/domain/cave_bricks.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// El campo de las cuevas v3 muestreado (`cuevas_v3.md` §6.1, paso 2):
/// un trozo de [chunkSize] u de lado (cubo en ejes del mundo) partido en
/// ladrillos de [brick]³ nodos cada [cell] u.
///
/// - Solo los ladrillos que pueden tener pared guardan sus nodos (int8 en
///   1/[quant] u, recortado a ±[clampDistance] u) y la superficie de cada
///   uno. Los demás son «todo aire» o «todo roca».
/// - De grueso a fino: el campo en el centro de cada ladrillo dice si
///   puede tener pared. Con |∇| ≤ [lipschitz], un ladrillo cuyo centro
///   está a más de [lipschitz] × su semidiagonal de la pared no la tiene.
/// - [sample] interpola entre nodos (trilineal): lo usan el mallado y la
///   física (§7), así coinciden.
/// </summary>
public partial class CaveChunkField
{
    /// <summary>Lado del trozo (u), nodos por lado del ladrillo, paso (u).</summary>
    public const double ChunkSize = 32.0;
    /// <summary>Lado del trozo (u), nodos por lado del ladrillo, paso (u).</summary>
    public const long Brick = 8;
    /// <summary>Lado del trozo (u), nodos por lado del ladrillo, paso (u).</summary>
    public const double Cell = 0.5;
    public const long BricksPerSide = 8;
    /// <summary>int8: 1/[quant] u, hasta ±[clampDistance] u.</summary>
    public const double Quant = 64.0;
    /// <summary>int8: 1/[quant] u, hasta ±[clampDistance] u.</summary>
    public const double ClampDistance = 1.984375;
    /// <summary>
    /// Un subladrillo lejos de la pared lo está al menos esto (u): sus
    /// nodos guardan una cota segura desde el centro en vez de su distancia
    /// (el signo es el bueno y ningún paso con cambio de signo los toca).
    /// </summary>
    public const double SubMargin = 0.65;
    /// <summary>Cota de |∇| del campo (la medida da 0,9–1,1; con margen).</summary>
    public const double Lipschitz = 1.25;
    /// <summary>
    /// Lo que las facetas (§4.3) pueden cambiar sin que se vea desde un
    /// punto lejos de la pared: cada punto mira solo las 2 × 2 × 2 celdas
    /// que lo rodean, así que en la roca detrás de un hueco de faceta (hasta
    /// [FacetRock.maxRecessDrop] u de hondo) el campo exacto puede dar más
    /// que la verdad, y en el aire una losa sobresale hasta
    /// [FacetRock.maxSlabRise] u. Toda cota desde un centro suma esto del
    /// lado que toca (con un centro a 3,3 u y un nodo a 0,83 u en 1,19 u se
    /// vio el salto).
    /// </summary>
    public const double RockSlack = 1.9;
    /// <summary>
    /// Lo que las facetas (§4.3) pueden cambiar sin que se vea desde un
    /// punto lejos de la pared: cada punto mira solo las 2 × 2 × 2 celdas
    /// que lo rodean, así que en la roca detrás de un hueco de faceta (hasta
    /// [FacetRock.maxRecessDrop] u de hondo) el campo exacto puede dar más
    /// que la verdad, y en el aire una losa sobresale hasta
    /// [FacetRock.maxSlabRise] u. Toda cota desde un centro suma esto del
    /// lado que toca (con un centro a 3,3 u y un nodo a 0,83 u en 1,19 u se
    /// vio el salto).
    /// </summary>
    public const double AirSlack = 0.6;
    public const long Rock = 0;
    public const long Air = 1;
    public const long Mixed = 2;
    public const long Unknown = 3;
    public readonly long Cx;
    public readonly long Cy;
    public readonly long Cz;
    public readonly DartList<CaveNetwork> Networks;
    public readonly DartList<(long From, CavePiece Piece, long To)> _chunkAmong;
    public readonly byte[] _state = new byte[BricksPerSide * BricksPerSide * BricksPerSide];
    public readonly float[] _coarse = new float[BricksPerSide * BricksPerSide * BricksPerSide];
    public readonly DartMap<long, sbyte[]> _values = new DartMap<long, sbyte[]>();
    public readonly DartMap<long, byte[]> _kinds = new DartMap<long, byte[]>();
    /// <summary>Cuántos puntos del campo exacto costó armarlo (hasta ahora).</summary>
    public long Evaluated = 0;

    /// <summary>
    /// El trozo (cx, cy, cz) con las piezas de [networks] (la región y sus
    /// vecinas: una galería puede pasar el borde), sin armar: cada ladrillo
    /// se arma la primera vez que se lo pide ([node], [sample],
    /// [distanceAt]). El mallado y la física piden solo los que tocan.
    /// </summary>
    public struct CtorLazy { }
    public CaveChunkField(CtorLazy _, long cx, long cy, long cz, DartList<CaveNetwork> networks)
    {
        this.Cx = cx;
        this.Cy = cy;
        this.Cz = cz;
        this.Networks = networks;
        this._chunkAmong = D.Build(new DartList<(long From, CavePiece Piece, long To)>(), l1_ =>
        {
            foreach (var n in networks)
            {
                foreach ((long From, CavePiece Piece, long To) c in n.PiecesNear(((cx + 0.5) * ChunkSize, (cy + 0.5) * ChunkSize, (cz + 0.5) * ChunkSize), ChunkSize / 2L))
                {
                    l1_.Add(c);
                }
            }
        });
        _state.FillRange(0L, _state.Length, _chunkAmong.IsEmpty ? Rock : Unknown);
        _coarse.FillRange(0L, _coarse.Length, CaveNetwork.Far);
    }

    /// <summary>El trozo entero, armado.</summary>
    public static CaveChunkField Build(long cx, long cy, long cz, DartList<CaveNetwork> networks)
    {
        var f = new CaveChunkField(default(CaveChunkField.CtorLazy), cx, cy, cz, networks);
        for (long i = 0; i < BricksPerSide * BricksPerSide * BricksPerSide; i++)
        {
            f._ensure(i);
        }
        return f;
    }

    /// <summary>
    /// Si alguna pieza puede tener aire a menos de [radius] de (x, y, z)
    /// (sus cotas, sin evaluar el campo): para saber qué secciones mallar.
    /// </summary>
    public bool Reaches(double x, double y, double z, double radius)
    {
        foreach ((long From, CavePiece Piece, long To) c in _chunkAmong)
        {
            if (c.Piece.BoundDistance(x, y, z, c.From, c.To) < radius)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Arma el ladrillo [index] si falta: de grueso a fino (§6.1).</summary>
    public void _ensure(long index)
    {
        if ((long)_state[index] != Unknown)
        {
            return;
        }
        const long per = 8;
        long bi = D.DivInt(index, (per * per));
        long bj = D.Mod((D.DivInt(index, per)), per);
        long bk = D.Mod(index, per);
        double ox = Cx * ChunkSize;
        double oy = Cy * ChunkSize;
        double oz = Cz * ChunkSize;
        const double span = 4.0;
        const double brickHalf = 2.0;
        double reach = Lipschitz * brickHalf * System.Math.Sqrt(3L);
        var chunkAmong = _chunkAmong;
        // El ladrillo cubre de su primer nodo al primero del siguiente
        // (lo que interpola sample).
        double bx = ox + bi * span;
        double by = oy + bj * span;
        double bz = oz + bk * span;
        (double, double, double) c = (bx + brickHalf, by + brickHalf, bz + brickHalf);
        // Las del trozo, con los tramos del eje que tocan el ladrillo.
        var among = D.Build(new DartList<(long From, CavePiece Piece, long To)>(), l2_ =>
        {
            foreach ((long From, CavePiece Piece, long To) a in chunkAmong)
            {
                if (CaveNetwork.Narrow(a, c.Item1, c.Item2, c.Item3, brickHalf) is { } t3_) l2_.Add(t3_);
            }
        });
        if (among.IsEmpty)
        {
            _state[index] = (byte)(Rock);
            return;
        }
        double dc = _evaluate(Networks, among, c.Item1, c.Item2, c.Item3).Distance;
        _coarse[index] = (float)(dc);
        Evaluated++;
        if (dc > reach + RockSlack + SubMargin)
        {
            _state[index] = (byte)(Rock);
            return;
        }
        if (dc < (-reach) - AirSlack - SubMargin)
        {
            _state[index] = (byte)(Air);
            return;
        }
        _state[index] = (byte)(Mixed);
        sbyte[] v = new sbyte[Brick * Brick * Brick];
        byte[] k = new byte[Brick * Brick * Brick];
        // Segundo y tercer nivel: 8 subladrillos de 4³ nodos y, en cada
        // uno, 8 grupos de 2³. Los que no pueden tener pared (ni a un
        // paso de ella) guardan una cota segura sin evaluar; solo se
        // evalúan nodo a nodo los grupos cerca de la pared.
        long n = 0;
        // La cota segura en el nodo o desde un centro (dc, su superficie)
        // a (ddx, ddy, ddz): lo que puede cambiar con |∇| ≤ 1,25. Queda
        // del lado bueno y a ≥ [subMargin] de la pared.
        void bound(long o, (double Distance, GallerySurface Surface) e, double ddx, double ddy, double ddz)
        {
            double r = Lipschitz * System.Math.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
            double dn = (e.Distance > 0L) ? e.Distance - r - RockSlack : e.Distance + r + AirSlack;
            v[o] = (sbyte)(D.Round((D.Clamp((double)dn, -ClampDistance, ClampDistance) * Quant)));
            k[o] = (byte)(e.Surface.Index);
        }
        long sub = D.DivInt(Brick, 2);
        long group = D.DivInt(sub, 2);
        const double subHalf = 0.75;
        const double groupHalf = 0.25;
        double subReach = Lipschitz * subHalf * System.Math.Sqrt(3L) + SubMargin;
        double groupReach = Lipschitz * groupHalf * System.Math.Sqrt(3L) + SubMargin;
        for (long s = 0; s < 8; s++)
        {
            long si = s & 1;
            long sj = (D.Shr(s, 1)) & 1;
            long sl = D.Shr(s, 2);
            double sx = bx + si * sub * Cell;
            double sy = by + sj * sub * Cell;
            double sz = bz + sl * sub * Cell;
            (double Distance, GallerySurface Surface) sc = _evaluate(Networks, among, sx + subHalf, sy + subHalf, sz + subHalf);
            n++;
            bool subFar = _far(sc.Distance, subReach);
            for (long g = 0; g < 8; g++)
            {
                long gi = (g & 1) * group;
                long gj = ((D.Shr(g, 1)) & 1) * group;
                long gl = (D.Shr(g, 2)) * group;
                (double Distance, GallerySurface Surface)? gc = default;
                if (!subFar)
                {
                    gc = _evaluate(Networks, among, sx + gi * Cell + groupHalf, sy + gj * Cell + groupHalf, sz + gl * Cell + groupHalf);
                    n++;
                }
                bool groupFar = (gc is not null) && _far(gc.Value.Distance, groupReach);
                for (long i = gi; i < gi + group; i++)
                {
                    for (long j = gj; j < gj + group; j++)
                    {
                        for (long l = gl; l < gl + group; l++)
                        {
                            long o = ((si * sub + i) * Brick + sj * sub + j) * Brick + sl * sub + l;
                            if (subFar)
                            {
                                bound(o, sc, i * Cell - subHalf, j * Cell - subHalf, l * Cell - subHalf);
                                continue;
                            }
                            if (groupFar)
                            {
                                bound(o, gc.Value, (i - gi) * Cell - groupHalf, (j - gj) * Cell - groupHalf, (l - gl) * Cell - groupHalf);
                                continue;
                            }
                            (double Distance, GallerySurface Surface) e = _evaluate(Networks, among, sx + i * Cell, sy + j * Cell, sz + l * Cell);
                            n++;
                            v[o] = (sbyte)(D.Round((D.Clamp((double)e.Distance, -ClampDistance, ClampDistance) * Quant)));
                            k[o] = (byte)(e.Surface.Index);
                        }
                    }
                }
            }
        }
        Evaluated += n;
        _values[index] = v;
        _kinds[index] = k;
    }

    /// <summary>
    /// Cada pieza se evalúa sola: la primera red solo presta el orden de
    /// [CaveNetwork.evaluate].
    /// </summary>
    public static (double Distance, GallerySurface Surface) _evaluate(DartList<CaveNetwork> networks, DartList<(long From, CavePiece Piece, long To)> among, double x, double y, double z)
    {
        return ((CaveNetwork)(object)networks.First).Evaluate(x, y, z, among: among);
    }

    /// <summary>Los ladrillos con nodos guardados.</summary>
    public long MixedBricks
    {
        get => _values.Length;
    }

    /// <summary>Bytes guardados (nodos, superficies y el estado de cada ladrillo).</summary>
    public long Bytes
    {
        get => _state.Length * 5 + _values.Length * Brick * Brick * Brick * 2;
    }

    /// <summary>
    /// La distancia guardada en el nodo (i, j, l) del trozo (0..255 por
    /// lado); fuera de un ladrillo con nodos, ±[clampDistance].
    /// </summary>
    public double Node(long i, long j, long l)
    {
        const long per = 8;
        long bi = D.DivInt(i, Brick);
        long bj = D.DivInt(j, Brick);
        long bk = D.DivInt(l, Brick);
        if (bi >= per || bj >= per || bk >= per)
        {
            return DartDouble.Nan;
        }
        long index = (bi * per + bj) * per + bk;
        _ensure(index);
        long s = (long)_state[index];
        if (s == Rock)
        {
            return ClampDistance;
        }
        if (s == Air)
        {
            return -ClampDistance;
        }
        sbyte[] v = _values[index];
        return (long)v[((D.Mod(i, Brick)) * Brick + (D.Mod(j, Brick))) * Brick + (D.Mod(l, Brick))] / Quant;
    }

    /// <summary>La superficie en el nodo más cercano (pared si no hay ladrillo).</summary>
    public GallerySurface SurfaceAt(double x, double y, double z)
    {
        long i = D.Round(((x - Cx * ChunkSize) / Cell));
        long j = D.Round(((y - Cy * ChunkSize) / Cell));
        long l = D.Round(((z - Cz * ChunkSize) / Cell));
        const long per = 8;
        long bi = D.DivInt(i, Brick);
        long bj = D.DivInt(j, Brick);
        long bk = D.DivInt(l, Brick);
        if (bi < 0 || bj < 0 || bk < 0 || bi >= per || bj >= per || bk >= per)
        {
            return GallerySurface.Wall;
        }
        long index = (bi * per + bj) * per + bk;
        _ensure(index);
        byte[] k = _kinds[index];
        if (k is null)
        {
            return GallerySurface.Wall;
        }
        return GallerySurface.Values[(long)k[((D.Mod(i, Brick)) * Brick + (D.Mod(j, Brick))) * Brick + (D.Mod(l, Brick))]];
    }

    /// <summary>
    /// La distancia para la física (§7), siempre con dato:
    /// - en un ladrillo con pared, [sample];
    /// - en uno todo roca o todo aire, una cota segura desde la rejilla de
    ///   4 u: la distancia del centro menos (o más) lo que puede cambiar
    ///   en medio ladrillo (sigue del lado bueno). «Roca lejos» o «aire
    ///   lejos», nunca «sin dato» (lo que congelaba los pies en v2).
    /// </summary>
    public double DistanceAt(double x, double y, double z)
    {
        const double span = 4.0;
        const long per = 8;
        long bi = D.Clamp(D.Floor(((x - Cx * ChunkSize) / span)), 0L, per - 1);
        long bj = D.Clamp(D.Floor(((y - Cy * ChunkSize) / span)), 0L, per - 1);
        long bk = D.Clamp(D.Floor(((z - Cz * ChunkSize) / span)), 0L, per - 1);
        long index = (bi * per + bj) * per + bk;
        _ensure(index);
        long s = (long)_state[index];
        if (s == Mixed)
        {
            return Sample(x, y, z);
        }
        const double slack = 4.330127;
        double dc = (double)_coarse[index];
        return (s == Rock) ? dc - slack - RockSlack : dc + slack + AirSlack;
    }

    /// <summary>
    /// Si un punto a [d] de la pared (con su margen del lado que toca) está
    /// a más de [reach].
    /// </summary>
    public static bool _far(double d, double reach)
    {
        return d > reach + RockSlack || d < (-reach) - AirSlack;
    }

    /// <summary>
    /// La distancia interpolada en (x, y, z), que debe caer en el trozo
    /// antes de su último nodo (el paso que comparte con el trozo vecino lo
    /// resuelve quien junta los trozos).
    /// </summary>
    public double Sample(double x, double y, double z)
    {
        double fx = (x - Cx * ChunkSize) / Cell;
        double fy = (y - Cy * ChunkSize) / Cell;
        double fz = (z - Cz * ChunkSize) / Cell;
        long i = D.Floor(fx);
        long j = D.Floor(fy);
        long l = D.Floor(fz);
        double tx = fx - i;
        double ty = fy - j;
        double tz = fz - l;
        double at(long a, long b, long c)
        {
            return Node(i + a, j + b, l + c);
        }
        double c00 = at(0L, 0L, 0L) * (1L - tx) + at(1L, 0L, 0L) * tx;
        double c10 = at(0L, 1L, 0L) * (1L - tx) + at(1L, 1L, 0L) * tx;
        double c01 = at(0L, 0L, 1L) * (1L - tx) + at(1L, 0L, 1L) * tx;
        double c11 = at(0L, 1L, 1L) * (1L - tx) + at(1L, 1L, 1L) * tx;
        return (c00 * (1L - ty) + c10 * ty) * (1L - tz) + (c01 * (1L - ty) + c11 * ty) * tz;
    }
}
