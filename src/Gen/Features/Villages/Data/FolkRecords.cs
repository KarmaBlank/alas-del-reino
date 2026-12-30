// Traducido de features/villages/data/folk_records.dart.
#nullable disable
namespace Worldloom.Features.Villages.Data;


/// <summary>
/// Una puerta de una casa de aldea: su pieza, su umbral en el mundo y
/// cuánto está abierta.
/// </summary>
public partial class FolkDoor
{
    public readonly PieceRecord Piece;
    public readonly Vector3 At;
    /// <summary>Cuánto está abierta la hoja (0..1) y si el viajero choca con ella.</summary>
    public double Open = 0.0;
    public bool SolidOpen = false;

    public FolkDoor(PieceRecord piece, Vector3 at)
    {
        this.Piece = piece;
        this.At = at;
    }
}

/// <summary>
/// Un plano de piezas de una aldea, listo para dibujar, chocar y pisar
/// (`aldeas_y_liga.md` §16.4, §16.7). Sin motor gráfico.
/// </summary>
public partial class FolkBuilt
{
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    /// <summary>Su lugar en `Village.plans`.</summary>
    public readonly long Index;
    public readonly FolkPlan Plan;
    /// <summary>La base de mentira con el marco del plano (para `PieceRecords`).</summary>
    public readonly BuildBase Base;
    public DartList<PieceRecord> Pieces;
    /// <summary>Sus puertas (la principal, primera; ninguna si no es casa).</summary>
    public DartList<FolkDoor> Doors;
    /// <summary>
    /// Casa con carácter (§17): el centro de cada celda que tapa a ras del
    /// suelo, en medias celdas.
    /// </summary>
    public readonly DartSet<(long, long)> _ground = new DartSet<(long, long)>();
    public WalkSurfaces Walk;
    /// <summary>Radio que envuelve todas sus piezas (u).</summary>
    public double Reach;
    /// <summary>Los faroles del plano en el mundo (para la luz de verdad, §16.5).</summary>
    private DartList<Vector3> LampsWorldLate;
    private bool LampsWorldLateSet;
    public DartList<Vector3> LampsWorld
    {
        get
        {
            if (!LampsWorldLateSet) { LampsWorldLate = D.Build(new DartList<Vector3>(), l1_ =>
            {
                foreach (var p in Pieces)
                {
                    if (p.Def.Use == PieceUse.Lantern)
                    {
                        l1_.Add(Base.Frame.ToWorld(p.X, p.Z, p.H + p.Def.Height * 0.8));
                    }
                }
            }); LampsWorldLateSet = true; }
            return LampsWorldLate;
        }
        set { LampsWorldLate = value; LampsWorldLateSet = true; }
    }

