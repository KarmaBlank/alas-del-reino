// Traducido de features/building/presentation/fused_geometry.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;

public static partial class FusedGeometryLib
{

    /// <summary>
    /// Sube un trozo de malla unida (`construccion_v3.md` §10) sin dejar copia
    /// en la CPU (no se le hacen rayos) y con su caja ya hecha en el hilo del
    /// horneado: lo único que hace este hilo es pasarle los búferes a la placa.
    /// </summary>
    public static MeshGeometry FusedGeometry(PackedChunk c)
    {
        (float[] Colors, ushort[] Indices, float[] Normals, float[] Positions, float[] Uvs) a = c.Open();
        float[] b = c.Bounds;
        return MeshGeometry.FromArrays(positions: a.Positions, normals: a.Normals, colors: a.Colors, texCoords: a.Uvs, indices: D.Wide(a.Indices), bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create((double)b[0], (double)b[1], (double)b[2]), Vector3.Create((double)b[3], (double)b[4], (double)b[5])), retainCpuData: false);
    }
}
