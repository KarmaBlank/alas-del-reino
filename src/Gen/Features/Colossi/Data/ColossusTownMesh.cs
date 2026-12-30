// Traducido de features/colossi/data/colossus_town_mesh.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Data;


/// <summary>
/// El campamento del lomo (`colosales.md` §10.4) en pocas mallas, en el
/// marco del cuerpo con el **centro de la plaza en el origen** (y = 0 al
/// ras del piso), y lo que choca de él. La malla se arma en un isolate.
/// </summary>
public static partial class ColossusTownMesh
{
    /// <summary>
    /// Lo que choca, pieza por pieza, con los vanos de las puertas libres
    /// (las del campamento no llevan hoja).
    /// </summary>
    public static readonly float[] Solids = ((System.Func<float[]>)(() =>
    {
        var ps = _pieces;
        return PieceRecords.Solids(_base, ps, open: D.Build(new DartSet<long>(), l1_ =>
        {
            foreach (var p in ps)
            {
                if (p.Def.Use == PieceUse.Door)
                {
                    l1_.Add(p.Id);
                }
            }
        }), groundAt: (double x, double z) => 0.0);
    }))();

    public static BuildBase _base
    {
        get => new BuildBase(-1L, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
    }

    public static DartList<PieceRecord> _pieces
    {
        get => D.Build(new DartList<PieceRecord>(), l2_ =>
        {
            foreach (var it3_ in ColossusTown.Camp.Indexed)
            {
                long i = it3_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it3_.Item2;
                l2_.Add(new PieceRecord(id: i, @base: -1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
            }
        });
    }

    public static (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid) Build()
    {
        var @base = _base;
        DartList<MeshArraysOfMeshArrays> group(bool lamps)
        {
            return D.Build(new DartList<MeshArraysOfMeshArrays>(), l4_ =>
            {
                foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in ObraMeshes.Fuse(D.Build(new DartList<FusePart>(), l5_ =>
                {
                    foreach (var p in _pieces)
                    {
                        if ((p.Def.Use == PieceUse.Lantern) == lamps)
                        {
                            l5_.Add(new FusePart(p.Type, p.Mask, DartTyped.Float32ListFromList(PieceRecords.Matrix(@base, p).Storage)));
                        }
                    }
                })).Near)
                {
                    l4_.Add(_opaque(c.Mesh));
                }
            });
        }
        return D.Let<(DartList<MeshArraysOfMeshArrays>, DartList<MeshArraysOfMeshArrays>), (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid)>((group(false), group(true)), static r_ => (Lamps: r_.Item2, Solid: r_.Item1));
    }

    /// <summary>El alfa del color es una marca para `scenery.fmat`: aquí no va.</summary>
    public static MeshArraysOfMeshArrays _opaque(MeshArraysOfMeshArrays m)
    {
        float[] c = DartTyped.Float32ListFromList(m.Colors);
        for (long i = 3; i < c.Length; i += 4L)
        {
            c[i] = (float)(1.0);
        }
        return new MeshArraysOfMeshArrays(m.Positions, m.Normals, c, m.Uvs, m.Indices);
    }
}