    public FolkBuilt(global::Worldloom.Features.Villages.Domain.Village village, long index, FolkPlan plan, double planetRadius)
    {
        this.Village = village;
        this.Index = index;
        this.Plan = plan;
        this.Base = _baseOf(village, plan, planetRadius);
        Pieces = D.Build(new DartList<PieceRecord>(), l2_ =>
        {
            foreach (var it3_ in Plan.Pieces.Indexed)
            {
                long i = it3_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it3_.Item2;
                l2_.Add(new PieceRecord(id: i + 1, @base: -1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
            }
        });
        var hs = Plan.House;
        Walk = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l4_ =>
        {
            foreach (var p in Pieces)
            {
                if ((p.Def.Walk != WalkShape.None) && (!p.Def.IsPath))
                {
                    l4_.Add((H: p.H, Id: p.Id, Shape: p.Def.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
            }
        }));
        Doors = D.Build(new DartList<FolkDoor>(), l5_ =>
        {
            if ((hs is not null) && (!hs.Bare))
            {
                foreach (long i in D.Build(new DartList<long>(), l6_ =>
                {
                    l6_.Add(hs.Door);
                    l6_.AddAll(hs.OtherDoors);
                }))
                {
                    l5_.Add(new FolkDoor(Pieces[i], Base.Frame.ToWorld(Pieces[i].X, Pieces[i].Z, Pieces[i].H + 0.2)));
                }
            }
        });
        if ((hs is { } t7_ ? t7_.Grand : default(string)) is not null)
        {
            const double c = 0.7;
            foreach (var p in Pieces)
            {
                if ((p.Def.Snap == Snap.Cell) && p.H < 0.06)
                {
                    _ground.Add((D.Round(((p.X / c) * 2L)), D.Round(((p.Z / c) * 2L))));
                }
            }
        }
        double reach = 0.0;
        foreach (var p in Pieces)
        {
            reach = System.Math.Max(reach, System.Math.Sqrt(p.X * p.X + p.Z * p.Z));
        }
        this.Reach = reach + 1L;
    }

    public static BuildBase _baseOf(global::Worldloom.Features.Villages.Domain.Village v, FolkPlan p, double planetRadius)
    {
        var f = p.Frame(v, planetRadius);
        return new BuildBase(-1L, f.Center, f.Up, "", east: f.East);
    }

    public FolkHouse House
    {
        get => Plan.House;
    }

    /// <summary>Lo que choca (§16.4), con cada hoja abierta o cerrada.</summary>
    public float[] Solids(System.Func<double, double, double> groundAt)
    {
        return PieceRecords.Solids(Base, Pieces, open: D.Build(new DartSet<long>(), l8_ =>
        {
            foreach (var d in Doors)
            {
                if (d.SolidOpen)
                {
                    l8_.Add(d.Piece.Id);
                }
            }
        }), groundAt: groundAt);
    }

    /// <summary>
    /// Registros de todas las piezas (menos la hoja) y el lecho, con el
    /// fundido de salida [fadeStart]..[fadeEnd] y el farol aclarado si
    /// [lit] (§16.5). [tone]: tinte parejo de la casa (que no salgan todas
    /// iguales).
    ///
    /// Con [fused], solo lo que no va en la malla unida de la casa
    /// ([fuses]): los faroles y el lecho.
    /// </summary>
    public (long Count, float[] Records) Records(double fadeStart, double fadeEnd, bool lit, double tone = 1.0, bool fused = false)
    {
        var hs = Plan.House;
        long n = Pieces.Length + (((hs is null) || hs.Bare) ? 0L : 1L);
        float[] @out = new float[n * SceneryRecordsLib.RecordStride];
        long k = 0;
        void add(float[] r)
        {
            r[17] = (float)(fadeStart);
            r[18] = (float)(fadeEnd);
            @out.SetAll(k * SceneryRecordsLib.RecordStride, r);
            k++;
        }
        foreach (var p in Pieces)
        {
            if (fused && Fuses(p))
            {
                continue;
            }
            float[] r = PieceRecords.PieceRecord(Base, p);
            if (Covered(p))
            {
                r[23] = (float)(0.0);
            }
            bool glow = (p.Def.Use == PieceUse.Lantern) && lit;
            double t = glow ? 1.5 : tone;
            r[20] = (float)(t);
            r[21] = (float)(t);
            r[22] = (float)(t);
            add(r);
        }
        if ((hs is not null) && (!hs.Bare))
        {
            add(BedRecord(Base, hs));
        }
        return (Count: k, Records: @out);
    }

    /// <summary>
    /// Si [p] va en la malla unida de la casa (`construccion_v3.md` §10):
    /// todo menos los faroles (cambian de luz de noche).
    /// </summary>
    public static bool Fuses(PieceRecord p)
    {
        return p.Def.Use != PieceUse.Lantern;
    }

    /// <summary>Si un techo o un piso alto tapa a [p]: ahí no crece musgo.</summary>
    public bool Covered(PieceRecord p)
    {
        if (p.Def.Snap != Snap.Cell)
        {
            return false;
        }
        double? top = Walk.FloorAt(p.X, p.Z, DartDouble.Infinity);
        return (top is not null) && top.Value > p.H + 0.3;
    }

    /// <summary>
    /// Las piezas de la malla unida, en el marco de la casa, con el tono
    /// [tone] horneado.
    /// </summary>
    public DartList<FusePart> FuseParts(double tone = 1.0)
    {
        var local = new BuildBase(-1L, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
        return D.Build(new DartList<FusePart>(), l9_ =>
        {
            foreach (var p in Pieces)
            {
                if (Fuses(p))
                {
                    l9_.Add(new FusePart(p.Type, p.Mask, DartTyped.Float32ListFromList(PieceRecords.Matrix(local, p).Storage), tint: tone, covered: Covered(p)));
                }
            }
        });
    }

    /// <summary>El marco de la casa (local → mundo) para la malla unida.</summary>
    public Matrix4 FrameMatrix
    {
        get
        {
            var f = Base.Frame;
            return Matrix4.Columns(Vector4.Create(f.East.X, f.East.Y, f.East.Z, 0.0), Vector4.Create(f.Up.X, f.Up.Y, f.Up.Z, 0.0), Vector4.Create(f.North.X, f.North.Y, f.North.Z, 0.0), Vector4.Create(f.Center.X, f.Center.Y, f.Center.Z, 1.0));
        }
    }

    /// <summary>Las hojas de las puertas, giradas según lo abiertas que están (§16.3).</summary>
    public float[] LeafRecords(double fadeStart, double fadeEnd)
    {
        float[] @out = new float[Doors.Length * SceneryRecordsLib.RecordStride];
        foreach (var it10_ in Doors.Indexed)
        {
            long i = it10_.Item1;
            var d = it10_.Item2;
            @out.SetAll(i * SceneryRecordsLib.RecordStride, _leaf(d, fadeStart, fadeEnd));
        }
        return @out;
    }

    public float[] _leaf(FolkDoor door, double fadeStart, double fadeEnd)
    {
        var d = door.Piece;
        double open = door.Open;
        double ease = open * open * (3L - 2L * open);
        var m = PieceRecords.Matrix(Base, d, scale: d.Def.Scale);
        m.Multiply(PieceMeshes.LeafPoseAt(d.Type, ease * PieceMeshes.LeafOpen));
        float[] r = PieceRecords.Record(m, PieceRecords.LeafPrototype(d.Type), height: d.Def.Height);
        r[17] = (float)(fadeStart);
        r[18] = (float)(fadeEnd);
        return r;
    }

    /// <summary>El prototipo del lecho: después de las hojas de puerta.</summary>
    public static long BedPrototype
    {
        get => PieceRecords.LeafPrototype(((string)(object)PieceRecords.LeafIds.Last)) + 1;
    }

    /// <summary>El lecho de paja del campamento, agrandado (§16.1).</summary>
    public static float[] BedRecord(BuildBase b, FolkHouse hs)
    {
        var f = b.Frame;
        var at = f.ToWorld(hs.Bed.X, hs.Bed.Z, hs.Bed.H);
        var x = f.Direction(hs.Bed.Yaw);
        var up = f.Up;
        var z = x.Cross(up);
        z.Normalize();
        const double s = 2.45;
        var m = Matrix4.Columns(Vector4.Create(x.X * s, x.Y * s, x.Z * s, 0.0), Vector4.Create(up.X * s, up.Y * s, up.Z * s, 0.0), Vector4.Create(z.X * s, z.Y * s, z.Z * s, 0.0), Vector4.Create(at.X, at.Y, at.Z, 1.0));
        return PieceRecords.Record(m, BedPrototype, height: 0.1);
    }

    /// <summary>
    /// Si [p] (mundo) cae en el techo de la casa: entre el alto de pared y
    /// la cumbrera, sobre la huella (§16.4, la cámara no lo atraviesa).
    /// </summary>
    public bool InRoof(Vector3 p)
    {
        var hs = Plan.House;
        if (hs is null)
        {
            return false;
        }
        (double H, double X, double Z) l = Base.Frame.ToLocal(p);
        if (hs.Grand is not null)
        {
            (double Top, double Under)? roof = Walk.RoofSpan(l.X, l.Z);
            return (roof is not null) && l.H > roof.Value.Under && l.H < roof.Value.Top + 0.05;
        }
        if (l.H < hs.WallTop - 0.04 || l.H > hs.WallTop + FolkHouses.RoofRise)
        {
            return false;
        }
        return System.Math.Abs(l.X) < hs.HalfWidth + 0.1 && System.Math.Abs(l.Z) < hs.HalfDepth + 0.15;
    }

    /// <summary>
    /// El radio de lo más alto del techo sobre la columna [dir] (una
    /// dirección desde el centro del planeta), o null si la columna no pasa
    /// por la huella de la casa: bajo eso no llueve (`clima.md` §10.11). Se
    /// toma la cumbrera en toda la huella (de afuera solo se pierden unas
    /// gotas justo encima del faldón).
    /// </summary>
    public double? RoofTop(Vector3 dir)
    {
        var hs = Plan.House;
        if (hs is null)
        {
            return null;
        }
        (double H, double X, double Z) l = Base.Frame.ToLocal(dir * Base.Center.Length);
        if (hs.Grand is not null)
        {
            double? top = Walk.FloorAt(l.X, l.Z, DartDouble.Infinity);
            return (top is null) ? (double?)(null) : (double?)(Base.Frame.ToWorld(l.X, l.Z, top.Value).Length);
        }
        if (System.Math.Abs(l.X) > hs.HalfWidth + 0.1 || System.Math.Abs(l.Z) > hs.HalfDepth + 0.15)
        {
            return null;
        }
        return Base.Frame.ToWorld(l.X, l.Z, hs.WallTop + FolkHouses.RoofRise).Length;
    }

    /// <summary>
    /// Si [p] (mundo, sobre el suelo) cae en la planta de la casa: ahí no
    /// crece pasto que atraviese el piso (§16.4).
    /// </summary>
    public bool FloorCovers(Vector3 p)
    {
        var hs = Plan.House;
        if (hs is null)
        {
            return false;
        }
        (double H, double X, double Z) l = Base.Frame.ToLocal(p);
        if (hs.Grand is not null)
        {
            // Las celdas con piso o camino: en el patio y el huerto hay pasto.
            if (System.Math.Abs(l.H) >= 3L)
            {
                return false;
            }
            const double c = 0.7;
            const double half = 0.55;
            return _ground.Any(((long, long) k) => System.Math.Abs((l.X - ((k.Item1 * c) / 2L))) < half && System.Math.Abs((l.Z - ((k.Item2 * c) / 2L))) < half);
        }
        return System.Math.Abs(l.X) < hs.HalfWidth + 0.25 && System.Math.Abs(l.Z) < hs.HalfDepth + 0.25 && System.Math.Abs(l.H) < 3L;
    }

    /// <summary>Si [p] (mundo) está sobre la huella de la casa (con [margin]).</summary>
    public bool Over(Vector3 p, double margin = 0.0)
    {
        var hs = Plan.House;
        if (hs is null)
        {
            return false;
        }
        (double H, double X, double Z) l = Base.Frame.ToLocal(p);
        return System.Math.Abs(l.X) < hs.HalfWidth + margin && System.Math.Abs(l.Z) < hs.HalfDepth + margin + hs.Apron && l.H > (-hs.Below) && l.H < hs.WallTop + 1L;
    }
}
public static partial class FolkRecordsLib
{

    /// <summary>
    /// Del marco de una casa al de su aldea (los dos ortonormales, por
    /// columnas), con cuentas de 64 bits: a 12 500 u del centro del planeta las
    /// de 32 se corren milímetros.
    /// </summary>
    public static float[] HouseToTown(Matrix4 town, Matrix4 house)
    {
        float[] t = town.Storage;
        float[] h = house.Storage;
        float[] @out = new float[16L];
        for (long c = 0; c < 4; c++)
        {
            double x = (double)h[c * 4] - ((c == 3) ? (double)((double)t[12]) : (double)(0L));
            double y = (double)h[c * 4 + 1] - ((c == 3) ? (double)((double)t[13]) : (double)(0L));
            double z = (double)h[c * 4 + 2] - ((c == 3) ? (double)((double)t[14]) : (double)(0L));
            for (long r = 0; r < 3; r++)
            {
                @out[c * 4 + r] = (float)((double)t[r * 4] * x + (double)t[r * 4 + 1] * y + (double)t[r * 4 + 2] * z);
            }
        }
        @out[15] = (float)(1.0);
        return @out;
    }
}
