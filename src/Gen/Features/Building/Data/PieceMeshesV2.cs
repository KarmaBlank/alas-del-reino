// Traducido de features/building/data/piece_meshes_v2.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class PieceMeshesLib
{
    // Mallas de las piezas de v2 (`construccion.md` §5.3). Mismo marco que
    // las de v1: x a lo largo, y arriba, z de frente; el origen es el pie bajo
    // su centro. Facetadas, con las marcas de `scenery.fmat`.
    public static readonly Vector3 _ashlar = Vector3.Create(0.8, 0.76, 0.67);
    // La piedra del cimiento: gris tibio, más oscura que el sillar (a pleno
    // sol se veía casi blanca, corrida 14).
    public static readonly Vector3 _footStone = Vector3.Create(0.55, 0.52, 0.47);
    public static readonly Vector3 _brick = Vector3.Create(0.72, 0.37, 0.25);
    public static readonly Vector3 _mortar = Vector3.Create(0.78, 0.74, 0.66);
    // Tierra cruda, ocre tirando a terracota: con el gris de la sombra y el
    // cielo el tono de antes (0,83 0,67 0,47) se veía gris azulado, como
    // pizarra (corrida 11 de `--prueba-obra`). Con marca de piedra: así la
    // cara en sombra conserva su color como la piedra (con la marca lisa se
    // veía casi negra, corrida 12).
    public static readonly Vector3 _adobe = Vector3.Create(0.84, 0.6, 0.38);
    public static readonly Vector3 _tile = Vector3.Create(0.68, 0.3, 0.2);
    public static readonly Vector3 _grass = Vector3.Create(0.38, 0.56, 0.26);
    public static readonly Vector3 _earth = Vector3.Create(0.45, 0.32, 0.2);
    public static readonly Vector3 _glass = Vector3.Create(0.62, 0.8, 0.86);
    public static readonly Vector3 _gravel = Vector3.Create(0.6, 0.58, 0.54);
    public static readonly Vector3 _concrete = Vector3.Create(0.74, 0.73, 0.7);
    public static readonly Vector3 _path = Vector3.Create(0.52, 0.4, 0.27);
    public static readonly Vector3 _hobbitGreen = Vector3.Create(0.24, 0.46, 0.3);
    public const double _c2 = 0.4;
    public const double _h2 = 0.42;
    public const double _half = 0.2;
    /// <summary>
    /// Ventana o puerta redondas (casa del Hobbit) en una pared de adobe.
    /// Radio del hueco de la puerta redonda y alto de su centro (modelo).
    /// </summary>
    public const double V2RoundDoorRadius = 0.16;
    /// <summary>
    /// Ventana o puerta redondas (casa del Hobbit) en una pared de adobe.
    /// Radio del hueco de la puerta redonda y alto de su centro (modelo).
    /// </summary>
    public const double V2RoundDoorCenter = 0.19;
    /// <summary>Lo que se hunde un cimiento bajo su pie (2 niveles, §2.1).</summary>
    public const double V3Sink = 0.84;
    /// <summary>El largo de la pared diagonal (modelo): la diagonal de una celda.</summary>
    public const double _v3Diag = 0.5656854249492381;
    /// <summary>Lo que sube un faldón (modelo): 26° (el de v1 y v2) y 45°.</summary>
    public const double V3Rise26 = 0.24;
    /// <summary>Lo que sube un faldón (modelo): 26° (el de v1 y v2) y 45°.</summary>
    public const double V3Rise45 = 0.47;
    public const double _v3Over = 0.07;
    // ── Caminos (losetas de una celda pegadas al terreno, §6) ───────────
    public const double _pathSkirt = 0.08;
    // ── Caminos (losetas de una celda pegadas al terreno, §6) ───────────
    public const double _pathTop = 0.03;
    // ── La balsa (`balsa_y_viento.md` §4) ────────────────────────────────
    public static readonly Vector3 _raftRope = Vector3.Create(0.74, 0.62, 0.4);

    /// <summary>Arma la pieza v2 [id] (false si no es de v2).</summary>
    public static bool _buildV2(MeshBuilder b, string id, long joints = 0)
    {
        switch (id)
        {
            case var c1_ when c1_ == Pieces.SueloSillar:
                PieceMeshesLib._v2AshlarFloor(b);
                break;
            case var c2_ when c2_ == Pieces.SueloLadrillo:
                PieceMeshesLib._v2BrickFloor(b);
                break;
            case var c3_ when c3_ == Pieces.BloquePiedra:
                PieceMeshesLib._v2StoneBlock(b);
                break;
            case var c4_ when c4_ == Pieces.BloqueSillar:
                PieceMeshesLib._v2AshlarBlock(b, PieceMeshesLib._h2);
                break;
            case var c5_ when c5_ == Pieces.BloqueLadrillo:
                PieceMeshesLib._v2BrickBlock(b);
                break;
            case var c6_ when c6_ == Pieces.BloqueAdobe:
                PieceMeshesLib._v2AdobeBlock(b);
                break;
            case var c7_ when c7_ == Pieces.BloqueTierra:
                PieceMeshesLib._v2SodBlock(b);
                break;
            case var c8_ when c8_ == Pieces.MedioMadera:
                PieceMeshesLib._v2WoodHalf(b);
                break;
            case var c9_ when c9_ == Pieces.MedioSillar:
                PieceMeshesLib._v2AshlarBlock(b, PieceMeshesLib._h2 / 2L);
                break;
            case var c10_ when c10_ == Pieces.ParedSillar:
                PieceMeshesLib._v2AshlarWall(b, 0.0, PieceMeshesLib._h2);
                break;
            case var c11_ when c11_ == Pieces.ParedLadrillo:
                PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2);
                break;
            case var c12_ when c12_ == Pieces.ParedAdobe:
                PieceMeshesLib._v2AdobeWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2);
                break;
            case var c13_ when c13_ == Pieces.MediaPared:
                PieceMeshes._planks(b, (-PieceMeshesLib._half) + 0.02, PieceMeshesLib._half - 0.02, 0.0, PieceMeshesLib._h2 / 2L, seed: 9L);
                PieceMeshes._post(b, -PieceMeshesLib._half, 0.0, PieceMeshesLib._h2 / 2L, bottom: 0.0);
                PieceMeshes._post(b, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2 / 2L, bottom: 0.0);
                // La viga, solo sin pared encima (§2.4 de v3).
                if ((joints & WallJoints.Above) == 0)
                {
                    PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.01, (PieceMeshesLib._h2 / 2L) - 0.02, -0.03), Vector3.Create(PieceMeshesLib._half + 0.01, (PieceMeshesLib._h2 / 2L) + 0.01, 0.03), PieceMeshes._woodDark, SurfaceMark.Bark);
                }
                break;
            case var c14_ when c14_ == Pieces.MediaParedSillar:
                PieceMeshesLib._v2AshlarWall(b, 0.0, PieceMeshesLib._h2 / 2L);
                break;
            case var c15_ when c15_ == Pieces.HastialLadrillo:
                PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2);
                PieceMeshesLib._v2Gable(b, PieceMeshesLib._brick, SurfaceMark.Stone);
                break;
            case var c16_ when c16_ == Pieces.VentanaSillar:
                PieceMeshesLib._v2GlassWindow(b, ashlar: true);
                break;
            case var c17_ when c17_ == Pieces.VentanaLadrillo:
                PieceMeshesLib._v2GlassWindow(b, ashlar: false);
                break;
            case var c18_ when c18_ == Pieces.VentanaRedonda:
                PieceMeshesLib._v2RoundOpening(b, door: false);
                break;
            case var c19_ when c19_ == Pieces.PuertaRedonda:
                PieceMeshesLib._v2RoundOpening(b, door: true);
                break;
            case var c20_ when c20_ == Pieces.Arco:
                PieceMeshesLib._v2Arch(b);
                break;
            case var c21_ when c21_ == Pieces.TechoTejas:
                PieceMeshesLib._v2TileRoof(b);
                break;
            case var c22_ when c22_ == Pieces.TechoTablas:
                PieceMeshesLib._v2BoardRoof(b);
                break;
            case var c23_ when c23_ == Pieces.Loma:
                PieceMeshesLib._v3Mound(b, corner: false);
                break;
            case var c24_ when c24_ == Pieces.LomaEsquina:
                PieceMeshesLib._v3Mound(b, corner: true);
                break;
            case var c25_ when c25_ == Pieces.Escalera:
                PieceMeshesLib._v2WoodStairs(b);
                break;
            case var c26_ when c26_ == Pieces.EscaleraSillar:
                PieceMeshesLib._v2StoneStairs(b);
                break;
            case var c27_ when c27_ == Pieces.EscaleraMano:
                PieceMeshesLib._v2Ladder(b);
                break;
            case var c28_ when c28_ == Pieces.VallaTablas:
                PieceMeshesLib._v2PicketFence(b);
                break;
            case var c29_ when c29_ == Pieces.Baranda:
                PieceMeshesLib._v2Railing(b);
                break;
            case var c30_ when c30_ == Pieces.MuroBajo:
                PieceMeshesLib._v2LowWall(b);
                break;
            case var c31_ when c31_ == Pieces.Poste:
                PieceMeshes._post(b, 0.0, 0.0, PieceMeshesLib._h2, w: 0.026);
                break;
            case var c32_ when c32_ == Pieces.Columna:
                PieceMeshesLib._v2Column(b);
                break;
            case var c33_ when c33_ == Pieces.CaminoTierra:
                PieceMeshesLib._v2DirtPath(b);
                break;
            case var c34_ when c34_ == Pieces.CaminoGrava:
                PieceMeshesLib._v2GravelPath(b);
                break;
            case var c35_ when c35_ == Pieces.Adoquines:
                PieceMeshesLib._v2Cobbles(b);
                break;
            case var c36_ when c36_ == Pieces.Losas:
                PieceMeshesLib._v2Flagstones(b);
                break;
            case var c37_ when c37_ == Pieces.CaminoLadrillo:
                PieceMeshesLib._v2BrickPath(b);
                break;
            case var c38_ when c38_ == Pieces.Concreto:
                PieceMeshesLib._v2Concrete(b);
                break;
            case var c39_ when c39_ == Pieces.BalsaTroncos:
                PieceMeshesLib._raftLogs(b);
                break;
            case var c40_ when c40_ == Pieces.MastilVela:
                PieceMeshesLib._raftMast(b);
                break;
            case var c41_ when c41_ == Pieces.Espadilla:
                PieceMeshesLib._raftFork(b);
                break;
            case var c42_ when c42_ == Pieces.Horno:
                PieceMeshesLib._v2Kiln(b);
                PieceMeshesLib._stKilnExtras(b);
                break;
            case var c43_ when c43_ == Pieces.MesaCantero:
                PieceMeshesLib._v2MasonBench(b);
                PieceMeshesLib._stMasonExtras(b);
                break;
            case var c44_ when c44_ == Pieces.Telar:
                PieceMeshesLib._stLoom(b);
                break;
            case var c45_ when c45_ == Pieces.Yunque:
                PieceMeshesLib._stAnvil(b);
                break;
            case var c46_ when c46_ == Pieces.Lenera:
                PieceMeshesLib._stWoodpile(b);
                break;
            case var c47_ when c47_ == Pieces.Rodillo:
                PieceMeshesLib._enRoller(b);
                break;
            case var c48_ when c48_ == Pieces.CorazonTorre:
                PieceMeshesLib._enHeart(b);
                break;
            case var c49_ when c49_ == Pieces.Caldera:
                PieceMeshesLib._enBoiler(b);
                break;
            case var c50_ when c50_ == Pieces.Molino:
                PieceMeshesLib._enMill(b);
                break;
            case var c51_ when c51_ == Pieces.RuedaAgua:
                PieceMeshesLib._enWheelStand(b);
                break;
            case var c52_ when c52_ == Pieces.PosteHierro:
                PieceMeshesLib._enIronPost(b);
                break;
            case var c53_ when c53_ == Pieces.PosteHilo:
                PieceMeshesLib._enPost(b);
                break;
            case var c54_ when c54_ == Pieces.Taladro:
                PieceMeshesLib._enDrillStand(b);
                break;
            case var c55_ when c55_ == Pieces.Banco:
                PieceMeshesLib._v2Bench(b);
                break;
            case var c56_ when c56_ == Pieces.MesaComer:
                PieceMeshesLib._v2Table(b);
                break;
            case var c57_ when c57_ == Pieces.PilarPiedra:
                PieceMeshesLib._v3Pillar(b);
                break;
            case var c58_ when c58_ == Pieces.PiloteTronco:
                PieceMeshesLib._v3LogPile(b);
                break;
            case var c59_ when c59_ == Pieces.TechoPasto:
                PieceMeshesLib._v3SodRoof(b);
                break;
            case var c60_ when c60_ == Pieces.CimientoPiedra:
                PieceMeshesLib._v3Footing(b);
                break;
            case var c61_ when c61_ == Pieces.ZocaloPiedra:
                PieceMeshesLib._v3Plinth(b);
                break;
            case var c62_ when c62_ == Pieces.VigaMadera:
                PieceMeshesLib._v3Beam(b);
                break;
            case var c63_ when c63_ == Pieces.Faldon45Tablas:
                PieceMeshesLib._v3Boards(b, PieceMeshesLib._v3Slope(PieceMeshesLib.V3Rise45));
                break;
            case var c64_ when c64_ == Pieces.Faldon45Tejas:
                PieceMeshesLib._v3Tiles(b, PieceMeshesLib._v3Slope(PieceMeshesLib.V3Rise45));
                break;
            case var c65_ when c65_ == Pieces.Faldon45Paja:
                PieceMeshesLib._v3Thatch(b, PieceMeshesLib._v3Slope(PieceMeshesLib.V3Rise45));
                break;
            case var c66_ when c66_ == Pieces.CumbreraTablas:
                PieceMeshesLib._v3Ridge(b, PieceMeshesLib.V3Rise26, tiles: false);
                break;
            case var c67_ when c67_ == Pieces.CumbreraTejas:
                PieceMeshesLib._v3Ridge(b, PieceMeshesLib.V3Rise26, tiles: true);
                break;
            case var c68_ when c68_ == Pieces.Cumbrera45Tablas:
                PieceMeshesLib._v3Ridge(b, PieceMeshesLib.V3Rise45, tiles: false);
                break;
            case var c69_ when c69_ == Pieces.Cumbrera45Tejas:
                PieceMeshesLib._v3Ridge(b, PieceMeshesLib.V3Rise45, tiles: true);
                break;
            case var c70_ when c70_ == Pieces.Hastial45:
                PieceMeshes._planks(b, (-PieceMeshesLib._half) + 0.02, PieceMeshesLib._half - 0.02, 0.0, PieceMeshesLib._h2, seed: 13L);
                PieceMeshes._post(b, -PieceMeshesLib._half, 0.0, PieceMeshesLib._h2, bottom: 0.0);
                PieceMeshes._post(b, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2, bottom: 0.0);
                PieceMeshesLib._v3GableTri(b, PieceMeshesLib.V3Rise45 - 0.05, PieceMeshes._wood, SurfaceMark.Bark);
                break;
            case var c71_ when c71_ == Pieces.HastialCumbrera45:
                // Tablas hasta el caballete de los faldones vecinos y un pico al
                // medio, bajo la cumbrera.
                const double r = 0.42;
                PieceMeshes._planks(b, (-PieceMeshesLib._half) + 0.02, PieceMeshesLib._half - 0.02, 0.0, PieceMeshesLib._h2 + r, seed: 19L);
                PieceMeshes._post(b, -PieceMeshesLib._half, 0.0, PieceMeshesLib._h2 + r, bottom: 0.0);
                PieceMeshes._post(b, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2 + r, bottom: 0.0);
                PieceMeshesLib._v3PeakTri(b, PieceMeshesLib._h2 + r, (PieceMeshesLib._half * PieceMeshesLib.V3Rise45) / (PieceMeshesLib._c2 + PieceMeshesLib._v3Over), PieceMeshes._wood, SurfaceMark.Bark);
                break;
            case var c72_ when c72_ == Pieces.ParedDiagonal:
                // A lo largo de x, de esquina a esquina de la celda (√2 celdas).
                const double l = 0.28284271247461906;
                PieceMeshes._planks(b, (-l) + 0.02, l - 0.02, 0.0, PieceMeshesLib._h2, seed: 17L);
                PieceMeshes._post(b, -l, 0.0, PieceMeshesLib._h2, bottom: 0.0);
                PieceMeshes._post(b, l, 0.0, PieceMeshesLib._h2, bottom: 0.0);
                break;
            case var c73_ when c73_ == Pieces.ParedDiagonalPiedra:
                PieceMeshesLib._v3StoneRun(b, PieceMeshesLib._v3Diag, PieceMeshesLib._h2);
                break;
            case var c74_ when c74_ == Pieces.Hastial45Ladrillo:
                PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2);
                PieceMeshesLib._v3GableTri(b, PieceMeshesLib.V3Rise45 - 0.05, PieceMeshesLib._brick, SurfaceMark.Stone);
                break;
            case var c75_ when Pieces.RoofCorners.ContainsKey(id):
                (bool Outer, bool Steep, bool Tiles) k = Pieces.RoofCorners.Get(id).Value;
                PieceMeshesLib._v3RoofCorner(b, k.Steep ? PieceMeshesLib.V3Rise45 : PieceMeshesLib.V3Rise26, outer: k.Outer, tiles: k.Tiles);
                break;
            case var c76_ when c76_ == Pieces.VigaDiagonal:
                PieceMeshesLib._v3Rafter(b, PieceMeshesLib.V3Rise26);
                break;
            case var c77_ when c77_ == Pieces.VigaDiagonal45:
                PieceMeshesLib._v3Rafter(b, PieceMeshesLib.V3Rise45);
                break;
            case var c78_ when c78_ == Pieces.ParedTroncos:
                PieceMeshesLib._v3LogWall(b, 0.0, PieceMeshesLib._h2);
                break;
            case var c79_ when c79_ == Pieces.MediaParedTroncos:
                PieceMeshesLib._v3LogWall(b, 0.0, PieceMeshesLib._h2 / 2L);
                break;
            case var c80_ when c80_ == Pieces.HastialTroncos:
                PieceMeshesLib._v3LogWall(b, 0.0, PieceMeshesLib._h2);
                PieceMeshesLib._v3LogGable(b);
                break;
            case var c81_ when c81_ == Pieces.PosteTroncos:
                PieceMeshes._post(b, 0.0, 0.0, PieceMeshesLib._h2, w: 0.042, color: PieceMeshesLib._v3LogColor(7L));
                break;
            case var c82_ when c82_ == Pieces.VigaTroncos:
                PieceMeshesLib._v3RoundLog(b, (-PieceMeshesLib._half) - 0.03, PieceMeshesLib._half + 0.03, -0.032, 0.0, 0.032, PieceMeshesLib._v3LogColor(3L));
                break;
            case var c83_ when c83_ == Pieces.HastialSillar:
                PieceMeshesLib._v2AshlarWall(b, 0.0, PieceMeshesLib._h2);
                PieceMeshesLib._v2Gable(b, PieceMeshesLib._ashlar, SurfaceMark.Stone);
                break;
            case var c84_ when c84_ == Pieces.MediaParedAdobe:
                PieceMeshesLib._v2AdobeWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2 / 2L);
                break;
            case var c85_ when c85_ == Pieces.HastialAdobe:
                PieceMeshesLib._v2AdobeWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2);
                PieceMeshesLib._v2Gable(b, PieceMeshesLib._adobe, SurfaceMark.Stone);
                break;
            case var c86_ when Pieces.Frames.ContainsKey(id):
                PieceMeshes._appendTransformed(b, WallHoleMeshes.FrameModel(id), Matrix4.Identity());
                break;
            default:
                return false;
        }
        return true;
    }

    public static double _v2Hash(long k, long salt)
    {
        return PieceMeshes._hash(k, salt);
    }

    /// <summary>
    /// Hileras de ladrillos traslapados entre [x0, x1] y [y0, y1], de grosor
    /// 2·[t], sobre un mortero hundido.
    /// </summary>
    public static void _v2BrickWall(MeshBuilder b, double x0, double x1, double y0, double y1, double t = 0.032, long seed = 0)
    {
        PieceMeshes.Box(b, Vector3.Create(x0, y0, (-t) + 0.005), Vector3.Create(x1, y1, t - 0.005), PieceMeshesLib._mortar * 0.85, SurfaceMark.Stone);
        long rows = System.Math.Max(1L, D.Round(((y1 - y0) / 0.06)));
        double dy = (y1 - y0) / rows;
        const double len = 0.1;
        for (long k = 0; k < rows; k++)
        {
            double ya = y0 + k * dy + 0.003;
            double yb = ya + dy - 0.006;
            double x = x0 + (D.IsOdd(k) ? (double)((-len) / 2L) : (double)(0L));
            long i = 0;
            while (x < x1 - 0.004)
            {
                double xa = System.Math.Max(x0, x) + 0.003;
                double xb = System.Math.Min(x1, x + len) - 0.003;
                if (xb - xa > 0.01)
                {
                    double sh = 0.86 + 0.2 * PieceMeshesLib._v2Hash(seed * 97 + k * 13 + i, 41L);
                    PieceMeshes._rough(b, Vector3.Create(xa, ya, -t), Vector3.Create(xb, yb, t), PieceMeshesLib._brick * sh, SurfaceMark.Stone, seed * 97 + k * 13 + i, jitter: 0.06);
                }
                x += len;
                i++;
            }
        }
    }

    /// <summary>Sillares: bloques casi parejos y biselados, dos o tres por hilera.</summary>
    public static void _v2AshlarRows(MeshBuilder b, double x0, double x1, double y0, double y1, double z0, double z1, long seed = 0)
    {
        PieceMeshes.Box(b, Vector3.Create(x0, y0, z0 + 0.005), Vector3.Create(x1, y1, z1 - 0.005), PieceMeshesLib._ashlar * 0.62, SurfaceMark.Stone);
        long rows = System.Math.Max(1L, D.Round(((y1 - y0) / 0.105)));
        double dy = (y1 - y0) / rows;
        for (long k = 0; k < rows; k++)
        {
            double ya = y0 + k * dy + 0.004;
            double yb = ya + dy - 0.008;
            long n = D.IsEven(k) ? 2L : 3L;
            double w = (x1 - x0) / n;
            for (long i = 0; i < n; i++)
            {
                double sh = 0.9 + 0.12 * PieceMeshesLib._v2Hash(seed * 31 + k * 7 + i, 43L);
                PieceMeshes._rough(b, Vector3.Create(x0 + i * w + 0.004, ya, z0), Vector3.Create(x0 + (i + 1) * w - 0.004, yb, z1), PieceMeshesLib._ashlar * sh, SurfaceMark.Stone, seed * 31 + k * 7 + i + 200, jitter: 0.07);
            }
        }
    }

    public static void _v2AshlarWall(MeshBuilder b, double y0, double y1)
    {
        PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, PieceMeshesLib._half, y0, y1, -0.036, 0.036, seed: 3L);
    }

    /// <summary>
    /// Adobe: paños grandes y lisos con las esquinas redondeadas (poco
    /// tallado), en dos tonos.
    /// </summary>
    public static void _v2AdobeWall(MeshBuilder b, double x0, double x1, double y0, double y1, double t = 0.04, long seed = 0)
    {
        // El alma, de punta a punta: los paños tallados no llegan al borde y
        // entre dos paredes seguidas se veía para afuera.
        PieceMeshes.Box(b, Vector3.Create(x0, y0, (-t) * 0.7), Vector3.Create(x1, y1, t * 0.7), PieceMeshesLib._adobe * 0.8, SurfaceMark.Stone);
        long rows = System.Math.Max(1L, D.Round(((y1 - y0) / 0.14)));
        double dy = (y1 - y0) / rows;
        for (long k = 0; k < rows; k++)
        {
            double sh = 0.93 + 0.1 * PieceMeshesLib._v2Hash(seed + k, 47L);
            // La junta: el cuerpo de la hilada, un poco más oscuro.
            PieceMeshes._rough(b, Vector3.Create(x0, y0 + k * dy, -t), Vector3.Create(x1, y0 + (k + 1) * dy + 0.004, t), PieceMeshesLib._adobe * sh * 0.86, SurfaceMark.Stone, seed * 11 + k + 300, jitter: 0.12);
            // La hilada abombada: más angosta arriba y abajo, asoma de las dos
            // caras y tiene los cantos blandos (otro bisel encima).
            PieceMeshes._rough(b, Vector3.Create(x0 + 0.004, y0 + k * dy + 0.012, (-t) - 0.006), Vector3.Create(x1 - 0.004, y0 + (k + 1) * dy - 0.01, t + 0.006), PieceMeshesLib._adobe * sh, SurfaceMark.Stone, seed * 11 + k + 340, jitter: 0.1);
            PieceMeshes._rough(b, Vector3.Create(x0 + 0.008, y0 + k * dy + 0.03, (-t) - 0.01), Vector3.Create(x1 - 0.008, y0 + (k + 1) * dy - 0.026, t + 0.01), PieceMeshesLib._adobe * sh * 1.05, SurfaceMark.Stone, seed * 11 + k + 380, jitter: 0.08);
        }
    }

    /// <summary>Triángulo del hastial (sube de −x a +x, como el de v1) de [color].</summary>
    public static void _v2Gable(MeshBuilder b, Vector3 color, double mark)
    {
        const double rise = 0.22;
        const double t = 0.03;
        var f = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-PieceMeshesLib._half, PieceMeshesLib._h2, -t),
            Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2, -t),
            Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2 + rise, -t),
        });
        var bk = D.Build(new DartList<Vector3>(), l87_ =>
        {
            foreach (var v in f)
            {
                l87_.Add(Vector3.Create(v.X, v.Y, t));
            }
        });
        var center = Vector3.Create(PieceMeshesLib._half / 2L, PieceMeshesLib._h2 + (rise / 3L), 0.0);
        PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
        PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
        for (long i = 0; i < 3; i++)
        {
            long j = D.Mod((i + 1), 3);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { f[i], f[j], bk[j], bk[i] }), center, color * 0.85, mark);
        }
    }

    // ── Suelos y bloques ─────────────────────────────────────────────────
    public static void _v2AshlarFloor(MeshBuilder b)
    {
        const double top = 0.035;
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, top - 0.012, PieceMeshesLib._half), PieceMeshesLib._ashlar * 0.6, SurfaceMark.Stone);
        for (long i = 0; i < 2; i++)
        {
            for (long j = 0; j < 2; j++)
            {
                PieceMeshes._rough(b, Vector3.Create((-PieceMeshesLib._half) + i * PieceMeshesLib._half + 0.005, 0.0, (-PieceMeshesLib._half) + j * PieceMeshesLib._half + 0.005), Vector3.Create((-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half - 0.005, top, (-PieceMeshesLib._half) + (j + 1) * PieceMeshesLib._half - 0.005), PieceMeshesLib._ashlar * (0.92 + 0.1 * PieceMeshesLib._v2Hash(i * 2 + j, 51L)), SurfaceMark.Stone, 400 + i * 2 + j, jitter: 0.06, keepBottom: true);
            }
        }
    }

    public static void _v2BrickFloor(MeshBuilder b)
    {
        const double top = 0.03;
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, top - 0.01, PieceMeshesLib._half), PieceMeshesLib._mortar * 0.8, SurfaceMark.Stone);
        // Espiga sencilla: hileras a lo largo de x y de z, alternadas.
        const long n = 4;
        const double w = 0.1;
        for (long k = 0; k < n; k++)
        {
            for (long i = 0; i < 2; i++)
            {
                Vector3 lo = D.IsEven(k) ? Vector3.Create((-PieceMeshesLib._half) + i * PieceMeshesLib._half + 0.004, 0.0, (-PieceMeshesLib._half) + k * w + 0.004) : Vector3.Create((-PieceMeshesLib._half) + k * w + 0.004, 0.0, (-PieceMeshesLib._half) + i * PieceMeshesLib._half + 0.004);
                Vector3 hi = D.IsEven(k) ? Vector3.Create((-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half - 0.004, top, (-PieceMeshesLib._half) + (k + 1) * w - 0.004) : Vector3.Create((-PieceMeshesLib._half) + (k + 1) * w - 0.004, top, (-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half - 0.004);
                PieceMeshes._rough(b, lo, hi, PieceMeshesLib._brick * (0.88 + 0.16 * PieceMeshesLib._v2Hash(k * 2 + i, 53L)), SurfaceMark.Stone, 420 + k * 2 + i, jitter: 0.05, keepBottom: true);
            }
        }
    }

    public static void _v2StoneBlock(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) + 0.01, -PieceMeshes.Skirt, (-PieceMeshesLib._half) + 0.01), Vector3.Create(PieceMeshesLib._half - 0.01, PieceMeshesLib._h2 - 0.01, PieceMeshesLib._half - 0.01), PieceMeshes._stone * 0.55, SurfaceMark.Stone);
        // 2 × 2 × 2 piedras irregulares.
        for (long k = 0; k < 8; k++)
        {
            long i = k & 1;
            long j = (D.Shr(k, 1)) & 1;
            long l = (D.Shr(k, 2)) & 1;
            PieceMeshes._rough(b, Vector3.Create((-PieceMeshesLib._half) + i * PieceMeshesLib._half + 0.003, ((l * PieceMeshesLib._h2) / 2L) + 0.003, (-PieceMeshesLib._half) + j * PieceMeshesLib._half + 0.003), Vector3.Create((-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half - 0.003, (((l + 1) * PieceMeshesLib._h2) / 2L) - 0.003, (-PieceMeshesLib._half) + (j + 1) * PieceMeshesLib._half - 0.003), PieceMeshes._stone * (0.85 + 0.16 * PieceMeshesLib._v2Hash(k, 57L)), SurfaceMark.Stone, 440 + k, jitter: 0.18);
        }
    }

    public static void _v2AshlarBlock(MeshBuilder b, double height)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, 0.01, PieceMeshesLib._half), PieceMeshesLib._ashlar * 0.6, SurfaceMark.Stone);
        long rows = System.Math.Max(1L, D.Round((height / 0.21)));
        double dy = height / rows;
        for (long k = 0; k < rows; k++)
        {
            for (long i = 0; i < 2; i++)
            {
                bool along = D.IsEven(k);
                Vector3 lo = along ? Vector3.Create(-PieceMeshesLib._half, k * dy, (-PieceMeshesLib._half) + i * PieceMeshesLib._half) : Vector3.Create((-PieceMeshesLib._half) + i * PieceMeshesLib._half, k * dy, -PieceMeshesLib._half);
                Vector3 hi = along ? Vector3.Create(PieceMeshesLib._half, (k + 1) * dy, (-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half) : Vector3.Create((-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half, (k + 1) * dy, PieceMeshesLib._half);
                PieceMeshes._rough(b, lo + Vector3.Create(0.003, 0.003, 0.003), hi - Vector3.Create(0.003, 0.003, 0.003), PieceMeshesLib._ashlar * (0.9 + 0.12 * PieceMeshesLib._v2Hash(k * 2 + i, 59L)), SurfaceMark.Stone, 460 + k * 2 + i, jitter: 0.05);
            }
        }
    }

    public static void _v2BrickBlock(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) + 0.008, -PieceMeshes.Skirt, (-PieceMeshesLib._half) + 0.008), Vector3.Create(PieceMeshesLib._half - 0.008, PieceMeshesLib._h2 - 0.004, PieceMeshesLib._half - 0.008), PieceMeshesLib._mortar * 0.8, SurfaceMark.Stone);
        const long rows = 6;
        const double dy = 0.06999999999999999;
        for (long k = 0; k < rows; k++)
        {
            for (long i = 0; i < 2; i++)
            {
                bool along = D.IsEven(k);
                Vector3 lo = along ? Vector3.Create(-PieceMeshesLib._half, k * dy, (-PieceMeshesLib._half) + i * PieceMeshesLib._half) : Vector3.Create((-PieceMeshesLib._half) + i * PieceMeshesLib._half, k * dy, -PieceMeshesLib._half);
                Vector3 hi = along ? Vector3.Create(PieceMeshesLib._half, (k + 1) * dy, (-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half) : Vector3.Create((-PieceMeshesLib._half) + (i + 1) * PieceMeshesLib._half, (k + 1) * dy, PieceMeshesLib._half);
                PieceMeshes._rough(b, lo + Vector3.Create(0.004, 0.004, 0.004), hi - Vector3.Create(0.004, 0.004, 0.004), PieceMeshesLib._brick * (0.86 + 0.18 * PieceMeshesLib._v2Hash(k * 2 + i, 61L)), SurfaceMark.Stone, 480 + k * 2 + i, jitter: 0.04);
            }
        }
    }

    public static void _v2AdobeBlock(MeshBuilder b)
    {
        PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2 * 0.55, PieceMeshesLib._half), PieceMeshesLib._adobe * 0.96, SurfaceMark.Stone, 500L, jitter: 0.06, keepBottom: true);
        PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, PieceMeshesLib._h2 * 0.55 - 0.01, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2, PieceMeshesLib._half), PieceMeshesLib._adobe * 1.03, SurfaceMark.Stone, 501L, jitter: 0.06);
    }

    public static void _v2SodBlock(MeshBuilder b)
    {
        PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2 - 0.04, PieceMeshesLib._half), PieceMeshesLib._earth, SurfaceMark.Stone, 510L, jitter: 0.05, keepBottom: true);
        // Tapa de pasto que cuelga un poco por los costados, con mechones.
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.004, PieceMeshesLib._h2 - 0.06, (-PieceMeshesLib._half) - 0.004), Vector3.Create(PieceMeshesLib._half + 0.004, PieceMeshesLib._h2, PieceMeshesLib._half + 0.004), PieceMeshesLib._grass, SurfaceMark.Leaves);
        PieceMeshesLib._v2Tufts(b, PieceMeshesLib._h2, 7L, 520L);
    }

    /// <summary>
    /// Techo plano de pasto (etapa 5b): tablas abajo (se ven desde adentro),
    /// una capa de tierra y la tapa de pasto con mechones, como el bloque de
    /// tierra pero de un palmo de alto.
    /// </summary>
    public static void _v3SodRoof(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -0.03, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, -0.005, PieceMeshesLib._half), PieceMeshes._plankTint(77L), SurfaceMark.Bark);
        // La tierra, hasta la tapa (0,28: la cumbre de la loma de al lado).
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -0.005, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, 0.27, PieceMeshesLib._half), PieceMeshesLib._earth, SurfaceMark.Stone);
        // Tapa facetada: 0,28 en los bordes (se une a la loma) y un poco de
        // domo con relieve adentro (corrida 15).
        const long n = 6;
        const double e = 0.20400000000000001;
        double top(double x, double z)
        {
            double env = System.Math.Sin((System.Math.PI * (x + e)) / (2L * e)) * System.Math.Sin((System.Math.PI * (z + e)) / (2L * e));
            double lump = System.Math.Sin(23L * x + 0.4) * System.Math.Cos(19L * z + 2.2) + 0.5 * System.Math.Sin(41L * x + 37L * z + 1.1);
            return 0.28 + env * (0.03 + 0.025 * lump);
        }
        long tri = 0;
        Vector3 p(long i, long k)
        {
            double x = (-e) + ((2L * e * i) / n);
            double z = (-e) + ((2L * e * k) / n);
            return Vector3.Create(x, top(x, z), z);
        }
        for (long i = 0; i < n; i++)
        {
            for (long k = 0; k < n; k++)
            {
                foreach (var t in DartList<DartList<Vector3>>.Of(new DartList<Vector3>[]
                {
                    DartList<Vector3>.Of(new Vector3[] { p(i, k), p(i + 1, k), p(i + 1, k + 1) }),
                    DartList<Vector3>.Of(new Vector3[] { p(i, k), p(i + 1, k + 1), p(i, k + 1) }),
                }))
                {
                    double hh = PieceMeshesLib._v2Hash(tri++, 533L);
                    var col = PieceMeshesLib._grass * (0.88 + 0.2 * hh);
                    if (hh > 0.88)
                    {
                        col = (col * 0.75) + (PieceMeshesLib._earth * 0.25);
                    }
                    var mid = (t[0] + t[1] + t[2]) / 3.0;
                    PieceMeshes._triOut(b, t[0], t[1], t[2], mid - Vector3.Create(0.0, 1.0, 0.0), col, SurfaceMark.Stone);
                }
            }
        }
        PieceMeshesLib._v3Tufts(b, 9L, 530L, (double u, double v) =>
        {
            double x = (-e) + 2L * e * (0.1 + 0.8 * u);
            double z = (-e) + 2L * e * (0.1 + 0.8 * v);
            return Vector3.Create(x, top(x, z), z);
        });
    }

    /// <summary>Mechones de pasto facetados sobre una tapa a la altura [y].</summary>
    public static void _v2Tufts(MeshBuilder b, double y, long n, long seed)
    {
        for (long k = 0; k < n; k++)
        {
            double x = (-PieceMeshesLib._half) + 0.04 + (PieceMeshesLib._c2 - 0.08) * PieceMeshesLib._v2Hash(seed + k, 1L);
            double z = (-PieceMeshesLib._half) + 0.04 + (PieceMeshesLib._c2 - 0.08) * PieceMeshesLib._v2Hash(seed + k, 2L);
            double h = 0.03 + 0.025 * PieceMeshesLib._v2Hash(seed + k, 3L);
            var a = Vector3.Create(x - 0.014, y, z);
            var c = Vector3.Create(x + 0.014, y, z + 0.006);
            var tip = Vector3.Create(x + 0.004, y + h, z + 0.002);
            var back = Vector3.Create(x, y - 0.01, z - 0.01);
            PieceMeshes._triOut(b, a, c, tip, back, PieceMeshesLib._grass * 1.1, SurfaceMark.Leaves);
        }
    }

    public static void _v2WoodHalf(MeshBuilder b)
    {
        const double h = 0.21;
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) + 0.02, -PieceMeshes.Skirt, (-PieceMeshesLib._half) + 0.02), Vector3.Create(PieceMeshesLib._half - 0.02, h - 0.03, PieceMeshesLib._half - 0.02), PieceMeshes._woodDark, SurfaceMark.Bark);
        foreach (var it88_ in DartList<(double, double)>.Of(new (double, double)[] { (-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0) }))
        {
            double x = it88_.Item1;
            double z = it88_.Item2;
            PieceMeshes._post(b, x * (PieceMeshesLib._half - 0.025), z * (PieceMeshesLib._half - 0.025), h, w: 0.022);
        }
        // Tapa de tablas a lo largo de x.
        const long n = 5;
        for (long k = 0; k < n; k++)
        {
            double z0 = (-PieceMeshesLib._half) + ((k * PieceMeshesLib._c2) / n) + 0.003;
            double z1 = z0 + (PieceMeshesLib._c2 / n) - 0.006;
            PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, h - 0.03, z0), Vector3.Create(PieceMeshesLib._half, h, z1), PieceMeshes._plankTint(90 + k), SurfaceMark.Bark, 530 + k, jitter: 0.08);
        }
    }

    // ── Aberturas ────────────────────────────────────────────────────────
    public static void _v2GlassWindow(MeshBuilder b, bool ashlar)
    {
        const double lo = 0.15;
        const double hi = 0.33;
        const double side = 0.085;
        if (ashlar)
        {
            PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, lo, -0.036, 0.036, seed: 5L);
            PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, -side, lo, hi, -0.036, 0.036, seed: 6L);
            PieceMeshesLib._v2AshlarRows(b, side, PieceMeshesLib._half, lo, hi, -0.036, 0.036, seed: 7L);
            PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, PieceMeshesLib._half, hi, PieceMeshesLib._h2, -0.036, 0.036, seed: 8L);
        }
        else
        {
            PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, 0.0, lo, seed: 1L);
            PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, -side, lo, hi, seed: 2L);
            PieceMeshesLib._v2BrickWall(b, side, PieceMeshesLib._half, lo, hi, seed: 3L);
            PieceMeshesLib._v2BrickWall(b, -PieceMeshesLib._half, PieceMeshesLib._half, hi, PieceMeshesLib._h2, seed: 4L);
        }
        // Alféizar, dintel, marco y vidrio con su cruz.
        Vector3 frame = ashlar ? PieceMeshes._woodDark : PieceMeshes._woodLight;
        PieceMeshes.Box(b, Vector3.Create((-side) - 0.015, lo - 0.014, -0.04), Vector3.Create(side + 0.015, lo, 0.05), ashlar ? PieceMeshesLib._ashlar : PieceMeshesLib._ashlar * 0.95, SurfaceMark.Stone);
        PieceMeshes.Box(b, Vector3.Create(-side, lo, -0.006), Vector3.Create(side, hi, 0.006), PieceMeshesLib._glass, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.007, lo, -0.01), Vector3.Create(0.007, hi, 0.01), frame, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-side, ((lo + hi) / 2L) - 0.007, -0.01), Vector3.Create(side, ((lo + hi) / 2L) + 0.007, 0.01), frame, SurfaceMark.Bark);
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            PieceMeshes.Box(b, Vector3.Create((s > 0L) ? side - 0.012 : -side, lo, -0.012), Vector3.Create((s > 0L) ? side : (-side) + 0.012, hi, 0.012), frame, SurfaceMark.Bark);
        }
    }

    /// <summary>
    /// Puntos de un octágono de radio [r] centrado en (0, [cy]) en el plano
    /// z = [z].
    /// </summary>
    public static DartList<Vector3> _v2Octagon(double r, double cy, double z)
    {
        return D.Build(new DartList<Vector3>(), l89_ =>
        {
            for (long k = 0; k < 8; k++)
            {
                l89_.Add(Vector3.Create(System.Math.Cos(((k * System.Math.PI) / 4L) + (System.Math.PI / 8L)) * r, cy + System.Math.Sin(((k * System.Math.PI) / 4L) + (System.Math.PI / 8L)) * r, z));
            }
        });
    }

    public static void _v2RoundOpening(MeshBuilder b, bool door)
    {
        // La puerta: 0,32 de modelo de hueco (0,56 u en el mundo, §3.1).
        double r = door ? PieceMeshesLib.V2RoundDoorRadius : 0.07;
        double cy = door ? PieceMeshesLib.V2RoundDoorCenter : 0.24;
        // Paños de adobe alrededor del hueco (cuadrado del lado del octágono).
        double hx = r * 0.95;
        PieceMeshesLib._v2AdobeWall(b, -PieceMeshesLib._half, -hx, 0.0, PieceMeshesLib._h2, seed: 1L);
        PieceMeshesLib._v2AdobeWall(b, hx, PieceMeshesLib._half, 0.0, PieceMeshesLib._h2, seed: 2L);
        PieceMeshesLib._v2AdobeWall(b, -hx, hx, cy + r * 0.92, PieceMeshesLib._h2, seed: 3L);
        if (!door)
        {
            PieceMeshesLib._v2AdobeWall(b, -hx, hx, 0.0, cy - r * 0.92, seed: 4L);
        }
        // Marco de madera: ocho tablitas en anillo.
        var outer = PieceMeshesLib._v2Octagon(r + 0.022, cy, 0.0);
        var inner = PieceMeshesLib._v2Octagon(r, cy, 0.0);
        var center = Vector3.Create(0.0, cy, 0.0);
        for (long k = 0; k < 8; k++)
        {
            if (door && ((k == 5) || (k == 6)))
            {
                continue;
            }
            // abajo, el umbral
            long j = D.Mod((k + 1), 8);
            var f = DartList<Vector3>.Of(new Vector3[] { outer[k], outer[j], inner[j], inner[k] });
            var front = D.Build(new DartList<Vector3>(), l90_ =>
            {
                foreach (var v in f)
                {
                    l90_.Add(v + Vector3.Create(0.0, 0.0, 0.048));
                }
            });
            var back = D.Build(new DartList<Vector3>(), l91_ =>
            {
                foreach (var v in f)
                {
                    l91_.Add(v - Vector3.Create(0.0, 0.0, 0.048));
                }
            });
            PieceMeshes._quadOut(b, front, center - Vector3.Create(0.0, 0.0, 1.0), PieceMeshes._woodDark, SurfaceMark.Bark);
            PieceMeshes._quadOut(b, back, center + Vector3.Create(0.0, 0.0, 1.0), PieceMeshes._woodDark, SurfaceMark.Bark);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[]
            {
                outer[k] + Vector3.Create(0.0, 0.0, 0.048),
                outer[j] + Vector3.Create(0.0, 0.0, 0.048),
                outer[j] - Vector3.Create(0.0, 0.0, 0.048),
                outer[k] - Vector3.Create(0.0, 0.0, 0.048),
            }), center, PieceMeshes._woodDark * 0.9, SurfaceMark.Bark);
        }
        if (door)
        {
            // Umbral de piedra.
            PieceMeshes.Box(b, Vector3.Create((-r) - 0.02, -0.01, -0.05), Vector3.Create(r + 0.02, 0.012, 0.06), PieceMeshesLib._ashlar * 0.9, SurfaceMark.Stone);
        }
        // La hoja de la puerta va aparte (`PieceMeshes.doorLeaf`, §7.3); la
        // ventana lleva su vidrio.
        if (door)
        {
            return;
        }
        PieceMeshes._appendTransformed(b, PieceMeshesLib._v2RoundDisk(r, door: false).Build(), Matrix4.TranslationValues(0.0, cy, 0.0));
    }

    /// <summary>
    /// La hoja de la puerta redonda: el disco verde con su pomo, centrado en
    /// el origen.
    /// </summary>
    public static MeshBuilder V2RoundDoorLeaf()
    {
        return PieceMeshesLib._v2RoundDisk(PieceMeshesLib.V2RoundDoorRadius, door: true);
    }

    public static MeshBuilder _v2RoundDisk(double r, bool door)
    {
        // Un disco verde (la puerta) o el vidrio.
        var disk = new MeshBuilder();
        var rim = PieceMeshesLib._v2Octagon(r - 0.004, 0.0, 0.0);
        Vector3 col = door ? PieceMeshesLib._hobbitGreen : PieceMeshesLib._glass;
        const double mark = 1.0;
        double t = door ? 0.012 : 0.004;
        for (long k = 0; k < 8; k++)
        {
            long j = D.Mod((k + 1), 8);
            foreach (double s in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                var a = rim[k] + Vector3.Create(0.0, 0.0, s * t);
                var c = rim[j] + Vector3.Create(0.0, 0.0, s * t);
                PieceMeshes._triOut(disk, a, c, Vector3.Create(0.0, 0.0, s * t), Vector3.Create(0.0, 0.0, -s), col, mark);
            }
            PieceMeshes._quadOut(disk, DartList<Vector3>.Of(new Vector3[]
            {
                rim[k] + Vector3.Create(0.0, 0.0, t),
                rim[j] + Vector3.Create(0.0, 0.0, t),
                rim[j] - Vector3.Create(0.0, 0.0, t),
                rim[k] - Vector3.Create(0.0, 0.0, t),
            }), new Vector3(default(Vector3.CtorZero)), col * 0.85, mark);
        }
        if (door)
        {
            // Pomo dorado al medio.
            PieceMeshes._gem(disk, Vector3.Create(0.0, 0.0, 0.02), 0.012, Vector3.Create(0.9, 0.72, 0.3));
        }
        return disk;
    }

    public static void _v2Arch(MeshBuilder b)
    {
        const double pier = 0.08;
        const double top = 0.27;
        PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, (-PieceMeshesLib._half) + pier, 0.0, top, -0.04, 0.04, seed: 9L);
        PieceMeshesLib._v2AshlarRows(b, PieceMeshesLib._half - pier, PieceMeshesLib._half, 0.0, top, -0.04, 0.04, seed: 10L);
        // Dovelas en medio círculo y la pared de encima.
        const double r0 = 0.12000000000000001;
        const double r1 = 0.195;
        const long n = 7;
        for (long k = 0; k < n; k++)
        {
            double a0 = (System.Math.PI * k) / n;
            double a1 = (System.Math.PI * (k + 1)) / n;
            var p = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(System.Math.Cos(a0) * r0, top + System.Math.Sin(a0) * r0 * 0.55, -0.042),
                Vector3.Create(System.Math.Cos(a1) * r0, top + System.Math.Sin(a1) * r0 * 0.55, -0.042),
                Vector3.Create(System.Math.Cos(a1) * r1, top + System.Math.Sin(a1) * r1 * 0.55, -0.042),
                Vector3.Create(System.Math.Cos(a0) * r1, top + System.Math.Sin(a0) * r1 * 0.55, -0.042),
            });
            var back = D.Build(new DartList<Vector3>(), l92_ =>
            {
                foreach (var v in p)
                {
                    l92_.Add(v + Vector3.Create(0.0, 0.0, 0.084));
                }
            });
            var c = ((p[0] + p[2]) * 0.5) + Vector3.Create(0.0, 0.0, 0.042);
            var col = PieceMeshesLib._ashlar * (0.92 + 0.1 * PieceMeshesLib._v2Hash(k, 63L));
            PieceMeshes._quadOut(b, p, c, col, SurfaceMark.Stone);
            PieceMeshes._quadOut(b, back, c, col, SurfaceMark.Stone);
            for (long i = 0; i < 4; i++)
            {
                long j = D.Mod((i + 1), 4);
                PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { p[i], p[j], back[j], back[i] }), c, col * 0.85, SurfaceMark.Stone);
            }
        }
        PieceMeshesLib._v2AshlarRows(b, -PieceMeshesLib._half, (-r1) * 0.75, top, PieceMeshesLib._h2, -0.04, 0.04, seed: 11L);
        PieceMeshesLib._v2AshlarRows(b, r1 * 0.75, PieceMeshesLib._half, top, PieceMeshesLib._h2, -0.04, 0.04, seed: 12L);
        PieceMeshes.Box(b, Vector3.Create((-r1) * 0.75, top + r1 * 0.55, -0.04), Vector3.Create(r1 * 0.75, PieceMeshesLib._h2, 0.04), PieceMeshesLib._ashlar * 0.95, SurfaceMark.Stone);
    }

    /// <summary>Alto del faldón (como el de v1) en z.</summary>
    public static double _v2RoofY(double z)
    {
        const double over = 0.07;
        const double rise = 0.24;
        const double z0 = -0.27;
        return PieceMeshesLib._h2 - 0.02 + ((rise * (z - z0)) / (PieceMeshesLib._half - z0));
    }

    public static void _v2TileRoof(MeshBuilder b)
    {
        const double over = 0.07;
        const long rows = 5;
        const double z0 = -0.27;
        const double z1 = 0.2;
        PieceMeshesLib._v3Lining(b, PieceMeshesLib._v2RoofY, z0, z1, PieceMeshesLib._tile * 0.6);
        for (long l = 0; l < rows; l++)
        {
            double za = z0 + (((z1 - z0) * l) / rows) - 0.015;
            double zb = z0 + (((z1 - z0) * (l + 1)) / rows);
            // Canales: tejas de a pares en cada hilera, con su lomo.
            const long n = 4;
            for (long i = 0; i < n; i++)
            {
                double xa = (-PieceMeshesLib._half) - 0.02 + (((PieceMeshesLib._c2 + 0.04) * i) / n);
                double xb = xa + ((PieceMeshesLib._c2 + 0.04) / n) - 0.004;
                var col = PieceMeshesLib._tile * (0.88 + 0.16 * PieceMeshesLib._v2Hash(l * n + i, 65L));
                double lift = ((0.014 * (rows - l)) / rows) + 0.008;
                PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
                {
                    Vector3.Create(xa, PieceMeshesLib._v2RoofY(za) + lift, za),
                    Vector3.Create(xb, PieceMeshesLib._v2RoofY(za) + lift, za),
                    Vector3.Create(xb, PieceMeshesLib._v2RoofY(zb), zb),
                    Vector3.Create(xa, PieceMeshesLib._v2RoofY(zb), zb),
                }), 0.018, col);
            }
        }
        // Cumbrera de tejas.
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.02, PieceMeshesLib._v2RoofY(z1) - 0.01, z1 - 0.03), Vector3.Create(PieceMeshesLib._half + 0.02, PieceMeshesLib._v2RoofY(z1) + 0.03, z1 + 0.004), PieceMeshesLib._tile * 0.8, SurfaceMark.Stone);
    }

    public static void _v2BoardRoof(MeshBuilder b)
    {
        const double over = 0.07;
        const long n = 6;
        const double z0 = -0.27;
        const double z1 = 0.2;
        PieceMeshesLib._v3Lining(b, PieceMeshesLib._v2RoofY, z0, z1, PieceMeshes._woodDark);
        for (long k = 0; k < n; k++)
        {
            double xa = (-PieceMeshesLib._half) - 0.02 + (((PieceMeshesLib._c2 + 0.04) * k) / n);
            double xb = xa + ((PieceMeshesLib._c2 + 0.04) / n) - 0.005;
            double lift = D.IsEven(k) ? 0.006 : 0.0;
            PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(xa, PieceMeshesLib._v2RoofY(z0) + lift, z0),
                Vector3.Create(xb, PieceMeshesLib._v2RoofY(z0) + lift, z0),
                Vector3.Create(xb, PieceMeshesLib._v2RoofY(z1) + lift, z1),
                Vector3.Create(xa, PieceMeshesLib._v2RoofY(z1) + lift, z1),
            }), 0.022, PieceMeshes._plankTint(110 + k));
        }
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.02, PieceMeshesLib._v2RoofY(z1) - 0.01, z1 - 0.025), Vector3.Create(PieceMeshesLib._half + 0.02, PieceMeshesLib._v2RoofY(z1) + 0.035, z1 + 0.005), PieceMeshes._woodDark, SurfaceMark.Bark);
    }

    /// <summary>
    /// La loma de pasto (corrida 15): un montículo de tierra con pasto, no
    /// una bóveda lisa. Tapa facetada con relieve (cero en las uniones con la
    /// loma vecina y con el techo de pasto de adentro), el alero caído e
    /// irregular con la tierra asomando, tablas por debajo y mechones grandes.
    /// Sube de −z (el alero, afuera) a +z (adentro, a 0,28 sobre la pared);
    /// la esquina ([corner]) baja también hacia −x.
    /// </summary>
    public static void _v3Mound(MeshBuilder b, bool corner)
    {
        const double over = 0.06;
        const long n = 7;
        const double low = 0.39;
        const double high = 0.7;
        const double x0 = -0.26;
        const double z0 = -0.26;
        const double x1 = 0.2;
        const double z1 = 0.2;
        double xa = corner ? x0 : (-PieceMeshesLib._half) - 0.005;
        const double xb = 0.20500000000000002;
        double tOf(double x, double z)
        {
            double tz = D.Clamp((double)((z - z0) / (z1 - z0)), 0.0, 1.0);
            if (!corner)
            {
                return tz;
            }
            return System.Math.Min(tz, D.Clamp((double)((x - x0) / (x1 - x0)), 0.0, 1.0));
        }
        double top(double x, double z)
        {
            double t = tOf(x, z);
            double seam = corner ? D.Clamp((double)System.Math.Min(1.0, (x1 - x) / 0.12), 0.0, 1.0) * D.Clamp((double)System.Math.Min(1.0, (z1 - z) / 0.12), 0.0, 1.0) : System.Math.Sin(System.Math.PI * D.Clamp((double)((x - xa) / (xb - xa)), 0.0, 1.0));
            double lump = System.Math.Sin(23L * x + 1.3) * System.Math.Cos(19L * z + 0.7) + 0.5 * System.Math.Sin(41L * x - 37L * z + 2.1);
            return low + (high - low) * System.Math.Sin((t * System.Math.PI) / 2L) + 0.03 * lump * System.Math.Sin(System.Math.PI * t) * seam;
        }
        // La grilla de la tapa; en el borde de afuera, caída y corrida.
        var pts = DartList<DartList<Vector3>>.Generate(n + 1, (long i) => DartList<Vector3>.Filled(n + 1, new Vector3(default(Vector3.CtorZero))));
        for (long i = 0; i <= n; i++)
        {
            for (long k = 0; k <= n; k++)
            {
                double x = xa + (((xb - xa) * i) / n);
                double z = z0 + (((z1 - z0) * k) / n);
                double y = top(x, z);
                bool rim = (k == 0) || (corner && (i == 0));
                if (rim)
                {
                    // Las puntas que tocan a la vecina caen lo mismo de los dos lados.
                    bool seamPt = ((!corner) && ((i == 0) || (i == n))) || (i == n) || (k == n);
                    double h = seamPt ? 0.5 : PieceMeshesLib._v2Hash(i * 13 + k, 541L);
                    y -= 0.012 + 0.024 * h;
                    double push = seamPt ? 0.0 : 0.022 * PieceMeshesLib._v2Hash(i * 7 + k, 543L);
                    if (k == 0)
                    {
                        z -= push;
                    }
                    if (corner && (i == 0))
                    {
                        x -= push;
                    }
                }
                pts[i][k] = Vector3.Create(x, y, z);
            }
        }
        // Tapa: cada triángulo con su tono, facetado como el terreno.
        long tri = 0;
        void face(Vector3 a, Vector3 c, Vector3 d)
        {
            double hh = PieceMeshesLib._v2Hash(tri++, 547L);
            var col = PieceMeshesLib._grass * (0.88 + 0.2 * hh);
            if (hh > 0.88)
            {
                col = (col * 0.75) + (PieceMeshesLib._earth * 0.25);
            }
            var mid2 = (a + c + d) / 3.0;
            PieceMeshes._triOut(b, a, c, d, mid2 - Vector3.Create(0.0, 1.0, 0.0), col, SurfaceMark.Stone);
        }
        for (long i = 0; i < n; i++)
        {
            for (long k = 0; k < n; k++)
            {
                face(pts[i][k], pts[i + 1][k], pts[i + 1][k + 1]);
                face(pts[i][k], pts[i + 1][k + 1], pts[i][k + 1]);
            }
        }
        // Abajo, tablas (se ven desde adentro).
        for (long i = 0; i < n; i++)
        {
            for (long k = 0; k < n; k++)
            {
                Vector3 d(Vector3 p)
                {
                    return p - Vector3.Create(0.0, 0.075, 0.0);
                }
                var a = d(pts[i][k]);
                var c = d(pts[i + 1][k]);
                var e = d(pts[i + 1][k + 1]);
                var f = d(pts[i][k + 1]);
                var col = PieceMeshes._plankTint(560 + k);
                PieceMeshes._triOut(b, a, c, e, ((a + e) / 2.0) + Vector3.Create(0.0, 1.0, 0.0), col, SurfaceMark.Bark);
                PieceMeshes._triOut(b, a, e, f, ((a + e) / 2.0) + Vector3.Create(0.0, 1.0, 0.0), col, SurfaceMark.Bark);
            }
        }
        // La tierra que asoma bajo el pasto en el alero, de alto irregular.
        var mid = Vector3.Create(corner ? 0.1 : 0.0, high, 0.1);
        void skirt(Vector3 a, Vector3 c, long k)
        {
            double da = 0.07 + 0.04 * PieceMeshesLib._v2Hash(k, 549L);
            double dc = 0.07 + 0.04 * PieceMeshesLib._v2Hash(k + 1, 549L);
            var a2 = a - Vector3.Create(0.0, da, 0.0);
            var c2 = c - Vector3.Create(0.0, dc, 0.0);
            var col = PieceMeshesLib._earth * (0.9 + 0.15 * PieceMeshesLib._v2Hash(k, 551L));
            PieceMeshes._triOut(b, a, c, c2, mid, col, SurfaceMark.Stone);
            PieceMeshes._triOut(b, a, c2, a2, mid, col, SurfaceMark.Stone);
        }
        for (long i = 0; i < n; i++)
        {
            skirt(pts[i][0], pts[i + 1][0], i);
        }
        if (corner)
        {
            for (long k = 0; k < n; k++)
            {
                skirt(pts[0][k], pts[0][k + 1], 40 + k);
            }
        }
        PieceMeshesLib._v3Tufts(b, 12L, 570L, (double u, double v) =>
        {
            double x = xa + (xb - xa) * (0.08 + 0.84 * u);
            double z = z0 + (z1 - z0) * (0.12 + 0.8 * v);
            return Vector3.Create(x, top(x, z), z);
        });
    }

    /// <summary>
    /// Mechones de pasto grandes, de tres hojas, donde dice [at] (u, v en
    /// 0..1).
    /// </summary>
    public static void _v3Tufts(MeshBuilder b, long n, long seed, System.Func<double, double, Vector3> at)
    {
        var tuft = (PieceMeshesLib._grass * 1.15) + Vector3.Create(0.03, 0.02, 0.0);
        for (long k = 0; k < n; k++)
        {
            var p = at(PieceMeshesLib._v2Hash(seed + k, 1L), PieceMeshesLib._v2Hash(seed + k, 2L));
            double h = 0.05 + 0.04 * PieceMeshesLib._v2Hash(seed + k, 3L);
            for (long j = 0; j < 3; j++)
            {
                double a = ((j + PieceMeshesLib._v2Hash(seed + k, 4L)) * System.Math.PI * 2L) / 3L;
                double dx = System.Math.Cos(a);
                double dz = System.Math.Sin(a);
                var base0 = p + Vector3.Create((-dz) * 0.012, -0.01, dx * 0.012);
                var base1 = p + Vector3.Create(dz * 0.012, -0.01, (-dx) * 0.012);
                var tip = p + Vector3.Create(dx * h * 0.45, h, dz * h * 0.45);
                PieceMeshes._triOut(b, base0, base1, tip, p - Vector3.Create(dx, 0.0, dz), tuft * (0.92 + ((0.12 * j) / 2L)), SurfaceMark.Leaves);
            }
        }
    }

    /// <summary>
    /// Escalera de madera: cuatro peldaños que suben de −z a +z un nivel
    /// entero (como `WalkSurfaces`), con los costados cerrados escalonados
    /// (de cada peldaño hasta el suelo de la pieza) y contrahuellas. Antes los
    /// costados eran dos largueros finos en diagonal, y de lado se veía uno
    /// suelto cruzando en el aire (corrida 12 de `--prueba-obra`).
    /// </summary>
    public static void _v2WoodStairs(MeshBuilder b)
    {
        const long steps = 4;
        const double run = 0.1;
        const double rise = 0.105;
        for (long k = 0; k < steps; k++)
        {
            double z0 = (-PieceMeshesLib._half) + k * run;
            double y = (k + 1) * rise;
            foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                double x = s * (PieceMeshesLib._half - 0.022);
                PieceMeshes.Box(b, Vector3.Create(x - 0.014, -0.02, z0), Vector3.Create(x + 0.014, y - 0.012, z0 + run + ((k == (steps - 1)) ? (double)(0L) : (double)(0.002))), PieceMeshes._woodDark * (0.92 + 0.06 * (k & 1)), SurfaceMark.Bark);
            }
            // La contrahuella, un poco metida.
            PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) + 0.036, y - rise - 0.01, z0 + 0.004), Vector3.Create(PieceMeshesLib._half - 0.036, y - 0.03, z0 + 0.016), PieceMeshes._woodDark * 1.08, SurfaceMark.Bark);
            PieceMeshes._rough(b, Vector3.Create((-PieceMeshesLib._half) + 0.006, y - 0.03, z0 - 0.012), Vector3.Create(PieceMeshesLib._half - 0.006, y, z0 + run), PieceMeshes._plankTint(120 + k), SurfaceMark.Bark, 560 + k, jitter: 0.08);
        }
    }

    /// <summary>
    /// Escalinata de piedra: cuatro escalones macizos de la piedra del
    /// cimiento (gris tibio con su tono cada uno, no yeso; corrida 13), algo
    /// más angostos que la celda, sobre un mortero oscuro.
    /// </summary>
    public static void _v2StoneStairs(MeshBuilder b)
    {
        const long steps = 4;
        const double run = 0.1;
        const double rise = 0.105;
        const double side = 0.165;
        for (long k = 0; k < steps; k++)
        {
            double z0 = (-PieceMeshesLib._half) + k * run;
            double bottom = (k == 0) ? -PieceMeshes.Skirt : 0.0;
            PieceMeshes.Box(b, Vector3.Create((-side) + 0.004, bottom, z0 + 0.004), Vector3.Create(side - 0.004, (k + 1) * rise - 0.004, PieceMeshesLib._half), PieceMeshesLib._footStone * 0.55, SurfaceMark.Stone);
            PieceMeshes._rough(b, Vector3.Create(-side, k * rise + 0.003, z0), Vector3.Create(side, (k + 1) * rise, z0 + run + 0.002), PieceMeshesLib._footStone * (0.82 + 0.18 * PieceMeshesLib._v2Hash(k, 73L)), SurfaceMark.Stone, 570 + k, jitter: 0.04, keepBottom: true);
        }
    }

    /// <summary>Escalera de mano: va delante del borde (+z), apoyada en la pared.</summary>
    public static void _v2Ladder(MeshBuilder b)
    {
        const double z = 0.05;
        const double w = 0.09;
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            PieceMeshes._rough(b, Vector3.Create(s * w - 0.012, 0.0, z - 0.012), Vector3.Create(s * w + 0.012, PieceMeshesLib._h2 + 0.04, z + 0.012), PieceMeshes._woodDark, SurfaceMark.Bark, 580 + D.ToInt(s), jitter: 0.12);
        }
        const long rungs = 6;
        for (long k = 0; k < rungs; k++)
        {
            double y = 0.05 + ((k * (PieceMeshesLib._h2 - 0.04)) / rungs);
            PieceMeshes.Box(b, Vector3.Create(-w, y - 0.008, z - 0.008), Vector3.Create(w, y + 0.008, z + 0.008), PieceMeshes._woodLight, SurfaceMark.Bark);
        }
    }

    // ── Vallas ───────────────────────────────────────────────────────────
    public static void _v2PicketFence(MeshBuilder b)
    {
        PieceMeshes._post(b, (-PieceMeshesLib._half) + 0.015, 0.0, 0.24, w: 0.018);
        PieceMeshes._post(b, PieceMeshesLib._half - 0.015, 0.0, 0.24, w: 0.018);
        foreach (double y in DartList<double>.Of(new double[] { 0.07, 0.17 }))
        {
            PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, y - 0.01, -0.016), Vector3.Create(PieceMeshesLib._half, y + 0.01, -0.004), PieceMeshes._woodDark, SurfaceMark.Bark);
        }
        const long n = 7;
        for (long k = 0; k < n; k++)
        {
            double x = (-PieceMeshesLib._half) + 0.04 + ((k * (PieceMeshesLib._c2 - 0.08)) / (n - 1));
            double top = 0.22 + 0.015 * (D.IsEven(k) ? 1L : 0L);
            PieceMeshes._rough(b, Vector3.Create(x - 0.02, 0.0, -0.004), Vector3.Create(x + 0.02, top, 0.008), PieceMeshes._plankTint(130 + k), SurfaceMark.Bark, 590 + k, jitter: 0.1);
        }
    }

    public static void _v2Railing(MeshBuilder b)
    {
        PieceMeshes._post(b, (-PieceMeshesLib._half) + 0.015, 0.0, 0.2, w: 0.016);
        PieceMeshes._post(b, PieceMeshesLib._half - 0.015, 0.0, 0.2, w: 0.016);
        PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, 0.18, -0.014), Vector3.Create(PieceMeshesLib._half, 0.205, 0.014), PieceMeshes._woodLight, SurfaceMark.Bark, 600L, jitter: 0.1);
        for (long k = 1; k < 6; k++)
        {
            double x = (-PieceMeshesLib._half) + ((k * PieceMeshesLib._c2) / 6L);
            PieceMeshes.Box(b, Vector3.Create(x - 0.006, 0.0, -0.006), Vector3.Create(x + 0.006, 0.18, 0.006), PieceMeshes._wood, SurfaceMark.Bark);
        }
    }

    public static void _v2LowWall(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshes.Skirt, -0.045), Vector3.Create(PieceMeshesLib._half, 0.16, 0.045), PieceMeshes._stone * 0.55, SurfaceMark.Stone);
        for (long k = 0; k < 2; k++)
        {
            long n = 3 + k;
            for (long i = 0; i < n; i++)
            {
                double xa = (-PieceMeshesLib._half) + ((PieceMeshesLib._c2 * i) / n);
                double xb = (-PieceMeshesLib._half) + ((PieceMeshesLib._c2 * (i + 1)) / n);
                PieceMeshes._rough(b, Vector3.Create(xa + 0.004, k * 0.09, -0.05), Vector3.Create(xb - 0.004, k * 0.09 + 0.09, 0.05), PieceMeshes._stone * (0.84 + 0.18 * PieceMeshesLib._v2Hash(k * 7 + i, 75L)), SurfaceMark.Stone, 610 + k * 7 + i, jitter: 0.2);
            }
        }
    }

    public static void _v2Column(MeshBuilder b)
    {
        // Plinto, dos toros, fuste de tambores con éntasis, collarino y ábaco.
        double top = PieceMeshesLib._h2;
        var c = PieceMeshesLib._ashlar;
        PieceMeshes.Box(b, Vector3.Create(-0.066, -PieceMeshes.Skirt, -0.066), Vector3.Create(0.066, 0.022, 0.066), c * 0.86, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.062, 0.06, 0.022, 0.036, 12L, c * 0.96, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.052, 0.047, 0.036, 0.052, 12L, c * 0.9, SurfaceMark.Stone);
        double lo = 0.052, hi = top - 0.075;
        for (var i = 0; i < 4; i++)
        {
            double t0 = i / 4.0, t1 = (i + 1) / 4.0;
            double R(double t) => 0.044 - 0.009 * t * t;
            double y0 = lo + (hi - lo) * t0, y1 = lo + (hi - lo) * t1;
            PieceMeshes._cylinder(b, R(t0), R(t1), y0, y1 - 0.004, 12L, c * (i % 2 == 0 ? 1.0 : 0.95), SurfaceMark.Stone);
            PieceMeshes._cylinder(b, R(t1) - 0.003, R(t1) - 0.003, y1 - 0.004, y1, 12L, c * 0.7, SurfaceMark.Stone);
        }
        PieceMeshes._cylinder(b, 0.042, 0.042, hi, hi + 0.012, 12L, c * 0.88, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.036, 0.056, hi + 0.012, top - 0.026, 12L, c, SurfaceMark.Stone);
        PieceMeshes.Box(b, Vector3.Create(-0.06, top - 0.026, -0.06), Vector3.Create(0.06, top, 0.06), c * 0.95, SurfaceMark.Stone);
    }

    /// <summary>
    /// Pilar de piedra: piedras apiladas con un capitel tallado; baja hasta
    /// 2 niveles bajo su pie (lo que queda bajo el terreno no se ve).
    /// El pilar de piedra con [depth] (unidades de modelo) bajo su pie hasta
    /// el terreno: una sola pieza (`construccion_v3.md` §2.1). Basa ancha
    /// hundida en el suelo, fuste de sillar continuo (sin rendijas: no es una
    /// pila de bloques) y capitel bajo el piso.
    /// </summary>
    public static MeshArraysOfMeshArrays V3PillarModel(double depth)
    {
        var b = new MeshBuilder();
        PieceMeshesLib._v3Pillar(b, depth);
        return b.Build();
    }

    public static void _v3Pillar(MeshBuilder b, double depth = 0.84)
    {
        const double w = 0.058;
        // La basa: piedra tosca medio hundida (0,04) en el terreno.
        // Un tramo que no toca el suelo (sobre otro o colgado) no la lleva.
        bool stands = depth > 0L;
        double foot = stands ? -depth : -0.04;
        if (stands)
        {
            PieceMeshes._rough(b, Vector3.Create((-w) - 0.03, foot - 0.04, (-w) - 0.03), Vector3.Create(w + 0.03, foot + 0.04, w + 0.03), PieceMeshesLib._footStone * 0.8, SurfaceMark.Stone, 901L, jitter: 0.08);
        }
        // El fuste: sillares de la piedra del cimiento (gris tibio, no yeso;
        // corrida 13), cada uno con su tono, sobre el mortero oscuro.
        PieceMeshes.Box(b, Vector3.Create((-w) + 0.004, foot + 0.04, (-w) + 0.004), Vector3.Create(w - 0.004, PieceMeshesLib._h2 - 0.02, w - 0.004), PieceMeshesLib._footStone * 0.55, SurfaceMark.Stone);
        const double course = 0.07;
        double top = PieceMeshesLib._h2 - 0.02;
        for (long k = 0; top > foot + 0.04; k++)
        {
            double lo = System.Math.Max(top - course, foot + 0.04);
            PieceMeshes.Box(b, Vector3.Create(-w, lo + 0.003, -w), Vector3.Create(w, top - 0.003, w), PieceMeshesLib._footStone * (0.8 + 0.22 * PieceMeshesLib._v2Hash(k, 905L)), SurfaceMark.Stone);
            top = lo;
        }
        // Una losa simple a ras del piso (sin capitel de columna).
        PieceMeshes.Box(b, Vector3.Create((-w) - 0.016, PieceMeshesLib._h2 - 0.02, (-w) - 0.016), Vector3.Create(w + 0.016, PieceMeshesLib._h2, w + 0.016), PieceMeshesLib._footStone * 0.9, SurfaceMark.Stone);
    }

    /// <summary>
    /// Pilote de tronco (etapa 5a) que baja [depth] bajo su pie, en
    /// unidades de modelo.
    /// </summary>
    public static MeshArraysOfMeshArrays V3LogPileModel(double depth)
    {
        var b = new MeshBuilder();
        PieceMeshesLib._v3LogPile(b, depth);
        return b.Build();
    }

    /// <summary>
    /// Un tronco redondo parado sobre una piedra tosca medio hundida, del
    /// terreno al piso: el pilar de una casa de madera en la loma.
    /// </summary>
    public static void _v3LogPile(MeshBuilder b, double depth = 0.84)
    {
        // Un tramo sobre otro o colgado: el tronco solo, de tope a tope.
        bool stands = depth > 0L;
        double foot = stands ? -depth : -0.05;
        if (stands)
        {
            PieceMeshes._rough(b, Vector3.Create(-0.1, foot - 0.04, -0.1), Vector3.Create(0.1, foot + 0.05, 0.1), PieceMeshesLib._footStone * 0.78, SurfaceMark.Stone, 931L, jitter: 0.14);
        }
        // El tronco: el de la pared, parado (de y a lo largo de su eje).
        // Grueso y de 10 caras: con 0,048 y 8 se leía como un listón cuadrado
        // (corrida 14).
        const long sides = 10;
        const double r = 0.066;
        var col = PieceMeshesLib._v3LogColor(5L);
        for (long k = 0; k < sides; k++)
        {
            double a0 = ((k + 0.5) * 2L * System.Math.PI) / sides;
            double a1 = ((k + 1.5) * 2L * System.Math.PI) / sides;
            Vector3 at(double y, double a)
            {
                return Vector3.Create(System.Math.Cos(a) * r, y, System.Math.Sin(a) * r);
            }
            double shade = 0.84 + 0.16 * (0.5 + 0.5 * System.Math.Cos(((a0 + a1) / 2L) - 0.8));
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[]
            {
                at(foot + 0.05, a0),
                at(PieceMeshesLib._h2, a0),
                at(PieceMeshesLib._h2, a1),
                at(foot + 0.05, a1),
            }), Vector3.Create(0.0, (foot + PieceMeshesLib._h2) / 2L, 0.0), col * shade, SurfaceMark.Bark);
        }
        // La cabeza del tronco bajo el piso: un corte claro.
        var cut = PieceMeshes._woodLight;
        for (long k = 0; k < sides; k++)
        {
            double a0 = ((k + 0.5) * 2L * System.Math.PI) / sides;
            double a1 = ((k + 1.5) * 2L * System.Math.PI) / sides;
            PieceMeshes._triOut(b, Vector3.Create(0.0, PieceMeshesLib._h2, 0.0), Vector3.Create(System.Math.Cos(a0) * r, PieceMeshesLib._h2, System.Math.Sin(a0) * r), Vector3.Create(System.Math.Cos(a1) * r, PieceMeshesLib._h2, System.Math.Sin(a1) * r), Vector3.Create(0.0, PieceMeshesLib._h2 - r, 0.0), cut, SurfaceMark.Plain);
            // Y el corte de abajo, que se ve cuando cuelga.
            if (!stands)
            {
                PieceMeshes._triOut(b, Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(System.Math.Cos(a0) * r, 0.0, System.Math.Sin(a0) * r), Vector3.Create(System.Math.Cos(a1) * r, 0.0, System.Math.Sin(a1) * r), Vector3.Create(0.0, r, 0.0), cut * 0.8, SurfaceMark.Plain);
            }
        }
    }

    /// <summary>Cimiento de celda (§2.1 v3): [depth] bajo su pie, en unidades de modelo.</summary>
    public static MeshArraysOfMeshArrays V3FootingModel(double depth)
    {
        var b = new MeshBuilder();
        PieceMeshesLib._v3Footing(b, depth);
        return b.Build();
    }

    /// <summary>
    /// Plataforma de cimiento de una celda: basa de piedra tosca medio
    /// hundida, hiladas de sillar de todo el ancho (con las vecinas se leen
    /// como una plataforma continua, no como cubos) y una cornisa que asoma
    /// bajo el piso. Las hiladas se cuentan desde arriba y su tono depende
    /// solo de la hilada: celdas vecinas a distinta profundidad coinciden.
    /// </summary>
    public static void _v3Footing(MeshBuilder b, double depth = 0.84)
    {
        const double h = 0.2;
        double foot = -depth;
        // La basa, más ancha y medio hundida.
        PieceMeshes._rough(b, Vector3.Create((-h) - 0.02, foot - 0.05, (-h) - 0.02), Vector3.Create(h + 0.02, foot + 0.03, h + 0.02), PieceMeshes._stone * 0.8, SurfaceMark.Stone, 911L, jitter: 0.05);
        // El mortero, apenas metido: se ve en las juntas entre sillares.
        PieceMeshes.Box(b, Vector3.Create((-h) + 0.006, foot + 0.03, (-h) + 0.006), Vector3.Create(h - 0.006, PieceMeshesLib._h2 - 0.028, h - 0.006), PieceMeshesLib._footStone * 0.55, SurfaceMark.Stone);
        // Las hiladas, de la cornisa hacia abajo, de sillares de piedra gris
        // tibia (no de yeso: el tono de antes se leía blanco y liso contra el
        // pasto, corrida 12), traba corrida (la junta cae al medio del de
        // abajo) y cada sillar con su tono.
        const double course = 0.07;
        const double lip = 0.028;
        double top = PieceMeshesLib._h2 - lip;
        for (long k = 0; top > foot + 0.03; k++)
        {
            double lo = System.Math.Max(top - course, foot + 0.03);
            // Dos sillares por hilada; la junta se corre medio sillar cada vez.
            double cut = D.IsEven(k) ? 0.0 : (h / 2L) * (((D.Mod(k, 4)) == 1) ? 1L : -1L);
            var xs = DartList<double>.Of(new double[] { -h, cut - 0.0025, cut + 0.0025, h });
            for (long m = 0; m < 2; m++)
            {
                double shade = 0.8 + 0.22 * PieceMeshesLib._v2Hash(k * 3 + m, 917L);
                PieceMeshes.Box(b, Vector3.Create(xs[2 * m], lo + 0.003, -h), Vector3.Create(xs[2 * m + 1], top - 0.003, h), PieceMeshesLib._footStone * shade, SurfaceMark.Stone);
            }
            top = lo;
        }
        // La cornisa bajo el piso: asoma un poco de todo el borde.
        PieceMeshes.Box(b, Vector3.Create((-h) - 0.012, PieceMeshesLib._h2 - lip, (-h) - 0.012), Vector3.Create(h + 0.012, PieceMeshesLib._h2, h + 0.012), PieceMeshesLib._footStone * 0.9, SurfaceMark.Stone);
    }

    /// <summary>
    /// Zócalo de piedra: un muro de piedras irregulares con mortero, del
    /// largo de un borde, que baja 2 niveles bajo su pie.
    /// </summary>
    public static void _v3Plinth(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshesLib.V3Sink, -0.04), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2 - 0.01, 0.04), PieceMeshesLib._mortar * 0.62, SurfaceMark.Stone);
        const long rows = 7;
        const double dy = 0.18;
        for (long k = 0; k < rows; k++)
        {
            long n = 3 + (k & 1);
            double off = D.IsEven(k) ? 0.0 : (PieceMeshesLib._c2 / n) / 2L;
            for (long i = 0; i < n; i++)
            {
                double xa = System.Math.Max(-PieceMeshesLib._half, (-PieceMeshesLib._half) + ((PieceMeshesLib._c2 * i) / n) - off);
                double xb = System.Math.Min(PieceMeshesLib._half, (-PieceMeshesLib._half) + ((PieceMeshesLib._c2 * (i + 1)) / n) - off);
                if (xb - xa < 0.03)
                {
                    continue;
                }
                PieceMeshes._rough(b, Vector3.Create(xa + 0.003, (-PieceMeshesLib.V3Sink) + k * dy + 0.003, -0.05), Vector3.Create(xb - 0.003, (-PieceMeshesLib.V3Sink) + (k + 1) * dy - 0.003, 0.05), PieceMeshes._stone * (0.82 + 0.18 * PieceMeshesLib._v2Hash(k * 5 + i, 93L)), SurfaceMark.Stone, 920 + k * 5 + i, jitter: 0.16);
            }
        }
    }

    /// <summary>
    /// Viga de madera: un tablón labrado del largo del borde, colgado bajo su
    /// pie, con cuatro caras biseladas por el ruido de `_rough`.
    /// </summary>
    public static void _v3Beam(MeshBuilder b)
    {
        const double t = 0.032;
        const double d = 0.05;
        PieceMeshes._rough(b, Vector3.Create((-PieceMeshesLib._half) - 0.012, -d, -t), Vector3.Create(PieceMeshesLib._half + 0.012, 0.0, t), PieceMeshes._woodDark * 1.08, SurfaceMark.Bark, 960L, jitter: 0.06);
        // Clavijas en las puntas.
        foreach (double x in DartList<double>.Of(new double[] { (-PieceMeshesLib._half) + 0.03, PieceMeshesLib._half - 0.03 }))
        {
            PieceMeshes.Box(b, Vector3.Create(x - 0.008, (-d) * 0.62, (-t) - 0.006), Vector3.Create(x + 0.008, (-d) * 0.38, t + 0.006), PieceMeshes._woodDark * 0.7, SurfaceMark.Bark);
        }
    }

    /// <summary>
    /// Un muro de piedras irregulares de largo [len] y alto [top], centrado
    /// en x, con su zócalo bajo tierra como las paredes.
    /// </summary>
    public static void _v3StoneRun(MeshBuilder b, double len, double top)
    {
        double h = len / 2L;
        PieceMeshes.Box(b, Vector3.Create(-h, -PieceMeshes.Skirt, -0.04), Vector3.Create(h, top - 0.01, 0.04), PieceMeshesLib._mortar * 0.62, SurfaceMark.Stone);
        const long rows = 4;
        for (long k = 0; k < rows; k++)
        {
            long n = 4 + (k & 1);
            double off = D.IsEven(k) ? 0.0 : (len / n) / 2L;
            for (long i = 0; i < n; i++)
            {
                double xa = System.Math.Max(-h, (-h) + ((len * i) / n) - off);
                double xb = System.Math.Min(h, (-h) + ((len * (i + 1)) / n) - off);
                if (xb - xa < 0.03)
                {
                    continue;
                }
                PieceMeshes._rough(b, Vector3.Create(xa + 0.003, ((top * k) / rows) + 0.003, -0.05), Vector3.Create(xb - 0.003, ((top * (k + 1)) / rows) - 0.003, 0.05), PieceMeshes._stone * (0.82 + 0.18 * PieceMeshesLib._v2Hash(k * 7 + i, 97L)), SurfaceMark.Stone, 980 + k * 7 + i, jitter: 0.16);
            }
        }
    }

    /// <summary>El alto de un faldón que sube [rise] de −z (alero) a +z (caballete).</summary>
    public static System.Func<double, double> _v3Slope(double rise)
    {
        const double z0 = -0.27;
        return (double z) => PieceMeshesLib._h2 - 0.02 + ((rise * (z - z0)) / (PieceMeshesLib._half - z0));
    }

    /// <summary>
    /// El forro de un techo, de borde a borde bajo sus tejas o tablas: por
    /// las juntas entraban rayas de cielo.
    /// </summary>
    public static void _v3Lining(MeshBuilder b, System.Func<double, double> y, double z0, double z1, Vector3 color)
    {
        PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-PieceMeshesLib._half, y(z0) - 0.01, z0),
            Vector3.Create(PieceMeshesLib._half, y(z0) - 0.01, z0),
            Vector3.Create(PieceMeshesLib._half, y(z1) - 0.01, z1),
            Vector3.Create(-PieceMeshesLib._half, y(z1) - 0.01, z1),
        }), 0.006, color);
    }

    /// <summary>Hileras de tejas con canales sobre la superficie [y] (de −z a +z).</summary>
    public static void _v3Tiles(MeshBuilder b, System.Func<double, double> y, double z0 = -0.27, double z1 = 0.2, long seed = 0)
    {
        const long rows = 5;
        const long n = 4;
        PieceMeshesLib._v3Lining(b, y, z0, z1, PieceMeshesLib._tile * 0.6);
        for (long l = 0; l < rows; l++)
        {
            double za = z0 + (((z1 - z0) * l) / rows) - 0.015;
            double zb = z0 + (((z1 - z0) * (l + 1)) / rows);
            for (long i = 0; i < n; i++)
            {
                double xa = (-PieceMeshesLib._half) - 0.02 + (((PieceMeshesLib._c2 + 0.04) * i) / n);
                double xb = xa + ((PieceMeshesLib._c2 + 0.04) / n) - 0.004;
                var col = PieceMeshesLib._tile * (0.88 + 0.16 * PieceMeshesLib._v2Hash(seed + l * n + i, 65L));
                double lift = ((0.014 * (rows - l)) / rows) + 0.008;
                PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
                {
                    Vector3.Create(xa, y(za) + lift, za),
                    Vector3.Create(xb, y(za) + lift, za),
                    Vector3.Create(xb, y(zb), zb),
                    Vector3.Create(xa, y(zb), zb),
                }), 0.018, col);
            }
        }
    }

    /// <summary>Tablas a lo largo de la pendiente, sobre la superficie [y].</summary>
    public static void _v3Boards(MeshBuilder b, System.Func<double, double> y, double z0 = -0.27, double z1 = 0.2, long seed = 0)
    {
        const long n = 6;
        PieceMeshesLib._v3Lining(b, y, z0, z1, PieceMeshes._woodDark);
        for (long k = 0; k < n; k++)
        {
            double xa = (-PieceMeshesLib._half) - 0.02 + (((PieceMeshesLib._c2 + 0.04) * k) / n);
            double xb = xa + ((PieceMeshesLib._c2 + 0.04) / n) - 0.005;
            double lift = D.IsEven(k) ? 0.006 : 0.0;
            PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(xa, y(z0) + lift, z0),
                Vector3.Create(xb, y(z0) + lift, z0),
                Vector3.Create(xb, y(z1) + lift, z1),
                Vector3.Create(xa, y(z1) + lift, z1),
            }), 0.022, PieceMeshes._plankTint(110 + seed + k));
        }
    }

    /// <summary>Tres capas de paja escalonadas sobre la superficie [y].</summary>
    public static void _v3Thatch(MeshBuilder b, System.Func<double, double> y)
    {
        const double z0 = -0.27;
        const double z1 = 0.2;
        const long layers = 3;
        for (long l = 0; l < layers; l++)
        {
            double za = z0 + (((z1 - z0) * l) / layers) - 0.02;
            double zb = z0 + (((z1 - z0) * (l + 1)) / layers);
            Vector3 col = D.IsEven(l) ? PieceMeshes._straw : (PieceMeshes._straw * 0.93) + (PieceMeshes._strawDark * 0.07);
            double d = 0.012 * (layers - l);
            PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create((-PieceMeshesLib._half) - 0.02, y(za) + d, za),
                Vector3.Create(PieceMeshesLib._half + 0.02, y(za) + d, za),
                Vector3.Create(PieceMeshesLib._half + 0.02, y(zb), zb),
                Vector3.Create((-PieceMeshesLib._half) - 0.02, y(zb), zb),
            }), 0.05, col);
        }
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.02, y(z1) - 0.01, z1 - 0.025), Vector3.Create(PieceMeshesLib._half + 0.02, y(z1) + 0.035, z1 + 0.005), PieceMeshes._woodDark, SurfaceMark.Bark);
    }

    /// <summary>
    /// Cumbrera: la celda del medio de un techo de fondo impar. Arranca en
    /// sus dos bordes a la altura del caballete de un faldón de [rise] (así
    /// sigue al faldón vecino) y sube con la misma pendiente hasta el centro.
    /// </summary>
    public static void _v3Ridge(MeshBuilder b, double rise, bool tiles)
    {
        double slope = rise / (PieceMeshesLib._c2 + PieceMeshesLib._v3Over);
        double edge = PieceMeshesLib._h2 - 0.02 + rise;
        double up(double z)
        {
            return edge + slope * (z + PieceMeshesLib._half);
        }
        // de −z al centro
        double down(double z)
        {
            return edge + slope * (PieceMeshesLib._half - z);
        }
        // del centro a +z
        if (tiles)
        {
            PieceMeshesLib._v3Tiles(b, up, z0: -PieceMeshesLib._half, z1: 0.0, seed: 40L);
            // La otra mitad, dada vuelta: la misma función que baja.
            var m = new MeshBuilder();
            PieceMeshesLib._v3Tiles(m, up, z0: -PieceMeshesLib._half, z1: 0.0, seed: 80L);
            PieceMeshes._appendTransformed(b, m.Build(), Matrix4.RotationY(System.Math.PI));
        }
        else
        {
            PieceMeshesLib._v3Boards(b, up, z0: -PieceMeshesLib._half, z1: 0.0, seed: 20L);
            PieceMeshesLib._v3Boards(b, down, z0: 0.0, z1: PieceMeshesLib._half, seed: 30L);
        }
        double top = edge + slope * PieceMeshesLib._half;
        PieceMeshes.Box(b, Vector3.Create((-PieceMeshesLib._half) - 0.02, top - 0.012, -0.03), Vector3.Create(PieceMeshesLib._half + 0.02, top + 0.035, 0.03), tiles ? PieceMeshesLib._tile * 0.8 : PieceMeshes._woodDark, tiles ? SurfaceMark.Stone : SurfaceMark.Bark);
    }

    /// <summary>
    /// El triángulo de un hastial que sube [rise] sobre la pared, de −x a +x
    /// (como `_v2Gable`), de [color].
    /// </summary>
    public static void _v3GableTri(MeshBuilder b, double rise, Vector3 color, double mark)
    {
        const double t = 0.03;
        var f = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-PieceMeshesLib._half, PieceMeshesLib._h2, -t),
            Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2, -t),
            Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._h2 + rise, -t),
        });
        var bk = D.Build(new DartList<Vector3>(), l93_ =>
        {
            foreach (var v in f)
            {
                l93_.Add(Vector3.Create(v.X, v.Y, t));
            }
        });
        var center = Vector3.Create(PieceMeshesLib._half / 2L, PieceMeshesLib._h2 + (rise / 3L), 0.0);
        PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
        PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
        for (long i = 0; i < 3; i++)
        {
            long j = D.Mod((i + 1), 3);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { f[i], f[j], bk[j], bk[i] }), center, color * 0.85, mark);
        }
    }

    /// <summary>Un pico de [rise] sobre [y0], de −x a +x con la punta al medio.</summary>
    public static void _v3PeakTri(MeshBuilder b, double y0, double rise, Vector3 color, double mark)
    {
        const double t = 0.03;
        var f = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-PieceMeshesLib._half, y0, -t),
            Vector3.Create(PieceMeshesLib._half, y0, -t),
            Vector3.Create(0.0, y0 + rise, -t),
        });
        var bk = D.Build(new DartList<Vector3>(), l94_ =>
        {
            foreach (var v in f)
            {
                l94_.Add(Vector3.Create(v.X, v.Y, t));
            }
        });
        var center = Vector3.Create(0.0, y0 + (rise / 3L), 0.0);
        PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
        PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
        for (long i = 0; i < 3; i++)
        {
            long j = D.Mod((i + 1), 3);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { f[i], f[j], bk[j], bk[i] }), center, color * 0.85, mark);
        }
    }

    public static void _v2PathBase(MeshBuilder b, Vector3 color, double mark)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshesLib._pathSkirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._pathTop - 0.012, PieceMeshesLib._half), color, mark);
    }

    public static void _v2DirtPath(MeshBuilder b)
    {
        PieceMeshes._rough(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshesLib._pathSkirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._pathTop - 0.01, PieceMeshesLib._half), PieceMeshesLib._path, SurfaceMark.Stone, 620L, jitter: 0.04, keepBottom: true);
        for (long k = 0; k < 5; k++)
        {
            double x = (-PieceMeshesLib._half) + 0.05 + (PieceMeshesLib._c2 - 0.1) * PieceMeshesLib._v2Hash(k, 77L);
            double z = (-PieceMeshesLib._half) + 0.05 + (PieceMeshesLib._c2 - 0.1) * PieceMeshesLib._v2Hash(k, 79L);
            PieceMeshes._gem(b, Vector3.Create(x, PieceMeshesLib._pathTop - 0.012, z), 0.012, PieceMeshesLib._path * (0.8 + 0.3 * PieceMeshesLib._v2Hash(k, 81L)));
        }
    }

    public static void _v2GravelPath(MeshBuilder b)
    {
        PieceMeshesLib._v2PathBase(b, PieceMeshesLib._gravel * 0.7, SurfaceMark.Stone);
        for (long k = 0; k < 14; k++)
        {
            double x = (-PieceMeshesLib._half) + 0.03 + (PieceMeshesLib._c2 - 0.06) * PieceMeshesLib._v2Hash(k, 83L);
            double z = (-PieceMeshesLib._half) + 0.03 + (PieceMeshesLib._c2 - 0.06) * PieceMeshesLib._v2Hash(k, 85L);
            PieceMeshes._gem(b, Vector3.Create(x, PieceMeshesLib._pathTop - 0.014, z), 0.01 + 0.008 * PieceMeshesLib._v2Hash(k, 87L), PieceMeshesLib._gravel * (0.85 + 0.3 * PieceMeshesLib._v2Hash(k, 89L)));
        }
    }

    public static void _v2Cobbles(MeshBuilder b)
    {
        PieceMeshesLib._v2PathBase(b, PieceMeshes._stone * 0.5, SurfaceMark.Stone);
        const long n = 3;
        const double w = 0.13333333333333333;
        for (long i = 0; i < n; i++)
        {
            for (long j = 0; j < n; j++)
            {
                double off = D.IsOdd(j) ? w * 0.25 : 0.0;
                double xa = System.Math.Max(-PieceMeshesLib._half, (-PieceMeshesLib._half) + i * w + off) + 0.008;
                double xb = System.Math.Min(PieceMeshesLib._half, (-PieceMeshesLib._half) + (i + 1) * w + off) - 0.008;
                PieceMeshes._rough(b, Vector3.Create(xa, 0.0, (-PieceMeshesLib._half) + j * w + 0.008), Vector3.Create(xb, PieceMeshesLib._pathTop, (-PieceMeshesLib._half) + (j + 1) * w - 0.008), PieceMeshes._stone * (0.85 + 0.2 * PieceMeshesLib._v2Hash(i * n + j, 91L)), SurfaceMark.Stone, 630 + i * n + j, jitter: 0.25, keepBottom: true);
            }
        }
    }

    public static void _v2Flagstones(MeshBuilder b)
    {
        PieceMeshesLib._v2PathBase(b, PieceMeshesLib._ashlar * 0.55, SurfaceMark.Stone);
        var cuts = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
        {
            DartList<double>.Unmodifiable(new double[] { -0.2, -0.2, 0.03, 0.05 }),
            DartList<double>.Unmodifiable(new double[] { 0.03, -0.2, 0.2, 0.05 }),
            DartList<double>.Unmodifiable(new double[] { -0.2, 0.05, -0.04, 0.2 }),
            DartList<double>.Unmodifiable(new double[] { -0.04, 0.05, 0.2, 0.2 }),
        });
        for (long k = 0; k < cuts.Length; k++)
        {
            var q = cuts[k];
            PieceMeshes._rough(b, Vector3.Create(q[0] + 0.006, 0.0, q[1] + 0.006), Vector3.Create(q[2] - 0.006, PieceMeshesLib._pathTop, q[3] - 0.006), PieceMeshesLib._ashlar * (0.88 + 0.12 * PieceMeshesLib._v2Hash(k, 93L)), SurfaceMark.Stone, 650 + k, jitter: 0.1, keepBottom: true);
        }
    }

    public static void _v2BrickPath(MeshBuilder b)
    {
        PieceMeshesLib._v2PathBase(b, PieceMeshesLib._mortar * 0.75, SurfaceMark.Stone);
        const long n = 5;
        const double w = 0.08;
        for (long k = 0; k < n; k++)
        {
            double off = D.IsOdd(k) ? 0.05 : 0.0;
            double x = (-PieceMeshesLib._half) - off;
            long i = 0;
            while (x < PieceMeshesLib._half - 0.005)
            {
                double xa = System.Math.Max(-PieceMeshesLib._half, x) + 0.004;
                double xb = System.Math.Min(PieceMeshesLib._half, x + 0.1) - 0.004;
                if (xb - xa > 0.01)
                {
                    PieceMeshes._rough(b, Vector3.Create(xa, 0.0, (-PieceMeshesLib._half) + k * w + 0.004), Vector3.Create(xb, PieceMeshesLib._pathTop, (-PieceMeshesLib._half) + (k + 1) * w - 0.004), PieceMeshesLib._brick * (0.86 + 0.18 * PieceMeshesLib._v2Hash(k * 7 + i, 95L)), SurfaceMark.Stone, 660 + k * 7 + i, jitter: 0.05, keepBottom: true);
                }
                x += 0.1;
                i++;
            }
        }
    }

    public static void _v2Concrete(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, -PieceMeshesLib._pathSkirt, -PieceMeshesLib._half), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._pathTop, PieceMeshesLib._half), PieceMeshesLib._concrete, SurfaceMark.Plain);
        // Juntas de dilatación: una cruz apenas más oscura.
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, PieceMeshesLib._pathTop, -0.003), Vector3.Create(PieceMeshesLib._half, PieceMeshesLib._pathTop + 0.001, 0.003), PieceMeshesLib._concrete * 0.8, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.003, PieceMeshesLib._pathTop, -PieceMeshesLib._half), Vector3.Create(0.003, PieceMeshesLib._pathTop + 0.001, PieceMeshesLib._half), PieceMeshesLib._concrete * 0.8, SurfaceMark.Plain);
    }

    /// <summary>Horno de ladrillos: base de piedra, cúpula de arcilla, boca y chimenea.</summary>
    public static void _v2Kiln(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-0.12, -0.05, -0.12), Vector3.Create(0.12, 0.07, 0.12), PieceMeshes._stone * 0.85, SurfaceMark.Stone);
        const long rings = 4;
        for (long k = 0; k < rings; k++)
        {
            double y0 = 0.07 + k * 0.045;
            double y1 = y0 + 0.045;
            double r0 = 0.11 * System.Math.Cos((((double)k / rings) * System.Math.PI) / 2.4);
            double r1 = 0.11 * System.Math.Cos((((double)(k + 1) / rings) * System.Math.PI) / 2.4);
            PieceMeshes._cylinder(b, r0, r1, y0, y1, 8L, PieceMeshesLib._brick * (0.95 + 0.06 * (D.Mod(k, 2))), SurfaceMark.Stone);
        }
        // Boca encendida al frente (+z) y chimenea.
        PieceMeshes.Box(b, Vector3.Create(-0.045, 0.075, 0.07), Vector3.Create(0.045, 0.15, 0.115), PieceMeshes._glow, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.06, 0.15, 0.07), Vector3.Create(0.06, 0.17, 0.12), PieceMeshesLib._brick * 0.8, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.025, 0.022, 0.2, 0.3, 6L, PieceMeshesLib._brick * 0.85, SurfaceMark.Stone);
    }

    public static void _v2MasonBench(MeshBuilder b)
    {
        foreach (var it95_ in DartList<(double, double)>.Of(new (double, double)[] { (-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0) }))
        {
            double x = it95_.Item1;
            double z = it95_.Item2;
            PieceMeshes._post(b, x * 0.1, z * 0.07, 0.13, w: 0.014);
        }
        PieceMeshes._rough(b, Vector3.Create(-0.13, 0.12, -0.09), Vector3.Create(0.13, 0.15, 0.09), PieceMeshes._wood, SurfaceMark.Bark, 680L, jitter: 0.06);
        // Un sillar a medio tallar y un cincel.
        PieceMeshes._rough(b, Vector3.Create(-0.08, 0.15, -0.05), Vector3.Create(0.03, 0.21, 0.05), PieceMeshesLib._ashlar, SurfaceMark.Stone, 681L, jitter: 0.12);
        PieceMeshes.Box(b, Vector3.Create(0.05, 0.15, 0.0), Vector3.Create(0.1, 0.158, 0.01), PieceMeshes._iron, SurfaceMark.Plain);
    }

    public static void _v2Bench(MeshBuilder b)
    {
        foreach (double x in DartList<double>.Of(new double[] { -0.08, 0.08 }))
        {
            PieceMeshes.Box(b, Vector3.Create(x - 0.01, 0.0, -0.035), Vector3.Create(x + 0.01, 0.06, 0.035), PieceMeshes._woodDark, SurfaceMark.Bark);
        }
        PieceMeshes._rough(b, Vector3.Create(-0.11, 0.06, -0.04), Vector3.Create(0.11, 0.08, 0.04), PieceMeshes._woodLight, SurfaceMark.Bark, 690L, jitter: 0.08);
    }

    public static void _v2Table(MeshBuilder b)
    {
        foreach (var it96_ in DartList<(double, double)>.Of(new (double, double)[] { (-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0) }))
        {
            double x = it96_.Item1;
            double z = it96_.Item2;
            PieceMeshes._post(b, x * 0.075, z * 0.075, 0.1, w: 0.012);
        }
        PieceMeshes._rough(b, Vector3.Create(-0.1, 0.1, -0.1), Vector3.Create(0.1, 0.122, 0.1), PieceMeshes._wood, SurfaceMark.Bark, 700L, jitter: 0.05);
    }

    /// <summary>
    /// La malla simple de lejos de [full]: su caja (o su cuña, en techos y
    /// escaleras) facetada, con el color medio. ≤ 12 triángulos.
    /// </summary>
    public static MeshArraysOfMeshArrays _lodOf(MeshArraysOfMeshArrays full, WalkShape walk)
    {
        var lo = Vector3.All(1e9);
        var hi = Vector3.All(-1e9);
        var col = new Vector3(default(Vector3.CtorZero));
        double mark = 0.0;
        long n = full.VertexCount;
        for (long i = 0; i < n; i++)
        {
            var p = full.Position(i);
            // El zócalo bajo tierra no se ve de lejos.
            if (p.Y < (-0.02))
            {
                p.Y = -0.02;
            }
            Vector3.Min(lo, p, lo);
            Vector3.Max(hi, p, hi);
            col.Add(Vector3.Create((double)full.Colors[i * 4], (double)full.Colors[i * 4 + 1], (double)full.Colors[i * 4 + 2]));
            mark += (double)full.Colors[i * 4 + 3];
        }
        var b = new MeshBuilder();
        if (n == 0)
        {
            return b.Build();
        }
        col.Scale((double)1 / n);
        mark /= n;
        // La marca más cercana de las conocidas (piedra, corteza o liso).
        double m = DartList<double>.Of(new double[] { SurfaceMark.Plain, SurfaceMark.Stone, SurfaceMark.Bark }).Reduce((double a, double c) => (System.Math.Abs((c - mark)) < System.Math.Abs((a - mark))) ? c : a);
        if ((walk == WalkShape.Roof) || (walk == WalkShape.Stair))
        {
            // Cuña: baja en −z, alta en +z.
            double low = (walk == WalkShape.Roof) ? PieceMeshesLib._h2 - 0.02 : lo.Y;
            var pts = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(lo.X, low, lo.Z),
                Vector3.Create(hi.X, low, lo.Z),
                Vector3.Create(hi.X, hi.Y, hi.Z),
                Vector3.Create(lo.X, hi.Y, hi.Z),
                Vector3.Create(lo.X, low, hi.Z),
                Vector3.Create(hi.X, low, hi.Z),
            });
            var c = (lo + hi) * 0.5;
            c.Y = (low + hi.Y) / 2L;
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { pts[0], pts[1], pts[2], pts[3] }), c, col * 1.04, m);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { pts[0], pts[1], pts[5], pts[4] }), c, col * 0.8, m);
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { pts[4], pts[5], pts[2], pts[3] }), c, col, m);
            PieceMeshes._triOut(b, pts[0], pts[3], pts[4], c, col * 0.9, m);
            PieceMeshes._triOut(b, pts[1], pts[2], pts[5], c, col * 0.9, m);
        }
        else
        {
            PieceMeshes.Box(b, lo, hi, col, m);
        }
        return b.Build();
    }

    /// <summary>
    /// Esquina de techo de [rise] (`construccion_v3.md` §2.1): dos faldones
    /// que se cruzan en la diagonal de la celda. Exterior ([outer], limatesa):
    /// alero en −z y en −x, sube hacia la esquina +x +z, y cada faldón ocupa
    /// su triángulo. Interior (limahoya): baja solo en la esquina −x −z. Los
    /// dos con la pendiente de `_v3Slope`, así empalman con los faldones
    /// vecinos.
    /// </summary>
    public static void _v3RoofCorner(MeshBuilder b, double rise, bool outer, bool tiles)
    {
        System.Func<double, double> y = PieceMeshesLib._v3Slope(rise);
        const double c0 = -0.27;
        double lo = outer ? c0 : -PieceMeshesLib._half;
        const long rows = 5;
        const long n = 4;
        const double gap = 0.004;
        foreach (bool alongZ in DartList<bool>.Of(new bool[] { true, false }))
        {
            // El forro de su triángulo.
            Vector3 u(double s, double w2)
            {
                return alongZ ? Vector3.Create(w2, y(s) - 0.01, s) : Vector3.Create(s, y(s) - 0.01, w2);
            }
            PieceMeshes._slab(b, outer ? DartList<Vector3>.Of(new Vector3[]
            {
                u(lo, lo),
                u(lo, PieceMeshesLib._half),
                u(PieceMeshesLib._half, PieceMeshesLib._half),
                u(PieceMeshesLib._half, PieceMeshesLib._half - gap),
            }) : DartList<Vector3>.Of(new Vector3[]
            {
                u(lo, lo),
                u(lo, lo + gap),
                u(PieceMeshesLib._half, PieceMeshesLib._half),
                u(PieceMeshesLib._half, lo),
            }), 0.006, tiles ? PieceMeshesLib._tile * 0.6 : PieceMeshes._woodDark);
            for (long l = 0; l < rows; l++)
            {
                double sa = lo + (((PieceMeshesLib._half - lo) * l) / rows) - ((l == 0) ? (double)(0L) : (double)(0.012));
                double sb = lo + (((PieceMeshesLib._half - lo) * (l + 1)) / rows);
                // Lo que cubre de través en cada borde de la hilera: el exterior,
                // de la diagonal al fondo; el interior, del borde a la diagonal.
                double w0(double s)
                {
                    return outer ? System.Math.Min(s, PieceMeshesLib._half - gap) : lo;
                }
                double w1(double s)
                {
                    return outer ? PieceMeshesLib._half : System.Math.Max(s, lo + gap);
                }
                for (long k = 0; k < n; k++)
                {
                    double at(double s, double t)
                    {
                        return w0(s) + (w1(s) - w0(s)) * t;
                    }
                    double ta = (double)k / n;
                    double tb = ((double)(k + 1) / n) - 0.01;
                    double lift = tiles ? ((0.014 * (rows - l)) / rows) + 0.008 : 0.0;
                    Vector3 v(double s, double w2, double up)
                    {
                        return alongZ ? Vector3.Create(w2, y(s) + up, s) : Vector3.Create(s, y(s) + up, w2);
                    }
                    var q = DartList<Vector3>.Of(new Vector3[]
                    {
                        v(sa, at(sa, ta), lift),
                        v(sa, at(sa, tb), lift),
                        v(sb, at(sb, tb), 0.0),
                        v(sb, at(sb, ta), 0.0),
                    });
                    Vector3 col = tiles ? PieceMeshesLib._tile * (0.88 + 0.16 * PieceMeshesLib._v2Hash(l * n + k + (alongZ ? 0L : 50L), 65L)) : PieceMeshes._plankTint(130 + l * n + k + (alongZ ? 0L : 40L));
                    PieceMeshes._slab(b, q, tiles ? 0.018 : 0.022, col);
                }
            }
        }
        // La lima: una tira a lo largo de la diagonal.
        const double w = 0.02;
        var a = Vector3.Create(lo, y(lo) + 0.03, lo);
        var z = Vector3.Create(PieceMeshesLib._half, y(PieceMeshesLib._half) + 0.03, PieceMeshesLib._half);
        var side = Vector3.Create(w, 0.0, -w);
        PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[] { a - side, a + side, z + side, z - side }), 0.03, tiles ? PieceMeshesLib._tile * 0.78 : PieceMeshes._woodDark);
    }

    /// <summary>
    /// Viga diagonal: va en el borde un nivel arriba de la pared y sube como
    /// el faldón de [rise] a lo largo de su x (de −x, el alero, a +x), justo
    /// bajo sus tablas.
    /// </summary>
    public static void _v3Rafter(MeshBuilder b, double rise)
    {
        const double t = 0.022;
        const double x0 = -0.27;
        const double x1 = 0.2;
        System.Func<double, double> slope = PieceMeshesLib._v3Slope(rise);
        // El faldón está un nivel abajo (sobre la pared): aquí, −_h2.
        double y(double x)
        {
            return slope(x) - PieceMeshesLib._h2 - 0.022;
        }
        PieceMeshes._slab(b, DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(x0, y(x0), -t),
            Vector3.Create(x1, y(x1), -t),
            Vector3.Create(x1, y(x1), t),
            Vector3.Create(x0, y(x0), t),
        }), 0.048, PieceMeshes._woodDark * 1.05);
    }

    /// <summary>El color de un tronco (madera con corteza, un poco distinto cada uno).</summary>
    public static Vector3 _v3LogColor(long k)
    {
        return ((PieceMeshes._wood * 0.7) + (PieceMeshes._woodDark * 0.3)) * (0.88 + 0.16 * PieceMeshesLib._v2Hash(k, 91L));
    }

    /// <summary>
    /// Un tronco redondo (prisma de 8 caras) a lo largo de x, de [x0] a [x1],
    /// con su eje en (y, z) y radio [r]; las puntas, cortes claros. Con
    /// [alongZ] va a lo largo de z (la cabeza cruzada de una esquina).
    /// </summary>
    public static void _v3RoundLog(MeshBuilder b, double x0, double x1, double y, double z, double r, Vector3 col, bool alongZ = false, long sides = 8)
    {
        Vector3 at(double s, double a)
        {
            double dy = System.Math.Cos(a) * r;
            double dz = System.Math.Sin(a) * r;
            return alongZ ? Vector3.Create(z + dz, y + dy, s) : Vector3.Create(s, y + dy, z + dz);
        }
        for (long k = 0; k < sides; k++)
        {
            double a0 = ((k + 0.5) * 2L * System.Math.PI) / sides;
            double a1 = ((k + 1.5) * 2L * System.Math.PI) / sides;
            double mid = (x0 + x1) / 2L;
            Vector3 center = alongZ ? Vector3.Create(z, y, mid) : Vector3.Create(mid, y, z);
            // Abajo más oscuro: la sombra de la panza del tronco.
            double shade = 0.8 + 0.2 * (0.5 + 0.5 * System.Math.Cos((a0 + a1) / 2L));
            PieceMeshes._quadOut(b, DartList<Vector3>.Of(new Vector3[] { at(x0, a0), at(x1, a0), at(x1, a1), at(x0, a1) }), center, col * shade, SurfaceMark.Bark);
        }
        var cut = PieceMeshes._woodLight * 1.05;
        foreach (var it97_ in DartList<(double, double)>.Of(new (double, double)[] { (x0, 1.0), (x1, -1.0) }))
        {
            double e = it97_.Item1;
            double inward = it97_.Item2;
            Vector3 c = alongZ ? Vector3.Create(z, y, e) : Vector3.Create(e, y, z);
            Vector3 inside = alongZ ? Vector3.Create(z, y, e + inward * r) : Vector3.Create(e + inward * r, y, z);
            for (long k = 0; k < sides; k++)
            {
                double a0 = ((k + 0.5) * 2L * System.Math.PI) / sides;
                double a1 = ((k + 1.5) * 2L * System.Math.PI) / sides;
                PieceMeshes._triOut(b, c, at(e, a0), at(e, a1), inside, D.IsEven(k) ? cut : cut * 0.92, SurfaceMark.Plain);
            }
        }
    }

    /// <summary>
    /// Pared de troncos apilados de [y0] a [y1]: troncos redondos de grosor
    /// algo distinto, con las puntas asomando y, entre hilada e hilada, la
    /// cabeza cruzada de la pared de al lado en cada esquina (así se trenzan
    /// dos paredes de troncos que se juntan), y barro claro entre ellos. La
    /// primera hilada baja hasta el cimiento (en vez del zócalo liso de las
    /// otras paredes, que se leía como una caja marrón, corrida 12).
    /// </summary>
    public static void _v3LogWall(MeshBuilder b, double top0, double y1)
    {
        // Desde el pie: sin faldón (§2.4 de v3).
        double y0 = top0;
        PieceMeshes.Box(b, Vector3.Create(-PieceMeshesLib._half, y0, -0.016), Vector3.Create(PieceMeshesLib._half, y1, 0.016), Vector3.Create(0.72, 0.66, 0.56), SurfaceMark.Stone);
        long rows = System.Math.Max(1L, D.Round(((y1 - y0) / 0.07)));
        double dy = (y1 - y0) / rows;
        for (long k = 0; k < rows; k++)
        {
            double r = dy * 0.5 + 0.004 + 0.006 * PieceMeshesLib._v2Hash(k, 93L);
            double y = y0 + (k + 0.5) * dy;
            // Las puntas asoman distinto de cada lado.
            double l = 0.04 + 0.02 * PieceMeshesLib._v2Hash(k, 94L);
            double rr = 0.04 + 0.02 * PieceMeshesLib._v2Hash(k, 95L);
            PieceMeshesLib._v3RoundLog(b, (-PieceMeshesLib._half) - l, PieceMeshesLib._half + rr, y, 0.0, r, PieceMeshesLib._v3LogColor(k));
            // Las cabezas cruzadas, entre esta hilada y la de arriba.
            if (k < rows - 1)
            {
                double yc = y + (dy / 2L);
                foreach (double x in DartList<double>.Of(new double[] { -PieceMeshesLib._half, PieceMeshesLib._half }))
                {
                    // Seis caras: son cortas y se ven de punta (menos triángulos
                    // para recortar huecos, §5).
                    PieceMeshesLib._v3RoundLog(b, -0.085, 0.085, yc, x, dy * 0.5, PieceMeshesLib._v3LogColor(k + 20 + ((x > 0L) ? 7L : 0L)), alongZ: true, sides: 6L);
                }
            }
        }
    }

    /// <summary>
    /// El triángulo de un hastial de troncos (sube 0,22 de −x a +x, como
    /// `_v2Gable`): troncos cada vez más cortos.
    /// </summary>
    public static void _v3LogGable(MeshBuilder b)
    {
        const double rise = 0.22;
        const long rows = 4;
        const double r = 0.03;
        const double dy = 0.055;
        for (long k = 0; k < rows; k++)
        {
            double ya = PieceMeshesLib._h2 + k * dy;
            double yb = ya + dy;
            // Donde el borde del triángulo corta la hilera (por arriba).
            double x = (-PieceMeshesLib._half) + (((k + 0.6) * dy) / rise) * PieceMeshesLib._c2;
            PieceMeshesLib._v3RoundLog(b, x, PieceMeshesLib._half + 0.04, (ya + yb) / 2L, 0.0, r, PieceMeshesLib._v3LogColor(10 + k));
        }
    }

    /// <summary>
    /// Una celda de balsa: dos flotadores gruesos a lo largo de z y, encima,
    /// cuatro troncos a lo largo de x atados con dos vueltas de cuerda.
    /// </summary>
    public static void _raftLogs(MeshBuilder b)
    {
        foreach (var it98_ in DartList<double>.Unmodifiable(new double[] { -0.1, 0.1 }).Indexed)
        {
            long k = it98_.Item1;
            double x = it98_.Item2;
            PieceMeshesLib._v3RoundLog(b, -PieceMeshesLib._half, PieceMeshesLib._half, -0.095, x, 0.045, PieceMeshesLib._v3LogColor(k + 2) * 0.85, alongZ: true);
        }
        for (long k = 0; k < 4; k++)
        {
            double r = 0.046 + 0.004 * PieceMeshesLib._v2Hash(k, 17L);
            PieceMeshesLib._v3RoundLog(b, (-PieceMeshesLib._half) - 0.006 * PieceMeshesLib._v2Hash(k, 5L), PieceMeshesLib._half + 0.006 * PieceMeshesLib._v2Hash(k, 9L), 0.03 - r, (-0.15) + 0.1 * k, r, PieceMeshesLib._v3LogColor(k + 11));
        }
        foreach (double x in DartList<double>.Unmodifiable(new double[] { -0.1, 0.1 }))
        {
            foreach (double d in DartList<double>.Unmodifiable(new double[] { -0.012, 0.012 }))
            {
                PieceMeshes.Box(b, Vector3.Create(x + d - 0.008, 0.022, -PieceMeshesLib._half), Vector3.Create(x + d + 0.008, 0.036, PieceMeshesLib._half), PieceMeshesLib._raftRope, SurfaceMark.Plain);
            }
        }
    }

    /// <summary>
    /// El mástil: base de cruz, palo y pomo. La verga y la vela se mueven y
    /// van aparte (`RaftView`).
    /// </summary>
    public static void _raftMast(MeshBuilder b)
    {
        PieceMeshes.Box(b, Vector3.Create(-0.13, 0.0, -0.022), Vector3.Create(0.13, 0.04, 0.022), PieceMeshes._woodDark, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.022, 0.0, -0.13), Vector3.Create(0.022, 0.038, 0.13), PieceMeshes._woodDark, SurfaceMark.Plain);
        PieceMeshes._cylinder(b, 0.032, 0.022, 0.0, 1.38, 8L, PieceMeshesLib._v3LogColor(4L), SurfaceMark.Bark);
        PieceMeshes._cylinder(b, 0.034, 0.0, 1.38, 1.42, 8L, PieceMeshesLib._raftRope, SurfaceMark.Plain);
        foreach (double y in DartList<double>.Unmodifiable(new double[] { 0.1, 0.13, 1.27, 1.3 }))
        {
            PieceMeshes._cylinder(b, 0.036, 0.036, y, y + 0.02, 8L, PieceMeshesLib._raftRope, SurfaceMark.Plain);
        }
    }

    /// <summary>La horquilla de la espadilla: poste con dos dientes. El remo va aparte.</summary>
    public static void _raftFork(MeshBuilder b)
    {
        PieceMeshes._cylinder(b, 0.032, 0.026, 0.0, 0.115, 8L, PieceMeshesLib._v3LogColor(6L), SurfaceMark.Bark);
        foreach (double x in DartList<double>.Unmodifiable(new double[] { -0.028, 0.028 }))
        {
            PieceMeshes.Box(b, Vector3.Create(x - 0.01, 0.105, -0.014), Vector3.Create(x + 0.01, 0.19, 0.014), PieceMeshes._woodDark, SurfaceMark.Plain);
        }
        PieceMeshes._cylinder(b, 0.036, 0.036, 0.08, 0.105, 8L, PieceMeshesLib._raftRope, SurfaceMark.Plain);
    }
}
