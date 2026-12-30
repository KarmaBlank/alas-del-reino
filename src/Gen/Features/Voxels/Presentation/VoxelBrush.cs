// Traducido de features/voxels/presentation/voxel_brush.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Presentation;


/// <summary>
/// Esfera translúcida que muestra el pincel de la parcela: dónde pega la
/// mira y de qué radio (roja al excavar, blanca al poner).
/// </summary>
public partial class VoxelBrush
{
    public readonly PreprocessedMaterial _material;
    public global::Worldloom.Motor.Node Node;

    public struct CtorPrivate { }
    public VoxelBrush(CtorPrivate _, PreprocessedMaterial _material)
    {
        this._material = _material;
        var o1_ = new global::Worldloom.Motor.Node(name: "voxel-brush", mesh: new Mesh(MeshGeometry.FromMeshData(_sphere()), _material));
        o1_.ShadowCastingMode = ShadowCastingMode.Off;
        Node = o1_;
    }

    public static async Task<VoxelBrush> Create()
    {
        return new VoxelBrush(default(VoxelBrush.CtorPrivate), await MaterialRegistryLib.LoadFmatMaterial("assets/materials/voxel_brush.fmat"));
    }

    /// <summary>[center] null: la mira no pega en nada (se esconde).</summary>
    public void Show(Vector3 center, double radius, bool dig)
    {
        Node.Visible = center is not null;
        if (center is null)
        {
            return;
        }
        Node.LocalTransform = Matrix4.Compose(center, Quaternion.Identity(), Vector3.All(radius));
        _material.Parameters.SetVec4("tint", dig ? Vector4.Create(1.0, 0.35, 0.3, 0.3) : Vector4.Create(1.0, 1.0, 1.0, 0.25));
    }

    /// <summary>Esfera de radio 1 (16 × 24).</summary>
    public static MeshData _sphere()
    {
        const long rings = 16;
        const long segs = 24;
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        for (long r = 0; r <= rings; r++)
        {
            double phi = (System.Math.PI * r) / rings;
            for (long s = 0; s <= segs; s++)
            {
                double th = (2L * System.Math.PI * s) / segs;
                double x = System.Math.Sin(phi) * System.Math.Cos(th);
                double y = System.Math.Cos(phi);
                double z = System.Math.Sin(phi) * System.Math.Sin(th);
                pos.AddAll(DartList<double>.Of(new double[] { x, y, z }));
                nor.AddAll(DartList<double>.Of(new double[] { x, y, z }));
            }
        }
        for (long r = 0; r < rings; r++)
        {
            for (long s = 0; s < segs; s++)
            {
                long a = r * (segs + 1) + s;
                long b = a + segs + 1;
                idx.AddAll(DartList<long>.Of(new long[] { a, b, a + 1, a + 1, b, b + 1 }));
            }
        }
        return MeshData.Build(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), indices: D.Wide(DartTyped.Uint32ListFromList(idx)));
    }
}
